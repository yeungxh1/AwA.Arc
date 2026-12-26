using System;
using System.Collections.Generic;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using AwAUI.Text;
using AwAUI.UI;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// Retained <see cref="DrawingSurface"/> engine for the interactive timeline / waveform scrubber,
/// live tabular elapsed &amp; total/remaining time readouts, hover timestamp preview tooltip,
/// shimmering preparing indicator, and error banner — all painted with 0 DOM rebuilds per frame.
/// </summary>
internal sealed class SpeechPlayerScrubberEngine
{
    private const int WaveBarCount = 36;
    private const double EmphasisSpeed = 6.25; // ~160ms Fast tween
    private const double ShimmerPeriod = 1.5;

    private static readonly string[] s_uiFonts = ["Geist", "Inter", "SF Pro Text", "SF Pro Display", "Segoe UI", "system-ui", "sans-serif"];
    private static readonly Stroke s_focusStroke = new(2f, StrokeCap.Round, StrokeJoin.Round);
    private static readonly Stroke s_alertStroke = new(1.6f, StrokeCap.Round, StrokeJoin.Round);
    private static readonly Stroke s_tooltipStroke = new(1f, StrokeCap.Round, StrokeJoin.Round);

    private readonly float[] _waveBars = new float[WaveBarCount];
    private Dictionary<string, TextLayout>? _timeLayouts;
    private Dictionary<string, TextLayout>? _tooltipLayouts;

    private TextEngine? _textEngine;
    private string _cachedPrepText = string.Empty;
    private TextLayout? _cachedPrepLayout;
    private string _cachedErrorText = string.Empty;
    private TextLayout? _cachedErrorLayout;
    private float _cachedErrorWidth = -1f;

    // Live state
    private SpeechPlayerState _state = SpeechPlayerState.Idle;
    private SpeechScrubberStyle _style = SpeechScrubberStyle.Waveform;
    private double _seconds;
    private double _duration;
    private long _shownElapsedSec = -1;
    private long _shownTotalSec = -1;
    private bool _showRemaining;
    private bool _isNarrow;
    private string _elapsedText = "0:00";
    private string _totalText = "0:00";
    private string _preparingText = "Preparing voice";
    private string _errorText = string.Empty;

    // Interactive hover/drag/focus state
    private bool _isHovered;
    private bool _isFocused;
    private bool _isDragging;
    private double _hoverFraction;
    private bool _hasHoverFraction;
    private double _emphasis;
    private double _hoverAlpha;
    private double _wavePhase;
    private double _shimmerPhase;

    // Cached geometry for hit-testing
    private Rect _lastBounds;
    private Rect _trackRect;
    private Rect _rightTimeRect;

    public SpeechPlayerScrubberEngine()
    {
        SeedWaveform("default");
    }

    public double Fraction => _duration > 0.0 ? Math.Clamp(_seconds / _duration, 0.0, 1.0) : 0.0;
    public double Seconds => _seconds;
    public double TotalSeconds => _duration;
    public double Emphasis => _emphasis;
    public bool IsDragging => _isDragging;
    public bool IsHovered => _isHovered;
    public bool IsFocused => _isFocused;
    public bool HasHoverPreview => (_isHovered || _isDragging) && _hasHoverFraction && _duration > 0.0 && _state is not (SpeechPlayerState.Preparing or SpeechPlayerState.Failed);
    public double HoverFraction => _hoverFraction;
    public double HoverPreviewSeconds => _hoverFraction * _duration;
    public string ElapsedText => _elapsedText;
    public string TotalText => _totalText;
    public bool ShowRemaining => _showRemaining;
    public string PreparingText => _preparingText;
    public string ErrorText => _errorText;
    public bool IsShimmering => _state == SpeechPlayerState.Preparing;

    /// <summary>Generates a deterministic speech-cadence waveform profile from the reply text.</summary>
    public void SeedWaveform(string? text)
    {
        uint seed = 2166136261u;
        if (!string.IsNullOrEmpty(text))
        {
            for (int i = 0; i < text.Length; i++)
            {
                seed ^= text[i];
                seed *= 16777619u;
            }
        }
        if (seed == 0u) seed = 0x9E3779B9u;

        for (int i = 0; i < WaveBarCount; i++)
        {
            seed ^= seed << 13;
            seed ^= seed >> 17;
            seed ^= seed << 5;
            float rnd = (seed & 0xFFFFu) / 65535f;

            // Natural syllable / phrase contour envelope
            float u = (float)i / (WaveBarCount - 1);
            float phrase = 0.55f + 0.35f * MathF.Sin(u * MathF.PI * 3.2f + 0.4f);
            float taper = MathF.Sin(Math.Clamp(u, 0.02f, 0.98f) * MathF.PI);
            float cadence = 0.28f + 0.52f * rnd * phrase + 0.20f * MathF.Sqrt(MathF.Max(0f, taper));
            // Subtle breath dips at phrase boundaries
            if (i == 11 || i == 23) cadence *= 0.48f;
            _waveBars[i] = Math.Clamp(cadence, 0.20f, 1.0f);
        }
    }

    public void SetState(
        SpeechPlayerState state,
        SpeechScrubberStyle style,
        bool isNarrow,
        bool showRemaining,
        string preparingText,
        string errorText)
    {
        _state = state;
        _style = style;
        _isNarrow = isNarrow;
        if (_showRemaining != showRemaining)
        {
            _showRemaining = showRemaining;
            _shownElapsedSec = -1;
            _shownTotalSec = -1;
        }
        if (!string.Equals(_preparingText, preparingText, StringComparison.Ordinal))
        {
            _preparingText = preparingText;
            _cachedPrepLayout = null;
        }
        if (!string.Equals(_errorText, errorText, StringComparison.Ordinal))
        {
            _errorText = errorText;
            _cachedErrorLayout = null;
        }
        SyncTimes(_seconds, _duration, force: true);
    }

    /// <summary>Updates playback position and length; formats clock strings only when whole seconds change.</summary>
    public void SyncTimes(double seconds, double duration, bool force = false)
    {
        _seconds = Math.Clamp(double.IsFinite(seconds) ? seconds : 0.0, 0.0, Math.Max(0.0, double.IsFinite(duration) ? duration : 0.0));
        _duration = Math.Max(0.0, double.IsFinite(duration) ? duration : 0.0);

        long wholeElapsed = (long)Math.Floor(_seconds + 1e-6);
        long wholeTotal = (long)Math.Floor(_duration + 1e-6);
        if (!force && wholeElapsed == _shownElapsedSec && wholeTotal == _shownTotalSec)
        {
            return;
        }
        _shownElapsedSec = wholeElapsed;
        _shownTotalSec = wholeTotal;
        _elapsedText = SpeechPlayerText.Clock(_seconds);
        _totalText = _showRemaining
            ? SpeechPlayerText.RemainingClock(_seconds, _duration)
            : SpeechPlayerText.Clock(_duration);
    }

    public bool ToggleRemaining()
    {
        _showRemaining = !_showRemaining;
        SyncTimes(_seconds, _duration, force: true);
        return _showRemaining;
    }

    public void SetHovered(bool hovered)
    {
        _isHovered = hovered;
        if (!hovered && !_isDragging)
        {
            _hasHoverFraction = false;
        }
    }

    public void SetFocused(bool focused) => _isFocused = focused;

    public void SetDragging(bool dragging)
    {
        _isDragging = dragging;
        if (!dragging && !_isHovered)
        {
            _hasHoverFraction = false;
        }
    }

    public void SetHoverPoint(float localX)
    {
        _hoverFraction = FractionAt(localX);
        _hasHoverFraction = true;
    }

    /// <summary>True if <paramref name="localX"/> lands on the right total/remaining time readout.</summary>
    public bool IsPointOnTotalTime(float localX)
    {
        return !_isNarrow
            && _state is not (SpeechPlayerState.Preparing or SpeechPlayerState.Failed)
            && _rightTimeRect.Width > 0f
            && localX >= _rightTimeRect.Left;
    }

    /// <summary>Maps surface-local X to timeline fraction (0..1) along the scrubber track.</summary>
    public double FractionAt(float localX)
    {
        float inset = SpeechPlayerTokens.ThumbSize * 0.5f;
        float left = _trackRect.Width > 0f ? _trackRect.Left + inset : inset;
        float width = _trackRect.Width > 0f
            ? MathF.Max(1f, _trackRect.Width - inset * 2f)
            : MathF.Max(1f, _lastBounds.Width - inset * 2f);
        return Math.Clamp((localX - left) / width, 0.0, 1.0);
    }

    public bool NeedsFrames(ArcMotionLevel motionLevel)
    {
        if (motionLevel == ArcMotionLevel.Off)
        {
            return false;
        }
        if (_state == SpeechPlayerState.Preparing)
        {
            return true;
        }
        if (_state == SpeechPlayerState.Playing && _style == SpeechScrubberStyle.Waveform && motionLevel == ArcMotionLevel.Full)
        {
            return true;
        }
        double targetEmphasis = (_isHovered || _isFocused || _isDragging) ? 1.0 : 0.0;
        if (Math.Abs(_emphasis - targetEmphasis) > 0.002)
        {
            return true;
        }
        double targetHover = HasHoverPreview ? 1.0 : 0.0;
        if (Math.Abs(_hoverAlpha - targetHover) > 0.002)
        {
            return true;
        }
        return false;
    }

    public bool Step(double dt, ArcMotionLevel motionLevel)
    {
        double targetEmphasis = (_isHovered || _isFocused || _isDragging) ? 1.0 : 0.0;
        double targetHover = HasHoverPreview ? 1.0 : 0.0;

        if (motionLevel == ArcMotionLevel.Off)
        {
            bool changed = Math.Abs(_emphasis - targetEmphasis) > 0.0001 || Math.Abs(_hoverAlpha - targetHover) > 0.0001;
            _emphasis = targetEmphasis;
            _hoverAlpha = targetHover;
            return changed;
        }

        double clamped = Math.Clamp(dt, 0.0, 0.1);
        bool dirty = false;

        if (Math.Abs(_emphasis - targetEmphasis) > 0.0005)
        {
            double step = clamped * EmphasisSpeed;
            _emphasis = _emphasis < targetEmphasis
                ? Math.Min(targetEmphasis, _emphasis + step)
                : Math.Max(targetEmphasis, _emphasis - step);
            dirty = true;
        }
        else if (_emphasis != targetEmphasis)
        {
            _emphasis = targetEmphasis;
            dirty = true;
        }

        if (Math.Abs(_hoverAlpha - targetHover) > 0.0005)
        {
            double step = clamped * 8.0;
            _hoverAlpha = _hoverAlpha < targetHover
                ? Math.Min(targetHover, _hoverAlpha + step)
                : Math.Max(targetHover, _hoverAlpha - step);
            dirty = true;
        }
        else if (_hoverAlpha != targetHover)
        {
            _hoverAlpha = targetHover;
            dirty = true;
        }

        if (_state == SpeechPlayerState.Playing && _style == SpeechScrubberStyle.Waveform && motionLevel == ArcMotionLevel.Full)
        {
            _wavePhase = (_wavePhase + clamped * 6.5) % (Math.PI * 200.0);
            dirty = true;
        }

        if (_state == SpeechPlayerState.Preparing)
        {
            _shimmerPhase = (_shimmerPhase + clamped / ShimmerPeriod) % 1.0;
            dirty = true;
        }

        return dirty;
    }

    public Size Measure(DrawingSurfaceMeasureContext ctx)
    {
        float w = float.IsFinite(ctx.AvailableWidth) && ctx.AvailableWidth > 40f ? ctx.AvailableWidth : 240f;
        return new Size(w, SpeechPlayerTokens.ScrubberHeight);
    }

    public void Paint(
        DrawingContext dc,
        TextEngine engine,
        Rect bounds,
        ArcDesignTokens tokens,
        SpeechPlayerTokens sTokens,
        ArcMotionLevel motionLevel)
    {
        EnsureEngine(engine);
        _lastBounds = bounds;

        if (_state == SpeechPlayerState.Preparing)
        {
            PaintPreparing(dc, engine, bounds, tokens, sTokens, motionLevel);
            return;
        }
        if (_state == SpeechPlayerState.Failed)
        {
            PaintFailure(dc, engine, bounds, tokens);
            return;
        }

        PaintTimeline(dc, engine, bounds, tokens, sTokens, motionLevel);
    }

    private void PaintTimeline(
        DrawingContext dc,
        TextEngine engine,
        Rect bounds,
        ArcDesignTokens tokens,
        SpeechPlayerTokens sTokens,
        ArcMotionLevel motionLevel)
    {
        float timeW = SpeechPlayerTokens.TimeMinWidth;
        float rightW = _isNarrow ? 0f : (_showRemaining ? timeW + 6f : timeW);
        float gap = 6f;

        float elapsedLeft = bounds.X;
        float trackLeft = elapsedLeft + timeW + gap;
        float trackRight = _isNarrow ? bounds.Right - 2f : bounds.Right - rightW - gap;
        float trackW = MathF.Max(16f, trackRight - trackLeft);

        _trackRect = new Rect(trackLeft, bounds.Y, trackW, bounds.Height);
        _rightTimeRect = _isNarrow ? Rect.Empty : new Rect(bounds.Right - rightW, bounds.Y, rightW, bounds.Height);

        var timePaint = new Paint(tokens.TextSecondary);

        // 1. Left Elapsed Time (right-aligned)
        var elapsedLayout = GetTimeLayout(engine, _elapsedText);
        float elapsedX = elapsedLeft + MathF.Max(0f, timeW - elapsedLayout.Width);
        float elapsedY = bounds.Y + (bounds.Height - elapsedLayout.Height) * 0.5f;
        elapsedLayout.Paint(dc, new Point(elapsedX, elapsedY), timePaint);

        // 2. Right Total/Remaining Time (left-aligned, hidden on narrow width < 440px)
        if (!_isNarrow)
        {
            var totalLayout = GetTimeLayout(engine, _totalText);
            float totalY = bounds.Y + (bounds.Height - totalLayout.Height) * 0.5f;
            totalLayout.Paint(dc, new Point(_rightTimeRect.X, totalY), timePaint);
        }

        // 3. Center Scrubber (Waveform or minimal official Track)
        float inset = SpeechPlayerTokens.ThumbSize * 0.5f;
        float innerLeft = trackLeft + inset;
        float innerWidth = MathF.Max(4f, trackW - inset * 2f);
        float midY = bounds.Y + bounds.Height * 0.5f;
        float fraction = (float)Fraction;
        float emphasis = (float)Math.Clamp(_emphasis, 0.0, 1.0);
        float playX = innerLeft + innerWidth * fraction;

        if (_style == SpeechScrubberStyle.Waveform)
        {
            PaintWaveformScrubber(dc, innerLeft, innerWidth, midY, bounds.Height, fraction, emphasis, playX, tokens, sTokens, motionLevel);
        }
        else
        {
            PaintTrackScrubber(dc, innerLeft, innerWidth, midY, fraction, emphasis, playX, tokens, sTokens);
        }

        // 4. Keyboard focus ring
        if (_isFocused)
        {
            float ringH = SpeechPlayerTokens.ThumbSize + 8f;
            var ring = new Rect(trackLeft - 2f, midY - ringH * 0.5f, trackW + 4f, ringH);
            dc.StrokeRoundRect(new RoundRect(ring, ringH * 0.5f), tokens.FocusRing, s_focusStroke);
        }

        // 5. Floating Hover / Scrub Timestamp Preview Tooltip
        if (_hoverAlpha > 0.01 && _hasHoverFraction && _duration > 0.0)
        {
            PaintHoverTooltip(dc, engine, bounds, innerLeft, innerWidth, tokens, sTokens);
        }
    }

    private void PaintWaveformScrubber(
        DrawingContext dc,
        float innerLeft,
        float innerWidth,
        float midY,
        float totalHeight,
        float fraction,
        float emphasis,
        float playX,
        ArcDesignTokens tokens,
        SpeechPlayerTokens sTokens,
        ArcMotionLevel motionLevel)
    {
        // Subtle baseline track
        float baseH = 1.5f;
        dc.FillRoundRect(
            new RoundRect(new Rect(innerLeft, midY - baseH * 0.5f, innerWidth, baseH), baseH * 0.5f),
            ArcSpecialAiParts.WithAlpha(sTokens.WaveUnplayed, 0.35f));

        // Choose bar count cleanly so bars stay crisp even at narrow widths
        int count = Math.Clamp((int)MathF.Floor((innerWidth + 2f) / 5f), 12, WaveBarCount);
        float gap = 2f;
        float barW = MathF.Max(2f, (innerWidth - gap * (count - 1)) / count);
        float maxBarH = MathF.Max(10f, totalHeight - 8f) * (0.90f + 0.10f * emphasis);
        bool animateWave = _state == SpeechPlayerState.Playing && motionLevel == ArcMotionLevel.Full;
        float hoverFrac = (float)_hoverFraction;
        bool showHoverAhead = (_isHovered || _isDragging) && _hasHoverFraction && hoverFrac > fraction;

        for (int i = 0; i < count; i++)
        {
            float barFrac = count > 1 ? (float)i / (count - 1) : 0f;
            int sampleIdx = (int)MathF.Round(barFrac * (WaveBarCount - 1));
            float amp = _waveBars[Math.Clamp(sampleIdx, 0, WaveBarCount - 1)];

            bool played = barFrac <= fraction + 0.002f && fraction > 0.001f;
            bool hoverGhost = !played && showHoverAhead && barFrac <= hoverFrac + 0.002f;

            if (animateWave && played)
            {
                float distFromHead = MathF.Abs(fraction - barFrac);
                float headBoost = MathF.Max(0f, 1f - distFromHead * 5f);
                float pulse = (0.05f + 0.14f * headBoost) * MathF.Sin((float)_wavePhase + i * 0.55f);
                amp = Math.Clamp(amp + pulse, 0.18f, 1.0f);
            }

            float bh = MathF.Max(3f, amp * maxBarH);
            float x = innerLeft + i * (barW + gap);
            var barRect = new Rect(x, midY - bh * 0.5f, barW, bh);
            Color fill = played
                ? tokens.Accent
                : hoverGhost
                    ? sTokens.WaveHoverGhost
                    : sTokens.WaveUnplayed;
            dc.FillRoundRect(new RoundRect(barRect, barW * 0.5f), fill);
        }

        // Smooth playhead thumb when hovered, focused, or dragging
        float thumbR = (SpeechPlayerTokens.ThumbSize * 0.5f) * emphasis;
        if (thumbR > 0.35f)
        {
            ArcSpecialAiParts.DrawCircle(dc, playX, midY, thumbR + 1.5f, tokens.Surface);
            ArcSpecialAiParts.DrawCircle(dc, playX, midY, thumbR, tokens.Accent);
        }
    }

    private void PaintTrackScrubber(
        DrawingContext dc,
        float innerLeft,
        float innerWidth,
        float midY,
        float fraction,
        float emphasis,
        float playX,
        ArcDesignTokens tokens,
        SpeechPlayerTokens sTokens)
    {
        float thickness = SpeechPlayerTokens.TrackThickness
            + (SpeechPlayerTokens.TrackActiveThickness - SpeechPlayerTokens.TrackThickness) * emphasis;
        float top = midY - thickness * 0.5f;
        float radius = thickness * 0.5f;

        // Track background
        dc.FillRoundRect(new RoundRect(new Rect(innerLeft, top, innerWidth, thickness), radius), tokens.ControlTrack);

        // Hover-ahead preview fill
        if ((_isHovered || _isDragging) && _hasHoverFraction && _hoverFraction > fraction)
        {
            float hoverW = MathF.Max(thickness, innerWidth * (float)_hoverFraction);
            dc.FillRoundRect(new RoundRect(new Rect(innerLeft, top, hoverW, thickness), radius), sTokens.WaveHoverGhost);
        }

        // Played Accent fill
        if (fraction > 0.0005f)
        {
            float fillW = MathF.Max(thickness, playX - innerLeft);
            dc.FillRoundRect(new RoundRect(new Rect(innerLeft, top, fillW, thickness), radius), tokens.Accent);
        }

        // Accent thumb scaling in with emphasis
        float thumbR = (SpeechPlayerTokens.ThumbSize * 0.5f) * emphasis;
        if (thumbR > 0.25f)
        {
            ArcSpecialAiParts.DrawCircle(dc, playX, midY, thumbR, tokens.Accent);
        }
    }

    private void PaintHoverTooltip(
        DrawingContext dc,
        TextEngine engine,
        Rect bounds,
        float innerLeft,
        float innerWidth,
        ArcDesignTokens tokens,
        SpeechPlayerTokens sTokens)
    {
        double hoverSec = Math.Clamp(_hoverFraction * _duration, 0.0, _duration);
        string preview = SpeechPlayerText.Clock(hoverSec);
        var layout = GetTooltipLayout(engine, preview);

        float alpha = (float)Math.Clamp(_hoverAlpha, 0.0, 1.0);
        float padX = 6f;
        float padY = 2.5f;
        float pillW = layout.Width + padX * 2f;
        float pillH = layout.Height + padY * 2f;

        float targetX = innerLeft + innerWidth * (float)_hoverFraction;
        float pillX = Math.Clamp(targetX - pillW * 0.5f, bounds.X, MathF.Max(bounds.X, bounds.Right - pillW));
        float pillY = bounds.Y - pillH - 2f;
        var pillRect = new Rect(pillX, pillY, pillW, pillH);
        var rr = new RoundRect(pillRect, 5f);

        dc.FillRoundRect(rr, ArcSpecialAiParts.WithAlpha(sTokens.TooltipBackground, sTokens.TooltipBackground.A * alpha));
        dc.StrokeRoundRect(rr, ArcSpecialAiParts.WithAlpha(sTokens.TooltipBorder, sTokens.TooltipBorder.A * alpha), s_tooltipStroke);

        var fg = ArcSpecialAiParts.WithAlpha(sTokens.TooltipForeground, sTokens.TooltipForeground.A * alpha);
        layout.Paint(dc, new Point(pillX + padX, pillY + padY), new Paint(fg));
    }

    private void PaintPreparing(
        DrawingContext dc,
        TextEngine engine,
        Rect bounds,
        ArcDesignTokens tokens,
        SpeechPlayerTokens sTokens,
        ArcMotionLevel motionLevel)
    {
        if (_cachedPrepLayout is null || !string.Equals(_cachedPrepText, _preparingText, StringComparison.Ordinal))
        {
            _cachedPrepText = _preparingText;
            _cachedPrepLayout = CreateDockTextLayout(engine, _preparingText, SpeechPlayerTokens.DockFontSize, FontWeight.Normal, float.PositiveInfinity);
        }

        float ty = bounds.Y + (bounds.Height - _cachedPrepLayout.Height) * 0.5f;
        if (motionLevel == ArcMotionLevel.Off)
        {
            _cachedPrepLayout.Paint(dc, new Point(bounds.X, ty), new Paint(tokens.TextSecondary));
            return;
        }

        // Base muted pass
        _cachedPrepLayout.Paint(dc, new Point(bounds.X, ty), new Paint(sTokens.ShimmerMuted));

        // Sweeping clipped bright shimmer band
        float textW = MathF.Max(40f, _cachedPrepLayout.Width);
        float bandW = MathF.Max(34f, textW * 0.34f);
        float sweepX = bounds.X - bandW + (textW + bandW * 2f) * (float)_shimmerPhase;
        dc.Save();
        dc.ClipRect(new Rect(sweepX, bounds.Y, bandW, bounds.Height));
        _cachedPrepLayout.Paint(dc, new Point(bounds.X, ty), new Paint(sTokens.ShimmerBright));
        dc.Restore();
    }

    private void PaintFailure(
        DrawingContext dc,
        TextEngine engine,
        Rect bounds,
        ArcDesignTokens tokens)
    {
        float midY = bounds.Y + bounds.Height * 0.5f;
        float iconR = 6.2f;
        float cx = bounds.X + iconR + 1f;
        // CircleAlert glyph
        ArcSpecialAiParts.StrokeCircle(dc, cx, midY, iconR, tokens.Danger, s_alertStroke);
        dc.DrawLine(new Point(cx, midY - 2.8f), new Point(cx, midY + 0.6f), tokens.Danger, s_alertStroke);
        ArcSpecialAiParts.DrawCircle(dc, cx, midY + 3.0f, 0.9f, tokens.Danger);

        float textX = cx + iconR + 6f;
        float availW = MathF.Max(40f, bounds.Right - textX);
        if (_cachedErrorLayout is null
            || !string.Equals(_cachedErrorText, _errorText, StringComparison.Ordinal)
            || MathF.Abs(_cachedErrorWidth - availW) > 1f)
        {
            _cachedErrorText = _errorText;
            _cachedErrorWidth = availW;
            _cachedErrorLayout = CreateDockTextLayout(engine, _errorText, SpeechPlayerTokens.DockFontSize, FontWeight.Normal, availW);
        }

        float ty = bounds.Y + (bounds.Height - _cachedErrorLayout.Height) * 0.5f;
        dc.Save();
        dc.ClipRect(new Rect(textX, bounds.Y, availW, bounds.Height));
        _cachedErrorLayout.Paint(dc, new Point(textX, ty), new Paint(tokens.TextSecondary));
        dc.Restore();
    }

    private void EnsureEngine(TextEngine engine)
    {
        if (!ReferenceEquals(_textEngine, engine))
        {
            _textEngine = engine;
            _timeLayouts?.Clear();
            _tooltipLayouts?.Clear();
            _cachedPrepLayout = null;
            _cachedErrorLayout = null;
        }
    }

    private TextLayout GetTimeLayout(TextEngine engine, string text)
    {
        var layouts = _timeLayouts ??= new Dictionary<string, TextLayout>(128);
        if (layouts.TryGetValue(text, out var cached))
        {
            return cached;
        }
        if (layouts.Count > 128)
        {
            layouts.Clear();
        }
        var layout = CreateDockTextLayout(engine, text, SpeechPlayerTokens.TimeFontSize, FontWeight.Normal, float.PositiveInfinity);
        layouts[text] = layout;
        return layout;
    }

    private TextLayout GetTooltipLayout(TextEngine engine, string text)
    {
        var layouts = _tooltipLayouts ??= new Dictionary<string, TextLayout>(128);
        if (layouts.TryGetValue(text, out var cached))
        {
            return cached;
        }
        if (layouts.Count > 128)
        {
            layouts.Clear();
        }
        var layout = CreateDockTextLayout(engine, text, 10.5f, FontWeight.SemiBold, float.PositiveInfinity);
        layouts[text] = layout;
        return layout;
    }

    private static TextLayout CreateDockTextLayout(TextEngine engine, string text, float fontSize, FontWeight weight, float maxWidth)
    {
        var style = new ParagraphStyle
        {
            TextStyle = new TextStyle
            {
                FontFamilies = s_uiFonts,
                FontSize = fontSize,
                FontWeight = weight,
                Color = Color.Black,
            },
            TextAlign = TextAlign.Start,
            MaxLines = 1,
            WhiteSpace = WhiteSpace.NoWrap,
        };
        return engine.CreateLayout(text, style, maxWidth);
    }
}
