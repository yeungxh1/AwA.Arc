using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI.Platform;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIImage = AwAUI.UI.Image;
using UIInput = AwAUI.UI.Input;
using UIText = AwAUI.UI.Text;
using UITextArea = AwAUI.UI.TextArea;

namespace AwA.Arc.DataGrid;

public sealed partial class DataGrid
{
    private Node BuildRichCellEditor(
        DataGridStore store,
        DataGridView view,
        DataGridRow row,
        DataGridColumn col,
        int displayRowIndex,
        int visibleColumnIndex,
        object? currentVal)
    {
        bool invalid = !_editSession.Validation.IsValid;

        // 0. Public custom cell editor hook (shares DataGridEditSession, validation, undo/redo, and focus lifecycle)
        if (col.CellEditorTemplate is { } customEditorTemplate)
        {
            var editorCtx = new DataGridCellEditorContext
            {
                Row = row,
                Column = col,
                Store = store,
                DisplayRowIndex = displayRowIndex,
                VisibleColumnIndex = visibleColumnIndex,
                OriginalValue = _editSession.OriginalValue,
                DraftValue = _editSession.HasDraftValue ? _editSession.DraftValue : _editSession.OriginalValue,
                HasDraftValue = _editSession.HasDraftValue,
                DraftText = _editSession.DraftText,
                InitialTypedText = _editSession.InitialTypedText,
                Validation = _editSession.Validation,
                Culture = EffectiveCulture,
                EditorRef = _inlineInput,
                UpdateDraft = text =>
                {
                    _editSession.UpdateDraft(text);
                    BumpRevision();
                },
                UpdateDraftValue = value =>
                {
                    _editSession.UpdateDraftValue(value);
                    BumpRevision();
                },
                Commit = move => CommitActiveEdit(store, view, move),
                CommitValue = (value, move) => CommitActiveEditValue(store, view, value, move),
                Cancel = CancelActiveEdit,
                HandleKeyDown = HandleInlineEditorKeyDown(store, view),
            };

            if (customEditorTemplate(editorCtx) is { } customEditor)
            {
                return WrapValidationTooltip(customEditor, invalid);
            }
        }

        // 1. Select dropdown
        if (col.ColumnType == DataGridColumnType.Select && col.SelectOptions is { Count: > 0 } opts)
        {
            string currentStr = DataGridValueFormat.Format(currentVal, col, EffectiveCulture);
            var optNodes = new NodeList(opts.Count);
            for (int i = 0; i < opts.Count; i++)
            {
                string opt = opts[i];
                var btn = new UIButton(opt)
                {
                    Key = opt,
                    Class = ArcDataGridParts.Cn(
                        "flex w-full items-center justify-start rounded-[5px] border-0 px-2 py-1 text-left text-xs cursor-pointer",
                        string.Equals(opt, currentStr, StringComparison.OrdinalIgnoreCase)
                            ? "bg-accent-subtle text-accent font-medium"
                            : "bg-transparent text-foreground hover:bg-surface-muted"),
                    OnPointerDown = e => e.StopPropagation(),
                    OnClick = _ => CommitActiveEditValue(store, view, opt, move: null),
                };
                btn.Attributes["type"] = "button";
                optNodes.Add(btn);
            }
            return new Div
            {
                Class = "absolute top-full left-0 z-40 mt-0.5 flex min-w-[140px] max-h-[200px] overflow-y-auto flex-col rounded-panel border border-border bg-surface-raised p-1 shadow-floating",
                OnPointerDown = e => e.StopPropagation(),
                Children = optNodes,
            };
        }

        // 2. Full Lookup picker editor (reusing AwA.Arc.Primitives Lookup in Dropdown or Modal mode)
        if (col.LookupEditor is { } lookupOpts)
        {
            bool recentControlled = lookupOpts.RecentKeys is not null && lookupOpts.RecentKeysChanged is not null;
            IReadOnlyList<string> recentKeys = recentControlled
                ? lookupOpts.RecentKeys!
                : GetOrInitLookupKeys(_lookupRecentKeys, col.Key, lookupOpts.RecentKeys);

            bool favControlled = lookupOpts.FavoriteKeys is not null && lookupOpts.FavoriteKeysChanged is not null;
            IReadOnlyList<string> favoriteKeys = favControlled
                ? lookupOpts.FavoriteKeys!
                : GetOrInitLookupKeys(_lookupFavoriteKeys, col.Key, lookupOpts.FavoriteKeys);

            var lookupEditor = new DataGridLookupCellEditor
            {
                Key = $"dg-lkp-{row.Id}-{col.Key}",
                Row = row,
                Column = col,
                Options = lookupOpts,
                CurrentValue = currentVal,
                InitialTypedText = _editSession.InitialTypedText,
                HasValidationError = invalid,
                RecentKeys = recentKeys,
                RecentKeysChanged = next =>
                {
                    if (!recentControlled)
                    {
                        _lookupRecentKeys[col.Key] = next;
                    }
                    lookupOpts.RecentKeysChanged?.Invoke(next);
                    BumpRevision();
                },
                FavoriteKeys = favoriteKeys,
                FavoriteKeysChanged = next =>
                {
                    if (!favControlled)
                    {
                        _lookupFavoriteKeys[col.Key] = next;
                    }
                    lookupOpts.FavoriteKeysChanged?.Invoke(next);
                    BumpRevision();
                },
                OnCommitSingle = (item, key, isCleared) =>
                    CommitLookupSingleSelection(store, view, row, col, lookupOpts, item, key, isCleared),
                OnCommitMultiple = (items, keys, closeAfterCommit) =>
                    CommitLookupMultipleSelection(store, view, row, col, lookupOpts, items, keys, closeAfterCommit),
                OnCancel = CancelActiveEdit,
            };

            return WrapValidationTooltip(lookupEditor, invalid);
        }

        // 2b. Legacy lightweight LookupProvider inline autocomplete editor (backward-compatible)
        if (col.ColumnType == DataGridColumnType.Lookup || col.LookupProvider is not null)
        {
            string draft = _editSession.DraftText;
            IReadOnlyList<string> matches = col.LookupProvider is { } provider
                ? (provider(draft) ?? Array.Empty<string>())
                : (col.SelectOptions ?? Array.Empty<string>());

            var filtered = new List<string>();
            for (int i = 0; i < matches.Count && filtered.Count < 40; i++)
            {
                if (string.IsNullOrEmpty(draft) || matches[i].Contains(draft, StringComparison.OrdinalIgnoreCase))
                {
                    filtered.Add(matches[i]);
                }
            }

            var input = new UIInput
            {
                Ref = _inlineInput,
                Value = draft,
                Placeholder = "Search lookup...",
                Class = ArcDataGridParts.Cn(
                    "h-7 w-full min-w-0 rounded-[4px] border bg-surface px-1.5 text-xs text-foreground outline-none",
                    invalid ? "border-danger arc-dg-shake" : "border-accent"),
                OnInput = e =>
                {
                    if (IsInlineImeComposing()) return;
                    _editSession.UpdateDraft(e.Value);
                    BumpRevision();
                },
                OnSubmit = _ =>
                {
                    if (!IsInlineImeComposing()) CommitActiveEditAndMove(store, view, moveDown: true, moveRight: false);
                },
                OnKeyDown = e =>
                {
                    if (IsInlineImeComposing())
                    {
                        if (e.Key is "Escape" or "Tab" or "Enter" || ArcPlatformShortcuts.HasPrimaryModifier(e)) e.PreventDefault();
                        return;
                    }
                    if (e.Key == "Escape")
                    {
                        e.PreventDefault();
                        CancelActiveEdit();
                    }
                    else if (e.Key == "Tab")
                    {
                        e.PreventDefault();
                        bool shift = (e.Modifiers & KeyModifiers.Shift) != 0;
                        CommitActiveEditAndMove(store, view, moveDown: false, moveRight: !shift, moveLeft: shift);
                    }
                },
            };

            var optNodes = new NodeList(filtered.Count);
            for (int i = 0; i < filtered.Count; i++)
            {
                string opt = filtered[i];
                var btn = new UIButton(opt)
                {
                    Key = "lkp-" + opt,
                    Class = "flex w-full items-center justify-start rounded-[4px] border-0 bg-transparent px-2 py-1 text-left text-xs text-foreground hover:bg-accent-subtle hover:text-accent cursor-pointer",
                    OnPointerDown = e => e.StopPropagation(),
                    OnClick = _ => CommitActiveEditValue(store, view, opt, move: null),
                };
                btn.Attributes["type"] = "button";
                optNodes.Add(btn);
            }

            return new Div
            {
                Class = "relative flex w-full flex-col",
                Children =
                [
                    input,
                    new Div
                    {
                        Class = "absolute top-full left-0 z-50 mt-0.5 flex min-w-[170px] max-h-[180px] overflow-y-auto flex-col rounded-panel border border-border bg-surface-raised p-1 shadow-floating",
                        OnPointerDown = e => e.StopPropagation(),
                        Children = optNodes.Count > 0 ? optNodes : [new UIText("No matches") { Class = "px-2 py-1.5 text-[11px] text-muted" }],
                    },
                ],
            };
        }

        // 3. Multiline TextArea editor
        if (col.ColumnType == DataGridColumnType.MultilineText)
        {
            var area = new UITextArea
            {
                Ref = _inlineInput,
                Value = _editSession.DraftText,
                Class = ArcDataGridParts.Cn(
                    "absolute left-0 top-0 z-50 min-h-[76px] w-full min-w-[200px] rounded-[4px] border bg-surface p-1.5 text-xs text-foreground shadow-floating outline-none",
                    invalid ? "border-danger" : "border-accent"),
                OnInput = e =>
                {
                    if (IsInlineImeComposing()) return;
                    _editSession.UpdateDraft(e.Value);
                    BumpRevision();
                },
                OnKeyDown = e =>
                {
                    if (IsInlineImeComposing())
                    {
                        if (e.Key is "Escape" or "Tab" or "Enter" || ArcPlatformShortcuts.HasPrimaryModifier(e)) e.PreventDefault();
                        return;
                    }
                    if (e.Key == "Escape")
                    {
                        e.PreventDefault();
                        CancelActiveEdit();
                    }
                    else if (e.Key == "Enter" && ArcPlatformShortcuts.HasPrimaryModifier(e))
                    {
                        e.PreventDefault();
                        CommitActiveEditAndMove(store, view, moveDown: true, moveRight: false);
                    }
                },
            };
            area.Attributes["rows"] = "3";
            area.Attributes["aria-label"] = "Edit " + col.Header;
            return WrapValidationTooltip(area, invalid);
        }

        // 4. Numeric stepper editor
        if (col.IsNumeric && col.UseStepper)
        {
            decimal currentNum = 0m;
            if (!DataGridValueParser.TryParseNumber(_editSession.DraftText, EffectiveCulture, col.CurrencySymbol, out currentNum) && currentVal is decimal d)
            {
                currentNum = d;
            }
            decimal step = col.NumberStep > 0m ? col.NumberStep : 1m;

            void StepBy(decimal delta)
            {
                decimal next = currentNum + delta;
                if (col.NumberMin.HasValue) next = Math.Max(col.NumberMin.Value, next);
                if (col.NumberMax.HasValue) next = Math.Min(col.NumberMax.Value, next);
                _editSession.UpdateDraft(next.ToString(EffectiveCulture));
                BumpRevision();
            }

            var decBtn = new UIButton("−")
            {
                Class = "flex size-6 shrink-0 items-center justify-center rounded-l-[4px] border border-r-0 border-border-subtle bg-surface-muted text-xs font-semibold text-foreground hover:bg-border cursor-pointer",
                OnPointerDown = e => e.StopPropagation(),
                OnClick = _ => StepBy(-step),
            };
            decBtn.Attributes["type"] = "button";
            decBtn.Attributes["aria-label"] = "Decrease " + col.Header;

            var incBtn = new UIButton("+")
            {
                Class = "flex size-6 shrink-0 items-center justify-center rounded-r-[4px] border border-l-0 border-border-subtle bg-surface-muted text-xs font-semibold text-foreground hover:bg-border cursor-pointer",
                OnPointerDown = e => e.StopPropagation(),
                OnClick = _ => StepBy(step),
            };
            incBtn.Attributes["type"] = "button";
            incBtn.Attributes["aria-label"] = "Increase " + col.Header;

            var numInput = new UIInput
            {
                Ref = _inlineInput,
                Value = _editSession.DraftText,
                Class = ArcDataGridParts.Cn(
                    "h-6 flex-1 min-w-0 border bg-surface px-1 text-right text-xs tabular-nums text-foreground outline-none",
                    invalid ? "border-danger" : "border-accent"),
                OnInput = e =>
                {
                    if (IsInlineImeComposing()) return;
                    _editSession.UpdateDraft(e.Value);
                    BumpRevision();
                },
                OnSubmit = _ =>
                {
                    if (!IsInlineImeComposing()) CommitActiveEditAndMove(store, view, moveDown: true, moveRight: false);
                },
                OnKeyDown = HandleInlineEditorKeyDown(store, view),
            };

            return WrapValidationTooltip(new Div { Class = "flex w-full items-center", Children = [decBtn, numInput, incBtn] }, invalid);
        }

        // 5. Image URI editor with thumbnail preview
        if (col.ColumnType == DataGridColumnType.Image)
        {
            var imgInput = new UIInput
            {
                Ref = _inlineInput,
                Value = _editSession.DraftText,
                Placeholder = "Image URL or path...",
                Class = ArcDataGridParts.Cn(
                    "h-7 flex-1 min-w-0 rounded-[4px] border bg-surface px-1.5 text-xs text-foreground outline-none",
                    invalid ? "border-danger" : "border-accent"),
                OnInput = e =>
                {
                    if (IsInlineImeComposing()) return;
                    _editSession.UpdateDraft(e.Value);
                    BumpRevision();
                },
                OnSubmit = _ =>
                {
                    if (!IsInlineImeComposing()) CommitActiveEditAndMove(store, view, moveDown: true, moveRight: false);
                },
                OnKeyDown = HandleInlineEditorKeyDown(store, view),
            };
            var kids = new NodeList();
            if (!string.IsNullOrWhiteSpace(_editSession.DraftText))
            {
                kids.Add(new UIImage
                {
                    Source = _editSession.DraftText,
                    Alt = col.Header,
                    Class = "size-6 shrink-0 rounded-[3px] object-cover border border-border-subtle",
                });
            }
            kids.Add(imgInput);
            return WrapValidationTooltip(new Div { Class = "flex w-full items-center gap-1.5", Children = kids }, invalid);
        }

        // 6. Standard / Date / DateTime / Masked text input
        string? inputType = col.ColumnType switch
        {
            DataGridColumnType.Date => "date",
            DataGridColumnType.DateTime => "datetime-local",
            _ => null,
        };
        string? placeholder = col.ColumnType == DataGridColumnType.Masked && !string.IsNullOrEmpty(col.InputMask)
            ? col.InputMask
            : null;

        var standardInput = new UIInput
        {
            Ref = _inlineInput,
            Value = _editSession.DraftText,
            InputType = inputType,
            Placeholder = placeholder,
            Class = ArcDataGridParts.Cn(
                "h-7 w-full min-w-0 rounded-[4px] border bg-surface px-1.5 text-xs text-foreground outline-none",
                invalid ? "border-danger arc-dg-shake" : "border-accent",
                col.EffectiveAlign == DataGridAlign.Right ? "text-right tabular-nums" : null),
            OnInput = e =>
            {
                if (IsInlineImeComposing()) return;
                string nextVal = col.ColumnType == DataGridColumnType.Masked && !string.IsNullOrEmpty(col.InputMask)
                    ? DataGridInputMask.Apply(col.InputMask, e.Value)
                    : e.Value;
                _editSession.UpdateDraft(nextVal);
                BumpRevision();
            },
            OnSubmit = _ =>
            {
                if (!IsInlineImeComposing()) CommitActiveEditAndMove(store, view, moveDown: true, moveRight: false);
            },
            OnKeyDown = HandleInlineEditorKeyDown(store, view),
        };
        standardInput.Attributes["aria-label"] = "Edit " + col.Header;
        return WrapValidationTooltip(standardInput, invalid);
    }

    private bool IsInlineImeComposing()
        => Root?.Input.TextInputMethod?.Client?.Composition is not null;

    private static IReadOnlyList<string> GetOrInitLookupKeys(
        Dictionary<string, IReadOnlyList<string>> cache,
        string columnKey,
        IReadOnlyList<string>? initial)
    {
        if (!cache.TryGetValue(columnKey, out IReadOnlyList<string>? existing))
        {
            existing = initial ?? Array.Empty<string>();
            cache[columnKey] = existing;
        }
        return existing;
    }

    private DataGridValidationResult CommitLookupSingleSelection(
        DataGridStore store,
        DataGridView view,
        DataGridRow row,
        DataGridColumn col,
        DataGridLookupEditorOptions opts,
        LookupItem? selectedItem,
        string selectedKey,
        bool isCleared)
    {
        if (selectedItem is not null)
        {
            opts.RememberItem(selectedItem);
        }

        object? primaryCandidate = isCleared || string.IsNullOrEmpty(selectedKey) ? null : selectedKey;
        IReadOnlyList<LookupItem> items = selectedItem is not null ? [selectedItem] : Array.Empty<LookupItem>();

        return ExecuteLookupAtomicCommit(
            store,
            view,
            row,
            col,
            opts,
            selectedItem,
            items,
            primaryCandidate,
            isCleared,
            closeEditorOnSuccess: true);
    }

    private DataGridValidationResult CommitLookupMultipleSelection(
        DataGridStore store,
        DataGridView view,
        DataGridRow row,
        DataGridColumn col,
        DataGridLookupEditorOptions opts,
        IReadOnlyList<LookupItem> selectedItems,
        IReadOnlyList<string> selectedKeys,
        bool closeEditorOnSuccess)
    {
        opts.RememberItems(selectedItems);
        object? primaryCandidate = opts.EncodeMultiValues(selectedKeys);
        LookupItem? firstItem = selectedItems.Count > 0 ? selectedItems[0] : null;
        bool isCleared = selectedKeys.Count == 0;

        return ExecuteLookupAtomicCommit(
            store,
            view,
            row,
            col,
            opts,
            firstItem,
            selectedItems,
            primaryCandidate,
            isCleared,
            closeEditorOnSuccess);
    }

    private DataGridValidationResult ExecuteLookupAtomicCommit(
        DataGridStore store,
        DataGridView view,
        DataGridRow row,
        DataGridColumn col,
        DataGridLookupEditorOptions opts,
        LookupItem? selectedItem,
        IReadOnlyList<LookupItem> selectedItems,
        object? primaryCandidate,
        bool isCleared,
        bool closeEditorOnSuccess)
    {
        var fieldUpdates = new Dictionary<string, object?>(StringComparer.Ordinal);

        if (opts.ReturnFieldMap is { Count: > 0 } fieldMap)
        {
            foreach (KeyValuePair<string, string> mapping in fieldMap)
            {
                if (string.IsNullOrWhiteSpace(mapping.Key))
                {
                    return FailLookupCommit(DataGridValidationResult.Error("Lookup return field mapping has an empty source field name."));
                }
                if (string.IsNullOrWhiteSpace(mapping.Value))
                {
                    return FailLookupCommit(DataGridValidationResult.Error($"Lookup return field mapping for '{mapping.Key}' has an empty target column key."));
                }

                DataGridColumn? targetCol = store.GetColumn(mapping.Value);
                if (targetCol is null)
                {
                    return FailLookupCommit(DataGridValidationResult.Error($"Lookup return target column '{mapping.Value}' does not exist."));
                }

                if (isCleared)
                {
                    if (opts.ClearMappedFieldsOnClear)
                    {
                        fieldUpdates[targetCol.Key] = null;
                    }
                }
                else if (selectedItem is not null)
                {
                    DataGridLookupEditorOptions.TryExtractFieldValue(selectedItem, mapping.Key, out string? rawFieldText);
                    if (!DataGridValueParser.TryParse(rawFieldText, targetCol, EffectiveCulture, out object? parsedFieldVal))
                    {
                        return FailLookupCommit(DataGridValidationResult.Error(
                            $"Cannot map lookup field '{mapping.Key}' value '{rawFieldText}' to {targetCol.Header}."));
                    }
                    fieldUpdates[targetCol.Key] = parsedFieldVal;
                }
            }
        }

        var ctx = new DataGridLookupSelectionContext(
            row,
            col,
            store,
            selectedItem,
            selectedItems,
            primaryCandidate,
            fieldUpdates);

        if (opts.OnLookupSelected is { } onSelected)
        {
            onSelected(ctx);
            if (ctx.IsRejected)
            {
                return FailLookupCommit(DataGridValidationResult.Error(ctx.RejectionError ?? "Lookup selection rejected."));
            }
        }

        var updates = new List<(string RowId, string ColumnKey, object? NewValue)>(1 + fieldUpdates.Count)
        {
            (row.Id, col.Key, ctx.PrimaryValue),
        };

        foreach (KeyValuePair<string, object?> kv in fieldUpdates)
        {
            if (string.Equals(kv.Key, col.Key, StringComparison.Ordinal))
            {
                updates[0] = (row.Id, col.Key, kv.Value);
                continue;
            }

            DataGridColumn? targetCol = store.GetColumn(kv.Key);
            if (targetCol is null)
            {
                return FailLookupCommit(DataGridValidationResult.Error($"Lookup target column '{kv.Key}' does not exist."));
            }

            object? candidateVal = kv.Value;
            if (candidateVal is string strVal &&
                targetCol.ColumnType is DataGridColumnType.Number or DataGridColumnType.Currency or DataGridColumnType.Percent
                    or DataGridColumnType.Date or DataGridColumnType.DateTime or DataGridColumnType.Boolean or DataGridColumnType.Select)
            {
                if (!DataGridValueParser.TryParse(strVal, targetCol, EffectiveCulture, out object? parsed))
                {
                    return FailLookupCommit(DataGridValidationResult.Error(
                        $"Invalid {targetCol.ColumnType.ToString().ToLowerInvariant()} value '{strVal}' for {targetCol.Header}."));
                }
                candidateVal = parsed;
            }

            updates.Add((row.Id, targetCol.Key, candidateVal));
        }

        DataGridValidationResult commitResult = store.SetCellsAtomic(
            updates,
            DataGridChangeReason.Edit,
            $"Lookup {col.Header}");

        if (!commitResult.IsValid)
        {
            return FailLookupCommit(commitResult);
        }

        if (closeEditorOnSuccess)
        {
            _editSession.Cancel();
            FinishCommittedEdit(store, view, move: null);
        }
        else
        {
            RefreshValidationStateIfNeeded(store);
            BumpRevision();
        }

        return DataGridValidationResult.Ok;
    }

    private DataGridValidationResult FailLookupCommit(DataGridValidationResult error)
    {
        _editSession.SetValidationError(error);
        BumpRevision();
        return error;
    }

    private Action<KeyEvent> HandleInlineEditorKeyDown(DataGridStore store, DataGridView view) => e =>
    {
        if (IsInlineImeComposing())
        {
            if (e.Key is "Escape" or "Tab" or "Enter" || ArcPlatformShortcuts.HasPrimaryModifier(e)) e.PreventDefault();
            return;
        }
        if (e.Key == "Escape")
        {
            e.PreventDefault();
            _editSession.Cancel();
            _viewportRef.Current?.Focus();
            BumpRevision();
        }
        else if (e.Key == "Tab")
        {
            e.PreventDefault();
            bool shift = (e.Modifiers & KeyModifiers.Shift) != 0;
            CommitActiveEditAndMove(store, view, moveDown: false, moveRight: !shift, moveLeft: shift);
        }
    };

    private Node WrapValidationTooltip(Node editor, bool invalid)
    {
        if (!invalid) return editor;
        return new Div
        {
            Class = "relative flex w-full flex-col",
            Children =
            [
                editor,
                new Div
                {
                    Class = "absolute top-full left-0 z-50 mt-0.5 whitespace-nowrap rounded border border-danger/40 bg-danger-subtle px-2 py-0.5 text-[11px] font-medium text-danger shadow-raised",
                    Children = [new UIText(_editSession.Validation.ErrorMessage ?? "Invalid value")],
                },
            ],
        };
    }

    private Node BuildInlineNewRowStrip(DataGridStore store, DataGridView view)
    {
        Dictionary<string, string> draft = _newRowDraft.Value;
        string? errMsg = _newRowError.Value;
        var inputs = new NodeList();
        for (int c = 0; c < view.VisibleColumns.Count; c++)
        {
            DataGridColumn col = view.VisibleColumns[c];
            if (!col.Editable || col.ColumnType == DataGridColumnType.Sparkline) continue;
            string capturedKey = col.Key;
            draft.TryGetValue(col.Key, out string? cur);
            inputs.Add(new Div
            {
                Key = "nr-" + col.Key,
                Class = "flex min-w-[110px] flex-1 flex-col gap-0.5",
                Children =
                [
                    new UIText(col.Header) { Class = "text-[10px] font-medium text-muted" },
                    new UIInput
                    {
                        Value = cur ?? string.Empty,
                        Placeholder = col.InputMask ?? col.ColumnType.ToString(),
                        Class = "h-7 w-full rounded-control border border-border-subtle bg-surface px-2 text-xs text-foreground outline-none focus:border-accent",
                        OnInput = e =>
                        {
                            string v = col.ColumnType == DataGridColumnType.Masked && !string.IsNullOrEmpty(col.InputMask)
                                ? DataGridInputMask.Apply(col.InputMask, e.Value)
                                : e.Value;
                            var next = new Dictionary<string, string>(_newRowDraft.Peek(), StringComparer.Ordinal)
                            {
                                [capturedKey] = v,
                            };
                            _newRowDraft.Value = next;
                            _newRowError.Value = null;
                        },
                    },
                ],
            });
        }

        var saveBtn = new UIButton("Add")
        {
            Class = "h-7 rounded-control border-0 bg-accent px-3 text-xs font-medium text-accent-foreground hover:opacity-90 cursor-pointer",
            OnClick = _ => CommitNewRowDraft(store),
        };
        saveBtn.Attributes["type"] = "button";

        var cancelBtn = new UIButton("Cancel")
        {
            Class = "h-7 rounded-control border border-border bg-surface px-2.5 text-xs text-secondary hover:text-foreground cursor-pointer",
            OnClick = _ =>
            {
                _addingRow.Value = false;
                _newRowError.Value = null;
            },
        };
        cancelBtn.Attributes["type"] = "button";

        var stripKids = new NodeList
        {
            new Div { Class = "flex flex-wrap items-end gap-2 flex-1", Children = inputs },
            new Div { Class = "flex items-center gap-1.5 shrink-0", Children = [saveBtn, cancelBtn] },
        };

        var outerKids = new NodeList
        {
            new Div { Class = "flex flex-wrap items-end justify-between gap-2", Children = stripKids },
        };
        if (!string.IsNullOrEmpty(errMsg))
        {
            outerKids.Add(new UIText(errMsg) { Class = "text-[11px] font-medium text-danger" });
        }

        var strip = new Div
        {
            Class = "flex flex-col gap-1.5 border-b border-border bg-accent-subtle/25 px-3 py-2",
            Children = outerKids,
        };
        strip.Attributes["data-slot"] = "arc-datagrid-new-row";
        return strip;
    }

    private Node BuildBatchEditDialog(DataGridStore store)
    {
        var editableCols = new List<DataGridColumn>();
        for (int i = 0; i < store.ColumnCount; i++)
        {
            if (store.Columns[i].Editable && store.Columns[i].ColumnType != DataGridColumnType.Sparkline)
            {
                editableCols.Add(store.Columns[i]);
            }
        }
        int selCount = _selection.SelectedRowIds.Count;
        string colKey = _batchEditColKey.Value;
        DataGridColumn? targetCol = editableCols.Find(c => string.Equals(c.Key, colKey, StringComparison.Ordinal))
            ?? (editableCols.Count > 0 ? editableCols[0] : null);

        var colPills = new NodeList(editableCols.Count);
        for (int i = 0; i < editableCols.Count; i++)
        {
            DataGridColumn col = editableCols[i];
            bool active = targetCol is not null && string.Equals(col.Key, targetCol.Key, StringComparison.Ordinal);
            var pill = new UIButton(col.Header)
            {
                Key = "becol-" + col.Key,
                Class = ArcDataGridParts.Cn(
                    "h-7 rounded-pill border px-2.5 text-xs font-medium cursor-pointer",
                    active ? "border-accent bg-accent-subtle text-accent" : "border-border-subtle bg-surface text-secondary hover:text-foreground"),
                OnClick = _ =>
                {
                    _batchEditColKey.Value = col.Key;
                    _batchEditValue.Value = string.Empty;
                },
            };
            pill.Attributes["type"] = "button";
            colPills.Add(pill);
        }

        var valInput = new UIInput
        {
            Value = _batchEditValue.Value,
            Placeholder = targetCol is not null ? $"New value for {targetCol.Header}..." : "New value...",
            Class = "h-8 w-full rounded-control border border-border-subtle bg-surface px-2.5 text-xs text-foreground outline-none focus:border-accent",
            OnInput = e => _batchEditValue.Value = e.Value,
        };

        var applyBtn = new UIButton($"Apply to {selCount} row(s)")
        {
            Disabled = targetCol is null || selCount == 0,
            Class = "h-8 rounded-control border-0 bg-accent px-3 text-xs font-medium text-accent-foreground hover:opacity-90 disabled:opacity-40 cursor-pointer",
            OnClick = _ => ApplyBatchEdit(store, targetCol),
        };
        applyBtn.Attributes["type"] = "button";

        var cancelBtn = new UIButton("Cancel")
        {
            Class = "h-8 rounded-control border border-border bg-surface px-3 text-xs text-secondary hover:text-foreground cursor-pointer",
            OnClick = _ => _batchEditOpen.Value = false,
        };
        cancelBtn.Attributes["type"] = "button";

        var dialog = new Div
        {
            Class = "flex w-full max-w-[460px] flex-col gap-3 rounded-panel border border-border bg-surface-raised p-4 shadow-floating",
            OnClick = e => e.StopPropagation(),
            Children =
            [
                new Div
                {
                    Class = "flex items-center justify-between border-b border-border-subtle pb-2",
                    Children =
                    [
                        new UIText($"Batch edit {selCount} selected row(s)") { Class = "text-sm font-semibold text-foreground" },
                        MakeSmallIconBtn(ArcIcons.X, "Close batch edit", () => _batchEditOpen.Value = false),
                    ],
                },
                new Div { Class = "flex flex-wrap gap-1.5", Children = colPills },
                valInput,
                new Div { Class = "flex items-center justify-end gap-2", Children = [cancelBtn, applyBtn] },
            ],
        };

        var overlay = new Div
        {
            Class = "absolute inset-0 z-50 flex items-center justify-center bg-scrim/40 p-4",
            OnClick = _ => _batchEditOpen.Value = false,
            Children = [dialog],
        };
        overlay.Attributes["role"] = "dialog";
        overlay.Attributes["aria-modal"] = "true";
        overlay.Attributes["data-slot"] = "arc-datagrid-batch-edit";
        return overlay;
    }

    private Node? BuildValidationErrorSummaryPanel(DataGridStore store, DataGridView view, IReadOnlyList<DataGridCellError> errors)
    {
        if (errors.Count == 0) return null;

        var firstBtn = new UIButton("Jump to first error")
        {
            Class = "h-6 rounded-control border border-danger/40 bg-surface px-2 text-[11px] font-medium text-danger hover:bg-danger-subtle cursor-pointer",
            OnClick = _ => JumpToFirstError(),
        };
        firstBtn.Attributes["type"] = "button";

        var errorLinks = new NodeList(Math.Min(5, errors.Count));
        for (int i = 0; i < errors.Count && i < 5; i++)
        {
            DataGridCellError err = errors[i];
            string colHeader = store.GetColumn(err.ColumnKey)?.Header ?? err.ColumnKey;
            var link = new UIButton($"{err.RowId}.{colHeader}: {err.Message}")
            {
                Key = $"verr-{err.RowId}-{err.ColumnKey}-{i}",
                Class = "border-0 bg-transparent p-0 text-[11px] text-danger underline decoration-danger/40 hover:decoration-danger cursor-pointer",
                OnClick = _ => JumpToCell(view, err.RowId, err.ColumnKey),
            };
            link.Attributes["type"] = "button";
            errorLinks.Add(link);
        }

        var panel = new Div
        {
            Class = "flex flex-wrap items-center justify-between gap-2 border-t border-danger/30 bg-danger-subtle/60 px-3 py-1.5",
            Children =
            [
                new Div
                {
                    Class = "flex flex-wrap items-center gap-2 min-w-0",
                    Children =
                    [
                        ArcDataGridParts.Glyph(ArcIcons.CircleAlert, "size-3.5 text-danger shrink-0"),
                        new UIText($"{errors.Count} validation error(s)") { Class = "text-xs font-semibold text-danger tabular-nums" },
                        .. errorLinks,
                    ],
                },
                firstBtn,
            ],
        };
        panel.Attributes["role"] = "alert";
        panel.Attributes["data-slot"] = "arc-datagrid-validation-summary";
        return panel;
    }

    public void OpenBatchEdit()
    {
        if (_selection.SelectedRowIds.Count == 0) return;
        if (string.IsNullOrEmpty(_batchEditColKey.Peek()))
        {
            foreach (DataGridColumn col in ActiveStore.Columns)
            {
                if (col.Editable) { _batchEditColKey.Value = col.Key; break; }
            }
        }
        _batchEditValue.Value = string.Empty;
        _batchEditOpen.Value = true;
    }

    public void BeginAddRow()
    {
        _newRowDraft.Value = new Dictionary<string, string>(StringComparer.Ordinal);
        _newRowError.Value = null;
        _addingRow.Value = true;
    }

    public void AddNewRow(DataGridRow? row = null)
    {
        DataGridStore store = ActiveStore;
        DataGridRow newRow = row ?? NewRowFactory?.Invoke(store) ?? new DataGridRow(ArcDataGridParts.NextId("row"));
        store.AddRow(newRow);
        _statusMessage.Value = $"Added row {newRow.Id}";
        RefreshValidationStateIfNeeded(store);
        BumpRevision();
    }

    private void CommitNewRowDraft(DataGridStore store)
    {
        Dictionary<string, string> draft = _newRowDraft.Peek();
        DataGridRow newRow = NewRowFactory?.Invoke(store) ?? new DataGridRow(ArcDataGridParts.NextId("row"));
        for (int c = 0; c < store.ColumnCount; c++)
        {
            DataGridColumn col = store.Columns[c];
            if (!draft.TryGetValue(col.Key, out string? rawText)) continue;
            if (!DataGridValueParser.TryParse(rawText, col, EffectiveCulture, out object? parsed))
            {
                _newRowError.Value = $"Invalid {col.Header} value.";
                return;
            }
            newRow[col.Key] = parsed;
        }

        IReadOnlyList<DataGridCellError> errors = store.ValidateRow(newRow);
        if (errors.Count > 0)
        {
            _newRowError.Value = $"{errors[0].ColumnKey}: {errors[0].Message}";
            return;
        }

        store.AddRow(newRow);
        _addingRow.Value = false;
        _newRowError.Value = null;
        _statusMessage.Value = $"Added row {newRow.Id}";
        RefreshValidationStateIfNeeded(store);
        BumpRevision();
    }

    private void ApplyBatchEdit(DataGridStore store, DataGridColumn? col)
    {
        if (col is null || !col.Editable) return;
        string raw = _batchEditValue.Peek();
        if (!DataGridValueParser.TryParse(raw, col, EffectiveCulture, out object? parsed))
        {
            _statusMessage.Value = $"Batch edit invalid {col.ColumnType}";
            BumpRevision();
            return;
        }

        DataGridValidationResult colValidation = store.ValidateCell(col.Key, parsed);
        if (!colValidation.IsValid)
        {
            _statusMessage.Value = colValidation.ErrorMessage ?? "Invalid batch value";
            BumpRevision();
            return;
        }

        var updates = new List<(string, string, object?)>(_selection.SelectedRowIds.Count);
        foreach (string rowId in _selection.SelectedRowIds)
        {
            updates.Add((rowId, col.Key, parsed));
        }

        int changed = store.ApplyCellChanges(updates, DataGridChangeReason.Edit, $"Batch edit {col.Header} ({updates.Count} rows)");
        _batchEditOpen.Value = false;
        _statusMessage.Value = $"Batch updated {changed} cell(s)";
        RefreshValidationStateIfNeeded(store);
        BumpRevision();
    }

    /// <summary>Validates all rows and cells in <see cref="ActiveStore"/>, updates error badges &amp; summary panel, and returns all errors.</summary>
    public IReadOnlyList<DataGridCellError> ValidateAll()
    {
        IReadOnlyList<DataGridCellError> errors = ActiveStore.ValidateAll();
        _validationErrors.Value = errors;
        _validationSummaryVisible.Value = errors.Count > 0;
        return errors;
    }

    public bool JumpToFirstError()
    {
        IReadOnlyList<DataGridCellError> errors = _validationErrors.Peek();
        if (errors.Count == 0)
        {
            errors = ValidateAll();
        }
        if (errors.Count == 0) return false;
        return JumpToCell(_currentView, errors[0].RowId, errors[0].ColumnKey);
    }

    private bool JumpToCell(DataGridView view, string rowId, string columnKey)
    {
        int dispRow = -1;
        for (int r = 0; r < view.DisplayRows.Count; r++)
        {
            if (string.Equals(view.DisplayRows[r].Id, rowId, StringComparison.Ordinal))
            {
                dispRow = r;
                break;
            }
        }
        int colIdx = -1;
        for (int c = 0; c < view.VisibleColumns.Count; c++)
        {
            if (string.Equals(view.VisibleColumns[c].Key, columnKey, StringComparison.Ordinal))
            {
                colIdx = c;
                break;
            }
        }
        if (dispRow < 0 || colIdx < 0) return false;
        _selection.SelectCell(dispRow, colIdx);
        double rowH = DataGridViewportLayout.RowHeightFor(_density.Peek());
        _scrollTop.Value = (float)Math.Max(0.0, (dispRow - 2) * rowH);
        OnSelectionChanged?.Invoke(_selection);
        BumpRevision();
        return true;
    }

    private void RefreshValidationStateIfNeeded(DataGridStore store)
    {
        if (ShowValidationErrors || _validationSummaryVisible.Peek())
        {
            IReadOnlyList<DataGridCellError> errors = store.ValidateAll();
            _validationErrors.Value = errors;
            _validationSummaryVisible.Value = errors.Count > 0;
        }
    }
}
