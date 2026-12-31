using System;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIInput = AwAUI.UI.Input;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Spreadsheet;

public sealed partial class Spreadsheet
{
    private Node BuildSheetTabs(SpreadsheetWorkbook wb, string? renamingSheetId, string renameDraft)
    {
        var tabs = new NodeList();

        var addBtn = new UIButton
        {
            Class = "arc-ss-btn inline-flex h-6 w-6 shrink-0 items-center justify-center rounded-control border border-transparent bg-transparent text-secondary hover:bg-surface-muted hover:text-foreground cursor-pointer",
            OnClick = _ =>
            {
                CancelEdit();
                SpreadsheetSheet created = wb.AddSheet();
                _viewportRef.Current?.ScrollController.JumpTo(0, 0);
                _selection.SelectCell(created, 0, 0);
                _statusMessage.Value = $"Added {created.Name}";
            },
            Children = [ArcSpreadsheetParts.Glyph(ArcIcons.Plus, "size-3.5")],
        };
        addBtn.Attributes["type"] = "button";
        addBtn.Attributes["aria-label"] = "Add sheet";
        addBtn.Attributes["title"] = "Add sheet";
        tabs.Add(addBtn);

        for (int i = 0; i < wb.Sheets.Count; i++)
        {
            SpreadsheetSheet sh = wb.Sheets[i];
            int idx = i;
            bool isActive = i == wb.ActiveSheetIndex;
            bool isRenaming = string.Equals(renamingSheetId, sh.Id, StringComparison.Ordinal);

            if (isRenaming)
            {
                var input = new UIInput
                {
                    Value = renameDraft,
                    Class = "h-6 w-28 rounded-control border border-accent bg-surface px-1.5 text-xs text-foreground outline-none",
                    OnInput = e => _renameDraft.Value = e.Value,
                    OnKeyDown = e =>
                    {
                        if (e.Key == "Enter")
                        {
                            e.PreventDefault();
                            CommitSheetRename(wb, sh);
                        }
                        else if (e.Key == "Escape")
                        {
                            e.PreventDefault();
                            _renamingSheetId.Value = null;
                        }
                    },
                    OnBlur = _ => CommitSheetRename(wb, sh),
                };
                input.Attributes["aria-label"] = $"Rename sheet {sh.Name}";
                tabs.Add(input);
                continue;
            }

            var tabKids = new NodeList { new UIText(sh.Name) };
            if (isActive && wb.Sheets.Count > 1 && !ReadOnly)
            {
                var delBtn = new UIButton
                {
                    Class = "ml-1 inline-flex size-4 items-center justify-center rounded-control border-0 bg-transparent text-muted hover:bg-danger-subtle hover:text-danger cursor-pointer",
                    OnClick = e =>
                    {
                        e.StopPropagation();
                        CancelEdit();
                        if (wb.DeleteSheet(sh))
                        {
                            _selection.Clamp(wb.ActiveSheet);
                            _statusMessage.Value = $"Deleted {sh.Name}";
                        }
                    },
                    Children = [ArcSpreadsheetParts.Glyph(ArcIcons.X, "size-2.5")],
                };
                delBtn.Attributes["type"] = "button";
                delBtn.Attributes["aria-label"] = $"Delete sheet {sh.Name}";
                tabKids.Add(delBtn);
            }

            var tabBtn = new UIButton
            {
                Class = isActive
                    ? "arc-ss-btn inline-flex h-6 shrink-0 items-center gap-0.5 rounded-t-control border border-b-0 border-border bg-surface px-2.5 text-xs font-medium text-accent cursor-pointer"
                    : "arc-ss-btn inline-flex h-6 shrink-0 items-center gap-0.5 rounded-t-control border border-transparent bg-transparent px-2.5 text-xs text-secondary hover:bg-surface-muted hover:text-foreground cursor-pointer",
                Style = sh.TabColor is not null ? $"border-top: 2px solid {sh.TabColor};" : null,
                OnClick = _ =>
                {
                    if (wb.ActiveSheetIndex == idx)
                    {
                        if (!ReadOnly)
                        {
                            double nowMs = Root?.Clock is { } clk ? clk.Now.TotalMilliseconds : Environment.TickCount64;
                            if (_lastClickAddr is { Row: -1 } prev && prev.Column == idx && (nowMs - _lastClickMs) < 380.0)
                            {
                                _renameDraft.Value = sh.Name;
                                _renamingSheetId.Value = sh.Id;
                            }
                            _lastClickMs = nowMs;
                            _lastClickAddr = new SpreadsheetAddress(-1, idx);
                        }
                        return;
                    }
                    CancelEdit();
                    _listDropdownOpen.Value = false;
                    _validationAlert.Value = null;
                    wb.ActiveSheetIndex = idx;
                    _viewportRef.Current?.ScrollController.JumpTo(0, 0);
                    _selection.Clamp(wb.ActiveSheet);
                    OnSelectionChanged?.Invoke(_selection);
                },
                Children = tabKids,
            };
            tabBtn.Attributes["type"] = "button";
            tabBtn.Attributes["role"] = "tab";
            tabBtn.Attributes["aria-selected"] = isActive ? "true" : "false";
            tabBtn.Attributes["data-sheet-name"] = sh.Name;
            tabs.Add(tabBtn);
        }

        // Reorder active sheet buttons
        var reorderKids = new NodeList();
        if (wb.Sheets.Count > 1 && !ReadOnly)
        {
            var leftBtn = MakeToolBtn(ArcIcons.ChevronLeft, "Move sheet left", () => wb.MoveSheet(wb.ActiveSheetIndex, wb.ActiveSheetIndex - 1), disabled: wb.ActiveSheetIndex == 0);
            var rightBtn = MakeToolBtn(ArcIcons.ChevronRight, "Move sheet right", () => wb.MoveSheet(wb.ActiveSheetIndex, wb.ActiveSheetIndex + 1), disabled: wb.ActiveSheetIndex >= wb.Sheets.Count - 1);
            reorderKids.Add(leftBtn);
            reorderKids.Add(rightBtn);
        }

        var bar = new Div
        {
            Class = "flex h-8 items-center justify-between gap-2 border-t border-border-subtle bg-surface-muted/45 px-2",
            Children =
            [
                new Div { Class = "flex items-center gap-1 overflow-x-auto min-w-0", Children = tabs },
                new Div { Class = "flex items-center gap-0.5 shrink-0", Children = reorderKids },
            ],
        };
        bar.Attributes["role"] = "tablist";
        bar.Attributes["aria-label"] = "Worksheets";
        bar.Attributes["data-slot"] = "arc-spreadsheet-sheettabs";
        return bar;
    }

    private void CommitSheetRename(SpreadsheetWorkbook wb, SpreadsheetSheet sheet)
    {
        string draft = _renameDraft.Peek();
        _renamingSheetId.Value = null;
        if (!string.Equals(draft.Trim(), sheet.Name, StringComparison.Ordinal))
        {
            if (wb.RenameSheet(sheet, draft, out string? error))
            {
                _statusMessage.Value = $"Renamed to {sheet.Name}";
            }
            else if (error is not null)
            {
                _statusMessage.Value = error;
            }
        }
    }
}
