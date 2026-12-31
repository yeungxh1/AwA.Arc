using System;
using System.Collections.Generic;
using System.Numerics;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using AwAUI.Svg;
using AwAUI.Text;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// Zero-DOM-rebuild port of <c>ArcContentSwap</c> (<c>Mode="Label"</c>): fades the old value out in 100 ms, then fades
/// the new value in over 160 ms rising 2 px on Arc standard easing. <see cref="ArcMotionLevel.Off"/> snaps immediately.
/// </summary>
internal struct ProviderStatusLabelSwap
{
    public const double OutDuration = 0.10;
    public const double InDuration = 0.16;
    public const double TotalDuration = OutDuration + InDuration;
    public const float RisePx = 2f;

    public string Current { get; private set; }
    public string? Previous { get; private set; }
    public double Elapsed { get; private set; }
    public bool IsAnimating { get; private set; }

    public bool Set(string next, ArcMotionLevel motionLevel, bool instant)
    {
        next ??= string.Empty;
        if (string.Equals(Current, next, StringComparison.Ordinal))
        {
            return false;
        }
        if (instant || string.IsNullOrEmpty(Current) || motionLevel == ArcMotionLevel.Off)
        {
            Previous = null;
            Current = next;
            Elapsed = TotalDuration;
            IsAnimating = false;
            return true;
        }
        Previous = Current;
        Current = next;
        Elapsed = 0.0;
        IsAnimating = true;
        return true;
    }

    public bool Step(double dt, ArcMotionLevel motionLevel)
    {
        if (!IsAnimating)
        {
            return false;
        }
        if (motionLevel == ArcMotionLevel.Off)
        {
            Snap();
            return false;
        }
        Elapsed += Math.Max(0.0, dt);
        if (Elapsed >= TotalDuration)
        {
            Snap();
            return false;
        }
        return true;
    }

    public void Snap()
    {
        Previous = null;
        Elapsed = TotalDuration;
        IsAnimating = false;
    }

    /// <summary>Returns the text to draw right now, its opacity (0..1), and vertical rise offset in px.</summary>
    public readonly (string Text, float Opacity, float OffsetY) Sample()
    {
        if (!IsAnimating || Previous is null)
        {
            return (Current ?? string.Empty, 1f, 0f);
        }
        if (Elapsed < OutDuration)
        {
            float p = (float)ProviderStatusTokens.StandardEase(Elapsed / OutDuration);
            return (Previous, Math.Clamp(1f - p, 0f, 1f), 0f);
        }
        float inT = (float)ProviderStatusTokens.StandardEase((Elapsed - OutDuration) / InDuration);
        return (Current ?? string.Empty, Math.Clamp(inT, 0f, 1f), RisePx * (1f - inT));
    }
}

/// <summary>
/// Tiny reusable single-line <see cref="TextLayout"/> cache entry for zero-allocation steady-state painting.
/// </summary>
internal struct CachedTextLayout
{
    private TextEngine? _engine;
    private string? _text;
    private float _maxWidth;
    private float _fontSize;
    private FontWeight _weight;
    private bool _tabular;
    private bool _mono;
    private TextLayout? _layout;

    public TextLayout Get(
        TextEngine engine,
        string text,
        float fontSize,
        FontWeight weight,
        float maxWidth,
        bool tabular = false,
        bool mono = false,
        bool ellipsis = true)
    {
        float qw = float.IsFinite(maxWidth) ? MathF.Floor(MathF.Max(8f, maxWidth)) : float.PositiveInfinity;
        if (_layout is not null
            && ReferenceEquals(_engine, engine)
            && string.Equals(_text, text, StringComparison.Ordinal)
            && MathF.Abs(_fontSize - fontSize) < 0.05f
            && _weight == weight
            && _tabular == tabular
            && _mono == mono
            && (float.IsPositiveInfinity(qw) ? float.IsPositiveInfinity(_maxWidth) : MathF.Abs(_maxWidth - qw) <= 1f))
        {
            return _layout;
        }

        var style = new TextStyle
        {
            FontFamilies = mono ? ProviderStatusTokens.MonoFonts : ProviderStatusTokens.UiFonts,
            FontSize = fontSize,
            FontWeight = weight,
            Color = Color.Black,
            Features = tabular ? s_tabular : null,
        };
        var para = new ParagraphStyle
        {
            TextStyle = style,
            MaxLines = 1,
            Ellipsis = ellipsis ? ParagraphStyle.HorizontalEllipsis : null,
        };
        _layout = engine.CreateLayout(text, para, qw);
        _engine = engine;
        _text = text;
        _maxWidth = qw;
        _fontSize = fontSize;
        _weight = weight;
        _tabular = tabular;
        _mono = mono;
        return _layout;
    }

    private static readonly FontFeature[] s_tabular = [new FontFeature("tnum", 1)];
}

/// <summary>
/// Shared vector arc/ring drawing helpers (countdown ring and rotating spinner) with zero per-frame path rebuilds.
/// </summary>
internal static class ProviderStatusRingPainter
{
    private static readonly VectorPath s_unitCircle = BuildArcPath(0f, MathF.Tau, 40);
    private static readonly VectorPath s_spinnerArc = BuildArcPath(-MathF.PI * 0.5f, MathF.PI * 1.45f, 28);

    public static void DrawCountdownRing(DrawingContext dc, Point center, float diameter, float strokeWidth, double fraction, Color trackColor, Color inkColor)
    {
        float radius = (diameter - strokeWidth) * 0.5f;
        if (radius <= 0.5f) return;

        var stroke = new Stroke(strokeWidth / radius, StrokeCap.Round, StrokeJoin.Round);
        dc.Save();
        dc.Translate(center.X, center.Y);
        dc.Transform(Matrix3x2.CreateScale(radius));
        dc.StrokePath(s_unitCircle, trackColor, stroke);

        double clamped = Math.Clamp(fraction, 0.0, 1.0);
        if (clamped > 0.005)
        {
            if (clamped >= 0.995)
            {
                dc.StrokePath(s_unitCircle, inkColor, stroke);
            }
            else
            {
                var arc = BuildArcPath(-MathF.PI * 0.5f, (float)(clamped * Math.Tau), Math.Max(8, (int)Math.Ceiling(clamped * 32.0)));
                dc.StrokePath(arc, inkColor, stroke);
            }
        }
        dc.Restore();
    }

    public static void DrawSpinner(DrawingContext dc, Point center, float diameter, float strokeWidth, float angleRad, Color trackColor, Color inkColor)
    {
        float radius = (diameter - strokeWidth) * 0.5f;
        if (radius <= 0.5f) return;

        var stroke = new Stroke(strokeWidth / radius, StrokeCap.Round, StrokeJoin.Round);
        dc.Save();
        dc.Translate(center.X, center.Y);
        dc.Transform(Matrix3x2.CreateScale(radius));
        dc.StrokePath(s_unitCircle, trackColor, stroke);
        dc.Transform(Matrix3x2.CreateRotation(angleRad));
        dc.StrokePath(s_spinnerArc, inkColor, stroke);
        dc.Restore();
    }

    private static VectorPath BuildArcPath(float startAngle, float sweepAngle, int segments)
    {
        var pb = new PathBuilder();
        for (int i = 0; i <= segments; i++)
        {
            float a = startAngle + sweepAngle * (i / (float)segments);
            float x = MathF.Cos(a);
            float y = MathF.Sin(a);
            if (i == 0) pb.MoveTo(x, y);
            else pb.LineTo(x, y);
        }
        return pb.ToPath();
    }
}

/// <summary>
/// Retained <see cref="DrawingSurface"/> engine for the card header:
/// pulsing overall status beacon, title, crossfading summary/error line (with <c>CircleAlert</c> icon on error),
/// right-aligned countdown ring + tabular seconds, and checking spinner + shimmering "Checking" label.
/// Zero DOM rebuilds per frame.
/// </summary>
internal sealed class ProviderStatusHeaderEngine
{
    internal bool Dashboard { get; set; }
    private const double SpinnerRadPerSec = Math.PI * 2.25;
    private const double ShimmerPeriod = 1.4;

    private double _beaconPhase;
    private double _spinnerAngle;
    private double _shimmerPhase;
    private bool _hasError;
    private bool _isLoading;
    private bool _isEmpty;
    private bool _isChecking;
    private bool _canRefresh;
    private bool _hasInterval;
    private bool _isNarrow;
    private int _operational;
    private int _degraded;
    private int _outage;
    private double _ringFraction;
    private string _title = "AI providers";
    private string _countdownText = string.Empty;
    private string _checkingText = "Checking";
    private ProviderStatusLabelSwap _summarySwap;

    private CachedTextLayout _titleLayout;
    private CachedTextLayout _summaryLayout;
    private CachedTextLayout _countdownLayout;
    private CachedTextLayout _checkingLayout;

    public string SummaryKey { get; private set; } = string.Empty;
    public string CountdownText => _countdownText;
    public double RingValue => _ringFraction;

    public bool ShouldPulseBeacon(ArcMotionLevel motionLevel)
        => motionLevel == ArcMotionLevel.Full && !_isLoading && !_isEmpty && (_operational + _degraded + _outage > 0 || _hasError);

    public bool IsAnimating(ArcMotionLevel motionLevel)
    {
        if (_summarySwap.IsAnimating) return true;
        if (ShouldPulseBeacon(motionLevel)) return true;
        if (_isChecking && motionLevel == ArcMotionLevel.Full) return true;
        return false;
    }

    public void Sync(
        string title,
        string summaryText,
        bool hasError,
        bool isLoading,
        bool isEmpty,
        bool isChecking,
        bool canRefresh,
        bool hasInterval,
        bool isNarrow,
        int operational,
        int degraded,
        int outage,
        double ringFraction,
        string countdownText,
        string checkingText,
        ArcMotionLevel motionLevel,
        bool instant)
    {
        _title = title ?? string.Empty;
        _hasError = hasError;
        _isLoading = isLoading;
        _isEmpty = isEmpty;
        _isChecking = isChecking;
        _canRefresh = canRefresh;
        _hasInterval = hasInterval;
        _isNarrow = isNarrow;
        _operational = operational;
        _degraded = degraded;
        _outage = outage;
        _ringFraction = Math.Clamp(ringFraction, 0.0, 1.0);
        _countdownText = countdownText ?? string.Empty;
        _checkingText = checkingText ?? string.Empty;

        string key = (hasError ? "!" : "") + (summaryText ?? string.Empty);
        if (!string.Equals(SummaryKey, key, StringComparison.Ordinal))
        {
            SummaryKey = key;
            _summarySwap.Set(summaryText ?? string.Empty, motionLevel, instant);
        }
    }

    public void UpdateCountdown(double ringFraction, string countdownText)
    {
        _ringFraction = Math.Clamp(ringFraction, 0.0, 1.0);
        _countdownText = countdownText ?? string.Empty;
    }

    public bool Step(double dt, ArcMotionLevel motionLevel)
    {
        bool dirty = false;
        if (_summarySwap.Step(dt, motionLevel))
        {
            dirty = true;
        }
        if (ShouldPulseBeacon(motionLevel))
        {
            _beaconPhase = (_beaconPhase + dt) % ProviderStatusTokens.BeaconPulsePeriod;
            dirty = true;
        }
        else if (_beaconPhase != 0.0)
        {
            _beaconPhase = 0.0;
            dirty = true;
        }

        if (_isChecking && motionLevel == ArcMotionLevel.Full)
        {
            _spinnerAngle = (_spinnerAngle + dt * SpinnerRadPerSec) % Math.Tau;
            _shimmerPhase = (_shimmerPhase + dt / ShimmerPeriod) % 1.0;
            dirty = true;
        }

        return dirty;
    }

    public void Snap()
    {
        _summarySwap.Snap();
        _beaconPhase = 0.0;
    }

    public Size Measure(float availableWidth)
    {
        float w = float.IsFinite(availableWidth) && availableWidth > 0f ? availableWidth : 480f;
        float h = Dashboard ? _isNarrow ? 54f : 37f : ProviderStatusTokens.TitleLineHeight + 2f + ProviderStatusTokens.MetaLineHeight;
        return new Size(w, h);
    }

    public void Paint(
        DrawingContext dc,
        TextEngine textEngine,
        Size size,
        ArcDesignTokens tokens,
        ArcMotionLevel motionLevel,
        ProviderStatusIconCache icons)
    {
        if (size.Width <= 1f || size.Height <= 1f)
        {
            return;
        }

        float rightReserved = 0f;
        bool showStatusRight = _canRefresh && (_isChecking || _hasInterval);
        float cy = Dashboard && _isNarrow ? 20f : size.Height * 0.5f;

        if (showStatusRight)
        {
            string rightText = _isChecking ? _checkingText : _countdownText;
            bool showIndicator = _isChecking ? motionLevel == ArcMotionLevel.Full : _hasInterval;
            float textW = 0f;
            TextLayout? rightLayout = null;
            if (!string.IsNullOrEmpty(rightText) && (!Dashboard || size.Width >= 158f))
            {
                rightLayout = _isChecking
                    ? _checkingLayout.Get(textEngine, rightText, Dashboard ? 12f : ProviderStatusTokens.MetaFontSize, FontWeight.Normal, 180f, tabular: false)
                    : _countdownLayout.Get(textEngine, rightText, Dashboard ? 12f : ProviderStatusTokens.MetaFontSize, FontWeight.Normal, 180f, tabular: true);
                textW = rightLayout.Width;
            }

            float clusterW = textW + (showIndicator ? ProviderStatusTokens.RingSize + 8f : 0f);
            float clusterX = MathF.Max(0f, size.Width - clusterW - (Dashboard ? 0f : 6f));
            rightReserved = clusterW + (Dashboard ? 8f : 18f);

            if (showIndicator)
            {
                var ringCenter = new Point(clusterX + (Dashboard ? textW + 8f : 0f) + ProviderStatusTokens.RingSize * 0.5f, cy);
                if (_isChecking)
                {
                    ProviderStatusRingPainter.DrawSpinner(
                        dc,
                        ringCenter,
                        ProviderStatusTokens.RingSize,
                        ProviderStatusTokens.RingThickness,
                        (float)_spinnerAngle,
                        tokens.BorderSubtle,
                        tokens.TextMuted);
                }
                else
                {
                    ProviderStatusRingPainter.DrawCountdownRing(
                        dc,
                        ringCenter,
                        ProviderStatusTokens.RingSize,
                        ProviderStatusTokens.RingThickness,
                        _ringFraction,
                        tokens.BorderSubtle,
                        tokens.TextMuted);
                }
            }

            if (rightLayout is not null)
            {
                float tx = clusterX + (showIndicator && !Dashboard ? ProviderStatusTokens.RingSize + 8f : 0f);
                float ty = cy - rightLayout.Height * 0.5f;
                Color textColor;
                if (_isChecking)
                {
                    if (motionLevel == ArcMotionLevel.Full)
                    {
                        double wave = 0.5 - 0.5 * Math.Cos(_shimmerPhase * Math.Tau);
                        textColor = Oklch.MixOklab(tokens.TextMuted, tokens.Foreground, 0.25 + 0.55 * wave);
                    }
                    else
                    {
                        textColor = tokens.TextSecondary;
                    }
                }
                else
                {
                    textColor = tokens.TextMuted;
                }
                rightLayout.Paint(dc, new Point(tx, ty), new Paint(textColor));
            }
        }

        // Left block: pulsing overall health beacon + title on row 1; crossfading summary/error on row 2
        float leftMaxW = MathF.Max(48f, size.Width - rightReserved);
        float titleCenterY = Dashboard ? _isNarrow ? 20f : 10f : ProviderStatusTokens.TitleLineHeight * 0.5f;

        Color beaconColor = ProviderStatusTokens.ResolveOverallBeaconColor(
            tokens, _operational, _degraded, _outage, _hasError, _isLoading, _isEmpty);
        float beaconR = ProviderStatusTokens.BeaconSize * 0.5f;
        var beaconCenter = new Point(beaconR + 1f, titleCenterY);

        if (!Dashboard && ShouldPulseBeacon(motionLevel) && _beaconPhase < ProviderStatusTokens.BeaconPulsePeriod * ProviderStatusTokens.BeaconPulseShare)
        {
            double t = _beaconPhase / (ProviderStatusTokens.BeaconPulsePeriod * ProviderStatusTokens.BeaconPulseShare);
            double inv = 1.0 - t;
            double eased = 1.0 - inv * inv;
            float reach = beaconR * (1f + (ProviderStatusTokens.BeaconPulseScale - 1f) * (float)eased);
            float alpha = (float)(0.42 * (1.0 - t));
            if (alpha > 0.005f)
            {
                dc.FillCircle(beaconCenter, reach, ArcSpecialAiParts.WithAlpha(beaconColor, beaconColor.A * alpha));
            }
        }
        if (!Dashboard) dc.FillCircle(beaconCenter, beaconR, beaconColor);

        float titleX = Dashboard ? 0f : ProviderStatusTokens.BeaconSize + ProviderStatusTokens.BeaconGap + 1f;
        float titleMaxW = MathF.Max(32f, leftMaxW - titleX);
        var titleLayout = _titleLayout.Get(textEngine, _title, Dashboard ? 14f : ProviderStatusTokens.TitleFontSize, FontWeight.Medium, titleMaxW);
        titleLayout.Paint(dc, new Point(titleX, titleCenterY - titleLayout.Height * 0.5f), new Paint(tokens.Foreground));

        // Summary / Error line
        float metaTop = ProviderStatusTokens.TitleLineHeight + 2f;
        float metaCenterY = Dashboard ? _isNarrow ? 47f : 30f : metaTop + ProviderStatusTokens.MetaLineHeight * 0.5f;
        var (summaryText, opacity, offsetY) = _summarySwap.Sample();
        if (!string.IsNullOrEmpty(summaryText) && opacity > 0.01f)
        {
            float sx = 0f;
            Color ink = _hasError ? tokens.Danger : tokens.TextSecondary;
            float effOpacity = _isLoading && !_hasError ? opacity * 0.8f : opacity;
            Color paintInk = ArcSpecialAiParts.WithAlpha(ink, ink.A * effOpacity);

            if (Dashboard)
            {
                var icon = _hasError ? ArcIcons.CircleAlert : _outage > 0 ? ArcIcons.CircleX
                    : _degraded > 0 ? ArcIcons.TriangleAlert : ArcIcons.Check;
                icons.Draw(dc, icon, new Rect(0f, metaCenterY - 7f + offsetY, 14f, 14f),
                    ArcSpecialAiParts.WithAlpha(beaconColor, effOpacity));
                sx = 20f;
            }
            else if (_hasError)
            {
                const float iconSize = 14f;
                icons.Draw(dc, ArcIcons.CircleAlert, new Rect(0f, metaCenterY - iconSize * 0.5f + offsetY, iconSize, iconSize), paintInk);
                sx = iconSize + 6f;
            }

            float sumMaxW = MathF.Max(32f, (Dashboard && _isNarrow ? size.Width : leftMaxW) - sx);
            if (Dashboard && _isNarrow && _hasError && sumMaxW < 330f)
                summaryText = sumMaxW < 188f ? "Refresh failed" : "Refresh failed. Last results shown.";
            var sumLayout = _summaryLayout.Get(textEngine, summaryText, Dashboard ? 12f : ProviderStatusTokens.MetaFontSize, FontWeight.Normal, sumMaxW);
            sumLayout.Paint(dc, new Point(sx, metaCenterY - sumLayout.Height * 0.5f + offsetY), new Paint(paintInk));
        }
    }
}

/// <summary>
/// Retained 16×16 <see cref="DrawingSurface"/> engine for the Refresh button's <c>RefreshCw</c> glyph.
/// Spins smoothly while checking under <see cref="ArcMotionLevel.Full"/> with zero DOM rebuilds.
/// </summary>
internal sealed class ProviderStatusRefreshIconEngine
{
    private const double SpinRadPerSec = Math.PI * 2.1;
    private double _angle;
    private bool _checking;

    public void SetChecking(bool checking, ArcMotionLevel motionLevel)
    {
        _checking = checking;
        if (!checking || motionLevel != ArcMotionLevel.Full)
        {
            _angle = 0.0;
        }
    }

    public bool IsAnimating(ArcMotionLevel motionLevel) => _checking && motionLevel == ArcMotionLevel.Full;

    public bool Step(double dt, ArcMotionLevel motionLevel)
    {
        if (!_checking || motionLevel != ArcMotionLevel.Full)
        {
            if (_angle != 0.0)
            {
                _angle = 0.0;
                return true;
            }
            return false;
        }
        _angle = (_angle + dt * SpinRadPerSec) % Math.Tau;
        return true;
    }

    public void Paint(DrawingContext dc, Size size, ArcDesignTokens tokens, ArcMotionLevel motionLevel, ProviderStatusIconCache icons)
    {
        float iconSize = MathF.Min(size.Width, size.Height);
        if (iconSize <= 1f) return;
        float cx = size.Width * 0.5f;
        float cy = size.Height * 0.5f;
        dc.Save();
        if (_checking && motionLevel == ArcMotionLevel.Full && _angle != 0.0)
        {
            dc.Translate(cx, cy);
            dc.Transform(Matrix3x2.CreateRotation((float)_angle));
            dc.Translate(-cx, -cy);
        }
        icons.Draw(dc, ArcIcons.RefreshCw, new Rect(cx - iconSize * 0.5f, cy - iconSize * 0.5f, iconSize, iconSize), tokens.TextSecondary);
        dc.Restore();
    }
}

/// <summary>
/// Retained <see cref="DrawingSurface"/> engine for the wide column header row (aligned 1:1 with
/// <see cref="ProviderStatusRowLayout"/>). Measures height 0 in narrow mode.
/// </summary>
internal sealed class ProviderStatusColumnHeaderEngine
{
    internal bool Dashboard { get; set; }
    private bool _isNarrow;
    private int _historyDays = ProviderStatusFormat.WindowDays;
    private ProviderStatusLabels _labels = ProviderStatusLabels.Default;
    private ProviderStatusRowCells _lastCells;

    private CachedTextLayout _providerLayout;
    private CachedTextLayout _statusLayout;
    private CachedTextLayout _latencyLayout;
    private CachedTextLayout _historyLayout;
    private CachedTextLayout _uptimeLayout;

    public ProviderStatusRowCells LastCells => _lastCells;

    public void Sync(ProviderStatusLabels labels, bool isNarrow, int historyDays)
    {
        _labels = labels ?? ProviderStatusLabels.Default;
        _isNarrow = isNarrow;
        _historyDays = historyDays;
    }

    public Size Measure(float availableWidth)
    {
        float w = float.IsFinite(availableWidth) && availableWidth > 0f ? availableWidth : 640f;
        return new Size(w, _isNarrow ? 0f : Dashboard ? 20f : ProviderStatusTokens.ColumnHeaderHeight);
    }

    public void Paint(DrawingContext dc, TextEngine textEngine, Size size, ArcDesignTokens tokens)
    {
        if (_isNarrow || size.Width <= 1f || size.Height <= 1f)
        {
            return;
        }
        var cells = Dashboard ? ProviderStatusRowLayout.Dashboard(size.Width, false, size.Height) : ProviderStatusRowLayout.ComputeWide(size.Width, size.Height);
        _lastCells = cells;
        var paint = new Paint(tokens.TextMuted);
        float cy = size.Height * 0.5f;

        PaintLabel(dc, textEngine, ref _providerLayout, _labels.ProviderColumn, Dashboard ? new Rect(cells.Mark.X, 0f, cells.Name.Right - cells.Mark.X, size.Height) : cells.Name, cy, rightAlign: false, paint);
        PaintLabel(dc, textEngine, ref _statusLayout, _labels.StatusColumn, cells.Health, cy, rightAlign: false, paint);
        PaintLabel(dc, textEngine, ref _latencyLayout, _labels.LatencyColumn, cells.Latency, cy, rightAlign: true, paint);
        PaintLabel(dc, textEngine, ref _historyLayout, _labels.ResolveHistoryColumn(_historyDays), cells.Bar, cy, rightAlign: false, paint);
        if (!Dashboard) PaintLabel(dc, textEngine, ref _uptimeLayout, _labels.UptimeColumn, cells.Uptime, cy, rightAlign: true, paint);
    }

    private static void PaintLabel(
        DrawingContext dc,
        TextEngine engine,
        ref CachedTextLayout cache,
        string text,
        Rect cell,
        float cy,
        bool rightAlign,
        Paint paint)
    {
        if (cell.Width <= 4f || string.IsNullOrEmpty(text)) return;
        var layout = cache.Get(engine, text, ProviderStatusTokens.ColumnHeaderFontSize, FontWeight.Normal, cell.Width);
        float x = rightAlign ? cell.Right - layout.Width : cell.X;
        layout.Paint(dc, new Point(x, cy - layout.Height * 0.5f), paint);
    }
}

/// <summary>
/// Retained <see cref="DrawingSurface"/> engine for loading skeleton rows (1:1 port of <c>ProviderStatusSkeleton</c>):
/// matches exact <see cref="ProviderStatusRowLayout"/> columns and pulses opacity 1 → 0.55 → 1 over 1.6 s in Full motion.
/// </summary>
internal sealed class ProviderStatusSkeletonEngine
{
    public const double PulseSeconds = 1.6;

    private int _rowCount = 4;
    private bool _isNarrow;
    private bool _isVisible;
    private double _phase;

    public int RowCount => _rowCount;
    public bool IsPulsing(ArcMotionLevel motionLevel) => _isVisible && motionLevel == ArcMotionLevel.Full;

    public void Sync(int rowCount, bool isNarrow, bool isVisible)
    {
        _rowCount = Math.Max(0, rowCount);
        _isNarrow = isNarrow;
        _isVisible = isVisible;
        if (!isVisible)
        {
            _phase = 0.0;
        }
    }

    public bool Step(double dt, ArcMotionLevel motionLevel)
    {
        if (!IsPulsing(motionLevel))
        {
            if (_phase != 0.0)
            {
                _phase = 0.0;
                return true;
            }
            return false;
        }
        _phase = (_phase + dt / PulseSeconds) % 1.0;
        return true;
    }

    public Size Measure(float availableWidth)
    {
        if (!_isVisible || _rowCount <= 0)
        {
            return new Size(0f, 0f);
        }
        float w = float.IsFinite(availableWidth) && availableWidth > 0f ? availableWidth : 640f;
        var sample = ProviderStatusRowLayout.Compute(w, _isNarrow);
        return new Size(w, sample.TotalHeight * _rowCount);
    }

    public void Paint(DrawingContext dc, Size size, ArcDesignTokens tokens, ArcMotionLevel motionLevel)
    {
        if (!_isVisible || _rowCount <= 0 || size.Width <= 1f || size.Height <= 1f)
        {
            return;
        }
        float opacity = motionLevel == ArcMotionLevel.Full
            ? (float)(1.0 - 0.45 * (0.5 - 0.5 * Math.Cos(_phase * Math.Tau)))
            : 1f;
        Color blockColor = ArcSpecialAiParts.WithAlpha(tokens.SurfaceMuted, tokens.SurfaceMuted.A * opacity);
        Color borderColor = tokens.BorderSubtle;
        var cells = ProviderStatusRowLayout.Compute(size.Width, _isNarrow);
        float rowH = cells.TotalHeight;

        for (int i = 0; i < _rowCount; i++)
        {
            float y = i * rowH;
            // Hairline top border
            dc.FillRect(new Rect(0f, y, size.Width, 1f), borderColor);

            // Mark square (16x16, r=4)
            float markY = y + cells.Mark.Y + (cells.Mark.Height - 16f) * 0.5f;
            dc.FillRoundRect(new RoundRect(new Rect(cells.Mark.X, markY, 16f, 16f), 4f), blockColor);

            // Name & detail lines
            float nameW = MathF.Min(cells.Name.Width, 96f + (i % 3) * 18f);
            if (_isNarrow)
            {
                dc.FillRoundRect(new RoundRect(new Rect(cells.Name.X, y + cells.Name.Y + 5f, nameW, 10f), 5f), blockColor);
                dc.FillRoundRect(new RoundRect(new Rect(cells.Latency.X, y + cells.Latency.Y + 4f, MathF.Min(cells.Latency.Width, 56f), 8f), 4f), blockColor);
            }
            else
            {
                float blockTop = y + (rowH - 24f) * 0.5f;
                dc.FillRoundRect(new RoundRect(new Rect(cells.Name.X, blockTop, nameW, 10f), 5f), blockColor);
                dc.FillRoundRect(new RoundRect(new Rect(cells.Name.X, blockTop + 16f, MathF.Min(cells.Name.Width, 72f), 8f), 4f), blockColor);
                // Latency pill right-aligned
                float latW = MathF.Min(cells.Latency.Width, 44f);
                dc.FillRoundRect(new RoundRect(new Rect(cells.Latency.Right - latW, y + (rowH - 10f) * 0.5f, latW, 10f), 5f), blockColor);
            }

            // Status pill
            float stW = MathF.Min(cells.Health.Width, 84f);
            float stY = y + cells.Health.Y + (cells.Health.Height - 10f) * 0.5f;
            dc.FillRoundRect(new RoundRect(new Rect(cells.Health.X, stY, stW, 10f), 5f), blockColor);

            // Bar block
            float barH = _isNarrow ? ProviderStatusTokens.NarrowTickHeight : ProviderStatusTokens.TickHeight;
            float barY = y + cells.Bar.Y + (cells.Bar.Height - barH) * 0.5f;
            dc.FillRoundRect(new RoundRect(new Rect(cells.Bar.X, barY, cells.Bar.Width, barH), 6f), blockColor);

            // Uptime pill right-aligned
            float upW = MathF.Min(cells.Uptime.Width, 44f);
            float upY = y + cells.Uptime.Y + (cells.Uptime.Height - 10f) * 0.5f;
            dc.FillRoundRect(new RoundRect(new Rect(cells.Uptime.Right - upW, upY, upW, 10f), 5f), blockColor);
        }
    }
}

/// <summary>
/// Retained <see cref="DrawingSurface"/> engine for one provider row's head cells (mark/monogram, name, crossfading
/// detail/incident title, crossfading health icon + label, crossfading tabular latency, crossfading tabular uptime %,
/// smooth spring rotating chevron, 160 ms hover fill, and keyboard focus ring).
/// </summary>
internal sealed class ProviderStatusRowHeadEngine
{
    internal bool Dashboard { get; set; }
    private static readonly SpringSpec s_chevronSpring = SpringSpec.FromVisual(0.28, 0.0);
    private const double HoverDuration = 0.16;

    private ProviderStatusItem? _item;
    private ProviderStatusLabels _labels = ProviderStatusLabels.Default;
    private bool _isNarrow;
    private bool _isExpanded;
    private bool _isResolved;
    private bool _isHovered;
    private bool _isFocused;
    private bool _applied;

    private ProviderStatusLabelSwap _detailSwap;
    private ProviderStatusLabelSwap _healthTextSwap;
    private ProviderStatusLabelSwap _latencySwap;
    private ProviderStatusLabelSwap _uptimeSwap;
    private ProviderStatusHealth _currentHealth;
    private ProviderStatusHealth _previousHealth;

    private double _hoverProgress;
    private double _chevronAngle;
    private double _chevronVel;
    private double _chevronTarget;
    private double _chevronX0;
    private double _chevronV0;
    private double _chevronElapsed;
    private bool _chevronAnimating;

    private ProviderStatusRowCells _lastCells;

    private CachedTextLayout _monogramLayout;
    private CachedTextLayout _nameLayout;
    private CachedTextLayout _detailLayout;
    private CachedTextLayout _healthLayout;
    private CachedTextLayout _latencyLayout;
    private CachedTextLayout _uptimeLayout;

    public ProviderStatusRowCells LastCells => _lastCells;
    public string DetailText => _detailSwap.Current ?? string.Empty;
    public string HealthText => _healthTextSwap.Current ?? string.Empty;
    public string LatencyText => _latencySwap.Current ?? string.Empty;
    public string UptimeText => _uptimeSwap.Current ?? string.Empty;
    public double ChevronDegrees => _chevronAngle;

    public bool IsAnimating(ArcMotionLevel motionLevel)
    {
        if (_detailSwap.IsAnimating || _healthTextSwap.IsAnimating || _latencySwap.IsAnimating || _uptimeSwap.IsAnimating)
        {
            return true;
        }
        if (_chevronAnimating) return true;
        double hoverTarget = _isHovered && _item?.Incident is not null ? 1.0 : 0.0;
        if (motionLevel == ArcMotionLevel.Full && Math.Abs(_hoverProgress - hoverTarget) > 0.005)
        {
            return true;
        }
        return false;
    }

    public void Apply(
        ProviderStatusItem item,
        double? averageUptime,
        ProviderStatusLabels labels,
        bool isNarrow,
        bool isExpanded,
        ArcMotionLevel motionLevel,
        bool instant)
    {
        bool first = !_applied || instant;
        _applied = true;
        _item = item;
        _labels = labels ?? ProviderStatusLabels.Default;
        _isNarrow = isNarrow;
        _isExpanded = isExpanded && item.Incident is not null;
        _isResolved = item.Incident is not null && ProviderStatusFormat.IsResolved(item.Incident);

        string detail = (Dashboard ? null : item.Incident?.Title) ?? item.Detail ?? string.Empty;
        _detailSwap.Set(detail, motionLevel, first);

        string healthText = _labels.HealthText(item.Health);
        if (_currentHealth != item.Health || !string.Equals(_healthTextSwap.Current, healthText, StringComparison.Ordinal))
        {
            _previousHealth = _currentHealth;
            _currentHealth = item.Health;
            _healthTextSwap.Set(healthText, motionLevel, first);
        }

        string latency = ProviderStatusFormat.Latency(item.LatencyMs, _labels);
        if (!Dashboard && isNarrow && item.LatencyMs is not null)
        {
            latency = _labels.LatencyNarrow(latency);
        }
        _latencySwap.Set(latency, motionLevel, first);

        string uptime = ProviderStatusFormat.Uptime(averageUptime, _labels);
        _uptimeSwap.Set(uptime, motionLevel, first);

        double targetDeg = _isExpanded ? 180.0 : 0.0;
        if (first || motionLevel != ArcMotionLevel.Full)
        {
            _chevronAngle = targetDeg;
            _chevronTarget = targetDeg;
            _chevronVel = 0.0;
            _chevronAnimating = false;
        }
        else if (Math.Abs(_chevronTarget - targetDeg) > 0.01)
        {
            _chevronX0 = _chevronAngle - targetDeg;
            _chevronV0 = _chevronVel;
            _chevronTarget = targetDeg;
            _chevronElapsed = 0.0;
            _chevronAnimating = true;
        }
    }

    public bool SetHovered(bool hovered, ArcMotionLevel motionLevel)
    {
        if (_isHovered == hovered) return false;
        _isHovered = hovered;
        if (motionLevel != ArcMotionLevel.Full)
        {
            _hoverProgress = hovered && _item?.Incident is not null ? 1.0 : 0.0;
        }
        return true;
    }

    public bool SetFocused(bool focused)
    {
        if (_isFocused == focused) return false;
        _isFocused = focused;
        return true;
    }

    public void Snap()
    {
        _detailSwap.Snap();
        _healthTextSwap.Snap();
        _latencySwap.Snap();
        _uptimeSwap.Snap();
        _chevronAngle = _chevronTarget;
        _chevronVel = 0.0;
        _chevronAnimating = false;
        _hoverProgress = _isHovered && _item?.Incident is not null ? 1.0 : 0.0;
    }

    public bool Step(double dt, ArcMotionLevel motionLevel)
    {
        bool dirty = false;
        if (_detailSwap.Step(dt, motionLevel)) dirty = true;
        if (_healthTextSwap.Step(dt, motionLevel)) dirty = true;
        if (_latencySwap.Step(dt, motionLevel)) dirty = true;
        if (_uptimeSwap.Step(dt, motionLevel)) dirty = true;

        if (_chevronAnimating)
        {
            if (motionLevel != ArcMotionLevel.Full)
            {
                _chevronAngle = _chevronTarget;
                _chevronVel = 0.0;
                _chevronAnimating = false;
                dirty = true;
            }
            else
            {
                _chevronElapsed += dt;
                var (dx, v) = SpringSolver.Evaluate(s_chevronSpring, _chevronX0, _chevronV0, _chevronElapsed);
                _chevronAngle = _chevronTarget + dx;
                _chevronVel = v;
                if ((Math.Abs(dx) < 0.2 && Math.Abs(v) < 1.0) || _chevronElapsed > 2.0)
                {
                    _chevronAngle = _chevronTarget;
                    _chevronVel = 0.0;
                    _chevronAnimating = false;
                }
                dirty = true;
            }
        }

        double hoverTarget = _isHovered && _item?.Incident is not null ? 1.0 : 0.0;
        if (Math.Abs(_hoverProgress - hoverTarget) > 0.002)
        {
            if (motionLevel != ArcMotionLevel.Full)
            {
                _hoverProgress = hoverTarget;
            }
            else
            {
                double step = dt / HoverDuration;
                _hoverProgress = hoverTarget > _hoverProgress
                    ? Math.Min(1.0, _hoverProgress + step)
                    : Math.Max(0.0, _hoverProgress - step);
            }
            dirty = true;
        }

        return dirty;
    }

    public Size Measure(float availableWidth)
    {
        float w = float.IsFinite(availableWidth) && availableWidth > 0f ? availableWidth : 640f;
        var cells = Dashboard ? ProviderStatusRowLayout.Dashboard(w, _isNarrow) : ProviderStatusRowLayout.Compute(w, _isNarrow);
        return new Size(w, cells.TotalHeight);
    }

    public void Paint(
        DrawingContext dc,
        TextEngine textEngine,
        Size size,
        ArcDesignTokens tokens,
        ProviderStatusIconCache icons)
    {
        if (_item is not { } item || size.Width <= 1f || size.Height <= 1f)
        {
            return;
        }

        var cells = Dashboard ? ProviderStatusRowLayout.Dashboard(size.Width, _isNarrow, size.Height) : ProviderStatusRowLayout.Compute(size.Width, _isNarrow, _isNarrow ? null : size.Height);
        _lastCells = cells;

        bool hasIncident = item.Incident is not null;

        // 1. Hover background (SurfaceMuted @ 60%)
        if (Dashboard && hasIncident && (_isExpanded || _hoverProgress > .005))
        {
            var fill = ArcSpecialAiParts.WithAlpha(tokens.SurfaceMuted, _isExpanded ? 1f : (float)_hoverProgress);
            dc.Save();
            dc.ClipRect(new Rect(0f, 0f, size.Width, size.Height));
            dc.FillRoundRect(new RoundRect(new Rect(8f, 0f, size.Width - 16f, size.Height + (_isExpanded ? 14f : 0f)), 14f), fill);
            dc.Restore();
        }
        else if (hasIncident && _hoverProgress > 0.005)
        {
            Color hoverFill = ProviderStatusTokens.ResolveHoverFill(tokens, (float)_hoverProgress);
            dc.FillRect(new Rect(0f, 0f, size.Width, size.Height), hoverFill);
        }

        // 2. Keyboard focus ring inset 3px inside the row
        if (hasIncident && _isFocused)
        {
            var ringRect = new Rect(3f, 3f, MathF.Max(0f, size.Width - 6f), MathF.Max(0f, size.Height - 6f));
            dc.StrokeRoundRect(new RoundRect(ringRect, 12f), tokens.FocusRing, new Stroke(2f));
        }

        // 3. Mark (16x16 SVG) or Monogram (16x16 rounded-4 square)
        float markTop = cells.Mark.Y + (cells.Mark.Height - ProviderStatusTokens.MarkSize) * 0.5f;
        var markRect = new Rect(cells.Mark.X, markTop, ProviderStatusTokens.MarkSize, ProviderStatusTokens.MarkSize);
        if (item.Mark is { } markSvg)
        {
            Color markInk = item.MarkColor ?? tokens.Foreground;
            icons.Draw(dc, markSvg, markRect, markInk);
        }
        else
        {
            Color bg = ProviderStatusTokens.ResolveMonogramBackground(tokens, item.MarkColor);
            Color fg = ProviderStatusTokens.ResolveMonogramForeground(tokens, item.MarkColor);
            dc.FillRoundRect(new RoundRect(markRect, ProviderStatusTokens.MonogramCornerRadius), bg);
            string letter = ProviderStatusFormat.Monogram(item.Name);
            var monoLayout = _monogramLayout.Get(textEngine, letter, 10f, FontWeight.Medium, ProviderStatusTokens.MarkSize, ellipsis: false);
            monoLayout.Paint(
                dc,
                new Point(markRect.X + (markRect.Width - monoLayout.Width) * 0.5f, markRect.Y + (markRect.Height - monoLayout.Height) * 0.5f),
                new Paint(fg));
        }

        // 4. Name (+ Detail in wide mode)
        if (_isNarrow)
        {
            var nameLayout = _nameLayout.Get(textEngine, item.Name, Dashboard ? 13f : ProviderStatusTokens.NameFontSize, FontWeight.Medium, cells.Name.Width);
            nameLayout.Paint(dc, new Point(cells.Name.X, cells.Name.Y + (cells.Name.Height - nameLayout.Height) * 0.5f), new Paint(tokens.Foreground));

            // Narrow latency under name
            var (latText, latOp, latY) = _latencySwap.Sample();
            if (!string.IsNullOrEmpty(latText) && latOp > 0.01f)
            {
                var latLayout = _latencyLayout.Get(textEngine, latText, ProviderStatusTokens.DetailFontSize, FontWeight.Normal, cells.Latency.Width, tabular: true);
                Color latInk = ArcSpecialAiParts.WithAlpha(tokens.TextMuted, tokens.TextMuted.A * latOp);
                latLayout.Paint(dc, new Point(Dashboard ? cells.Latency.Right - latLayout.Width : cells.Latency.X, cells.Latency.Y + (cells.Latency.Height - latLayout.Height) * 0.5f + latY), new Paint(latInk));
            }
        }
        else
        {
            var (detText, detOp, detY) = _detailSwap.Sample();
            bool hasDetail = !string.IsNullOrEmpty(detText);
            float stackH = hasDetail ? ProviderStatusTokens.NameLineHeight + ProviderStatusTokens.DetailLineHeight : ProviderStatusTokens.NameLineHeight;
            float stackTop = cells.Name.Y + (cells.Name.Height - stackH) * 0.5f;

            var nameLayout = _nameLayout.Get(textEngine, item.Name, Dashboard ? 13f : ProviderStatusTokens.NameFontSize, FontWeight.Medium, cells.Name.Width);
            nameLayout.Paint(dc, new Point(cells.Name.X, stackTop + (ProviderStatusTokens.NameLineHeight - nameLayout.Height) * 0.5f), new Paint(tokens.Foreground));

            if (hasDetail && detOp > 0.01f)
            {
                Color detColor = tokens.TextMuted;
                if (hasIncident && !Dashboard)
                {
                    if (_isResolved) detColor = tokens.Success;
                    else if (item.Health == ProviderStatusHealth.Outage) detColor = tokens.Danger;
                    else if (item.Health == ProviderStatusHealth.Degraded) detColor = tokens.Warning;
                }
                var detLayout = _detailLayout.Get(textEngine, detText, ProviderStatusTokens.DetailFontSize, FontWeight.Normal, cells.Name.Width);
                detLayout.Paint(
                    dc,
                    new Point(cells.Name.X, stackTop + ProviderStatusTokens.NameLineHeight + (ProviderStatusTokens.DetailLineHeight - detLayout.Height) * 0.5f + detY),
                    new Paint(ArcSpecialAiParts.WithAlpha(detColor, detColor.A * detOp)));
            }

            // Wide latency (right aligned, tabular)
            var (latText, latOp, latY) = _latencySwap.Sample();
            if (!string.IsNullOrEmpty(latText) && latOp > 0.01f)
            {
                var latLayout = _latencyLayout.Get(textEngine, latText, Dashboard ? 12f : ProviderStatusTokens.NameFontSize, FontWeight.Normal, cells.Latency.Width, tabular: true);
                Color latInk = ArcSpecialAiParts.WithAlpha(tokens.TextSecondary, tokens.TextSecondary.A * latOp);
                latLayout.Paint(
                    dc,
                    new Point(cells.Latency.Right - latLayout.Width, cells.Latency.Y + (cells.Latency.Height - latLayout.Height) * 0.5f + latY),
                    new Paint(latInk));
            }
        }

        // 5. Health icon + label
        {
            var (hText, hOp, hY) = _healthTextSwap.Sample();
            if (!string.IsNullOrEmpty(hText) && hOp > 0.01f)
            {
                var shownHealth = _healthTextSwap.IsAnimating && _healthTextSwap.Elapsed < ProviderStatusLabelSwap.OutDuration
                    ? _previousHealth
                    : _currentHealth;
                Color healthInk = ProviderStatusTokens.ResolveHealthColor(tokens, shownHealth);
                Color iconColor = ArcSpecialAiParts.WithAlpha(healthInk, healthInk.A * hOp);
                Color textColor = Dashboard ? iconColor : ArcSpecialAiParts.WithAlpha(tokens.Foreground, tokens.Foreground.A * hOp);

                float iconSize = Dashboard ? 14f : ProviderStatusTokens.HealthIconSize;
                float textMaxW = MathF.Max(16f, cells.Health.Width - iconSize - ProviderStatusTokens.HealthGap);
                var hLayout = _healthLayout.Get(textEngine, hText, Dashboard ? 12f : ProviderStatusTokens.NameFontSize, FontWeight.Normal, textMaxW);

                float contentW = iconSize + ProviderStatusTokens.HealthGap + hLayout.Width;
                float startX = _isNarrow && !Dashboard ? MathF.Max(cells.Health.X, cells.Health.Right - contentW) : cells.Health.X;
                float hCy = cells.Health.Y + cells.Health.Height * 0.5f + hY;

                icons.Draw(dc, Dashboard && shownHealth == ProviderStatusHealth.Operational ? ArcIcons.Check : ProviderStatusTokens.IconOf(shownHealth), new Rect(startX, hCy - iconSize * 0.5f, iconSize, iconSize), iconColor);
                hLayout.Paint(dc, new Point(startX + iconSize + ProviderStatusTokens.HealthGap, hCy - hLayout.Height * 0.5f), new Paint(textColor));
            }
        }

        // 6. Uptime percentage (right aligned, tabular)
        {
            var (upText, upOp, upY) = _uptimeSwap.Sample();
            if (!string.IsNullOrEmpty(upText) && upOp > 0.01f)
            {
                var upLayout = _uptimeLayout.Get(textEngine, upText, Dashboard ? 12f : ProviderStatusTokens.NameFontSize, FontWeight.Normal, cells.Uptime.Width, tabular: true, ellipsis: false);
                Color upInk = ArcSpecialAiParts.WithAlpha(tokens.TextSecondary, tokens.TextSecondary.A * upOp);
                upLayout.Paint(
                    dc,
                    new Point(cells.Uptime.Right - upLayout.Width, cells.Uptime.Y + (cells.Uptime.Height - upLayout.Height) * 0.5f + upY),
                    new Paint(upInk));
            }
        }

        // 7. Chevron (only visible on incident rows, smoothly rotated 0 -> 180 deg)
        if (hasIncident)
        {
            float cSize = ProviderStatusTokens.ChevronColumnWidth;
            float cx = cells.Chevron.X + cells.Chevron.Width * 0.5f;
            float cy = cells.Chevron.Y + cells.Chevron.Height * 0.5f;
            dc.Save();
            if (Math.Abs(_chevronAngle) > 0.1)
            {
                dc.Translate(cx, cy);
                dc.Transform(Matrix3x2.CreateRotation((float)(_chevronAngle * Math.PI / 180.0)));
                dc.Translate(-cx, -cy);
            }
            icons.Draw(dc, ArcIcons.ChevronDown, new Rect(cx - cSize * 0.5f, cy - cSize * 0.5f, cSize, cSize), tokens.TextMuted);
            dc.Restore();
        }
    }
}

/// <summary>
/// Retained <see cref="DrawingSurface"/> engine for an expandable incident &amp; region timeline drawer
/// (1:1 port of <c>AiHeightBox</c> + <c>ProviderStatusUpdateView</c> rail):
/// smooth bounce-free spring height animation, incident title, region badges, stage-colored rail dots with hairline
/// connector from first to last dot, newest-first updates, and 160 ms fade-in for newly posted updates while open.
/// </summary>
internal sealed class ProviderStatusIncidentEngine
{
    internal bool Dashboard { get; set; }
    internal static readonly SpringSpec PanelSpring = SpringSpec.FromVisual(0.28, 0.0);
    private const double UpdateFadeDuration = 0.16;

    internal sealed class UpdateEntry
    {
        public required ProviderStatusUpdate Update { get; set; }
        public ProviderStatusStage Stage { get; set; }
        public string StageText { get; set; } = string.Empty;
        public string TimeText { get; set; } = string.Empty;
        public string Message { get; set; } = string.Empty;
        public double Opacity { get; set; } = 1.0;
        public bool FadingIn { get; set; }
        public CachedTextLayout StageLayout;
        public CachedTextLayout TimeLayout;
        public TextEngine? MsgEngine;
        public string? MsgText;
        public float MsgWidth;
        public TextLayout? MsgLayout;
    }

    private readonly List<UpdateEntry> _entries = new(4);
    private readonly List<string> _regions = new(4);
    private readonly List<CachedTextLayout> _regionLayouts = new(4);
    private string _incidentTimes = string.Empty;
    private CachedTextLayout _incidentTimesLayout;
    private TextEngine? _titleEngine;
    private string? _titleCachedText;
    private float _titleCachedWidth;
    private TextLayout? _titleCachedLayout;

    private string? _incidentId;
    private string _title = string.Empty;
    private bool _isExpanded;
    private bool _isNarrow;
    private bool _hasContent;

    // Animated spring height
    private double _height;
    private double _heightVel;
    private double _heightTarget;
    private double _heightX0;
    private double _heightV0;
    private double _heightElapsed;
    private bool _heightAnimating;
    private float _measuredContentHeight;
    private float _lastMeasureWidth = 640f;

    public bool IsExpanded => _isExpanded;
    public double CurrentHeight => _height;
    public IReadOnlyList<UpdateEntry> Entries => _entries;
    public IReadOnlyList<string> Regions => _regions;

    public bool IsAnimating
    {
        get
        {
            if (_heightAnimating) return true;
            for (int i = 0; i < _entries.Count; i++)
            {
                if (_entries[i].FadingIn) return true;
            }
            return false;
        }
    }

    public bool Sync(
        ProviderStatusItem item,
        ProviderStatusLabels labels,
        bool isExpanded,
        bool isNarrow,
        ArcMotionLevel motionLevel,
        bool instant)
    {
        _isNarrow = isNarrow;
        var incident = item.Incident;
        bool nextExpanded = isExpanded && incident is not null;
        bool changedExpanded = nextExpanded != _isExpanded;
        _isExpanded = nextExpanded;

        if (incident is not null)
        {
            _hasContent = true;
            _title = incident.Title ?? string.Empty;

            _regions.Clear();
            if (incident.AffectedRegions is { Count: > 0 } aff)
            {
                for (int i = 0; i < aff.Count; i++)
                {
                    if (!string.IsNullOrWhiteSpace(aff[i])) _regions.Add(aff[i]);
                }
            }
            else if (!string.IsNullOrWhiteSpace(item.Region))
            {
                _regions.Add(item.Region!);
            }

            bool sameIncident = string.Equals(_incidentId, incident.Id, StringComparison.Ordinal);
            if (!sameIncident)
            {
                _incidentId = incident.Id;
                _entries.Clear();
                instant = true;
            }

            var newest = ProviderStatusFormat.Newest(incident);
            if (Dashboard && newest.Count > 0)
            {
                _incidentTimes = "Started " + ProviderStatusFormat.TimeOf(newest[^1], labels);
                if (newest.Count > 1)
                    _incidentTimes += (newest[0].Stage == ProviderStatusStage.Resolved ? " · Resolved " : " · Updated ")
                        + ProviderStatusFormat.TimeOf(newest[0], labels);
            }
            bool fadeNew = !instant && _isExpanded && motionLevel == ArcMotionLevel.Full;
            var kept = new List<UpdateEntry>(newest.Count);
            for (int i = 0; i < newest.Count; i++)
            {
                var u = newest[i];
                UpdateEntry? existing = null;
                for (int j = 0; j < _entries.Count; j++)
                {
                    if (SameUpdate(_entries[j].Update, u))
                    {
                        existing = _entries[j];
                        break;
                    }
                }

                if (existing is null)
                {
                    existing = new UpdateEntry
                    {
                        Update = u,
                        Opacity = fadeNew ? 0.0 : 1.0,
                        FadingIn = fadeNew,
                    };
                }
                existing.Update = u;
                existing.Stage = u.Stage;
                existing.StageText = labels.StageText(u.Stage);
                existing.TimeText = ProviderStatusFormat.TimeOf(u, labels);
                existing.Message = u.Message ?? string.Empty;
                kept.Add(existing);
            }
            _entries.Clear();
            _entries.AddRange(kept);
        }
        else if (!nextExpanded && _height <= 0.1)
        {
            _hasContent = false;
        }

        if (instant || motionLevel != ArcMotionLevel.Full)
        {
            double snapTarget = nextExpanded ? _measuredContentHeight : 0.0;
            _height = snapTarget;
            _heightTarget = snapTarget;
            _heightVel = 0.0;
            _heightAnimating = false;
            for (int i = 0; i < _entries.Count; i++)
            {
                _entries[i].Opacity = 1.0;
                _entries[i].FadingIn = false;
            }
        }
        else if (changedExpanded)
        {
            StartHeightSpring(nextExpanded ? _measuredContentHeight : 0.0);
        }

        return changedExpanded || _heightAnimating;
    }

    public bool Step(double dt, ArcMotionLevel motionLevel, out bool heightChanged)
    {
        heightChanged = false;
        bool dirty = false;

        if (_heightAnimating)
        {
            if (motionLevel != ArcMotionLevel.Full)
            {
                _height = _heightTarget;
                _heightVel = 0.0;
                _heightAnimating = false;
                heightChanged = true;
                dirty = true;
            }
            else
            {
                double prev = _height;
                _heightElapsed += dt;
                var (dx, v) = SpringSolver.Evaluate(PanelSpring, _heightX0, _heightV0, _heightElapsed);
                _height = Math.Max(0.0, _heightTarget + dx);
                _heightVel = v;
                if ((Math.Abs(dx) < 0.35 && Math.Abs(v) < 1.0) || _heightElapsed > 2.2)
                {
                    _height = _heightTarget;
                    _heightVel = 0.0;
                    _heightAnimating = false;
                }
                if (Math.Abs(_height - prev) > 0.15)
                {
                    heightChanged = true;
                }
                dirty = true;
            }
        }

        for (int i = 0; i < _entries.Count; i++)
        {
            var e = _entries[i];
            if (!e.FadingIn) continue;
            if (motionLevel != ArcMotionLevel.Full)
            {
                e.Opacity = 1.0;
                e.FadingIn = false;
            }
            else
            {
                e.Opacity = Math.Min(1.0, e.Opacity + dt / UpdateFadeDuration);
                if (e.Opacity >= 1.0)
                {
                    e.Opacity = 1.0;
                    e.FadingIn = false;
                }
            }
            dirty = true;
        }

        return dirty;
    }

    public void Snap()
    {
        _height = _isExpanded ? _measuredContentHeight : 0.0;
        _heightTarget = _height;
        _heightVel = 0.0;
        _heightAnimating = false;
        for (int i = 0; i < _entries.Count; i++)
        {
            _entries[i].Opacity = 1.0;
            _entries[i].FadingIn = false;
        }
    }

    public Size Measure(TextEngine textEngine, float availableWidth, ArcMotionLevel motionLevel)
    {
        float w = float.IsFinite(availableWidth) && availableWidth > 0f ? availableWidth : _lastMeasureWidth;
        _lastMeasureWidth = w;

        if (!_hasContent && !_isExpanded)
        {
            _measuredContentHeight = 0f;
            _height = 0.0;
            _heightTarget = 0.0;
            _heightAnimating = false;
            return new Size(w, 0f);
        }

        float full = ComputeContentHeight(textEngine, w);
        bool targetChanged = MathF.Abs(full - _measuredContentHeight) > 0.5f;
        _measuredContentHeight = full;

        double desired = _isExpanded ? full : 0.0;
        if (motionLevel != ArcMotionLevel.Full)
        {
            _height = desired;
            _heightTarget = desired;
            _heightAnimating = false;
        }
        else if (targetChanged && _isExpanded)
        {
            if (_height <= 0.5 && !_heightAnimating)
            {
                // First measure while already expanded (e.g. initial ExpandedId)
                _height = desired;
                _heightTarget = desired;
            }
            else
            {
                StartHeightSpring(desired);
            }
        }
        else if (!_heightAnimating && Math.Abs(_height - desired) > 0.5)
        {
            StartHeightSpring(desired);
        }

        return new Size(w, (float)Math.Max(0.0, _height));
    }

    public void Paint(DrawingContext dc, TextEngine textEngine, Size size, ArcDesignTokens tokens)
    {
        if (!_hasContent || size.Width <= 1f || size.Height <= 0.5f)
        {
            return;
        }

        float padL = Dashboard ? 48f : _isNarrow ? ProviderStatusTokens.NarrowRowPadLeft : ProviderStatusTokens.PanelPadLeft;
        float padR = _isNarrow && !Dashboard ? ProviderStatusTokens.NarrowRowPadRight : ProviderStatusTokens.PanelPadRight;
        float padT = _isNarrow && !Dashboard ? 4f : 2f;
        float contentW = MathF.Max(80f, size.Width - padL - padR);

        float alpha = _measuredContentHeight > 1f
            ? Math.Clamp((float)(_height / Math.Min(48f, _measuredContentHeight)), 0f, 1f)
            : 1f;
        if (alpha <= 0.01f) return;

        dc.Save();
        dc.ClipRect(new Rect(0f, 0f, size.Width, size.Height));

        if (Dashboard)
        {
            var background = new RoundRect(new Rect(8f, -14f, size.Width - 16f, size.Height + 14f), 14f);
            dc.FillRoundRect(background, ArcSpecialAiParts.WithAlpha(tokens.SurfaceMuted, alpha));
        }
        float y = padT;

        // 1. Incident title
        if (!string.IsNullOrEmpty(_title))
        {
            var titleLayout = GetTitleLayout(textEngine, Dashboard && !_isNarrow ? MathF.Max(72f, contentW - 128f) : contentW);
            titleLayout.Paint(dc, new Point(padL, y), new Paint(ArcSpecialAiParts.WithAlpha(tokens.Foreground, tokens.Foreground.A * alpha)));
            if (Dashboard)
            {
                var times = _incidentTimesLayout.Get(textEngine, _incidentTimes, 12f, FontWeight.Normal, contentW);
                times.Paint(dc, new Point(padL, y + titleLayout.Height), new Paint(ArcSpecialAiParts.WithAlpha(tokens.TextMuted, alpha)));
            }
            y += titleLayout.Height + (Dashboard ? 28f : _regions.Count > 0 ? 8f : 12f);
        }

        // 2. Optional affected region pills
        if (_regions.Count > 0)
        {
            float rx = padL;
            const float pillH = 20f;
            const float pillPadX = 7f;
            Color pillBg = ArcSpecialAiParts.WithAlpha(ProviderStatusTokens.ResolveRegionPillBackground(tokens), alpha);
            Color pillBorder = ArcSpecialAiParts.WithAlpha(ProviderStatusTokens.ResolveRegionPillBorder(tokens), alpha);
            Color pillText = ArcSpecialAiParts.WithAlpha(tokens.TextSecondary, tokens.TextSecondary.A * alpha);
            var pillStroke = new Stroke(1f);

            for (int i = 0; i < _regions.Count; i++)
            {
                var rLayout = GetRegionLayout(i, textEngine, _regions[i], contentW);
                float pw = rLayout.Width + pillPadX * 2f;
                if (rx > padL && rx + pw > padL + contentW)
                {
                    rx = padL;
                    y += pillH + 5f;
                }
                var pr = new Rect(rx, y, pw, pillH);
                dc.FillRoundRect(new RoundRect(pr, 5f), pillBg);
                dc.StrokeRoundRect(new RoundRect(pr, 5f), pillBorder, pillStroke);
                rLayout.Paint(dc, new Point(rx + pillPadX, y + (pillH - rLayout.Height) * 0.5f), new Paint(pillText));
                rx += pw + 6f;
            }
            y += pillH + 12f;
        }

        // 3. Updates timeline with rail dots and hairline
        float textX = padL + (Dashboard ? 20f : ProviderStatusTokens.RailWidth);
        float textW = MathF.Max(60f, contentW - (Dashboard ? 20f : ProviderStatusTokens.RailWidth));
        float dotX = padL;
        float lineX = padL + (ProviderStatusTokens.DotSize - 1f) * 0.5f;
        Color railColor = ArcSpecialAiParts.WithAlpha(tokens.Border, tokens.Border.A * alpha);

        int count = _entries.Count;
        for (int i = 0; i < count; i++)
        {
            var entry = _entries[i];
            float entryAlpha = (float)(alpha * entry.Opacity);
            bool first = i == 0;
            bool last = i == count - 1;

            var stageLayout = entry.StageLayout.Get(textEngine, entry.StageText, Dashboard ? 12f : ProviderStatusTokens.UpdateFontSize, FontWeight.Medium, MathF.Max(20f, textW));
            TextLayout? timeLayout = !string.IsNullOrEmpty(entry.TimeText)
                ? entry.TimeLayout.Get(textEngine, entry.TimeText, 12f, FontWeight.Normal, MathF.Max(20f, textW), tabular: true)
                : null;
            var msgLayout = GetMessageLayout(entry, textEngine, textW);

            float headH = MathF.Max(Dashboard ? 20f : ProviderStatusTokens.UpdateLineHeight, stageLayout.Height);
            float blockH = headH + 2f + msgLayout.Height;
            float rowSpan = blockH + (last ? 0f : Dashboard ? 12f : ProviderStatusTokens.UpdateGap);

            // Rail hairline (hidden if single entry; runs from first dot center to last dot center)
            if (!(first && last))
            {
                float dotCenterY = y + ProviderStatusTokens.DotTop + ProviderStatusTokens.DotSize * 0.5f;
                float lineTop = first ? dotCenterY : y;
                float lineBottom = last ? dotCenterY : y + rowSpan;
                if (lineBottom > lineTop)
                {
                    dc.FillRect(new Rect(lineX, lineTop, 1f, lineBottom - lineTop), railColor);
                }
            }

            // Stage dot
            Color dotColor = Dashboard ? first ? tokens.Foreground : tokens.Border : ProviderStatusTokens.ResolveStageColor(tokens, entry.Stage);
            float dotR = Dashboard ? 3.5f : ProviderStatusTokens.DotSize * 0.5f;
            dc.FillCircle(
                new Point(dotX + dotR, y + ProviderStatusTokens.DotTop + dotR),
                dotR,
                ArcSpecialAiParts.WithAlpha(dotColor, dotColor.A * entryAlpha));

            // Stage + tabular time
            stageLayout.Paint(
                dc,
                new Point(textX, y + (headH - stageLayout.Height) * 0.5f),
                new Paint(ArcSpecialAiParts.WithAlpha(tokens.Foreground, tokens.Foreground.A * entryAlpha)));
            if (timeLayout is not null)
            {
                timeLayout.Paint(
                    dc,
                    new Point(textX + stageLayout.Width + 8f, y + (headH - timeLayout.Height) * 0.5f),
                    new Paint(ArcSpecialAiParts.WithAlpha(tokens.TextMuted, tokens.TextMuted.A * entryAlpha)));
            }

            // Message
            msgLayout.Paint(
                dc,
                new Point(textX, y + headH + 2f),
                new Paint(ArcSpecialAiParts.WithAlpha(tokens.TextSecondary, tokens.TextSecondary.A * entryAlpha)));

            y += rowSpan;
        }

        dc.Restore();
    }

    private float ComputeContentHeight(TextEngine textEngine, float width)
    {
        float padL = Dashboard ? 48f : _isNarrow ? ProviderStatusTokens.NarrowRowPadLeft : ProviderStatusTokens.PanelPadLeft;
        float padR = _isNarrow && !Dashboard ? ProviderStatusTokens.NarrowRowPadRight : ProviderStatusTokens.PanelPadRight;
        float padT = _isNarrow && !Dashboard ? 4f : 2f;
        float padB = Dashboard ? _isNarrow ? 63f : 16f : _isNarrow ? 8f : 12f;
        float contentW = MathF.Max(80f, width - padL - padR);

        float y = padT;
        if (!string.IsNullOrEmpty(_title))
        {
            var titleLayout = GetTitleLayout(textEngine, Dashboard && !_isNarrow ? MathF.Max(72f, contentW - 128f) : contentW);
            y += titleLayout.Height + (Dashboard ? 28f : _regions.Count > 0 ? 8f : 12f);
        }

        if (_regions.Count > 0)
        {
            float rx = padL;
            const float pillH = 20f;
            const float pillPadX = 7f;
            for (int i = 0; i < _regions.Count; i++)
            {
                var rLayout = GetRegionLayout(i, textEngine, _regions[i], contentW);
                float pw = rLayout.Width + pillPadX * 2f;
                if (rx > padL && rx + pw > padL + contentW)
                {
                    rx = padL;
                    y += pillH + 5f;
                }
                rx += pw + 6f;
            }
            y += pillH + 12f;
        }

        float textW = MathF.Max(60f, contentW - (Dashboard ? 20f : ProviderStatusTokens.RailWidth));
        int count = _entries.Count;
        for (int i = 0; i < count; i++)
        {
            var entry = _entries[i];
            var stageLayout = entry.StageLayout.Get(textEngine, entry.StageText, Dashboard ? 12f : ProviderStatusTokens.UpdateFontSize, FontWeight.Medium, MathF.Max(20f, textW));
            var msgLayout = GetMessageLayout(entry, textEngine, textW);
            float headH = MathF.Max(Dashboard ? 20f : ProviderStatusTokens.UpdateLineHeight, stageLayout.Height);
            y += headH + 2f + msgLayout.Height + (i == count - 1 ? 0f : Dashboard ? 12f : ProviderStatusTokens.UpdateGap);
        }

        return y + padB;
    }

    private TextLayout GetTitleLayout(TextEngine engine, float contentW)
    {
        float qw = MathF.Max(40f, contentW);
        if (_titleCachedLayout is not null
            && ReferenceEquals(_titleEngine, engine)
            && string.Equals(_titleCachedText, _title, StringComparison.Ordinal)
            && MathF.Abs(_titleCachedWidth - qw) <= 0.5f)
        {
            return _titleCachedLayout;
        }
        _titleCachedLayout = CreateWrapped(engine, _title, Dashboard ? 13f : ProviderStatusTokens.NameFontSize, FontWeight.Medium, qw);
        _titleEngine = engine;
        _titleCachedText = _title;
        _titleCachedWidth = qw;
        return _titleCachedLayout;
    }

    private TextLayout GetRegionLayout(int index, TextEngine engine, string text, float contentW)
    {
        while (_regionLayouts.Count <= index)
        {
            _regionLayouts.Add(default);
        }
        var cache = _regionLayouts[index];
        var layout = cache.Get(engine, text, 11f, FontWeight.Medium, MathF.Max(20f, contentW), mono: true);
        _regionLayouts[index] = cache;
        return layout;
    }

    private TextLayout GetMessageLayout(UpdateEntry entry, TextEngine engine, float textW)
    {
        float qw = MathF.Max(40f, textW);
        if (entry.MsgLayout is not null
            && ReferenceEquals(entry.MsgEngine, engine)
            && string.Equals(entry.MsgText, entry.Message, StringComparison.Ordinal)
            && MathF.Abs(entry.MsgWidth - qw) <= 0.5f)
        {
            return entry.MsgLayout;
        }
        entry.MsgLayout = CreateWrapped(engine, entry.Message, Dashboard ? 12f : ProviderStatusTokens.UpdateFontSize, FontWeight.Normal, qw);
        entry.MsgEngine = engine;
        entry.MsgText = entry.Message;
        entry.MsgWidth = qw;
        return entry.MsgLayout;
    }

    private void StartHeightSpring(double target)
    {
        _heightX0 = _height - target;
        _heightV0 = _heightVel;
        _heightTarget = target;
        _heightElapsed = 0.0;
        _heightAnimating = Math.Abs(_heightX0) > 0.25 || Math.Abs(_heightV0) > 0.5;
        if (!_heightAnimating)
        {
            _height = target;
            _heightVel = 0.0;
        }
    }

    private static bool SameUpdate(ProviderStatusUpdate a, ProviderStatusUpdate b) =>
        ReferenceEquals(a, b) || (a.Stage == b.Stage && a.At == b.At && a.AtText == b.AtText && a.Message == b.Message);

    private TextLayout CreateWrapped(TextEngine engine, string text, float fontSize, FontWeight weight, float maxWidth)
    {
        var style = new TextStyle
        {
            FontFamilies = ProviderStatusTokens.UiFonts,
            FontSize = fontSize,
            FontWeight = weight,
            Color = Color.Black,
            LetterSpacing = Dashboard ? .12f : 0f,
            LineHeight = Dashboard ? new LineHeight(new PixelLineHeight(20f)) : null,
        };
        return engine.CreateLayout(text, new ParagraphStyle { TextStyle = style }, MathF.Max(40f, maxWidth));
    }

    private static TextLayout CreateSingleLine(TextEngine engine, string text, float fontSize, FontWeight weight, float maxWidth, bool tabular = false, bool mono = false)
    {
        var style = new TextStyle
        {
            FontFamilies = mono ? ProviderStatusTokens.MonoFonts : ProviderStatusTokens.UiFonts,
            FontSize = fontSize,
            FontWeight = weight,
            Color = Color.Black,
            Features = tabular ? s_tabular : null,
        };
        return engine.CreateLayout(text, new ParagraphStyle { TextStyle = style, MaxLines = 1, Ellipsis = ParagraphStyle.HorizontalEllipsis }, MathF.Max(20f, maxWidth));
    }

    private static readonly FontFeature[] s_tabular = [new FontFeature("tnum", 1)];
}

/// <summary>
/// Shared card-level floating day tooltip rendered on a pointer-events-none overlay <see cref="DrawingSurface"/>
/// (1:1 port of official <c>TKCode.Arc.ProviderStatusDayTip</c>): inverted Arc tooltip surface, date / "Today",
/// tinted health glyph + health text + tabular uptime %, optional incident count &amp; duration line, and optional
/// wrapped note. Scrubbing between days updates text and position in place with zero DOM rebuilds.
/// </summary>
internal sealed class ProviderStatusTooltipEngine
{
    internal bool Dashboard { get; set; }
    private const double EnterDuration = 0.14;
    private const float EnterOffsetPx = 3f;
    private const float EnterMinScale = 0.97f;

    private bool _isOpen;
    private double _enterProgress;
    private Rect _anchorInCard;
    private ProviderStatusDayCell _cell;
    private string _dateText = string.Empty;
    private string _healthText = string.Empty;
    private string? _uptimeText;
    private string? _incidentText;
    private string? _noteText;
    private Rect _lastPaintedRect;

    public bool IsOpen => _isOpen;
    public string DateText => _dateText;
    public string HealthText => _healthText;
    public string? UptimeText => _uptimeText;
    public string? IncidentText => _incidentText;
    public string? NoteText => _noteText;
    public Rect AnchorInCard => _anchorInCard;
    public Rect LastPaintedRect => _lastPaintedRect;

    public bool IsAnimating(ArcMotionLevel motionLevel)
        => _isOpen && motionLevel == ArcMotionLevel.Full && _enterProgress < 1.0;

    public void Show(
        ProviderStatusDayCell cell,
        bool isToday,
        Rect anchorInCard,
        ProviderStatusLabels labels,
        ArcMotionLevel motionLevel)
    {
        bool wasOpen = _isOpen;
        _isOpen = true;
        _cell = cell;
        _anchorInCard = anchorInCard;

        _dateText = cell.FormatDate(isToday, labels);
        _healthText = Dashboard && cell.Health == ProviderStatusHealth.Operational ? "No incidents" : cell.Health is { } h ? labels.HealthText(h) : labels.NoData;
        _uptimeText = cell.Uptime is { } u ? labels.DayUptime(labels.Percent(u)) : null;
        string inc = labels.DayIncidents(cell.IncidentCount, cell.IncidentDuration);
        _incidentText = string.IsNullOrWhiteSpace(inc) ? null : inc;
        _noteText = string.IsNullOrWhiteSpace(cell.Note) ? null : cell.Note;

        // Moving between days never re-triggers the enter animation; only opening from closed does.
        if (!wasOpen)
        {
            _enterProgress = motionLevel == ArcMotionLevel.Full ? 0.0 : 1.0;
        }
    }

    public bool Hide()
    {
        if (!_isOpen) return false;
        _isOpen = false;
        _enterProgress = 0.0;
        _lastPaintedRect = Rect.Empty;
        return true;
    }

    public bool Step(double dt, ArcMotionLevel motionLevel)
    {
        if (!_isOpen || _enterProgress >= 1.0)
        {
            return false;
        }
        if (motionLevel != ArcMotionLevel.Full)
        {
            _enterProgress = 1.0;
            return true;
        }
        _enterProgress = Math.Min(1.0, _enterProgress + dt / EnterDuration);
        return true;
    }

    public void Paint(DrawingContext dc, TextEngine textEngine, Size cardSize, ArcDesignTokens tokens, ProviderStatusIconCache icons)
    {
        if (!_isOpen || cardSize.Width <= 1f || cardSize.Height <= 1f)
        {
            return;
        }

        float padX = ProviderStatusTokens.TipPadX;
        float padY = ProviderStatusTokens.TipPadY;
        float maxInnerW = MathF.Min(ProviderStatusTokens.TipMaxWidth - padX * 2f, MathF.Max(120f, cardSize.Width - 24f - padX * 2f));

        var dateLayout = MakeSingle(textEngine, _dateText, 12f, FontWeight.Medium, maxInnerW);
        var healthLayout = MakeSingle(textEngine, _healthText, 12f, FontWeight.Normal, maxInnerW);
        TextLayout? uptimeLayout = _uptimeText is { Length: > 0 } ut
            ? MakeSingle(textEngine, ut, 12f, FontWeight.Normal, maxInnerW, tabular: true)
            : null;
        TextLayout? incidentLayout = _incidentText is { Length: > 0 } it
            ? MakeWrapped(textEngine, it, 11.5f, FontWeight.Medium, maxInnerW)
            : null;
        TextLayout? noteLayout = _noteText is { Length: > 0 } nt
            ? MakeWrapped(textEngine, nt, 12f, FontWeight.Normal, maxInnerW)
            : null;

        const float iconSize = 13f;
        float row2W = iconSize + 6f + healthLayout.Width + (uptimeLayout is not null ? 6f + uptimeLayout.Width : 0f);
        float innerW = MathF.Max(dateLayout.Width, row2W);
        if (incidentLayout is not null) innerW = MathF.Max(innerW, incidentLayout.Width);
        if (noteLayout is not null) innerW = MathF.Max(innerW, noteLayout.Width);
        innerW = MathF.Min(maxInnerW, innerW);

        float row2H = MathF.Max(iconSize, MathF.Max(healthLayout.Height, uptimeLayout?.Height ?? 0f));
        float innerH = dateLayout.Height + ProviderStatusTokens.TipGap + row2H;
        if (incidentLayout is not null) innerH += ProviderStatusTokens.TipGap + 1f + incidentLayout.Height;
        if (noteLayout is not null) innerH += ProviderStatusTokens.TipGap + 1f + noteLayout.Height;

        if (Dashboard)
        {
            innerW = MathF.Min(maxInnerW, MathF.Max(158f, noteLayout?.Width ?? 0f));
            innerH = 35f + (noteLayout?.Height ?? 0f);
        }
        float tipW = innerW + padX * 2f;
        float tipH = innerH + padY * 2f;

        // Anchor centered horizontally over the tick, 8px above (flip below if near top edge of card)
        float anchorCx = _anchorInCard.X + _anchorInCard.Width * 0.5f;
        float tipX = Math.Clamp(anchorCx - tipW * 0.5f, 8f, MathF.Max(8f, cardSize.Width - tipW - 8f));
        float aboveY = _anchorInCard.Y - ProviderStatusTokens.TipOffset - tipH;
        float tipY = aboveY >= 4f
            ? aboveY
            : MathF.Min(cardSize.Height - tipH - 4f, _anchorInCard.Bottom + ProviderStatusTokens.TipOffset);

        float ease = (float)ProviderStatusTokens.CssEaseOut(_enterProgress);
        float offsetY = EnterOffsetPx * (1f - ease);
        float scale = EnterMinScale + (1f - EnterMinScale) * ease;
        float alpha = Math.Clamp(ease, 0f, 1f);
        if (alpha <= 0.01f) return;

        var tipRect = new Rect(tipX, tipY + offsetY, tipW, tipH);
        _lastPaintedRect = tipRect;

        Color bg = ArcSpecialAiParts.WithAlpha(Dashboard ? tokens.Surface : ProviderStatusTokens.ResolveTooltipBackground(tokens), alpha);
        Color fg = ArcSpecialAiParts.WithAlpha(Dashboard ? tokens.Foreground : tokens.Background, alpha);
        Color fgMuted = ArcSpecialAiParts.WithAlpha(Dashboard ? tokens.TextSecondary : tokens.Background, Dashboard ? alpha : 0.72f * alpha);
        Color fgMeta = ArcSpecialAiParts.WithAlpha(tokens.Background, 0.84f * alpha);
        Color border = ArcSpecialAiParts.WithAlpha(Dashboard ? tokens.BorderSubtle : ProviderStatusTokens.ResolveTooltipBorder(tokens), alpha);

        dc.Save();
        if (scale < 0.999f)
        {
            float cx = tipRect.X + tipRect.Width * 0.5f;
            float cy = tipRect.Y + tipRect.Height * 0.5f;
            dc.Translate(cx, cy);
            dc.Transform(Matrix3x2.CreateScale(scale));
            dc.Translate(-cx, -cy);
        }

        // Subtle drop shadow + inverted rounded pill
        dc.FillRoundRect(
            new RoundRect(new Rect(tipRect.X, tipRect.Y + 4f, tipRect.Width, tipRect.Height), ProviderStatusTokens.TipCornerRadius),
            new Color(0f, 0f, 0f, (tokens.IsDark ? 0.34f : 0.14f) * alpha));
        dc.FillRoundRect(new RoundRect(tipRect, ProviderStatusTokens.TipCornerRadius), bg);
        dc.StrokeRoundRect(new RoundRect(tipRect, ProviderStatusTokens.TipCornerRadius), border, new Stroke(1f));

        float y = tipRect.Y + padY;
        float x = tipRect.X + padX;
        dateLayout.Paint(dc, new Point(x, y), new Paint(fg));
        y += dateLayout.Height + ProviderStatusTokens.TipGap;

        Color iconColor = _cell.Health is { } h
            ? ArcSpecialAiParts.WithAlpha(ProviderStatusTokens.ResolveHealthColor(tokens, h), alpha)
            : fg;
        icons.Draw(dc, Dashboard && _cell.Health == ProviderStatusHealth.Operational ? ArcIcons.Check : ProviderStatusTokens.IconOf(_cell.Health), new Rect(x, y + (row2H - iconSize) * 0.5f, iconSize, iconSize), iconColor);

        float hx = x + iconSize + 6f;
        healthLayout.Paint(dc, new Point(hx, y + (row2H - healthLayout.Height) * 0.5f), new Paint(Dashboard ? iconColor : fg));
        if (uptimeLayout is not null)
        {
            var at = Dashboard ? new Point(tipRect.Right - padX - uptimeLayout.Width, tipRect.Y + padY)
                : new Point(hx + healthLayout.Width + 6f, y + (row2H - uptimeLayout.Height) * .5f);
            uptimeLayout.Paint(dc, at, new Paint(fgMuted));
        }
        y += row2H;

        if (incidentLayout is not null)
        {
            y += ProviderStatusTokens.TipGap + 1f;
            incidentLayout.Paint(dc, new Point(x, y), new Paint(fgMeta));
            y += incidentLayout.Height;
        }

        if (noteLayout is not null)
        {
            y += ProviderStatusTokens.TipGap + 1f;
            noteLayout.Paint(dc, new Point(x, y), new Paint(fgMuted));
        }

        dc.Restore();
    }

    private static TextLayout MakeSingle(TextEngine engine, string text, float fontSize, FontWeight weight, float maxWidth, bool tabular = false)
    {
        var style = new TextStyle
        {
            FontFamilies = ProviderStatusTokens.UiFonts,
            FontSize = fontSize,
            FontWeight = weight,
            Color = Color.Black,
            Features = tabular ? s_tabular : null,
        };
        return engine.CreateLayout(text, new ParagraphStyle { TextStyle = style, MaxLines = 1, Ellipsis = ParagraphStyle.HorizontalEllipsis }, MathF.Max(24f, maxWidth));
    }

    private static TextLayout MakeWrapped(TextEngine engine, string text, float fontSize, FontWeight weight, float maxWidth)
    {
        var style = new TextStyle
        {
            FontFamilies = ProviderStatusTokens.UiFonts,
            FontSize = fontSize,
            FontWeight = weight,
            Color = Color.Black,
        };
        return engine.CreateLayout(text, new ParagraphStyle { TextStyle = style }, MathF.Max(24f, maxWidth));
    }

    private static readonly FontFeature[] s_tabular = [new FontFeature("tnum", 1)];
}
