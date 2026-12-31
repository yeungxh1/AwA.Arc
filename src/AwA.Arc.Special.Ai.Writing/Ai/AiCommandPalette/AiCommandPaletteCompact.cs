using System;
using System.Collections.Generic;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using AwAUI.Text;

namespace AwA.Arc.Special.Ai;

internal sealed partial class AiCommandPaletteResultsEngine
{
    private readonly AiGlyphCache _compactGlyphs = new();
    internal bool Compact { get; set; }
    internal string? CompactNotice => _noticeText;
    internal string? ResponseTime { get; set; }
    internal float ScrollOffset => _scrollY;

    private void PaintCompact(DrawingContext dc, float width, TextEngine engine, ArcDesignTokens tokens,
        bool dark, ArcMotionLevel motion, AiCommandPaletteLabels labels)
    {
        dc.Save();
        dc.Translate(0, -_scrollY);
        float top = 4;
        var entries = EntriesFor(_view);
        bool answer = _view == AiCommandPaletteView.Answer;
        bool error = answer && _answerState == AiCommandPaletteAnswerState.Failed;
        if (answer) top = PaintResponse(dc, width, engine, tokens, dark, motion, labels);

        if (!error)
        {
            for (int i = 0; i < entries.Count; i++)
            {
                var row = entries[i];
                if (row.IsHeading && i != 0) top += 2;
                row.Bounds = new Rect(4, top, width - 8, row.IsHeading ? 28 : 32);
                top += row.Bounds.Height;
            }

            float alpha = answer ? (float)AiCommandPaletteTokens.EaseEnter(_actionsFadeT) : 1;
            if (alpha < .999f) dc.PushLayer(new LayerOptions(alpha));
            if (ActiveRow is { } active)
            {
                if (_highlightNeedsSnap || !_highlightVisible)
                {
                    StartHighlightGlide(active.Bounds.Top, motion, animate: false);
                    _highlightNeedsSnap = false;
                }
                if (_highlightVisible)
                    dc.FillRoundRect(new RoundRect(new Rect(4, _highlightY, width - 8, 32), 16),
                        ArcSpecialAiParts.WithAlpha(tokens.Accent, dark ? .19f : .08f));
            }

            foreach (var row in entries)
            {
                if (row.Bounds.Bottom < _scrollY || row.Bounds.Top > _scrollY + _viewportHeight) continue;
                if (row.IsHeading)
                    TextAt(dc, engine, row.Text, 12, 16, row.Bounds.Center.Y, tokens.TextSecondary);
                else
                    PaintCompactRow(dc, row, engine, tokens, row.SelectableIndex == ActiveIndex);
            }
            if (alpha < .999f) dc.PopLayer();
        }

        _contentHeight = top + 4;
        ClampScroll();
        dc.Restore();
    }

    private float PaintResponse(DrawingContext dc, float width, TextEngine engine, ArcDesignTokens tokens,
        bool dark, ArcMotionLevel motion, AiCommandPaletteLabels labels)
    {
        const float x = 42;
        bool failed = _answerState == AiCommandPaletteAnswerState.Failed;
        bool done = _answerState == AiCommandPaletteAnswerState.Done;
        _compactGlyphs.Draw(dc, failed ? ArcIcons.CircleAlert : AiMarks.Claude,
            new Rect(16, 12, 16, 16), failed ? tokens.Danger : tokens.Foreground);
        if (failed)
        {
            TextAt(dc, engine, labels.AnswerFailed, 13, x, 20, tokens.TextSecondary);
            if (_actionEntries.Count > 0)
            {
                var retry = _actionEntries[0];
                var button = retry.Bounds = new Rect(width - 97, 4, 81, 32);
                dc.StrokeRoundRect(new RoundRect(button, 12), tokens.Border, s_chipBorderStroke);
                _compactGlyphs.Draw(dc, ArcIcons.RotateCcw, new Rect(button.X + 12, 13, 14, 14), tokens.Foreground);
                TextAt(dc, engine, retry.Text, 13, button.X + 32, 20, tokens.Foreground);
            }
            var error = engine.CreateLayout(_errorMessage ?? string.Empty, MakePara(13, FontWeight.Normal,
                tokens.TextSecondary, maxLines: 4), width - x - 16);
            error.Paint(dc, new Point(x, 38));
            return 44 + error.Height;
        }

        if (_answerState == AiCommandPaletteAnswerState.Thinking)
        {
            PaintThinkingShimmer(dc, labels.Thinking, x, 12, engine, tokens, dark, motion, 1);
        }
        else
        {
            string status = done
                ? (_sources.Count == 0 ? "Answered" : $"Answered from {_sources.Count} sources")
                : (_sources.Count == 0 ? "Answering" : $"Reading {_sources.Count} sources");
            TextAt(dc, engine, status, 13, x, 20, tokens.TextSecondary);
        }

        if (done)
        {
            if (ResponseTime is { } duration)
                TextAt(dc, engine, duration, 12, width - 75, 20, tokens.TextSecondary);
            var copy = new Rect(width - 42, 4, 32, 32);
            _copyBtnRect = new Rect(copy.X, copy.Y - _scrollY, copy.Width, copy.Height);
            if (_copyHovered) dc.FillRoundRect(new RoundRect(copy, 10), tokens.SurfaceMuted);
            _compactGlyphs.Draw(dc, _copyConfirmed ? ArcIcons.Check : ArcIcons.Copy,
                new Rect(copy.X + 9, 13, 14, 14), _copyConfirmed ? tokens.Success : tokens.TextSecondary);
        }

        float y = 36;
        if (_sources.Count != 0)
        {
            float chipX = x;
            float fade = (float)AiCommandPaletteTokens.EaseStandard(_chipsFadeT);
            if (fade < .999f) dc.PushLayer(new LayerOptions(fade));
            for (int index = 0; index < _sources.Count; index++)
            {
                var source = _sources[index];
                var caption = GetCachedLayout(engine, source.Title, 12, FontWeight.Normal, width - x - 64);
                float w = caption.Width + 48;
                if (chipX != x && chipX + w > width - 12)
                {
                    chipX = x;
                    y += 30;
                }
                bool partner = _partnerNumber == index + 1;
                var area = new Rect(chipX, y, w, 24);
                _chipRects.Add(new Rect(chipX, y - _scrollY, w, 24));
                var shape = new RoundRect(area, 12);
                if (partner) dc.FillRoundRect(shape, ArcSpecialAiParts.WithAlpha(tokens.Accent, dark ? .12f : .04f));
                dc.StrokeRoundRect(shape, partner ? AiCommandPaletteTokens.PartnerBorder(tokens, dark) : tokens.Border, s_chipBorderStroke);
                TextAt(dc, engine, IntString(index + 1), 12, chipX + 7, y + 12, tokens.TextSecondary);
                _compactGlyphs.Draw(dc, source.Mark ?? ArcIcons.FileText, new Rect(chipX + 20, y + 6, 12, 12), tokens.Foreground);
                caption.Paint(dc, new Point(chipX + 38, y + 12 - caption.Height / 2),
                    new Paint(partner ? tokens.Foreground : tokens.TextSecondary));
                chipX += w + 6;
            }
            if (fade < .999f) dc.PopLayer();
            y += 34;
        }

        return PaintAnswerText(dc, x, y, width - x - 16, engine, tokens, dark, motion, 1) + 12;
    }

    private void PaintCompactRow(DrawingContext dc, ListEntry row, TextEngine engine, ArcDesignTokens tokens, bool active)
    {
        float cy = row.Bounds.Center.Y;
        float right = row.Bounds.Right - 12;
        var tint = active ? tokens.Accent : tokens.TextSecondary;
        if (row.Icon is { } icon)
            _compactGlyphs.Draw(dc, row.IsAccent ? AiMarks.Claude : icon, new Rect(16, cy - 8, 16, 16),
                row.IsAccent || row.Kind == AiCommandPaletteRowKind.Action || row.Payload is AiCommandPaletteItem { Group: "Connected apps" }
                    ? tokens.Foreground : tint);
        if (row.ActionState != AiCommandPaletteActionState.Idle)
        {
            if (row.ActionState == AiCommandPaletteActionState.Running)
                AiCommandPaletteGlyphs.PaintSpinner(dc, right - 14, cy - 7, 14, tokens.TextSecondary, _spinnerAngle);
            else if (row.ActionState == AiCommandPaletteActionState.Done)
                AiCommandPaletteGlyphs.PaintCheck(dc, right - 14, cy - 7, 14, tokens.Success, s_checkStroke, (float)row.CheckDrawProgress);
            else
                _compactGlyphs.Draw(dc, ArcIcons.CircleAlert, new Rect(right - 14, cy - 7, 14, 14), tokens.Danger);
            right -= 22;
        }
        else if (!string.IsNullOrEmpty(row.Shortcut))
        {
            right = CompactKeys(dc, engine, tokens, row.Shortcut, right, cy, 1) - 8;
        }

        const float left = 42;
        var title = GetCachedLayout(engine, row.Text, 13, FontWeight.Normal, MathF.Max(8, right - left));
        float alpha = (float)AiCommandPaletteTokens.EaseStandard(row.CopyFadeProgress);
        dc.Save();
        dc.ClipRect(new Rect(left, cy - 16, MathF.Max(1, right - left), 32));
        if (alpha < .999f) dc.PushLayer(new LayerOptions(alpha));
        var origin = new Point(left, cy - title.Height / 2);
        var ink = row.ActionState == AiCommandPaletteActionState.Failed ? tokens.Danger : tokens.Foreground;
        title.Paint(dc, origin, new Paint(row.IsAccent ? tokens.TextSecondary : ink));
        if (row.IsAccent)
        {
            dc.Save();
            dc.ClipRect(new Rect(left, cy - 12, 24, 24));
            title.Paint(dc, origin, new Paint(tokens.Foreground));
            dc.Restore();
        }
        float metaX = left + title.Width + 6;
        if (metaX < right - 15 && !string.IsNullOrEmpty(row.Meta))
            TextAt(dc, engine, row.Meta, 12, metaX, cy, tokens.TextSecondary);
        if (alpha < .999f) dc.PopLayer();
        dc.Restore();
    }

    internal static float CompactKeys(DrawingContext dc, TextEngine engine, ArcDesignTokens tokens, string keys,
        float right, float cy, float fade)
    {
        var parts = keys.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        for (int i = parts.Length - 1; i >= 0; i--)
        {
            var glyph = GetCachedLayout(engine, parts[i], 11, FontWeight.Normal, float.PositiveInfinity);
            float w = MathF.Max(18, glyph.Width + 8);
            right -= w;
            dc.StrokeRoundRect(new RoundRect(new Rect(right, cy - 9, w, 18), 9),
                ArcSpecialAiParts.WithAlpha(tokens.Foreground, .1f * fade), s_keycapBorderStroke);
            glyph.Paint(dc, new Point(right + (w - glyph.Width) * .5f, cy - glyph.Height * .5f),
                new Paint(ArcSpecialAiParts.WithAlpha(tokens.TextSecondary, fade)));
            if (i != 0) right -= 3;
        }
        return right;
    }

    private static void TextAt(DrawingContext dc, TextEngine engine, string text, float size, float x, float cy, Color ink)
    {
        var value = GetCachedLayout(engine, text, size, FontWeight.Normal, float.PositiveInfinity);
        value.Paint(dc, new Point(x, cy - value.Height * .5f), new Paint(ink));
    }
}
