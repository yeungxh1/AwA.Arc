using System;
using System.Collections.Generic;
using System.Numerics;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using AwAUI.Text;

namespace AwA.Arc.Special.Ai;

/// <summary>Which face the morphing pill slot displays.</summary>
internal enum DictationPillFace
{
    Mic = 0,
    Recording = 1,
    Retry = 2,
}

/// <summary>
/// Retained <see cref="DrawingSurface"/> engine for the right-anchored morphing dictation pill
/// (<see cref="DictationButton"/> and <see cref="DictationControl"/>):
/// <list type="bullet">
/// <item>Critically damped 0.24 s width spring (<see cref="WidthSpring"/>) morphing 36 px Mic ↔ 216 px Recording pill ↔ Retry pill, anchored right so Mic transforms smoothly into Insert in place.</item>
/// <item>Face crossfade (100 ms out, 160 ms in) and pill background fill fade.</item>
/// <item>Subtle pulsing recording ring while listening (honors Full / Reduced / Off motion).</item>
/// <item>Embedded zero-allocation <see cref="DictationWaveformEngine"/> (60 ms traveling ring buffer).</item>
/// <item>Cached tabular <see cref="TextLayout"/> elapsed timer (<c>0:00</c>, <c>1:05</c>) with 0 DOM rebuilds.</item>
/// <item>Zero-allocation rotating 2 px transcribing spinner on the Insert button during <see cref="DictationStatus.Processing"/>.</item>
/// </list>
/// </summary>
internal sealed class DictationPillEngine
{
    /// <summary>Critically damped 240 ms width spring matching <c>DictationPill.WidthSpring</c> 1:1.</summary>
    internal static readonly SpringSpec WidthSpring = SpringSpec.FromVisual(0.24, 0.0);

    /// <summary>Face fade-out duration (100 ms).</summary>
    internal const double FadeOutSeconds = 0.10;

    /// <summary>Face fade-in duration (160 ms).</summary>
    internal const double FadeInSeconds = 0.16;

    /// <summary>Spinner angular velocity (~1.15 rotations/second).</summary>
    private const double SpinnerRadPerSec = Math.PI * 2.3;

    private static readonly string[] s_uiFonts = ["Geist", "Inter", "SF Pro Text", "SF Pro Display", "Segoe UI", "system-ui", "sans-serif"];
    private static readonly Stroke s_iconStroke = new(1.75f, StrokeCap.Round, StrokeJoin.Round);
    private static readonly Stroke s_ringStroke = new(1.5f, StrokeCap.Round, StrokeJoin.Round);

    private readonly DictationWaveformEngine _waveform = new();
    private Dictionary<string, TextLayout>? _timerLayouts;
    private TextEngine? _textEngine;
    private string _cachedRetryText = string.Empty;
    private TextLayout? _cachedRetryLayout;

    // Width spring state
    private double _widthCurrent = DictationTokens.ButtonSize;
    private double _widthTarget = DictationTokens.ButtonSize;
    private double _widthOffset;
    private double _widthVelocity;
    private double _widthSpringTime;
    private bool _widthMoving;
    private bool _initialized;

    // Face & fill opacities (0..1)
    private DictationPillFace _activeFace = DictationPillFace.Mic;
    private double _fillOpacity;
    private double _fillTarget;
    private double _micOpacity = 1.0;
    private double _recordingOpacity;
    private double _retryOpacity;

    // Recording pulse & transcribing spinner phase
    private double _pulsePhase;
    private double _spinnerAngle;
    private double _busyMix; // 0 = check glyph, 1 = transcribing spinner
    private bool _isProcessing;
    private bool _isListening;
    private bool _isNotAllowed;

    // Elapsed timer text (updated on whole-second changes; 0 DOM rebuilds)
    private long _shownSeconds = -1;
    private string _timerText = "0:00";
    private string _retryText = "Try again";
    private float _retryWidth = 112f;

    // Pointer hover/press states for individual sub-buttons (0 DOM rebuilds)
    public bool Composer { get; set; }
    public float RecordingWidth { get; set; } = DictationTokens.PillWidth;
    public float RestWidth => Composer ? 44f : DictationTokens.ButtonSize;
    public bool MicHovered { get; set; }
    public bool MicPressed { get; set; }
    public bool CancelHovered { get; set; }
    public bool CancelPressed { get; set; }
    public bool InsertHovered { get; set; }
    public bool InsertPressed { get; set; }
    public bool RetryHovered { get; set; }
    public bool RetryPressed { get; set; }
    public bool Disabled { get; set; }

    public DictationWaveformEngine Waveform => _waveform;
    public DictationPillFace ActiveFace => _activeFace;
    public double CurrentWidth => _widthCurrent;
    public double TargetWidth => _widthTarget;
    public bool IsMoving => _widthMoving;
    public double FillOpacity => _fillOpacity;
    public string TimerText => _timerText;
    public float RetryWidth => _retryWidth;
    public double SpinnerAngle => _spinnerAngle;

    /// <summary>Synchronizes discrete state (status, error, labels, motion level).</summary>
    public void SyncState(
        DictationStatus status,
        DictationErrorCode? error,
        DictationButtonLabels labels,
        TimeSpan elapsed,
        ArcMotionLevel motionLevel,
        bool instant)
    {
        bool listening = status == DictationStatus.Listening;
        bool processing = status == DictationStatus.Processing;
        bool active = status is DictationStatus.Starting or DictationStatus.Listening or DictationStatus.Processing;
        bool failed = status is DictationStatus.Denied or DictationStatus.Error;

        _isListening = listening;
        _isProcessing = processing;
        _isNotAllowed = error == DictationErrorCode.NotAllowed;
        _waveform.IsLive = listening;

        if (!string.Equals(_retryText, labels.TryAgain, StringComparison.Ordinal))
        {
            _retryText = labels.TryAgain;
            _cachedRetryLayout = null;
            // Conservative width estimate before first TextEngine measure
            _retryWidth = MathF.Max(88f, DictationTokens.RetryPadLeft + DictationTokens.PillIconSize + DictationTokens.RetryGap + _retryText.Length * 7.4f + DictationTokens.RetryPadRight);
        }

        UpdateTimer(elapsed, labels);

        DictationPillFace face = active
            ? DictationPillFace.Recording
            : failed
                ? DictationPillFace.Retry
                : DictationPillFace.Mic;

        bool filled = active || failed;
        double targetWidth = face switch
        {
            DictationPillFace.Recording => RecordingWidth,
            DictationPillFace.Retry => _retryWidth,
            _ => RestWidth,
        };

        bool snapAll = instant || !_initialized || motionLevel == ArcMotionLevel.Off;
        bool snapWidth = snapAll || motionLevel != ArcMotionLevel.Full;

        if (!_initialized)
        {
            _initialized = true;
            _activeFace = face;
            _widthCurrent = targetWidth;
            _widthTarget = targetWidth;
            _widthMoving = false;
            _fillOpacity = filled ? 1.0 : 0.0;
            _fillTarget = _fillOpacity;
            _micOpacity = face == DictationPillFace.Mic ? 1.0 : 0.0;
            _recordingOpacity = face == DictationPillFace.Recording ? 1.0 : 0.0;
            _retryOpacity = face == DictationPillFace.Retry ? 1.0 : 0.0;
            _busyMix = processing ? 1.0 : 0.0;
            return;
        }

        _activeFace = face;
        _fillTarget = filled ? 1.0 : 0.0;

        if (snapAll)
        {
            _widthCurrent = targetWidth;
            _widthTarget = targetWidth;
            _widthMoving = false;
            _fillOpacity = _fillTarget;
            _micOpacity = face == DictationPillFace.Mic ? 1.0 : 0.0;
            _recordingOpacity = face == DictationPillFace.Recording ? 1.0 : 0.0;
            _retryOpacity = face == DictationPillFace.Retry ? 1.0 : 0.0;
            _busyMix = processing ? 1.0 : 0.0;
            return;
        }

        if (Math.Abs(targetWidth - _widthTarget) > 0.05)
        {
            if (snapWidth)
            {
                _widthCurrent = targetWidth;
                _widthTarget = targetWidth;
                _widthMoving = false;
            }
            else
            {
                double currentVel = _widthMoving
                    ? SpringSolver.Evaluate(WidthSpring, _widthOffset, _widthVelocity, _widthSpringTime).Velocity
                    : 0.0;
                _widthOffset = _widthCurrent - targetWidth;
                _widthVelocity = currentVel;
                _widthSpringTime = 0.0;
                _widthTarget = targetWidth;
                _widthMoving = true;
            }
        }
    }

    /// <summary>Updates the formatted elapsed timer string only when the whole second changes.</summary>
    public bool UpdateTimer(TimeSpan elapsed, DictationButtonLabels labels)
    {
        long secs = Math.Max(0L, (long)Math.Floor(elapsed.TotalSeconds));
        if (secs == _shownSeconds && !string.IsNullOrEmpty(_timerText))
        {
            return false;
        }
        _shownSeconds = secs;
        _timerText = labels.Time(TimeSpan.FromSeconds(secs));
        return true;
    }

    /// <summary>True when any visual animation (spring, fade, waveform, pulse ring, spinner) needs frames.</summary>
    public bool NeedsFrames(ArcMotionLevel motionLevel)
    {
        if (motionLevel == ArcMotionLevel.Off)
        {
            return _isListening || _isProcessing; // timer still ticks during listening, spinner/state settles cleanly
        }
        if (_widthMoving || _isListening || _isProcessing || _waveform.NeedsFrames(motionLevel))
        {
            return true;
        }
        double micTarget = _activeFace == DictationPillFace.Mic ? 1.0 : 0.0;
        double recTarget = _activeFace == DictationPillFace.Recording ? 1.0 : 0.0;
        double retryTarget = _activeFace == DictationPillFace.Retry ? 1.0 : 0.0;
        double busyTarget = _isProcessing ? 1.0 : 0.0;
        return Math.Abs(_fillOpacity - _fillTarget) > 0.005
            || Math.Abs(_micOpacity - micTarget) > 0.005
            || Math.Abs(_recordingOpacity - recTarget) > 0.005
            || Math.Abs(_retryOpacity - retryTarget) > 0.005
            || Math.Abs(_busyMix - busyTarget) > 0.005;
    }

    /// <summary>Advances all pill physics and animations by <paramref name="dt"/> seconds. Zero allocations.</summary>
    public bool Step(double dt, ArcMotionLevel motionLevel)
    {
        double clampedDt = Math.Clamp(dt, 0.0, 0.1);
        bool dirty = false;

        // 1. Width spring
        if (_widthMoving)
        {
            if (motionLevel != ArcMotionLevel.Full)
            {
                _widthCurrent = _widthTarget;
                _widthMoving = false;
                dirty = true;
            }
            else
            {
                _widthSpringTime += clampedDt;
                var (disp, vel) = SpringSolver.Evaluate(WidthSpring, _widthOffset, _widthVelocity, _widthSpringTime);
                _widthCurrent = Math.Max(DictationTokens.ButtonSize, _widthTarget + disp);
                if (Math.Abs(disp) < 0.25 && Math.Abs(vel) < 1.0)
                {
                    _widthCurrent = _widthTarget;
                    _widthMoving = false;
                }
                dirty = true;
            }
        }

        // 2. Fill & face crossfades (100ms out, 160ms in)
        dirty |= StepFade(ref _fillOpacity, _fillTarget, clampedDt, motionLevel);
        dirty |= StepFade(ref _micOpacity, _activeFace == DictationPillFace.Mic ? 1.0 : 0.0, clampedDt, motionLevel);
        dirty |= StepFade(ref _recordingOpacity, _activeFace == DictationPillFace.Recording ? 1.0 : 0.0, clampedDt, motionLevel);
        dirty |= StepFade(ref _retryOpacity, _activeFace == DictationPillFace.Retry ? 1.0 : 0.0, clampedDt, motionLevel);
        dirty |= StepFade(ref _busyMix, _isProcessing ? 1.0 : 0.0, clampedDt, motionLevel);

        // 3. Waveform bars
        if (_waveform.Step(clampedDt, motionLevel))
        {
            dirty = true;
        }

        // 4. Pulsing recording halo ring
        if (_isListening && motionLevel != ArcMotionLevel.Off)
        {
            _pulsePhase = (_pulsePhase + clampedDt * 1.35) % 1.0;
            dirty = true;
        }
        else if (_pulsePhase != 0.0)
        {
            _pulsePhase = 0.0;
            dirty = true;
        }

        // 5. Transcribing spinner rotation
        if (_isProcessing && motionLevel != ArcMotionLevel.Off)
        {
            double speedScale = motionLevel == ArcMotionLevel.Reduced ? 0.6 : 1.0;
            _spinnerAngle = (_spinnerAngle + clampedDt * SpinnerRadPerSec * speedScale) % (Math.PI * 2.0);
            dirty = true;
        }

        return dirty || NeedsFrames(motionLevel);
    }

    /// <summary>Paints the morphing pill, recording halo, faces, waveform, timer, and spinner onto <paramref name="dc"/>.</summary>
    public void Paint(
        DrawingContext dc,
        TextEngine textEngine,
        Rect bounds,
        ArcDesignTokens tokens,
        DictationTokens dTokens,
        ArcMotionLevel motionLevel)
    {
        EnsureTextEngine(textEngine);
        EnsureRetryLayout(textEngine);

        float surfaceW = bounds.Width;
        float h = DictationTokens.ButtonSize;
        float topY = bounds.Y + (bounds.Height - h) * 0.5f;
        float pillW = (float)Math.Clamp(_widthCurrent, DictationTokens.ButtonSize, Math.Max(surfaceW, DictationTokens.PillWidth));
        float pillX = bounds.X + surfaceW - pillW;
        float pillRadius = h * 0.5f;
        float overallAlpha = Disabled ? 0.45f : 1.0f;

        var pillRect = new Rect(pillX, topY, pillW, h);
        var pillRr = new RoundRect(pillRect, pillRadius);

        // 1. Pulsing recording halo ring while listening (subtle OKLCH accent aura)
        if (!Composer && _isListening && _fillOpacity > 0.2)
        {
            float pulse = motionLevel == ArcMotionLevel.Full
                ? (float)_pulsePhase
                : motionLevel == ArcMotionLevel.Reduced
                    ? 0.35f + 0.25f * MathF.Sin((float)_pulsePhase * MathF.Tau)
                    : 0.0f;
            if (motionLevel == ArcMotionLevel.Full)
            {
                float expand = pulse * 4.5f;
                float ringAlpha = (1f - pulse) * (1f - pulse) * 0.38f * (float)_fillOpacity * overallAlpha;
                if (ringAlpha > 0.005f)
                {
                    var haloRr = new RoundRect(
                        new Rect(pillX - expand, topY - expand, pillW + expand * 2f, h + expand * 2f),
                        pillRadius + expand);
                    dc.StrokeRoundRect(in haloRr, ArcSpecialAiParts.WithAlpha(tokens.Accent, ringAlpha), s_ringStroke);
                }
            }
            else if (motionLevel == ArcMotionLevel.Reduced)
            {
                float ringAlpha = (0.14f + 0.14f * pulse) * (float)_fillOpacity * overallAlpha;
                var haloRr = new RoundRect(new Rect(pillX - 1.5f, topY - 1.5f, pillW + 3f, h + 3f), pillRadius + 1.5f);
                dc.StrokeRoundRect(in haloRr, ArcSpecialAiParts.WithAlpha(tokens.Accent, ringAlpha), s_ringStroke);
            }
        }

        // 2. Pill background fill (SurfaceMuted)
        if (_fillOpacity > 0.005)
        {
            Color fill = ArcSpecialAiParts.WithAlpha(tokens.SurfaceMuted, tokens.SurfaceMuted.A * (float)_fillOpacity * overallAlpha);
            dc.FillRoundRect(in pillRr, fill);
        }

        // Clip faces to the growing/shrinking pill while springing
        bool clip = _widthMoving;
        if (clip)
        {
            dc.Save();
            dc.ClipRoundRect(in pillRr);
        }

        // 3. Mic face (right-anchored 36×36 circle)
        if (_micOpacity > 0.005)
        {
            float alpha = (float)_micOpacity * overallAlpha;
            float mx = bounds.X + surfaceW - DictationTokens.ButtonSize;
            var micRect = new Rect(mx, topY, DictationTokens.ButtonSize, h);
            if (!Disabled && (MicPressed || MicHovered))
            {
                Color bg = MicPressed ? dTokens.PressedBackground : dTokens.HoverBackground;
                dc.FillRoundRect(new RoundRect(micRect, pillRadius), ArcSpecialAiParts.WithAlpha(bg, bg.A * alpha));
            }
            Color fg = (!Disabled && MicHovered) ? tokens.Foreground : tokens.TextSecondary;
            DrawGlyph(dc, DictationIcons.MicPath, micRect.Center, DictationTokens.IconSize, ArcSpecialAiParts.WithAlpha(fg, fg.A * alpha));
        }

        // 4. Recording face (right-anchored 216×36: Cancel | Waveform | Timer | Insert)
        if (_recordingOpacity > 0.005)
        {
            float alpha = (float)_recordingOpacity * overallAlpha;
            float rx = bounds.X + surfaceW - RecordingWidth;
            float pad = DictationTokens.PillPadding;
            float btn = DictationTokens.PillButtonSize;

            // Cancel button (28×28 at left + 4px)
            var cancelRect = new Rect(rx + pad, topY + pad, btn, btn);
            if (!Disabled && (CancelPressed || CancelHovered))
            {
                Color bg = CancelPressed ? dTokens.PressedBackground : dTokens.HoverBackground;
                dc.FillRoundRect(new RoundRect(cancelRect, btn * 0.5f), ArcSpecialAiParts.WithAlpha(bg, bg.A * alpha));
            }
            Color cancelFg = (!Disabled && CancelHovered) ? tokens.Foreground : tokens.TextSecondary;
            DrawGlyph(dc, DictationIcons.XPath, cancelRect.Center, DictationTokens.PillIconSize, ArcSpecialAiParts.WithAlpha(cancelFg, cancelFg.A * alpha));

            // Insert / Transcribing accent button (28×28 at right - 4px — exact center of idle Mic!)
            var insertRect = new Rect(rx + RecordingWidth - pad - btn, topY + pad, btn, btn);
            Color insertBg = (!Disabled && (InsertHovered || InsertPressed)) ? tokens.AccentStrong : tokens.Accent;
            dc.FillRoundRect(new RoundRect(insertRect, btn * 0.5f), ArcSpecialAiParts.WithAlpha(insertBg, insertBg.A * alpha));

            Color insertFg = tokens.AccentForeground;
            float checkAlpha = (1f - (float)_busyMix) * alpha;
            float spinAlpha = (float)_busyMix * alpha;
            if (checkAlpha > 0.01f)
            {
                DrawGlyph(dc, DictationIcons.CheckPath, insertRect.Center, DictationTokens.PillIconSize, ArcSpecialAiParts.WithAlpha(insertFg, insertFg.A * checkAlpha));
            }
            if (spinAlpha > 0.01f)
            {
                DrawSpinner(dc, insertRect.Center, DictationTokens.PillIconSize * 0.5f - 1.5f, (float)_spinnerAngle, ArcSpecialAiParts.WithAlpha(insertFg, insertFg.A * spinAlpha), motionLevel);
            }

            // Timer (right-aligned 34px wide, 8px left of Insert)
            float timerRight = insertRect.X - DictationTokens.TimerMarginRight;
            float timerX = timerRight - DictationTokens.TimerWidth;
            var timerLayout = GetTimerLayout(textEngine, _timerText);
            float tx = timerRight - timerLayout.Width;
            float ty = topY + (h - timerLayout.Height) * 0.5f;
            Color timerColor = ArcSpecialAiParts.WithAlpha(tokens.TextSecondary, tokens.TextSecondary.A * alpha);
            timerLayout.Paint(dc, new Point(tx, ty), new Paint(timerColor));

            // Live Waveform (between Cancel + 8px and Timer - 8px)
            float wfLeft = cancelRect.Right + DictationTokens.WaveformMarginX;
            float wfRight = timerX - DictationTokens.WaveformMarginX;
            float wfW = MathF.Max(0f, wfRight - wfLeft);
            float waveHeight = Composer ? 20f : DictationTokens.WaveformHeight;
            float wfY = topY + (h - waveHeight) * 0.5f;
            Color waveColor = !Composer ? tokens.TextSecondary : tokens.IsDark && !tokens.IsHighContrast
                ? Color.FromRgb(89, 164, 255) : tokens.Accent;
            _waveform.Paint(dc, new Rect(wfLeft, wfY, wfW, waveHeight), waveColor, alpha);
        }

        // 5. Retry face (right-anchored pill: MicOff/Alert + "Try again")
        if (_retryOpacity > 0.005)
        {
            float alpha = (float)_retryOpacity * overallAlpha;
            float rw = _retryWidth;
            float rtx = bounds.X + surfaceW - rw;
            var retryRect = new Rect(rtx, topY, rw, h);
            if (!Disabled && (RetryPressed || RetryHovered))
            {
                Color bg = RetryPressed ? dTokens.PressedBackground : dTokens.HoverBackground;
                dc.FillRoundRect(new RoundRect(retryRect, pillRadius), ArcSpecialAiParts.WithAlpha(bg, bg.A * alpha));
            }

            Color fg = ArcSpecialAiParts.WithAlpha(tokens.Foreground, tokens.Foreground.A * alpha);
            float iconX = rtx + DictationTokens.RetryPadLeft + DictationTokens.PillIconSize * 0.5f;
            float cy = topY + h * 0.5f;
            VectorPath iconPath = _isNotAllowed ? DictationIcons.MicOffPath : DictationIcons.CircleAlertPath;
            DrawGlyph(dc, iconPath, new Point(iconX, cy), DictationTokens.PillIconSize, fg);

            if (_cachedRetryLayout is { } layout)
            {
                float textX = rtx + DictationTokens.RetryPadLeft + DictationTokens.PillIconSize + DictationTokens.RetryGap;
                float textY = topY + (h - layout.Height) * 0.5f;
                layout.Paint(dc, new Point(textX, textY), new Paint(fg));
            }
        }

        if (clip)
        {
            dc.Restore();
        }
    }

    private void EnsureTextEngine(TextEngine engine)
    {
        if (!ReferenceEquals(_textEngine, engine))
        {
            _textEngine = engine;
            _timerLayouts?.Clear();
            _cachedRetryLayout = null;
        }
    }

    private void EnsureRetryLayout(TextEngine engine)
    {
        if (_cachedRetryLayout is not null && string.Equals(_cachedRetryText, _retryText, StringComparison.Ordinal))
        {
            return;
        }
        _cachedRetryText = _retryText;
        var para = new ParagraphStyle
        {
            TextStyle = new TextStyle
            {
                FontFamilies = s_uiFonts,
                FontSize = DictationTokens.RetryFontSize,
                FontWeight = FontWeight.Medium,
                Color = Color.Black,
            },
            TextAlign = TextAlign.Start,
            MaxLines = 1,
            WhiteSpace = WhiteSpace.NoWrap,
        };
        _cachedRetryLayout = engine.CreateLayout(_retryText, para, float.PositiveInfinity);
        float measured = DictationTokens.RetryPadLeft + DictationTokens.PillIconSize + DictationTokens.RetryGap + _cachedRetryLayout.Width + DictationTokens.RetryPadRight;
        _retryWidth = MathF.Max(DictationTokens.ButtonSize + 24f, MathF.Ceiling(measured));
        if (_activeFace == DictationPillFace.Retry && !_widthMoving)
        {
            _widthTarget = _retryWidth;
            _widthCurrent = _retryWidth;
        }
    }

    private TextLayout GetTimerLayout(TextEngine engine, string text)
    {
        var layouts = _timerLayouts ??= new Dictionary<string, TextLayout>(64);
        if (layouts.TryGetValue(text, out var cached))
        {
            return cached;
        }
        if (layouts.Count > 128)
        {
            layouts.Clear();
        }
        var para = new ParagraphStyle
        {
            TextStyle = new TextStyle
            {
                FontFamilies = s_uiFonts,
                FontSize = DictationTokens.TimerFontSize,
                FontWeight = FontWeight.Normal,
                Color = Color.Black,
            },
            TextAlign = TextAlign.End,
            MaxLines = 1,
            WhiteSpace = WhiteSpace.NoWrap,
        };
        var layout = engine.CreateLayout(text, para, float.PositiveInfinity);
        layouts[text] = layout;
        return layout;
    }

    private static bool StepFade(ref double value, double target, double dt, ArcMotionLevel motionLevel)
    {
        if (Math.Abs(value - target) <= 0.001)
        {
            value = target;
            return false;
        }
        if (motionLevel == ArcMotionLevel.Off)
        {
            value = target;
            return true;
        }
        double dur = target > value ? FadeInSeconds : FadeOutSeconds;
        double step = dt / dur;
        value = target > value ? Math.Min(target, value + step) : Math.Max(target, value - step);
        return true;
    }

    internal static void DrawGlyph(DrawingContext dc, VectorPath path, Point center, float size, Color color)
    {
        if (color.A <= 0.002f)
        {
            return;
        }
        float scale = size / 24f;
        dc.Save();
        dc.Translate(center.X - size * 0.5f, center.Y - size * 0.5f);
        dc.Transform(Matrix3x2.CreateScale(scale));
        dc.StrokePath(path, color, s_iconStroke);
        dc.Restore();
    }

    internal static void DrawSpinner(DrawingContext dc, Point center, float radius, float angle, Color color, ArcMotionLevel motionLevel)
    {
        if (color.A <= 0.002f || radius <= 0.5f)
        {
            return;
        }
        float strokeWidth = 2f / radius;
        var stroke = new Stroke(strokeWidth, StrokeCap.Round, StrokeJoin.Round);
        dc.Save();
        dc.Translate(center.X, center.Y);
        dc.Transform(Matrix3x2.CreateScale(radius));
        // Subtle 22% track ring
        dc.StrokePath(DictationIcons.UnitCirclePath, ArcSpecialAiParts.WithAlpha(color, color.A * 0.22f), stroke);
        // Rotating arc (static 270 deg cue when motion off)
        if (motionLevel != ArcMotionLevel.Off && angle != 0f)
        {
            dc.Transform(Matrix3x2.CreateRotation(angle));
        }
        dc.StrokePath(DictationIcons.SpinnerArcPath, color, stroke);
        dc.Restore();
    }
}

/// <summary>
/// Retained <see cref="DrawingSurface"/> engine for the 36 × 36 accent Send button:
/// draws the rounded accent fill, crisp <c>ArrowUp</c> glyph, and smooth 60 fps spinner while sending (0 DOM rebuilds).
/// </summary>
internal sealed class DictationSendEngine
{
    private const double SpinnerRadPerSec = Math.PI * 2.3;

    private double _busyMix;
    private double _spinnerAngle;
    private bool _isBusy;

    public bool Hovered { get; set; }
    public bool Pressed { get; set; }
    public bool Disabled { get; set; }
    public float DisabledOpacity { get; set; } = .45f;
    public bool IsBusy => _isBusy;

    public void SyncState(bool isBusy, ArcMotionLevel motionLevel)
    {
        _isBusy = isBusy;
        if (motionLevel == ArcMotionLevel.Off)
        {
            _busyMix = isBusy ? 1.0 : 0.0;
        }
    }

    public bool NeedsFrames(ArcMotionLevel motionLevel)
    {
        if (motionLevel == ArcMotionLevel.Off)
        {
            return false;
        }
        double target = _isBusy ? 1.0 : 0.0;
        return _isBusy || Math.Abs(_busyMix - target) > 0.005;
    }

    public bool Step(double dt, ArcMotionLevel motionLevel)
    {
        if (motionLevel == ArcMotionLevel.Off)
        {
            _busyMix = _isBusy ? 1.0 : 0.0;
            return false;
        }
        double clampedDt = Math.Clamp(dt, 0.0, 0.1);
        double target = _isBusy ? 1.0 : 0.0;
        bool dirty = false;
        if (Math.Abs(_busyMix - target) > 0.001)
        {
            double step = clampedDt / 0.14;
            _busyMix = target > _busyMix ? Math.Min(target, _busyMix + step) : Math.Max(target, _busyMix - step);
            dirty = true;
        }
        if (_isBusy)
        {
            double scale = motionLevel == ArcMotionLevel.Reduced ? 0.6 : 1.0;
            _spinnerAngle = (_spinnerAngle + clampedDt * SpinnerRadPerSec * scale) % (Math.PI * 2.0);
            dirty = true;
        }
        return dirty || NeedsFrames(motionLevel);
    }

    public void Paint(DrawingContext dc, Rect bounds, ArcDesignTokens tokens, ArcMotionLevel motionLevel)
    {
        float alpha = Disabled && !_isBusy ? DisabledOpacity : 1.0f;
        float size = MathF.Min(bounds.Width, bounds.Height);
        float x = bounds.X + (bounds.Width - size) * 0.5f;
        float y = bounds.Y + (bounds.Height - size) * 0.5f;
        var rect = new Rect(x, y, size, size);
        Color bg = (!Disabled && (Hovered || Pressed)) ? tokens.AccentStrong : tokens.Accent;
        dc.FillRoundRect(new RoundRect(rect, size * 0.5f), ArcSpecialAiParts.WithAlpha(bg, bg.A * alpha));

        Color fg = tokens.AccentForeground;
        float iconAlpha = (1f - (float)_busyMix) * alpha;
        float spinAlpha = (float)_busyMix * alpha;
        if (iconAlpha > 0.01f)
        {
            DictationPillEngine.DrawGlyph(dc, DictationIcons.ArrowUpPath, rect.Center, DictationTokens.IconSize, ArcSpecialAiParts.WithAlpha(fg, fg.A * iconAlpha));
        }
        if (spinAlpha > 0.01f)
        {
            DictationPillEngine.DrawSpinner(dc, rect.Center, DictationTokens.IconSize * 0.5f - 1.5f, (float)_spinnerAngle, ArcSpecialAiParts.WithAlpha(fg, fg.A * spinAlpha), motionLevel);
        }
    }
}
