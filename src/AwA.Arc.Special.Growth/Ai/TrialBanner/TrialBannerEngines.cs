using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using AwAUI.Svg;
using AwAUI.Text;

namespace AwA.Arc.Special.Ai;

/// <summary>Zero-allocation steady-state <see cref="DisplayList"/> cache for 24×24 TrialBanner glyphs.</summary>
internal sealed class TrialBannerGlyphCache
{
    private const int MaxEntries = 96;

    private readonly record struct CacheKey(SvgDocument Doc, uint ColorKey, int SizeTenths);

    private readonly Dictionary<CacheKey, DisplayList> _cache = new(24);

    public static readonly string[] UiFonts =
    [
        "Geist",
        "Inter",
        "-apple-system",
        "BlinkMacSystemFont",
        "Segoe UI",
        "sans-serif",
    ];

    public void Draw(DrawingContext dc, SvgDocument doc, Rect target, Color color)
    {
        if (color.A <= 0.002f || target.Width <= 0.5f || target.Height <= 0.5f)
        {
            return;
        }
        uint colorKey = TrialBannerToken.PackRgba(color);
        int sizeTenths = (int)MathF.Round(target.Width * 10f);
        var key = new CacheKey(doc, colorKey, sizeTenths);
        if (!_cache.TryGetValue(key, out var list))
        {
            if (_cache.Count >= MaxEntries)
            {
                _cache.Clear();
            }
            list = doc.ToDisplayList(
                new Rect(0f, 0f, target.Width, target.Height),
                new SvgRenderOptions { CurrentColor = color, ClipToViewport = false });
            _cache[key] = list;
        }
        dc.Save();
        dc.Translate(target.X, target.Y);
        dc.DrawDisplayList(list);
        dc.Restore();
    }

    public void Clear() => _cache.Clear();
}

/// <summary>
/// 1:1 <c>ArcContentSwap</c> state machine: outgoing fades out in 100 ms, incoming fades in over 160 ms rising 2 px.
/// Reduced motion and Off swap immediately with zero animation ticks.
/// </summary>
internal sealed class TrialBannerSwapSlot<T>
{
    private T _current;
    private T? _outgoing;
    private bool _hasOutgoing;
    private double _elapsed;
    private bool _animating;

    public TrialBannerSwapSlot(T initial)
    {
        _current = initial;
    }

    public T Current => _current;
    public T? Outgoing => _outgoing;
    public bool HasOutgoing => _hasOutgoing;
    public bool IsAnimating => _animating;

    public float OutOpacity
    {
        get
        {
            if (!_animating || !_hasOutgoing) return 0f;
            double p = Math.Clamp(_elapsed / TrialBannerToken.FadeOutSeconds, 0.0, 1.0);
            return (float)(1.0 - TrialBannerToken.StandardEase(p));
        }
    }

    public float InOpacity
    {
        get
        {
            if (!_animating) return 1f;
            double p = Math.Clamp(_elapsed / TrialBannerToken.FadeInSeconds, 0.0, 1.0);
            return (float)TrialBannerToken.StandardEase(p);
        }
    }

    public float InRiseY
    {
        get
        {
            if (!_animating) return 0f;
            double p = Math.Clamp(_elapsed / TrialBannerToken.FadeInSeconds, 0.0, 1.0);
            return (float)(TrialBannerToken.CopySwapRisePx * (1.0 - TrialBannerToken.StandardEase(p)));
        }
    }

    public bool Set(T next, bool animate, ArcMotionLevel motion)
    {
        if (EqualityComparer<T>.Default.Equals(_current, next))
        {
            return false;
        }
        if (animate && motion == ArcMotionLevel.Full)
        {
            _outgoing = _current;
            _hasOutgoing = true;
            _current = next;
            _elapsed = 0.0;
            _animating = true;
        }
        else
        {
            _current = next;
            _outgoing = default;
            _hasOutgoing = false;
            _elapsed = 0.0;
            _animating = false;
        }
        return true;
    }

    public bool Step(double dt, ArcMotionLevel motion)
    {
        if (!_animating) return false;
        if (motion != ArcMotionLevel.Full)
        {
            _outgoing = default;
            _hasOutgoing = false;
            _animating = false;
            return true;
        }
        _elapsed += Math.Max(0.0, dt);
        if (_elapsed >= TrialBannerToken.FadeInSeconds)
        {
            _outgoing = default;
            _hasOutgoing = false;
            _animating = false;
        }
        return true;
    }

    public void Reset(T value)
    {
        _current = value;
        _outgoing = default;
        _hasOutgoing = false;
        _elapsed = 0.0;
        _animating = false;
    }
}

/// <summary>Center mark shown inside a countdown ring.</summary>
internal readonly record struct TrialRingMark(
    string Key,
    string? Text,
    SvgDocument? Glyph,
    TrialStatus Tone);

/// <summary>
/// Retained <see cref="AwAUI.UI.DrawingSurface"/> engine for the trial countdown ring (Banner 32 px, Card 44 px, Pill 18 px):
/// 0.24 s bounce-free critically damped arc spring, 150 ms tone color transition, subtle decaying warning pulse,
/// and 100/160 ms crossfading center mark (days, lock, check, or en-dash).
/// </summary>
internal sealed class TrialBannerRingEngine
{
    private readonly float _size;
    private readonly float _thickness;
    private readonly float _daysFontSize;
    private readonly float _glyphSize;
    private readonly bool _showCenterText;

    private double _fill;
    private double _fillVel;
    private double _targetFill;

    private TrialStatus _status = TrialStatus.Active;
    private TrialStatus _prevStatus = TrialStatus.Active;
    private double _colorProgress = 1.0;

    private double _warningPulse;
    private readonly TrialBannerSwapSlot<TrialRingMark> _markSlot;
    private int _paintCount;

    public TrialBannerRingEngine(
        float size,
        float thickness,
        float daysFontSize,
        float glyphSize,
        bool showCenterText)
    {
        _size = size;
        _thickness = thickness;
        _daysFontSize = daysFontSize;
        _glyphSize = glyphSize;
        _showCenterText = showCenterText;
        _markSlot = new TrialBannerSwapSlot<TrialRingMark>(new TrialRingMark(string.Empty, null, null, TrialStatus.Active));
    }

    internal SvgDocument? ExpiredGlyph { get; set; }
    public double CurrentFill => _fill;
    public double TargetFill => _targetFill;
    public int PaintCount => _paintCount;

    public bool IsAnimating =>
        Math.Abs(_fill - _targetFill) > 0.0008
        || Math.Abs(_fillVel) > 0.004
        || _colorProgress < 1.0
        || _warningPulse > 0.005
        || _markSlot.IsAnimating;

    public void Sync(
        double targetFill,
        TrialStatus status,
        int days,
        bool empty,
        bool animate,
        ArcMotionLevel motion)
    {
        targetFill = Math.Clamp(targetFill, 0.0, 1.0);
        _targetFill = targetFill;

        bool full = animate && motion == ArcMotionLevel.Full;
        if (!full)
        {
            _fill = targetFill;
            _fillVel = 0.0;
        }

        if (_status != status)
        {
            _prevStatus = _status;
            _status = status;
            _colorProgress = full ? 0.0 : 1.0;
            if (full && status == TrialStatus.Warning && !empty)
            {
                _warningPulse = 1.0;
            }
            else if (status != TrialStatus.Warning)
            {
                _warningPulse = 0.0;
            }
        }

        var mark = BuildMark(status, days, empty);
        _markSlot.Set(mark, animate, motion);
    }

    public bool Step(double dt, ArcMotionLevel motion)
    {
        if (!IsAnimating) return false;
        bool changed = false;

        if (motion != ArcMotionLevel.Full)
        {
            _fill = _targetFill;
            _fillVel = 0.0;
            _colorProgress = 1.0;
            _warningPulse = 0.0;
            _markSlot.Step(dt, motion);
            return true;
        }

        if (TrialBannerToken.StepCriticallyDamped(
            ref _fill,
            ref _fillVel,
            _targetFill,
            dt,
            TrialBannerToken.RingSpringOmega))
        {
            changed = true;
        }

        if (_colorProgress < 1.0)
        {
            _colorProgress = Math.Min(1.0, _colorProgress + dt / TrialBannerToken.FastTweenSeconds);
            changed = true;
        }

        if (_warningPulse > 0.0)
        {
            // Decaying 420 ms halo pulse when entering Warning; settles cleanly to 0 (zero idle timers)
            _warningPulse = Math.Max(0.0, _warningPulse - dt / 0.42);
            changed = true;
        }

        if (_markSlot.Step(dt, motion))
        {
            changed = true;
        }

        return changed;
    }

    public void Paint(
        DrawingContext dc,
        TextEngine? textEngine,
        Size bounds,
        ArcDesignTokens tokens,
        TrialBannerGlyphCache glyphs)
    {
        _paintCount++;
        float w = bounds.Width > 1f ? bounds.Width : _size;
        float h = bounds.Height > 1f ? bounds.Height : _size;
        float cx = w * 0.5f;
        float cy = h * 0.5f;
        float radius = MathF.Max(2f, (MathF.Min(w, h) - _thickness) * 0.5f - 0.5f);

        Color prevColor = TrialBannerToken.RingColorFor(_prevStatus, tokens);
        Color targetColor = TrialBannerToken.RingColorFor(_status, tokens);
        float colorT = (float)TrialBannerToken.StandardEase(_colorProgress);
        Color ringColor = TrialBannerToken.LerpColor(prevColor, targetColor, colorT);

        // Decaying warning halo ring
        if (_warningPulse > 0.005)
        {
            float pulseAlpha = (float)(Math.Sin(_warningPulse * Math.PI) * 0.28);
            var haloColor = ArcSpecialAiParts.WithAlpha(tokens.Warning, pulseAlpha);
            ArcSpecialAiParts.StrokeCircle(dc, cx, cy, radius, haloColor, new Stroke(_thickness + 3.5f));
        }

        // Background track
        ArcSpecialAiParts.StrokeCircle(dc, cx, cy, radius, tokens.Border, new Stroke(_thickness));

        // Active arc starting at 12 o'clock (-PI/2) clockwise
        float clampedFill = Math.Clamp((float)_fill, 0f, 1f);
        if (clampedFill > 0.004f)
        {
            if (clampedFill >= 0.998f)
            {
                ArcSpecialAiParts.StrokeCircle(dc, cx, cy, radius, ringColor, new Stroke(_thickness));
            }
            else
            {
                var arc = new PathBuilder();
                arc.AddArc(new Point(cx, cy), radius, radius, -MathF.PI * 0.5f, MathF.PI * 2f * clampedFill);
                dc.StrokePath(arc.ToPath(), ringColor, new Stroke(_thickness, StrokeCap.Round, StrokeJoin.Round));
            }
        }

        // Center mark (outgoing + incoming crossfade)
        if (_markSlot.HasOutgoing && _markSlot.OutOpacity > 0.005f)
        {
            PaintMark(dc, textEngine, glyphs, _markSlot.Outgoing, cx, cy, _markSlot.OutOpacity, tokens);
        }
        if (_markSlot.InOpacity > 0.005f)
        {
            PaintMark(dc, textEngine, glyphs, _markSlot.Current, cx, cy + _markSlot.InRiseY, _markSlot.InOpacity, tokens);
        }
    }

    private void PaintMark(
        DrawingContext dc,
        TextEngine? textEngine,
        TrialBannerGlyphCache glyphs,
        TrialRingMark mark,
        float cx,
        float cy,
        float opacity,
        ArcDesignTokens tokens)
    {
        if (mark.Glyph is { } doc)
        {
            Color baseColor = mark.Tone == TrialStatus.Upgraded ? tokens.Success : tokens.TextSecondary;
            Color color = ArcSpecialAiParts.WithAlpha(baseColor, baseColor.A * opacity);
            float half = _glyphSize * 0.5f;
            glyphs.Draw(dc, doc, new Rect(cx - half, cy - half, _glyphSize, _glyphSize), color);
            return;
        }

        if (_showCenterText && !string.IsNullOrEmpty(mark.Text) && textEngine is not null)
        {
            Color color = ArcSpecialAiParts.WithAlpha(tokens.Foreground, tokens.Foreground.A * opacity);
            var style = new TextStyle
            {
                FontFamilies = TrialBannerGlyphCache.UiFonts,
                FontSize = _daysFontSize,
                FontWeight = FontWeight.Medium,
                Color = color,
            };
            var para = new ParagraphStyle
            {
                TextStyle = style,
                MaxLines = 1,
                WhiteSpace = WhiteSpace.NoWrap,
            };
            var layout = textEngine.CreateLayout(mark.Text, para, _size);
            float x = cx - layout.Width * 0.5f;
            float y = cy - layout.Height * 0.5f;
            layout.Paint(dc, new Point(x, y), new Paint(color));
        }
    }

    private TrialRingMark BuildMark(TrialStatus status, int days, bool empty)
    {
        if (empty)
        {
            return _showCenterText
                ? new TrialRingMark("empty", "\u2013", null, TrialStatus.Active)
                : new TrialRingMark("empty-pill", null, null, TrialStatus.Active);
        }
        if (status == TrialStatus.Expired)
        {
            return new TrialRingMark("lock", null, ExpiredGlyph ?? ArcIcons.Lock, TrialStatus.Expired);
        }
        if (status == TrialStatus.Upgraded)
        {
            return new TrialRingMark("check", null, ArcIcons.Check, TrialStatus.Upgraded);
        }
        if (!_showCenterText)
        {
            return new TrialRingMark("none", null, null, status);
        }
        string text = Math.Max(0, days).ToString(CultureInfo.InvariantCulture);
        return new TrialRingMark("d:" + text, text, null, status);
    }
}

/// <summary>
/// Retained two-line copy surface (Title 14/20 Medium + Detail 13/18 Secondary) with independent
/// 100 ms out / 160 ms in + 2 px rise crossfades (1:1 <c>ArcContentSwap</c>).
/// </summary>
internal sealed class TrialBannerCopyEngine
{
    private readonly TrialBannerSwapSlot<string> _titleSlot = new(string.Empty);
    private readonly TrialBannerSwapSlot<string> _detailSlot = new(string.Empty);
    private bool _compactWrap;
    private bool _detailIsError;
    private int _paintCount;

    internal bool SmallType { get; set; }
    internal bool DoubleTitle { get; set; }
    public string CurrentTitle => _titleSlot.Current;
    public string CurrentDetail => _detailSlot.Current;
    public bool IsAnimating => _titleSlot.IsAnimating || _detailSlot.IsAnimating;
    public int PaintCount => _paintCount;

    public void Sync(string title, string detail, bool compactWrap, bool detailIsError, bool animate, ArcMotionLevel motion)
    {
        _compactWrap = compactWrap;
        _detailIsError = detailIsError;
        _titleSlot.Set(title, animate, motion);
        _detailSlot.Set(detail, animate, motion);
    }

    public bool Step(double dt, ArcMotionLevel motion)
    {
        bool a = _titleSlot.Step(dt, motion);
        bool b = _detailSlot.Step(dt, motion);
        return a || b;
    }

    public void Paint(DrawingContext dc, TextEngine? textEngine, Size bounds, ArcDesignTokens tokens)
    {
        _paintCount++;
        if (textEngine is null || bounds.Width <= 1f || bounds.Height <= 1f)
        {
            return;
        }

        float maxW = MathF.Max(1f, bounds.Width);
        float titleH = (float)TrialBannerToken.TitleLineHeight * (DoubleTitle ? 2 : 1);
        float detailH = _compactWrap
            ? (float)TrialBannerToken.DetailCompactHeight
            : (float)TrialBannerToken.DetailLineHeight;
        bool hasDetail = !string.IsNullOrEmpty(_detailSlot.Current) || _detailSlot.HasOutgoing;
        float totalH = hasDetail ? titleH + detailH : titleH;
        float topY = SmallType ? 0f : MathF.Max(0f, (bounds.Height - totalH) * 0.5f);

        // Line 1: Title (14/20 Medium)
        if (_titleSlot.HasOutgoing && !string.IsNullOrEmpty(_titleSlot.Outgoing) && _titleSlot.OutOpacity > 0.005f)
        {
            PaintLine(dc, textEngine, _titleSlot.Outgoing, 0f, topY, maxW, titleH,
                SmallType ? 13f : (float)TrialBannerToken.TitleFontSize, FontWeight.Medium,
                ArcSpecialAiParts.WithAlpha(tokens.Foreground, tokens.Foreground.A * _titleSlot.OutOpacity),
                maxLines: 1);
        }
        if (!string.IsNullOrEmpty(_titleSlot.Current) && _titleSlot.InOpacity > 0.005f)
        {
            PaintLine(dc, textEngine, _titleSlot.Current, 0f, topY + _titleSlot.InRiseY, maxW, titleH,
                SmallType ? 13f : (float)TrialBannerToken.TitleFontSize, FontWeight.Medium,
                ArcSpecialAiParts.WithAlpha(tokens.Foreground, tokens.Foreground.A * _titleSlot.InOpacity),
                maxLines: 1);
        }

        // Line 2: Detail (13/18 Secondary or Danger on checkout error)
        float detailY = topY + titleH + (SmallType ? 1f : 0f);
        Color detailBase = _detailIsError ? tokens.Danger : tokens.TextSecondary;
        int detailMaxLines = _compactWrap ? 2 : 1;

        if (_detailSlot.HasOutgoing && !string.IsNullOrEmpty(_detailSlot.Outgoing) && _detailSlot.OutOpacity > 0.005f)
        {
            PaintLine(dc, textEngine, _detailSlot.Outgoing, 0f, detailY, maxW, detailH,
                SmallType ? 12f : (float)TrialBannerToken.DetailFontSize, FontWeight.Normal,
                ArcSpecialAiParts.WithAlpha(detailBase, detailBase.A * _detailSlot.OutOpacity),
                maxLines: detailMaxLines);
        }
        if (!string.IsNullOrEmpty(_detailSlot.Current) && _detailSlot.InOpacity > 0.005f)
        {
            PaintLine(dc, textEngine, _detailSlot.Current, 0f, detailY + _detailSlot.InRiseY, maxW, detailH,
                SmallType ? 12f : (float)TrialBannerToken.DetailFontSize, FontWeight.Normal,
                ArcSpecialAiParts.WithAlpha(detailBase, detailBase.A * _detailSlot.InOpacity),
                maxLines: detailMaxLines);
        }
    }

    internal static void PaintLine(
        DrawingContext dc,
        TextEngine textEngine,
        string text,
        float x,
        float y,
        float maxW,
        float boxH,
        float fontSize,
        FontWeight weight,
        Color color,
        int maxLines,
        bool centerHorizontally = false)
    {
        var style = new TextStyle
        {
            FontFamilies = TrialBannerGlyphCache.UiFonts,
            FontSize = fontSize,
            FontWeight = weight,
            Color = color,
        };
        var para = new ParagraphStyle
        {
            TextStyle = style,
            MaxLines = maxLines,
            WhiteSpace = maxLines == 1 ? WhiteSpace.NoWrap : WhiteSpace.Normal,
            Ellipsis = "\u2026",
        };
        var layout = textEngine.CreateLayout(text, para, maxW);
        float px = centerHorizontally ? x + MathF.Max(0f, (maxW - layout.Width) * 0.5f) : x;
        float py = maxLines == 1 ? y + (boxH - layout.Height) * 0.5f : y;
        layout.Paint(dc, new Point(px, py), new Paint(color));
    }
}

/// <summary>
/// Retained single-line swap surface used for Card lead, Card note, Pill label, and Primary CTA button
/// (with optional rotating 14 px checkout spinner).
/// </summary>
internal sealed class TrialBannerSingleLineEngine
{
    private readonly float _fontSize;
    private readonly FontWeight _weight;
    private readonly bool _center;
    private readonly bool _useMutedColor;
    private readonly TrialBannerSwapSlot<string> _textSlot = new(string.Empty);

    private bool _busy;
    private bool _isPrimaryFilled;
    private bool _isError;
    private double _spinnerAngle;
    private int _paintCount;

    public TrialBannerSingleLineEngine(float fontSize, FontWeight weight, bool center = false, bool useMutedColor = false)
    {
        _fontSize = fontSize;
        _weight = weight;
        _center = center;
        _useMutedColor = useMutedColor;
    }

    internal bool SpinnerOnly { get; set; }
    public string CurrentText => _textSlot.Current;
    public bool IsAnimating => _textSlot.IsAnimating || _busy;
    public int PaintCount => _paintCount;

    public void Sync(string text, bool animate, ArcMotionLevel motion, bool busy = false, bool isPrimaryFilled = false, bool isError = false)
    {
        _busy = busy;
        _isPrimaryFilled = isPrimaryFilled;
        _isError = isError;
        if (!busy)
        {
            _spinnerAngle = 0.0;
        }
        _textSlot.Set(text, animate, motion);
    }

    public bool Step(double dt, ArcMotionLevel motion)
    {
        bool changed = _textSlot.Step(dt, motion);
        if (_busy && motion == ArcMotionLevel.Full)
        {
            _spinnerAngle = (_spinnerAngle + dt * TrialBannerToken.SpinnerSpeedRadPerSec) % (Math.PI * 2.0);
            changed = true;
        }
        return changed;
    }

    public void Paint(DrawingContext dc, TextEngine? textEngine, Size bounds, ArcDesignTokens tokens)
    {
        _paintCount++;
        if (textEngine is null || bounds.Width <= 1f || bounds.Height <= 1f)
        {
            return;
        }

        Color baseColor = _isPrimaryFilled
            ? tokens.AccentForeground
            : _isError
                ? tokens.Danger
                : _useMutedColor
                    ? tokens.TextMuted
                    : tokens.Foreground;

        float textX = 0f;
        float textW = bounds.Width;

        if (_busy)
        {
            if (SpinnerOnly)
            {
                var spinner = new PathBuilder();
                spinner.AddArc(new Point(bounds.Width * .5f, bounds.Height * .5f), 7, 7,
                    (float)_spinnerAngle, MathF.PI * 1.52f);
                dc.StrokePath(spinner.ToPath(), baseColor, new Stroke(1.35f, StrokeCap.Round, StrokeJoin.Round));
                return;
            }
            // Draw 13 px rotating spinner to the left of the centered label
            var labelStyle = new TextStyle
            {
                FontFamilies = TrialBannerGlyphCache.UiFonts,
                FontSize = _fontSize,
                FontWeight = _weight,
                Color = baseColor,
            };
            var para = new ParagraphStyle
            {
                TextStyle = labelStyle,
                MaxLines = 1,
                WhiteSpace = WhiteSpace.NoWrap,
                Ellipsis = "\u2026",
            };
            var layout = textEngine.CreateLayout(_textSlot.Current, para, MathF.Max(1f, bounds.Width - 20f));
            const float spinnerDia = 13f;
            const float gap = 6f;
            float groupW = spinnerDia + gap + layout.Width;
            float startX = _center ? MathF.Max(0f, (bounds.Width - groupW) * 0.5f) : 0f;
            float cy = bounds.Height * 0.5f;
            float r = (spinnerDia - 2f) * 0.5f;
            var center = new Point(startX + spinnerDia * 0.5f, cy);

            ArcSpecialAiParts.StrokeCircle(dc, center.X, center.Y, r, ArcSpecialAiParts.WithAlpha(baseColor, 0.25f), new Stroke(1.8f));
            var arc = new PathBuilder();
            arc.AddArc(center, r, r, (float)_spinnerAngle, MathF.PI * 1.35f);
            dc.StrokePath(arc.ToPath(), baseColor, new Stroke(1.8f, StrokeCap.Round, StrokeJoin.Round));

            float ty = (bounds.Height - layout.Height) * 0.5f;
            layout.Paint(dc, new Point(startX + spinnerDia + gap, ty), new Paint(baseColor));
            return;
        }

        if (_textSlot.HasOutgoing && !string.IsNullOrEmpty(_textSlot.Outgoing) && _textSlot.OutOpacity > 0.005f)
        {
            TrialBannerCopyEngine.PaintLine(
                dc, textEngine, _textSlot.Outgoing, textX, 0f, textW, bounds.Height,
                _fontSize, _weight,
                ArcSpecialAiParts.WithAlpha(baseColor, baseColor.A * _textSlot.OutOpacity),
                maxLines: 1,
                centerHorizontally: _center);
        }
        if (!string.IsNullOrEmpty(_textSlot.Current) && _textSlot.InOpacity > 0.005f)
        {
            TrialBannerCopyEngine.PaintLine(
                dc, textEngine, _textSlot.Current, textX, _textSlot.InRiseY, textW, bounds.Height,
                _fontSize, _weight,
                ArcSpecialAiParts.WithAlpha(baseColor, baseColor.A * _textSlot.InOpacity),
                maxLines: 1,
                centerHorizontally: _center);
        }
    }
}

/// <summary>
/// Retained 14×14 feature row icon surface: draws feature icon (default Check), Lock when Expired,
/// and Success tint when Upgraded — 0 DOM rebuilds on status transition.
/// </summary>
internal sealed class TrialBannerFeatureIconEngine
{
    private readonly SvgDocument _normalIcon;
    private TrialStatus _status = TrialStatus.Active;

    public TrialBannerFeatureIconEngine(SvgDocument? icon)
    {
        _normalIcon = icon ?? ArcIcons.Check;
    }

    public void SetStatus(TrialStatus status) => _status = status;

    public void Paint(DrawingContext dc, Size bounds, ArcDesignTokens tokens, TrialBannerGlyphCache glyphs)
    {
        float size = MathF.Min(bounds.Width > 1f ? bounds.Width : (float)TrialBannerToken.FeatureIconSize,
            bounds.Height > 1f ? bounds.Height : (float)TrialBannerToken.FeatureIconSize);
        SvgDocument doc = _status == TrialStatus.Expired ? ArcIcons.Lock : _normalIcon;
        Color color = _status == TrialStatus.Upgraded ? tokens.Success : tokens.TextSecondary;
        float x = (bounds.Width - size) * 0.5f;
        float y = (bounds.Height - size) * 0.5f;
        glyphs.Draw(dc, doc, new Rect(x, y, size, size), color);
    }
}

/// <summary>
/// 1:1 port of <c>TKCode.Arc.TrialBannerStage</c> morph &amp; crossfade controller:
/// springs surface corner radius (0.33 s bounce-free settle), crossfades leaving face out (100 ms)
/// and entering face in (160 ms), and transitions surface background color (150 ms) between Surface and WarningSubtle.
/// </summary>
internal sealed class TrialBannerStageEngine
{
    private TrialBannerFace _active = TrialBannerFace.Card;
    private TrialBannerFace _leaving = TrialBannerFace.None;

    private double _radius = TrialBannerToken.CardRadius;
    private double _radiusVel;
    private double _targetRadius = TrialBannerToken.CardRadius;

    private double _morphElapsed;
    private bool _morphing;

    private TrialStatus _bgStatus = TrialStatus.Active;
    private TrialStatus _prevBgStatus = TrialStatus.Active;
    private double _bgColorProgress = 1.0;

    public TrialBannerFace ActiveFace => _active;
    public TrialBannerFace LeavingFace => _leaving;
    public double CurrentRadius => _radius;
    public bool IsMorphing => _morphing || Math.Abs(_radius - _targetRadius) > 0.05 || Math.Abs(_radiusVel) > 0.1;
    public bool IsAnimating => IsMorphing || _bgColorProgress < 1.0;

    public double ActiveOpacity
    {
        get
        {
            if (!_morphing) return 1.0;
            double p = Math.Clamp(_morphElapsed / TrialBannerToken.FadeInSeconds, 0.0, 1.0);
            return TrialBannerToken.StandardEase(p);
        }
    }

    public double LeavingOpacity
    {
        get
        {
            if (!_morphing || _leaving == TrialBannerFace.None) return 0.0;
            double p = Math.Clamp(_morphElapsed / TrialBannerToken.FadeOutSeconds, 0.0, 1.0);
            return 1.0 - TrialBannerToken.StandardEase(p);
        }
    }

    public Color CurrentSurfaceColor(ArcDesignTokens tokens)
    {
        Color from = TrialBannerToken.SurfaceColorFor(_prevBgStatus, tokens);
        Color to = TrialBannerToken.SurfaceColorFor(_bgStatus, tokens);
        return TrialBannerToken.LerpColor(from, to, (float)TrialBannerToken.StandardEase(_bgColorProgress));
    }

    public void Initialize(TrialBannerFace face, TrialStatus status)
    {
        _active = face;
        _leaving = TrialBannerFace.None;
        _radius = RadiusFor(face);
        _targetRadius = _radius;
        _radiusVel = 0.0;
        _morphing = false;
        _morphElapsed = 0.0;
        _bgStatus = status;
        _prevBgStatus = status;
        _bgColorProgress = 1.0;
    }

    public void Sync(TrialBannerFace nextFace, TrialStatus nextStatus, bool animate, ArcMotionLevel motion)
    {
        bool full = animate && motion == ArcMotionLevel.Full;

        if (_bgStatus != nextStatus)
        {
            _prevBgStatus = _bgStatus;
            _bgStatus = nextStatus;
            _bgColorProgress = full ? 0.0 : 1.0;
        }

        if (nextFace == _active)
        {
            return;
        }

        _targetRadius = RadiusFor(nextFace);
        if (full && _active != TrialBannerFace.None)
        {
            _leaving = _active;
            _active = nextFace;
            _morphElapsed = 0.0;
            _morphing = true;
        }
        else
        {
            _leaving = TrialBannerFace.None;
            _active = nextFace;
            _radius = _targetRadius;
            _radiusVel = 0.0;
            _morphing = false;
            _morphElapsed = 0.0;
        }
    }

    public bool Step(double dt, ArcMotionLevel motion)
    {
        if (!IsAnimating) return false;
        if (motion != ArcMotionLevel.Full)
        {
            _leaving = TrialBannerFace.None;
            _radius = _targetRadius;
            _radiusVel = 0.0;
            _morphing = false;
            _bgColorProgress = 1.0;
            return true;
        }

        bool changed = false;

        if (_morphing)
        {
            _morphElapsed += Math.Max(0.0, dt);
            if (_morphElapsed >= TrialBannerToken.FadeInSeconds)
            {
                _leaving = TrialBannerFace.None;
                _morphing = false;
            }
            changed = true;
        }

        if (TrialBannerToken.StepCriticallyDamped(
            ref _radius,
            ref _radiusVel,
            _targetRadius,
            dt,
            TrialBannerToken.StageMorphOmega,
            epsilonPos: 0.05,
            epsilonVel: 0.1))
        {
            changed = true;
        }

        if (_bgColorProgress < 1.0)
        {
            _bgColorProgress = Math.Min(1.0, _bgColorProgress + dt / TrialBannerToken.FastTweenSeconds);
            changed = true;
        }

        return changed;
    }

    private static double RadiusFor(TrialBannerFace face) => face switch
    {
        TrialBannerFace.Banner => TrialBannerToken.BannerRadius,
        TrialBannerFace.Card => TrialBannerToken.CardRadius,
        TrialBannerFace.Pill => TrialBannerToken.PillRadius,
        _ => TrialBannerToken.BannerRadius,
    };
}
