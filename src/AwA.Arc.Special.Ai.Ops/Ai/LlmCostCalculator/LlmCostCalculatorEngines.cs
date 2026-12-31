using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using AwAUI.Svg;
using AwAUI.Text;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// Retained rolling-odometer money figure engine for <see cref="LlmCostCalculator"/>
/// (1:1 port of <c>RollingDigits</c> with <c>PriceRoll = 240ms ease-out</c>):
/// renders US-dollar figures with tabular numerals (<c>tnum</c>), vertical digit-wheel roll transitions
/// clipped per digit slot, and <c>—</c> dash state when no data is available. Zero per-frame DOM rebuilds
/// and zero per-frame allocations during paint.
/// </summary>
internal sealed class LlmRollingFigureEngine
{
    private static readonly FontFeature[] s_tabularFeatures = [new FontFeature("tnum", 1)];

    internal bool HideCurrency { get; init; }
    private LlmCostFigure? _target;
    private double _fromValue;
    private double _displayValue;
    private double _elapsed;
    private bool _rolling;
    private int _rollDirection; // +1 up, -1 down

    // Cached glyph layouts per font size/weight
    private TextEngine? _cachedEngine;
    private float _cachedFontSize;
    private FontWeight _cachedWeight;
    private readonly TextLayout?[] _digitLayouts = new TextLayout?[10];
    private float _digitWidth;
    private float _lineHeight;
    private readonly Dictionary<string, TextLayout> _miscLayouts = new(16, StringComparer.Ordinal);

    /// <summary>Current target figure, or null when showing a dash placeholder.</summary>
    public LlmCostFigure? Target => _target;

    /// <summary>True while rolling from an earlier figure to <see cref="Target"/>.</summary>
    public bool IsRolling => _rolling;

    /// <summary>Current numeric value being displayed.</summary>
    public double DisplayedValue => _displayValue;

    /// <summary>Formatted text of the currently displayed figure (or <c>"—"</c> when no data).</summary>
    public string DisplayText
    {
        get
        {
            if (_target is not { } fig)
            {
                return "—";
            }
            double rounded = Math.Round(_displayValue, fig.Decimals, MidpointRounding.AwayFromZero);
            return (HideCurrency ? "" : "$") + rounded.ToString("N" + fig.Decimals, LlmCostCalculatorMath.UsCulture) + fig.Suffix;
        }
    }

    public bool Show(LlmCostFigure? figure, bool animate, ArcMotionLevel motionLevel)
    {
        if (figure is not { } next)
        {
            bool changed = _target is not null || _rolling;
            _target = null;
            _rolling = false;
            _displayValue = 0.0;
            return changed;
        }

        LlmCostFigure? prev = _target;
        _target = next;
        if (prev is { } before && before == next)
        {
            return false;
        }

        double current = _rolling ? _displayValue : (prev?.Value ?? next.Value);
        bool sameFormat = prev is { } p
            && p.Decimals == next.Decimals
            && string.Equals(p.Suffix, next.Suffix, StringComparison.Ordinal);

        bool shouldRoll = animate
            && motionLevel == ArcMotionLevel.Full
            && prev is not null
            && sameFormat
            && Math.Abs(next.Value - current) > 1e-9;

        if (shouldRoll)
        {
            _fromValue = current;
            _displayValue = current;
            _elapsed = 0.0;
            _rollDirection = next.Value >= current ? 1 : -1;
            _rolling = true;
        }
        else
        {
            _fromValue = next.Value;
            _displayValue = next.Value;
            _elapsed = LlmCostCalculatorTokens.PriceRollSeconds;
            _rolling = false;
        }
        return true;
    }

    public void Snap()
    {
        if (_target is { } fig)
        {
            _displayValue = fig.Value;
            _fromValue = fig.Value;
        }
        _rolling = false;
    }

    public bool Step(double dt, ArcMotionLevel motionLevel)
    {
        if (!_rolling || _target is not { } fig)
        {
            return false;
        }
        if (motionLevel != ArcMotionLevel.Full)
        {
            Snap();
            return true;
        }

        _elapsed += dt;
        double rawT = Math.Clamp(_elapsed / LlmCostCalculatorTokens.PriceRollSeconds, 0.0, 1.0);
        double eased = LlmCostCalculatorTokens.EaseOut(rawT);
        _displayValue = _fromValue + (fig.Value - _fromValue) * eased;

        if (rawT >= 1.0)
        {
            _displayValue = fig.Value;
            _rolling = false;
        }
        return true;
    }

    public float MeasureWidth(TextEngine engine, float fontSize, FontWeight weight)
    {
        EnsureCache(engine, fontSize, weight);
        string text = DisplayText;
        float w = 0f;
        for (int i = 0; i < text.Length; i++)
        {
            char ch = text[i];
            if (ch is >= '0' and <= '9')
            {
                w += _digitWidth;
            }
            else
            {
                w += GetMiscLayout(engine, ch.ToString()).Width;
            }
        }
        return w;
    }

    public float LineHeight(TextEngine engine, float fontSize, FontWeight weight)
    {
        EnsureCache(engine, fontSize, weight);
        return _lineHeight;
    }

    public void Paint(
        DrawingContext dc,
        TextEngine engine,
        float x,
        float y,
        float fontSize,
        FontWeight weight,
        Color color,
        Color mutedColor,
        bool rightAligned = false)
    {
        EnsureCache(engine, fontSize, weight);

        if (_target is not { } fig)
        {
            var dash = GetMiscLayout(engine, "—");
            float dx = rightAligned ? x - dash.Width : x;
            dash.Paint(dc, new Point(dx, y), new Paint(mutedColor));
            return;
        }

        string text = DisplayText;
        float totalW = MeasureStringWidth(engine, text);
        float cursorX = rightAligned ? x - totalW : x;

        // Subtle vertical reel offset while rolling (creates authentic odometer wheel motion)
        double rollProgress = _rolling
            ? Math.Clamp(_elapsed / LlmCostCalculatorTokens.PriceRollSeconds, 0.0, 1.0)
            : 1.0;
        double eased = LlmCostCalculatorTokens.EaseOut(rollProgress);
        float reelOffset = _rolling ? (float)((1.0 - eased) * _lineHeight * 0.28 * _rollDirection) : 0f;

        var paint = new Paint(color);
        for (int i = 0; i < text.Length; i++)
        {
            char ch = text[i];
            if (ch is >= '0' and <= '9')
            {
                int digit = ch - '0';
                var layout = _digitLayouts[digit]!;
                if (_rolling && MathF.Abs(reelOffset) > 0.25f)
                {
                    // Clip digit slot and draw subtle vertical wheel roll
                    dc.Save();
                    dc.ClipRect(new Rect(cursorX - 0.5f, y, _digitWidth + 1f, _lineHeight));
                    float dx = cursorX + (_digitWidth - layout.Width) * 0.5f;
                    layout.Paint(dc, new Point(dx, y + reelOffset), paint);
                    dc.Restore();
                }
                else
                {
                    float dx = cursorX + (_digitWidth - layout.Width) * 0.5f;
                    layout.Paint(dc, new Point(dx, y), paint);
                }
                cursorX += _digitWidth;
            }
            else
            {
                var layout = GetMiscLayout(engine, ch.ToString());
                layout.Paint(dc, new Point(cursorX, y), paint);
                cursorX += layout.Width;
            }
        }
    }

    private float MeasureStringWidth(TextEngine engine, string text)
    {
        float w = 0f;
        for (int i = 0; i < text.Length; i++)
        {
            char ch = text[i];
            w += ch is >= '0' and <= '9' ? _digitWidth : GetMiscLayout(engine, ch.ToString()).Width;
        }
        return w;
    }

    private void EnsureCache(TextEngine engine, float fontSize, FontWeight weight)
    {
        if (ReferenceEquals(_cachedEngine, engine)
            && MathF.Abs(_cachedFontSize - fontSize) < 0.01f
            && _cachedWeight == weight)
        {
            return;
        }

        _cachedEngine = engine;
        _cachedFontSize = fontSize;
        _cachedWeight = weight;
        _miscLayouts.Clear();

        var style = new TextStyle
        {
            FontFamilies = LlmCostCalculatorTokens.DisplayFonts,
            FontSize = fontSize,
            FontWeight = weight,
            Color = Color.Black,
            Features = s_tabularFeatures,
        };
        var para = new ParagraphStyle { TextStyle = style, MaxLines = 1 };

        float maxW = 0f;
        float maxH = 0f;
        for (int d = 0; d < 10; d++)
        {
            var layout = engine.CreateLayout(d.ToString(CultureInfo.InvariantCulture), para, float.PositiveInfinity);
            _digitLayouts[d] = layout;
            if (layout.Width > maxW) maxW = layout.Width;
            if (layout.Height > maxH) maxH = layout.Height;
        }
        _digitWidth = MathF.Max(maxW, fontSize * 0.54f);
        _lineHeight = MathF.Max(maxH, fontSize * 1.15f);
    }

    private TextLayout GetMiscLayout(TextEngine engine, string glyph)
    {
        if (_miscLayouts.TryGetValue(glyph, out var cached))
        {
            return cached;
        }
        var style = new TextStyle
        {
            FontFamilies = LlmCostCalculatorTokens.DisplayFonts,
            FontSize = _cachedFontSize,
            FontWeight = _cachedWeight,
            Color = Color.Black,
            Features = s_tabularFeatures,
        };
        var layout = engine.CreateLayout(glyph, new ParagraphStyle { TextStyle = style, MaxLines = 1 }, float.PositiveInfinity);
        if (_miscLayouts.Count > 32) _miscLayouts.Clear();
        _miscLayouts[glyph] = layout;
        return layout;
    }
}

/// <summary>
/// 100ms-out / 160ms-in crossfade text engine (1:1 with <c>ArcContentSwap Mode="Crossfade"</c>).
/// </summary>
internal sealed class LlmTextCrossfadeEngine
{
    public bool Wrap { get; set; }
    private string _current = string.Empty;
    private string _previous = string.Empty;
    private double _elapsed = 1.0;
    private bool _swapping;

    public string CurrentText => _current;
    public bool IsAnimating => _swapping;

    public bool SetText(string text, bool animate, ArcMotionLevel motionLevel)
    {
        text ??= string.Empty;
        if (string.Equals(_current, text, StringComparison.Ordinal))
        {
            return false;
        }
        if (animate && motionLevel != ArcMotionLevel.Off && _current.Length > 0)
        {
            _previous = _current;
            _current = text;
            _elapsed = 0.0;
            _swapping = true;
        }
        else
        {
            _previous = string.Empty;
            _current = text;
            _elapsed = 1.0;
            _swapping = false;
        }
        return true;
    }

    public void Snap()
    {
        _previous = string.Empty;
        _swapping = false;
    }

    public bool Step(double dt, ArcMotionLevel motionLevel)
    {
        if (!_swapping)
        {
            return false;
        }
        if (motionLevel == ArcMotionLevel.Off)
        {
            Snap();
            return true;
        }
        _elapsed += dt;
        double total = LlmCostCalculatorTokens.SwapOutSeconds + LlmCostCalculatorTokens.SwapInSeconds;
        if (_elapsed >= total)
        {
            _previous = string.Empty;
            _swapping = false;
        }
        return true;
    }

    public void Paint(
        DrawingContext dc,
        TextEngine engine,
        float x,
        float y,
        float maxWidth,
        float fontSize,
        FontWeight weight,
        Color color,
        bool rightAligned = false)
    {
        if (!_swapping)
        {
            if (_current.Length == 0) return;
            DrawLine(dc, engine, _current, x, y, maxWidth, fontSize, weight, color, rightAligned);
            return;
        }

        double outDur = LlmCostCalculatorTokens.SwapOutSeconds;
        double inDur = LlmCostCalculatorTokens.SwapInSeconds;
        if (_elapsed < outDur)
        {
            float alpha = (float)(1.0 - Math.Clamp(_elapsed / outDur, 0.0, 1.0));
            if (_previous.Length > 0 && alpha > 0.01f)
            {
                DrawLine(dc, engine, _previous, x, y, maxWidth, fontSize, weight, ArcSpecialAiParts.WithAlpha(color, color.A * alpha), rightAligned);
            }
        }
        else
        {
            float alpha = (float)Math.Clamp((_elapsed - outDur) / inDur, 0.0, 1.0);
            if (_current.Length > 0 && alpha > 0.01f)
            {
                DrawLine(dc, engine, _current, x, y, maxWidth, fontSize, weight, ArcSpecialAiParts.WithAlpha(color, color.A * alpha), rightAligned);
            }
        }
    }

    private void DrawLine(
        DrawingContext dc,
        TextEngine engine,
        string text,
        float x,
        float y,
        float maxWidth,
        float fontSize,
        FontWeight weight,
        Color color,
        bool rightAligned)
    {
        var style = new TextStyle
        {
            FontFamilies = LlmCostCalculatorTokens.UiFonts,
            FontSize = fontSize,
            FontWeight = weight,
            Color = Color.Black,
        };
        var para = new ParagraphStyle { TextStyle = style, MaxLines = Wrap ? 3 : 1, Ellipsis = "…" };
        var layout = engine.CreateLayout(text, para, MathF.Max(20f, maxWidth));
        float drawX = rightAligned ? MathF.Max(x, x + maxWidth - layout.Width) : x;
        layout.Paint(dc, new Point(drawX, y), new Paint(color));
    }
}

/// <summary>
/// Retained interactive stepped slider engine for <see cref="LlmCostCalculator"/>:
/// paints label, bold tabular value readout, rounded pill track with subtle stop ticks,
/// spring-smoothed accent fill, and interactive thumb with hover/drag halo. Zero DOM rebuilds during scrub.
/// </summary>
internal sealed class LlmSliderEngine
{
    internal bool Comparison { get; set; }
    private static readonly FontFeature[] s_tabularFeatures = [new FontFeature("tnum", 1)];

    private string _label = string.Empty;
    private string _valueText = string.Empty;
    private int _stopCount = 2;
    private int _stopIndex;
    private double _targetFraction;
    private double _shownFraction;
    private double _velocity;
    private bool _placed;
    private bool _hovered;
    private bool _dragging;
    private bool _disabled;
    private float _lastWidth = 180f;
    private readonly LlmRollingFigureEngine _reading = new() { HideCurrency = true };

    public int StopIndex => _stopIndex;
    public double ShownFraction => _shownFraction;
    public double TargetFraction => _targetFraction;
    public bool IsDragging => _dragging;
    public bool IsAnimating => _reading.IsRolling || Math.Abs(_shownFraction - _targetFraction) > 0.0005 || Math.Abs(_velocity) > 0.005;

    public void Update(
        string label,
        string valueText,
        int stopIndex,
        int stopCount,
        bool disabled,
        bool animate,
        ArcMotionLevel motionLevel)
    {
        _label = label;
        _valueText = valueText;
        if (Comparison && int.TryParse(valueText, NumberStyles.AllowThousands, LlmCostCalculatorMath.UsCulture, out int n))
            _reading.Show(new LlmCostFigure(n, 0, ""), animate, motionLevel);
        _stopCount = Math.Max(2, stopCount);
        _stopIndex = Math.Clamp(stopIndex, 0, _stopCount - 1);
        _disabled = disabled;
        _targetFraction = _stopCount > 1 ? _stopIndex / (double)(_stopCount - 1) : 1.0;

        if (!_placed || !animate || motionLevel != ArcMotionLevel.Full)
        {
            _placed = true;
            _shownFraction = _targetFraction;
            _velocity = 0.0;
        }
    }

    public bool SetHovered(bool hovered)
    {
        if (_hovered == hovered) return false;
        _hovered = hovered;
        return true;
    }

    public bool SetDragging(bool dragging)
    {
        if (_dragging == dragging) return false;
        _dragging = dragging;
        return true;
    }

    public int HitTestStop(float localX)
    {
        float pad = Comparison ? 11f : LlmCostCalculatorTokens.SliderThumbRadius + 2f;
        float trackW = MathF.Max(1f, _lastWidth - pad * 2f);
        float t = Math.Clamp((localX - pad) / trackW, 0f, 1f);
        return Math.Clamp((int)MathF.Round(t * (_stopCount - 1)), 0, _stopCount - 1);
    }

    public bool Step(double dt, ArcMotionLevel motionLevel)
    {
        if (!IsAnimating) return false;
        if (Comparison) _reading.Step(dt, motionLevel);
        if (motionLevel != ArcMotionLevel.Full)
        {
            _shownFraction = _targetFraction;
            _velocity = 0.0;
            return true;
        }
        LlmCostCalculatorTokens.StepCriticallyDamped(ref _shownFraction, ref _velocity, _targetFraction, dt);
        return true;
    }

    public void Paint(DrawingContext dc, TextEngine engine, Size size, ArcDesignTokens tokens)
    {
        float w = size.Width;
        float h = size.Height;
        if (w <= 4f || h <= 4f) return;
        _lastWidth = w;

        float alpha = _disabled ? 0.45f : 1f;
        Color labelColor = ArcSpecialAiParts.WithAlpha(tokens.TextMuted, tokens.TextMuted.A * alpha);
        Color valueColor = ArcSpecialAiParts.WithAlpha(tokens.Foreground, tokens.Foreground.A * alpha);

        if (Comparison)
        {
            labelColor = ArcSpecialAiParts.WithAlpha(tokens.Foreground, alpha);
            valueColor = ArcSpecialAiParts.WithAlpha(tokens.TextSecondary, alpha);
        }
        // Top row: label on left, tabular value on right
        var labelStyle = new TextStyle
        {
            FontFamilies = LlmCostCalculatorTokens.UiFonts,
            FontSize = Comparison ? 13f : LlmCostCalculatorTokens.SliderLabelFontSize,
            FontWeight = Comparison ? FontWeight.Medium : FontWeight.Normal,
            Color = Color.Black,
        };
        var labelLayout = engine.CreateLayout(_label, new ParagraphStyle { TextStyle = labelStyle, MaxLines = 1, Ellipsis = "…" }, MathF.Max(20f, w * 0.62f));
        labelLayout.Paint(dc, new Point(0f, 2f), new Paint(labelColor));

        if (Comparison && _reading.Target.HasValue)
            _reading.Paint(dc, engine, w, 1.5f, 13f, FontWeight.Normal, valueColor, valueColor, rightAligned: true);
        else
        {
            var valStyle = new TextStyle
        {
            FontFamilies = LlmCostCalculatorTokens.UiFonts,
            FontSize = LlmCostCalculatorTokens.SliderValueFontSize,
            FontWeight = FontWeight.SemiBold,
            Color = Color.Black,
            Features = s_tabularFeatures,
        };
        var valLayout = engine.CreateLayout(_valueText, new ParagraphStyle { TextStyle = valStyle, MaxLines = 1 }, MathF.Max(20f, w * 0.45f));
        valLayout.Paint(dc, new Point(MathF.Max(0f, w - valLayout.Width), 1.5f), new Paint(valueColor));
        }

        // Track geometry
        float thumbR = Comparison ? 11f : LlmCostCalculatorTokens.SliderThumbRadius;
        float trackLeft = thumbR + 1f;
        float trackRight = MathF.Max(trackLeft + 4f, w - thumbR - 1f);
        float trackW = trackRight - trackLeft;
        float trackH = LlmCostCalculatorTokens.SliderTrackHeight;
        float trackCy = Comparison ? 38f : h - thumbR - 5f;
        float trackTop = trackCy - trackH * 0.5f;
        float trackRadius = trackH * 0.5f;

        Color trackFill = Comparison ? ArcSpecialAiParts.WithAlpha(tokens.ControlTrack, alpha) : ArcSpecialAiParts.WithAlpha(tokens.SurfaceMuted, tokens.SurfaceMuted.A * alpha);
        dc.FillRoundRect(new RoundRect(new Rect(trackLeft, trackTop, trackW, trackH), trackRadius), trackFill);

        // Subtle stop tick dots along track
        Color tickColor = ArcSpecialAiParts.WithAlpha(tokens.BorderStrong, 0.35f * alpha);
        for (int i = 0; !Comparison && i < _stopCount; i++)
        {
            float tx = trackLeft + trackW * (i / (float)(_stopCount - 1));
            ArcSpecialAiParts.DrawCircle(dc, tx, trackCy, 1.1f, tickColor);
        }

        // Spring-smoothed accent fill
        float frac = (float)Math.Clamp(_shownFraction, 0.0, 1.0);
        float fillW = trackW * frac;
        Color accentFill = ArcSpecialAiParts.WithAlpha(tokens.Accent, tokens.Accent.A * alpha);
        if (fillW > 0.5f)
        {
            dc.FillRoundRect(new RoundRect(new Rect(trackLeft, trackTop, MathF.Max(trackH, fillW), trackH), trackRadius), accentFill);
        }

        // Thumb with hover / drag focus halo
        float thumbX = trackLeft + fillW;
        if ((_hovered || _dragging) && !_disabled)
        {
            float haloR = _dragging ? thumbR + 5f : thumbR + 3.5f;
            Color halo = ArcSpecialAiParts.WithAlpha(tokens.Accent, _dragging ? 0.22f : 0.14f);
            ArcSpecialAiParts.DrawCircle(dc, thumbX, trackCy, haloR, halo);
        }

        if (Comparison)
        {
            ArcSpecialAiParts.DrawCircle(dc, thumbX, trackCy + 1f, thumbR + 1.5f, ArcSpecialAiParts.WithAlpha(Color.Black, .055f));
            ArcSpecialAiParts.DrawCircle(dc, thumbX, trackCy, thumbR + 1f, tokens.Border);
            ArcSpecialAiParts.DrawCircle(dc, thumbX, trackCy, thumbR, tokens.ControlThumb);
            return;
        }
        // Crisp thumb disc with accent border
        ArcSpecialAiParts.DrawCircle(dc, thumbX, trackCy, thumbR, tokens.Surface);
        ArcSpecialAiParts.StrokeCircle(dc, thumbX, trackCy, thumbR - 1f, accentFill, new Stroke(_dragging ? 2.4f : 2.0f));
    }
}

/// <summary>
/// Retained per-model row engine for <see cref="LlmCostCalculator"/>
/// (1:1 port of <c>LlmCostCalculatorRow</c> + <c>LlmCostCalculatorBar</c>):
/// drives critically damped 0.24s rank-Y spring, cost-bar fraction spring, hover/selection opacity,
/// provider mark or monogram, cache-savings ghost segment, and rolling monthly cost figure.
/// </summary>
internal sealed class LlmModelRowEngine
{
    internal bool Comparison { get; set; }
    private readonly LlmRollingFigureEngine _costFigure = new();

    private double _shownY;
    private double _targetY;
    private double _yVelocity;
    private bool _yPlaced;

    private double _shownFraction;
    private double _targetFraction;
    private double _fractionVelocity;
    private double _uncachedFraction;
    private bool _barPlaced;

    private double _hoverAlpha;
    private double _selectionAlpha;
    private bool _hovered;
    private bool _selected;
    private bool _compact;

    public LlmModelRowEngine(LlmModelPrice model)
    {
        Model = model;
    }

    public LlmModelPrice Model { get; }
    public int Rank { get; private set; } = -1;
    public double ShownY => _shownY;
    public double TargetY => _targetY;
    public double ShownFraction => _shownFraction;
    public double TargetFraction => _targetFraction;
    public bool IsSelected => _selected;
    public bool IsCompact => _compact;
    public LlmRollingFigureEngine CostFigure => _costFigure;

    public bool IsYAnimating => Math.Abs(_shownY - _targetY) > 0.05 || Math.Abs(_yVelocity) > 0.5;
    public bool IsBarAnimating => Math.Abs(_shownFraction - _targetFraction) > 0.0005 || Math.Abs(_fractionVelocity) > 0.005;

    public bool IsAnimating =>
        IsYAnimating
        || IsBarAnimating
        || _costFigure.IsRolling
        || Math.Abs(_hoverAlpha - (_hovered ? 1.0 : 0.0)) > 0.005
        || Math.Abs(_selectionAlpha - (_selected ? 1.0 : 0.0)) > 0.005;

    public void SetRank(int rank, double rowHeight, bool animate, ArcMotionLevel motionLevel)
    {
        Rank = rank;
        double y = rank * rowHeight;
        _targetY = y;
        if (!_yPlaced || !animate || motionLevel != ArcMotionLevel.Full)
        {
            _yPlaced = true;
            _shownY = y;
            _yVelocity = 0.0;
        }
    }

    public void JumpY(double y)
    {
        _yPlaced = true;
        _targetY = y;
        _shownY = y;
        _yVelocity = 0.0;
    }

    public void SetCost(LlmCostFigure figure, double fraction, double uncachedFraction, bool animate, ArcMotionLevel motionLevel)
    {
        fraction = double.IsFinite(fraction) ? Math.Clamp(fraction, 0.0, 1.0) : 0.0;
        uncachedFraction = double.IsFinite(uncachedFraction) ? Math.Clamp(uncachedFraction, fraction, 1.0) : fraction;
        _targetFraction = fraction;
        _uncachedFraction = uncachedFraction;

        if (!_barPlaced || !animate || motionLevel != ArcMotionLevel.Full)
        {
            _barPlaced = true;
            _shownFraction = fraction;
            _fractionVelocity = 0.0;
        }

        _costFigure.Show(figure, animate, motionLevel);
    }

    public void SetSelected(bool selected, bool animate, ArcMotionLevel motionLevel)
    {
        _selected = selected;
        if (!animate || motionLevel != ArcMotionLevel.Full)
        {
            _selectionAlpha = selected ? 1.0 : 0.0;
        }
    }

    public bool SetHovered(bool hovered, ArcMotionLevel motionLevel)
    {
        if (_hovered == hovered) return false;
        _hovered = hovered;
        if (motionLevel != ArcMotionLevel.Full)
        {
            _hoverAlpha = hovered ? 1.0 : 0.0;
        }
        return true;
    }

    public void SetCompact(bool compact) => _compact = compact;

    public void Snap()
    {
        _shownY = _targetY;
        _yVelocity = 0.0;
        _shownFraction = _targetFraction;
        _fractionVelocity = 0.0;
        _hoverAlpha = _hovered ? 1.0 : 0.0;
        _selectionAlpha = _selected ? 1.0 : 0.0;
        _costFigure.Snap();
    }

    public bool Step(double dt, ArcMotionLevel motionLevel, out bool yMoved)
    {
        yMoved = false;
        if (motionLevel != ArcMotionLevel.Full)
        {
            bool wasAnim = IsAnimating;
            if (wasAnim)
            {
                yMoved = Math.Abs(_shownY - _targetY) > 0.01;
                Snap();
            }
            return wasAnim;
        }

        bool dirty = false;
        if (IsYAnimating)
        {
            double prevY = _shownY;
            LlmCostCalculatorTokens.StepCriticallyDamped(
                ref _shownY, ref _yVelocity, _targetY, dt,
                LlmCostCalculatorTokens.RankSpringOmega, posEps: 0.05, velEps: 0.5);
            yMoved = Math.Abs(_shownY - prevY) > 0.01;
            dirty = true;
        }

        if (IsBarAnimating)
        {
            LlmCostCalculatorTokens.StepCriticallyDamped(
                ref _shownFraction, ref _fractionVelocity, _targetFraction, dt);
            dirty = true;
        }

        if (_costFigure.Step(dt, motionLevel))
        {
            dirty = true;
        }

        if (LlmCostCalculatorTokens.StepTowards(ref _hoverAlpha, _hovered ? 1.0 : 0.0, dt, LlmCostCalculatorTokens.HoverFadeSeconds))
        {
            dirty = true;
        }

        if (LlmCostCalculatorTokens.StepTowards(ref _selectionAlpha, _selected ? 1.0 : 0.0, dt, LlmCostCalculatorTokens.HoverFadeSeconds))
        {
            dirty = true;
        }

        return dirty;
    }

    public void Paint(DrawingContext dc, TextEngine engine, Size size, ArcDesignTokens tokens)
    {
        float w = size.Width;
        float h = size.Height;
        if (w <= 4f || h <= 4f) return;

        float radius = Comparison ? 14f : LlmCostCalculatorTokens.RowCornerRadius;

        // 1. Hover background
        if (_hoverAlpha > 0.01)
        {
            dc.FillRoundRect(new RoundRect(new Rect(0f, 0f, w, h), radius), LlmCostCalculatorTokens.ResolveRowHoverFill(tokens, (float)_hoverAlpha));
        }

        // 2. Selection background + left accent bar
        if (_selectionAlpha > 0.01)
        {
            float sa = (float)_selectionAlpha;
            dc.FillRoundRect(
                new RoundRect(new Rect(0f, 0f, w, h), radius),
                Comparison ? ArcSpecialAiParts.WithAlpha(tokens.Accent, .075f * sa) : ArcSpecialAiParts.WithAlpha(tokens.AccentSubtle, tokens.AccentSubtle.A * sa));

            float accentBarW = LlmCostCalculatorTokens.AccentBarWidth;
            float insetY = LlmCostCalculatorTokens.AccentBarInsetY;
            float barH = MathF.Max(8f, h - insetY * 2f);
            if (!Comparison) dc.FillRoundRect(
                new RoundRect(new Rect(0f, insetY, accentBarW, barH), accentBarW * 0.5f),
                ArcSpecialAiParts.WithAlpha(tokens.Accent, tokens.Accent.A * sa));
        }

        float padX = Comparison ? 8f : LlmCostCalculatorTokens.RowPadX;
        float gap = Comparison ? (_compact ? 8f : 12f) : LlmCostCalculatorTokens.RowGap;
        float markSize = LlmCostCalculatorTokens.MarkSize;
        float costColW = Comparison ? (_compact ? 62f : 88f) : LlmCostCalculatorTokens.CostWidth;
        float contentLeft = padX;
        float contentRight = w - padX;
        float topLineCy = _compact ? 20f : h * 0.5f;

        // 3. Mark (16x16 SVG or rounded monogram square)
        float markY = topLineCy - markSize * 0.5f;
        PaintMark(dc, engine, new Rect(contentLeft, markY, markSize, markSize), tokens);

        float afterMarkX = contentLeft + markSize + gap;
        float costRightX = contentRight;
        float costLeftX = MathF.Max(afterMarkX + 20f, costRightX - costColW);

        // 4. Name & provider
        float nameAreaRight = _compact
            ? costLeftX - gap
            : Comparison ? afterMarkX + MathF.Min(160f, w * .32f)
            : afterMarkX + MathF.Max(90f, (costLeftX - afterMarkX - gap * 2f) * 0.44f);
        float nameAreaW = MathF.Max(30f, nameAreaRight - afterMarkX);

        Color nameColor = Comparison ? tokens.Foreground : LlmCostCalculatorTokens.LerpColor(tokens.TextSecondary, tokens.Foreground, (float)_selectionAlpha);
        var nameStyle = new TextStyle
        {
            FontFamilies = LlmCostCalculatorTokens.UiFonts,
            FontSize = LlmCostCalculatorTokens.NameFontSize,
            FontWeight = FontWeight.Medium,
            Color = Color.Black,
        };
        var nameLayout = engine.CreateLayout(
            Model.Name,
            new ParagraphStyle { TextStyle = nameStyle, MaxLines = 1, Ellipsis = "…" },
            nameAreaW);
        nameLayout.Paint(dc, new Point(afterMarkX, topLineCy - nameLayout.Height * 0.5f), new Paint(nameColor));

        if (!Comparison && !string.IsNullOrEmpty(Model.Provider))
        {
            float provX = afterMarkX + nameLayout.Width + 6f;
            float provAvail = nameAreaRight - provX;
            if (provAvail > 24f)
            {
                var provStyle = new TextStyle
                {
                    FontFamilies = LlmCostCalculatorTokens.UiFonts,
                    FontSize = LlmCostCalculatorTokens.ProviderFontSize,
                    FontWeight = FontWeight.Normal,
                    Color = Color.Black,
                };
                var provLayout = engine.CreateLayout(
                    Model.Provider,
                    new ParagraphStyle { TextStyle = provStyle, MaxLines = 1, Ellipsis = "…" },
                    provAvail);
                provLayout.Paint(dc, new Point(provX, topLineCy - provLayout.Height * 0.5f), new Paint(tokens.TextMuted));
            }
        }

        // 5. Rolling monthly cost figure (right-aligned in fixed 84px column)
        var weight = Comparison ? FontWeight.Normal : FontWeight.Medium;
        float costLineH = _costFigure.LineHeight(engine, LlmCostCalculatorTokens.CostFontSize, weight);
        _costFigure.Paint(
            dc,
            engine,
            costRightX,
            topLineCy - costLineH * 0.5f,
            LlmCostCalculatorTokens.CostFontSize,
            weight,
            Comparison && !_selected ? tokens.TextSecondary : tokens.Foreground,
            tokens.TextMuted,
            rightAligned: true);

        // 6. Relative cost bar (wide: inline between name & cost; compact: full width on second line)
        float barLeft = _compact ? afterMarkX : nameAreaRight + gap;
        float barRight = _compact ? contentRight : costLeftX - gap;
        float barW = barRight - barLeft;
        if (barW > 8f)
        {
            float barH = LlmCostCalculatorTokens.BarHeight;
            float barY = _compact ? h - (Comparison ? 15f : 16f) : topLineCy - barH * 0.5f;
            float barRadius = barH * 0.5f;

            // Quiet track
            dc.FillRoundRect(new RoundRect(new Rect(barLeft, barY, barW, barH), barRadius), tokens.SurfaceMuted);

            // Optional subtle cache-savings ghost segment (shows uncached spend reduced by prompt caching)
            if (!Comparison && _uncachedFraction > _shownFraction + 0.015)
            {
                float ghostW = MathF.Min(barW, MathF.Max(barH, barW * (float)_uncachedFraction));
                dc.FillRoundRect(
                    new RoundRect(new Rect(barLeft, barY, ghostW, barH), barRadius),
                    LlmCostCalculatorTokens.ResolveSavingsGhostFill(tokens, _selected));
            }

            // Active spring-smoothed spend bar (minimum dot when > 0, 1:1 TKCode.Arc)
            if (_shownFraction > 0.0)
            {
                float fillW = MathF.Min(barW, MathF.Max(barH, barW * (float)_shownFraction));
                Color barFill = LlmCostCalculatorTokens.LerpColor(tokens.BorderStrong, tokens.Accent, (float)_selectionAlpha);
                dc.FillRoundRect(new RoundRect(new Rect(barLeft, barY, fillW, barH), barRadius), barFill);
            }
        }
    }

    private void PaintMark(DrawingContext dc, TextEngine engine, Rect rect, ArcDesignTokens tokens)
    {
        if (Model.Mark is { } svg)
        {
            Color tint = Model.MarkColor ?? LlmCostCalculatorTokens.LerpColor(tokens.TextSecondary, tokens.Accent, (float)_selectionAlpha);
            svg.Draw(dc, rect, new SvgRenderOptions { CurrentColor = tint });
            return;
        }

        // Provider monogram in tinted 4px rounded square
        dc.FillRoundRect(new RoundRect(rect, LlmCostCalculatorTokens.MonogramRadius), tokens.SurfaceMuted);
        string src = Model.Provider.Length > 0 ? Model.Provider : Model.Name;
        string letter = src.Length > 0 ? char.ToUpperInvariant(src[0]).ToString() : "?";
        var style = new TextStyle
        {
            FontFamilies = LlmCostCalculatorTokens.UiFonts,
            FontSize = LlmCostCalculatorTokens.MonogramFontSize,
            FontWeight = FontWeight.Medium,
            Color = Color.Black,
        };
        var layout = engine.CreateLayout(letter, new ParagraphStyle { TextStyle = style, MaxLines = 1 }, float.PositiveInfinity);
        float lx = rect.X + (rect.Width - layout.Width) * 0.5f;
        float ly = rect.Y + (rect.Height - layout.Height) * 0.5f;
        layout.Paint(dc, new Point(lx, ly), new Paint(tokens.TextSecondary));
    }
}

/// <summary>
/// Retained loading skeleton engine (1:1 port of <c>TKCode.Arc.LlmCostCalculatorSkeleton</c>):
/// draws placeholder rows with the exact list geometry and breathes smoothly in Full motion.
/// </summary>
internal sealed class LlmSkeletonEngine
{
    private double _phase;
    private float _alpha = 1f;
    private bool _pulsing;

    public float Alpha => _alpha;
    public bool IsPulsing => _pulsing;

    public void SetPulsing(bool pulsing, ArcMotionLevel motionLevel)
    {
        _pulsing = pulsing && motionLevel == ArcMotionLevel.Full;
        if (!_pulsing)
        {
            _alpha = 1f;
        }
    }

    public bool Step(double dt, ArcMotionLevel motionLevel)
    {
        if (!_pulsing || motionLevel != ArcMotionLevel.Full)
        {
            if (MathF.Abs(_alpha - 1f) > 0.001f)
            {
                _alpha = 1f;
                return true;
            }
            return false;
        }
        _phase = (_phase + dt) % LlmCostCalculatorTokens.PulsePeriodSeconds;
        _alpha = LlmCostCalculatorTokens.SkeletonPulseOpacity(_phase);
        return true;
    }

    public void Paint(DrawingContext dc, Size size, int rowCount, float rowHeight, bool compact, ArcDesignTokens tokens)
    {
        float w = size.Width;
        if (w <= 4f || rowCount <= 0) return;

        Color fill = ArcSpecialAiParts.WithAlpha(tokens.SurfaceMuted, tokens.SurfaceMuted.A * _alpha);
        float padX = LlmCostCalculatorTokens.RowPadX;
        float costW = LlmCostCalculatorTokens.CostWidth;

        for (int i = 0; i < rowCount; i++)
        {
            float top = i * rowHeight;
            float left = padX;
            float right = w - padX;
            float mid = top + (compact ? 20f : rowHeight * 0.5f);

            // Mark placeholder (16x16, radius 4)
            dc.FillRoundRect(new RoundRect(new Rect(left, mid - 8f, 16f, 16f), 4f), fill);

            // Name placeholder
            float textLeft = left + 26f;
            float nameW = MathF.Max(20f, MathF.Min(140f, (right - textLeft) * 0.32f) - (i % 3) * 14f);
            dc.FillRoundRect(new RoundRect(new Rect(textLeft, mid - 5f, nameW, 10f), 5f), fill);

            // Cost placeholder
            float costLeft = right - costW * 0.7f;
            dc.FillRoundRect(new RoundRect(new Rect(costLeft, mid - 5f, right - costLeft, 10f), 5f), fill);

            // Bar placeholder
            float barLeft = compact ? textLeft : textLeft + MathF.Max(0f, (right - costW - textLeft) * 0.4f);
            float barRight = compact ? right : right - costW - 10f;
            float barY = compact ? top + rowHeight - 18f : mid - 3f;
            if (barRight > barLeft + 4f)
            {
                dc.FillRoundRect(new RoundRect(new Rect(barLeft, barY, barRight - barLeft, 6f), 3f), fill);
            }
        }
    }
}

/// <summary>
/// Retained headline total + selected model crossfade + cache savings pill engine.
/// </summary>
internal sealed class LlmHeaderTotalEngine
{
    internal bool Comparison { get; set; }
    private readonly LlmRollingFigureEngine _total = new();
    private readonly LlmTextCrossfadeEngine _selectedName = new();
    private string _unit = "/mo";
    private string _savingsText = string.Empty;

    public LlmRollingFigureEngine TotalFigure => _total;
    public string ShownName => _selectedName.CurrentText;
    public bool IsAnimating => _total.IsRolling || _selectedName.IsAnimating;

    public void Update(
        LlmCostFigure? totalFigure,
        string unit,
        string selectedName,
        string savingsText,
        bool animate,
        ArcMotionLevel motionLevel)
    {
        _unit = unit;
        _savingsText = savingsText;
        _total.Show(totalFigure, animate, motionLevel);
        _selectedName.SetText(selectedName, animate, motionLevel);
    }

    public void Snap()
    {
        _total.Snap();
        _selectedName.Snap();
    }

    public bool Step(double dt, ArcMotionLevel motionLevel)
    {
        bool dirty = _total.Step(dt, motionLevel);
        dirty |= _selectedName.Step(dt, motionLevel);
        return dirty;
    }

    public Size Measure(TextEngine engine, float availableWidth, bool compact)
    {
        float totalH = _total.LineHeight(engine, LlmCostCalculatorTokens.TotalFontSize, FontWeight.Medium);
        float subH = 18f;
        float savingsH = _savingsText.Length > 0 ? 18f : 0f;
        float h = totalH + 2f + subH + (savingsH > 0f ? 2f + savingsH : 0f);
        float w = float.IsFinite(availableWidth) ? MathF.Min(availableWidth, compact ? availableWidth : 260f) : 220f;
        return new Size(MathF.Max(140f, w), Comparison ? 42f : h);
    }

    public void Paint(DrawingContext dc, TextEngine engine, Size size, bool compact, ArcDesignTokens tokens)
    {
        float w = size.Width;
        if (w <= 4f) return;

        bool rightAlign = !compact;
        float totalFont = Comparison ? 20f : LlmCostCalculatorTokens.TotalFontSize;
        var weight = Comparison ? FontWeight.Normal : FontWeight.Medium;
        float totalH = _total.LineHeight(engine, totalFont, weight);

        // Unit text ("/mo")
        var unitStyle = new TextStyle
        {
            FontFamilies = LlmCostCalculatorTokens.UiFonts,
            FontSize = LlmCostCalculatorTokens.TotalUnitFontSize,
            FontWeight = FontWeight.Normal,
            Color = Color.Black,
        };
        var unitLayout = engine.CreateLayout(_unit, new ParagraphStyle { TextStyle = unitStyle, MaxLines = 1 }, float.PositiveInfinity);

        float unitW = !Comparison && _total.Target.HasValue ? unitLayout.Width + 4f : 0f;
        float figureAnchorX = rightAlign ? w - unitW : 0f;

        if (!Comparison || _total.Target.HasValue) _total.Paint(
            dc,
            engine,
            figureAnchorX,
            0f,
            totalFont,
            weight,
            tokens.Foreground,
            tokens.TextMuted,
            rightAligned: rightAlign);

        if (!Comparison && _total.Target.HasValue)
        {
            float figW = _total.MeasureWidth(engine, totalFont, FontWeight.Medium);
            float unitX = rightAlign ? w - unitLayout.Width : figW + 4f;
            float unitY = MathF.Max(0f, totalH - unitLayout.Height - 5f);
            unitLayout.Paint(dc, new Point(unitX, unitY), new Paint(tokens.TextMuted));
        }

        // Crossfading selected model name subtitle
        float subY = Comparison ? 24f : totalH + 2f;
        _selectedName.Paint(
            dc,
            engine,
            0f,
            subY,
            w,
            Comparison ? 12f : LlmCostCalculatorTokens.DescriptionFontSize,
            FontWeight.Normal,
            tokens.TextSecondary,
            rightAligned: rightAlign);

        // Optional cache savings callout
        if (_savingsText.Length > 0 && _total.Target.HasValue)
        {
            var savStyle = new TextStyle
            {
                FontFamilies = LlmCostCalculatorTokens.UiFonts,
                FontSize = 11.5f,
                FontWeight = FontWeight.Medium,
                Color = Color.Black,
            };
            var savLayout = engine.CreateLayout(_savingsText, new ParagraphStyle { TextStyle = savStyle, MaxLines = 1, Ellipsis = "…" }, w);
            float savX = rightAlign ? MathF.Max(0f, w - savLayout.Width) : 0f;
            savLayout.Paint(dc, new Point(savX, subY + 19f), new Paint(tokens.Success));
        }
    }
}

/// <summary>
/// Retained footer breakdown engine: 4 equal columns (2×2 when compact) with rolling odometer figures
/// for Input, Cached, Output, Per request, plus crossfading selected model price line.
/// </summary>
internal sealed class LlmBreakdownEngine
{
    internal bool Comparison { get; set; }
    private readonly LlmRollingFigureEngine _input = new();
    private readonly LlmRollingFigureEngine _cached = new();
    private readonly LlmRollingFigureEngine _output = new();
    private readonly LlmRollingFigureEngine _perRequest = new();
    private readonly LlmTextCrossfadeEngine _priceLine = new();

    private string _inputLabel = "Input";
    private string _cachedLabel = "Cached";
    private string _outputLabel = "Output";
    private string _perRequestLabel = "Per request";

    public LlmRollingFigureEngine InputFigure => _input;
    public LlmRollingFigureEngine CachedFigure => _cached;
    public LlmRollingFigureEngine OutputFigure => _output;
    public LlmRollingFigureEngine PerRequestFigure => _perRequest;
    public string ShownPriceLine => _priceLine.CurrentText;

    public bool IsAnimating =>
        _input.IsRolling || _cached.IsRolling || _output.IsRolling || _perRequest.IsRolling || _priceLine.IsAnimating;

    public void Update(
        LlmCost? cost,
        string priceLine,
        LlmCostCalculatorLabels labels,
        bool animate,
        ArcMotionLevel motionLevel)
    {
        _inputLabel = labels.Input;
        _cachedLabel = labels.Cached;
        _outputLabel = labels.Output;
        _perRequestLabel = labels.PerRequest;

        if (cost is { } c)
        {
            _input.Show(LlmCostCalculatorMath.Monthly(c.Input), animate, motionLevel);
            _cached.Show(LlmCostCalculatorMath.Monthly(c.Cached), animate, motionLevel);
            _output.Show(LlmCostCalculatorMath.Monthly(c.Output), animate, motionLevel);
            var perRequest = Comparison && c.PerRequest is >= .01 and < 1
                ? new LlmCostFigure(Math.Round(c.PerRequest, 3, MidpointRounding.AwayFromZero), 3, "")
                : LlmCostCalculatorMath.PerRequest(c.PerRequest);
            _perRequest.Show(perRequest, animate, motionLevel);
        }
        else
        {
            _input.Show(null, animate, motionLevel);
            _cached.Show(null, animate, motionLevel);
            _output.Show(null, animate, motionLevel);
            _perRequest.Show(null, animate, motionLevel);
        }

        _priceLine.SetText(priceLine, animate, motionLevel);
    }

    public void Snap()
    {
        _input.Snap();
        _cached.Snap();
        _output.Snap();
        _perRequest.Snap();
        _priceLine.Snap();
    }

    public bool Step(double dt, ArcMotionLevel motionLevel)
    {
        bool dirty = _input.Step(dt, motionLevel);
        dirty |= _cached.Step(dt, motionLevel);
        dirty |= _output.Step(dt, motionLevel);
        dirty |= _perRequest.Step(dt, motionLevel);
        dirty |= _priceLine.Step(dt, motionLevel);
        return dirty;
    }

    public Size Measure(float availableWidth, bool compact)
    {
        float w = float.IsFinite(availableWidth) ? availableWidth : 640f;
        float cellH = 40f;
        float gridH = compact ? cellH * 2f + LlmCostCalculatorTokens.FigureGap : cellH;
        float totalH = Comparison ? gridH + (compact ? (w < 380 ? 44f : 27f) : 30f)
            : gridH + 14f + LlmCostCalculatorTokens.FinePrintLineHeight;
        return new Size(w, totalH);
    }

    public void Paint(DrawingContext dc, TextEngine engine, Size size, bool compact, ArcDesignTokens tokens)
    {
        float w = size.Width;
        if (w <= 4f) return;

        int cols = compact ? 2 : 4;
        float gap = LlmCostCalculatorTokens.FigureGap;
        float cellW = MathF.Max(40f, (w - gap * (cols - 1)) / cols);
        float cellH = 40f;

        PaintCell(dc, engine, 0, cols, cellW, cellH, gap, _inputLabel, _input, tokens);
        PaintCell(dc, engine, 1, cols, cellW, cellH, gap, _cachedLabel, _cached, tokens);
        PaintCell(dc, engine, 2, cols, cellW, cellH, gap, _outputLabel, _output, tokens);
        PaintCell(dc, engine, 3, cols, cellW, cellH, gap, _perRequestLabel, _perRequest, tokens);

        float priceY = (compact ? cellH * 2f + gap : cellH) + 12f;
        _priceLine.Wrap = Comparison && compact;
        _priceLine.Paint(
            dc,
            engine,
            0f,
            priceY,
            w,
            LlmCostCalculatorTokens.FinePrintFontSize,
            FontWeight.Normal,
            tokens.TextSecondary,
            rightAligned: false);
    }

    private void PaintCell(
        DrawingContext dc,
        TextEngine engine,
        int index,
        int cols,
        float cellW,
        float cellH,
        float gap,
        string label,
        LlmRollingFigureEngine figure,
        ArcDesignTokens tokens)
    {
        int col = index % cols;
        int row = index / cols;
        float x = col * (cellW + gap);
        float y = row * (cellH + gap);

        var labelStyle = new TextStyle
        {
            FontFamilies = LlmCostCalculatorTokens.UiFonts,
            FontSize = LlmCostCalculatorTokens.FigureLabelFontSize,
            FontWeight = FontWeight.Normal,
            Color = Color.Black,
        };
        var labelLayout = engine.CreateLayout(label, new ParagraphStyle { TextStyle = labelStyle, MaxLines = 1, Ellipsis = "…" }, cellW);
        bool alignEnd = Comparison && index == 3;
        if (alignEnd) x += cellW;
        labelLayout.Paint(dc, new Point(alignEnd ? x - labelLayout.Width : x, y), new Paint(tokens.TextMuted));

        figure.Paint(
            dc,
            engine,
            x,
            y + 18f,
            Comparison ? 13f : LlmCostCalculatorTokens.FigureFontSize,
            Comparison ? FontWeight.Normal : FontWeight.Medium,
            tokens.Foreground,
            tokens.TextMuted,
            rightAligned: alignEnd);
    }
}
