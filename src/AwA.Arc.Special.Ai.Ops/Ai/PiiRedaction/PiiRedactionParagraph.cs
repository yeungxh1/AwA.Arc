using System;
using System.Collections.Generic;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using AwAUI.Text;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// Shapes a whole message before drawing its marks. A card number or a phone
/// number can span several lines. Each line gets a separate background, and
/// stream opacity never affects the measured width or the line breaks.
/// </summary>
internal sealed class PiiRedactionParagraph(int? lineHeight = null)
{
    private static readonly string[] s_fonts = ["Geist", "Inter", "SF Pro Text", "Segoe UI", "sans-serif"];
    private static readonly string[] s_mono = ["Geist Mono", "SF Mono", "Menlo", "Consolas", "monospace"];
    private readonly List<Rect> _rects = [];
    private readonly List<Mark> _marks = [];
    private readonly List<Run> _runs = [];
    private int[] _breaks = [];
    private int[] _labels = [];
    private string? _text;
    private TextEngine? _engine;
    private TextLayout? _layout;
    private float _width;
    private bool _chips;
    private IReadOnlyList<int>? _chunkEnds;
    private IReadOnlyList<PiiEntity>? _entities;
    private int _peek;
    private readonly record struct Mark(int Start, int End, PiiType Type, int Chunk);
    private readonly record struct Run(int End, int Chunk, PiiType? Chip);

    private TextStyle Style(bool mono) => new()
    {
        FontFamilies = mono ? s_mono : s_fonts,
        FontSize = mono ? 12 : 13,
        LineHeight = new LineHeight(new PixelLineHeight(lineHeight ?? (mono ? 20 : 19))),
        FontWeight = FontWeight.Normal,
        Color = Color.Black,
    };

    // A mixed monospace/sans run can otherwise add fractional leading to the reserved reply box.
    private float MeasuredHeight(TextLayout layout) => lineHeight is { } h ? layout.LineCount * h : layout.Height;

    public float Measure(
        TextEngine engine, float width, string text,
        bool chips = false, IReadOnlyList<int>? chunks = null, IReadOnlyList<PiiEntity>? entities = null, int peek = -1)
    {
        if (_layout is not null && _engine == engine && _text == text && _chips == chips && _chunkEnds == chunks
            && _entities == entities && _peek == peek && MathF.Abs(_width - width) < .1f)
            return MeasuredHeight(_layout);

        _engine = engine;
        _text = text;
        _width = width;
        _chips = chips;
        _chunkEnds = chunks;
        _entities = entities;
        _peek = peek;
        _marks.Clear();
        _runs.Clear();
        var paragraph = new ParagraphStyle { TextStyle = Style(false), WhiteSpace = WhiteSpace.PreWrap };
        if (!chips)
        {
            _layout = engine.CreateLayout(text, paragraph, width);
            return MeasuredHeight(_layout);
        }

        var builder = engine.CreateParagraphBuilder(paragraph);
        int cursor = 0, offset = 0, chunk = 0;
        void AppendText(int end)
        {
            while (cursor < end)
            {
                while (chunks is not null && chunk < chunks.Count && cursor >= chunks[chunk]) ++chunk;
                int stop = chunks is not null && chunk < chunks.Count ? Math.Min(end, chunks[chunk]) : end;
                builder.AddText(text[cursor..stop]);
                cursor = stop;
                _runs.Add(new Run(cursor + offset, chunk, null));
            }
        }

        void AppendToken(int position, int length, PiiType type, string? revealed = null)
        {
            AppendText(position);
            while (chunks is not null && chunk < chunks.Count && cursor >= chunks[chunk]) ++chunk;
            int start = cursor + offset;
            string value = revealed ?? text.Substring(cursor, length);
            builder.PushStyle(Style(revealed is null));
            builder.AddText("\u00a0" + value + "\u00a0");
            builder.Pop();
            offset += value.Length + 2 - length;
            cursor += length;
            _marks.Add(new Mark(start, cursor + offset, type, chunk));
            _runs.Add(new Run(cursor + offset, chunk, type));
        }

        if (entities is null)
        {
            foreach (var token in PiiRedactor.FindPlaceholders(text))
                AppendToken(token.Start, token.Length, token.Type);
        }
        else
        {
            // A user can also type a literal "[NAME_1]". Only a detector match is interactive.
            for (int i = 0; i < entities.Count; i++)
            {
                var entity = entities[i];
                AppendToken(entity.PromptStart, entity.Token.Length + 2, entity.Type, peek == i ? entity.Value : null);
            }
        }
        AppendText(text.Length);
        _layout = builder.Build();
        _layout.Layout(width);
        _breaks = new int[Math.Max(0, _runs.Count - 1)];
        _labels = new int[_runs.Count];
        for (int i = 0; i < _runs.Count; i++)
        {
            if (i < _breaks.Length) _breaks[i] = _runs[i].End;
            _labels[i] = i;
        }
        return MeasuredHeight(_layout);
    }

    public void Highlight(DrawingContext dc, int start, int end, Color fill)
    {
        _rects.Clear();
        if (_layout is null || fill.A <= .001f || start >= end) return;
        _layout.GetSelectionRects(new TextRange(start, end), _rects);
        foreach (var r in _rects)
        {
            float pad = _chips ? 0 : 2;
            var region = new Rect(r.X - pad, r.Y + (_chips ? 1.5f : .5f), r.Width + 2 * pad, MathF.Max(1, r.Height - (_chips ? 3f : 1f)));
            dc.FillRoundRect(new RoundRect(region, 7), fill);
        }
    }

    public void PaintText(DrawingContext dc, Color ink)
        => _layout?.Paint(dc, Point.Zero, new Paint(ink));

    public void PaintChips(
        DrawingContext dc, ArcDesignTokens tokens, Func<PiiType, Color> colorForType, float opacity,
        List<PiiRedactionMessageEngine.EntityHitRect>? hitRects = null, double[]? opacities = null)
    {
        if (_layout is null || opacity <= .001f) return;
        float Alpha(int chunk) => opacities is null ? opacity : chunk < opacities.Length ? opacity * (float)opacities[chunk] : 0;
        for (int i = 0; i < _marks.Count; i++)
        {
            var mark = _marks[i];
            float a = Alpha(mark.Chunk);
            if (a <= .001f) continue;
            Highlight(dc, mark.Start, mark.End, ArcSpecialAiParts.WithAlpha(colorForType(mark.Type), a * .16f));
            if (hitRects is not null)
                foreach (var rect in _rects) hitRects.Add(new PiiRedactionMessageEngine.EntityHitRect(i, rect));
        }
        for (int i = 0; i < _runs.Count; i++)
        {
            var run = _runs[i];
            float a = Alpha(run.Chunk);
            if (a <= .001f) continue;
            Color color = run.Chip is { } type
                ? PiiRedactionToken.LerpColor(colorForType(type), tokens.Foreground, .35f)
                : tokens.Foreground;
            _layout.Paint(dc, Point.Zero, _breaks, _labels, i, new Paint(ArcSpecialAiParts.WithAlpha(color, a)));
        }
    }
}
