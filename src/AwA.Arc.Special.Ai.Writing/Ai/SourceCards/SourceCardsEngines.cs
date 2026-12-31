using System;
using System.Collections.Generic;
using System.Globalization;
using System.Numerics;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using AwAUI.Svg;
using AwAUI.Text;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// Rolling tabular count engine (1:1 port of official <c>TKCode.Arc.SourceCardsCount</c>):
/// digits sit in fixed-width tabular cells so the width only shifts when digit count changes;
/// in Full motion a new value rolls ±5px over 160ms (<c>ExitShare = 100/160</c>) with cached layouts.
/// Reduced/Off change in place. Zero per-frame allocations.
/// </summary>
internal sealed class SourceCardsCountEngine
{
    private static readonly string[] s_digits = ["0", "1", "2", "3", "4", "5", "6", "7", "8", "9"];
    private readonly Dictionary<string, TextLayout> _runs = new(StringComparer.Ordinal);
    private TextEngine? _cachedEngine;
    private float _cachedFontSize = -1f;
    private float _cachedLineHeight = -1f;
    private FontWeight _cachedWeight;
    private float _digitWidth = -1f;

    private string _current = string.Empty;
    private string? _previous;
    private int _direction = 1;
    private double _elapsed = SourceCardsTokens.CountRollSec;
    private bool _rolling;

    public string DisplayedText => _current;
    public bool IsRolling => _rolling;

    public float FontSize { get; set; } = SourceCardsTokens.StatusFontSize;
    public float LineHeight { get; set; } = SourceCardsTokens.LineHeight;
    public FontWeight FontWeight { get; set; } = FontWeight.Normal;

    /// <summary>+1 when the leading number grew (rolls up), -1 when it shrank.</summary>
    internal static int DirectionOf(string? from, string? to)
    {
        long? a = LeadingNumber(from);
        long? b = LeadingNumber(to);
        return a is { } x && b is { } y && y < x ? -1 : 1;
    }

    private static long? LeadingNumber(string? text)
    {
        if (string.IsNullOrEmpty(text)) return null;
        long value = 0;
        bool any = false;
        for (int i = 0; i < text.Length; i++)
        {
            char c = text[i];
            if (char.IsAsciiDigit(c))
            {
                value = value * 10 + (c - '0');
                any = true;
            }
            else if (any)
            {
                break;
            }
        }
        return any ? value : null;
    }

    public bool IsAnimating(ArcMotionLevel level) => _rolling && level == ArcMotionLevel.Full;

    public bool SetText(string? text, ArcMotionLevel level, bool animate)
    {
        string next = text ?? string.Empty;
        if (string.Equals(next, _current, StringComparison.Ordinal))
        {
            return false;
        }
        if (!animate || level != ArcMotionLevel.Full || _current.Length == 0 || next.Length == 0)
        {
            _previous = null;
            _current = next;
            _rolling = false;
            _elapsed = SourceCardsTokens.CountRollSec;
            return true;
        }

        _direction = DirectionOf(_current, next);
        _previous = _current;
        _current = next;
        _elapsed = 0.0;
        _rolling = true;
        return true;
    }

    public void Snap()
    {
        _previous = null;
        _rolling = false;
        _elapsed = SourceCardsTokens.CountRollSec;
    }

    public bool Step(double dt, ArcMotionLevel level)
    {
        if (!_rolling) return false;
        if (level != ArcMotionLevel.Full)
        {
            Snap();
            return true;
        }
        _elapsed += Math.Max(0.0, dt);
        if (_elapsed >= SourceCardsTokens.CountRollSec)
        {
            Snap();
            return true;
        }
        return true;
    }

    public float MeasureWidth(TextEngine engine)
    {
        EnsureCache(engine);
        float w = DrawOrMeasure(null, engine, _current, 0f, 0f, default);
        if (_previous is { } prev)
        {
            w = MathF.Max(w, DrawOrMeasure(null, engine, prev, 0f, 0f, default));
        }
        return MathF.Ceiling(w);
    }

    public void Paint(DrawingContext dc, TextEngine engine, float x, float y, Color color, float maxAlpha = 1f)
    {
        if (maxAlpha <= 0.002f) return;
        EnsureCache(engine);
        double p = _rolling
            ? SourceCardsTokens.StandardEase(Math.Clamp(_elapsed / SourceCardsTokens.CountRollSec, 0.0, 1.0))
            : 1.0;

        if (_previous is { } prev && p < SourceCardsTokens.CountExitShare)
        {
            float outAlpha = maxAlpha * (float)Math.Clamp(1.0 - p / SourceCardsTokens.CountExitShare, 0.0, 1.0);
            if (outAlpha > 0.002f)
            {
                float dy = (float)(-_direction * SourceCardsTokens.CountRollPx * p);
                DrawOrMeasure(dc, engine, prev, x, y + dy, new Paint(ArcSpecialAiParts.WithAlpha(color, color.A * outAlpha)));
            }
        }

        if (_current.Length == 0) return;

        if (_previous is null || p >= 0.999)
        {
            DrawOrMeasure(dc, engine, _current, x, y, new Paint(ArcSpecialAiParts.WithAlpha(color, color.A * maxAlpha)));
            return;
        }

        float inAlpha = maxAlpha * (float)Math.Clamp(p, 0.0, 1.0);
        if (inAlpha > 0.002f)
        {
            float dy = (float)(_direction * SourceCardsTokens.CountRollPx * (1.0 - p));
            DrawOrMeasure(dc, engine, _current, x, y + dy, new Paint(ArcSpecialAiParts.WithAlpha(color, color.A * inAlpha)));
        }
    }

    private void EnsureCache(TextEngine engine)
    {
        if (ReferenceEquals(_cachedEngine, engine)
            && MathF.Abs(_cachedFontSize - FontSize) < 0.05f
            && MathF.Abs(_cachedLineHeight - LineHeight) < 0.05f
            && _cachedWeight == FontWeight)
        {
            return;
        }
        _runs.Clear();
        _cachedEngine = engine;
        _cachedFontSize = FontSize;
        _cachedLineHeight = LineHeight;
        _cachedWeight = FontWeight;
        _digitWidth = -1f;
    }

    private TextLayout GetRun(TextEngine engine, ReadOnlySpan<char> runSpan)
    {
        var lookup = _runs.GetAlternateLookup<ReadOnlySpan<char>>();
        if (!lookup.TryGetValue(runSpan, out var layout))
        {
            if (_runs.Count > 128) _runs.Clear();
            // Numeric and text runs are shaped separately. Preserve spaces at their seams.
            string runText = runSpan.ToString().Replace(' ', '\u00a0');
            var para = new ParagraphStyle
            {
                TextStyle = new TextStyle
                {
                    FontFamilies = SourceCardsTokens.UiFonts,
                    FontSize = FontSize,
                    FontWeight = FontWeight,
                    Color = Color.Black,
                    LineHeight = new LineHeight(new PixelLineHeight(LineHeight)),
                },
                MaxLines = 1,
                WhiteSpace = WhiteSpace.NoWrap,
            };
            layout = engine.CreateLayout(runText, para, float.PositiveInfinity);
            _runs[runText] = layout;
        }
        return layout;
    }

    private float GetDigitWidth(TextEngine engine)
    {
        if (_digitWidth < 0f)
        {
            float max = 0f;
            for (int d = 0; d <= 9; d++)
            {
                max = MathF.Max(max, GetRun(engine, s_digits[d]).Width);
            }
            _digitWidth = max;
        }
        return _digitWidth;
    }

    private float DrawOrMeasure(DrawingContext? dc, TextEngine engine, string text, float originX, float originY, Paint paint)
    {
        if (text.Length == 0) return 0f;
        float x = 0f;
        int start = 0;
        float dw = GetDigitWidth(engine);

        for (int i = 0; i <= text.Length; i++)
        {
            bool isDigit = i < text.Length && char.IsAsciiDigit(text[i]);
            if (i < text.Length && !isDigit) continue;

            if (i > start)
            {
                var run = GetRun(engine, text.AsSpan(start, i - start));
                dc?.Save();
                if (dc is not null)
                {
                    run.Paint(dc, new Point(originX + x, originY + (LineHeight - run.Height) * 0.5f), paint);
                }
                dc?.Restore();
                x += run.Width;
            }
            if (isDigit)
            {
                var glyph = GetRun(engine, s_digits[text[i] - '0']);
                if (dc is not null)
                {
                    float gx = originX + x + (dw - glyph.Width) * 0.5f;
                    glyph.Paint(dc, new Point(gx, originY + (LineHeight - glyph.Height) * 0.5f), paint);
                }
                x += dw;
            }
            start = i + 1;
        }
        return x;
    }
}

/// <summary>
/// Single retained <see cref="DrawingSurface"/> engine for the entire left side of the status row:
/// 14px crossfading icon (450°/s spinner / globe / circle-alert / search-x), shimmering/crossfading
/// status word ("Searching" / "Search failed" / "No sources found"), rolling tabular count
/// (<see cref="SourceCardsCountEngine"/>), and crossfading muted ellipsized meta (query / "· 2.1s" / error).
/// Zero per-frame DOM rebuilds.
/// </summary>
internal sealed class SourceCardsStatusLineEngine
{
    private enum IconKind { Globe, Spinner, Alert, Empty }

    private static readonly VectorPath s_ringPath =
        VectorPath.FromEllipse(new Rect(1.75f, 1.75f, 10.5f, 10.5f));
    private static readonly VectorPath s_quarterArc = BuildQuarterArc(new Point(7f, 7f), 5.25f, 20);
    private static readonly Stroke s_spinnerStroke = new(1.75f, StrokeCap.Round, StrokeJoin.Round);

    private IconKind _icon = IconKind.Globe;
    private IconKind? _prevIcon;
    private double _iconFade = 1.0;

    private string _word = string.Empty;
    private string? _prevWord;
    private bool _wordShimmer;
    private bool _prevWordShimmer;
    private double _wordFade = 1.0;

    private string _meta = string.Empty;
    private string? _prevMeta;
    private double _metaFade = 1.0;

    private double _spinAngle;
    private double _pulsePhase;
    private double _shimmerSweep;
    private double _shimmerPause = SourceCardsTokens.ShimmerFirstDelaySec;
    private bool _initialized;

    // Cached shimmer band paint (0 B/frame)
    private Color _cachedBandColor;
    private bool _hasBandPaint;
    private Paint _bandPaint;

    // Cached text layouts
    private TextEngine? _cachedEngine;
    private string? _cachedWordText;
    private TextLayout? _cachedWordLayout;
    private string? _cachedPrevWordText;
    private TextLayout? _cachedPrevWordLayout;
    private string? _cachedMetaText;
    private float _cachedMetaMaxW = -1f;
    private TextLayout? _cachedMetaLayout;
    private string? _cachedPrevMetaText;
    private float _cachedPrevMetaMaxW = -1f;
    private TextLayout? _cachedPrevMetaLayout;

    public SourceCardsCountEngine Count { get; } = new()
    {
        FontSize = SourceCardsTokens.StatusFontSize,
        LineHeight = SourceCardsTokens.LineHeight,
        FontWeight = FontWeight.Normal,
    };

    public double SpinAngle => _spinAngle;
    public double ShimmerSweep => _shimmerSweep;
    internal bool IsSwitchingStatus => _iconFade < 0.999 || _wordFade < 0.999 || _metaFade < 0.999;

    public bool IsAnimating(ArcMotionLevel level)
    {
        if (level == ArcMotionLevel.Off) return false;
        if (_icon == IconKind.Spinner) return true;
        if (_wordShimmer && level == ArcMotionLevel.Full) return true;
        if (IsSwitchingStatus) return true;
        return Count.IsAnimating(level);
    }

    public bool Configure(
        SourceCardsStatus status,
        bool isEmpty,
        string word,
        string countText,
        string meta,
        ArcMotionLevel level,
        bool animate)
    {
        var nextIcon = status switch
        {
            SourceCardsStatus.Searching => IconKind.Spinner,
            SourceCardsStatus.Error => IconKind.Alert,
            _ when isEmpty => IconKind.Empty,
            _ => IconKind.Globe,
        };
        bool nextShimmer = status == SourceCardsStatus.Searching && word.Length > 0;
        bool canAnim = _initialized && animate && level != ArcMotionLevel.Off;
        bool changed = false;

        if (!_initialized || nextIcon != _icon)
        {
            if (canAnim)
            {
                _prevIcon = _icon;
                _iconFade = 0.0;
            }
            else
            {
                _prevIcon = null;
                _iconFade = 1.0;
            }
            _icon = nextIcon;
            if (nextIcon == IconKind.Spinner)
            {
                _spinAngle = 0.0;
                _pulsePhase = 0.0;
            }
            changed = true;
        }

        if (!_initialized || !string.Equals(word, _word, StringComparison.Ordinal) || nextShimmer != _wordShimmer)
        {
            if (canAnim && !string.Equals(word, _word, StringComparison.Ordinal))
            {
                _prevWord = _word;
                _prevWordShimmer = _wordShimmer;
                _wordFade = 0.0;
            }
            else if (!canAnim)
            {
                _prevWord = null;
                _wordFade = 1.0;
            }
            _word = word;
            _wordShimmer = nextShimmer;
            if (nextShimmer)
            {
                _shimmerSweep = 0.0;
                _shimmerPause = SourceCardsTokens.ShimmerFirstDelaySec;
            }
            changed = true;
        }

        if (Count.SetText(countText, level, canAnim))
        {
            changed = true;
        }

        if (!_initialized || !string.Equals(meta, _meta, StringComparison.Ordinal))
        {
            if (canAnim)
            {
                _prevMeta = _meta;
                _metaFade = 0.0;
            }
            else
            {
                _prevMeta = null;
                _metaFade = 1.0;
            }
            _meta = meta;
            changed = true;
        }

        _initialized = true;
        return changed;
    }

    public void Snap()
    {
        _prevIcon = null;
        _iconFade = 1.0;
        _prevWord = null;
        _wordFade = 1.0;
        _prevMeta = null;
        _metaFade = 1.0;
        Count.Snap();
    }

    public bool Step(double dt, ArcMotionLevel level)
    {
        if (level == ArcMotionLevel.Off)
        {
            bool had = _iconFade < 0.999 || _wordFade < 0.999 || _metaFade < 0.999 || Count.IsRolling;
            Snap();
            return had;
        }

        bool dirty = false;
        double fadeStep = dt / SourceCardsTokens.SwapFadeSec;

        if (_iconFade < 1.0)
        {
            _iconFade = Math.Min(1.0, _iconFade + fadeStep);
            if (_iconFade >= 1.0) _prevIcon = null;
            dirty = true;
        }
        if (_wordFade < 1.0)
        {
            _wordFade = Math.Min(1.0, _wordFade + fadeStep);
            if (_wordFade >= 1.0) _prevWord = null;
            dirty = true;
        }
        if (_metaFade < 1.0)
        {
            _metaFade = Math.Min(1.0, _metaFade + fadeStep);
            if (_metaFade >= 1.0) _prevMeta = null;
            dirty = true;
        }

        if (_icon == IconKind.Spinner)
        {
            if (level == ArcMotionLevel.Full)
            {
                _spinAngle = (_spinAngle + dt / SourceCardsTokens.SpinTurnSeconds * 360.0) % 360.0;
            }
            else
            {
                _pulsePhase += dt;
            }
            dirty = true;
        }

        if (_wordShimmer && level == ArcMotionLevel.Full)
        {
            double left = dt;
            if (_shimmerPause > 0.0)
            {
                _shimmerPause -= left;
                left = _shimmerPause < 0.0 ? -_shimmerPause : 0.0;
                if (_shimmerPause <= 0.0)
                {
                    _shimmerPause = 0.0;
                    if (_shimmerSweep >= 1.0) _shimmerSweep = 0.0;
                }
            }
            if (left > 0.0)
            {
                _shimmerSweep = Math.Min(1.0, _shimmerSweep + left / SourceCardsTokens.ShimmerSweepSec);
                if (_shimmerSweep >= 1.0)
                {
                    _shimmerPause = SourceCardsTokens.ShimmerRestSec;
                }
            }
            dirty = true;
        }

        if (Count.Step(dt, level))
        {
            dirty = true;
        }

        return dirty;
    }

    public void Paint(
        DrawingContext dc,
        TextEngine engine,
        Size bounds,
        ArcDesignTokens tokens,
        ArcMotionLevel level,
        SourceCardsIconCache icons)
    {
        if (bounds.Width <= 1f || bounds.Height <= 1f) return;

        float centerY = bounds.Height * 0.5f;
        float lineY = centerY - SourceCardsTokens.LineHeight * 0.5f;
        float x = 0f;

        // 1. Status Icon (14×14)
        float iconY = centerY - SourceCardsTokens.StatusIconSize * 0.5f;
        if (_prevIcon is { } prevIcon && _iconFade < 0.999)
        {
            float outA = (float)(1.0 - SourceCardsTokens.EaseOut(_iconFade));
            DrawIcon(dc, prevIcon, x, iconY, tokens, level, icons, outA);
        }
        float inA = _iconFade >= 0.999 ? 1f : (float)SourceCardsTokens.EaseOut(_iconFade);
        DrawIcon(dc, _icon, x, iconY, tokens, level, icons, inA);
        x += SourceCardsTokens.StatusIconSize + SourceCardsTokens.StatusIconGap;

        // 2. Status Word ("Searching" shimmering, "Search failed", "No sources found")
        float wordW = 0f;
        if (_prevWord is { Length: > 0 } pw && _wordFade < 0.999)
        {
            var prevLayout = GetWordLayout(engine, pw, isPrev: true);
            wordW = MathF.Max(wordW, prevLayout.Width);
            float outA = (float)(1.0 - SourceCardsTokens.EaseOut(_wordFade));
            PaintWord(dc, prevLayout, x, lineY, tokens, level, _prevWordShimmer, outA);
        }
        if (_word.Length > 0)
        {
            var curLayout = GetWordLayout(engine, _word, isPrev: false);
            wordW = MathF.Max(wordW, curLayout.Width);
            float curA = _wordFade >= 0.999 ? 1f : (float)SourceCardsTokens.EaseOut(_wordFade);
            PaintWord(dc, curLayout, x, lineY, tokens, level, _wordShimmer, curA);
        }
        if (wordW > 0f)
        {
            x += MathF.Ceiling(wordW) + SourceCardsTokens.StatusWordGap;
        }

        // 3. Rolling Tabular Count ("3 of 7", "7 sources")
        float countW = Count.MeasureWidth(engine);
        if (countW > 0f)
        {
            dc.Save();
            dc.ClipRect(new Rect(x - 1f, lineY - 4f, countW + 4f, SourceCardsTokens.LineHeight + 8f));
            Count.Paint(dc, engine, x, lineY, tokens.TextSecondary);
            dc.Restore();
            x += countW;
        }

        // 4. Crossfading Muted Meta (query / "· 2.1s" / error detail)
        if (_word.Length > 0 || countW > 0f)
        {
            x += SourceCardsTokens.StatusMetaGap;
        }
        float availMeta = bounds.Width - x;
        if (availMeta > 8f)
        {
            if (_prevMeta is { Length: > 0 } pm && _metaFade < 0.999)
            {
                var prevMetaLayout = GetMetaLayout(engine, pm, availMeta, isPrev: true);
                float outA = (float)(1.0 - SourceCardsTokens.EaseOut(_metaFade));
                PaintMeta(dc, prevMetaLayout, x, lineY, tokens.TextMuted, outA);
            }
            if (_meta.Length > 0)
            {
                var curMetaLayout = GetMetaLayout(engine, _meta, availMeta, isPrev: false);
                float curA = _metaFade >= 0.999 ? 1f : (float)SourceCardsTokens.EaseOut(_metaFade);
                PaintMeta(dc, curMetaLayout, x, lineY, tokens.TextMuted, curA);
            }
        }
    }

    private void DrawIcon(
        DrawingContext dc,
        IconKind kind,
        float x,
        float y,
        ArcDesignTokens tokens,
        ArcMotionLevel level,
        SourceCardsIconCache icons,
        float alpha)
    {
        if (alpha <= 0.002f) return;
        const float sz = SourceCardsTokens.StatusIconSize;
        var rect = new Rect(x, y, sz, sz);

        if (kind == IconKind.Spinner)
        {
            float effA = alpha;
            if (level == ArcMotionLevel.Reduced)
            {
                effA *= (float)SourceCardsTokens.BusyPulseOpacity(_pulsePhase);
            }
            dc.Save();
            dc.Translate(x, y);
            dc.StrokePath(s_ringPath, ArcSpecialAiParts.WithAlpha(tokens.TextMuted, tokens.TextMuted.A * 0.22f * effA), s_spinnerStroke);
            if (level == ArcMotionLevel.Full)
            {
                float rad = (float)(_spinAngle * Math.PI / 180.0);
                dc.Transform(Matrix3x2.CreateRotation(rad, new Vector2(7f, 7f)));
            }
            dc.StrokePath(s_quarterArc, ArcSpecialAiParts.WithAlpha(tokens.TextSecondary, tokens.TextSecondary.A * effA), s_spinnerStroke);
            dc.Restore();
            return;
        }

        (SvgDocument doc, Color color) = kind switch
        {
            IconKind.Alert => (ArcIcons.CircleAlert, tokens.Danger),
            IconKind.Empty => (SourceCardsTokens.SearchX, tokens.TextSecondary),
            _ => (ArcIcons.Globe, tokens.TextSecondary),
        };
        icons.Draw(dc, doc, rect, ArcSpecialAiParts.WithAlpha(color, color.A * alpha));
    }

    private void PaintWord(
        DrawingContext dc,
        TextLayout layout,
        float x,
        float lineY,
        ArcDesignTokens tokens,
        ArcMotionLevel level,
        bool shimmers,
        float alpha)
    {
        if (alpha <= 0.002f) return;
        float y = lineY + (SourceCardsTokens.LineHeight - layout.Height) * 0.5f;

        if (!shimmers || level == ArcMotionLevel.Off)
        {
            layout.Paint(dc, new Point(x, y), new Paint(ArcSpecialAiParts.WithAlpha(tokens.Foreground, tokens.Foreground.A * alpha)));
            return;
        }

        Color dim = Oklch.MixOklab(tokens.TextMuted, tokens.Foreground, 0.12);
        layout.Paint(dc, new Point(x, y), new Paint(ArcSpecialAiParts.WithAlpha(dim, dim.A * alpha)));

        if (level == ArcMotionLevel.Full && _shimmerSweep > 0.0 && _shimmerSweep < 1.0)
        {
            EnsureBandPaint(tokens.Foreground);
            double bandCenter = _shimmerSweep * layout.Width + (2.0 * _shimmerSweep - 1.0) * SourceCardsTokens.ShimmerBandEm * SourceCardsTokens.StatusFontSize;
            float cx = x + (float)bandCenter;
            bool pushed = alpha < 0.995f;
            if (pushed) dc.PushLayer(new LayerOptions(alpha));
            dc.Save();
            dc.Translate(cx, 0f);
            layout.Paint(dc, new Point(x - cx, y), _bandPaint);
            dc.Restore();
            if (pushed) dc.PopLayer();
        }
    }

    private static void PaintMeta(DrawingContext dc, TextLayout layout, float x, float lineY, Color color, float alpha)
    {
        if (alpha <= 0.002f) return;
        float y = lineY + (SourceCardsTokens.LineHeight - layout.Height) * 0.5f;
        layout.Paint(dc, new Point(x, y), new Paint(ArcSpecialAiParts.WithAlpha(color, color.A * alpha)));
    }

    private void EnsureBandPaint(Color solid)
    {
        if (_hasBandPaint && _cachedBandColor.Equals(solid)) return;
        _hasBandPaint = true;
        _cachedBandColor = solid;
        float half = (float)(SourceCardsTokens.StatusFontSize * SourceCardsTokens.ShimmerBandEm);
        Span<GradientStop> stops =
        [
            new GradientStop(0.00f, Oklch.WithAlpha(solid, 0.00)),
            new GradientStop(0.25f, Oklch.WithAlpha(solid, 0.50 * solid.A)),
            new GradientStop(0.40f, Oklch.WithAlpha(solid, 0.90 * solid.A)),
            new GradientStop(0.50f, solid),
            new GradientStop(0.60f, Oklch.WithAlpha(solid, 0.90 * solid.A)),
            new GradientStop(0.75f, Oklch.WithAlpha(solid, 0.50 * solid.A)),
            new GradientStop(1.00f, Oklch.WithAlpha(solid, 0.00)),
        ];
        _bandPaint = new Paint(new LinearGradientBrush(new Point(-half, 0f), new Point(half, 0f), stops));
    }

    private TextLayout GetWordLayout(TextEngine engine, string text, bool isPrev)
    {
        if (!ReferenceEquals(_cachedEngine, engine))
        {
            _cachedEngine = engine;
            _cachedWordLayout = null;
            _cachedPrevWordLayout = null;
            _cachedMetaLayout = null;
            _cachedPrevMetaLayout = null;
        }
        if (isPrev)
        {
            if (_cachedPrevWordLayout is not null && string.Equals(_cachedPrevWordText, text, StringComparison.Ordinal))
            {
                return _cachedPrevWordLayout;
            }
            _cachedPrevWordText = text;
            return _cachedPrevWordLayout = CreateSingleLine(engine, text, FontWeight.Medium, float.PositiveInfinity);
        }
        if (_cachedWordLayout is not null && string.Equals(_cachedWordText, text, StringComparison.Ordinal))
        {
            return _cachedWordLayout;
        }
        _cachedWordText = text;
        return _cachedWordLayout = CreateSingleLine(engine, text, FontWeight.Medium, float.PositiveInfinity);
    }

    private TextLayout GetMetaLayout(TextEngine engine, string text, float maxWidth, bool isPrev)
    {
        float w = MathF.Floor(MathF.Max(8f, maxWidth));
        if (isPrev)
        {
            if (_cachedPrevMetaLayout is not null
                && string.Equals(_cachedPrevMetaText, text, StringComparison.Ordinal)
                && MathF.Abs(_cachedPrevMetaMaxW - w) <= 1f)
            {
                return _cachedPrevMetaLayout;
            }
            _cachedPrevMetaText = text;
            _cachedPrevMetaMaxW = w;
            return _cachedPrevMetaLayout = CreateSingleLine(engine, text, FontWeight.Normal, w);
        }
        if (_cachedMetaLayout is not null
            && string.Equals(_cachedMetaText, text, StringComparison.Ordinal)
            && MathF.Abs(_cachedMetaMaxW - w) <= 1f)
        {
            return _cachedMetaLayout;
        }
        _cachedMetaText = text;
        _cachedMetaMaxW = w;
        return _cachedMetaLayout = CreateSingleLine(engine, text, FontWeight.Normal, w);
    }

    private static TextLayout CreateSingleLine(TextEngine engine, string text, FontWeight weight, float maxWidth)
    {
        var para = new ParagraphStyle
        {
            TextStyle = new TextStyle
            {
                FontFamilies = SourceCardsTokens.UiFonts,
                FontSize = SourceCardsTokens.StatusFontSize,
                FontWeight = weight,
                Color = Color.Black,
                LineHeight = new LineHeight(new PixelLineHeight(SourceCardsTokens.LineHeight)),
            },
            MaxLines = 1,
            Ellipsis = float.IsFinite(maxWidth) ? ParagraphStyle.HorizontalEllipsis : null,
            WhiteSpace = WhiteSpace.NoWrap,
        };
        return engine.CreateLayout(text, para, maxWidth);
    }

    private static VectorPath BuildQuarterArc(Point center, float radius, int steps)
    {
        var b = new PathBuilder();
        double start = -Math.PI * 0.5;
        double sweep = Math.PI * 0.5;
        for (int i = 0; i <= steps; i++)
        {
            double a = start + sweep * (i / (double)steps);
            float px = center.X + (float)(Math.Cos(a) * radius);
            float py = center.Y + (float)(Math.Sin(a) * radius);
            if (i == 0) b.MoveTo(px, py);
            else b.LineTo(px, py);
        }
        return b.ToPath();
    }
}

/// <summary>Paints a site mark: custom 24×24 SVG icon or lettered disc (with optional surface ring in stack).</summary>
internal static class SourceCardsMarkPainter
{
    public static void Paint(
        DrawingContext dc,
        TextEngine textEngine,
        SourceCardsIconCache icons,
        SvgDocument? icon,
        string letter,
        float x,
        float y,
        float size,
        Color discFill,
        Color foreground,
        Color? ringColor = null,
        float ringThickness = 0f,
        float alpha = 1f)
    {
        if (alpha <= 0.002f || size <= 0.5f) return;

        float radius = size * 0.5f;
        var center = new Point(x + radius, y + radius);

        if (ringColor is { } rc && ringThickness > 0f)
        {
            float ringR = radius + ringThickness * 0.5f;
            var ringRect = new Rect(center.X - ringR, center.Y - ringR, ringR * 2f, ringR * 2f);
            dc.StrokePath(
                VectorPath.FromEllipse(ringRect),
                ArcSpecialAiParts.WithAlpha(rc, rc.A * alpha),
                new Stroke(ringThickness));
        }

        if (icon is not null)
        {
            if (ringColor is not null)
            {
                // Stacked icons still sit on an opaque disc so overlapping glyphs stay clean.
                dc.FillCircle(center, radius, ArcSpecialAiParts.WithAlpha(discFill, discFill.A * alpha));
                float glyphSz = size * 0.68f;
                float inset = (size - glyphSz) * 0.5f;
                icons.Draw(dc, icon, new Rect(x + inset, y + inset, glyphSz, glyphSz), ArcSpecialAiParts.WithAlpha(foreground, foreground.A * alpha));
            }
            else
            {
                icons.Draw(dc, icon, new Rect(x, y, size, size), ArcSpecialAiParts.WithAlpha(foreground, foreground.A * alpha));
            }
            return;
        }

        dc.FillCircle(center, radius, ArcSpecialAiParts.WithAlpha(discFill, discFill.A * alpha));

        if (string.IsNullOrEmpty(letter)) return;

        float fontSize = MathF.Max(6f, size * 0.58f);
        var para = new ParagraphStyle
        {
            TextStyle = new TextStyle
            {
                FontFamilies = SourceCardsTokens.UiFonts,
                FontSize = fontSize,
                FontWeight = FontWeight.SemiBold,
                Color = Color.Black,
            },
            MaxLines = 1,
            WhiteSpace = WhiteSpace.NoWrap,
        };
        var layout = textEngine.CreateLayout(letter, para, float.PositiveInfinity);
        layout.Paint(
            dc,
            new Point(center.X - layout.Width * 0.5f, center.Y - layout.Height * 0.5f),
            new Paint(ArcSpecialAiParts.WithAlpha(foreground, foreground.A * alpha)));
    }
}

/// <summary>Per-card retained visual state (hover, highlight outline, enter rise/fade, cached layouts).</summary>
internal sealed class SourceCardsCardEngine
{
    public double HoverT;
    public double HoverTarget;
    public double HighlightT;
    public double HighlightTarget;
    public double EnterElapsed;
    public double EnterDuration;
    public bool EnterRise;
    public bool EnterFull;
    public bool IsFocused;

    // Cached text layouts for 0-alloc steady paint
    private TextEngine? _engine;
    private string? _domainText;
    private float _domainMaxW = -1f;
    private TextLayout? _domainLayout;
    private string? _numText;
    private TextLayout? _numLayout;
    private string? _titleText;
    private float _titleMaxW = -1f;
    private TextLayout? _titleLayout;

    public bool IsHighlighted => HighlightTarget > 0.5;
    public bool IsHovered => HoverTarget > 0.5;

    public bool IsAnimating(ArcMotionLevel level)
    {
        if (level == ArcMotionLevel.Off) return false;
        if (EnterElapsed < EnterDuration) return true;
        if (Math.Abs(HoverT - HoverTarget) > 0.002) return true;
        if (Math.Abs(HighlightT - HighlightTarget) > 0.002) return true;
        return false;
    }

    public void StartEnter(ArcMotionLevel level, bool animate)
    {
        if (!animate || level == ArcMotionLevel.Off)
        {
            EnterElapsed = 1.0;
            EnterDuration = 0.0;
            EnterRise = false;
            EnterFull = false;
            return;
        }
        EnterElapsed = 0.0;
        EnterFull = level == ArcMotionLevel.Full;
        EnterRise = EnterFull;
        EnterDuration = EnterFull ? SourceCardsTokens.CellEnterSec : SourceCardsTokens.ReducedFadeSec;
    }

    public bool SetHovered(bool hovered, ArcMotionLevel level)
    {
        double target = hovered ? 1.0 : 0.0;
        if (Math.Abs(HoverTarget - target) < 0.001) return false;
        HoverTarget = target;
        if (level != ArcMotionLevel.Full)
        {
            HoverT = target;
        }
        return true;
    }

    public bool SetHighlighted(bool highlighted, ArcMotionLevel level)
    {
        double target = highlighted ? 1.0 : 0.0;
        if (Math.Abs(HighlightTarget - target) < 0.001) return false;
        HighlightTarget = target;
        if (level == ArcMotionLevel.Off)
        {
            HighlightT = target;
        }
        return true;
    }

    public void Snap()
    {
        HoverT = HoverTarget;
        HighlightT = HighlightTarget;
        EnterElapsed = EnterDuration;
    }

    public bool Step(double dt, ArcMotionLevel level)
    {
        if (level == ArcMotionLevel.Off)
        {
            bool had = IsAnimating(ArcMotionLevel.Full);
            Snap();
            return had;
        }

        bool dirty = false;

        if (EnterElapsed < EnterDuration)
        {
            EnterElapsed = Math.Min(EnterDuration, EnterElapsed + dt);
            dirty = true;
        }

        double hoverRate = dt / SourceCardsTokens.FastTransitionSec;
        if (Math.Abs(HoverT - HoverTarget) > 0.001)
        {
            if (level != ArcMotionLevel.Full)
            {
                HoverT = HoverTarget;
            }
            else
            {
                HoverT = HoverTarget > HoverT
                    ? Math.Min(HoverTarget, HoverT + hoverRate)
                    : Math.Max(HoverTarget, HoverT - hoverRate);
            }
            dirty = true;
        }

        double hlDur = level == ArcMotionLevel.Full ? SourceCardsTokens.FastTransitionSec : SourceCardsTokens.ReducedFadeSec;
        double hlRate = dt / hlDur;
        if (Math.Abs(HighlightT - HighlightTarget) > 0.001)
        {
            HighlightT = HighlightTarget > HighlightT
                ? Math.Min(HighlightTarget, HighlightT + hlRate)
                : Math.Max(HighlightTarget, HighlightT - hlRate);
            dirty = true;
        }

        return dirty;
    }

    public void Paint(
        DrawingContext dc,
        TextEngine engine,
        Size bounds,
        SourceCardsSource source,
        int number,
        string domain,
        string letter,
        ArcDesignTokens tokens,
        SourceCardsIconCache icons,
        bool example = false,
        bool compact = false)
    {
        if (bounds.Width <= 1f || bounds.Height <= 1f) return;

        float enterP = EnterDuration <= 0.0001
            ? 1f
            : (float)(EnterFull
                ? SourceCardsTokens.EnterEase(Math.Clamp(EnterElapsed / EnterDuration, 0.0, 1.0))
                : Math.Clamp(EnterElapsed / EnterDuration, 0.0, 1.0));
        float riseY = EnterRise ? (float)(SourceCardsTokens.CellRisePx * (1.0 - enterP)) : 0f;

        if (enterP <= 0.002f) return;

        bool pushed = enterP < 0.995f;
        if (pushed) dc.PushLayer(new LayerOptions(enterP));

        dc.Save();
        if (riseY > 0.01f) dc.Translate(0f, riseY);

        float hoverT = (float)SourceCardsTokens.StandardEase(Math.Clamp(HoverT, 0.0, 1.0));
        float hlT = (float)SourceCardsTokens.StandardEase(Math.Clamp(HighlightT, 0.0, 1.0));

        // 1. Highlight accent outline (2px, 3px outside card, radius 15px)
        bool tint = example && !tokens.IsHighContrast;
        if (!tint && hlT > 0.002f)
        {
            float outM = SourceCardsTokens.OutlineOutset;
            var outRect = new Rect(-outM, -outM, bounds.Width + outM * 2f, bounds.Height + outM * 2f);
            dc.StrokeRoundRect(
                new RoundRect(outRect, SourceCardsTokens.OutlineCornerRadius),
                ArcSpecialAiParts.WithAlpha(tokens.Accent, tokens.Accent.A * hlT),
                new Stroke(SourceCardsTokens.OutlineThickness));
        }

        // 2. Focus ring (same outset when keyboard focused)
        if (IsFocused)
        {
            float outM = SourceCardsTokens.OutlineOutset;
            var outRect = new Rect(-outM, -outM, bounds.Width + outM * 2f, bounds.Height + outM * 2f);
            dc.StrokeRoundRect(
                new RoundRect(outRect, SourceCardsTokens.OutlineCornerRadius),
                tokens.FocusRing,
                new Stroke(2f));
        }

        // 3. Card surface & border
        Color bg = SourceCardsTokens.LerpColor(tokens.Surface, tokens.SurfaceMuted, hoverT);
        Color border = SourceCardsTokens.LerpColor(tokens.BorderSubtle, tokens.Border, hoverT);
        if (tint)
        {
            bg = SourceCardsTokens.LerpColor(bg, tokens.Accent, (tokens.IsDark ? .11f : .055f) * hlT);
            border = SourceCardsTokens.LerpColor(border, tokens.Accent, .55f * hlT);
        }
        var cardRect = new Rect(0.5f, 0.5f, bounds.Width - 1f, bounds.Height - 1f);
        var cardRr = new RoundRect(cardRect, SourceCardsTokens.CardCornerRadius);
        dc.FillRoundRect(cardRr, bg);
        dc.StrokeRoundRect(cardRr, border, new Stroke(1f));

        float pad = example && compact ? 11f : SourceCardsTokens.CardPadding;
        float innerW = MathF.Max(0f, bounds.Width - pad * 2f);
        float lineH = SourceCardsTokens.LineHeight;

        // 4. Number chip (top right of domain row)
        string numStr = SourceCardsFormat.Number(number);
        var numLayout = GetNumLayout(engine, numStr, example);
        float chipW = MathF.Max(example ? 18f : SourceCardsTokens.NumberMinWidth, MathF.Ceiling(numLayout.Width + SourceCardsTokens.NumberPaddingX * 2f));
        float chipH = example ? 18f : SourceCardsTokens.NumberHeight;
        float chipX = pad + innerW - chipW + (example ? 4f : 0f);
        float chipY = pad + (lineH - chipH) * 0.5f;

        Color chipBaseBg = SourceCardsTokens.LerpColor(tokens.SurfaceMuted, tokens.Surface, hoverT);
        Color chipBg = SourceCardsTokens.LerpColor(chipBaseBg, tokens.Accent, tint ? .12f * hlT : hlT);
        Color chipFg = SourceCardsTokens.LerpColor(tokens.TextSecondary, tint ? tokens.Accent : tokens.AccentForeground, hlT);

        dc.FillRoundRect(new RoundRect(new Rect(chipX, chipY, chipW, chipH), example ? 8f : SourceCardsTokens.NumberCornerRadius), chipBg);
        numLayout.Paint(
            dc,
            new Point(chipX + (chipW - numLayout.Width) * 0.5f, chipY + (chipH - numLayout.Height) * 0.5f),
            new Paint(chipFg));

        // 5. Site mark (14×14)
        float markSz = SourceCardsTokens.MarkSize;
        float markY = pad + (lineH - markSz) * 0.5f;
        SourceCardsMarkPainter.Paint(
            dc, engine, icons, source.Icon, letter,
            pad, markY, markSz,
            tokens.SurfaceMuted, example ? tokens.Foreground : tokens.TextSecondary);

        // 6. Domain text (ellipsized between mark and number chip)
        float gap = example ? (compact ? 4f : 8f) : SourceCardsTokens.MarkGap;
        float domX = pad + markSz + gap;
        float domMaxW = MathF.Max(4f, chipX - gap - domX);
        if (!string.IsNullOrEmpty(domain) && domMaxW > 6f)
        {
            var domLayout = GetDomainLayout(engine, domain, domMaxW);
            domLayout.Paint(
                dc,
                new Point(domX, pad + (lineH - domLayout.Height) * 0.5f),
                new Paint(tokens.TextSecondary));
        }

        // 7. Title (2 lines max, 13px medium, 18px line-height, 4px under domain row)
        float titleY = pad + lineH + SourceCardsTokens.TitleMarginTop;
        if (!string.IsNullOrEmpty(source.Title) && innerW > 8f)
        {
            var titleLayout = GetTitleLayout(engine, source.Title, innerW);
            dc.Save();
            dc.ClipRect(new Rect(pad, titleY, innerW, SourceCardsTokens.TitleHeight));
            titleLayout.Paint(dc, new Point(pad, titleY), new Paint(tokens.Foreground));
            dc.Restore();
        }

        dc.Restore();
        if (pushed) dc.PopLayer();
    }

    private void SyncEngine(TextEngine engine)
    {
        if (ReferenceEquals(_engine, engine)) return;
        _engine = engine;
        _domainLayout = null;
        _numLayout = null;
        _titleLayout = null;
    }

    private TextLayout GetNumLayout(TextEngine engine, string text, bool example)
    {
        SyncEngine(engine);
        if (_numLayout is not null && string.Equals(_numText, text, StringComparison.Ordinal)) return _numLayout;
        _numText = text;
        return _numLayout = engine.CreateLayout(text, new ParagraphStyle
        {
            TextStyle = new TextStyle
            {
                FontFamilies = SourceCardsTokens.UiFonts,
                FontSize = example ? 12f : SourceCardsTokens.NumberFontSize,
                FontWeight = FontWeight.Medium,
                Color = Color.Black,
            },
            MaxLines = 1,
            WhiteSpace = WhiteSpace.NoWrap,
        }, float.PositiveInfinity);
    }

    private TextLayout GetDomainLayout(TextEngine engine, string text, float maxW)
    {
        SyncEngine(engine);
        float w = MathF.Floor(maxW);
        if (_domainLayout is not null && string.Equals(_domainText, text, StringComparison.Ordinal) && MathF.Abs(_domainMaxW - w) <= 1f)
        {
            return _domainLayout;
        }
        _domainText = text;
        _domainMaxW = w;
        return _domainLayout = engine.CreateLayout(text, new ParagraphStyle
        {
            TextStyle = new TextStyle
            {
                FontFamilies = SourceCardsTokens.UiFonts,
                FontSize = SourceCardsTokens.DomainFontSize,
                FontWeight = FontWeight.Normal,
                Color = Color.Black,
                LineHeight = new LineHeight(new PixelLineHeight(SourceCardsTokens.LineHeight)),
            },
            MaxLines = 1,
            Ellipsis = ParagraphStyle.HorizontalEllipsis,
            WhiteSpace = WhiteSpace.NoWrap,
        }, w);
    }

    private TextLayout GetTitleLayout(TextEngine engine, string text, float maxW)
    {
        SyncEngine(engine);
        float w = MathF.Floor(maxW);
        if (_titleLayout is not null && string.Equals(_titleText, text, StringComparison.Ordinal) && MathF.Abs(_titleMaxW - w) <= 1f)
        {
            return _titleLayout;
        }
        _titleText = text;
        _titleMaxW = w;
        return _titleLayout = engine.CreateLayout(text, new ParagraphStyle
        {
            TextStyle = new TextStyle
            {
                FontFamilies = SourceCardsTokens.UiFonts,
                FontSize = SourceCardsTokens.TitleFontSize,
                FontWeight = FontWeight.Normal,
                Color = Color.Black,
                LineHeight = new LineHeight(new PixelLineHeight(SourceCardsTokens.LineHeight)),
            },
            MaxLines = 2,
            Ellipsis = ParagraphStyle.HorizontalEllipsis,
            WhiteSpace = WhiteSpace.Normal,
        }, w);
    }
}

/// <summary>
/// Retained visual engine for the overflow stack tile (<c>"+4 more"</c> with up to 4 overlapping 18px
/// ringed favicon marks, rolling count, and muted sites summary).
/// </summary>
internal sealed class SourceCardsStackEngine
{
    public readonly List<(SvgDocument? Icon, string Letter)> Marks = new(SourceCardsTokens.StackMaxMarks);
    public string SitesText = string.Empty;
    public double HoverT;
    public double HoverTarget;
    public double HighlightT;
    public double HighlightTarget;
    public double EnterElapsed = 1.0;
    public double EnterDuration;
    public bool IsFocused;

    private TextEngine? _engine;
    private string? _cachedSites;
    private float _cachedSitesW = -1f;
    private TextLayout? _sitesLayout;

    public SourceCardsCountEngine MoreCount { get; } = new()
    {
        FontSize = SourceCardsTokens.TitleFontSize,
        LineHeight = SourceCardsTokens.LineHeight,
        FontWeight = FontWeight.Medium,
    };

    public bool IsHighlighted => HighlightTarget > 0.5;

    public bool IsAnimating(ArcMotionLevel level)
    {
        if (level == ArcMotionLevel.Off) return false;
        if (EnterElapsed < EnterDuration) return true;
        if (Math.Abs(HoverT - HoverTarget) > 0.002) return true;
        if (Math.Abs(HighlightT - HighlightTarget) > 0.002) return true;
        return MoreCount.IsAnimating(level);
    }

    public void Configure(
        IReadOnlyList<SourceCardsSource> hiddenSources,
        string moreText,
        string sitesText,
        ArcMotionLevel level,
        bool animate)
    {
        Marks.Clear();
        int count = Math.Min(SourceCardsTokens.StackMaxMarks, hiddenSources.Count);
        for (int i = 0; i < count; i++)
        {
            var src = hiddenSources[i];
            string dom = SourceCardsFormat.Domain(src.Url);
            Marks.Add((src.Icon, SourceCardsFormat.Monogram(dom, src.Site ?? src.Title)));
        }
        SitesText = sitesText;
        MoreCount.SetText(moreText, level, animate);
    }

    public void StartEnter(ArcMotionLevel level, bool animate)
    {
        if (!animate || level == ArcMotionLevel.Off)
        {
            EnterElapsed = 1.0;
            EnterDuration = 0.0;
            return;
        }
        EnterElapsed = 0.0;
        EnterDuration = level == ArcMotionLevel.Full ? SourceCardsTokens.CellEnterSec : SourceCardsTokens.ReducedFadeSec;
    }

    public bool SetHovered(bool hovered, ArcMotionLevel level)
    {
        double target = hovered ? 1.0 : 0.0;
        if (Math.Abs(HoverTarget - target) < 0.001) return false;
        HoverTarget = target;
        if (level != ArcMotionLevel.Full) HoverT = target;
        return true;
    }

    public bool SetHighlighted(bool highlighted, ArcMotionLevel level)
    {
        double target = highlighted ? 1.0 : 0.0;
        if (Math.Abs(HighlightTarget - target) < 0.001) return false;
        HighlightTarget = target;
        if (level == ArcMotionLevel.Off) HighlightT = target;
        return true;
    }

    public void Snap()
    {
        HoverT = HoverTarget;
        HighlightT = HighlightTarget;
        EnterElapsed = EnterDuration;
        MoreCount.Snap();
    }

    public bool Step(double dt, ArcMotionLevel level)
    {
        if (level == ArcMotionLevel.Off)
        {
            bool had = IsAnimating(ArcMotionLevel.Full);
            Snap();
            return had;
        }

        bool dirty = false;
        if (EnterElapsed < EnterDuration)
        {
            EnterElapsed = Math.Min(EnterDuration, EnterElapsed + dt);
            dirty = true;
        }

        double rate = dt / SourceCardsTokens.FastTransitionSec;
        if (Math.Abs(HoverT - HoverTarget) > 0.001)
        {
            HoverT = level != ArcMotionLevel.Full
                ? HoverTarget
                : HoverTarget > HoverT
                    ? Math.Min(HoverTarget, HoverT + rate)
                    : Math.Max(HoverTarget, HoverT - rate);
            dirty = true;
        }

        double hlRate = dt / (level == ArcMotionLevel.Full ? SourceCardsTokens.FastTransitionSec : SourceCardsTokens.ReducedFadeSec);
        if (Math.Abs(HighlightT - HighlightTarget) > 0.001)
        {
            HighlightT = HighlightTarget > HighlightT
                ? Math.Min(HighlightTarget, HighlightT + hlRate)
                : Math.Max(HighlightTarget, HighlightT - hlRate);
            dirty = true;
        }

        if (MoreCount.Step(dt, level)) dirty = true;
        return dirty;
    }

    public void Paint(DrawingContext dc, TextEngine engine, Size bounds, ArcDesignTokens tokens,
        SourceCardsIconCache icons, bool example = false, bool compact = false)
    {
        if (bounds.Width <= 1f || bounds.Height <= 1f) return;

        float enterP = EnterDuration <= 0.0001
            ? 1f
            : (float)SourceCardsTokens.StandardEase(Math.Clamp(EnterElapsed / EnterDuration, 0.0, 1.0));
        if (enterP <= 0.002f) return;

        bool pushed = enterP < 0.995f;
        if (pushed) dc.PushLayer(new LayerOptions(enterP));

        float hoverT = (float)SourceCardsTokens.StandardEase(Math.Clamp(HoverT, 0.0, 1.0));
        float hlT = (float)SourceCardsTokens.StandardEase(Math.Clamp(HighlightT, 0.0, 1.0));

        // 1. Highlight accent outline
        bool tint = example && !tokens.IsHighContrast;
        if (!tint && hlT > 0.002f)
        {
            float outM = SourceCardsTokens.OutlineOutset;
            var outRect = new Rect(-outM, -outM, bounds.Width + outM * 2f, bounds.Height + outM * 2f);
            dc.StrokeRoundRect(
                new RoundRect(outRect, SourceCardsTokens.OutlineCornerRadius),
                ArcSpecialAiParts.WithAlpha(tokens.Accent, tokens.Accent.A * hlT),
                new Stroke(SourceCardsTokens.OutlineThickness));
        }

        if (IsFocused)
        {
            float outM = SourceCardsTokens.OutlineOutset;
            var outRect = new Rect(-outM, -outM, bounds.Width + outM * 2f, bounds.Height + outM * 2f);
            dc.StrokeRoundRect(
                new RoundRect(outRect, SourceCardsTokens.OutlineCornerRadius),
                tokens.FocusRing,
                new Stroke(2f));
        }

        // 2. Card box
        Color bg = SourceCardsTokens.LerpColor(tokens.Surface, tokens.SurfaceMuted, hoverT);
        Color border = SourceCardsTokens.LerpColor(tokens.BorderSubtle, tokens.Border, hoverT);
        if (tint)
        {
            bg = SourceCardsTokens.LerpColor(bg, tokens.Accent, (tokens.IsDark ? .11f : .055f) * hlT);
            border = SourceCardsTokens.LerpColor(border, tokens.Accent, .55f * hlT);
        }
        var cardRr = new RoundRect(new Rect(0.5f, 0.5f, bounds.Width - 1f, bounds.Height - 1f), SourceCardsTokens.CardCornerRadius);
        dc.FillRoundRect(cardRr, bg);
        dc.StrokeRoundRect(cardRr, border, new Stroke(1f));

        float pad = example && compact ? 11f : SourceCardsTokens.CardPadding;
        float innerW = MathF.Max(0f, bounds.Width - pad * 2f);
        float lineH = SourceCardsTokens.LineHeight;

        // 3. Overlapping 18px favicon discs with 6px overlap and 1.5px surface ring
        float markSz = SourceCardsTokens.StackMarkSize;
        float stepX = example ? 15f : markSz - SourceCardsTokens.StackMarkOverlap;
        float markY = pad + (lineH - markSz) * 0.5f;
        int markCount = example ? Math.Min(3, Marks.Count) : Marks.Count;
        for (int i = 0; i < markCount; i++)
        {
            var (icon, letter) = Marks[i];
            float mx = pad + i * stepX;
            SourceCardsMarkPainter.Paint(
                dc, engine, icons, icon, letter,
                mx, markY, markSz,
                tokens.BorderSubtle, example ? tokens.Foreground : tokens.TextSecondary,
                ringColor: bg, ringThickness: SourceCardsTokens.StackMarkRing);
        }

        // 4. Rolling "+4 more"
        bool hideSites = example && compact;
        float moreY = hideSites ? bounds.Height - pad - lineH : pad + lineH + SourceCardsTokens.TitleMarginTop;
        dc.Save();
        dc.ClipRect(new Rect(pad - 1f, moreY - 4f, innerW + 2f, lineH + 8f));
        MoreCount.Paint(dc, engine, pad, moreY, tokens.Foreground);
        dc.Restore();

        // 5. Muted sites line ("DevAnswers, Edgehost Docs, WikiRef, …")
        float sitesY = moreY + lineH;
        if (!hideSites && !string.IsNullOrEmpty(SitesText) && innerW > 8f)
        {
            var sitesLayout = GetSitesLayout(engine, SitesText, innerW);
            sitesLayout.Paint(
                dc,
                new Point(pad, sitesY + (lineH - sitesLayout.Height) * 0.5f),
                new Paint(tokens.TextMuted));
        }

        if (pushed) dc.PopLayer();
    }

    private TextLayout GetSitesLayout(TextEngine engine, string text, float maxW)
    {
        float w = MathF.Floor(maxW);
        if (ReferenceEquals(_engine, engine)
            && _sitesLayout is not null
            && string.Equals(_cachedSites, text, StringComparison.Ordinal)
            && MathF.Abs(_cachedSitesW - w) <= 1f)
        {
            return _sitesLayout;
        }
        _engine = engine;
        _cachedSites = text;
        _cachedSitesW = w;
        return _sitesLayout = engine.CreateLayout(text, new ParagraphStyle
        {
            TextStyle = new TextStyle
            {
                FontFamilies = SourceCardsTokens.UiFonts,
                FontSize = SourceCardsTokens.DomainFontSize,
                FontWeight = FontWeight.Normal,
                Color = Color.Black,
                LineHeight = new LineHeight(new PixelLineHeight(SourceCardsTokens.LineHeight)),
            },
            MaxLines = 1,
            Ellipsis = ParagraphStyle.HorizontalEllipsis,
            WhiteSpace = WhiteSpace.NoWrap,
        }, w);
    }
}

/// <summary>Paints a reserved skeleton slot (1:1 port of <c>TKCode.Arc.SourceCardsSkeleton</c>).</summary>
internal static class SourceCardsSkeletonPainter
{
    private static readonly Stroke s_cardBorderStroke = new(1f);

    public static void Paint(DrawingContext dc, Size bounds, ArcDesignTokens tokens, double phaseSeconds, ArcMotionLevel level, bool compact = false)
    {
        if (bounds.Width <= 1f || bounds.Height <= 1f) return;

        var cardRr = new RoundRect(new Rect(0.5f, 0.5f, bounds.Width - 1f, bounds.Height - 1f), SourceCardsTokens.CardCornerRadius);
        dc.FillRoundRect(cardRr, tokens.Surface);
        dc.StrokeRoundRect(cardRr, tokens.BorderSubtle, s_cardBorderStroke);

        float pad = compact ? 11f : SourceCardsTokens.CardPadding;
        float innerW = MathF.Max(0f, bounds.Width - pad * 2f);
        float lineH = SourceCardsTokens.LineHeight;
        float strength = (float)SourceCardsTokens.SkeletonStrength(phaseSeconds, level);
        Color bar = ArcSpecialAiParts.WithAlpha(tokens.SurfaceMuted, tokens.SurfaceMuted.A * strength);

        // Domain line: 14px disc + 8px bar (~42% - mark)
        float mark = SourceCardsTokens.MarkSize;
        dc.FillCircle(new Point(pad + mark * 0.5f, pad + lineH * 0.5f), mark * 0.5f, bar);
        float domX = pad + mark + SourceCardsTokens.MarkGap;
        float domW = MathF.Max(0f, innerW * 0.42f - mark);
        DrawBar(dc, bar, domX, pad + (lineH - SourceCardsTokens.SkeletonDomainBar) * 0.5f, domW, SourceCardsTokens.SkeletonDomainBar);

        // Two title bars: 92% then 60%, 10px tall
        float top = pad + lineH + SourceCardsTokens.TitleMarginTop;
        DrawBar(dc, bar, pad, top + (lineH - SourceCardsTokens.SkeletonTitleBar) * 0.5f, innerW * 0.92f, SourceCardsTokens.SkeletonTitleBar);
        DrawBar(dc, bar, pad, top + lineH + (lineH - SourceCardsTokens.SkeletonTitleBar) * 0.5f, innerW * 0.60f, SourceCardsTokens.SkeletonTitleBar);
    }

    private static void DrawBar(DrawingContext dc, Color color, float x, float y, float w, float h)
    {
        if (w <= 1f || h <= 0.5f) return;
        dc.FillRoundRect(new RoundRect(new Rect(x, y, w, h), h * 0.5f), color);
    }
}

/// <summary>
/// Retained hover/focus preview card engine (1:1 port of <c>TKCode.Arc.SourceCardsPreview</c> + <c>ArcPopup</c>):
/// smooth enter (4px lift, 0.98→1 scale, 160ms) / exit (120ms fade), smooth X/Y glide when switching cards,
/// site mark + name + published date (+ optional relevance pill), 2-line title, 4-line excerpt quote, and external-link domain footer.
/// Zero DOM rebuilds!
/// </summary>
internal sealed class SourceCardsPreviewEngine
{
    public SourceCardsSource? Source { get; private set; }
    public string Domain { get; private set; } = string.Empty;
    public string Site { get; private set; } = string.Empty;
    public string Letter { get; private set; } = string.Empty;
    public bool HasPublished => !string.IsNullOrWhiteSpace(Source?.Published);
    public bool HasSnippet => !string.IsNullOrWhiteSpace(Source?.Snippet);
    public SourceCardsPreviewPlacement Placement { get; private set; } = SourceCardsPreviewPlacement.TopEdgeAlignedLeft;

    public bool IsOpen { get; private set; }
    public double Visibility { get; private set; }
    public float Width { get; private set; } = SourceCardsTokens.PreviewWidth;
    public float MeasuredHeight { get; private set; } = 132f;

    public SourceCardsSpringScalar GlideX;
    public SourceCardsSpringScalar GlideY;

    // Cached layouts for 0-alloc steady paint
    private TextEngine? _engine;
    private SourceCardsSource? _cachedSource;
    private float _cachedWidth = -1f;
    private TextLayout? _siteLayout;
    private TextLayout? _pubLayout;
    private TextLayout? _relLayout;
    private TextLayout? _titleLayout;
    private TextLayout? _snippetLayout;
    private TextLayout? _domainLayout;

    public bool IsVisible => IsOpen || Visibility > 0.002;

    public bool IsAnimating(ArcMotionLevel level)
    {
        if (level == ArcMotionLevel.Off) return false;
        double target = IsOpen ? 1.0 : 0.0;
        if (Math.Abs(Visibility - target) > 0.002) return true;
        return GlideX.IsAnimating || GlideY.IsAnimating;
    }

    public void Show(
        SourceCardsSource source,
        float targetX,
        float targetY,
        float width,
        SourceCardsPreviewPlacement placement,
        ArcMotionLevel level)
    {
        bool wasOpen = IsOpen;
        Source = source;
        Domain = SourceCardsFormat.Domain(source.Url);
        Site = string.IsNullOrWhiteSpace(source.Site) ? Domain : source.Site!;
        Letter = SourceCardsFormat.Monogram(Domain, source.Site ?? source.Title);
        Width = MathF.Max(140f, width);
        Placement = placement;
        IsOpen = true;

        if (!wasOpen || level != ArcMotionLevel.Full)
        {
            GlideX.Jump(targetX);
            GlideY.Jump(targetY);
        }
        else
        {
            GlideX.AnimateTo(targetX, SourceCardsTokens.PreviewGlideSpring, animate: true);
            GlideY.AnimateTo(targetY, SourceCardsTokens.PreviewGlideSpring, animate: true);
        }

        if (level == ArcMotionLevel.Off)
        {
            Visibility = 1.0;
        }
    }

    public void Hide(bool immediately, ArcMotionLevel level)
    {
        IsOpen = false;
        if (immediately || level == ArcMotionLevel.Off)
        {
            Visibility = 0.0;
        }
    }

    public void Snap()
    {
        Visibility = IsOpen ? 1.0 : 0.0;
        GlideX.Jump(GlideX.Target);
        GlideY.Jump(GlideY.Target);
    }

    public bool Step(double dt, ArcMotionLevel level)
    {
        if (level == ArcMotionLevel.Off)
        {
            bool had = IsAnimating(ArcMotionLevel.Full);
            Snap();
            return had;
        }

        bool dirty = false;
        double target = IsOpen ? 1.0 : 0.0;
        if (Math.Abs(Visibility - target) > 0.001)
        {
            double dur = IsOpen
                ? (level == ArcMotionLevel.Full ? SourceCardsTokens.PreviewEnterSec : SourceCardsTokens.ReducedFadeSec)
                : SourceCardsTokens.PreviewExitSec;
            double step = dt / dur;
            Visibility = target > Visibility
                ? Math.Min(1.0, Visibility + step)
                : Math.Max(0.0, Visibility - step);
            dirty = true;
        }

        if (GlideX.Step(dt)) dirty = true;
        if (GlideY.Step(dt)) dirty = true;
        return dirty;
    }

    public Size Measure(TextEngine engine)
    {
        if (Source is null) return new Size(Width, 0f);
        EnsureLayouts(engine);
        return new Size(Width, MeasuredHeight);
    }

    public void Paint(
        DrawingContext dc,
        TextEngine engine,
        ArcDesignTokens tokens,
        ArcMotionLevel level,
        SourceCardsIconCache icons)
    {
        if (Source is null || Visibility <= 0.002) return;
        EnsureLayouts(engine);

        float p = (float)(IsOpen
            ? SourceCardsTokens.EnterEase(Math.Clamp(Visibility, 0.0, 1.0))
            : SourceCardsTokens.StandardEase(Math.Clamp(Visibility, 0.0, 1.0)));

        float scale = level == ArcMotionLevel.Full
            ? SourceCardsTokens.PreviewEnterScale + (1f - SourceCardsTokens.PreviewEnterScale) * p
            : 1f;
        bool isBelow = Placement is SourceCardsPreviewPlacement.BottomEdgeAlignedLeft or SourceCardsPreviewPlacement.BottomEdgeAlignedRight;
        float offsetSign = isBelow ? -1f : 1f;
        float enterY = level == ArcMotionLevel.Full ? offsetSign * SourceCardsTokens.PreviewEnterOffset * (1f - p) : 0f;

        bool pushed = p < 0.995f;
        if (pushed) dc.PushLayer(new LayerOptions(p));

        dc.Save();
        float cx = Width * 0.5f;
        float cy = MeasuredHeight * 0.5f;
        if (MathF.Abs(enterY) > 0.01f) dc.Translate(0f, enterY);
        if (MathF.Abs(scale - 1f) > 0.001f)
        {
            dc.Transform(Matrix3x2.CreateScale(scale, scale, new Vector2(cx, cy)));
        }

        var rect = new Rect(0.5f, 0.5f, Width - 1f, MeasuredHeight - 1f);
        var rr = new RoundRect(rect, SourceCardsTokens.PreviewCornerRadius);

        // Floating shadow
        dc.DrawBoxShadow(rr, new BoxShadow(0f, 8f, 24f, -4f, ArcSpecialAiParts.WithAlpha(tokens.Foreground, 0.14f)));
        dc.DrawBoxShadow(rr, new BoxShadow(0f, 2f, 6f, 0f, ArcSpecialAiParts.WithAlpha(tokens.Foreground, 0.06f)));

        // Raised card surface & border
        dc.FillRoundRect(rr, tokens.SurfaceRaised);
        dc.StrokeRoundRect(rr, tokens.Border, new Stroke(1f));

        float pad = SourceCardsTokens.PreviewPadding;
        float innerW = Width - pad * 2f;
        float gap = SourceCardsTokens.PreviewGap;
        float y = pad;

        // 1. Header row (18px): 16px mark + site name + published date (+ optional relevance pill)
        float markSz = SourceCardsTokens.PreviewMarkSize;
        SourceCardsMarkPainter.Paint(
            dc, engine, icons, Source.Icon, Letter,
            pad, y + (SourceCardsTokens.LineHeight - markSz) * 0.5f, markSz,
            tokens.SurfaceMuted, tokens.Foreground);

        float rightEdge = pad + innerW;
        if (_relLayout is not null)
        {
            float pillW = MathF.Ceiling(_relLayout.Width + 10f);
            float pillH = 16f;
            float pillX = rightEdge - pillW;
            float pillY = y + (SourceCardsTokens.LineHeight - pillH) * 0.5f;
            dc.FillRoundRect(new RoundRect(new Rect(pillX, pillY, pillW, pillH), 8f), tokens.AccentSubtle);
            _relLayout.Paint(
                dc,
                new Point(pillX + (pillW - _relLayout.Width) * 0.5f, pillY + (pillH - _relLayout.Height) * 0.5f),
                new Paint(tokens.Accent));
            rightEdge = pillX - 6f;
        }
        if (_pubLayout is not null)
        {
            float pubX = rightEdge - _pubLayout.Width;
            _pubLayout.Paint(
                dc,
                new Point(pubX, y + (SourceCardsTokens.LineHeight - _pubLayout.Height) * 0.5f),
                new Paint(tokens.TextMuted));
        }
        if (_siteLayout is not null)
        {
            _siteLayout.Paint(
                dc,
                new Point(pad + markSz + 6f, y + (SourceCardsTokens.LineHeight - _siteLayout.Height) * 0.5f),
                new Paint(tokens.TextSecondary));
        }
        y += SourceCardsTokens.LineHeight + gap;

        // 2. Title (max 2 lines)
        if (_titleLayout is not null)
        {
            _titleLayout.Paint(dc, new Point(pad, y), new Paint(tokens.Foreground));
            y += MathF.Min(SourceCardsTokens.TitleHeight, _titleLayout.Height) + gap;
        }

        // 3. Passage snippet (max 4 lines)
        if (_snippetLayout is not null)
        {
            float maxSnipH = SourceCardsTokens.PreviewSnippetLines * SourceCardsTokens.LineHeight;
            dc.Save();
            dc.ClipRect(new Rect(pad, y, innerW, maxSnipH));
            _snippetLayout.Paint(dc, new Point(pad, y), new Paint(tokens.TextSecondary));
            dc.Restore();
            y += MathF.Min(maxSnipH, _snippetLayout.Height) + gap;
        }

        // 4. Footer: 12px ExternalLink glyph + domain
        icons.Draw(dc, ArcIcons.ExternalLink, new Rect(pad, y + (SourceCardsTokens.LineHeight - 12f) * 0.5f, 12f, 12f), tokens.TextMuted);
        if (_domainLayout is not null)
        {
            _domainLayout.Paint(
                dc,
                new Point(pad + 17f, y + (SourceCardsTokens.LineHeight - _domainLayout.Height) * 0.5f),
                new Paint(tokens.TextMuted));
        }

        dc.Restore();
        if (pushed) dc.PopLayer();
    }

    private void EnsureLayouts(TextEngine engine)
    {
        if (ReferenceEquals(_engine, engine)
            && ReferenceEquals(_cachedSource, Source)
            && MathF.Abs(_cachedWidth - Width) <= 0.5f)
        {
            return;
        }
        _engine = engine;
        _cachedSource = Source;
        _cachedWidth = Width;

        if (Source is null)
        {
            MeasuredHeight = 0f;
            return;
        }

        float pad = SourceCardsTokens.PreviewPadding;
        float innerW = MathF.Max(40f, Width - pad * 2f);
        float gap = SourceCardsTokens.PreviewGap;

        _relLayout = null;
        float rightUsed = 0f;
        if (Source.Relevance is { } rel && rel > 0.0)
        {
            int pct = (int)Math.Clamp(Math.Round(rel * 100.0), 1, 100);
            string relText = string.Create(CultureInfo.InvariantCulture, $"{pct}%");
            _relLayout = engine.CreateLayout(relText, new ParagraphStyle
            {
                TextStyle = new TextStyle
                {
                    FontFamilies = SourceCardsTokens.UiFonts,
                    FontSize = 10.5f,
                    FontWeight = FontWeight.Medium,
                    Color = Color.Black,
                },
                MaxLines = 1,
                WhiteSpace = WhiteSpace.NoWrap,
            }, float.PositiveInfinity);
            rightUsed += MathF.Ceiling(_relLayout.Width + 10f) + 6f;
        }

        _pubLayout = null;
        if (!string.IsNullOrWhiteSpace(Source.Published))
        {
            _pubLayout = engine.CreateLayout(Source.Published!, new ParagraphStyle
            {
                TextStyle = new TextStyle
                {
                    FontFamilies = SourceCardsTokens.UiFonts,
                    FontSize = SourceCardsTokens.DomainFontSize,
                    FontWeight = FontWeight.Normal,
                    Color = Color.Black,
                    LineHeight = new LineHeight(new PixelLineHeight(SourceCardsTokens.LineHeight)),
                },
                MaxLines = 1,
                WhiteSpace = WhiteSpace.NoWrap,
            }, float.PositiveInfinity);
            rightUsed += _pubLayout.Width + 6f;
        }

        float siteMaxW = MathF.Max(24f, innerW - SourceCardsTokens.PreviewMarkSize - 6f - rightUsed);
        _siteLayout = engine.CreateLayout(Site, new ParagraphStyle
        {
            TextStyle = new TextStyle
            {
                FontFamilies = SourceCardsTokens.UiFonts,
                FontSize = SourceCardsTokens.DomainFontSize,
                FontWeight = FontWeight.Medium,
                Color = Color.Black,
                LineHeight = new LineHeight(new PixelLineHeight(SourceCardsTokens.LineHeight)),
            },
            MaxLines = 1,
            Ellipsis = ParagraphStyle.HorizontalEllipsis,
            WhiteSpace = WhiteSpace.NoWrap,
        }, siteMaxW);

        _titleLayout = string.IsNullOrEmpty(Source.Title)
            ? null
            : engine.CreateLayout(Source.Title, new ParagraphStyle
            {
                TextStyle = new TextStyle
                {
                    FontFamilies = SourceCardsTokens.UiFonts,
                    FontSize = SourceCardsTokens.TitleFontSize,
                    FontWeight = FontWeight.Medium,
                    Color = Color.Black,
                    LineHeight = new LineHeight(new PixelLineHeight(SourceCardsTokens.LineHeight)),
                },
                MaxLines = 2,
                Ellipsis = ParagraphStyle.HorizontalEllipsis,
                WhiteSpace = WhiteSpace.Normal,
            }, innerW);

        _snippetLayout = string.IsNullOrWhiteSpace(Source.Snippet)
            ? null
            : engine.CreateLayout(Source.Snippet!, new ParagraphStyle
            {
                TextStyle = new TextStyle
                {
                    FontFamilies = SourceCardsTokens.UiFonts,
                    FontSize = SourceCardsTokens.PreviewSnippetFontSize,
                    FontWeight = FontWeight.Normal,
                    Color = Color.Black,
                    LineHeight = new LineHeight(new PixelLineHeight(SourceCardsTokens.LineHeight)),
                },
                MaxLines = SourceCardsTokens.PreviewSnippetLines,
                Ellipsis = ParagraphStyle.HorizontalEllipsis,
                WhiteSpace = WhiteSpace.Normal,
            }, innerW);

        _domainLayout = engine.CreateLayout(Domain, new ParagraphStyle
        {
            TextStyle = new TextStyle
            {
                FontFamilies = SourceCardsTokens.UiFonts,
                FontSize = SourceCardsTokens.DomainFontSize,
                FontWeight = FontWeight.Normal,
                Color = Color.Black,
                LineHeight = new LineHeight(new PixelLineHeight(SourceCardsTokens.LineHeight)),
            },
            MaxLines = 1,
            Ellipsis = ParagraphStyle.HorizontalEllipsis,
            WhiteSpace = WhiteSpace.NoWrap,
        }, MathF.Max(20f, innerW - 17f));

        float h = pad + SourceCardsTokens.LineHeight + gap;
        if (_titleLayout is not null)
        {
            h += MathF.Min(SourceCardsTokens.TitleHeight, _titleLayout.Height) + gap;
        }
        if (_snippetLayout is not null)
        {
            h += MathF.Min(SourceCardsTokens.PreviewSnippetLines * SourceCardsTokens.LineHeight, _snippetLayout.Height) + gap;
        }
        h += SourceCardsTokens.LineHeight + pad;
        MeasuredHeight = MathF.Ceiling(h);
    }
}

/// <summary>Spring-animated container height engine (<c>ArcMotionPresets.Settle</c>) for grid/answer glide.</summary>
internal sealed class SourceCardsHeightEngine
{
    private SourceCardsSpringScalar _spring;

    public double CurrentHeight => _spring.Value;
    public double TargetHeight => _spring.Target;
    public bool IsInitialized => _spring.IsInitialized;
    public bool IsAnimating(ArcMotionLevel level) => level == ArcMotionLevel.Full && _spring.IsAnimating;

    public void SetTarget(double height, ArcMotionLevel level, bool animate)
    {
        height = Math.Max(0.0, height);
        // The rebuild that follows a state change syncs again without animating; it must not cancel the motion already under way.
        if (!animate && IsAnimating(level) && Math.Abs(_spring.Target - height) < 0.25) return;
        if (!_spring.IsInitialized || !animate || level != ArcMotionLevel.Full)
        {
            _spring.Jump(height);
            return;
        }
        _spring.AnimateTo(height, SourceCardsTokens.HeightSpring, animate: true, restDelta: 0.25);
    }

    public bool Step(double dt, ArcMotionLevel level)
    {
        if (!_spring.IsAnimating) return false;
        if (level != ArcMotionLevel.Full)
        {
            _spring.Jump(_spring.Target);
            return true;
        }
        return _spring.Step(dt, restDelta: 0.25, restVelocity: 0.5);
    }

    public void Snap() => _spring.Jump(_spring.Target);
}
