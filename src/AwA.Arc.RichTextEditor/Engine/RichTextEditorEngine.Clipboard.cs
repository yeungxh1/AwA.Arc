using System;
using System.Collections.Generic;
using System.Collections.Immutable;

namespace AwA.Arc.RichTextEditor;

public sealed partial class RichTextEditorEngine
{
    // A cell edit has its own offsets. The document selection is collapsed on the table block.
    internal void ReplaceTableCellRange(int blockIndex, int rowIndex, int columnIndex,
        int start, int end, ImmutableArray<RichTextRun> replacement)
    {
        var table = _document.Blocks[blockIndex];
        var row = table.TableRows[rowIndex];
        var cell = row.Cells[columnIndex];
        var runs = RichTextRun.ReplaceRange(cell.Runs, start, end, replacement);
        var updatedCell = new RichTextTableCell(runs, cell.IsHeader, cell.Alignment);
        var updatedRow = new RichTextTableRow(row.Cells.SetItem(columnIndex, updatedCell), row.IsHeader);
        var updatedTable = table.WithTableRows(table.TableRows.SetItem(rowIndex, updatedRow));
        _lastGesture = EditGesture.None;
        Commit(new RichTextDocument(_document.Blocks.SetItem(blockIndex, updatedTable)), _selection, RichTextHistoryKind.Command, true);
    }

    /// <summary>
    /// Copies the current selection into a lossless <see cref="RichTextClipboardFragment"/>.
    /// When the selection is collapsed, copies the active block.
    /// </summary>
    public RichTextClipboardFragment Copy()
    {
        var blocks = _document.Blocks;
        if (_selection.IsCollapsed)
        {
            int idx = Math.Clamp(_selection.Start.BlockIndex, 0, blocks.Length - 1);
            return new RichTextClipboardFragment([blocks[idx].WithNewId()]);
        }

        var start = _selection.Start;
        var end = _selection.End;
        int startIdx = Math.Clamp(start.BlockIndex, 0, blocks.Length - 1);
        int endIdx = Math.Clamp(end.BlockIndex, startIdx, blocks.Length - 1);

        if (startIdx == endIdx)
        {
            var block = blocks[startIdx];
            if (!block.IsTextual)
            {
                return new RichTextClipboardFragment([block.WithNewId()]);
            }
            var sliced = block.SliceRuns(start.Offset, end.Offset);
            return new RichTextClipboardFragment([block.WithNewId().WithRuns(sliced)]);
        }

        var list = new List<RichTextBlock>(endIdx - startIdx + 1);
        for (int i = startIdx; i <= endIdx; i++)
        {
            var block = blocks[i];
            if (!block.IsTextual)
            {
                list.Add(block.WithNewId());
            }
            else if (i == startIdx)
            {
                list.Add(block.WithNewId().WithRuns(block.SliceRuns(start.Offset, block.Length)));
            }
            else if (i == endIdx)
            {
                list.Add(block.WithNewId().WithRuns(block.SliceRuns(0, end.Offset)));
            }
            else
            {
                list.Add(block.WithNewId());
            }
        }

        return new RichTextClipboardFragment(list);
    }

    /// <summary>Copies the current selection and deletes it from the document.</summary>
    public RichTextClipboardFragment Cut()
    {
        var fragment = Copy();
        if (!_selection.IsCollapsed)
        {
            DeleteSelection();
        }
        else
        {
            DeleteBlock(_selection.Start.BlockIndex);
        }
        return fragment;
    }

    /// <summary>Pastes a structured <see cref="RichTextClipboardFragment"/> at the current caret or selection.</summary>
    public void Paste(RichTextClipboardFragment? fragment)
    {
        if (fragment is null || fragment.IsEmpty)
        {
            return;
        }

        var blocks = _document.Blocks;
        var sel = _selection;
        if (!sel.IsCollapsed)
        {
            (blocks, sel) = DeleteRangeInternal(blocks, sel);
        }

        int blockIdx = Math.Clamp(sel.Start.BlockIndex, 0, blocks.Length - 1);
        var target = blocks[blockIdx];
        int offset = Math.Clamp(sel.Start.Offset, 0, target.Length);

        var pasted = fragment.Blocks;

        // Single textual inline paste into a textual target block: splice runs inline.
        if (pasted.Length == 1 && pasted[0].IsTextual && target.IsTextual)
        {
            var source = pasted[0];
            if (target.Kind == RichTextBlockKind.Paragraph && target.IsEmpty && source.Kind != RichTextBlockKind.Paragraph)
            {
                var replacement = source.WithNewId();
                blocks = blocks.SetItem(blockIdx, replacement);
                sel = RichTextSelection.Caret(blockIdx, replacement.Length);
            }
            else
            {
                var updated = target.ReplaceRange(offset, offset, source.Runs);
                blocks = blocks.SetItem(blockIdx, updated);
                sel = RichTextSelection.Caret(blockIdx, offset + source.Length);
            }

            _lastGesture = EditGesture.None;
            Commit(new RichTextDocument(blocks), sel, RichTextHistoryKind.Command, true);
            return;
        }

        // Multi-block or structural paste: split target around caret and insert pasted blocks.
        if (!target.IsTextual)
        {
            int insertAt = blockIdx + 1;
            for (int i = 0; i < pasted.Length; i++)
            {
                blocks = blocks.Insert(insertAt + i, pasted[i].WithNewId());
            }
            int lastIdx = insertAt + pasted.Length - 1;
            sel = RichTextSelection.Caret(lastIdx, blocks[lastIdx].Length);
        }
        else if (target.Kind == RichTextBlockKind.Paragraph && target.IsEmpty)
        {
            blocks = blocks.RemoveAt(blockIdx);
            for (int i = 0; i < pasted.Length; i++)
            {
                blocks = blocks.Insert(blockIdx + i, pasted[i].WithNewId());
            }
            int lastIdx = blockIdx + pasted.Length - 1;
            sel = RichTextSelection.Caret(lastIdx, blocks[lastIdx].Length);
        }
        else
        {
            var beforeRuns = target.SliceRuns(0, offset);
            var afterRuns = target.SliceRuns(offset, target.Length);

            var firstPasted = pasted[0];
            int insertAt = blockIdx;

            if (firstPasted.IsTextual && offset > 0)
            {
                var mergedFirst = new List<RichTextRun>(beforeRuns.Length + firstPasted.Runs.Length);
                mergedFirst.AddRange(beforeRuns);
                mergedFirst.AddRange(firstPasted.Runs);
                blocks = blocks.SetItem(blockIdx, target.WithRuns(mergedFirst));
                insertAt = blockIdx + 1;
            }
            else if (offset == 0)
            {
                blocks = blocks.Insert(blockIdx, firstPasted.WithNewId());
                insertAt = blockIdx + 1;
            }
            else
            {
                blocks = blocks.SetItem(blockIdx, target.WithRuns(beforeRuns));
                blocks = blocks.Insert(blockIdx + 1, firstPasted.WithNewId());
                insertAt = blockIdx + 2;
            }

            for (int i = 1; i < pasted.Length - 1; i++)
            {
                blocks = blocks.Insert(insertAt++, pasted[i].WithNewId());
            }

            if (pasted.Length > 1)
            {
                var lastPasted = pasted[^1];
                if (lastPasted.IsTextual && !afterRuns.IsDefaultOrEmpty)
                {
                    var mergedLast = new List<RichTextRun>(lastPasted.Runs.Length + afterRuns.Length);
                    mergedLast.AddRange(lastPasted.Runs);
                    mergedLast.AddRange(afterRuns);
                    int caretAt = lastPasted.Length;
                    if (offset == 0)
                    {
                        blocks = blocks.SetItem(insertAt, lastPasted.WithNewId().WithRuns(mergedLast));
                    }
                    else
                    {
                        blocks = blocks.Insert(insertAt, lastPasted.WithNewId().WithRuns(mergedLast));
                    }
                    sel = RichTextSelection.Caret(insertAt, caretAt);
                }
                else
                {
                    if (offset == 0)
                    {
                        blocks = blocks.Insert(insertAt, lastPasted.WithNewId());
                    }
                    else
                    {
                        blocks = blocks.Insert(insertAt, lastPasted.WithNewId());
                        if (!afterRuns.IsDefaultOrEmpty)
                        {
                            blocks = blocks.Insert(insertAt + 1, target.WithNewId().WithRuns(afterRuns));
                        }
                    }
                    sel = RichTextSelection.Caret(insertAt, blocks[insertAt].Length);
                }
            }
            else
            {
                if (offset > 0 && !afterRuns.IsDefaultOrEmpty)
                {
                    blocks = blocks.Insert(insertAt, target.WithNewId().WithRuns(afterRuns));
                    sel = RichTextSelection.Caret(insertAt, 0);
                }
                else
                {
                    sel = RichTextSelection.Caret(insertAt - 1, blocks[insertAt - 1].Length);
                }
            }
        }

        _lastGesture = EditGesture.None;
        Commit(new RichTextDocument(blocks), sel, RichTextHistoryKind.Command, true);
    }

    /// <summary>Parses HTML and pastes the resulting blocks at the current selection.</summary>
    public void PasteHtml(string? html)
    {
        if (string.IsNullOrWhiteSpace(html))
        {
            return;
        }
        Paste(RichTextClipboardFragment.FromHtml(html));
    }

    /// <summary>Parses Markdown and pastes the resulting blocks at the current selection.</summary>
    public void PasteMarkdown(string? markdown)
    {
        if (string.IsNullOrWhiteSpace(markdown))
        {
            return;
        }
        Paste(RichTextClipboardFragment.FromMarkdown(markdown));
    }

    /// <summary>
    /// Pastes plain text; when <paramref name="detectMarkdown"/> is true and the text looks like Markdown
    /// (and the caret is not inside a code block), parses it as Markdown.
    /// </summary>
    public void PastePlainText(string? text, bool detectMarkdown = true)
    {
        if (string.IsNullOrEmpty(text))
        {
            return;
        }

        bool inCode = GetActiveBlockKind() == RichTextBlockKind.CodeBlock;
        if (!inCode && detectMarkdown && RichTextMarkdownConverter.LooksLikeMarkdown(text))
        {
            PasteMarkdown(text);
            return;
        }

        InsertText(text);
    }
}
