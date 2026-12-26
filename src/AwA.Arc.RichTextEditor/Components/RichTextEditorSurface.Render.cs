using System;
using System.Collections.Generic;
using System.Globalization;
using System.Runtime.InteropServices;
using AwA.Arc;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using AwAUI.Text;
using AwAUI.UI;

namespace AwA.Arc.RichTextEditor;

internal sealed partial class RichTextEditorSurface
{
    public void Paint(DrawingSurfacePaintContext ctx)
    {
        var dc = ctx.DrawingContext;
        var bounds = ctx.ContentBox;
        EnsureLayout(ctx.TextEngine, bounds.Width > 120f ? bounds.Width : 680f);

        var tokens = ArcThemeManager.Tokens;
        bool isDark = ArcThemeManager.Peek().Appearance == ArcAppearance.Dark;
        var selection = Engine.Selection;
        bool showSelection = !selection.IsCollapsed && _activeTableCell is null && (_isFocused || _owner.KeepSelectionVisible);

        Color selectionFill = new Color(tokens.Accent.R, tokens.Accent.G, tokens.Accent.B, isDark ? 0.30f : 0.18f);
        Color findMatchFill = isDark ? Color.FromRgba(0xCA, 0x8A, 0x04, 0x55) : Color.FromRgba(0xFA, 0xCC, 0x15, 0x5C);
        Color findActiveFill = isDark ? Color.FromRgba(0xF5, 0x9E, 0x0B, 0x99) : Color.FromRgba(0xF5, 0x9E, 0x0B, 0x8C);
        Color inlineCodeBg = tokens.SurfaceMuted;
        Color inlineCodeBorder = tokens.BorderSubtle;

        var rects = _paintRects ??= new List<Rect>(8);
        var selectionBatch = _selectionBatch ??= new List<Rect>(16);
        var findMatchBatch = _findMatchBatch ??= new List<Rect>(16);
        var findActiveBatch = _findActiveBatch ??= new List<Rect>(4);
        var inlineCodeBatch = _inlineCodeBatch ??= new List<Rect>(8);
        var findMatches = Engine.FindMatches;
        int activeMatchIdx = Engine.ActiveMatchIndex;
        float contentBaseWidth = MathF.Max(160f, bounds.Width - SurfacePaddingLeft - SurfacePaddingRight);

        // Smoothly gliding row-hover highlight pill synchronized with the left-gutter spring handle
        if (TryGetAnimatedHoverBand(out float bandTop, out float bandH, out float bandOp))
        {
            float alpha = (isDark ? 0.24f : 0.36f) * bandOp;
            var hoverBg = new Color(tokens.SurfaceMuted.R, tokens.SurfaceMuted.G, tokens.SurfaceMuted.B, alpha);
            dc.FillRoundRect(new RoundRect(new Rect(SurfacePaddingLeft - 6f, bandTop, contentBaseWidth + 12f, bandH), 7f), hoverBg);
        }

        for (int i = 0; i < _views.Count; i++)
        {
            var view = _views[i];
            var block = view.Block;

            // 1. Block-level decorations & structural blocks
            switch (block.Kind)
            {
                case RichTextBlockKind.HorizontalRule:
                    DrawHorizontalRule(dc, view, contentBaseWidth, tokens, showSelection && selection.Start.BlockIndex <= i && selection.End.BlockIndex >= i, selectionFill);
                    continue;

                case RichTextBlockKind.Image:
                    DrawImageBlock(dc, ctx.TextEngine, view, tokens,
                        (showSelection && selection.Start.BlockIndex <= i && selection.End.BlockIndex >= i) ||
                        (_isFocused && selection.IsCollapsed && selection.Focus.BlockIndex == i));
                    continue;

                case RichTextBlockKind.Table:
                    DrawTableBlock(dc, view, tokens, isDark, selectionFill);
                    continue;

                case RichTextBlockKind.CodeBlock:
                    DrawCodeBlockFrame(dc, ctx.TextEngine, view, contentBaseWidth, tokens);
                    break;

                case RichTextBlockKind.BlockQuote:
                    DrawBlockQuoteDecoration(dc, view, contentBaseWidth, tokens, isDark);
                    break;

                case RichTextBlockKind.BulletListItem:
                    DrawBulletMarker(dc, view, tokens);
                    break;

                case RichTextBlockKind.OrderedListItem:
                    DrawOrderedMarker(dc, ctx.TextEngine, view, tokens);
                    break;

                case RichTextBlockKind.TaskListItem:
                    DrawTaskCheckbox(dc, view, tokens);
                    break;
            }

            if (view.Layout is null)
            {
                continue;
            }

            var origin = new Point(view.ContentX, view.Top + view.ContentY);

            // 2. Inline highlight / background color pills
            if (view.HighlightRanges is { Count: > 0 } hlRanges)
            {
                for (int h = 0; h < hlRanges.Count; h++)
                {
                    var (s, e, bg) = hlRanges[h];
                    rects.Clear();
                    view.Layout.GetSelectionRects(new TextRange(s, e), rects);
                    for (int r = 0; r < rects.Count; r++)
                    {
                        var rr = rects[r];
                        var pill = new Rect(origin.X + rr.X - 2f, origin.Y + rr.Y + 1f, rr.Width + 4f, MathF.Max(12f, rr.Height - 2f));
                        dc.FillRoundRect(new RoundRect(pill, 4f), bg);
                    }
                }
            }

            // 3. Inline code pills
            if (view.InlineCodeRanges is { Count: > 0 } codeRanges)
            {
                for (int c = 0; c < codeRanges.Count; c++)
                {
                    var (s, e) = codeRanges[c];
                    rects.Clear();
                    view.Layout.GetSelectionRects(new TextRange(s, e), rects);
                    inlineCodeBatch.Clear();
                    for (int r = 0; r < rects.Count; r++)
                    {
                        var rr = rects[r];
                        var pill = new Rect(origin.X + rr.X - 3f, origin.Y + rr.Y + 1f, rr.Width + 6f, MathF.Max(12f, rr.Height - 2f));
                        if (!pill.IsEmpty && pill.IsFinite) inlineCodeBatch.Add(pill);
                    }
                    if (inlineCodeBatch.Count > 0)
                    {
                        dc.FillRoundRects(CollectionsMarshal.AsSpan(inlineCodeBatch), 5f, inlineCodeBg);
                        for (int r = 0; r < inlineCodeBatch.Count; r++)
                        {
                            dc.StrokeRoundRect(new RoundRect(inlineCodeBatch[r], 5f), inlineCodeBorder, new Stroke(1f));
                        }
                    }
                }
            }

            // 4. Find matches
            if (findMatches.Count > 0)
            {
                findMatchBatch.Clear();
                findActiveBatch.Clear();
                for (int m = 0; m < findMatches.Count; m++)
                {
                    var match = findMatches[m];
                    if (match.BlockIndex != i) continue;
                    rects.Clear();
                    view.Layout.GetSelectionRects(new TextRange(match.Start, match.End), rects);
                    var target = m == activeMatchIdx ? findActiveBatch : findMatchBatch;
                    for (int r = 0; r < rects.Count; r++)
                    {
                        var rr = rects[r];
                        var mr = new Rect(origin.X + rr.X, origin.Y + rr.Y + 1f, MathF.Max(3f, rr.Width), MathF.Max(12f, rr.Height - 2f));
                        if (!mr.IsEmpty && mr.IsFinite) target.Add(mr);
                    }
                }
                if (findMatchBatch.Count > 0) dc.FillRoundRects(CollectionsMarshal.AsSpan(findMatchBatch), 3f, findMatchFill);
                if (findActiveBatch.Count > 0) dc.FillRoundRects(CollectionsMarshal.AsSpan(findActiveBatch), 3f, findActiveFill);
            }

            // 5. Text selection highlight
            if (showSelection && selection.Start.BlockIndex <= i && selection.End.BlockIndex >= i)
            {
                int s0 = selection.Start.BlockIndex == i ? selection.Start.Offset : 0;
                int s1 = selection.End.BlockIndex == i ? selection.End.Offset : block.Length;
                s0 = Math.Clamp(s0, 0, view.LayoutLength);
                s1 = Math.Clamp(s1, s0, view.LayoutLength);
                if (s1 > s0)
                {
                    rects.Clear();
                    view.Layout.GetSelectionRects(new TextRange(s0, s1), rects);
                    selectionBatch.Clear();
                    for (int r = 0; r < rects.Count; r++)
                    {
                        var rr = rects[r];
                        var sr = new Rect(origin.X + rr.X, origin.Y + rr.Y, MathF.Max(3f, rr.Width), rr.Height);
                        if (!sr.IsEmpty && sr.IsFinite) selectionBatch.Add(sr);
                    }
                    if (selectionBatch.Count > 0) dc.FillRoundRects(CollectionsMarshal.AsSpan(selectionBatch), 3f, selectionFill);
                }
                else if (selection.Start.BlockIndex < i && selection.End.BlockIndex > i)
                {
                    // Empty block spanned by multi-block selection
                    dc.FillRoundRect(new RoundRect(new Rect(origin.X, origin.Y, 10f, MathF.Max(18f, view.Height)), 3f), selectionFill);
                }
            }

            // 6. Styled text glyphs
            view.Layout.Paint(dc, origin);

            // 7. Placeholder when block is empty
            bool showPlaceholder = block.IsEmpty && string.IsNullOrEmpty(view.Preedit) &&
                (Engine.Blocks.Length == 1 ||
                 (!_owner.ReadOnly && _isFocused && _activeTableCell is null && selection.IsCollapsed && selection.Focus.BlockIndex == i));

            if (showPlaceholder && block.Kind != RichTextBlockKind.CodeBlock)
            {
                string phText = block.Kind == RichTextBlockKind.Paragraph
                    ? (_owner.Placeholder ?? "Type '/' for commands, or start writing...")
                    : RichTextEditor.BlockKindLabel(block.Kind);
                DrawPlaceholderText(dc, ctx.TextEngine, view, origin, phText, tokens.TextMuted);
            }
            else if (block.Kind == RichTextBlockKind.CodeBlock && block.IsEmpty && string.IsNullOrEmpty(view.Preedit))
            {
                DrawPlaceholderText(dc, ctx.TextEngine, view, origin, "// Write code...", tokens.TextMuted);
            }
        }

        // 8. Blinking caret (only when focused & editable & collapsed selection)
        if (_isFocused && !_owner.ReadOnly && _caretVisible &&
            (_activeTableCell is { IsCollapsed: true } || (_activeTableCell is null && selection.IsCollapsed)))
        {
            var caretRect = GetCaretLocalRect();
            var cr = new Rect(caretRect.X, caretRect.Y + 1f, 2f, MathF.Max(14f, caretRect.Height - 2f));
            dc.FillRoundRect(new RoundRect(cr, 1f), tokens.Accent);
        }
    }

    private static void DrawPlaceholderText(
        DrawingContext dc,
        TextEngine textEngine,
        BlockView view,
        Point origin,
        string text,
        Color muted)
    {
        float fontSize = view.Block.Kind switch
        {
            RichTextBlockKind.Heading1 => 28f,
            RichTextBlockKind.Heading2 => 21f,
            RichTextBlockKind.Heading3 => 17f,
            RichTextBlockKind.CodeBlock => 13f,
            _ => 15f,
        };
        var style = new TextStyle
        {
            FontFamilies = view.Block.Kind == RichTextBlockKind.CodeBlock ? s_monoFonts : s_bodyFonts,
            FontSize = fontSize,
            FontWeight = view.Block.IsHeading ? FontWeight.SemiBold : FontWeight.Normal,
            Color = new Color(muted.R, muted.G, muted.B, 0.65f),
            LineHeight = LineHeight.Multiple(view.Block.IsHeading ? 1.28f : 1.60f),
        };
        var pStyle = new ParagraphStyle { TextStyle = style, WhiteSpace = WhiteSpace.NoWrap };
        var layout = textEngine.CreateLayout(text, pStyle, view.ContentWidth);
        layout.Paint(dc, origin);
    }

    private static void DrawHorizontalRule(
        DrawingContext dc,
        BlockView view,
        float contentBaseWidth,
        ArcDesignTokens tokens,
        bool selected,
        Color selectionFill)
    {
        float cy = view.Top + view.Height * 0.5f;
        if (selected)
        {
            dc.FillRoundRect(new RoundRect(new Rect(SurfacePaddingLeft - 4f, cy - 6f, contentBaseWidth + 8f, 12f), 4f), selectionFill);
        }
        dc.FillRect(new Rect(SurfacePaddingLeft, MathF.Round(cy), contentBaseWidth, 1f), tokens.Border);
    }

    private static void DrawBlockQuoteDecoration(
        DrawingContext dc,
        BlockView view,
        float contentBaseWidth,
        ArcDesignTokens tokens,
        bool isDark)
    {
        float indentPx = view.Block.IndentLevel * 24f;
        float x = SurfacePaddingLeft + indentPx;
        float w = MathF.Max(40f, contentBaseWidth - indentPx);
        var tint = new Color(tokens.SurfaceMuted.R, tokens.SurfaceMuted.G, tokens.SurfaceMuted.B, isDark ? 0.38f : 0.55f);
        dc.FillRoundRect(new RoundRect(new Rect(x, view.Top, w, view.Height), 6f), tint);
        dc.FillRoundRect(new RoundRect(new Rect(x, view.Top, 3f, view.Height), 1.5f), tokens.Accent);
    }

    private static void DrawBulletMarker(DrawingContext dc, BlockView view, ArcDesignTokens tokens)
    {
        float indentPx = view.Block.IndentLevel * 24f;
        float cx = SurfacePaddingLeft + indentPx + 11f;
        float firstLineH = view.Layout is { LineCount: > 0 } l ? l.GetLine(0).Height : 24f;
        float cy = view.Top + view.ContentY + firstLineH * 0.5f;
        int style = view.Block.IndentLevel % 3;
        if (style == 0)
        {
            dc.FillCircle(new Point(cx, cy), 3.1f, tokens.TextSecondary);
        }
        else if (style == 1)
        {
            dc.StrokeRoundRect(new RoundRect(new Rect(cx - 3f, cy - 3f, 6f, 6f), 3f), tokens.TextSecondary, new Stroke(1.3f));
        }
        else
        {
            dc.FillRoundRect(new RoundRect(new Rect(cx - 2.6f, cy - 2.6f, 5.2f, 5.2f), 1f), tokens.TextSecondary);
        }
    }

    private TextLayout GetCachedLabelLayout(
        TextEngine textEngine,
        string text,
        float fontSize,
        FontWeight weight,
        Color color,
        float width,
        bool isMono,
        TextAlign align)
    {
        var cache = _labelLayoutCache ??= new Dictionary<(string, Color, float, bool, TextAlign), TextLayout>();
        if (!ReferenceEquals(_labelCacheEngine, textEngine))
        {
            _labelCacheEngine = textEngine;
            cache.Clear();
        }
        var key = (text, color, width, isMono, align);
        if (cache.TryGetValue(key, out var cached))
        {
            return cached;
        }
        if (cache.Count >= 128)
        {
            cache.Clear();
        }
        var style = new TextStyle
        {
            FontFamilies = isMono ? s_monoFonts : s_bodyFonts,
            FontSize = fontSize,
            FontWeight = weight,
            Color = color,
            LineHeight = !isMono && align == TextAlign.Right ? LineHeight.Multiple(1.60f) : default,
        };
        var layout = textEngine.CreateLayout(text, new ParagraphStyle { TextStyle = style, TextAlign = align, WhiteSpace = WhiteSpace.NoWrap }, width);
        cache[key] = layout;
        return layout;
    }

    private void DrawOrderedMarker(DrawingContext dc, TextEngine textEngine, BlockView view, ArcDesignTokens tokens)
    {
        float indentPx = view.Block.IndentLevel * 24f;
        string numStr = string.Create(CultureInfo.InvariantCulture, $"{view.OrderedNumber}.");
        var layout = GetCachedLabelLayout(textEngine, numStr, 14f, FontWeight.Medium, tokens.TextSecondary, 22f, isMono: false, TextAlign.Right);
        layout.Paint(dc, new Point(SurfacePaddingLeft + indentPx, view.Top + view.ContentY + 0.5f));
    }

    private void DrawTaskCheckbox(DrawingContext dc, BlockView view, ArcDesignTokens tokens)
    {
        var box = view.TaskCheckRect;
        var rr = new RoundRect(box, 4.5f);
        if (view.Block.IsChecked)
        {
            dc.FillRoundRect(rr, tokens.Accent);
            // Crisp vector checkmark
            var pb = _paintPathBuilder ??= new PathBuilder();
            pb.Clear();
            pb.MoveTo(box.X + 4.0f, box.Y + 8.3f);
            pb.LineTo(box.X + 6.9f, box.Y + 11.2f);
            pb.LineTo(box.X + 12.2f, box.Y + 5.2f);
            dc.StrokePath(pb.ToPath(), tokens.AccentForeground, new Stroke(1.8f, StrokeCap.Round, StrokeJoin.Round));
        }
        else
        {
            dc.FillRoundRect(rr, tokens.Surface);
            dc.StrokeRoundRect(rr, tokens.BorderStrong, new Stroke(1.35f));
        }
    }

    private void DrawCodeBlockFrame(
        DrawingContext dc,
        TextEngine textEngine,
        BlockView view,
        float contentBaseWidth,
        ArcDesignTokens tokens)
    {
        var frame = new Rect(SurfacePaddingLeft, view.Top, contentBaseWidth, view.Height);
        var frameRr = new RoundRect(frame, 12f);
        dc.FillRoundRect(frameRr, tokens.SurfaceMuted);
        dc.StrokeRoundRect(frameRr, tokens.BorderSubtle, new Stroke(1f));

        // Header divider line
        dc.FillRect(new Rect(frame.X + 1f, frame.Y + CodeHeaderHeight, MathF.Max(0f, frame.Width - 2f), 1f), tokens.BorderSubtle);

        // Language label + dropdown chevron
        string lang = string.IsNullOrWhiteSpace(view.Block.Language) ? "plain text" : view.Block.Language;
        var langLayout = GetCachedLabelLayout(textEngine, lang, 11.5f, FontWeight.Medium, tokens.TextSecondary, 110f, isMono: true, TextAlign.Start);
        langLayout.Paint(dc, new Point(frame.X + CodePadX, frame.Y + (CodeHeaderHeight - langLayout.Height) * 0.5f));

        if (!_owner.ReadOnly)
        {
            float cx = frame.X + CodePadX + langLayout.MaxIntrinsicWidth + 7f;
            float cy = frame.Y + CodeHeaderHeight * 0.5f;
            var pb = _paintPathBuilder ??= new PathBuilder();
            pb.Clear();
            pb.MoveTo(cx - 3f, cy - 1.5f);
            pb.LineTo(cx, cy + 1.8f);
            pb.LineTo(cx + 3f, cy - 1.5f);
            dc.StrokePath(pb.ToPath(), tokens.TextMuted, new Stroke(1.35f, StrokeCap.Round, StrokeJoin.Round));
        }

        // Copy button pill in top-right of code header
        bool justCopied = string.Equals(_copiedCodeBlockId, view.Block.Id, StringComparison.Ordinal) &&
                          Environment.TickCount64 < _copiedCodeUntilTick;
        var copyRect = view.CodeCopyRect;
        dc.FillRoundRect(new RoundRect(copyRect, 6f), tokens.Surface);
        dc.StrokeRoundRect(new RoundRect(copyRect, 6f), tokens.BorderSubtle, new Stroke(1f));

        var copyLayout = GetCachedLabelLayout(
            textEngine,
            justCopied ? "Copied" : "Copy",
            11f,
            FontWeight.Medium,
            justCopied ? tokens.Success : tokens.TextSecondary,
            copyRect.Width,
            isMono: false,
            TextAlign.Center);
        copyLayout.Paint(dc, new Point(copyRect.X, copyRect.Y + (copyRect.Height - copyLayout.Height) * 0.5f));
    }

    private void DrawImageBlock(DrawingContext dc, TextEngine textEngine, BlockView view, ArcDesignTokens tokens, bool selected)
    {
        float captionH = !string.IsNullOrWhiteSpace(view.Block.ImageAlt) ? 22f : 0f;
        float imgH = MathF.Max(48f, view.Height - captionH - 8f);
        var imgRect = new Rect(view.ContentX, view.Top, view.ContentWidth, imgH);
        var rr = new RoundRect(imgRect, 10f);

        if (!string.IsNullOrWhiteSpace(view.Block.ImageSrc) && TryGetImageBitmap(view.Block.ImageSrc, out var bmp))
        {
            dc.Save();
            dc.ClipRoundRect(rr);
            dc.DrawImage(bmp, imgRect);
            dc.Restore();
            dc.StrokeRoundRect(rr, selected ? tokens.Accent : tokens.BorderSubtle, new Stroke(selected ? 2f : 1f));
        }
        else
        {
            dc.FillRoundRect(rr, tokens.SurfaceMuted);
            dc.StrokeRoundRect(rr, selected ? tokens.Accent : tokens.Border, new Stroke(selected ? 2f : 1f));
            string label = string.IsNullOrWhiteSpace(view.Block.ImageAlt) ? (view.Block.ImageSrc ?? "Image") : view.Block.ImageAlt;
            var lblStyle = new TextStyle
            {
                FontFamilies = s_bodyFonts,
                FontSize = 13f,
                Color = tokens.TextMuted,
            };
            var layout = textEngine.CreateLayout(label, new ParagraphStyle { TextStyle = lblStyle, TextAlign = TextAlign.Center }, MathF.Max(40f, imgRect.Width - 24f));
            layout.Paint(dc, new Point(imgRect.X + 12f, imgRect.Y + (imgRect.Height - layout.Height) * 0.5f));
        }

        if (captionH > 0f && !string.IsNullOrWhiteSpace(view.Block.ImageAlt))
        {
            var capStyle = new TextStyle { FontFamilies = s_bodyFonts, FontSize = 12f, Color = tokens.TextMuted };
            var capLayout = textEngine.CreateLayout(view.Block.ImageAlt, new ParagraphStyle { TextStyle = capStyle }, view.ContentWidth);
            capLayout.Paint(dc, new Point(view.ContentX, imgRect.Bottom + 5f));
        }
    }

    private void DrawTableBlock(
        DrawingContext dc,
        BlockView view,
        ArcDesignTokens tokens,
        bool isDark,
        Color selectionFill)
    {
        var tbl = view.Table;
        if (tbl is null) return;

        int rows = tbl.RowHeights.Length;
        int cols = tbl.ColumnWidths.Length;
        float totalW = tbl.ColumnOffsets[cols];
        float totalH = tbl.RowTops[rows];
        var tableRect = new Rect(view.ContentX, view.Top, totalW, totalH);
        var outerRr = new RoundRect(tableRect, 10f);

        dc.Save();
        dc.ClipRoundRect(outerRr);

        // Background
        dc.FillRect(tableRect, tokens.Surface);

        var selRects = _tableSelRects ??= new List<Rect>(4);
        Color headerFill = new Color(tokens.SurfaceMuted.R, tokens.SurfaceMuted.G, tokens.SurfaceMuted.B, isDark ? 0.72f : 0.80f);
        Color activeCellFill = new Color(tokens.Accent.R, tokens.Accent.G, tokens.Accent.B, isDark ? 0.10f : 0.06f);

        for (int r = 0; r < rows; r++)
        {
            bool isHeaderRow = r < view.Block.TableRows.Length && view.Block.TableRows[r].IsHeader;
            float ry = view.Top + tbl.RowTops[r];
            float rh = tbl.RowHeights[r];

            if (isHeaderRow)
            {
                dc.FillRect(new Rect(view.ContentX, ry, totalW, rh), headerFill);
            }

            for (int c = 0; c < cols; c++)
            {
                float cx = view.ContentX + tbl.ColumnOffsets[c];
                float cw = tbl.ColumnWidths[c];
                var cellRect = new Rect(cx, ry, cw, rh);

                bool isActiveCell = _activeTableCell is { } tc && tc.BlockIndex == view.Index && tc.Row == r && tc.Col == c;
                if (isActiveCell)
                {
                    dc.FillRect(cellRect, activeCellFill);
                }

                // Cell selection highlight
                var cellLayout = tbl.CellLayouts[r, c];
                var textOrigin = new Point(cx + TableCellPadX, ry + TableCellPadY);

                if (isActiveCell && !_activeTableCell!.Value.IsCollapsed && _isFocused)
                {
                    int cellLen = tbl.CellLayoutLengths[r, c];
                    int s0 = Math.Clamp(_activeTableCell.Value.Start, 0, cellLen);
                    int s1 = Math.Clamp(_activeTableCell.Value.End, s0, cellLen);
                    if (s1 > s0)
                    {
                        selRects.Clear();
                        cellLayout.GetSelectionRects(new TextRange(s0, s1), selRects);
                        for (int sr = 0; sr < selRects.Count; sr++)
                        {
                            var rr = selRects[sr];
                            dc.FillRoundRect(new RoundRect(new Rect(textOrigin.X + rr.X, textOrigin.Y + rr.Y, MathF.Max(3f, rr.Width), rr.Height), 2.5f), selectionFill);
                        }
                    }
                }

                cellLayout.Paint(dc, textOrigin);
            }

            // Horizontal row separator
            if (r > 0)
            {
                dc.FillRect(new Rect(view.ContentX, ry, totalW, 1f), tokens.Border);
            }
        }

        // Vertical column separators (highlight dragged column divider)
        for (int c = 1; c < cols; c++)
        {
            float x = view.ContentX + tbl.ColumnOffsets[c];
            bool draggingThis = _columnDrag is { } drag && drag.BlockIndex == view.Index && drag.BorderIndex == c;
            dc.FillRect(new Rect(x, view.Top, draggingThis ? 2f : 1f, totalH), draggingThis ? tokens.Accent : tokens.Border);
        }

        // Active cell accent focus ring
        if (_activeTableCell is { } active && active.BlockIndex == view.Index && active.Row < rows && active.Col < cols)
        {
            var cr = new Rect(
                view.ContentX + tbl.ColumnOffsets[active.Col] + 0.75f,
                view.Top + tbl.RowTops[active.Row] + 0.75f,
                MathF.Max(1f, tbl.ColumnWidths[active.Col] - 1.5f),
                MathF.Max(1f, tbl.RowHeights[active.Row] - 1.5f));
            dc.StrokeRect(cr, tokens.Accent, new Stroke(1.5f));
        }

        dc.Restore();

        // Crisp outer rounded border
        dc.StrokeRoundRect(outerRr, tokens.Border, new Stroke(1f));
    }
}
