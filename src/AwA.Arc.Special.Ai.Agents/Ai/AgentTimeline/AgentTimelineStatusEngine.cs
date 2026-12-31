using System;
using System.Collections.Generic;
using System.Numerics;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using AwAUI.Svg;
using AwAUI.Text;

namespace AwA.Arc.Special.Ai;

/// <summary>A note line of the span inspector card: an SVG icon and text (danger-colored for failures).</summary>
internal readonly record struct AgentTimelineCardNote(SvgDocument Icon, string Text, bool IsDanger);

/// <summary>Snapshot of what the span inspector card shows (always the span's final numbers).</summary>
internal sealed class AgentTimelineCardInfo
{
    public int Span { get; init; } = -1;
    public string Key { get; init; } = string.Empty;
    public Color Dot { get; init; }
    public string Agent { get; init; } = string.Empty;
    public string? Model { get; init; }
    public string Label { get; init; } = string.Empty;
    public string? Tool { get; init; }
    public SvgDocument? ToolMark { get; init; }
    public string Kind { get; init; } = string.Empty;
    public string Duration { get; init; } = string.Empty;
    public string? Tokens { get; init; }
    public IReadOnlyList<AgentTimelineCardNote> Notes { get; init; } = [];
}

/// <summary>
/// Retained <see cref="DrawingSurface"/> engine for <c>AgentTimelineStatusLine</c> (1:1 port of TKCode.Arc):
/// crossfading counters layer (shimmering Running/Live word, Paused, Ready; width-reserved right-aligned tabular
/// time, tokens, cost) and finished summary layer (<c>CircleCheck</c> + agents · duration · speedup · cost).
/// Zero DOM rebuilds per frame.
/// </summary>
internal sealed class AgentTimelineStatusEngine
{
    private const double EnterDuration = 0.16;
    private const double ExitDuration = 0.10;
    private const double ShimmerPeriod = 1.6;
    private const float FontSize = 13f;
    private const float LineHeight = 18.85f;

    private static readonly FontFeature[] s_tabular = [new FontFeature("tnum", 1)];

    private Dictionary<(string Text, bool Tabular), TextLayout>? _cache;
    private TextEngine? _engine;

    private readonly TimelineTween[] _wordFades = [new(0.0), new(0.0), new(0.0), new(0.0)];
    private TimelineTween _countersFade = new(1.0);
    private TimelineTween _summaryFade = new(0.0);

    private string[] _words = ["Running", "Paused", "Ready", "Live"];
    private string _tokensUnit = "tokens";
    private string _timeText = "0.0s";
    private string _tokensText = "0";
    private string _costText = "$0.00";
    private string _finalTime = string.Empty;
    private string _finalTokens = string.Empty;
    private string _finalCost = string.Empty;
    private string _summaryAgents = string.Empty;
    private string _summaryTime = string.Empty;
    private string _summarySpeedup = string.Empty;
    private string _summaryCost = string.Empty;
    private string _countersAccessibleName = string.Empty;
    private string _summaryAccessibleName = string.Empty;

    private int _wordIndex = -1;
    private bool _showsSummary;
    private bool _shimmerActive;
    private double _wall;
    private double _shimmerPhase;
    private float _lastMeasuredHeight = LineHeight;

    public bool ShowsSummary => _showsSummary;
    public int WordIndex => _wordIndex;
    public (string Time, string Tokens, string Cost) Counters => (_timeText, _tokensText, _costText);
    public (string Time, string Tokens, string Cost) Finals => (_finalTime, _finalTokens, _finalCost);
    public string SummaryText => string.Join(" · ", _summaryAgents, _summaryTime, _summarySpeedup, _summaryCost);
    public string AccessibleName => _showsSummary ? _summaryAccessibleName : _countersAccessibleName;

    public void SetWords(AgentTimelineLabels labels)
    {
        _words = [labels.Running, labels.Paused, labels.Ready, labels.Live];
        _tokensUnit = labels.TokensUnit;
    }

    public void SetPhase(AgentTimelinePhase phase, double wall, bool animate)
    {
        _wall = Math.Max(_wall, wall);
        int idx = phase switch
        {
            AgentTimelinePhase.Running => 0,
            AgentTimelinePhase.Paused => 1,
            AgentTimelinePhase.Ready => 2,
            AgentTimelinePhase.Live => 3,
            _ => _wordIndex,
        };
        _shimmerActive = phase is AgentTimelinePhase.Running or AgentTimelinePhase.Live;

        if (idx != _wordIndex)
        {
            _wordIndex = idx;
            for (int i = 0; i < _wordFades.Length; i++)
            {
                Fade(ref _wordFades[i], i == idx ? 1.0 : 0.0, animate);
            }
        }

        bool summary = phase == AgentTimelinePhase.Finished;
        if (summary != _showsSummary || Math.Abs(_countersFade.Target - (summary ? 0.0 : 1.0)) > 1e-9)
        {
            _showsSummary = summary;
            Fade(ref _countersFade, summary ? 0.0 : 1.0, animate);
            Fade(ref _summaryFade, summary ? 1.0 : 0.0, animate);
        }
    }

    public void SetCounters(string time, string tokens, string cost, string accessibleName)
    {
        _timeText = time;
        _tokensText = tokens;
        _costText = cost;
        _countersAccessibleName = accessibleName;
    }

    public void SetFinals(string time, string tokens, string cost)
    {
        _finalTime = time;
        _finalTokens = tokens;
        _finalCost = cost;
    }

    public void SetSummary(string agents, string time, string speedup, string cost, string accessibleName)
    {
        _summaryAgents = agents;
        _summaryTime = time;
        _summarySpeedup = speedup;
        _summaryCost = cost;
        _summaryAccessibleName = accessibleName;
    }

    public bool Advance(double wall, double dt, bool full)
    {
        _wall = Math.Max(_wall, wall);
        bool dirty = IsAnimating(full);
        if (_shimmerActive && full)
        {
            _shimmerPhase = (_shimmerPhase + Math.Clamp(dt, 0.0, 0.1) / ShimmerPeriod) % 1.0;
            dirty = true;
        }
        return dirty;
    }

    public bool IsAnimating(bool full)
    {
        if (_shimmerActive && full) return true;
        if (_countersFade.IsMoving(_wall) || _summaryFade.IsMoving(_wall)) return true;
        for (int i = 0; i < _wordFades.Length; i++)
        {
            if (_wordFades[i].IsMoving(_wall)) return true;
        }
        return false;
    }

    private void Fade(ref TimelineTween tween, double target, bool animate)
    {
        if (!animate)
        {
            tween.Jump(target);
            return;
        }
        if (Math.Abs(tween.Target - target) < 1e-9 && !tween.IsMoving(_wall))
        {
            return;
        }
        tween.Tween(target, _wall, target > 0.0 ? EnterDuration : ExitDuration, target > 0.0 ? TimelineEase.Enter : TimelineEase.Standard);
    }

    public Size Measure(TextEngine engine, float availableWidth)
    {
        EnsureEngine(engine);
        float avail = float.IsFinite(availableWidth) && availableWidth > 20f ? availableWidth : 696f;
        float h1 = MeasureCountersHeight(engine, avail);
        float h2 = MeasureSummaryHeight(engine, avail);
        _lastMeasuredHeight = MathF.Max(LineHeight, MathF.Max(h1, h2));
        return new Size(avail, _lastMeasuredHeight);
    }

    public void Paint(DrawingContext dc, TextEngine engine, Rect bounds, AgentTimelinePalette palette, bool full)
    {
        EnsureEngine(engine);
        float cAlpha = (float)Math.Clamp(_countersFade.Value(_wall), 0.0, 1.0);
        float sAlpha = (float)Math.Clamp(_summaryFade.Value(_wall), 0.0, 1.0);

        if (cAlpha > 0.005f)
        {
            PaintCountersLayer(dc, engine, bounds, palette, cAlpha, full);
        }
        if (sAlpha > 0.005f)
        {
            PaintSummaryLayer(dc, engine, bounds, palette, sAlpha);
        }
    }

    private float MeasureCountersHeight(TextEngine engine, float maxW)
    {
        float dotW = GetLayout(engine, "·", false).Width + 7.3f;
        float wordW = MaxWordWidth(engine);
        float timeW = MathF.Max(GetLayout(engine, _timeText, true).Width, string.IsNullOrEmpty(_finalTime) ? 0f : GetLayout(engine, _finalTime, true).Width);
        float tokValW = MathF.Max(GetLayout(engine, _tokensText, true).Width, string.IsNullOrEmpty(_finalTokens) ? 0f : GetLayout(engine, _finalTokens, true).Width);
        float tokUnitW = GetLayout(engine, _tokensUnit, false).Width;
        float costW = MathF.Max(GetLayout(engine, _costText, true).Width, string.IsNullOrEmpty(_finalCost) ? 0f : GetLayout(engine, _finalCost, true).Width);

        ReadOnlySpan<float> groups = [wordW + dotW, timeW + dotW, tokValW + 4f + tokUnitW + dotW, costW];
        return FlowHeight(groups, maxW);
    }

    private float MeasureSummaryHeight(TextEngine engine, float maxW)
    {
        float dotW = GetLayout(engine, "·", false).Width + 7.3f;
        float agentsW = 16f + 6f + GetLayout(engine, _summaryAgents, false).Width;
        float timeW = GetLayout(engine, _summaryTime, true).Width;
        float speedupW = GetLayout(engine, _summarySpeedup, false).Width;
        float costW = GetLayout(engine, _summaryCost, true).Width;

        ReadOnlySpan<float> groups = [agentsW + dotW, timeW + dotW, speedupW + dotW, costW];
        return FlowHeight(groups, maxW);
    }

    private static float FlowHeight(ReadOnlySpan<float> widths, float maxW)
    {
        float x = 0f;
        int lines = 1;
        for (int i = 0; i < widths.Length; i++)
        {
            float w = widths[i];
            if (x > 0f && x + w > maxW + 0.5f)
            {
                lines++;
                x = 0f;
            }
            x += w;
        }
        return lines * LineHeight;
    }

    private void PaintCountersLayer(DrawingContext dc, TextEngine engine, Rect bounds, AgentTimelinePalette palette, float alpha, bool full)
    {
        var dotLayout = GetLayout(engine, "·", false);
        float dotGapL = 3.5f;
        float dotGapR = 3.8f;
        float dotFullW = dotGapL + dotLayout.Width + dotGapR;

        float wordW = MaxWordWidth(engine);
        var timeLayout = GetLayout(engine, _timeText, true);
        float timeW = MathF.Max(timeLayout.Width, string.IsNullOrEmpty(_finalTime) ? 0f : GetLayout(engine, _finalTime, true).Width);
        var tokLayout = GetLayout(engine, _tokensText, true);
        float tokValW = MathF.Max(tokLayout.Width, string.IsNullOrEmpty(_finalTokens) ? 0f : GetLayout(engine, _finalTokens, true).Width);
        var unitLayout = GetLayout(engine, _tokensUnit, false);
        var costLayout = GetLayout(engine, _costText, true);
        float costW = MathF.Max(costLayout.Width, string.IsNullOrEmpty(_finalCost) ? 0f : GetLayout(engine, _finalCost, true).Width);

        float maxW = bounds.Width;
        float x = 0f;
        float y = 0f;

        Color fg = ArcSpecialAiParts.WithAlpha(palette.Foreground, palette.Foreground.A * alpha);
        Color sec = ArcSpecialAiParts.WithAlpha(palette.Neutral, palette.Neutral.A * alpha);
        Color muted = ArcSpecialAiParts.WithAlpha(palette.Muted, palette.Muted.A * alpha);
        var fgPaint = new Paint(fg);
        var secPaint = new Paint(sec);
        var mutedPaint = new Paint(muted);

        // Group 0: Status word (with animated shimmer for Running / Live in Full motion) + dot
        float g0 = wordW + dotFullW;
        for (int i = 0; i < _words.Length; i++)
        {
            float wa = (float)Math.Clamp(_wordFades[i].Value(_wall), 0.0, 1.0) * alpha;
            if (wa <= 0.005f) continue;
            var wl = GetLayout(engine, _words[i], false);
            float ty = bounds.Y + y + (LineHeight - wl.Height) * 0.5f;
            bool shimmers = full && (i == 0 || i == 3) && _shimmerActive;
            if (shimmers)
            {
                float wave = 0.72f + 0.28f * MathF.Sin((float)(_shimmerPhase * Math.Tau));
                Color shimmerCol = Oklch.MixOklab(palette.Muted, palette.Foreground, wave);
                wl.Paint(dc, new Point(bounds.X + x, ty), new Paint(ArcSpecialAiParts.WithAlpha(shimmerCol, shimmerCol.A * wa)));
            }
            else
            {
                wl.Paint(dc, new Point(bounds.X + x, ty), new Paint(ArcSpecialAiParts.WithAlpha(palette.Foreground, palette.Foreground.A * wa)));
            }
        }
        PaintDot(dc, dotLayout, bounds.X + x + wordW + dotGapL, bounds.Y + y, mutedPaint);
        x += g0;

        // Group 1: Right-aligned time + dot
        float g1 = timeW + dotFullW;
        Wrap(ref x, ref y, g1, maxW);
        timeLayout.Paint(dc, new Point(bounds.X + x + (timeW - timeLayout.Width), bounds.Y + y + (LineHeight - timeLayout.Height) * 0.5f), fgPaint);
        PaintDot(dc, dotLayout, bounds.X + x + timeW + dotGapL, bounds.Y + y, mutedPaint);
        x += g1;

        // Group 2: Right-aligned tokens + unit + dot
        float g2 = tokValW + 4f + unitLayout.Width + dotFullW;
        Wrap(ref x, ref y, g2, maxW);
        tokLayout.Paint(dc, new Point(bounds.X + x + (tokValW - tokLayout.Width), bounds.Y + y + (LineHeight - tokLayout.Height) * 0.5f), fgPaint);
        unitLayout.Paint(dc, new Point(bounds.X + x + tokValW + 4f, bounds.Y + y + (LineHeight - unitLayout.Height) * 0.5f), secPaint);
        PaintDot(dc, dotLayout, bounds.X + x + tokValW + 4f + unitLayout.Width + dotGapL, bounds.Y + y, mutedPaint);
        x += g2;

        // Group 3: Right-aligned cost
        Wrap(ref x, ref y, costW, maxW);
        costLayout.Paint(dc, new Point(bounds.X + x + (costW - costLayout.Width), bounds.Y + y + (LineHeight - costLayout.Height) * 0.5f), fgPaint);
    }

    private void PaintSummaryLayer(DrawingContext dc, TextEngine engine, Rect bounds, AgentTimelinePalette palette, float alpha)
    {
        var dotLayout = GetLayout(engine, "·", false);
        float dotGapL = 3.5f;
        float dotGapR = 3.8f;
        float dotFullW = dotGapL + dotLayout.Width + dotGapR;

        var agentsLayout = GetLayout(engine, _summaryAgents, false);
        var timeLayout = GetLayout(engine, _summaryTime, true);
        var speedupLayout = GetLayout(engine, _summarySpeedup, false);
        var costLayout = GetLayout(engine, _summaryCost, true);

        float maxW = bounds.Width;
        float x = 0f;
        float y = 0f;

        var fgPaint = new Paint(ArcSpecialAiParts.WithAlpha(palette.Foreground, palette.Foreground.A * alpha));
        var mutedPaint = new Paint(ArcSpecialAiParts.WithAlpha(palette.Muted, palette.Muted.A * alpha));
        Color successCol = ArcSpecialAiParts.WithAlpha(palette.Success, palette.Success.A * alpha);

        // Group 0: CircleCheck + agents + dot
        float g0 = 16f + 6f + agentsLayout.Width + dotFullW;
        ArcIcons.CircleCheck.Draw(dc, new Rect(bounds.X + x, bounds.Y + y + (LineHeight - 16f) * 0.5f, 16f, 16f), new SvgRenderOptions { CurrentColor = successCol });
        agentsLayout.Paint(dc, new Point(bounds.X + x + 22f, bounds.Y + y + (LineHeight - agentsLayout.Height) * 0.5f), fgPaint);
        PaintDot(dc, dotLayout, bounds.X + x + 22f + agentsLayout.Width + dotGapL, bounds.Y + y, mutedPaint);
        x += g0;

        // Group 1: duration + dot
        float g1 = timeLayout.Width + dotFullW;
        Wrap(ref x, ref y, g1, maxW);
        timeLayout.Paint(dc, new Point(bounds.X + x, bounds.Y + y + (LineHeight - timeLayout.Height) * 0.5f), fgPaint);
        PaintDot(dc, dotLayout, bounds.X + x + timeLayout.Width + dotGapL, bounds.Y + y, mutedPaint);
        x += g1;

        // Group 2: speedup + dot
        float g2 = speedupLayout.Width + dotFullW;
        Wrap(ref x, ref y, g2, maxW);
        speedupLayout.Paint(dc, new Point(bounds.X + x, bounds.Y + y + (LineHeight - speedupLayout.Height) * 0.5f), fgPaint);
        PaintDot(dc, dotLayout, bounds.X + x + speedupLayout.Width + dotGapL, bounds.Y + y, mutedPaint);
        x += g2;

        // Group 3: cost
        Wrap(ref x, ref y, costLayout.Width, maxW);
        costLayout.Paint(dc, new Point(bounds.X + x, bounds.Y + y + (LineHeight - costLayout.Height) * 0.5f), fgPaint);
    }

    private static void PaintDot(DrawingContext dc, TextLayout dotLayout, float x, float y, Paint paint)
        => dotLayout.Paint(dc, new Point(x, y + (LineHeight - dotLayout.Height) * 0.5f), paint);

    private static void Wrap(ref float x, ref float y, float w, float maxW)
    {
        if (x > 0f && x + w > maxW + 0.5f)
        {
            x = 0f;
            y += LineHeight;
        }
    }

    private float MaxWordWidth(TextEngine engine)
    {
        float max = 0f;
        for (int i = 0; i < _words.Length; i++)
        {
            float w = GetLayout(engine, _words[i], false).Width;
            if (w > max) max = w;
        }
        return max;
    }

    private void EnsureEngine(TextEngine engine)
    {
        if (!ReferenceEquals(_engine, engine))
        {
            _engine = engine;
            _cache?.Clear();
        }
    }

    private TextLayout GetLayout(TextEngine engine, string text, bool tabular)
    {
        text ??= string.Empty;
        var key = (text, tabular);
        var cache = _cache ??= new Dictionary<(string Text, bool Tabular), TextLayout>(64);
        if (!cache.TryGetValue(key, out var layout))
        {
            if (cache.Count > 128) cache.Clear();
            var style = new TextStyle
            {
                FontFamilies = AgentTimelineLayout.UiFonts,
                FontSize = FontSize,
                FontWeight = FontWeight.Normal,
                Color = Color.Black,
                Features = tabular ? s_tabular : null,
            };
            layout = engine.CreateLayout(text, new ParagraphStyle { TextStyle = style, MaxLines = 1 }, float.PositiveInfinity);
            cache[key] = layout;
        }
        return layout;
    }
}

/// <summary>
/// Retained <see cref="DrawingSurface"/> engine for the left agent label column (1:1 port of
/// <c>TKCode.Arc.AgentTimelineLabelColumn</c>): 44 px rows aligned identically with the plot, 8 px colored dot,
/// truncated 14 px Medium name, and (when wide) 12 px model mark + muted model name.
/// </summary>
internal sealed class AgentTimelineLabelsEngine
{
    private Dictionary<(string Text, float MaxW, bool IsName), TextLayout>? _cache;
    private TextEngine? _engine;
    private AgentTimelineModel _model = AgentTimelineModel.Empty;
    private AgentTimelineColumns _columns = AgentTimelineColumns.Resolve(744, false);
    private bool _scrolled;

    public bool IsNarrow => _columns.Narrow;
    public double Width => _columns.LabelWidth;

    public void SetState(AgentTimelineModel model, AgentTimelineColumns columns, bool scrolled)
    {
        _model = model;
        _columns = columns;
        _scrolled = scrolled;
    }

    public Size Measure()
        => new((float)Width, (float)AgentTimelineLayout.PlotHeight(_model.Rows.Length));

    public void Paint(DrawingContext dc, TextEngine engine, Rect bounds, AgentTimelinePalette palette, AgentTimelinePlotEngine plot)
    {
        if (!ReferenceEquals(_engine, engine))
        {
            _engine = engine;
            _cache?.Clear();
        }

        float padLeft = (float)_columns.Padding;
        float padRight = _columns.Padding == 8 ? 4f : 12f;
        float textLeft = bounds.X + padLeft + 8f + 10f; // 8px dot + 10px gap
        float textMaxW = MathF.Max(20f, bounds.Right - padRight - textLeft);

        var namePaint = new Paint(palette.Foreground);
        var modelPaint = new Paint(palette.Muted);

        for (int i = 0; i < _model.Rows.Length; i++)
        {
            var agent = _model.Rows[i].Agent;
            float rowTop = bounds.Y + (float)AgentTimelineLayout.RowTop(i);
            float rowH = (float)AgentTimelineLayout.RowHeight;
            bool showModel = !IsNarrow && !string.IsNullOrEmpty(agent.Model);

            var nameLayout = GetLayout(engine, agent.Name, textMaxW, isName: true);
            float contentH = showModel ? (19.6f + 16.8f) : 19.6f;
            float contentTop = rowTop + (rowH - contentH) * 0.5f;

            // 8 px color dot vertically centered with the agent name line
            Color dotColor = plot.RowPalette(i)?.Solid ?? palette.DefaultColor(i);
            float dotCx = bounds.X + padLeft + 4f;
            float dotCy = contentTop + 19.6f * 0.5f;
            ArcSpecialAiParts.DrawCircle(dc, dotCx, dotCy, 4f, dotColor);

            // Agent name (14 px Medium, truncated)
            nameLayout.Paint(dc, new Point(textLeft, contentTop + (19.6f - nameLayout.Height) * 0.5f), namePaint);

            // Model line (12 px Muted with 12 px mark)
            if (showModel)
            {
                float modelY = contentTop + 19.6f;
                var mark = agent.ModelMark ?? ArcIcons.Sparkles;
                Color markCol = agent.ModelMarkColor ?? palette.Neutral;
                mark.Draw(dc, new Rect(textLeft, modelY + (16.8f - 12f) * 0.5f, 12f, 12f), new SvgRenderOptions { CurrentColor = markCol });
                float modelTextLeft = textLeft + 12f + 5f;
                float modelMaxW = MathF.Max(16f, bounds.Right - padRight - modelTextLeft);
                var modelLayout = GetLayout(engine, agent.Model, modelMaxW, isName: false);
                modelLayout.Paint(dc, new Point(modelTextLeft, modelY + (16.8f - modelLayout.Height) * 0.5f), modelPaint);
            }
        }

        // 1 px vertical divider when plot is scrolled horizontally
        if (_scrolled)
        {
            float dx = bounds.Right - 0.5f;
            dc.DrawLine(new Point(dx, bounds.Y), new Point(dx, bounds.Bottom), palette.Border, AgentTimelinePalette.Stroke1);
        }
    }

    private TextLayout GetLayout(TextEngine engine, string text, float maxW, bool isName)
    {
        float qw = MathF.Floor(MathF.Max(16f, maxW));
        var key = (text ?? string.Empty, qw, isName);
        var cache = _cache ??= new Dictionary<(string Text, float MaxW, bool IsName), TextLayout>(64);
        if (!cache.TryGetValue(key, out var layout))
        {
            if (cache.Count > 128) cache.Clear();
            var style = new TextStyle
            {
                FontFamilies = AgentTimelineLayout.UiFonts,
                FontSize = isName ? 13f : 12f,
                FontWeight = isName ? FontWeight.Medium : FontWeight.Normal,
                Color = Color.Black,
            };
            var para = new ParagraphStyle
            {
                TextStyle = style,
                MaxLines = 1,
                Ellipsis = ParagraphStyle.HorizontalEllipsis,
            };
            layout = engine.CreateLayout(text ?? string.Empty, para, qw);
            cache[key] = layout;
        }
        return layout;
    }
}

/// <summary>
/// Retained <see cref="DrawingSurface"/> engine for the footer legend (1:1 port of TKCode.Arc legend swatches):
/// Thinking (14x8 tint), Tool call (14x8 solid neutral), Waiting (14x8 hatched + inset), Handoff (CornerDownRight),
/// Failed (CircleX danger). Wraps cleanly on narrow containers.
/// </summary>
internal sealed class AgentTimelineLegendEngine
{
    private const float ItemGap = 15.5f;
    private const float LineGap = 4f;
    private const float LineHeight = 17.5f;
    private const float SwatchW = 14f;
    private const float SwatchH = 8f;

    private Dictionary<string, TextLayout>? _cache;
    private TextEngine? _engine;
    private string[] _items = ["Thinking", "Tool call", "Waiting", "Handoff", "Failed"];

    public void SetLabels(AgentTimelineLabels labels)
    {
        _items = [labels.Thinking, labels.ToolCall, labels.Waiting, labels.Handoff, labels.Failed];
    }

    public Size Measure(TextEngine engine, float availableWidth)
    {
        EnsureEngine(engine);
        float maxW = float.IsFinite(availableWidth) && availableWidth > 40f ? availableWidth : 420f;
        float x = 0f;
        float widest = 0f;
        int lines = 1;
        for (int i = 0; i < 5; i++)
        {
            float w = ItemWidth(engine, i);
            if (x > 0f && x + ItemGap + w > maxW + 0.5f)
            {
                widest = MathF.Max(widest, x);
                x = 0f;
                lines++;
            }
            if (x > 0f) x += ItemGap;
            x += w;
        }
        widest = MathF.Max(widest, x);
        return new Size(MathF.Min(MathF.Round(widest), maxW), lines * LineHeight + (lines - 1) * LineGap);
    }

    public void Paint(DrawingContext dc, TextEngine engine, Rect bounds, AgentTimelinePalette palette)
    {
        EnsureEngine(engine);
        float maxW = bounds.Width;
        float x = 0f;
        float y = 0f;
        var textPaint = new Paint(palette.Neutral);

        for (int i = 0; i < 5; i++)
        {
            float w = ItemWidth(engine, i);
            if (x > 0f && x + ItemGap + w > maxW + 0.5f)
            {
                x = 0f;
                y += LineHeight + LineGap;
            }
            if (x > 0f) x += ItemGap;

            float ix = bounds.X + x;
            float iy = bounds.Y + y;

            if (i < 3)
            {
                float sy = iy + (LineHeight - SwatchH) * 0.5f;
                var sRect = new Rect(ix, sy, SwatchW, SwatchH);
                var sBox = new RoundRect(sRect, 3f);
                if (i == 0)
                {
                    dc.FillRoundRect(in sBox, palette.LegendThinking);
                }
                else if (i == 1)
                {
                    dc.FillRoundRect(in sBox, palette.Neutral);
                }
                else
                {
                    dc.Save();
                    dc.ClipRoundRect(in sBox);
                    float pitch = 4f * MathF.Sqrt(2f);
                    for (float hx = sRect.Right - 0.5f * MathF.Sqrt(2f); hx > sRect.Left - SwatchH - 1f; hx -= pitch)
                    {
                        dc.DrawLine(new Point(hx - 1f, sRect.Bottom + 1f), new Point(hx + SwatchH + 1f, sRect.Top - 1f), palette.LegendHatch, AgentTimelinePalette.Stroke1);
                    }
                    dc.Restore();
                    var inset = new RoundRect(new Rect(sRect.X + 0.5f, sRect.Y + 0.5f, SwatchW - 1f, SwatchH - 1f), 2.5f);
                    dc.StrokeRoundRect(in inset, palette.LegendInset, AgentTimelinePalette.Stroke1);
                }
                var tl = GetLayout(engine, _items[i]);
                tl.Paint(dc, new Point(ix + SwatchW + 6f, iy + (LineHeight - tl.Height) * 0.5f), textPaint);
            }
            else
            {
                float gy = iy + (LineHeight - 13f) * 0.5f;
                var glyph = i == 3 ? ArcIcons.CornerDownRight : ArcIcons.CircleX;
                Color col = i == 3 ? palette.Muted : palette.Danger;
                glyph.Draw(dc, new Rect(ix, gy, 13f, 13f), new SvgRenderOptions { CurrentColor = col });
                var tl = GetLayout(engine, _items[i]);
                tl.Paint(dc, new Point(ix + 13f + 6f, iy + (LineHeight - tl.Height) * 0.5f), textPaint);
            }

            x += w;
        }
    }

    private float ItemWidth(TextEngine engine, int index)
    {
        float markW = index < 3 ? SwatchW : 13f;
        return markW + 6f + GetLayout(engine, _items[index]).Width;
    }

    private void EnsureEngine(TextEngine engine)
    {
        if (!ReferenceEquals(_engine, engine))
        {
            _engine = engine;
            _cache?.Clear();
        }
    }

    private TextLayout GetLayout(TextEngine engine, string text)
    {
        var cache = _cache ??= new Dictionary<string, TextLayout>(16, StringComparer.Ordinal);
        if (!cache.TryGetValue(text, out var layout))
        {
            var style = new TextStyle
            {
                FontFamilies = AgentTimelineLayout.UiFonts,
                FontSize = 12f,
                FontWeight = FontWeight.Normal,
                Color = Color.Black,
            };
            layout = engine.CreateLayout(text, new ParagraphStyle { TextStyle = style, MaxLines = 1 }, float.PositiveInfinity);
            cache[text] = layout;
        }
        return layout;
    }
}

/// <summary>
/// Retained <see cref="DrawingSurface"/> engine for the floating 280 px span inspector card (1:1 port of
/// <c>TKCode.Arc.AgentTimelineCard</c>): 160 ms fade-in + 3 px rise, critically-damped glide spring between spans,
/// smooth height spring, 80 ms exit grace + 120 ms fade-out, and 0 DOM rebuilds while hovering or gliding.
/// </summary>
internal sealed class AgentTimelineCardEngine
{
    public const double EnterFade = 0.16;
    public const double ExitFade = 0.12;
    public const double ExitGrace = 0.08;

    private static readonly FontFeature[] s_tabular = [new FontFeature("tnum", 1)];

    private AgentTimelineCardInfo? _info;
    private bool _shown;
    private bool _visible;
    private int _span = -1;
    private string _key = string.Empty;
    private double _wall;

    private TimelineSpring _posX = new(0.0);
    private TimelineSpring _posY = new(0.0);
    private TimelineSpring _rise = new(0.0);
    private TimelineSpring _height = new(80.0);
    private TimelineTween _fade = new(0.0);

    private double _targetHeight = 80.0;
    private TextEngine? _lastEngine;

    public bool IsShown => _shown;
    public bool IsVisible => _visible;
    public int Span => _span;
    public AgentTimelineCardInfo? CurrentInfo => _info;
    public Point Target => new((float)_posX.Target, (float)_posY.Target);
    public double TargetHeight => _targetHeight;
    public double Opacity => Math.Clamp(_fade.Value(_wall), 0.0, 1.0);

    public bool IsAnimating =>
        _visible && (_posX.IsMoving || _posY.IsMoving || _rise.IsMoving || _height.IsMoving || _fade.IsMoving(_wall));

    public void Show(AgentTimelineCardInfo info, Func<double, Point> place, double wall, ArcMotionLevel motionLevel)
    {
        _wall = Math.Max(_wall, wall);
        bool full = motionLevel == ArcMotionLevel.Full;

        if (_shown && _visible && info.Span == _span && string.Equals(info.Key, _key, StringComparison.Ordinal))
        {
            var movedTarget = place(_targetHeight);
            _posX.SetTarget(movedTarget.X, full);
            _posY.SetTarget(movedTarget.Y, full);
            return;
        }

        _info = info;
        _targetHeight = EstimateHeight(info, _lastEngine);
        var target = place(_targetHeight);
        bool appearing = !_visible;

        _shown = true;
        _visible = true;
        _span = info.Span;
        _key = info.Key;

        if (appearing)
        {
            _posX.Jump(target.X);
            _posY.Jump(target.Y);
            _height.Jump(_targetHeight);
            if (full)
            {
                _rise.Jump(3.0);
                _rise.SetTarget(0.0, animate: true);
            }
            else
            {
                _rise.Jump(0.0);
            }
            if (motionLevel == ArcMotionLevel.Off)
            {
                _fade.Jump(1.0);
            }
            else
            {
                _fade.Jump(0.0);
                _fade.Tween(1.0, _wall, EnterFade, TimelineEase.Enter);
            }
        }
        else
        {
            _posX.SetTarget(target.X, full);
            _posY.SetTarget(target.Y, full);
            _height.SetTarget(_targetHeight, full);
            if (motionLevel == ArcMotionLevel.Off)
            {
                _fade.Jump(1.0);
            }
            else if (_fade.Target < 1.0)
            {
                _fade.Tween(1.0, _wall, EnterFade, TimelineEase.Enter);
            }
        }
    }

    public void Hide(double wall, ArcMotionLevel motionLevel, bool animate = true)
    {
        _wall = Math.Max(_wall, wall);
        if (!_shown && !_visible)
        {
            return;
        }
        _shown = false;
        _span = -1;
        if (!animate || motionLevel == ArcMotionLevel.Off)
        {
            _fade.Jump(0.0);
            _visible = false;
            return;
        }
        _fade.Tween(0.0, _wall, ExitFade, TimelineEase.Standard, ExitGrace);
    }

    public bool Step(double wall, double dt, ArcMotionLevel motionLevel)
    {
        _wall = Math.Max(_wall, wall);
        if (!_visible) return false;

        bool moved = false;
        if (motionLevel == ArcMotionLevel.Full)
        {
            moved |= _posX.Step(dt, AgentTimelineLayout.GlideSpring, 0.05, 0.5);
            moved |= _posY.Step(dt, AgentTimelineLayout.GlideSpring, 0.05, 0.5);
            moved |= _rise.Step(dt, AgentTimelineLayout.SmoothSpring, 0.02, 0.2);
            moved |= _height.Step(dt, AgentTimelineLayout.SmoothSpring, 0.05, 0.5);
        }
        else
        {
            _posX.Jump(_posX.Target);
            _posY.Jump(_posY.Target);
            _rise.Jump(0.0);
            _height.Jump(_height.Target);
        }

        bool fading = _fade.IsMoving(_wall);
        if (!_shown && !fading && _fade.Value(_wall) <= 0.001)
        {
            _visible = false;
            return true;
        }
        return moved || fading;
    }

    public void Paint(DrawingContext dc, TextEngine engine, AgentTimelinePalette palette)
    {
        _lastEngine = engine;
        if (!_visible || _info is not { } info)
        {
            return;
        }
        float alpha = (float)Math.Clamp(_fade.Value(_wall), 0.0, 1.0);
        if (alpha <= 0.005f)
        {
            return;
        }

        float w = (float)AgentTimelineLayout.HoverCardWidth;
        float h = (float)Math.Max(48.0, _height.Value);
        float x = (float)_posX.Value;
        float y = (float)(_posY.Value + _rise.Value);
        var cardRect = new Rect(x, y, w, h);
        var cardRr = new RoundRect(cardRect, (float)AgentTimelineLayout.HoverCardRadius);

        // Floating shadow (soft layered halo)
        var shadowRect = new Rect(x, y + 6f, w, h);
        var shadowRr = new RoundRect(shadowRect, (float)AgentTimelineLayout.HoverCardRadius);
        dc.FillRoundRect(in shadowRr, ArcSpecialAiParts.WithAlpha(palette.CardShadowColor, palette.CardShadowColor.A * alpha));

        // Card surface + 1 px border
        dc.FillRoundRect(in cardRr, ArcSpecialAiParts.WithAlpha(palette.CardSurface, palette.CardSurface.A * alpha));
        dc.StrokeRoundRect(in cardRr, ArcSpecialAiParts.WithAlpha(palette.Border, palette.Border.A * alpha), AgentTimelinePalette.Stroke1);

        dc.Save();
        dc.ClipRoundRect(in cardRr);

        float padX = (float)AgentTimelineLayout.HoverCardPadX;
        float padY = (float)AgentTimelineLayout.HoverCardPadY;
        float gap = (float)AgentTimelineLayout.HoverCardRowGap;
        float innerW = w - padX * 2f;
        float curX = x + padX;
        float curY = y + padY;

        var fgPaint = new Paint(ArcSpecialAiParts.WithAlpha(palette.Foreground, palette.Foreground.A * alpha));
        var secPaint = new Paint(ArcSpecialAiParts.WithAlpha(palette.Neutral, palette.Neutral.A * alpha));
        var mutedPaint = new Paint(ArcSpecialAiParts.WithAlpha(palette.Muted, palette.Muted.A * alpha));
        var dangerPaint = new Paint(ArcSpecialAiParts.WithAlpha(palette.Danger, palette.Danger.A * alpha));

        // 1. Head row: 8px dot + Agent name (12px Medium) + Model (12px Muted)
        ArcSpecialAiParts.DrawCircle(dc, curX + 4f, curY + 8.4f, 4f, ArcSpecialAiParts.WithAlpha(info.Dot, info.Dot.A * alpha));
        var agentLayout = CreateLine(engine, info.Agent, 12f, FontWeight.Medium, innerW - 14f, tabular: false);
        agentLayout.Paint(dc, new Point(curX + 14f, curY + (16.8f - agentLayout.Height) * 0.5f), fgPaint);
        if (!string.IsNullOrEmpty(info.Model))
        {
            float modelX = curX + 14f + agentLayout.Width + 6f;
            float modelMaxW = MathF.Max(16f, (curX + innerW) - modelX);
            var modelLayout = CreateLine(engine, info.Model, 12f, FontWeight.Normal, modelMaxW, tabular: false);
            modelLayout.Paint(dc, new Point(modelX, curY + (16.8f - modelLayout.Height) * 0.5f), mutedPaint);
        }
        curY += 16.8f + gap;

        // 2. Label (14px wrapped)
        var labelLayout = CreateWrapped(engine, info.Label, 14f, innerW);
        labelLayout.Paint(dc, new Point(curX, curY), fgPaint);
        curY += MathF.Max(19.6f, labelLayout.Height) + gap + 2f;

        // 3. Meta row: Tool (icon + name) or Kind · duration · tokens
        float mx = curX;
        if (info.Tool is { } tool)
        {
            var mark = info.ToolMark ?? ArcIcons.Wrench;
            Color secCol = ArcSpecialAiParts.WithAlpha(palette.Neutral, palette.Neutral.A * alpha);
            mark.Draw(dc, new Rect(mx, curY + (16.8f - 12f) * 0.5f, 12f, 12f), new SvgRenderOptions { CurrentColor = secCol });
            mx += 17f;
            var toolLayout = CreateLine(engine, tool, 12f, FontWeight.Normal, innerW, tabular: false);
            toolLayout.Paint(dc, new Point(mx, curY + (16.8f - toolLayout.Height) * 0.5f), secPaint);
            mx += toolLayout.Width + 6f;
        }
        else
        {
            var kindLayout = CreateLine(engine, info.Kind, 12f, FontWeight.Normal, innerW, tabular: false);
            kindLayout.Paint(dc, new Point(mx, curY + (16.8f - kindLayout.Height) * 0.5f), secPaint);
            mx += kindLayout.Width + 6f;
        }

        var dotL = CreateLine(engine, "·", 12f, FontWeight.Normal, 16f, tabular: false);
        dotL.Paint(dc, new Point(mx, curY + (16.8f - dotL.Height) * 0.5f), mutedPaint);
        mx += dotL.Width + 6f;

        var durLayout = CreateLine(engine, info.Duration, 12f, FontWeight.Normal, innerW, tabular: true);
        durLayout.Paint(dc, new Point(mx, curY + (16.8f - durLayout.Height) * 0.5f), secPaint);
        mx += durLayout.Width;

        if (info.Tokens is { } tok)
        {
            mx += 6f;
            dotL.Paint(dc, new Point(mx, curY + (16.8f - dotL.Height) * 0.5f), mutedPaint);
            mx += dotL.Width + 6f;
            var tokLayout = CreateLine(engine, tok, 12f, FontWeight.Normal, innerW, tabular: true);
            tokLayout.Paint(dc, new Point(mx, curY + (16.8f - tokLayout.Height) * 0.5f), secPaint);
        }
        curY += 16.8f + gap;

        // 4. Notes (failed, retry, handoffs)
        for (int i = 0; i < info.Notes.Count; i++)
        {
            curY += 2f;
            var note = info.Notes[i];
            Color col = note.IsDanger
                ? ArcSpecialAiParts.WithAlpha(palette.Danger, palette.Danger.A * alpha)
                : ArcSpecialAiParts.WithAlpha(palette.Neutral, palette.Neutral.A * alpha);
            note.Icon.Draw(dc, new Rect(curX, curY + 1.9f, 13f, 13f), new SvgRenderOptions { CurrentColor = col });
            var noteLayout = CreateWrapped(engine, note.Text, 12f, innerW - 19f);
            noteLayout.Paint(dc, new Point(curX + 19f, curY), note.IsDanger ? dangerPaint : secPaint);
            curY += MathF.Max(16.8f, noteLayout.Height) + gap;
        }

        dc.Restore();
    }

    private static double EstimateHeight(AgentTimelineCardInfo info, TextEngine? engine)
    {
        double innerW = AgentTimelineLayout.HoverCardWidth - AgentTimelineLayout.HoverCardPadX * 2.0;
        double h = AgentTimelineLayout.HoverCardPadY * 2.0 + 16.8 + AgentTimelineLayout.HoverCardRowGap;
        if (engine is not null)
        {
            var labelLayout = CreateWrapped(engine, info.Label, 14f, (float)innerW);
            h += Math.Max(19.6, labelLayout.Height) + AgentTimelineLayout.HoverCardRowGap + 2.0;
        }
        else
        {
            int labelLines = Math.Max(1, (int)Math.Ceiling(info.Label.Length / 32.0));
            h += labelLines * 19.6 + AgentTimelineLayout.HoverCardRowGap + 2.0;
        }
        h += 16.8;
        for (int i = 0; i < info.Notes.Count; i++)
        {
            h += AgentTimelineLayout.HoverCardRowGap + 2.0;
            if (engine is not null)
            {
                var nl = CreateWrapped(engine, info.Notes[i].Text, 12f, (float)(innerW - 19.0));
                h += Math.Max(16.8, nl.Height);
            }
            else
            {
                int lines = Math.Max(1, (int)Math.Ceiling(info.Notes[i].Text.Length / 34.0));
                h += lines * 16.8;
            }
        }
        return Math.Ceiling(h + 2.0);
    }

    private static TextLayout CreateLine(TextEngine engine, string text, float size, FontWeight weight, float maxW, bool tabular)
    {
        var style = new TextStyle
        {
            FontFamilies = AgentTimelineLayout.UiFonts,
            FontSize = size,
            FontWeight = weight,
            Color = Color.Black,
            Features = tabular ? s_tabular : null,
        };
        var para = new ParagraphStyle { TextStyle = style, MaxLines = 1, Ellipsis = ParagraphStyle.HorizontalEllipsis };
        return engine.CreateLayout(text, para, MathF.Max(16f, maxW));
    }

    private static TextLayout CreateWrapped(TextEngine engine, string text, float size, float maxW)
    {
        var style = new TextStyle
        {
            FontFamilies = AgentTimelineLayout.UiFonts,
            FontSize = size,
            FontWeight = FontWeight.Normal,
            Color = Color.Black,
        };
        var para = new ParagraphStyle { TextStyle = style };
        return engine.CreateLayout(text, para, MathF.Max(32f, maxW));
    }
}

/// <summary>
/// Retained 16x16 solid Play/Pause icon renderer (1:1 port of <c>AgentTimelineSolidGlyph</c>) so play/pause
/// transitions never trigger a DOM rebuild.
/// </summary>
internal sealed class AgentTimelinePlayIconEngine
{
    private bool _isPause;
    private TimelineTween _blend = new(0.0);
    private double _wall;

    public bool IsPause => _isPause;

    public void SetPause(bool isPause, double wall, bool animate)
    {
        _wall = Math.Max(_wall, wall);
        if (_isPause == isPause) return;
        _isPause = isPause;
        double target = isPause ? 1.0 : 0.0;
        if (!animate)
        {
            _blend.Jump(target);
        }
        else
        {
            _blend.Tween(target, _wall, 0.14, TimelineEase.Standard);
        }
    }

    public bool IsAnimating(double wall) => _blend.IsMoving(wall);

    public void Advance(double wall) => _wall = Math.Max(_wall, wall);

    public void Paint(DrawingContext dc, Rect bounds, Color ink, bool outline = false)
    {
        float p = (float)Math.Clamp(_blend.Value(_wall), 0.0, 1.0);
        float size = MathF.Min(bounds.Width, bounds.Height);
        if (size <= 0.5f) return;
        float ox = bounds.X + (bounds.Width - size) * 0.5f;
        float oy = bounds.Y + (bounds.Height - size) * 0.5f;
        float s = size / 24f;

        if (p < 0.995f)
        {
            Color playCol = ArcSpecialAiParts.WithAlpha(ink, ink.A * (1f - p));
            dc.Save();
            dc.Translate(ox, oy);
            dc.Transform(Matrix3x2.CreateScale(s));
            if (!outline) dc.FillPath(AgentTimelineIcons.PlaySolid24, playCol);
            dc.StrokePath(AgentTimelineIcons.PlaySolid24, playCol, AgentTimelinePalette.PlaySolidStroke24);
            dc.Restore();
        }
        if (p > 0.005f)
        {
            Color pauseCol = ArcSpecialAiParts.WithAlpha(ink, ink.A * p);
            dc.Save();
            dc.Translate(ox, oy);
            dc.Transform(Matrix3x2.CreateScale(s));
            if (!outline) dc.FillPath(AgentTimelineIcons.PauseSolid24, pauseCol);
            dc.StrokePath(AgentTimelineIcons.PauseSolid24, pauseCol, AgentTimelinePalette.PlaySolidStroke24);
            dc.Restore();
        }
    }
}
