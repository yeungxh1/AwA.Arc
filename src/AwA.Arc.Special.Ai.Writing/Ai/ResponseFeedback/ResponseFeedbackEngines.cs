using System;
using System.Collections.Generic;
using System.Numerics;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Svg;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// Zero-allocation steady-state <see cref="DisplayList"/> cache for 24×24 outline &amp; filled feedback glyphs.
/// </summary>
internal sealed class ResponseFeedbackGlyphCache
{
    private const int MaxEntries = 96;
    private const string ThumbsUpPath =
        "M15 5.88 14 10h5.83a2 2 0 0 1 1.92 2.56l-2.33 8A2 2 0 0 1 17.5 22H4a2 2 0 0 1-2-2v-8a2 2 0 0 1 2-2h2.76a2 2 0 0 0 1.79-1.11L12 2a3.13 3.13 0 0 1 3 3.88Z M7 10v12";
    private const string ThumbsDownPath =
        "M9 18.12 10 14H4.17a2 2 0 0 1-1.92-2.56l2.33-8A2 2 0 0 1 6.5 2H20a2 2 0 0 1 2 2v8a2 2 0 0 1-2 2h-2.76a2 2 0 0 0-1.79 1.11L12 22a3.13 3.13 0 0 1-3-3.88Z M17 14V2";

    private static SvgDocument? s_thumbsUpFilled;
    private static SvgDocument? s_thumbsDownFilled;

    private readonly record struct CacheKey(SvgDocument Doc, uint ColorKey, int SizeTenths);
    private readonly Dictionary<CacheKey, DisplayList> _cache = new(24);

    public static SvgDocument ThumbsUpFilled => s_thumbsUpFilled ??= ParseFilledPath(ThumbsUpPath);
    public static SvgDocument ThumbsDownFilled => s_thumbsDownFilled ??= ParseFilledPath(ThumbsDownPath);

    public void Draw(DrawingContext dc, SvgDocument doc, Rect target, Color color)
    {
        if (color.A <= 0.002f || target.Width <= 0.5f || target.Height <= 0.5f)
        {
            return;
        }
        uint colorKey = ResponseFeedbackToken.PackRgba(color);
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

    private static SvgDocument ParseFilledPath(string d)
    {
        string svg =
            "<svg xmlns=\"http://www.w3.org/2000/svg\" viewBox=\"0 0 24 24\" fill=\"currentColor\" stroke=\"currentColor\" stroke-width=\"1.75\" stroke-linecap=\"round\" stroke-linejoin=\"round\"><path d=\""
            + d + "\"/></svg>";
        return SvgDocument.Parse(svg);
    }
}

/// <summary>
/// 1:1 port of <c>TKCode.Arc.FeedbackPress</c>: instant press to 0.94, snappy spring release back to 1.0.
/// Dropped under <see cref="ArcMotionLevel.Reduced"/> and <see cref="ArcMotionLevel.Off"/>.
/// </summary>
internal sealed class ResponseFeedbackPressSpring
{
    private double _scale = 1.0;
    private double _velocity;
    private double _target = 1.0;

    public double Scale => _scale;

    public bool IsAnimating =>
        Math.Abs(_scale - _target) > 0.001 || Math.Abs(_velocity) > 0.005;

    public void Press(ArcMotionLevel level)
    {
        if (level != ArcMotionLevel.Full)
        {
            return;
        }
        _scale = ResponseFeedbackToken.PressedScale;
        _target = ResponseFeedbackToken.PressedScale;
        _velocity = 0.0;
    }

    public void Release(ArcMotionLevel level)
    {
        _target = 1.0;
        if (level != ArcMotionLevel.Full)
        {
            _scale = 1.0;
            _velocity = 0.0;
        }
    }

    public void PulsePop(ArcMotionLevel level)
    {
        if (level != ArcMotionLevel.Full)
        {
            return;
        }
        _scale = 0.90;
        _target = 1.0;
        _velocity = 1.8;
    }

    public bool Step(double dt, ArcMotionLevel level)
    {
        if (!IsAnimating) return false;
        if (level != ArcMotionLevel.Full)
        {
            _scale = _target;
            _velocity = 0.0;
            return true;
        }
        return ResponseFeedbackToken.StepSnappySpring(ref _scale, ref _velocity, _target, dt);
    }

    public void Reset()
    {
        _scale = 1.0;
        _target = 1.0;
        _velocity = 0.0;
    }
}

/// <summary>
/// Retained 36×36 <see cref="DrawingSurface"/> engine for ThumbsUp / ThumbsDown toggle buttons.
/// Draws the outline always and fades the filled glyph on top over 160 ms via <see cref="FillAmount"/>
/// (1:1 port of <c>TKCode.Arc.FeedbackThumb</c> &amp; <c>FeedbackThumbGlyph</c>).
/// </summary>
internal sealed class ResponseFeedbackThumbEngine
{
    internal bool Accented { get; set; }
    private readonly SvgDocument _outlineDoc;
    private readonly SvgDocument _filledDoc;
    private readonly ResponseFeedbackPressSpring _press = new();

    private bool _checked;
    private bool _hovered;
    private bool _enabled = true;
    private double _fillAmount;
    private double _hoverAmount;

    public ResponseFeedbackThumbEngine(bool isUp)
    {
        _outlineDoc = isUp ? ArcIcons.ThumbsUp : ArcIcons.ThumbsDown;
        _filledDoc = isUp ? ResponseFeedbackGlyphCache.ThumbsUpFilled : ResponseFeedbackGlyphCache.ThumbsDownFilled;
    }

    public bool IsChecked => _checked;
    public double FillAmount => _fillAmount;
    public double PressScale => _press.Scale;
    public int PaintCount { get; private set; }

    public bool IsAnimating(ArcMotionLevel level)
    {
        if (_press.IsAnimating) return true;
        double targetFill = _checked ? 1.0 : 0.0;
        double targetHover = _hovered ? 1.0 : 0.0;
        if (level == ArcMotionLevel.Off) return false;
        if (Math.Abs(_fillAmount - targetFill) > 0.004) return true;
        if (level == ArcMotionLevel.Full && Math.Abs(_hoverAmount - targetHover) > 0.004) return true;
        return false;
    }

    public void SetChecked(bool isChecked, ArcMotionLevel level, bool pop = false)
    {
        bool changed = _checked != isChecked;
        _checked = isChecked;
        if (level == ArcMotionLevel.Off)
        {
            _fillAmount = isChecked ? 1.0 : 0.0;
            return;
        }
        if (changed && isChecked && pop)
        {
            _press.PulsePop(level);
        }
    }

    public void SetHovered(bool hovered, ArcMotionLevel level)
    {
        _hovered = hovered;
        if (level != ArcMotionLevel.Full)
        {
            _hoverAmount = hovered ? 1.0 : 0.0;
        }
    }

    public void SetEnabled(bool enabled) => _enabled = enabled;

    public void Press(ArcMotionLevel level)
    {
        if (_enabled) _press.Press(level);
    }

    public void Release(ArcMotionLevel level) => _press.Release(level);

    public bool Step(double dt, ArcMotionLevel level)
    {
        bool dirty = _press.Step(dt, level);

        double targetFill = _checked ? 1.0 : 0.0;
        if (level == ArcMotionLevel.Off)
        {
            if (_fillAmount != targetFill)
            {
                _fillAmount = targetFill;
                dirty = true;
            }
        }
        else if (Math.Abs(_fillAmount - targetFill) > 0.004)
        {
            double step = dt / ResponseFeedbackToken.ThumbFillDuration;
            _fillAmount = targetFill > _fillAmount
                ? Math.Min(1.0, _fillAmount + step)
                : Math.Max(0.0, _fillAmount - step);
            dirty = true;
        }
        else if (_fillAmount != targetFill)
        {
            _fillAmount = targetFill;
            dirty = true;
        }

        double targetHover = _hovered ? 1.0 : 0.0;
        if (level != ArcMotionLevel.Full)
        {
            if (_hoverAmount != targetHover)
            {
                _hoverAmount = targetHover;
                dirty = true;
            }
        }
        else if (Math.Abs(_hoverAmount - targetHover) > 0.004)
        {
            double step = dt / ResponseFeedbackToken.ThumbFillDuration;
            _hoverAmount = targetHover > _hoverAmount
                ? Math.Min(1.0, _hoverAmount + step)
                : Math.Max(0.0, _hoverAmount - step);
            dirty = true;
        }
        else if (_hoverAmount != targetHover)
        {
            _hoverAmount = targetHover;
            dirty = true;
        }

        return dirty;
    }

    public void Paint(DrawingContext dc, Rect bounds, ArcDesignTokens tokens, ResponseFeedbackGlyphCache glyphs)
    {
        PaintCount++;
        if (bounds.Width <= 1f || bounds.Height <= 1f) return;

        float cx = bounds.Width * 0.5f;
        float cy = bounds.Height * 0.5f;
        float scale = (float)_press.Scale;
        float alphaMul = _enabled ? 1f : 0.45f;

        dc.Save();
        if (MathF.Abs(scale - 1f) > 0.0005f)
        {
            dc.Transform(Matrix3x2.CreateScale(scale, scale, new Vector2(cx, cy)));
        }

        // Hover pill background
        float bgAlpha = (float)_hoverAmount;
        if (bgAlpha > 0.01f)
        {
            float r = MathF.Min(bounds.Width, bounds.Height) * 0.5f;
            dc.FillRoundRect(
                new RoundRect(new Rect(0f, 0f, bounds.Width, bounds.Height), r),
                ArcSpecialAiParts.WithAlpha(tokens.SurfaceMuted, bgAlpha * alphaMul));
        }

        // Foreground blends TextSecondary -> Foreground on hover or checked
        float fgBlend = MathF.Max((float)_hoverAmount, (float)_fillAmount);
        if (Accented && _fillAmount > .01)
            dc.FillRoundRect(new RoundRect(bounds, 12f), ArcSpecialAiParts.WithAlpha(tokens.Accent, .08f * (float)_fillAmount));
        Color ink = Accented && _checked ? tokens.Accent : tokens.Foreground;
        Color fg = LerpColor(tokens.TextSecondary, ink, fgBlend);
        fg = ArcSpecialAiParts.WithAlpha(fg, fg.A * alphaMul);

        float gSize = ResponseFeedbackToken.GlyphSize;
        var glyphRect = new Rect(cx - gSize * 0.5f, cy - gSize * 0.5f, gSize, gSize);

        glyphs.Draw(dc, _outlineDoc, glyphRect, fg);

        float fill = (float)Math.Clamp(_fillAmount, 0.0, 1.0);
        if (fill > 0.01f)
        {
            Color filledCol = ArcSpecialAiParts.WithAlpha(ink, fill * alphaMul);
            glyphs.Draw(dc, _filledDoc, glyphRect, filledCol);
        }

        dc.Restore();
    }

    private static Color LerpColor(Color a, Color b, float t)
    {
        float u = Math.Clamp(t, 0f, 1f);
        return new Color(
            a.R + (b.R - a.R) * u,
            a.G + (b.G - a.G) * u,
            a.B + (b.B - a.B) * u,
            a.A + (b.A - a.A) * u);
    }
}

/// <summary>
/// Retained 36×36 <see cref="DrawingSurface"/> engine for the Copy → Check spring-morph button.
/// Smoothly morphs the Copy icon into a Checkmark tinted with <c>Success</c> and holds for 1.6 s.
/// </summary>
internal sealed class ResponseFeedbackCopyEngine
{
    private readonly ResponseFeedbackPressSpring _press = new();

    private bool _copied;
    private bool _hovered;
    private double _holdElapsed;
    private double _morph;
    private double _morphVel;
    private double _hoverAmount;

    public bool IsCopied => _copied;
    public double MorphProgress => _morph;
    public double PressScale => _press.Scale;
    public int PaintCount { get; private set; }

    public bool IsAnimating(ArcMotionLevel level)
    {
        if (_copied) return true;
        if (_press.IsAnimating) return true;
        double target = _copied ? 1.0 : 0.0;
        if (level == ArcMotionLevel.Full)
        {
            if (Math.Abs(_morph - target) > 0.008 || Math.Abs(_morphVel) > 0.008) return true;
            double targetHover = _hovered ? 1.0 : 0.0;
            if (Math.Abs(_hoverAmount - targetHover) > 0.004) return true;
        }
        return false;
    }

    public void TriggerCopied(ArcMotionLevel level)
    {
        _copied = true;
        _holdElapsed = 0.0;
        if (level != ArcMotionLevel.Full)
        {
            _morph = 1.0;
            _morphVel = 0.0;
        }
        else
        {
            _press.PulsePop(level);
        }
    }

    public void SetHovered(bool hovered, ArcMotionLevel level)
    {
        _hovered = hovered;
        if (level != ArcMotionLevel.Full)
        {
            _hoverAmount = hovered ? 1.0 : 0.0;
        }
    }

    public void Press(ArcMotionLevel level) => _press.Press(level);
    public void Release(ArcMotionLevel level) => _press.Release(level);

    public void Reset()
    {
        _copied = false;
        _holdElapsed = 0.0;
        _morph = 0.0;
        _morphVel = 0.0;
        _press.Reset();
    }

    public bool Step(double dt, ArcMotionLevel level)
    {
        bool dirty = _press.Step(dt, level);

        if (_copied)
        {
            _holdElapsed += dt;
            if (_holdElapsed >= ResponseFeedbackToken.CopyHoldSeconds)
            {
                _copied = false;
                _holdElapsed = 0.0;
                dirty = true;
            }
        }

        double target = _copied ? 1.0 : 0.0;
        if (level != ArcMotionLevel.Full)
        {
            if (_morph != target)
            {
                _morph = target;
                _morphVel = 0.0;
                dirty = true;
            }
        }
        else if (ResponseFeedbackToken.StepCriticallyDamped(
            ref _morph, ref _morphVel, target, dt, ResponseFeedbackToken.CopyMorphOmega, 0.005, 0.005))
        {
            dirty = true;
        }

        double targetHover = _hovered ? 1.0 : 0.0;
        if (level != ArcMotionLevel.Full)
        {
            if (_hoverAmount != targetHover)
            {
                _hoverAmount = targetHover;
                dirty = true;
            }
        }
        else if (Math.Abs(_hoverAmount - targetHover) > 0.004)
        {
            double step = dt / ResponseFeedbackToken.ThumbFillDuration;
            _hoverAmount = targetHover > _hoverAmount
                ? Math.Min(1.0, _hoverAmount + step)
                : Math.Max(0.0, _hoverAmount - step);
            dirty = true;
        }
        else if (_hoverAmount != targetHover)
        {
            _hoverAmount = targetHover;
            dirty = true;
        }

        return dirty;
    }

    public void Paint(DrawingContext dc, Rect bounds, ArcDesignTokens tokens)
    {
        PaintCount++;
        if (bounds.Width <= 1f || bounds.Height <= 1f) return;

        float cx = bounds.Width * 0.5f;
        float cy = bounds.Height * 0.5f;
        float scale = (float)_press.Scale;

        dc.Save();
        if (MathF.Abs(scale - 1f) > 0.0005f)
        {
            dc.Transform(Matrix3x2.CreateScale(scale, scale, new Vector2(cx, cy)));
        }

        float bgAlpha = (float)_hoverAmount;
        if (bgAlpha > 0.01f)
        {
            float r = MathF.Min(bounds.Width, bounds.Height) * 0.5f;
            dc.FillRoundRect(
                new RoundRect(new Rect(0f, 0f, bounds.Width, bounds.Height), r),
                ArcSpecialAiParts.WithAlpha(tokens.SurfaceMuted, bgAlpha));
        }

        float m = (float)Math.Clamp(_morph, 0.0, 1.0);
        Color copyCol = bgAlpha > 0.5f ? tokens.Foreground : tokens.TextSecondary;
        Color checkCol = tokens.Success;

        // Copy icon morphs out
        float copyA = 1f - m;
        if (copyA > 0.02f)
        {
            float s = 0.72f + 0.28f * copyA;
            var stroke = new Stroke(1.45f);
            Color c = ArcSpecialAiParts.WithAlpha(copyCol, copyA);
            float rw = 7.4f * s;
            float rh = 8.0f * s;
            dc.StrokeRoundRect(new RoundRect(new Rect(cx - 1.5f * s, cy - 1.9f * s, rw, rh), 1.8f * s), c, stroke);
            dc.DrawLine(new Point(cx - 4.8f * s, cy + 2.4f * s), new Point(cx - 4.8f * s, cy - 5.0f * s), c, stroke);
            dc.DrawLine(new Point(cx - 4.8f * s, cy - 5.0f * s), new Point(cx + 2.0f * s, cy - 5.0f * s), c, stroke);
        }

        // Check icon morphs in
        if (m > 0.02f)
        {
            float s = 0.72f + 0.28f * m;
            var stroke = new Stroke(1.85f);
            Color c = ArcSpecialAiParts.WithAlpha(checkCol, m);
            dc.DrawLine(new Point(cx - 4.0f * s, cy + 0.3f * s), new Point(cx - 1.1f * s, cy + 3.2f * s), c, stroke);
            dc.DrawLine(new Point(cx - 1.1f * s, cy + 3.2f * s), new Point(cx + 4.4f * s, cy - 2.9f * s), c, stroke);
        }

        dc.Restore();
    }
}

/// <summary>
/// Retained 36×36 <see cref="DrawingSurface"/> engine for icon-only row actions (Regenerate, Share)
/// with 0.94 press scale, snappy spring release, and optional 360° spin impulse on regenerate.
/// </summary>
internal sealed class ResponseFeedbackRowIconEngine
{
    private readonly SvgDocument _doc;
    private readonly ResponseFeedbackPressSpring _press = new();

    private bool _hovered;
    private double _hoverAmount;
    private double _spinElapsed;
    private bool _spinning;

    public ResponseFeedbackRowIconEngine(SvgDocument doc)
    {
        _doc = doc;
    }

    public double PressScale => _press.Scale;
    public int PaintCount { get; private set; }

    public bool IsAnimating(ArcMotionLevel level)
    {
        if (_press.IsAnimating || _spinning) return true;
        if (level == ArcMotionLevel.Full)
        {
            double targetHover = _hovered ? 1.0 : 0.0;
            if (Math.Abs(_hoverAmount - targetHover) > 0.004) return true;
        }
        return false;
    }

    public void TriggerSpin(ArcMotionLevel level)
    {
        if (level != ArcMotionLevel.Full) return;
        _spinning = true;
        _spinElapsed = 0.0;
    }

    public void SetHovered(bool hovered, ArcMotionLevel level)
    {
        _hovered = hovered;
        if (level != ArcMotionLevel.Full)
        {
            _hoverAmount = hovered ? 1.0 : 0.0;
        }
    }

    public void Press(ArcMotionLevel level) => _press.Press(level);
    public void Release(ArcMotionLevel level) => _press.Release(level);

    public bool Step(double dt, ArcMotionLevel level)
    {
        bool dirty = _press.Step(dt, level);

        if (_spinning)
        {
            if (level != ArcMotionLevel.Full)
            {
                _spinning = false;
                _spinElapsed = 0.0;
                dirty = true;
            }
            else
            {
                _spinElapsed += dt;
                if (_spinElapsed >= ResponseFeedbackToken.RegenerateSpinDuration)
                {
                    _spinning = false;
                    _spinElapsed = 0.0;
                }
                dirty = true;
            }
        }

        double targetHover = _hovered ? 1.0 : 0.0;
        if (level != ArcMotionLevel.Full)
        {
            if (_hoverAmount != targetHover)
            {
                _hoverAmount = targetHover;
                dirty = true;
            }
        }
        else if (Math.Abs(_hoverAmount - targetHover) > 0.004)
        {
            double step = dt / ResponseFeedbackToken.ThumbFillDuration;
            _hoverAmount = targetHover > _hoverAmount
                ? Math.Min(1.0, _hoverAmount + step)
                : Math.Max(0.0, _hoverAmount - step);
            dirty = true;
        }
        else if (_hoverAmount != targetHover)
        {
            _hoverAmount = targetHover;
            dirty = true;
        }

        return dirty;
    }

    public void Paint(DrawingContext dc, Rect bounds, ArcDesignTokens tokens, ResponseFeedbackGlyphCache glyphs)
    {
        PaintCount++;
        if (bounds.Width <= 1f || bounds.Height <= 1f) return;

        float cx = bounds.Width * 0.5f;
        float cy = bounds.Height * 0.5f;
        float scale = (float)_press.Scale;

        dc.Save();
        if (MathF.Abs(scale - 1f) > 0.0005f)
        {
            dc.Transform(Matrix3x2.CreateScale(scale, scale, new Vector2(cx, cy)));
        }

        float bgAlpha = (float)_hoverAmount;
        if (bgAlpha > 0.01f)
        {
            float r = MathF.Min(bounds.Width, bounds.Height) * 0.5f;
            dc.FillRoundRect(
                new RoundRect(new Rect(0f, 0f, bounds.Width, bounds.Height), r),
                ArcSpecialAiParts.WithAlpha(tokens.SurfaceMuted, bgAlpha));
        }

        if (_spinning)
        {
            double p = Math.Clamp(_spinElapsed / ResponseFeedbackToken.RegenerateSpinDuration, 0.0, 1.0);
            float angle = (float)(ResponseFeedbackToken.StandardEase(p) * Math.PI * 2.0);
            dc.Transform(Matrix3x2.CreateRotation(angle, new Vector2(cx, cy)));
        }

        Color fg = bgAlpha > 0.5f ? tokens.Foreground : tokens.TextSecondary;
        float gSize = ResponseFeedbackToken.GlyphSize;
        glyphs.Draw(dc, _doc, new Rect(cx - gSize * 0.5f, cy - gSize * 0.5f, gSize, gSize), fg);

        dc.Restore();
    }
}

/// <summary>
/// Retained 14×14 inline spinner <see cref="DrawingSurface"/> inside the Submit button while sending.
/// </summary>
internal sealed class ResponseFeedbackSubmitSpinnerEngine
{
    private bool _active;
    private double _angle;

    public bool IsActive => _active;
    public int PaintCount { get; private set; }

    public bool IsAnimating(ArcMotionLevel level) => _active && level == ArcMotionLevel.Full;

    public void SetActive(bool active)
    {
        _active = active;
        if (!active) _angle = 0.0;
    }

    public bool Step(double dt, ArcMotionLevel level)
    {
        if (!_active || level != ArcMotionLevel.Full) return false;
        _angle = (_angle + dt * 6.5) % (Math.PI * 2.0);
        return true;
    }

    public void Paint(DrawingContext dc, Rect bounds, ArcDesignTokens tokens)
    {
        PaintCount++;
        if (!_active || bounds.Width <= 1f || bounds.Height <= 1f) return;

        float cx = bounds.Width * 0.5f;
        float cy = bounds.Height * 0.5f;
        float r = MathF.Min(bounds.Width, bounds.Height) * 0.5f - 1.5f;
        if (r <= 1f) return;

        Color col = tokens.AccentForeground;
        ArcSpecialAiParts.StrokeCircle(dc, cx, cy, r, ArcSpecialAiParts.WithAlpha(col, 0.28f), new Stroke(1.6f));

        // Rotating 105-degree arc via 10 short line segments (allocation-free, NativeAOT-safe)
        const int segs = 10;
        const float sweep = 1.85f;
        float start = (float)_angle;
        var stroke = new Stroke(1.75f);
        Point prev = new(cx + MathF.Cos(start) * r, cy + MathF.Sin(start) * r);
        for (int i = 1; i <= segs; i++)
        {
            float a = start + sweep * (i / (float)segs);
            Point next = new(cx + MathF.Cos(a) * r, cy + MathF.Sin(a) * r);
            dc.DrawLine(prev, next, col, stroke);
            prev = next;
        }
    }
}

/// <summary>
/// Retained 22×22 <see cref="DrawingSurface"/> for the thank-you state's circular <c>SuccessSubtle</c>
/// badge with a 280 ms stroke-draw <c>Check</c> tick (1:1 port of <c>FeedbackThanks</c> + <c>StrokeDrawGlyph</c>).
/// </summary>
internal sealed class ResponseFeedbackThanksTickEngine
{
    internal bool Compact { get; set; }
    private double _elapsed;
    private double _progress;
    private bool _playing;

    public double Progress => _progress;
    public int PaintCount { get; private set; }

    public bool IsAnimating => _playing;

    public void Play(ArcMotionLevel level)
    {
        if (level != ArcMotionLevel.Full)
        {
            _playing = false;
            _elapsed = ResponseFeedbackToken.TickDrawDuration;
            _progress = 1.0;
            return;
        }
        _playing = true;
        _elapsed = 0.0;
        _progress = 0.0;
    }

    public void Reset()
    {
        _playing = false;
        _elapsed = 0.0;
        _progress = 0.0;
    }

    public bool Step(double dt, ArcMotionLevel level)
    {
        if (!_playing) return false;
        if (level != ArcMotionLevel.Full)
        {
            _playing = false;
            _progress = 1.0;
            return true;
        }
        _elapsed += dt;
        double t = Math.Clamp(_elapsed / ResponseFeedbackToken.TickDrawDuration, 0.0, 1.0);
        _progress = ResponseFeedbackToken.StandardEase(t);
        if (t >= 1.0)
        {
            _playing = false;
            _progress = 1.0;
        }
        return true;
    }

    public void Paint(DrawingContext dc, Rect bounds, ArcDesignTokens tokens)
    {
        PaintCount++;
        if (bounds.Width <= 1f || bounds.Height <= 1f) return;

        float cx = bounds.Width * 0.5f;
        float cy = bounds.Height * 0.5f;
        float r = MathF.Min(bounds.Width, bounds.Height) * 0.5f;

        if (!Compact) ArcSpecialAiParts.DrawCircle(dc, cx, cy, r, tokens.SuccessSubtle);

        float p = (float)Math.Clamp(_progress, 0.0, 1.0);
        if (p <= 0.005f) return;

        // 14px check glyph mapped from Lucide "M20 6 9 17l-5-5" centered in badge
        float scale = (Compact ? 16f : ResponseFeedbackToken.ThanksGlyphSize) / 24f;
        float ox = cx - 12f * scale;
        float oy = cy - 12f * scale;

        Point p0 = new(ox + 4f * scale, oy + 12f * scale);
        Point p1 = new(ox + 9f * scale, oy + 17f * scale);
        Point p2 = new(ox + 20f * scale, oy + 6f * scale);

        const float seg1Len = 7.071f; // sqrt(5^2 + 5^2)
        const float seg2Len = 15.556f; // sqrt(11^2 + 11^2)
        const float totalLen = seg1Len + seg2Len;
        float drawn = p * totalLen;

        var stroke = new Stroke(2.1f);
        Color col = tokens.Success;

        if (drawn <= seg1Len)
        {
            float f = drawn / seg1Len;
            Point mid = new(p0.X + (p1.X - p0.X) * f, p0.Y + (p1.Y - p0.Y) * f);
            dc.DrawLine(p0, mid, col, stroke);
        }
        else
        {
            dc.DrawLine(p0, p1, col, stroke);
            float f = Math.Clamp((drawn - seg1Len) / seg2Len, 0f, 1f);
            Point end = new(p1.X + (p2.X - p1.X) * f, p1.Y + (p2.Y - p1.Y) * f);
            dc.DrawLine(p1, end, col, stroke);
        }
    }
}

/// <summary>
/// Critically damped spring height &amp; opacity controller for the expandable feedback drawer
/// (1:1 port of <c>AiHeightBox.PanelSpring</c>: bounce-free 0.24 s settle spring in <c>Full</c> motion,
/// calm opacity fade in <c>Reduced</c>, instant snap in <c>Off</c>).
/// </summary>
internal sealed class ResponseFeedbackPanelSpring
{
    private double _height;
    private double _heightVel;
    private double _targetHeight;
    private double _opacity;
    private double _targetOpacity;

    public double CurrentHeight => _height;
    public double TargetHeight => _targetHeight;
    public double CurrentOpacity => _opacity;
    public bool IsExpandedTarget => _targetHeight > 0.5;

    public bool IsAnimating =>
        Math.Abs(_height - _targetHeight) > 0.25
        || Math.Abs(_heightVel) > 0.25
        || Math.Abs(_opacity - _targetOpacity) > 0.005;

    public void SetTarget(bool open, double targetHeight, ArcMotionLevel level)
    {
        _targetHeight = open ? Math.Max(1.0, targetHeight) : 0.0;
        _targetOpacity = open ? 1.0 : 0.0;

        if (level == ArcMotionLevel.Off)
        {
            _height = _targetHeight;
            _heightVel = 0.0;
            _opacity = _targetOpacity;
        }
        else if (level == ArcMotionLevel.Reduced)
        {
            // Reduced motion: snap height immediately and fade opacity calmly
            _height = _targetHeight;
            _heightVel = 0.0;
        }
    }

    public bool Step(double dt, ArcMotionLevel level)
    {
        if (!IsAnimating) return false;

        if (level == ArcMotionLevel.Off)
        {
            _height = _targetHeight;
            _heightVel = 0.0;
            _opacity = _targetOpacity;
            return true;
        }

        bool dirty = false;
        if (level == ArcMotionLevel.Full)
        {
            if (ResponseFeedbackToken.StepCriticallyDamped(
                ref _height, ref _heightVel, _targetHeight, dt, ResponseFeedbackToken.PanelOmega, 0.25, 0.25))
            {
                dirty = true;
            }
        }
        else
        {
            if (_height != _targetHeight)
            {
                _height = _targetHeight;
                _heightVel = 0.0;
                dirty = true;
            }
        }

        if (Math.Abs(_opacity - _targetOpacity) > 0.005)
        {
            double step = dt / ResponseFeedbackToken.SwapFadeSeconds;
            _opacity = _targetOpacity > _opacity
                ? Math.Min(1.0, _opacity + step)
                : Math.Max(0.0, _opacity - step);
            dirty = true;
        }
        else if (_opacity != _targetOpacity)
        {
            _opacity = _targetOpacity;
            dirty = true;
        }

        return dirty;
    }

    public void Snap()
    {
        _height = _targetHeight;
        _heightVel = 0.0;
        _opacity = _targetOpacity;
    }
}
