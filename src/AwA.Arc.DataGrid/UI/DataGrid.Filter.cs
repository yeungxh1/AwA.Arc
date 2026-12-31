using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIInput = AwAUI.UI.Input;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.DataGrid;

public sealed partial class DataGrid
{
    private NodeList BuildHeaderFilterPopupItems(DataGridStore store, DataGridColumn col, Dictionary<string, DataGridFilter> filters)
    {
        bool showConditionTab = _headerFilterTab.Value == 1;
        filters.TryGetValue(col.Key, out DataGridFilter? currentFilter);

        var tabValuesBtn = new UIButton("Values")
        {
            Class = ArcDataGridParts.Cn(
                "flex-1 rounded-[5px] border-0 px-2 py-1 text-[11px] font-medium cursor-pointer",
                !showConditionTab ? "bg-surface text-foreground shadow-sm" : "bg-transparent text-muted hover:text-foreground"),
            OnClick = _ => _headerFilterTab.Value = 0,
        };
        tabValuesBtn.Attributes["type"] = "button";

        var tabCondBtn = new UIButton("Condition")
        {
            Class = ArcDataGridParts.Cn(
                "flex-1 rounded-[5px] border-0 px-2 py-1 text-[11px] font-medium cursor-pointer",
                showConditionTab ? "bg-surface text-foreground shadow-sm" : "bg-transparent text-muted hover:text-foreground"),
            OnClick = _ => _headerFilterTab.Value = 1,
        };
        tabCondBtn.Attributes["type"] = "button";

        var headerBar = new Div
        {
            Class = "flex items-center justify-between gap-2 border-b border-border-subtle pb-1.5",
            Children =
            [
                new UIText("Filter: " + col.Header) { Class = "truncate text-xs font-semibold text-foreground" },
                MakeSmallIconBtn(ArcIcons.X, "Close filter popup", CloseHeaderFilterPopup),
            ],
        };

        var tabRow = new Div
        {
            Class = "flex gap-1 rounded-[6px] bg-surface-muted p-0.5",
            Children = [tabValuesBtn, tabCondBtn],
        };

        Node bodyNode = showConditionTab
            ? BuildHeaderConditionTab(col, currentFilter)
            : BuildHeaderValuesTab(store, col, currentFilter);

        return new NodeList { headerBar, tabRow, bodyNode };
    }

    private Node BuildHeaderValuesTab(DataGridStore store, DataGridColumn col, DataGridFilter? currentFilter)
    {
        string search = _headerFilterValueSearch.Value;
        HashSet<string> draft = _headerFilterDraftValues.Value;

        int colIdx = store.IndexOfColumn(col.Key);
        var counts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        var displayByKey = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        if (colIdx >= 0)
        {
            object?[] vals = store.GetNormalizedColumn(colIdx);
            for (int r = 0; r < vals.Length; r++)
            {
                string key = DataGridSorting.TextOf(vals[r]);
                if (!counts.TryAdd(key, 1))
                {
                    counts[key]++;
                }
                else
                {
                    displayByKey[key] = key.Length == 0 ? "(Empty)" : DataGridValueFormat.Format(vals[r], col, store.Rows[r], EffectiveCulture);
                }
            }
        }

        var distinctKeys = counts.Keys
            .Where(k => string.IsNullOrEmpty(search) ||
                        displayByKey[k].Contains(search, StringComparison.OrdinalIgnoreCase) ||
                        k.Contains(search, StringComparison.OrdinalIgnoreCase))
            .OrderBy(k => k.Length == 0 ? 1 : 0)
            .ThenBy(k => displayByKey[k], StringComparer.OrdinalIgnoreCase)
            .Take(200)
            .ToList();

        var searchInput = new UIInput
        {
            Value = search,
            Placeholder = "Search values...",
            Class = "h-7 w-full rounded-control border border-border-subtle bg-surface px-2 text-xs text-foreground outline-none focus:border-accent",
            OnInput = e => _headerFilterValueSearch.Value = e.Value,
        };
        searchInput.Attributes["aria-label"] = "Search filter values";

        var selectAllBtn = new UIButton("Select all")
        {
            Class = "border-0 bg-transparent p-0 text-[11px] font-medium text-accent hover:underline cursor-pointer",
            OnClick = _ => _headerFilterDraftValues.Value = new HashSet<string>(distinctKeys, StringComparer.OrdinalIgnoreCase),
        };
        selectAllBtn.Attributes["type"] = "button";

        var clearSelBtn = new UIButton("Clear")
        {
            Class = "border-0 bg-transparent p-0 text-[11px] font-medium text-muted hover:text-foreground cursor-pointer",
            OnClick = _ => _headerFilterDraftValues.Value = new HashSet<string>(StringComparer.OrdinalIgnoreCase),
        };
        clearSelBtn.Attributes["type"] = "button";

        var listKids = new NodeList(Math.Max(1, distinctKeys.Count));
        if (distinctKeys.Count == 0)
        {
            listKids.Add(new UIText("No matching values") { Class = "px-2 py-3 text-center text-[11px] text-muted" });
        }
        else
        {
            for (int i = 0; i < distinctKeys.Count; i++)
            {
                string key = distinctKeys[i];
                string disp = displayByKey[key];
                int cnt = counts[key];
                bool isChecked = draft.Contains(key);
                listKids.Add(new Div
                {
                    Key = "hv-" + (key.Length == 0 ? "__empty__" : key),
                    Class = "flex items-center justify-between gap-2 rounded-[4px] px-1.5 py-1 hover:bg-surface-muted/70 cursor-pointer",
                    OnClick = _ =>
                    {
                        var next = new HashSet<string>(_headerFilterDraftValues.Peek(), StringComparer.OrdinalIgnoreCase);
                        if (!next.Remove(key)) next.Add(key);
                        _headerFilterDraftValues.Value = next;
                    },
                    Children =
                    [
                        new Div
                        {
                            Class = "flex min-w-0 items-center gap-2",
                            Children =
                            [
                                new Div
                                {
                                    Class = "inline-flex items-center justify-center shrink-0",
                                    OnPointerDown = e => e.StopPropagation(),
                                    OnClick = e => e.StopPropagation(),
                                    Children =
                                    [
                                        new Checkbox
                                        {
                                            Checked = isChecked,
                                            CheckedChanged = chk =>
                                            {
                                                var next = new HashSet<string>(_headerFilterDraftValues.Peek(), StringComparer.OrdinalIgnoreCase);
                                                if (chk) next.Add(key);
                                                else next.Remove(key);
                                                _headerFilterDraftValues.Value = next;
                                            },
                                        },
                                    ],
                                },
                                new UIText(disp) { Class = "truncate text-xs text-foreground" },
                            ],
                        },
                        new Span(cnt.ToString(CultureInfo.InvariantCulture)) { Class = "text-[10px] text-muted tabular-nums shrink-0" },
                    ],
                });
            }
        }

        var clearBtn = new UIButton("Reset")
        {
            Class = "h-7 rounded-control border border-border bg-surface px-2.5 text-xs text-secondary hover:text-foreground cursor-pointer",
            OnClick = _ =>
            {
                ClearColumnFilter(col.Key);
                CloseHeaderFilterPopup();
            },
        };
        clearBtn.Attributes["type"] = "button";

        var applyBtn = new UIButton("Apply")
        {
            Class = "h-7 rounded-control border-0 bg-accent px-3 text-xs font-medium text-accent-foreground hover:opacity-90 cursor-pointer",
            OnClick = _ =>
            {
                var chosen = _headerFilterDraftValues.Peek();
                if (chosen.Count == 0 || chosen.Count >= counts.Count)
                {
                    ClearColumnFilter(col.Key);
                }
                else
                {
                    var next = new Dictionary<string, DataGridFilter>(_filters.Peek(), StringComparer.Ordinal)
                    {
                        [col.Key] = new DataGridFilter(Values: chosen.ToList()),
                    };
                    CommitColumnFilters(next);
                }
                CloseHeaderFilterPopup();
            },
        };
        applyBtn.Attributes["type"] = "button";

        return new Div
        {
            Class = "flex flex-col gap-2",
            Children =
            [
                searchInput,
                new Div
                {
                    Class = "flex items-center justify-between px-0.5",
                    Children =
                    [
                        new Div { Class = "flex items-center gap-2", Children = [selectAllBtn, clearSelBtn] },
                        new UIText($"{draft.Count} selected") { Class = "text-[10px] text-muted tabular-nums" },
                    ],
                },
                new Div
                {
                    Class = "flex max-h-[180px] flex-col overflow-y-auto rounded-control border border-border-subtle bg-surface p-1",
                    Children = listKids,
                },
                new Div
                {
                    Class = "flex items-center justify-end gap-1.5 pt-0.5",
                    Children = [clearBtn, applyBtn],
                },
            ],
        };
    }

    private Node BuildHeaderConditionTab(DataGridColumn col, DataGridFilter? currentFilter)
    {
        IReadOnlyList<DataGridFilterOperator> ops = DataGridFilterRule.OperatorsFor(col.ColumnType);
        DataGridFilterOperator op1 = _headerCondOp1.Value;
        string v1 = _headerCondVal1.Value;
        string v1To = _headerCondVal1To.Value;
        DataGridFilterCombinator comb = _headerCondCombinator.Value;
        bool useSecond = _headerCondUseSecond.Value;
        DataGridFilterOperator op2 = _headerCondOp2.Value;
        string v2 = _headerCondVal2.Value;
        string v2To = _headerCondVal2To.Value;

        Node BuildOpPicker(DataGridFilterOperator selected, Action<DataGridFilterOperator> onPick)
        {
            var pills = new NodeList(ops.Count);
            for (int i = 0; i < ops.Count; i++)
            {
                DataGridFilterOperator op = ops[i];
                bool active = op == selected;
                var b = new UIButton(DataGridFilterRule.OperatorLabel(op))
                {
                    Key = "op-" + op,
                    Class = ArcDataGridParts.Cn(
                        "rounded-[4px] border px-1.5 py-0.5 text-[10px] font-medium cursor-pointer",
                        active ? "border-accent bg-accent-subtle text-accent" : "border-border-subtle bg-surface text-muted hover:text-foreground"),
                    OnClick = _ => onPick(op),
                };
                b.Attributes["type"] = "button";
                pills.Add(b);
            }
            return new Div { Class = "flex flex-wrap gap-1", Children = pills };
        }

        var val1Kids = new NodeList();
        if (op1 is not (DataGridFilterOperator.IsEmpty or DataGridFilterOperator.IsNotEmpty))
        {
            val1Kids.Add(new UIInput
            {
                Value = v1,
                Placeholder = col.ColumnType == DataGridColumnType.Date ? "yyyy-MM-dd" : "Value...",
                Class = "h-7 w-full rounded-control border border-border-subtle bg-surface px-2 text-xs text-foreground outline-none focus:border-accent",
                OnInput = e => _headerCondVal1.Value = e.Value,
            });
            if (op1 == DataGridFilterOperator.Between)
            {
                val1Kids.Add(new UIInput
                {
                    Value = v1To,
                    Placeholder = "And value...",
                    Class = "h-7 w-full rounded-control border border-border-subtle bg-surface px-2 text-xs text-foreground outline-none focus:border-accent",
                    OnInput = e => _headerCondVal1To.Value = e.Value,
                });
            }
        }

        var andBtn = new UIButton("AND")
        {
            Class = ArcDataGridParts.Cn(
                "rounded-[4px] border px-2 py-0.5 text-[10px] font-semibold cursor-pointer",
                useSecond && comb == DataGridFilterCombinator.And ? "border-accent bg-accent-subtle text-accent" : "border-border-subtle bg-surface text-muted"),
            OnClick = _ =>
            {
                _headerCondCombinator.Value = DataGridFilterCombinator.And;
                _headerCondUseSecond.Value = true;
            },
        };
        andBtn.Attributes["type"] = "button";

        var orBtn = new UIButton("OR")
        {
            Class = ArcDataGridParts.Cn(
                "rounded-[4px] border px-2 py-0.5 text-[10px] font-semibold cursor-pointer",
                useSecond && comb == DataGridFilterCombinator.Or ? "border-accent bg-accent-subtle text-accent" : "border-border-subtle bg-surface text-muted"),
            OnClick = _ =>
            {
                _headerCondCombinator.Value = DataGridFilterCombinator.Or;
                _headerCondUseSecond.Value = true;
            },
        };
        orBtn.Attributes["type"] = "button";

        var condKids = new NodeList
        {
            BuildOpPicker(op1, op => _headerCondOp1.Value = op),
        };
        if (val1Kids.Count > 0)
        {
            condKids.Add(new Div { Class = "flex flex-col gap-1", Children = val1Kids });
        }

        var combRowKids = new NodeList { andBtn, orBtn };
        if (useSecond)
        {
            var rmBtn = new UIButton("Remove 2nd")
            {
                Class = "border-0 bg-transparent p-0 text-[10px] text-muted hover:text-foreground cursor-pointer",
                OnClick = _ => _headerCondUseSecond.Value = false,
            };
            rmBtn.Attributes["type"] = "button";
            combRowKids.Add(rmBtn);
        }
        condKids.Add(new Div { Class = "flex items-center gap-1.5 pt-0.5", Children = combRowKids });

        if (useSecond)
        {
            condKids.Add(BuildOpPicker(op2, op => _headerCondOp2.Value = op));
            if (op2 is not (DataGridFilterOperator.IsEmpty or DataGridFilterOperator.IsNotEmpty))
            {
                condKids.Add(new UIInput
                {
                    Value = v2,
                    Placeholder = "Second value...",
                    Class = "h-7 w-full rounded-control border border-border-subtle bg-surface px-2 text-xs text-foreground outline-none focus:border-accent",
                    OnInput = e => _headerCondVal2.Value = e.Value,
                });
                if (op2 == DataGridFilterOperator.Between)
                {
                    condKids.Add(new UIInput
                    {
                        Value = v2To,
                        Placeholder = "And value...",
                        Class = "h-7 w-full rounded-control border border-border-subtle bg-surface px-2 text-xs text-foreground outline-none focus:border-accent",
                        OnInput = e => _headerCondVal2To.Value = e.Value,
                    });
                }
            }
        }

        var clearBtn = new UIButton("Reset")
        {
            Class = "h-7 rounded-control border border-border bg-surface px-2.5 text-xs text-secondary hover:text-foreground cursor-pointer",
            OnClick = _ =>
            {
                ClearColumnFilter(col.Key);
                CloseHeaderFilterPopup();
            },
        };
        clearBtn.Attributes["type"] = "button";

        var applyBtn = new UIButton("Apply")
        {
            Class = "h-7 rounded-control border-0 bg-accent px-3 text-xs font-medium text-accent-foreground hover:opacity-90 cursor-pointer",
            OnClick = _ =>
            {
                var rules = new List<DataGridFilterRule>();
                var r1 = new DataGridFilterRule
                {
                    ColumnKey = col.Key,
                    Operator = _headerCondOp1.Peek(),
                    Value = _headerCondVal1.Peek(),
                    ValueTo = _headerCondVal1To.Peek(),
                };
                if (r1.IsEffective) rules.Add(r1);
                if (_headerCondUseSecond.Peek())
                {
                    var r2 = new DataGridFilterRule
                    {
                        ColumnKey = col.Key,
                        Operator = _headerCondOp2.Peek(),
                        Value = _headerCondVal2.Peek(),
                        ValueTo = _headerCondVal2To.Peek(),
                    };
                    if (r2.IsEffective) rules.Add(r2);
                }

                if (rules.Count == 0)
                {
                    ClearColumnFilter(col.Key);
                }
                else
                {
                    var expr = rules.Count == 1 ? rules[0].ToExpression() : null;
                    var next = new Dictionary<string, DataGridFilter>(_filters.Peek(), StringComparer.Ordinal)
                    {
                        [col.Key] = new DataGridFilter(Expression: expr, Values: currentFilter?.Values)
                        {
                            Combinator = _headerCondCombinator.Peek(),
                            Rules = rules,
                        },
                    };
                    CommitColumnFilters(next);
                }
                CloseHeaderFilterPopup();
            },
        };
        applyBtn.Attributes["type"] = "button";

        condKids.Add(new Div { Class = "flex items-center justify-end gap-1.5 pt-0.5", Children = [clearBtn, applyBtn] });
        return new Div { Class = "flex flex-col gap-2", Children = condKids };
    }

    /// <summary>Bottom active filter panel auto-hiding when no filter, rule group, or search is active.</summary>
    private Node? BuildActiveFilterPanel(
        DataGridStore store,
        Dictionary<string, DataGridFilter> filters,
        DataGridFilterGroup filterGroup,
        string searchQuery)
    {
        bool hasSearch = !string.IsNullOrWhiteSpace(searchQuery);
        bool hasColFilters = filters.Count > 0;
        bool hasGroup = filterGroup.IsActive;
        if (!hasSearch && !hasColFilters && !hasGroup)
        {
            return null;
        }

        var chips = new NodeList();
        if (hasSearch)
        {
            string label = _searchRegex.Value ? $"Search /{searchQuery}/ ×" : $"Search: \"{searchQuery}\" ×";
            var searchChip = new UIButton(label)
            {
                Key = "fchip-search",
                Class = "h-6 rounded-pill border border-accent/35 bg-accent-subtle px-2 text-[11px] font-medium text-accent cursor-pointer",
                OnClick = _ =>
                {
                    _searchQuery.Value = string.Empty;
                    _scrollTop.Value = 0f;
                    _cachedViewKey = int.MinValue;
                    OnQueryStateChanged();
                },
            };
            searchChip.Attributes["type"] = "button";
            chips.Add(searchChip);
        }

        foreach (var (colKey, filter) in filters)
        {
            string header = store.GetColumn(colKey)?.Header ?? colKey;
            string summary;
            if (filter.Values is { Count: > 0 } vals)
            {
                summary = vals.Count <= 2 ? $"{header}: {string.Join(", ", vals)}" : $"{header}: {vals.Count} values";
            }
            else if (filter.Rules is { Count: > 0 } rules)
            {
                string combTxt = filter.Combinator == DataGridFilterCombinator.Or ? " OR " : " AND ";
                summary = string.Join(combTxt, rules.Where(static r => r.IsEffective).Select(r => r.Describe(header)));
            }
            else
            {
                summary = $"{header} {filter.Expression}";
            }

            string capturedKey = colKey;
            var chip = new UIButton(summary + " ×")
            {
                Key = "fchip-col-" + colKey,
                Class = "h-6 rounded-pill border border-border bg-surface px-2 text-[11px] font-medium text-foreground hover:bg-surface-muted cursor-pointer",
                OnClick = _ => ClearColumnFilter(capturedKey),
            };
            chip.Attributes["type"] = "button";
            chips.Add(chip);
        }

        for (int i = 0; i < filterGroup.Rules.Count; i++)
        {
            DataGridFilterRule rule = filterGroup.Rules[i];
            if (!rule.IsEffective) continue;
            int capturedIdx = i;
            string header = store.GetColumn(rule.ColumnKey)?.Header ?? rule.ColumnKey;
            string prefix = i > 0 ? (filterGroup.Combinator == DataGridFilterCombinator.Or ? "OR " : "AND ") : string.Empty;
            var rChip = new UIButton(prefix + rule.Describe(header) + " ×")
            {
                Key = "fchip-rule-" + i.ToString(CultureInfo.InvariantCulture),
                Class = "h-6 rounded-pill border border-accent/30 bg-surface px-2 text-[11px] font-medium text-foreground hover:bg-surface-muted cursor-pointer",
                OnClick = _ =>
                {
                    DataGridFilterGroup next = _filterGroup.Peek().Clone();
                    if (capturedIdx >= 0 && capturedIdx < next.Rules.Count)
                    {
                        next.Rules.RemoveAt(capturedIdx);
                    }
                    _filterGroup.Value = next;
                    _scrollTop.Value = 0f;
                    _cachedViewKey = int.MinValue;
                    NotifyLayoutChanged();
                    OnQueryStateChanged();
                },
            };
            rChip.Attributes["type"] = "button";
            chips.Add(rChip);
        }

        var editBtn = new UIButton("Edit filter")
        {
            Class = "h-6 rounded-control border border-border bg-surface px-2 text-[11px] font-medium text-foreground hover:bg-surface-muted cursor-pointer",
            OnClick = _ => OpenConditionEditor(),
        };
        editBtn.Attributes["type"] = "button";

        var saveBtn = new UIButton("Save")
        {
            Class = "h-6 rounded-control border border-border bg-surface px-2 text-[11px] font-medium text-secondary hover:text-foreground cursor-pointer",
            OnClick = _ => SaveFilterPreset(null),
        };
        saveBtn.Attributes["type"] = "button";

        var clearAllBtn = new UIButton("Clear all")
        {
            Class = "h-6 rounded-control border-0 bg-transparent px-2 text-[11px] font-medium text-danger hover:bg-danger-subtle cursor-pointer",
            OnClick = _ => ClearAllFilters(),
        };
        clearAllBtn.Attributes["type"] = "button";

        var panel = new Div
        {
            Class = "flex flex-wrap items-center justify-between gap-2 border-t border-border-subtle bg-surface-muted/35 px-3 py-1.5",
            Children =
            [
                new Div
                {
                    Class = "flex flex-wrap items-center gap-1.5 min-w-0",
                    Children = [ArcDataGridParts.Glyph(ArcIcons.Filter, "size-3 text-accent shrink-0"), .. chips],
                },
                new Div { Class = "flex items-center gap-1.5 shrink-0", Children = [editBtn, saveBtn, clearAllBtn] },
            ],
        };
        panel.Attributes["data-slot"] = "arc-datagrid-active-filters";
        panel.Attributes["aria-label"] = "Active filters";
        return panel;
    }

    private Node BuildConditionEditorDialog(DataGridStore store)
    {
        DataGridFilterGroup draft = _conditionEditorDraft.Value;
        var cols = store.Columns;

        var andBtn = new UIButton("Match ALL (AND)")
        {
            Class = ArcDataGridParts.Cn(
                "h-7 rounded-control border px-2.5 text-xs font-medium cursor-pointer",
                draft.Combinator == DataGridFilterCombinator.And ? "border-accent bg-accent-subtle text-accent" : "border-border-subtle bg-surface text-muted"),
            OnClick = _ =>
            {
                var next = draft.Clone();
                next.Combinator = DataGridFilterCombinator.And;
                _conditionEditorDraft.Value = next;
            },
        };
        andBtn.Attributes["type"] = "button";

        var orBtn = new UIButton("Match ANY (OR)")
        {
            Class = ArcDataGridParts.Cn(
                "h-7 rounded-control border px-2.5 text-xs font-medium cursor-pointer",
                draft.Combinator == DataGridFilterCombinator.Or ? "border-accent bg-accent-subtle text-accent" : "border-border-subtle bg-surface text-muted"),
            OnClick = _ =>
            {
                var next = draft.Clone();
                next.Combinator = DataGridFilterCombinator.Or;
                _conditionEditorDraft.Value = next;
            },
        };
        orBtn.Attributes["type"] = "button";

        var ruleRows = new NodeList(Math.Max(1, draft.Rules.Count));
        if (draft.Rules.Count == 0)
        {
            ruleRows.Add(new UIText("No rules yet. Click \"Add rule\" to build a compound filter.")
            {
                Class = "py-3 text-center text-xs text-muted",
            });
        }
        else
        {
            for (int i = 0; i < draft.Rules.Count; i++)
            {
                int idx = i;
                DataGridFilterRule rule = draft.Rules[i];
                DataGridColumn? col = store.GetColumn(rule.ColumnKey) ?? (cols.Count > 0 ? cols[0] : null);
                IReadOnlyList<DataGridFilterOperator> ops = DataGridFilterRule.OperatorsFor(col?.ColumnType ?? DataGridColumnType.Text);

                var colCycleBtn = new UIButton(col?.Header ?? rule.ColumnKey)
                {
                    Class = "h-7 min-w-[110px] rounded-control border border-border-subtle bg-surface px-2 text-left text-xs font-medium text-foreground truncate cursor-pointer",
                    OnClick = _ =>
                    {
                        if (cols.Count == 0) return;
                        int cur = store.IndexOfColumn(rule.ColumnKey);
                        int nextIdx = (cur + 1) % cols.Count;
                        var nextGroup = draft.Clone();
                        nextGroup.Rules[idx] = rule with { ColumnKey = cols[nextIdx].Key };
                        _conditionEditorDraft.Value = nextGroup;
                    },
                };
                colCycleBtn.Attributes["type"] = "button";
                colCycleBtn.Attributes["title"] = "Click to cycle column";

                var opCycleBtn = new UIButton(DataGridFilterRule.OperatorLabel(rule.Operator))
                {
                    Class = "h-7 min-w-[125px] rounded-control border border-border-subtle bg-surface px-2 text-left text-xs text-secondary truncate cursor-pointer",
                    OnClick = _ =>
                    {
                        int curOp = -1;
                        for (int k = 0; k < ops.Count; k++)
                        {
                            if (ops[k] == rule.Operator) { curOp = k; break; }
                        }
                        DataGridFilterOperator nextOp = ops[(curOp + 1) % ops.Count];
                        var nextGroup = draft.Clone();
                        nextGroup.Rules[idx] = rule with { Operator = nextOp };
                        _conditionEditorDraft.Value = nextGroup;
                    },
                };
                opCycleBtn.Attributes["type"] = "button";
                opCycleBtn.Attributes["title"] = "Click to cycle operator";

                var inputs = new NodeList { colCycleBtn, opCycleBtn };
                if (rule.Operator is not (DataGridFilterOperator.IsEmpty or DataGridFilterOperator.IsNotEmpty))
                {
                    inputs.Add(new UIInput
                    {
                        Value = rule.Value ?? string.Empty,
                        Placeholder = "Value...",
                        Class = "h-7 flex-1 min-w-[100px] rounded-control border border-border-subtle bg-surface px-2 text-xs text-foreground outline-none focus:border-accent",
                        OnInput = e =>
                        {
                            var nextGroup = draft.Clone();
                            nextGroup.Rules[idx] = rule with { Value = e.Value };
                            _conditionEditorDraft.Value = nextGroup;
                        },
                    });
                    if (rule.Operator == DataGridFilterOperator.Between)
                    {
                        inputs.Add(new UIInput
                        {
                            Value = rule.ValueTo ?? string.Empty,
                            Placeholder = "And...",
                            Class = "h-7 w-[90px] rounded-control border border-border-subtle bg-surface px-2 text-xs text-foreground outline-none focus:border-accent",
                            OnInput = e =>
                            {
                                var nextGroup = draft.Clone();
                                nextGroup.Rules[idx] = rule with { ValueTo = e.Value };
                                _conditionEditorDraft.Value = nextGroup;
                            },
                        });
                    }
                }

                inputs.Add(MakeSmallIconBtn(ArcIcons.Trash2, "Remove rule", () =>
                {
                    var nextGroup = draft.Clone();
                    if (idx < nextGroup.Rules.Count) nextGroup.Rules.RemoveAt(idx);
                    _conditionEditorDraft.Value = nextGroup;
                }));

                ruleRows.Add(new Div
                {
                    Key = "ed-rule-" + i.ToString(CultureInfo.InvariantCulture),
                    Class = "flex flex-wrap items-center gap-1.5 rounded-control border border-border-subtle/70 bg-surface-muted/35 p-1.5",
                    Children = inputs,
                });
            }
        }

        var addRuleBtn = new UIButton("+ Add rule")
        {
            Class = "h-7 rounded-control border border-border bg-surface px-2.5 text-xs font-medium text-foreground hover:bg-surface-muted cursor-pointer",
            OnClick = _ =>
            {
                if (cols.Count == 0) return;
                var nextGroup = draft.Clone();
                nextGroup.Rules.Add(new DataGridFilterRule
                {
                    ColumnKey = cols[0].Key,
                    Operator = DataGridFilterRule.OperatorsFor(cols[0].ColumnType)[0],
                    Value = string.Empty,
                });
                _conditionEditorDraft.Value = nextGroup;
            },
        };
        addRuleBtn.Attributes["type"] = "button";

        var clearBtn = new UIButton("Clear all")
        {
            Class = "h-7 rounded-control border-0 bg-transparent px-2.5 text-xs font-medium text-danger hover:bg-danger-subtle cursor-pointer",
            OnClick = _ =>
            {
                _conditionEditorDraft.Value = new DataGridFilterGroup();
                _filterGroup.Value = new DataGridFilterGroup();
                _conditionEditorOpen.Value = false;
                _cachedViewKey = int.MinValue;
                NotifyLayoutChanged();
                OnQueryStateChanged();
            },
        };
        clearBtn.Attributes["type"] = "button";

        var applyBtn = new UIButton("Apply filters")
        {
            Class = "h-7 rounded-control border-0 bg-accent px-3 text-xs font-medium text-accent-foreground hover:opacity-90 cursor-pointer",
            OnClick = _ =>
            {
                _filterGroup.Value = _conditionEditorDraft.Peek().Clone();
                PushRecentFilter();
                _conditionEditorOpen.Value = false;
                _scrollTop.Value = 0f;
                _cachedViewKey = int.MinValue;
                NotifyLayoutChanged();
                OnQueryStateChanged();
            },
        };
        applyBtn.Attributes["type"] = "button";

        var modal = new Div
        {
            Class = "flex w-full max-w-[600px] flex-col gap-3 rounded-panel border border-border bg-surface-raised p-4 shadow-floating",
            OnClick = e => e.StopPropagation(),
            Children =
            [
                new Div
                {
                    Class = "flex items-center justify-between border-b border-border-subtle pb-2",
                    Children =
                    [
                        new UIText("Filter condition builder") { Class = "text-sm font-semibold text-foreground" },
                        MakeSmallIconBtn(ArcIcons.X, "Close condition builder", () => _conditionEditorOpen.Value = false),
                    ],
                },
                new Div { Class = "flex items-center gap-2", Children = [andBtn, orBtn] },
                new Div { Class = "flex max-h-[260px] flex-col gap-1.5 overflow-y-auto", Children = ruleRows },
                new Div
                {
                    Class = "flex items-center justify-between border-t border-border-subtle pt-2",
                    Children =
                    [
                        addRuleBtn,
                        new Div { Class = "flex items-center gap-1.5", Children = [clearBtn, applyBtn] },
                    ],
                },
            ],
        };

        var overlay = new Div
        {
            Class = "absolute inset-0 z-50 flex items-center justify-center bg-scrim/40 p-4",
            OnClick = _ => _conditionEditorOpen.Value = false,
            Children = [modal],
        };
        overlay.Attributes["role"] = "dialog";
        overlay.Attributes["aria-modal"] = "true";
        overlay.Attributes["data-slot"] = "arc-datagrid-condition-editor";
        return overlay;
    }

    private NodeList BuildFilterHistoryMenuItems()
    {
        List<DataGridFilterPreset> history = _filterHistory.Value;
        var items = new NodeList();
        if (history.Count == 0)
        {
            items.Add(new UIText("No recent or saved filters") { Class = "px-2 py-3 text-center text-xs text-muted" });
        }
        else
        {
            for (int i = 0; i < history.Count; i++)
            {
                DataGridFilterPreset preset = history[i];
                string pid = preset.Id;
                var applyBtn = new UIButton
                {
                    Class = "flex flex-1 min-w-0 flex-col items-start gap-0.5 border-0 bg-transparent text-left cursor-pointer",
                    OnClick = _ => ApplyFilterPreset(preset),
                    Children =
                    [
                        new UIText(preset.Name) { Class = "truncate text-xs font-medium text-foreground" },
                        new UIText(preset.Summary) { Class = "truncate text-[10px] text-muted" },
                    ],
                };
                applyBtn.Attributes["type"] = "button";

                var rmBtn = MakeSmallIconBtn(ArcIcons.X, "Remove filter preset", () => RemoveFilterPreset(pid));
                items.Add(new Div
                {
                    Key = "fhist-" + preset.Id,
                    Class = "flex items-center justify-between gap-1 rounded-[5px] px-2 py-1 hover:bg-surface-muted/70",
                    Children = [applyBtn, rmBtn],
                });
            }
        }

        var saveCurBtn = new UIButton("Save current filter")
        {
            Class = "flex-1 h-7 rounded-control border border-border bg-surface px-2 text-[11px] font-medium text-foreground hover:bg-surface-muted cursor-pointer",
            OnClick = _ => SaveFilterPreset(null),
        };
        saveCurBtn.Attributes["type"] = "button";

        var clearBtn = new UIButton("Clear history")
        {
            Class = "h-7 rounded-control border-0 bg-transparent px-2 text-[11px] font-medium text-danger hover:bg-danger-subtle cursor-pointer",
            OnClick = _ => ClearFilterHistory(),
        };
        clearBtn.Attributes["type"] = "button";

        return new NodeList
        {
            new UIText("Filter history & presets") { Class = "px-1 text-[11px] font-semibold text-secondary" },
            new Div { Class = "flex max-h-[210px] flex-col overflow-y-auto", Children = items },
            new Div { Class = "flex items-center gap-1.5 border-t border-border-subtle pt-1.5", Children = [saveCurBtn, clearBtn] },
        };
    }

    private void OpenHeaderFilterPopup(DataGridColumn col, Dictionary<string, DataGridFilter> filters, bool forceOpen = false)
    {
        if (!forceOpen && string.Equals(_openFilterColKey.Peek(), col.Key, StringComparison.Ordinal))
        {
            CloseHeaderFilterPopup();
            return;
        }
        _openFilterColKey.Value = col.Key;
        _headerFilterValueSearch.Value = string.Empty;
        _columnsMenuOpen.Value = false;
        _groupMenuOpen.Value = false;
        _exportMenuOpen.Value = false;
        _historyMenuOpen.Value = false;
        _aggMenuTarget.Value = null;

        if (filters.TryGetValue(col.Key, out DataGridFilter? existing))
        {
            _headerFilterDraftValues.Value = existing.Values is { Count: > 0 } vals
                ? new HashSet<string>(vals, StringComparer.OrdinalIgnoreCase)
                : new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            if (existing.Rules is { Count: > 0 } rules)
            {
                _headerFilterTab.Value = 1;
                _headerCondCombinator.Value = existing.Combinator;
                _headerCondOp1.Value = rules[0].Operator;
                _headerCondVal1.Value = rules[0].Value ?? string.Empty;
                _headerCondVal1To.Value = rules[0].ValueTo ?? string.Empty;
                if (rules.Count > 1)
                {
                    _headerCondUseSecond.Value = true;
                    _headerCondOp2.Value = rules[1].Operator;
                    _headerCondVal2.Value = rules[1].Value ?? string.Empty;
                    _headerCondVal2To.Value = rules[1].ValueTo ?? string.Empty;
                }
                else
                {
                    _headerCondUseSecond.Value = false;
                }
            }
            else
            {
                _headerFilterTab.Value = existing.Values is { Count: > 0 } ? 0 : 1;
                _headerCondOp1.Value = DataGridFilterRule.OperatorsFor(col.ColumnType)[0];
                _headerCondVal1.Value = existing.Expression ?? string.Empty;
                _headerCondVal1To.Value = string.Empty;
                _headerCondUseSecond.Value = false;
            }
        }
        else
        {
            _headerFilterTab.Value = 0;
            _headerFilterDraftValues.Value = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            _headerCondOp1.Value = DataGridFilterRule.OperatorsFor(col.ColumnType)[0];
            _headerCondVal1.Value = string.Empty;
            _headerCondVal1To.Value = string.Empty;
            _headerCondUseSecond.Value = false;
        }
    }

    private void CloseHeaderFilterPopup() => _openFilterColKey.Value = null;

    private void ClearColumnFilter(string colKey)
    {
        var next = new Dictionary<string, DataGridFilter>(_filters.Peek(), StringComparer.Ordinal);
        if (next.Remove(colKey))
        {
            CommitColumnFilters(next);
        }
    }

    private void CommitColumnFilters(Dictionary<string, DataGridFilter> next)
    {
        _filters.Value = next;
        PushRecentFilter();
        _scrollTop.Value = 0f;
        _cachedViewKey = int.MinValue;
        NotifyLayoutChanged();
        OnQueryStateChanged();
    }

    public void ClearAllFilters()
    {
        _filters.Value = new Dictionary<string, DataGridFilter>(StringComparer.Ordinal);
        _filterGroup.Value = new DataGridFilterGroup();
        _searchQuery.Value = string.Empty;
        _scrollTop.Value = 0f;
        _cachedViewKey = int.MinValue;
        NotifyLayoutChanged();
        OnQueryStateChanged();
    }

    public void OpenConditionEditor()
    {
        _conditionEditorDraft.Value = _filterGroup.Peek().Clone();
        _conditionEditorOpen.Value = true;
        _columnsMenuOpen.Value = false;
        _groupMenuOpen.Value = false;
        _exportMenuOpen.Value = false;
        _historyMenuOpen.Value = false;
    }

    private void PushRecentFilter()
    {
        var curFilters = _filters.Peek();
        var curGroup = _filterGroup.Peek();
        string q = _searchQuery.Peek();
        if (curFilters.Count == 0 && !curGroup.IsActive && string.IsNullOrWhiteSpace(q))
        {
            return;
        }

        var preset = new DataGridFilterPreset
        {
            Id = ArcDataGridParts.NextId("flt"),
            Name = $"Recent {DateTime.Now:HH:mm:ss}",
            SearchQuery = q,
            SearchRegex = _searchRegex.Peek(),
            Filters = new Dictionary<string, DataGridFilter>(curFilters, StringComparer.Ordinal),
            FilterGroup = curGroup.IsActive ? curGroup.Clone() : null,
            IsSaved = false,
            TimestampUtc = DateTime.UtcNow,
        };

        var next = new List<DataGridFilterPreset>(_filterHistory.Peek());
        // Deduplicate by summary for recent entries
        next.RemoveAll(p => !p.IsSaved && string.Equals(p.Summary, preset.Summary, StringComparison.Ordinal));
        next.Insert(0, preset);
        if (next.Count > 15) next.RemoveRange(15, next.Count - 15);
        _filterHistory.Value = next;
    }

    public void SaveFilterPreset(string? name)
    {
        var curFilters = _filters.Peek();
        var curGroup = _filterGroup.Peek();
        string q = _searchQuery.Peek();
        if (curFilters.Count == 0 && !curGroup.IsActive && string.IsNullOrWhiteSpace(q))
        {
            return;
        }

        var next = new List<DataGridFilterPreset>(_filterHistory.Peek());
        int savedCount = next.Count(static p => p.IsSaved) + 1;
        next.Insert(0, new DataGridFilterPreset
        {
            Id = ArcDataGridParts.NextId("preset"),
            Name = string.IsNullOrWhiteSpace(name) ? $"Saved filter #{savedCount}" : name,
            SearchQuery = q,
            SearchRegex = _searchRegex.Peek(),
            Filters = new Dictionary<string, DataGridFilter>(curFilters, StringComparer.Ordinal),
            FilterGroup = curGroup.IsActive ? curGroup.Clone() : null,
            IsSaved = true,
            TimestampUtc = DateTime.UtcNow,
        });
        _filterHistory.Value = next;
        _statusMessage.Value = "Saved filter preset";
    }

    private void ApplyFilterPreset(DataGridFilterPreset preset)
    {
        _searchQuery.Value = preset.SearchQuery;
        _searchRegex.Value = preset.SearchRegex;
        _filters.Value = new Dictionary<string, DataGridFilter>(preset.Filters, StringComparer.Ordinal);
        _filterGroup.Value = preset.FilterGroup?.Clone() ?? new DataGridFilterGroup();
        _historyMenuOpen.Value = false;
        _scrollTop.Value = 0f;
        _cachedViewKey = int.MinValue;
        NotifyLayoutChanged();
        OnQueryStateChanged();
    }

    private void RemoveFilterPreset(string id)
    {
        var next = new List<DataGridFilterPreset>(_filterHistory.Peek());
        next.RemoveAll(p => string.Equals(p.Id, id, StringComparison.Ordinal));
        _filterHistory.Value = next;
    }

    public void ClearFilterHistory()
    {
        _filterHistory.Value = new List<DataGridFilterPreset>();
        _statusMessage.Value = "Cleared filter history";
    }
}
