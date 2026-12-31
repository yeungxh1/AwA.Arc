using System;
using System.Collections.Immutable;
using System.Globalization;
using AwA.Arc;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Platform;
using AwAUI.Text;
using AwAUI.UI;

namespace AwA.Arc.RichTextEditor;

internal sealed partial class RichTextEditorSurface
{
    /* ----------------------------------------------------------------------------------------------------------
     * Pointer Interaction (Click, Drag Selection, Double/Triple Click, Task Toggle, Code Header, Table Resize)
     * -------------------------------------------------------------------------------------------------------- */

    public void HandlePointerDown(PointerEvent e)
    {
        if (e.Button != PointerButtons.Left) return;

        var local = ToLocal(e);
        EnsureLayout(_element?.TextEngine ?? _lastTextEngine, GetCurrentWidth());
        _element?.Focus(new FocusOptions { Origin = FocusOrigin.Pointer, PreventScroll = true });
        _isFocused = true;
        _preferredCaretX = null;

        // 1. Check code block interactive header (Copy button & Language picker)
        for (int i = 0; i < _views.Count; i++)
        {
            var v = _views[i];
            if (v.Block.Kind != RichTextBlockKind.CodeBlock) continue;
            if (v.CodeCopyRect.Contains(local))
            {
                e.PreventDefault();
                CopyCodeBlock(v.Block);
                return;
            }
            if (!_owner.ReadOnly && v.CodeLangRect.Contains(local))
            {
                e.PreventDefault();
                _owner.ToggleCodeLanguagePicker(i);
                return;
            }
        }

        // 2. Check task list checkbox click
        if (!_owner.ReadOnly)
        {
            for (int i = 0; i < _views.Count; i++)
            {
                var v = _views[i];
                if (v.Block.Kind == RichTextBlockKind.TaskListItem && ExpandRect(v.TaskCheckRect, 4f).Contains(local))
                {
                    e.PreventDefault();
                    _activeTableCell = null;
                    Engine.ToggleTaskChecked(i);
                    _owner.DismissTransientPopovers();
                    return;
                }
            }
        }

        // 3. Check table column resize border hit
        if (!_owner.ReadOnly && TryHitTableColumnBorder(local, out int tBlockIdx, out int borderIdx, out float[] widths))
        {
            e.PreventDefault();
            _columnDrag = (tBlockIdx, borderIdx, local.X, (float[])widths.Clone());
            _owner.DismissTransientPopovers();
            InvalidatePaint();
            return;
        }

        // 4. Check table cell click
        if (TryHitTableCell(local, out int tableBlockIdx, out int row, out int col, out int cellOffset))
        {
            e.PreventDefault();
            _owner.DismissTransientPopovers();
            Engine.SetCaret(tableBlockIdx, 0);
            bool shift = (e.Modifiers & KeyModifiers.Shift) != 0;
            if (shift && _activeTableCell is { } existing && existing.BlockIndex == tableBlockIdx && existing.Row == row && existing.Col == col)
            {
                _activeTableCell = existing with { FocusOffset = cellOffset };
            }
            else
            {
                _activeTableCell = new TableCellCaret(tableBlockIdx, row, col, cellOffset, cellOffset);
                _isDraggingTableCellSelection = true;
                _element?.SetPointerCapture(e.PointerId);
            }
            _owner.NotifyOverlayStateChanged();
            ResetCaretBlink();
            return;
        }

        // 5. Regular textual / atomic block hit test
        _activeTableCell = null;
        _owner.DismissTransientPopovers();
        var hitPos = HitTestPosition(local);

        long now = Environment.TickCount64;
        float dxClick = local.X - _lastClickPoint.X;
        float dyClick = local.Y - _lastClickPoint.Y;
        float dist = MathF.Sqrt(dxClick * dxClick + dyClick * dyClick);
        if (now - _lastClickTick <= 420 && dist <= 8f)
        {
            _clickCount = (_clickCount % 3) + 1;
        }
        else
        {
            _clickCount = 1;
        }
        _lastClickTick = now;
        _lastClickPoint = local;

        if (_clickCount == 2)
        {
            Engine.SelectWordAt(hitPos.BlockIndex, hitPos.Offset);
            _isDraggingSelection = false;
            _owner.NotifyOverlayStateChanged();
            ResetCaretBlink();
            return;
        }
        if (_clickCount == 3)
        {
            Engine.SelectBlock(hitPos.BlockIndex);
            _isDraggingSelection = false;
            _owner.NotifyOverlayStateChanged();
            ResetCaretBlink();
            return;
        }

        bool extend = (e.Modifiers & KeyModifiers.Shift) != 0;
        if (extend)
        {
            Engine.SetSelection(new RichTextSelection(Engine.Selection.Anchor, hitPos));
            _dragAnchor = Engine.Selection.Anchor;
        }
        else
        {
            Engine.SetSelection(RichTextSelection.Caret(hitPos));
            _dragAnchor = hitPos;
        }
        _isDraggingSelection = true;
        _element?.SetPointerCapture(e.PointerId);
        _owner.NotifyOverlayStateChanged();
        ResetCaretBlink();
    }

    public void HandlePointerMove(PointerEvent e)
    {
        var local = ToLocal(e);

        if (_columnDrag is { } drag)
        {
            float dx = local.X - drag.StartX;
            var block = Engine.Blocks[drag.BlockIndex];
            int leftCol = drag.BorderIndex - 1;
            int rightCol = drag.BorderIndex;
            float pairSum = drag.StartWidths[leftCol] + drag.StartWidths[rightCol];
            float newLeft = Math.Clamp(drag.StartWidths[leftCol] + dx, MinColumnWidth, MathF.Max(MinColumnWidth, pairSum - MinColumnWidth));
            float newRight = pairSum - newLeft;

            float totalW = 0f;
            var updated = (float[])drag.StartWidths.Clone();
            updated[leftCol] = newLeft;
            updated[rightCol] = newRight;
            for (int c = 0; c < updated.Length; c++) totalW += updated[c];

            var ratios = new float[updated.Length];
            for (int c = 0; c < updated.Length; c++) ratios[c] = totalW > 0f ? updated[c] / totalW : 1f / updated.Length;
            _customTableColumnRatios[block.Id] = ratios;
            InvalidateLayout();
            return;
        }

        if (_isDraggingTableCellSelection && _activeTableCell is { } tc)
        {
            if ((e.Buttons & PointerButtons.Left) == 0)
            {
                _isDraggingTableCellSelection = false;
                return;
            }
            if (TryHitTableCell(local, out int bIdx, out int r, out int c, out int offset) &&
                bIdx == tc.BlockIndex && r == tc.Row && c == tc.Col)
            {
                if (tc.FocusOffset != offset)
                {
                    _activeTableCell = tc with { FocusOffset = offset };
                    InvalidatePaint();
                }
            }
            return;
        }

        if (_isDraggingSelection)
        {
            if ((e.Buttons & PointerButtons.Left) == 0)
            {
                _isDraggingSelection = false;
                return;
            }
            var pos = HitTestPosition(local);
            var nextSel = new RichTextSelection(_dragAnchor, pos);
            if (nextSel != Engine.Selection)
            {
                Engine.SetSelection(nextSel);
                InvalidatePaint();
            }
            return;
        }

        // Track hovered block for left-gutter handle with diagonal-aim stabilization
        TrackPointerHover(local);
    }

    public void HandlePointerUp(PointerEvent e)
    {
        bool wasDragging = _isDraggingSelection || _isDraggingTableCellSelection || _columnDrag is not null;
        _isDraggingSelection = false;
        _isDraggingTableCellSelection = false;
        _columnDrag = null;
        if (wasDragging)
        {
            _element?.ReleasePointerCapture(e.PointerId);
            _owner.NotifyOverlayStateChanged();
            InvalidatePaint();
        }
    }

    public void HandlePointerLeave(PointerEvent e)
    {
        if (!_isDraggingSelection && !_isDraggingTableCellSelection && _columnDrag is null && !_owner.IsBlockHandleMenuOpen)
        {
            SetHoveredBlock(-1);
        }
    }

    private void CopyCodeBlock(RichTextBlock block)
    {
        string code = block.PlainText;
        _copiedCodeBlockId = block.Id;
        _copiedCodeUntilTick = Environment.TickCount64 + 1600;
        _owner.OnCodeCopy?.Invoke(code);
        _owner.ClearInternalClipboard();
        _ = TryWriteSystemClipboardAsync(code);
        InvalidatePaint();
    }

    /* ----------------------------------------------------------------------------------------------------------
     * Keyboard Handling (Navigation, Selection, Editing, Table Cells, Slash Menu, Shortcuts)
     * -------------------------------------------------------------------------------------------------------- */

    public void HandleKeyDown(KeyEvent e)
    {
        bool mod = e.HasPrimaryModifier || (e.Modifiers & (KeyModifiers.Control | KeyModifiers.Meta)) != 0;
        bool alt = (e.Modifiers & KeyModifiers.Alt) != 0;
        bool shift = (e.Modifiers & KeyModifiers.Shift) != 0;
        string key = e.Key;

        // 1. Slash menu keyboard navigation takes priority while open
        if (_owner.IsSlashMenuOpen)
        {
            if (key == "ArrowDown")
            {
                e.PreventDefault();
                e.StopPropagation();
                _owner.MoveSlashSelection(+1);
                return;
            }
            if (key == "ArrowUp")
            {
                e.PreventDefault();
                e.StopPropagation();
                _owner.MoveSlashSelection(-1);
                return;
            }
            if (key == "Enter")
            {
                e.PreventDefault();
                e.StopPropagation();
                _owner.CommitActiveSlashCommand();
                return;
            }
            if (key == "Escape")
            {
                e.PreventDefault();
                e.StopPropagation();
                _owner.CloseSlashMenu();
                return;
            }
        }

        // 2. Active table cell keyboard handling
        if (_activeTableCell is { } tc)
        {
            if (HandleTableCellKeyDown(e, tc, mod, shift))
            {
                return;
            }
        }

        // 3. Primary modifier shortcuts (Ctrl / Cmd)
        if (mod)
        {
            if (HandleModifierShortcut(e, key, shift, alt))
            {
                return;
            }
        }

        // 4. Navigation keys (available in both ReadOnly and Editable modes)
        switch (key)
        {
            case "ArrowLeft":
                e.PreventDefault();
                e.StopPropagation();
                _preferredCaretX = null;
                Engine.MoveHorizontal(-1, extendSelection: shift, byWord: alt || (mod && !ArcPlatformShortcuts.IsApplePlatform));
                _owner.SyncSlashMenuFromActiveBlock();
                _owner.NotifyOverlayStateChanged();
                return;

            case "ArrowRight":
                e.PreventDefault();
                e.StopPropagation();
                _preferredCaretX = null;
                Engine.MoveHorizontal(+1, extendSelection: shift, byWord: alt || (mod && !ArcPlatformShortcuts.IsApplePlatform));
                _owner.SyncSlashMenuFromActiveBlock();
                _owner.NotifyOverlayStateChanged();
                return;

            case "ArrowUp":
                e.PreventDefault();
                e.StopPropagation();
                MoveVertical(-1, extendSelection: shift);
                _owner.SyncSlashMenuFromActiveBlock();
                _owner.NotifyOverlayStateChanged();
                return;

            case "ArrowDown":
                e.PreventDefault();
                e.StopPropagation();
                MoveVertical(+1, extendSelection: shift);
                _owner.SyncSlashMenuFromActiveBlock();
                _owner.NotifyOverlayStateChanged();
                return;

            case "Home":
                e.PreventDefault();
                e.StopPropagation();
                _preferredCaretX = null;
                if (mod) Engine.MoveToDocumentEdge(false, shift);
                else MoveToVisualLineEdge(false, shift);
                _owner.NotifyOverlayStateChanged();
                return;

            case "End":
                e.PreventDefault();
                e.StopPropagation();
                _preferredCaretX = null;
                if (mod) Engine.MoveToDocumentEdge(true, shift);
                else MoveToVisualLineEdge(true, shift);
                _owner.NotifyOverlayStateChanged();
                return;
        }

        if (_owner.ReadOnly) return;

        // Text arrives via the input client. Keep Space and Shift+Space from
        // also scrolling the surrounding document when the canvas is focused.
        if (!mod && !alt && e.PhysicalKey == PhysicalKey.Space && _preedit.Length == 0)
        {
            e.PreventDefault();
            e.StopPropagation();
            return;
        }

        // 5. Editing keys
        switch (key)
        {
            case "Enter":
                e.PreventDefault();
                e.StopPropagation();
                _preferredCaretX = null;
                if (shift && Engine.GetActiveBlockKind() != RichTextBlockKind.CodeBlock)
                {
                    Engine.InsertText("\n");
                }
                else
                {
                    Engine.SplitBlock(forceNewBlock: shift && Engine.GetActiveBlockKind() == RichTextBlockKind.CodeBlock);
                }
                _owner.CloseSlashMenu();
                _owner.NotifyOverlayStateChanged();
                return;

            case "Backspace":
                e.PreventDefault();
                e.StopPropagation();
                _preferredCaretX = null;
                if (alt) Engine.DeleteWordBackward();
                else Engine.Backspace();
                _owner.SyncSlashMenuFromActiveBlock();
                _owner.NotifyOverlayStateChanged();
                return;

            case "Delete":
                e.PreventDefault();
                e.StopPropagation();
                _preferredCaretX = null;
                if (alt) Engine.DeleteWordForward();
                else Engine.DeleteForward();
                _owner.SyncSlashMenuFromActiveBlock();
                _owner.NotifyOverlayStateChanged();
                return;

            case "Tab":
                e.PreventDefault();
                e.StopPropagation();
                _preferredCaretX = null;
                if (Engine.GetActiveBlockKind() == RichTextBlockKind.CodeBlock)
                {
                    Engine.InsertText("  ");
                }
                else if (shift)
                {
                    Engine.Outdent();
                }
                else
                {
                    Engine.Indent();
                }
                _owner.NotifyOverlayStateChanged();
                return;
        }
    }

    private bool HandleModifierShortcut(KeyEvent e, string key, bool shift, bool alt)
    {
        if (string.Equals(key, "a", StringComparison.OrdinalIgnoreCase))
        {
            e.PreventDefault();
            e.StopPropagation();
            Engine.SelectAll();
            _owner.NotifyOverlayStateChanged();
            return true;
        }
        if (string.Equals(key, "c", StringComparison.OrdinalIgnoreCase))
        {
            e.PreventDefault();
            e.StopPropagation();
            var frag = Engine.Copy();
            if (!frag.IsEmpty)
            {
                _owner.StoreClipboardFragment(frag);
            }
            return true;
        }
        if (string.Equals(key, "f", StringComparison.OrdinalIgnoreCase))
        {
            e.PreventDefault();
            e.StopPropagation();
            _owner.OpenFindBar();
            return true;
        }

        if (_owner.ReadOnly) return false;

        if (string.Equals(key, "x", StringComparison.OrdinalIgnoreCase) && !shift)
        {
            e.PreventDefault();
            e.StopPropagation();
            var frag = Engine.Cut();
            if (!frag.IsEmpty)
            {
                _owner.StoreClipboardFragment(frag);
            }
            _owner.NotifyOverlayStateChanged();
            return true;
        }
        if (string.Equals(key, "x", StringComparison.OrdinalIgnoreCase) && shift)
        {
            e.PreventDefault();
            e.StopPropagation();
            Engine.ToggleMark(RichTextMarks.Strikethrough);
            _owner.NotifyOverlayStateChanged();
            return true;
        }
        if (string.Equals(key, "v", StringComparison.OrdinalIgnoreCase))
        {
            e.PreventDefault();
            e.StopPropagation();
            _owner.PasteFromClipboard();
            return true;
        }
        if (string.Equals(key, "b", StringComparison.OrdinalIgnoreCase))
        {
            e.PreventDefault();
            e.StopPropagation();
            Engine.ToggleMark(RichTextMarks.Bold);
            _owner.NotifyOverlayStateChanged();
            return true;
        }
        if (string.Equals(key, "i", StringComparison.OrdinalIgnoreCase))
        {
            e.PreventDefault();
            e.StopPropagation();
            Engine.ToggleMark(RichTextMarks.Italic);
            _owner.NotifyOverlayStateChanged();
            return true;
        }
        if (string.Equals(key, "u", StringComparison.OrdinalIgnoreCase))
        {
            e.PreventDefault();
            e.StopPropagation();
            Engine.ToggleMark(RichTextMarks.Underline);
            _owner.NotifyOverlayStateChanged();
            return true;
        }
        if (string.Equals(key, "e", StringComparison.OrdinalIgnoreCase))
        {
            e.PreventDefault();
            e.StopPropagation();
            Engine.ToggleMark(RichTextMarks.InlineCode);
            _owner.NotifyOverlayStateChanged();
            return true;
        }
        if (string.Equals(key, "h", StringComparison.OrdinalIgnoreCase) && shift)
        {
            e.PreventDefault();
            e.StopPropagation();
            Engine.ToggleMark(RichTextMarks.Highlight);
            _owner.NotifyOverlayStateChanged();
            return true;
        }
        if (string.Equals(key, "k", StringComparison.OrdinalIgnoreCase))
        {
            e.PreventDefault();
            e.StopPropagation();
            _owner.ToggleLinkBar();
            return true;
        }
        if (string.Equals(key, "z", StringComparison.OrdinalIgnoreCase))
        {
            e.PreventDefault();
            e.StopPropagation();
            if (shift) Engine.Redo();
            else Engine.Undo();
            _owner.NotifyOverlayStateChanged();
            return true;
        }
        if (string.Equals(key, "y", StringComparison.OrdinalIgnoreCase))
        {
            e.PreventDefault();
            e.StopPropagation();
            Engine.Redo();
            _owner.NotifyOverlayStateChanged();
            return true;
        }
        if (alt && key is "0" or "1" or "2" or "3")
        {
            e.PreventDefault();
            e.StopPropagation();
            var kind = key switch
            {
                "1" => RichTextBlockKind.Heading1,
                "2" => RichTextBlockKind.Heading2,
                "3" => RichTextBlockKind.Heading3,
                _ => RichTextBlockKind.Paragraph,
            };
            Engine.SetBlockKind(kind);
            _owner.NotifyOverlayStateChanged();
            return true;
        }

        return false;
    }

    internal void HandleCommittedText(string text)
    {
        if (_owner.ReadOnly || string.IsNullOrEmpty(text)) return;

        _preferredCaretX = null;

        if (_activeTableCell is { } tc)
        {
            InsertTextIntoActiveTableCell(tc, text);
            return;
        }

        // Live Markdown block shortcuts when space is typed at prefix
        if (text == " " && Engine.TryApplyMarkdownShortcut(text))
        {
            _owner.CloseSlashMenu();
            _owner.NotifyOverlayStateChanged();
            return;
        }

        Engine.InsertText(text);
        _owner.SyncSlashMenuFromActiveBlock();
        _owner.NotifyOverlayStateChanged();
    }

    /* ----------------------------------------------------------------------------------------------------------
     * Active Table Cell Direct Editing
     * -------------------------------------------------------------------------------------------------------- */

    private bool HandleTableCellKeyDown(KeyEvent e, TableCellCaret tc, bool mod, bool shift)
    {
        if (tc.BlockIndex < 0 || tc.BlockIndex >= Engine.Blocks.Length)
        {
            _activeTableCell = null;
            return false;
        }
        var block = Engine.Blocks[tc.BlockIndex];
        if (block.Kind != RichTextBlockKind.Table || tc.Row >= block.TableRows.Length || tc.Col >= block.TableRows[tc.Row].Cells.Length)
        {
            _activeTableCell = null;
            return false;
        }

        var cell = block.TableRows[tc.Row].Cells[tc.Col];
        bool cut = mod && !shift && string.Equals(e.Key, "x", StringComparison.OrdinalIgnoreCase);
        if (cut || (mod && string.Equals(e.Key, "c", StringComparison.OrdinalIgnoreCase)))
        {
            e.PreventDefault();
            e.StopPropagation();
            if (tc.IsCollapsed || (cut && _owner.ReadOnly)) return true;

            var selected = RichTextRun.Slice(cell.Runs, tc.Start, tc.End);
            var fragment = new RichTextClipboardFragment([new RichTextBlock(runs: selected)]);
            _owner.StoreClipboardFragment(fragment);
            if (cut) ReplaceTableCellSelection(tc, []);
            return true;
        }

        string text = cell.PlainText;
        int rows = block.TableRows.Length;
        int cols = block.TableRows[tc.Row].Cells.Length;

        if (mod && string.Equals(e.Key, "a", StringComparison.OrdinalIgnoreCase))
        {
            e.PreventDefault();
            e.StopPropagation();
            _activeTableCell = tc with { AnchorOffset = 0, FocusOffset = text.Length };
            InvalidatePaint();
            return true;
        }

        switch (e.Key)
        {
            case "Escape":
                e.PreventDefault();
                e.StopPropagation();
                _activeTableCell = null;
                _owner.NotifyOverlayStateChanged();
                InvalidatePaint();
                return true;

            case "Tab":
            {
                e.PreventDefault();
                e.StopPropagation();
                int nextCol = tc.Col + (shift ? -1 : 1);
                int nextRow = tc.Row;
                if (nextCol >= cols)
                {
                    nextCol = 0;
                    nextRow++;
                    if (nextRow >= rows && !_owner.ReadOnly)
                    {
                        Engine.InsertTableRow(tc.BlockIndex);
                        rows = Engine.Blocks[tc.BlockIndex].TableRows.Length;
                    }
                }
                else if (nextCol < 0)
                {
                    nextCol = cols - 1;
                    nextRow--;
                }
                if (nextRow >= 0 && nextRow < rows)
                {
                    int len = Engine.Blocks[tc.BlockIndex].TableRows[nextRow].Cells[nextCol].PlainText.Length;
                    _activeTableCell = new TableCellCaret(tc.BlockIndex, nextRow, nextCol, len, len);
                }
                else
                {
                    _activeTableCell = null;
                    int targetBlock = Math.Clamp(nextRow < 0 ? tc.BlockIndex - 1 : tc.BlockIndex + 1, 0, Engine.Blocks.Length - 1);
                    Engine.SetCaret(targetBlock, nextRow < 0 ? Engine.Blocks[targetBlock].Length : 0);
                }
                _owner.NotifyOverlayStateChanged();
                ResetCaretBlink();
                return true;
            }

            case "ArrowLeft":
            {
                e.PreventDefault();
                e.StopPropagation();
                int next = !shift && !tc.IsCollapsed ? tc.Start : Math.Max(0, tc.FocusOffset - 1);
                _activeTableCell = shift ? tc with { FocusOffset = next } : tc with { AnchorOffset = next, FocusOffset = next };
                ResetCaretBlink();
                return true;
            }

            case "ArrowRight":
            {
                e.PreventDefault();
                e.StopPropagation();
                int next = !shift && !tc.IsCollapsed ? tc.End : Math.Min(text.Length, tc.FocusOffset + 1);
                _activeTableCell = shift ? tc with { FocusOffset = next } : tc with { AnchorOffset = next, FocusOffset = next };
                ResetCaretBlink();
                return true;
            }

            case "ArrowUp":
            {
                e.PreventDefault();
                e.StopPropagation();
                if (tc.Row > 0)
                {
                    int len = block.TableRows[tc.Row - 1].Cells[tc.Col].PlainText.Length;
                    int off = Math.Min(tc.FocusOffset, len);
                    _activeTableCell = new TableCellCaret(tc.BlockIndex, tc.Row - 1, tc.Col, off, off);
                }
                else
                {
                    _activeTableCell = null;
                    if (tc.BlockIndex > 0) Engine.SetCaret(tc.BlockIndex - 1, Engine.Blocks[tc.BlockIndex - 1].Length);
                }
                _owner.NotifyOverlayStateChanged();
                ResetCaretBlink();
                return true;
            }

            case "ArrowDown":
            case "Enter":
            {
                e.PreventDefault();
                e.StopPropagation();
                if (tc.Row + 1 < rows)
                {
                    int len = block.TableRows[tc.Row + 1].Cells[tc.Col].PlainText.Length;
                    int off = Math.Min(tc.FocusOffset, len);
                    _activeTableCell = new TableCellCaret(tc.BlockIndex, tc.Row + 1, tc.Col, off, off);
                }
                else
                {
                    _activeTableCell = null;
                    if (tc.BlockIndex + 1 < Engine.Blocks.Length) Engine.SetCaret(tc.BlockIndex + 1, 0);
                }
                _owner.NotifyOverlayStateChanged();
                ResetCaretBlink();
                return true;
            }

            case "Home":
            {
                e.PreventDefault();
                e.StopPropagation();
                _activeTableCell = shift ? tc with { FocusOffset = 0 } : tc with { AnchorOffset = 0, FocusOffset = 0 };
                ResetCaretBlink();
                return true;
            }

            case "End":
            {
                e.PreventDefault();
                e.StopPropagation();
                _activeTableCell = shift ? tc with { FocusOffset = text.Length } : tc with { AnchorOffset = text.Length, FocusOffset = text.Length };
                ResetCaretBlink();
                return true;
            }

            case "Backspace":
            {
                if (_owner.ReadOnly) return true;
                e.PreventDefault();
                e.StopPropagation();
                if (!tc.IsCollapsed)
                {
                    string updated = text.Remove(tc.Start, tc.End - tc.Start);
                    _activeTableCell = tc with { AnchorOffset = tc.Start, FocusOffset = tc.Start };
                    Engine.SetTableCellText(tc.BlockIndex, tc.Row, tc.Col, updated);
                }
                else if (tc.FocusOffset > 0)
                {
                    int del = tc.FocusOffset - 1;
                    string updated = text.Remove(del, 1);
                    _activeTableCell = tc with { AnchorOffset = del, FocusOffset = del };
                    Engine.SetTableCellText(tc.BlockIndex, tc.Row, tc.Col, updated);
                }
                return true;
            }

            case "Delete":
            {
                if (_owner.ReadOnly) return true;
                e.PreventDefault();
                e.StopPropagation();
                if (!tc.IsCollapsed)
                {
                    string updated = text.Remove(tc.Start, tc.End - tc.Start);
                    _activeTableCell = tc with { AnchorOffset = tc.Start, FocusOffset = tc.Start };
                    Engine.SetTableCellText(tc.BlockIndex, tc.Row, tc.Col, updated);
                }
                else if (tc.FocusOffset < text.Length)
                {
                    string updated = text.Remove(tc.FocusOffset, 1);
                    Engine.SetTableCellText(tc.BlockIndex, tc.Row, tc.Col, updated);
                }
                return true;
            }
        }

        return false;
    }

    internal void PasteIntoTableCell(TableCellCaret tc, RichTextClipboardFragment fragment)
    {
        if (fragment.PlainText.Length == 0) return;
        // Preserve inline formatting for a single line. Cells cannot contain nested blocks.
        if (fragment.Blocks is [{ IsTextual: true } block] && !fragment.PlainText.AsSpan().ContainsAny('\r', '\n'))
        {
            ReplaceTableCellSelection(tc, block.Runs);
        }
        else
        {
            PasteIntoTableCell(tc, fragment.PlainText);
        }
    }

    internal void PasteIntoTableCell(TableCellCaret tc, string text) =>
        ReplaceTableCellSelection(tc, [new RichTextRun(SingleLineCellText(text))]);

    private void ReplaceTableCellSelection(TableCellCaret tc, ImmutableArray<RichTextRun> replacement)
    {
        int next = tc.Start;
        foreach (var run in replacement) next += run.Length;
        _activeTableCell = tc with { AnchorOffset = next, FocusOffset = next };
        Engine.ReplaceTableCellRange(tc.BlockIndex, tc.Row, tc.Col, tc.Start, tc.End, replacement);
    }

    private static string SingleLineCellText(string text) =>
        text.Replace("\r\n", " ", StringComparison.Ordinal).Replace('\n', ' ').Replace('\r', ' ');

    private void InsertTextIntoActiveTableCell(TableCellCaret tc, string text)
    {
        if (tc.BlockIndex < 0 || tc.BlockIndex >= Engine.Blocks.Length) return;
        var block = Engine.Blocks[tc.BlockIndex];
        if (block.Kind != RichTextBlockKind.Table || tc.Row >= block.TableRows.Length || tc.Col >= block.TableRows[tc.Row].Cells.Length) return;

        string clean = SingleLineCellText(text);
        string current = block.TableRows[tc.Row].Cells[tc.Col].PlainText;
        int s = Math.Clamp(tc.Start, 0, current.Length);
        int e = Math.Clamp(tc.End, s, current.Length);
        string updated = string.Concat(current.AsSpan(0, s), clean, current.AsSpan(e));
        int nextOff = s + clean.Length;
        _activeTableCell = tc with { AnchorOffset = nextOff, FocusOffset = nextOff };
        Engine.SetTableCellText(tc.BlockIndex, tc.Row, tc.Col, updated);
    }

    /* ----------------------------------------------------------------------------------------------------------
     * Hit-Testing & Vertical Navigation
     * -------------------------------------------------------------------------------------------------------- */

    private RichTextPosition HitTestPosition(Point local)
    {
        if (_views.Count == 0) return new RichTextPosition(0, 0);

        int blockIdx = FindBlockIndexAtY(local.Y);
        var view = _views[blockIdx];
        if (view.Layout is null)
        {
            return new RichTextPosition(blockIdx, 0);
        }

        float rx = MathF.Max(0f, local.X - view.ContentX);
        float ry = Math.Clamp(local.Y - (view.Top + view.ContentY), 0f, MathF.Max(0f, view.Layout.Height - 0.5f));
        var hit = view.Layout.HitTest(new Point(rx, ry));
        return new RichTextPosition(blockIdx, Math.Clamp(hit.Offset, 0, view.Block.Length));
    }

    private int FindBlockIndexAtY(float y)
    {
        if (_views.Count == 0) return 0;
        if (y <= _views[0].Top) return 0;

        for (int i = 0; i < _views.Count; i++)
        {
            var v = _views[i];
            float nextTop = i + 1 < _views.Count ? _views[i + 1].Top : v.Top + v.Height;
            if (y < nextTop)
            {
                return i;
            }
        }
        return _views.Count - 1;
    }

    private bool TryHitTableColumnBorder(Point local, out int blockIndex, out int borderIndex, out float[] widths)
    {
        for (int i = 0; i < _views.Count; i++)
        {
            var v = _views[i];
            if (v.Table is not { } tbl) continue;
            float top = v.Top;
            float bottom = v.Top + tbl.RowTops[^1];
            if (local.Y < top || local.Y > bottom) continue;

            for (int c = 1; c < tbl.ColumnWidths.Length; c++)
            {
                float bx = v.ContentX + tbl.ColumnOffsets[c];
                if (MathF.Abs(local.X - bx) <= ColumnGripHitHalfWidth)
                {
                    blockIndex = i;
                    borderIndex = c;
                    widths = tbl.ColumnWidths;
                    return true;
                }
            }
        }
        blockIndex = -1;
        borderIndex = -1;
        widths = Array.Empty<float>();
        return false;
    }

    private bool TryHitTableCell(Point local, out int blockIndex, out int row, out int col, out int offset)
    {
        for (int i = 0; i < _views.Count; i++)
        {
            var v = _views[i];
            if (v.Table is not { } tbl) continue;
            float top = v.Top;
            float bottom = v.Top + tbl.RowTops[^1];
            if (local.Y < top || local.Y > bottom) continue;
            if (local.X < v.ContentX || local.X > v.ContentX + tbl.ColumnOffsets[^1]) continue;

            int rHit = 0;
            for (int r = 0; r < tbl.RowHeights.Length; r++)
            {
                if (local.Y >= top + tbl.RowTops[r] && local.Y <= top + tbl.RowTops[r + 1])
                {
                    rHit = r;
                    break;
                }
            }

            int cHit = 0;
            for (int c = 0; c < tbl.ColumnWidths.Length; c++)
            {
                if (local.X >= v.ContentX + tbl.ColumnOffsets[c] && local.X <= v.ContentX + tbl.ColumnOffsets[c + 1])
                {
                    cHit = c;
                    break;
                }
            }

            var cellLayout = tbl.CellLayouts[rHit, cHit];
            float rx = MathF.Max(0f, local.X - (v.ContentX + tbl.ColumnOffsets[cHit] + TableCellPadX));
            float ry = Math.Clamp(local.Y - (top + tbl.RowTops[rHit] + TableCellPadY), 0f, MathF.Max(0f, cellLayout.Height - 0.5f));
            var hit = cellLayout.HitTest(new Point(rx, ry));

            blockIndex = i;
            row = rHit;
            col = cHit;
            offset = Math.Clamp(hit.Offset, 0, v.Block.TableRows[rHit].Cells[cHit].PlainText.Length);
            return true;
        }

        blockIndex = -1;
        row = -1;
        col = -1;
        offset = 0;
        return false;
    }

    private void MoveVertical(int direction, bool extendSelection)
    {
        EnsureLayout(_element?.TextEngine ?? _lastTextEngine, GetCurrentWidth());
        if (_views.Count == 0) return;

        var focus = Engine.Selection.Focus;
        int idx = Math.Clamp(focus.BlockIndex, 0, _views.Count - 1);
        var view = _views[idx];

        float targetSurfaceX = _preferredCaretX ?? GetCaretLocalRect().X;
        _preferredCaretX = targetSurfaceX;

        if (view.Layout is { LineCount: > 1 } layout)
        {
            var curCaret = layout.GetCaretRect(new TextPosition(Math.Clamp(focus.Offset, 0, view.LayoutLength)));
            int curLine = FindLineIndexAtY(layout, curCaret.Y + curCaret.Height * 0.5f);
            int nextLine = curLine + direction;
            if (nextLine >= 0 && nextLine < layout.LineCount)
            {
                var moved = layout.HitTestLine(nextLine, MathF.Max(0f, targetSurfaceX - view.ContentX));
                var nextPos = new RichTextPosition(idx, Math.Clamp(moved.Offset, 0, view.Block.Length));
                Engine.SetSelection(extendSelection
                    ? new RichTextSelection(Engine.Selection.Anchor, nextPos)
                    : RichTextSelection.Caret(nextPos));
                return;
            }
        }

        int nextIdx = idx + direction;
        if (nextIdx < 0)
        {
            var topPos = new RichTextPosition(0, 0);
            Engine.SetSelection(extendSelection
                ? new RichTextSelection(Engine.Selection.Anchor, topPos)
                : RichTextSelection.Caret(topPos));
            return;
        }
        if (nextIdx >= _views.Count)
        {
            int last = _views.Count - 1;
            var botPos = new RichTextPosition(last, _views[last].Block.Length);
            Engine.SetSelection(extendSelection
                ? new RichTextSelection(Engine.Selection.Anchor, botPos)
                : RichTextSelection.Caret(botPos));
            return;
        }

        var nextView = _views[nextIdx];
        if (nextView.Layout is { LineCount: > 0 } nextLayout)
        {
            int targetLine = direction > 0 ? 0 : nextLayout.LineCount - 1;
            var moved = nextLayout.HitTestLine(targetLine, MathF.Max(0f, targetSurfaceX - nextView.ContentX));
            var nextPos = new RichTextPosition(nextIdx, Math.Clamp(moved.Offset, 0, nextView.Block.Length));
            Engine.SetSelection(extendSelection
                ? new RichTextSelection(Engine.Selection.Anchor, nextPos)
                : RichTextSelection.Caret(nextPos));
        }
        else
        {
            var nextPos = new RichTextPosition(nextIdx, 0);
            Engine.SetSelection(extendSelection
                ? new RichTextSelection(Engine.Selection.Anchor, nextPos)
                : RichTextSelection.Caret(nextPos));
        }
    }

    private void MoveToVisualLineEdge(bool toEnd, bool extendSelection)
    {
        EnsureLayout(_element?.TextEngine ?? _lastTextEngine, GetCurrentWidth());
        var focus = Engine.Selection.Focus;
        int idx = Math.Clamp(focus.BlockIndex, 0, _views.Count - 1);
        var view = _views[idx];
        if (view.Layout is { LineCount: > 0 } layout)
        {
            var moved = layout.Move(new TextPosition(Math.Clamp(focus.Offset, 0, view.LayoutLength)),
                toEnd ? CaretMove.LineEnd : CaretMove.LineStart);
            var pos = new RichTextPosition(idx, Math.Clamp(moved.Offset, 0, view.Block.Length));
            Engine.SetSelection(extendSelection
                ? new RichTextSelection(Engine.Selection.Anchor, pos)
                : RichTextSelection.Caret(pos));
            return;
        }
        Engine.MoveToBlockEdge(toEnd, extendSelection);
    }

    private static int FindLineIndexAtY(TextLayout layout, float y)
    {
        for (int i = 0; i < layout.LineCount; i++)
        {
            var line = layout.GetLine(i);
            if (y <= line.Top + line.Height) return i;
        }
        return Math.Max(0, layout.LineCount - 1);
    }

    private Point ToLocal(PointerEvent e)
    {
        if (_element is null) return e.Position;
        var rect = _element.GetBoundingClientRect();
        return new Point(e.Position.X - rect.X, e.Position.Y - rect.Y);
    }

    private float GetCurrentWidth()
    {
        if (_element is not null && _element.LastContentBox.Width > 120f) return _element.LastContentBox.Width;
        if (!float.IsNaN(_layoutWidth) && _layoutWidth > 120f) return _layoutWidth;
        return 680f;
    }

    private static Rect ExpandRect(Rect r, float pad) =>
        new(r.X - pad, r.Y - pad, r.Width + pad * 2f, r.Height + pad * 2f);

    private System.Threading.Tasks.Task TryWriteSystemClipboardAsync(string text)
    {
        try
        {
            if (_element?.Root?.Input.Clipboard is { } cb)
            {
                return cb.SetTextAsync(text);
            }
        }
        catch
        {
            // Headless tests may not have a platform clipboard
        }
        return System.Threading.Tasks.Task.CompletedTask;
    }
}
