using System;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIInput = AwAUI.UI.Input;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Spreadsheet;

public sealed partial class Spreadsheet
{
    private Node BuildFormulaBar(
        SpreadsheetSheet sheet,
        bool editing,
        bool editingInBar,
        string editDraft,
        bool nameBoxFocused,
        string nameBoxDraft)
    {
        string addressDisplay = _selection.FormatAddress(sheet);
        string formulaValue = editing ? editDraft : sheet.GetRawInput(_selection.ActiveCell.Row, _selection.ActiveCell.Column);
        bool cellLocked = ReadOnly || sheet.IsCellReadOnly(_selection.ActiveCell.Row, _selection.ActiveCell.Column);

        var nameBox = new UIInput
        {
            Value = nameBoxFocused ? nameBoxDraft : addressDisplay,
            Class = "h-6 w-[78px] min-w-0 shrink-0 rounded-control border border-border-subtle bg-surface px-1.5 font-mono text-xs font-medium text-foreground tabular-nums outline-none focus:border-accent",
            OnFocus = _ =>
            {
                _nameBoxDraft.Value = addressDisplay;
                _nameBoxFocused.Value = true;
            },
            OnInput = e => _nameBoxDraft.Value = e.Value,
            OnBlur = _ => _nameBoxFocused.Value = false,
            OnKeyDown = e =>
            {
                if (e.Key == "Enter")
                {
                    e.PreventDefault();
                    NavigateFromNameBox(_nameBoxDraft.Peek());
                    _nameBoxFocused.Value = false;
                    _viewportRef.Current?.Focus();
                }
                else if (e.Key == "Escape")
                {
                    e.PreventDefault();
                    _nameBoxFocused.Value = false;
                    _viewportRef.Current?.Focus();
                }
            },
        };
        nameBox.Attributes["aria-label"] = "Active cell address";
        nameBox.Attributes["data-slot"] = "arc-spreadsheet-namebox";

        var fxBadge = new Span("fx")
        {
            Class = "flex h-6 w-7 shrink-0 items-center justify-center border-r border-border-subtle font-serif text-xs font-semibold italic text-muted select-none",
        };
        fxBadge.Attributes["aria-hidden"] = "true";

        var formulaInput = new UIInput
        {
            Value = formulaValue,
            Placeholder = cellLocked ? "Read-only cell" : "Enter value or formula (=SUM(A1:A5))",
            Disabled = cellLocked,
            Class = "h-6 flex-1 min-w-0 bg-transparent px-2 font-mono text-xs text-foreground placeholder:text-muted/70 outline-none",
            OnFocus = _ =>
            {
                if (!cellLocked && !_editing.Peek())
                {
                    _editDraft.Value = sheet.GetRawInput(_selection.ActiveCell.Row, _selection.ActiveCell.Column);
                    _editingInFormulaBar.Value = true;
                    _editing.Value = true;
                }
            },
            OnInput = e =>
            {
                if (cellLocked) return;
                if (!_editing.Peek())
                {
                    _editingInFormulaBar.Value = true;
                    _editing.Value = true;
                }
                _editDraft.Value = e.Value;
            },
            OnKeyDown = e =>
            {
                if (e.Key == "Enter")
                {
                    e.PreventDefault();
                    CommitEdit(moveDown: true);
                    _viewportRef.Current?.Focus();
                }
                else if (e.Key == "Tab")
                {
                    e.PreventDefault();
                    CommitEdit(moveRight: (e.Modifiers & AwAUI.Platform.KeyModifiers.Shift) == 0,
                               moveLeft: (e.Modifiers & AwAUI.Platform.KeyModifiers.Shift) != 0);
                    _viewportRef.Current?.Focus();
                }
                else if (e.Key == "Escape")
                {
                    e.PreventDefault();
                    CancelEdit();
                    _viewportRef.Current?.Focus();
                }
            },
        };
        formulaInput.Attributes["aria-label"] = "Formula bar";
        formulaInput.Attributes["data-slot"] = "arc-spreadsheet-formula-input";

        var barKids = new NodeList { nameBox };
        if (editing && editingInBar)
        {
            barKids.Add(MakeToolBtn(ArcIcons.X, "Cancel edit (Escape)", CancelEdit));
            barKids.Add(MakeToolBtn(ArcIcons.Check, "Commit edit (Enter)", () => CommitEdit()));
        }
        else if (editing)
        {
            barKids.Add(new UIText("Editing") { Class = "text-[10px] font-medium text-accent shrink-0 px-1" });
        }

        barKids.Add(new Div
        {
            Class = "flex h-7 flex-1 min-w-0 items-center overflow-hidden rounded-control border border-border-subtle bg-surface focus-within:border-accent transition-colors",
            Children = [fxBadge, formulaInput],
        });

        var bar = new Div
        {
            Class = "flex h-[34px] items-center gap-2 border-b border-border-subtle bg-surface-muted/20 px-2.5",
            Children = barKids,
        };
        bar.Attributes["data-slot"] = "arc-spreadsheet-formulabar";
        return bar;
    }

    private void NavigateFromNameBox(string raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return;
        string trimmed = raw.Trim();

        int bang = trimmed.IndexOf('!');
        SpreadsheetSheet sheet = ActiveSheet;
        string targetRef = trimmed;
        if (bang > 0)
        {
            string sheetToken = trimmed[..bang].Trim().Trim('\'').Replace("''", "'", StringComparison.Ordinal);
            if (ActiveWorkbook.GetSheetByName(sheetToken) is { } found)
            {
                ActiveWorkbook.SwitchSheet(found.Id);
                sheet = found;
            }
            targetRef = trimmed[(bang + 1)..];
        }

        if (SpreadsheetRange.TryParse(targetRef.AsSpan(), out SpreadsheetRange range))
        {
            _selection.SelectRange(sheet, range);
            // JumpTo clamps against the previous sheet until the new grid has been laid out.
            if (ReferenceEquals(sheet, _cachedSheet))
                RevealCell(sheet, _selection.ActiveCell);
            else
                Root?.RequestAfterLayout(() =>
                {
                    if (IsMounted && ReferenceEquals(sheet, ActiveSheet))
                        RevealCell(sheet, _selection.ActiveCell);
                });
            OnSelectionChanged?.Invoke(_selection);
            BumpRevision();
        }
    }
}
