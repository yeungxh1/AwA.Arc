using System;
using System.Collections.Generic;
using System.Globalization;
using System.Numerics;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using AwAUI.Svg;
using AwAUI.Text;

namespace AwA.Arc.Special.Ai;

/// <summary>Cubic easing &amp; color packing helpers for <see cref="SmartFormFill"/>.</summary>
internal static class SmartFormFillEasing
{
    internal static double ContactEase(double t) => CubicBezierY(Math.Clamp(t, 0, 1), .22, 1, .36, 1);
    internal static double ColorEase(double t) => CubicBezierY(Math.Clamp(t, 0, 1), 0, 0, .58, 1);

    public static double Standard(double t)
    {
        t = Math.Clamp(t, 0.0, 1.0);
        return CubicBezierY(t, 0.2, 0.0, 0.0, 1.0);
    }

    public static double EaseOut(double t)
    {
        t = Math.Clamp(t, 0.0, 1.0);
        return CubicBezierY(t, 0.215, 0.61, 0.355, 1.0);
    }

    public static double InOut(double t)
    {
        t = Math.Clamp(t, 0.0, 1.0);
        return CubicBezierY(t, 0.42, 0.0, 0.58, 1.0);
    }

    private static double CubicBezierY(double x, double x1, double y1, double x2, double y2)
    {
        if (x <= 0.0) return 0.0;
        if (x >= 1.0) return 1.0;
        double u = x;
        for (int i = 0; i < 6; i++)
        {
            double inv = 1.0 - u;
            double bx = 3.0 * inv * inv * u * x1 + 3.0 * inv * u * u * x2 + u * u * u;
            double dx = 3.0 * inv * inv * x1 + 6.0 * inv * u * (x2 - x1) + 3.0 * u * u * (1.0 - x2);
            if (Math.Abs(dx) < 1e-6) break;
            u = Math.Clamp(u - (bx - x) / dx, 0.0, 1.0);
        }
        double invU = 1.0 - u;
        return 3.0 * invU * invU * u * y1 + 3.0 * invU * u * u * y2 + u * u * u;
    }

    public static uint PackRgba(Color c)
    {
        uint r = (uint)Math.Clamp((int)MathF.Round(c.R * 255f), 0, 255);
        uint g = (uint)Math.Clamp((int)MathF.Round(c.G * 255f), 0, 255);
        uint b = (uint)Math.Clamp((int)MathF.Round(c.B * 255f), 0, 255);
        uint a = (uint)Math.Clamp((int)MathF.Round(c.A * 255f), 0, 255);
        return (r << 24) | (g << 16) | (b << 8) | a;
    }

    public static Color WithAlpha(Color c, float alpha) =>
        new(c.R, c.G, c.B, Math.Clamp(c.A * alpha, 0f, 1f));
}

/// <summary>
/// Retained 2 px progress hairline across the top of the card:
/// indeterminate shimmer beam while <see cref="SmartFormFillPhase.Reading"/> or <see cref="SmartFormFillPhase.Saving"/>,
/// eased fill progress during <see cref="SmartFormFillPhase.Filling"/>,
/// and smooth fade-out once settled.
/// </summary>
internal sealed class SmartFormFillProgressEngine
{
    internal bool Contact { get; set; }
    private bool _reading;
    private double _target;
    private double _from;
    private double _current;
    private double _elapsed = SmartFormFillTokens.ProgressEaseSeconds;
    private bool _easing;
    private double _opacity;
    private double _opacityTarget;
    private double _shimmerPhase;

    public bool IsAnimating =>
        _reading
        || _easing
        || Math.Abs(_opacity - _opacityTarget) > 0.002;

    public void SetState(SmartFormFillPhase phase, int filledCount, int totalToFill, ArcMotionLevel motion)
    {
        if (Contact)
        {
            _reading = _easing = false;
            _current = _target = _opacity = _opacityTarget = 0;
            return;
        }
        bool reading = phase == SmartFormFillPhase.Reading;
        bool filling = phase == SmartFormFillPhase.Filling;
        bool saving = phase == SmartFormFillPhase.Saving;
        _reading = (reading || saving) && motion != ArcMotionLevel.Off;

        double target = filling && totalToFill > 0
            ? Math.Clamp((double)filledCount / totalToFill, 0.0, 1.0)
            : (reading || saving ? 1.0 : 0.0);

        double opTarget = (reading || filling || saving) ? 1.0 : 0.0;
        _opacityTarget = opTarget;

        if (motion == ArcMotionLevel.Off)
        {
            _from = target;
            _current = target;
            _target = target;
            _easing = false;
            _opacity = opTarget;
            return;
        }

        if (Math.Abs(target - _target) > 0.001)
        {
            _from = _current;
            _target = target;
            _elapsed = 0.0;
            _easing = true;
        }
    }

    public bool Step(double dt, ArcMotionLevel motion)
    {
        bool changed = false;
        if (_reading && motion != ArcMotionLevel.Off)
        {
            double speed = motion == ArcMotionLevel.Reduced ? 0.5 : 1.0;
            _shimmerPhase = (_shimmerPhase + dt * speed / SmartFormFillTokens.ShimmerPeriodSeconds) % 1.0;
            changed = true;
        }
        if (_easing)
        {
            _elapsed += dt;
            double p = Math.Clamp(_elapsed / SmartFormFillTokens.ProgressEaseSeconds, 0.0, 1.0);
            _current = _from + (_target - _from) * SmartFormFillEasing.EaseOut(p);
            if (p >= 1.0)
            {
                _current = _target;
                _easing = false;
            }
            changed = true;
        }
        if (Math.Abs(_opacity - _opacityTarget) > 0.002)
        {
            double step = dt / 0.180;
            if (_opacity < _opacityTarget)
                _opacity = Math.Min(_opacityTarget, _opacity + step);
            else
                _opacity = Math.Max(_opacityTarget, _opacity - step);
            changed = true;
        }
        return changed;
    }

    public void Paint(DrawingContext dc, Size bounds, ArcDesignTokens tokens)
    {
        if (_opacity <= 0.005 || bounds.Width <= 1f || bounds.Height <= 0.5f)
        {
            return;
        }

        float h = bounds.Height;
        float w = bounds.Width;
        float alpha = (float)_opacity;

        dc.FillRect(new Rect(0f, 0f, w, h), SmartFormFillEasing.WithAlpha(tokens.BorderSubtle, 0.5f * alpha));

        if (_reading)
        {
            float beamW = MathF.Max(48f, w * 0.32f);
            float travel = w + beamW;
            float x = (float)(_shimmerPhase * travel) - beamW;
            float x0 = MathF.Max(0f, x);
            float x1 = MathF.Min(w, x + beamW);
            if (x1 > x0)
            {
                dc.FillRect(new Rect(x0, 0f, x1 - x0, h), SmartFormFillEasing.WithAlpha(tokens.Accent, 0.85f * alpha));
            }
        }
        else if (_current > 0.001)
        {
            float fillW = (float)(w * Math.Clamp(_current, 0.0, 1.0));
            dc.FillRect(new Rect(0f, 0f, fillW, h), SmartFormFillEasing.WithAlpha(tokens.Accent, alpha));
        }
    }
}

/// <summary>
/// Retained pasted-text highlight surface matching official <c>TKCode.Arc.DecoratedTextBlock</c>:
/// renders the pasted text with per-field source substring highlights (<c>AccentSubtle</c> for
/// confident/checked fields, <c>WarningSubtle</c> for review fields, 4 px radius, 2×1 px outset),
/// resting at 0.60 opacity and smoothly transitioning to 1.0 over 160 ms when the field is
/// hovered, focused, or currently filling, plus a reading scan shimmer while reading.
/// </summary>
internal sealed class SmartFormFillSourceViewEngine
{
    internal bool Contact { get; set; }
    internal sealed class HighlightEntry
    {
        public required string FieldId { get; init; }
        public required int Start { get; init; }
        public required int Length { get; init; }
        public bool IsReview { get; set; }
        public double Opacity { get; set; }
        public double From { get; set; }
        public double Target { get; set; }
        public double Elapsed { get; set; } = SmartFormFillTokens.HighlightFadeSeconds;
        public bool Animating { get; set; }
    }

    private readonly List<HighlightEntry> _entries = [];
    private readonly List<Rect> _scratchRects = new(4);
    private string _text = string.Empty;
    private TextLayout? _layout;
    private string? _cachedText;
    private float _cachedWidth = -1f;
    private uint _cachedInkKey;
    private bool _reading;
    private double _scanPhase;

    public bool IsAnimating
    {
        get
        {
            if (_reading) return true;
            for (int i = 0; i < _entries.Count; i++)
            {
                if (_entries[i].Animating) return true;
            }
            return false;
        }
    }

    public int HighlightCount => _entries.Count;

    public double GetHighlightOpacity(string fieldId)
    {
        for (int i = 0; i < _entries.Count; i++)
        {
            if (string.Equals(_entries[i].FieldId, fieldId, StringComparison.Ordinal))
            {
                return _entries[i].Opacity;
            }
        }
        return 0.0;
    }

    public bool HasHighlight(string fieldId)
    {
        for (int i = 0; i < _entries.Count; i++)
        {
            if (string.Equals(_entries[i].FieldId, fieldId, StringComparison.Ordinal))
            {
                return true;
            }
        }
        return false;
    }

    public void SetText(string text)
    {
        text ??= string.Empty;
        if (!string.Equals(_text, text, StringComparison.Ordinal))
        {
            _text = text;
            _layout = null;
        }
    }

    public void SetReading(bool reading, ArcMotionLevel motion)
    {
        _reading = !Contact && reading && motion != ArcMotionLevel.Off;
        if (!reading)
        {
            _scanPhase = 0.0;
        }
    }

    public void ClearHighlights()
    {
        _entries.Clear();
    }

    public void AddHighlight(string fieldId, string sourceText, string sourceSubstring, bool isReview)
    {
        if (string.IsNullOrEmpty(sourceSubstring) || string.IsNullOrEmpty(sourceText))
        {
            return;
        }
        int start = sourceText.IndexOf(sourceSubstring, StringComparison.Ordinal);
        if (start < 0)
        {
            start = sourceText.IndexOf(sourceSubstring, StringComparison.OrdinalIgnoreCase);
        }
        if (start < 0)
        {
            return;
        }
        _entries.Add(new HighlightEntry
        {
            FieldId = fieldId,
            Start = start,
            Length = sourceSubstring.Length,
            IsReview = isReview,
            Opacity = 0.0,
            From = 0.0,
            Target = 0.0,
            Elapsed = SmartFormFillTokens.HighlightFadeSeconds,
            Animating = false,
        });
    }

    public void DropHighlight(string fieldId)
    {
        for (int i = _entries.Count - 1; i >= 0; i--)
        {
            if (string.Equals(_entries[i].FieldId, fieldId, StringComparison.Ordinal))
            {
                _entries.RemoveAt(i);
            }
        }
    }

    public void UpdateTargets(
        Func<string, bool> isFilled,
        Func<string, bool> isReview,
        string? activeFieldId,
        ArcMotionLevel motion)
    {
        for (int i = 0; i < _entries.Count; i++)
        {
            var e = _entries[i];
            e.IsReview = isReview(e.FieldId);
            double target = !isFilled(e.FieldId)
                ? 0.0
                : string.Equals(e.FieldId, activeFieldId, StringComparison.Ordinal)
                    ? 1.0
                    : SmartFormFillTokens.HighlightRestOpacity;

            if (motion == ArcMotionLevel.Off)
            {
                e.Opacity = target;
                e.From = target;
                e.Target = target;
                e.Animating = false;
                continue;
            }

            if (Math.Abs(e.Target - target) > 0.001)
            {
                e.From = e.Opacity;
                e.Target = target;
                e.Elapsed = 0.0;
                e.Animating = true;
            }
        }
    }

    public bool Step(double dt, ArcMotionLevel motion)
    {
        bool changed = false;
        if (_reading && motion != ArcMotionLevel.Off)
        {
            double speed = motion == ArcMotionLevel.Reduced ? 0.5 : 1.0;
            _scanPhase = (_scanPhase + dt * speed / SmartFormFillTokens.ShimmerPeriodSeconds) % 1.0;
            changed = true;
        }
        for (int i = 0; i < _entries.Count; i++)
        {
            var e = _entries[i];
            if (!e.Animating) continue;
            e.Elapsed += dt;
            double p = Math.Clamp(e.Elapsed / (Contact ? .15 : SmartFormFillTokens.HighlightFadeSeconds), 0.0, 1.0);
            e.Opacity = e.From + (e.Target - e.From) * (Contact ? SmartFormFillEasing.ColorEase(p) : SmartFormFillEasing.Standard(p));
            if (p >= 1.0)
            {
                e.Opacity = e.Target;
                e.Animating = false;
            }
            changed = true;
        }
        return changed;
    }

    public (float Top, float Bottom)? HighlightRange(string id)
    {
        if (_layout is null) return null;
        foreach (var entry in _entries)
        {
            if (entry.FieldId != id || entry.Start + entry.Length > _text.Length) continue;
            _scratchRects.Clear();
            _layout.GetSelectionRects(new TextRange(entry.Start, entry.Start + entry.Length), _scratchRects);
            if (_scratchRects.Count == 0) return null;
            return (_scratchRects[0].Top + SmartFormFillTokens.SourcePaddingY,
                _scratchRects[^1].Bottom + SmartFormFillTokens.SourcePaddingY);
        }
        return null;
    }

    public float MeasureHeight(TextEngine engine, float width, ArcDesignTokens tokens)
    {
        var layout = SourceLayout(engine, width, tokens);
        return layout.Height + 2 * SmartFormFillTokens.SourcePaddingY;
    }

    private TextLayout SourceLayout(TextEngine engine, float width, ArcDesignTokens tokens)
    {
        float innerW = MathF.Max(16f, width - 2 * SmartFormFillTokens.SourcePaddingX);
        uint inkKey = SmartFormFillEasing.PackRgba(tokens.Foreground);
        if (_layout is not null && string.Equals(_cachedText, _text, StringComparison.Ordinal)
            && MathF.Abs(_cachedWidth - innerW) < 0.5f && _cachedInkKey == inkKey)
            return _layout;

        var para = new ParagraphStyle
        {
            TextStyle = new TextStyle
            {
                FontFamilies = SmartFormFillTokens.UiFonts,
                FontSize = SmartFormFillTokens.SourceFontSize,
                LetterSpacing = -.13f,
                FontWeight = FontWeight.Normal,
                LineHeight = LineHeight.Pixels(SmartFormFillTokens.SourceLineHeight),
                Color = tokens.Foreground,
            },
            WhiteSpace = WhiteSpace.PreWrap,
        };
        _layout = engine.CreateLayout(_text, para, innerW);
        _cachedText = _text;
        _cachedWidth = innerW;
        _cachedInkKey = inkKey;
        return _layout;
    }

    public void Paint(DrawingContext dc, TextEngine? engine, Size bounds, ArcDesignTokens tokens)
    {
        if (bounds.Width <= 2f || bounds.Height <= 2f) return;

        float padX = SmartFormFillTokens.SourcePaddingX;
        float padY = SmartFormFillTokens.SourcePaddingY;

        if (engine is not null)
        {
            var layout = SourceLayout(engine, bounds.Width, tokens);
            dc.Save();
            dc.ClipRect(new Rect(0f, 0f, bounds.Width, bounds.Height));
            dc.Translate(padX, padY);

            layout.Paint(dc, Point.Zero, new Paint(Contact || _entries.Count > 0 ? tokens.TextSecondary : tokens.Foreground));
            // Repaint only the linked ranges in full contrast over the highlight.
            for (int i = 0; i < _entries.Count; i++)
            {
                var e = _entries[i];
                if (e.Opacity <= 0.005 || e.Start + e.Length > _text.Length) continue;
                _scratchRects.Clear();
                layout.GetSelectionRects(new TextRange(e.Start, e.Start + e.Length), _scratchRects);
                Color baseColor = e.IsReview ? tokens.WarningSubtle : tokens.Border;
                Color fill = SmartFormFillEasing.WithAlpha(baseColor, (float)e.Opacity);
                if (Contact)
                {
                    // The contact view uses translucent ink, with a stronger wash for the active source.
                    var ink = e.IsReview ? tokens.Warning : tokens.IsDark ? tokens.Foreground : Color.FromRgb(53, 53, 53);
                    float rest = e.IsReview ? .14f : .09f;
                    float active = e.IsReview ? .30f : .24f;
                    float phase = (float)(e.Opacity / SmartFormFillTokens.HighlightRestOpacity);
                    float amount = phase < 1 ? phase * rest : rest + (active - rest) * (float)((e.Opacity
                        - SmartFormFillTokens.HighlightRestOpacity) / (1 - SmartFormFillTokens.HighlightRestOpacity));
                    fill = SmartFormFillEasing.WithAlpha(ink, amount);
                }
                for (int r = 0; r < _scratchRects.Count; r++)
                {
                    var rc = _scratchRects[r];
                    var expanded = new Rect(
                        rc.X - SmartFormFillTokens.HighlightOutsetX,
                        rc.Y - SmartFormFillTokens.HighlightOutsetY,
                        rc.Width + SmartFormFillTokens.HighlightOutsetX * 2f,
                        rc.Height + SmartFormFillTokens.HighlightOutsetY * 2f);
                    dc.FillRoundRect(new RoundRect(expanded, SmartFormFillTokens.HighlightCornerRadius), fill);
                    dc.Save();
                    dc.ClipRect(rc);
                    layout.Paint(dc, Point.Zero, new Paint(tokens.Foreground));
                    dc.Restore();
                }
            }

            dc.Restore();
        }

        // 3. Subtle scanning shimmer sweep while Reading
        if (_reading)
        {
            dc.Save();
            dc.ClipRect(new Rect(0f, 0f, bounds.Width, bounds.Height));
            float bandH = MathF.Max(28f, bounds.Height * 0.24f);
            float y = (float)(_scanPhase * (bounds.Height + bandH)) - bandH;
            dc.FillRect(
                new Rect(0f, y, bounds.Width, bandH),
                SmartFormFillEasing.WithAlpha(tokens.Accent, 0.07f));
            dc.FillRect(
                new Rect(0f, y + bandH * 0.5f, bounds.Width, 1.5f),
                SmartFormFillEasing.WithAlpha(tokens.Accent, 0.28f));
            dc.Restore();
        }
    }
}

/// <summary>
/// Retained per-field input overlay matching official <c>SmartFormFillFieldView</c>:
/// <list type="bullet">
///   <item>Arrival accent tint breath: 0 → 0.14 in 180 ms (Standard), 0.14 → 0 in 720 ms (InOut).</item>
///   <item>Review warning ring: smooth 160 ms opacity transition to 1 when field is in <see cref="SmartFormFillFieldState.Review"/>.</item>
///   <item>Reading shimmer: gentle sweeping highlight while the card is in <see cref="SmartFormFillPhase.Reading"/>.</item>
/// </list>
/// </summary>
internal sealed class SmartFormFillFieldTintEngine
{
    internal bool Contact { get; set; }
    private static readonly Stroke s_ringStroke = new(1f, StrokeCap.Round, StrokeJoin.Round);

    private double _tintOpacity;
    private double _tintElapsed;
    private bool _tintActive;

    private double _ringOpacity;
    private double _ringFrom;
    private double _ringTarget;
    private double _ringElapsed = SmartFormFillTokens.HighlightFadeSeconds;
    private bool _ringAnimating;

    private bool _reading;
    private double _shimmerPhase;
    private readonly double _shimmerOffset;

    public SmartFormFillFieldTintEngine(int fieldIndex)
    {
        _shimmerOffset = (fieldIndex * 0.11) % 1.0;
    }

    public double TintOpacity => _tintOpacity;
    public double RingOpacity => _ringOpacity;

    public bool IsAnimating => _tintActive || _ringAnimating || _reading;

    public void TriggerArrival(ArcMotionLevel motion)
    {
        if (motion != ArcMotionLevel.Full)
        {
            _tintActive = false;
            _tintOpacity = 0.0;
            return;
        }
        _tintActive = true;
        _tintElapsed = 0.0;
        _tintOpacity = Contact ? .11 : 0.0;
    }

    public void StopArrival()
    {
        _tintActive = false;
        _tintOpacity = 0.0;
    }

    public void SetReview(bool review, ArcMotionLevel motion)
    {
        double target = review ? 1.0 : 0.0;
        if (motion != ArcMotionLevel.Full)
        {
            _ringOpacity = target;
            _ringFrom = target;
            _ringTarget = target;
            _ringAnimating = false;
            return;
        }
        if (Math.Abs(_ringTarget - target) > 0.001)
        {
            _ringFrom = _ringOpacity;
            _ringTarget = target;
            _ringElapsed = 0.0;
            _ringAnimating = true;
        }
    }

    public void SetReading(bool reading, ArcMotionLevel motion)
    {
        _reading = !Contact && reading && motion == ArcMotionLevel.Full;
        if (!reading)
        {
            _shimmerPhase = 0.0;
        }
    }

    public bool Step(double dt, ArcMotionLevel motion)
    {
        bool changed = false;

        if (_tintActive)
        {
            _tintElapsed += dt;
            double inDur = SmartFormFillTokens.TintInSeconds;
            double outDur = SmartFormFillTokens.TintOutSeconds;
            if (Contact)
            {
                _tintOpacity = .11 * (1 - SmartFormFillEasing.ContactEase(_tintElapsed / .36));
                _tintActive = _tintElapsed < .36;
            }
            else if (_tintElapsed < inDur)
            {
                double p = SmartFormFillEasing.Standard(_tintElapsed / inDur);
                _tintOpacity = SmartFormFillTokens.TintPeakOpacity * p;
            }
            else if (_tintElapsed < inDur + outDur)
            {
                double p = SmartFormFillEasing.InOut((_tintElapsed - inDur) / outDur);
                _tintOpacity = SmartFormFillTokens.TintPeakOpacity * (1.0 - p);
            }
            else
            {
                _tintOpacity = 0.0;
                _tintActive = false;
            }
            changed = true;
        }

        if (_ringAnimating)
        {
            _ringElapsed += dt;
            double p = Math.Clamp(_ringElapsed / SmartFormFillTokens.HighlightFadeSeconds, 0.0, 1.0);
            _ringOpacity = _ringFrom + (_ringTarget - _ringFrom) * SmartFormFillEasing.Standard(p);
            if (p >= 1.0)
            {
                _ringOpacity = _ringTarget;
                _ringAnimating = false;
            }
            changed = true;
        }

        if (_reading)
        {
            _shimmerPhase = (_shimmerPhase + dt / SmartFormFillTokens.ShimmerPeriodSeconds) % 1.0;
            changed = true;
        }

        return changed;
    }

    public void Paint(DrawingContext dc, Size bounds, ArcDesignTokens tokens)
    {
        if (bounds.Width <= 2f || bounds.Height <= 2f) return;

        var rect = new Rect(0f, 0f, bounds.Width, bounds.Height);
        const float radius = 11.5f;
        if (_tintActive && _tintElapsed < SmartFormFillTokens.ValueFadeSeconds)
        {
            double progress = _tintElapsed / SmartFormFillTokens.ValueFadeSeconds;
            float alpha = 1f - (float)(Contact ? SmartFormFillEasing.ContactEase(progress) : SmartFormFillEasing.Standard(progress));
            dc.FillRoundRect(new RoundRect(new Rect(1f, 1f, bounds.Width - 2f, bounds.Height - 2f), radius - 0.5f),
                SmartFormFillEasing.WithAlpha(tokens.Surface, alpha));
        }

        if (_tintOpacity > 0.002)
        {
            dc.FillRoundRect(new RoundRect(rect, radius), SmartFormFillEasing.WithAlpha(
                Contact ? tokens.Foreground : tokens.Accent, (float)_tintOpacity));
        }

        if (_reading)
        {
            double phase = (_shimmerPhase + _shimmerOffset) % 1.0;
            float bandW = MathF.Max(36f, bounds.Width * 0.36f);
            float x = (float)(phase * (bounds.Width + bandW)) - bandW;
            dc.Save();
            dc.ClipRect(rect);
            dc.FillRect(
                new Rect(x, 0f, bandW, bounds.Height),
                SmartFormFillEasing.WithAlpha(tokens.Accent, 0.06f));
            dc.Restore();
        }

        if (Contact && _tintActive)
        {
            float fade = 1f - (float)SmartFormFillEasing.ContactEase(_tintElapsed / .36);
            var flash = new Rect(.5f, .5f, bounds.Width - 1, bounds.Height - 1);
            dc.StrokeRoundRect(new RoundRect(flash, radius), SmartFormFillEasing.WithAlpha(tokens.Foreground, fade * .48f), s_ringStroke);
        }
        if (_ringOpacity > 0.002)
        {
            var inset = new Rect(0.5f, 0.5f, MathF.Max(0f, bounds.Width - 1f), MathF.Max(0f, bounds.Height - 1f));
            dc.StrokeRoundRect(
                new RoundRect(inset, radius),
                SmartFormFillEasing.WithAlpha(tokens.Warning, (float)_ringOpacity * 0.7f),
                s_ringStroke);
        }
    }
}

/// <summary>
/// Retained per-field confidence/status badge matching official <c>SmartFormFillFieldView.CreateBadge</c>:
/// 6 px colored dot + label ("99%", "Review", "Checked", "Edited"), crossfading over 100 ms out / 160 ms in + 2 px rise.
/// </summary>
internal sealed class SmartFormFillBadgeEngine
{
    internal bool Contact { get; set; }
    private double SwapIn => Contact ? .14 : SmartFormFillTokens.SwapInSeconds;
    private double SwapOut => Contact ? .08 : SmartFormFillTokens.SwapOutSeconds;
    private double EaseSwap(double value) => Contact ? SmartFormFillEasing.ContactEase(value) : SmartFormFillEasing.Standard(value);
    private SmartFormFillFieldState _currentState = SmartFormFillFieldState.Manual;
    private string _currentText = string.Empty;
    private SmartFormFillFieldState _prevState = SmartFormFillFieldState.Manual;
    private string _prevText = string.Empty;
    private double _swapElapsed = SmartFormFillTokens.SwapInSeconds;
    private bool _swapping;

    private TextLayout? _cachedCurLayout;
    private string? _cachedCurStr;
    private uint _cachedCurInk;

    private TextLayout? _cachedPrevLayout;
    private string? _cachedPrevStr;
    private uint _cachedPrevInk;

    public string CurrentText => _currentText;
    public bool IsAnimating => _swapping;

    public void SetBadge(SmartFormFillFieldState state, string text, ArcMotionLevel motion)
    {
        text ??= string.Empty;
        if (_currentState == state && string.Equals(_currentText, text, StringComparison.Ordinal))
        {
            return;
        }
        if (motion == ArcMotionLevel.Off)
        {
            _prevState = state;
            _prevText = string.Empty;
            _currentState = state;
            _currentText = text;
            _swapping = false;
            return;
        }

        _prevState = _currentState;
        _prevText = _currentText;
        _currentState = state;
        _currentText = text;
        _swapElapsed = 0.0;
        _swapping = true;
    }

    public bool Step(double dt)
    {
        if (!_swapping) return false;
        _swapElapsed += dt;
        if (_swapElapsed >= SwapIn)
        {
            _swapping = false;
            _prevText = string.Empty;
        }
        return true;
    }

    public void Paint(DrawingContext dc, TextEngine? engine, Size bounds, ArcDesignTokens tokens, ArcMotionLevel motion)
    {
        if (bounds.Width <= 1f || bounds.Height <= 1f) return;

        if (_swapping && !string.IsNullOrEmpty(_prevText))
        {
            double outP = Math.Clamp(_swapElapsed / SwapOut, 0.0, 1.0);
            float outAlpha = (float)(1.0 - EaseSwap(outP));
            if (outAlpha > 0.01f)
            {
                DrawBadgeLayer(dc, engine, bounds, _prevState, _prevText, outAlpha, 0f, tokens, ref _cachedPrevLayout, ref _cachedPrevStr, ref _cachedPrevInk);
            }
        }

        if (!string.IsNullOrEmpty(_currentText))
        {
            float inAlpha = 1f;
            float riseY = 0f;
            if (_swapping)
            {
                double inP = EaseSwap(Math.Clamp(_swapElapsed / SwapIn, 0.0, 1.0));
                inAlpha = (float)inP;
                riseY = !Contact && motion == ArcMotionLevel.Full ? SmartFormFillTokens.SwapRisePx * (1f - (float)inP) : 0f;
            }
            DrawBadgeLayer(dc, engine, bounds, _currentState, _currentText, inAlpha, riseY, tokens, ref _cachedCurLayout, ref _cachedCurStr, ref _cachedCurInk);
        }
    }

    private static void DrawBadgeLayer(
        DrawingContext dc,
        TextEngine? engine,
        Size bounds,
        SmartFormFillFieldState state,
        string text,
        float alpha,
        float offsetY,
        ArcDesignTokens tokens,
        ref TextLayout? layout,
        ref string? cachedStr,
        ref uint cachedInk)
    {
        if (alpha <= 0.005f) return;

        Color textColor = tokens.TextMuted;
        Color drawnTextColor = SmartFormFillEasing.WithAlpha(textColor, alpha);

        float textW = 0f;
        float textH = SmartFormFillTokens.BadgeFontSize;
        if (engine is not null)
        {
            uint inkKey = SmartFormFillEasing.PackRgba(drawnTextColor);
            if (layout is null || !string.Equals(cachedStr, text, StringComparison.Ordinal) || cachedInk != inkKey)
            {
                var para = new ParagraphStyle
                {
                    TextStyle = new TextStyle
                    {
                        FontFamilies = SmartFormFillTokens.UiFonts,
                        FontSize = SmartFormFillTokens.BadgeFontSize,
                        FontWeight = FontWeight.Normal,
                        Color = drawnTextColor,
                    },
                    WhiteSpace = WhiteSpace.NoWrap,
                };
                layout = engine.CreateLayout(text, para, bounds.Width);
                cachedStr = text;
                cachedInk = inkKey;
            }
            textW = layout.Width;
            textH = layout.Height;
        }

        float startX = MathF.Max(0f, bounds.Width - textW);
        float cy = bounds.Height * 0.5f + offsetY;
        if (layout is not null)
        {
            layout.Paint(dc, new Point(startX, cy - textH * 0.5f), new Paint(drawnTextColor));
        }
    }
}

/// <summary>
/// Retained 20×20 company logo slot matching official <c>TKCode.Arc.SmartFormFillLogo</c>:
/// renders a tinted 6 px rounded square with uppercase monogram when non-empty, or a stroked
/// building glyph in <c>TextMuted</c> when empty.
/// </summary>
internal sealed class SmartFormFillLogoEngine
{
    private static readonly SvgDocument Stripe = SvgDocument.Parse(
        """<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 16 16"><path fill="#635BFF" d="M13.4 1v4C10.5 3.6 6.6 3.2 6.6 4.9c0 2 7.1 1.1 7.1 6.1 0 4.7-5.6 6.2-11 4v-4c3.4 1.8 6.7 1.8 6.7.3C9.4 9.4 2.5 10.4 2.5 5 2.5.5 7.9-1.2 13.4 1Z"/></svg>""");
    private static readonly SvgDocument Linear = SvgDocument.Parse(
        """<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 16 16"><path fill="currentColor" d="M2.8 2a8 8 0 0 1 11.2 11.2ZM2 3 13 14l-1.3.9L1.1 4.3ZM.6 5.5l9.9 9.9-2 .5L.1 7.5ZM.1 9l6.9 6.9A8 8 0 0 1 .1 9Z"/></svg>""");
    private readonly AiGlyphCache _logos = new();
    private static readonly Stroke s_buildingStroke = new(1.35f, StrokeCap.Round, StrokeJoin.Round);

    private TextLayout? _cachedLetter;
    private string? _cachedKey;
    private uint _cachedInkKey;

    public static string KeyOf(string? company)
    {
        if (!string.IsNullOrWhiteSpace(company))
        {
            string trimmed = company.Trim();
            for (int i = 0; i < trimmed.Length; i++)
            {
                if (char.IsLetterOrDigit(trimmed[i]))
                {
                    return char.ToUpper(trimmed[i], CultureInfo.InvariantCulture).ToString();
                }
            }
        }
        return string.Empty;
    }

    public void Paint(DrawingContext dc, TextEngine? engine, Size bounds, string? company, ArcDesignTokens tokens)
    {
        float size = MathF.Min(SmartFormFillTokens.LogoSize, MathF.Min(bounds.Width, bounds.Height));
        if (size <= 2f) return;
        float ox = (bounds.Width - size) * 0.5f;
        float oy = (bounds.Height - size) * 0.5f;
        var brand = company switch { "Stripe" => Stripe, "Linear" => Linear, _ => null };
        if (brand is not null)
        {
            _logos.Draw(dc, brand, new Rect(ox, oy, size, size), tokens.Foreground);
            return;
        }
        string key = KeyOf(company);

        if (key.Length == 0)
        {
            float s = size / 24f;
            dc.Save();
            dc.Translate(ox, oy);
            dc.StrokeRoundRect(new RoundRect(new Rect(6f * s, 3f * s, 12f * s, 19f * s), 1.5f * s), tokens.TextMuted, s_buildingStroke);
            dc.DrawLine(new Point(2f * s, 22f * s), new Point(22f * s, 22f * s), tokens.TextMuted, s_buildingStroke);
            dc.DrawLine(new Point(10f * s, 7f * s), new Point(14f * s, 7f * s), tokens.TextMuted, s_buildingStroke);
            dc.DrawLine(new Point(10f * s, 11f * s), new Point(14f * s, 11f * s), tokens.TextMuted, s_buildingStroke);
            dc.DrawLine(new Point(10f * s, 15f * s), new Point(14f * s, 15f * s), tokens.TextMuted, s_buildingStroke);
            dc.Restore();
            return;
        }

        var box = new Rect(ox, oy, size, size);
        dc.FillRoundRect(new RoundRect(box, SmartFormFillTokens.LogoCornerRadius), tokens.AccentSubtle);
        if (engine is null) return;

        uint inkKey = SmartFormFillEasing.PackRgba(tokens.AccentStrong);
        if (_cachedLetter is null || !string.Equals(_cachedKey, key, StringComparison.Ordinal) || _cachedInkKey != inkKey)
        {
            var para = new ParagraphStyle
            {
                TextStyle = new TextStyle
                {
                    FontFamilies = SmartFormFillTokens.UiFonts,
                    FontSize = 11f,
                    FontWeight = FontWeight.SemiBold,
                    Color = tokens.AccentStrong,
                },
                WhiteSpace = WhiteSpace.NoWrap,
            };
            _cachedLetter = engine.CreateLayout(key, para, size * 2f);
            _cachedKey = key;
            _cachedInkKey = inkKey;
        }

        float tx = ox + (size - _cachedLetter.Width) * 0.5f;
        float ty = oy + (size - _cachedLetter.Height) * 0.5f;
        _cachedLetter.Paint(dc, new Point(tx, ty), new Paint(tokens.AccentStrong));
    }
}

/// <summary>Semantic tone of the footer status bar.</summary>
internal enum SmartFormFillStatusTone
{
    Muted,
    Accent,
    Success,
    Warning,
    Danger,
}

/// <summary>Visual glyph mode of the footer status icon.</summary>
internal enum SmartFormFillStatusGlyphKind
{
    Icon,
    Spinner,
    CheckDraw,
}

/// <summary>
/// Retained footer status renderer matching official <c>SmartFormFill.CreateStatus</c>:
/// 15 px animated glyph (spinning arc during Reading/Saving, 240 ms stroke-drawn check on success,
/// or cached SVG glyph) + crossfading status text (100 ms out, 160 ms in rising 2 px) + 1.6 s horizontal
/// shimmer highlight across reading words.
/// </summary>
internal sealed class SmartFormFillStatusEngine
{
    internal bool Contact { get; set; }
    private double SwapIn => Contact ? .14 : SmartFormFillTokens.SwapInSeconds;
    private double SwapOut => Contact ? .08 : SmartFormFillTokens.SwapOutSeconds;
    private double EaseSwap(double value) => Contact ? SmartFormFillEasing.ContactEase(value) : SmartFormFillEasing.Standard(value);
    private static readonly Stroke s_trackStroke = new(1.6f, StrokeCap.Round, StrokeJoin.Round);
    private static readonly Stroke s_arcStroke = new(1.75f, StrokeCap.Round, StrokeJoin.Round);
    private static readonly Stroke s_checkRingStroke = new(1.4f, StrokeCap.Round, StrokeJoin.Round);
    private static readonly Stroke s_checkStroke = new(1.7f, StrokeCap.Round, StrokeJoin.Round);

    private string _text = string.Empty;
    private string _prevText = string.Empty;
    private SvgDocument _glyph = ArcIcons.ClipboardPaste;
    private SmartFormFillStatusTone _tone = SmartFormFillStatusTone.Muted;
    private SmartFormFillStatusGlyphKind _glyphKind = SmartFormFillStatusGlyphKind.Icon;
    private bool _shimmer;

    private double _swapElapsed = SmartFormFillTokens.SwapInSeconds;
    private bool _swapping;
    private double _spinAngleDeg;
    private double _checkElapsed = SmartFormFillTokens.CheckDrawSeconds;
    private bool _checkAnimating;
    private double _shimmerPhase;

    private TextLayout? _curLayout;
    private string? _curLayoutStr;
    private uint _curLayoutInk;
    private float _curLayoutW = -1f;

    private TextLayout? _prevLayout;
    private string? _prevLayoutStr;
    private uint _prevLayoutInk;
    private float _prevLayoutW = -1f;

    public string Text => _text;

    public bool IsAnimating =>
        _swapping
        || _checkAnimating
        || _glyphKind == SmartFormFillStatusGlyphKind.Spinner
        || _shimmer;

    public void SetStatus(
        string text,
        SvgDocument glyph,
        SmartFormFillStatusTone tone,
        SmartFormFillStatusGlyphKind glyphKind,
        bool shimmer,
        ArcMotionLevel motion)
    {
        text ??= string.Empty;
        bool sameText = string.Equals(_text, text, StringComparison.Ordinal);
        bool sameTone = _tone == tone && _glyphKind == glyphKind && _shimmer == shimmer && ReferenceEquals(_glyph, glyph);
        if (sameText && sameTone) return;

        bool effectiveShimmer = shimmer && motion != ArcMotionLevel.Off;
        var effectiveGlyphKind = glyphKind == SmartFormFillStatusGlyphKind.Spinner && motion == ArcMotionLevel.Off
            ? SmartFormFillStatusGlyphKind.Icon
            : glyphKind;

        if (motion == ArcMotionLevel.Off)
        {
            _prevText = string.Empty;
            _text = text;
            _glyph = glyph;
            _tone = tone;
            _glyphKind = effectiveGlyphKind;
            _shimmer = false;
            _swapping = false;
            _checkAnimating = false;
            _checkElapsed = SmartFormFillTokens.CheckDrawSeconds;
            return;
        }

        if (!sameText)
        {
            _prevText = _text;
            _text = text;
            _swapElapsed = 0.0;
            _swapping = true;
        }
        _glyph = glyph;
        _tone = tone;
        _glyphKind = effectiveGlyphKind;
        _shimmer = effectiveShimmer;

        if (effectiveGlyphKind == SmartFormFillStatusGlyphKind.CheckDraw)
        {
            _checkElapsed = 0.0;
            _checkAnimating = motion == ArcMotionLevel.Full;
            if (!_checkAnimating) _checkElapsed = SmartFormFillTokens.CheckDrawSeconds;
        }
        else
        {
            _checkAnimating = false;
        }
    }

    public bool Step(double dt, ArcMotionLevel motion)
    {
        bool changed = false;
        if (_swapping)
        {
            _swapElapsed += dt;
            if (_swapElapsed >= SwapIn)
            {
                _swapping = false;
                _prevText = string.Empty;
            }
            changed = true;
        }
        if (_glyphKind == SmartFormFillStatusGlyphKind.Spinner && motion != ArcMotionLevel.Off)
        {
            double speed = motion == ArcMotionLevel.Reduced ? 0.5 : 1.0;
            _spinAngleDeg = (_spinAngleDeg + dt * 360.0 * speed / SmartFormFillTokens.SpinnerTurnSeconds) % 360.0;
            changed = true;
        }
        if (_checkAnimating)
        {
            _checkElapsed += dt;
            if (_checkElapsed >= SmartFormFillTokens.CheckDrawSeconds)
            {
                _checkElapsed = SmartFormFillTokens.CheckDrawSeconds;
                _checkAnimating = false;
            }
            changed = true;
        }
        if (_shimmer && motion != ArcMotionLevel.Off)
        {
            double speed = motion == ArcMotionLevel.Reduced ? 0.5 : 1.0;
            _shimmerPhase = (_shimmerPhase + dt * speed / SmartFormFillTokens.ShimmerPeriodSeconds) % 1.0;
            changed = true;
        }
        return changed;
    }

    public void Paint(
        DrawingContext dc,
        TextEngine? engine,
        Size bounds,
        ArcDesignTokens tokens,
        AiGlyphCache icons,
        ArcMotionLevel motion)
    {
        if (bounds.Width <= 2f || bounds.Height <= 2f) return;

        bool twoLines = bounds.Height >= 36;
        if (twoLines != _twoLines)
        {
            _twoLines = twoLines;
            _curLayout = _prevLayout = null;
        }
        bool showGlyph = _tone != SmartFormFillStatusTone.Muted || _glyphKind == SmartFormFillStatusGlyphKind.Spinner;
        float gSize = showGlyph ? SmartFormFillTokens.StatusGlyphSize : 0f;
        float cy = bounds.Height * 0.5f;
        Color glyphColor = ResolveTone(tokens, _tone);

        // 1. Glyph
        if (_glyphKind == SmartFormFillStatusGlyphKind.Spinner)
        {
            float cx = gSize * 0.5f;
            float r = gSize * 0.42f;
            ArcSpecialAiParts.StrokeCircle(dc, cx, cy, r, SmartFormFillEasing.WithAlpha(glyphColor, 0.22f), s_trackStroke);
            const int segs = 10;
            float startRad = (float)(_spinAngleDeg * Math.PI / 180.0);
            float sweepRad = MathF.PI * 0.65f;
            Point prev = new(cx + MathF.Cos(startRad) * r, cy + MathF.Sin(startRad) * r);
            for (int i = 1; i <= segs; i++)
            {
                float ang = startRad + sweepRad * i / segs;
                Point cur = new(cx + MathF.Cos(ang) * r, cy + MathF.Sin(ang) * r);
                dc.DrawLine(prev, cur, glyphColor, s_arcStroke);
                prev = cur;
            }
        }
        else if (_glyphKind == SmartFormFillStatusGlyphKind.CheckDraw)
        {
            float cx = gSize * 0.5f;
            float r = gSize * 0.44f;
            ArcSpecialAiParts.StrokeCircle(dc, cx, cy, r, SmartFormFillEasing.WithAlpha(glyphColor, 0.30f), s_checkRingStroke);
            double p = SmartFormFillEasing.Standard(Math.Clamp(_checkElapsed / SmartFormFillTokens.CheckDrawSeconds, 0.0, 1.0));
            Point p0 = new(cx - r * 0.45f, cy + r * 0.02f);
            Point p1 = new(cx - r * 0.10f, cy + r * 0.38f);
            Point p2 = new(cx + r * 0.48f, cy - r * 0.32f);
            if (p <= 0.42)
            {
                float t = (float)(p / 0.42);
                dc.DrawLine(p0, new Point(p0.X + (p1.X - p0.X) * t, p0.Y + (p1.Y - p0.Y) * t), glyphColor, s_checkStroke);
            }
            else
            {
                dc.DrawLine(p0, p1, glyphColor, s_checkStroke);
                float t = (float)((p - 0.42) / 0.58);
                dc.DrawLine(p1, new Point(p1.X + (p2.X - p1.X) * t, p1.Y + (p2.Y - p1.Y) * t), glyphColor, s_checkStroke);
            }
        }
        else
        {
            icons.Draw(dc, _glyph, new Rect(0f, cy - gSize * 0.5f, gSize, gSize), glyphColor);
        }

        // 2. Text (crossfade + optional shimmer)
        if (engine is null) return;
        float textX = showGlyph ? gSize + 8f : 0f;
        float availW = MathF.Max(16f, bounds.Width - textX);
        dc.Save();
        dc.ClipRect(new Rect(0f, 0f, bounds.Width, bounds.Height));

        if (_swapping && !string.IsNullOrEmpty(_prevText))
        {
            double outP = Math.Clamp(_swapElapsed / SwapOut, 0.0, 1.0);
            float outAlpha = (float)(1.0 - EaseSwap(outP));
            if (outAlpha > 0.01f)
            {
                DrawTextLine(dc, engine, _prevText, textX, cy, availW, SmartFormFillEasing.WithAlpha(tokens.TextSecondary, outAlpha),
                    ref _prevLayout, ref _prevLayoutStr, ref _prevLayoutInk, ref _prevLayoutW);
            }
        }

        if (!string.IsNullOrEmpty(_text))
        {
            float inAlpha = 1f;
            float riseY = 0f;
            if (_swapping)
            {
                double inP = EaseSwap(Math.Clamp(_swapElapsed / SwapIn, 0.0, 1.0));
                inAlpha = (float)inP;
                riseY = !Contact && motion == ArcMotionLevel.Full ? SmartFormFillTokens.SwapRisePx * (1f - (float)inP) : 0f;
            }
            Color textColor = _shimmer
                ? SmartFormFillEasing.WithAlpha(tokens.TextMuted, inAlpha)
                : SmartFormFillEasing.WithAlpha(tokens.TextSecondary, inAlpha);
            DrawTextLine(dc, engine, _text, textX, cy + riseY, availW, textColor,
                ref _curLayout, ref _curLayoutStr, ref _curLayoutInk, ref _curLayoutW);

            if (_shimmer && _curLayout is not null)
            {
                float lw = _curLayout.Width;
                float bandW = MathF.Max(28f, lw * 0.35f);
                float bx = textX + (float)(_shimmerPhase * (lw + bandW)) - bandW;
                dc.Save();
                dc.ClipRect(new Rect(bx, 0f, bandW, bounds.Height));
                _curLayout.Paint(dc, new Point(textX, cy + riseY - _curLayout.Height * 0.5f), new Paint(SmartFormFillEasing.WithAlpha(tokens.Foreground, inAlpha)));
                dc.Restore();
            }
        }
        dc.Restore();
    }

    private bool _twoLines;

    private void DrawTextLine(
        DrawingContext dc,
        TextEngine engine,
        string text,
        float x,
        float cy,
        float availW,
        Color color,
        ref TextLayout? layout,
        ref string? cachedStr,
        ref uint cachedInk,
        ref float cachedW)
    {
        uint inkKey = SmartFormFillEasing.PackRgba(color);
        if (layout is null
            || !string.Equals(cachedStr, text, StringComparison.Ordinal)
            || cachedInk != inkKey
            || MathF.Abs(cachedW - availW) > 1f)
        {
            var para = new ParagraphStyle
            {
                TextStyle = new TextStyle
                {
                    FontFamilies = SmartFormFillTokens.UiFonts,
                    FontSize = SmartFormFillTokens.StatusFontSize,
                    FontWeight = FontWeight.Normal,
                    LineHeight = LineHeight.Pixels(18f),
                    Color = color,
                },
                WhiteSpace = _twoLines ? WhiteSpace.Normal : WhiteSpace.NoWrap,
                MaxLines = _twoLines ? 2 : 1,
                Ellipsis = "…",
            };
            layout = engine.CreateLayout(text, para, availW);
            cachedStr = text;
            cachedInk = inkKey;
            cachedW = availW;
        }
        layout.Paint(dc, new Point(x, cy - layout.Height * 0.5f), new Paint(color));
    }

    private static Color ResolveTone(ArcDesignTokens tokens, SmartFormFillStatusTone tone) => tone switch
    {
        SmartFormFillStatusTone.Accent => tokens.Accent,
        SmartFormFillStatusTone.Success => tokens.Success,
        SmartFormFillStatusTone.Warning => tokens.Warning,
        SmartFormFillStatusTone.Danger => tokens.Danger,
        _ => tokens.TextMuted,
    };
}

/// <summary>
/// Retained button content surface (icon or spinner + label) so Fill/Stop and Submit/Saving/Saved
/// buttons animate smoothly with 0 DOM rebuilds.
/// </summary>
internal sealed class SmartFormFillButtonSurfaceEngine
{
    private static readonly Stroke s_trackStroke = new(1.5f, StrokeCap.Round, StrokeJoin.Round);
    private static readonly Stroke s_arcStroke = new(1.65f, StrokeCap.Round, StrokeJoin.Round);

    private string _label = string.Empty;
    private SvgDocument? _icon;
    private bool _spinning;
    private double _spinAngleDeg;
    private TextLayout? _layout;
    private string? _cachedStr;
    private uint _cachedInk;

    public bool IsAnimating => _spinning;

    public void SetState(string label, SvgDocument? icon, bool spinning, ArcMotionLevel motion)
    {
        _label = label ?? string.Empty;
        _icon = icon;
        _spinning = spinning && motion != ArcMotionLevel.Off;
    }

    public bool Step(double dt, ArcMotionLevel motion)
    {
        if (!_spinning || motion == ArcMotionLevel.Off) return false;
        double speed = motion == ArcMotionLevel.Reduced ? 0.5 : 1.0;
        _spinAngleDeg = (_spinAngleDeg + dt * 360.0 * speed / SmartFormFillTokens.SpinnerTurnSeconds) % 360.0;
        return true;
    }

    public void Paint(
        DrawingContext dc,
        TextEngine? engine,
        Size bounds,
        Color foreground,
        AiGlyphCache icons)
    {
        if (bounds.Width <= 2f || bounds.Height <= 2f) return;

        float iconSize = _icon is null && !_spinning ? 0f : 13f;
        float gap = iconSize == 0f ? 0f : 5f;
        float cy = bounds.Height * 0.5f;
        float textW = 0f;
        float textH = 12f;

        if (engine is not null && _label.Length > 0)
        {
            uint inkKey = SmartFormFillEasing.PackRgba(foreground);
            if (_layout is null || !string.Equals(_cachedStr, _label, StringComparison.Ordinal) || _cachedInk != inkKey)
            {
                var para = new ParagraphStyle
                {
                    TextStyle = new TextStyle
                    {
                        FontFamilies = SmartFormFillTokens.UiFonts,
                        FontSize = bounds.Width > 60f ? 13f : 12f,
                        FontWeight = FontWeight.Medium,
                        Color = foreground,
                    },
                    WhiteSpace = WhiteSpace.NoWrap,
                };
                _layout = engine.CreateLayout(_label, para, MathF.Max(16f, bounds.Width - iconSize - gap));
                _cachedStr = _label;
                _cachedInk = inkKey;
            }
            textW = _layout.Width;
            textH = _layout.Height;
        }

        float totalW = iconSize + (textW > 0f ? gap + textW : 0f);
        float sx = MathF.Max(0f, (bounds.Width - totalW) * 0.5f);

        if (_spinning)
        {
            float cx = sx + iconSize * 0.5f;
            float r = iconSize * 0.40f;
            ArcSpecialAiParts.StrokeCircle(dc, cx, cy, r, SmartFormFillEasing.WithAlpha(foreground, 0.25f), s_trackStroke);
            const int segs = 8;
            float startRad = (float)(_spinAngleDeg * Math.PI / 180.0);
            float sweepRad = MathF.PI * 0.65f;
            Point prev = new(cx + MathF.Cos(startRad) * r, cy + MathF.Sin(startRad) * r);
            for (int i = 1; i <= segs; i++)
            {
                float ang = startRad + sweepRad * i / segs;
                Point cur = new(cx + MathF.Cos(ang) * r, cy + MathF.Sin(ang) * r);
                dc.DrawLine(prev, cur, foreground, s_arcStroke);
                prev = cur;
            }
        }
        else if (_icon is not null)
        {
            icons.Draw(dc, _icon, new Rect(sx, cy - iconSize * 0.5f, iconSize, iconSize), foreground);
        }

        if (_layout is not null)
        {
            _layout.Paint(dc, new Point(sx + iconSize + gap, cy - textH * 0.5f), new Paint(foreground));
        }
    }
}
