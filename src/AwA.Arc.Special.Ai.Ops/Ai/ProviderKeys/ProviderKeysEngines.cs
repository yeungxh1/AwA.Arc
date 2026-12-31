using System;
using System.Numerics;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using AwAUI.Svg;
using AwAUI.Text;
using AwAUI.UI;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// Critically-damped bounce-free spring for smooth inline form drawer expand/collapse without DOM rebuilds.
/// </summary>
internal struct ProviderKeysDrawerSpring
{
    private const double Stiffness = 380.0;
    private const double Damping = 36.0;
    private const double PosEps = 0.002;
    private const double VelEps = 0.004;

    public double Value { get; private set; }
    public double Velocity { get; private set; }
    public double Target { get; private set; }
    public bool IsAnimating { get; private set; }

    public void SetTarget(double target, ArcMotionLevel motionLevel)
    {
        Target = Math.Clamp(target, 0.0, 1.0);
        if (motionLevel == ArcMotionLevel.Off)
        {
            Value = Target;
            Velocity = 0.0;
            IsAnimating = false;
            return;
        }
        if (Math.Abs(Value - Target) > PosEps || Math.Abs(Velocity) > VelEps)
        {
            IsAnimating = true;
        }
    }

    public void Snap(double value)
    {
        Value = Math.Clamp(value, 0.0, 1.0);
        Target = Value;
        Velocity = 0.0;
        IsAnimating = false;
    }

    public bool Step(double dt, ArcMotionLevel motionLevel)
    {
        if (!IsAnimating)
        {
            return false;
        }
        if (motionLevel == ArcMotionLevel.Off)
        {
            Snap(Target);
            return false;
        }
        double clampedDt = Math.Clamp(dt, 0.0, 0.05);
        if (motionLevel == ArcMotionLevel.Reduced)
        {
            // Gentle fast linear/ease approach without bounce
            double step = clampedDt / 0.14;
            if (Value < Target) Value = Math.Min(Target, Value + step);
            else Value = Math.Max(Target, Value - step);
            Velocity = 0.0;
            if (Math.Abs(Value - Target) <= PosEps)
            {
                Snap(Target);
                return false;
            }
            return true;
        }

        // Semi-implicit Euler sub-stepped twice for stability
        double subDt = clampedDt * 0.5;
        for (int i = 0; i < 2; i++)
        {
            double disp = Value - Target;
            double acc = -Stiffness * disp - Damping * Velocity;
            Velocity += acc * subDt;
            Value += Velocity * subDt;
        }

        if (Math.Abs(Value - Target) <= PosEps && Math.Abs(Velocity) <= VelEps)
        {
            Snap(Target);
            return false;
        }
        Value = Math.Clamp(Value, 0.0, 1.02);
        return true;
    }
}

/// <summary>
/// Zero-DOM-rebuild crossfading label swapper (100ms out -> 160ms in + 2px rise in Full motion, fade-only in Reduced,
/// instant in Off).
/// </summary>
internal struct ProviderKeysTextSwap
{
    private const double OutDuration = 0.09;
    private const double InDuration = 0.16;
    private const double TotalDuration = OutDuration + InDuration;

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

    public readonly (string Text, float Opacity, float OffsetY) Sample(ArcMotionLevel motionLevel)
    {
        if (!IsAnimating || Previous is null)
        {
            return (Current ?? string.Empty, 1f, 0f);
        }
        if (Elapsed < OutDuration)
        {
            float p = (float)ProviderKeysTokens.StandardEase(Elapsed / OutDuration);
            return (Previous, Math.Clamp(1f - p, 0f, 1f), 0f);
        }
        float inT = (float)ProviderKeysTokens.StandardEase((Elapsed - OutDuration) / InDuration);
        float rise = motionLevel == ArcMotionLevel.Full ? 2f * (1f - inT) : 0f;
        return (Current ?? string.Empty, Math.Clamp(inT, 0f, 1f), rise);
    }
}

/// <summary>
/// Shared vector painters for <see cref="ProviderKeys"/>: 270° spinning arc, draining countdown rings, and animated
/// green checkmark draw-in with zero per-frame allocations in steady state.
/// </summary>
internal static class ProviderKeysVectorPainter
{
    private static readonly VectorPath s_unitCircle = BuildArcPath(0f, MathF.Tau, 40);
    private static readonly VectorPath s_spinnerArc270 = BuildArcPath(-MathF.PI * 0.5f, MathF.PI * 1.5f, 30);

    public static void DrawSpinner(
        DrawingContext dc,
        Point center,
        float diameter,
        float strokeWidth,
        float angleRad,
        Color color)
    {
        float radius = (diameter - strokeWidth) * 0.5f;
        if (radius <= 0.5f || color.A <= 0.002f) return;

        var stroke = new Stroke(strokeWidth / radius, StrokeCap.Round, StrokeJoin.Round);
        dc.Save();
        dc.Translate(center.X, center.Y);
        dc.Transform(Matrix3x2.CreateScale(radius));
        dc.Transform(Matrix3x2.CreateRotation(angleRad));
        dc.StrokePath(s_spinnerArc270, color, stroke);
        dc.Restore();
    }

    public static void DrawCountdownRing(
        DrawingContext dc,
        Point center,
        float diameter,
        float strokeWidth,
        double fraction,
        Color trackColor,
        Color inkColor)
    {
        float radius = (diameter - strokeWidth) * 0.5f;
        if (radius <= 0.5f) return;

        var stroke = new Stroke(strokeWidth / radius, StrokeCap.Round, StrokeJoin.Round);
        dc.Save();
        dc.Translate(center.X, center.Y);
        dc.Transform(Matrix3x2.CreateScale(radius));
        if (trackColor.A > 0.002f)
        {
            dc.StrokePath(s_unitCircle, trackColor, stroke);
        }

        double clamped = Math.Clamp(fraction, 0.0, 1.0);
        if (clamped > 0.005 && inkColor.A > 0.002f)
        {
            if (clamped >= 0.995)
            {
                dc.StrokePath(s_unitCircle, inkColor, stroke);
            }
            else
            {
                var arc = BuildArcPath(-MathF.PI * 0.5f, (float)(clamped * Math.Tau), Math.Max(8, (int)Math.Ceiling(clamped * 36.0)));
                dc.StrokePath(arc, inkColor, stroke);
            }
        }
        dc.Restore();
    }

    /// <summary>
    /// Draws a crisp circle-check icon with animated checkmark stroke draw-in (<paramref name="progress"/> 0..1).
    /// </summary>
    public static void DrawAnimatedCircleCheck(
        DrawingContext dc,
        Point center,
        float diameter,
        float progress,
        Color color)
    {
        if (color.A <= 0.002f || diameter <= 1f) return;
        float clamped = Math.Clamp(progress, 0f, 1f);
        float radius = (diameter - 1.6f) * 0.5f;
        if (radius <= 0.5f) return;

        var stroke = new Stroke(1.5f / radius, StrokeCap.Round, StrokeJoin.Round);
        dc.Save();
        dc.Translate(center.X, center.Y);
        dc.Transform(Matrix3x2.CreateScale(radius));

        // Outer circle fades/scales smoothly in the first 45%
        float circleAlpha = Math.Clamp(clamped / 0.45f, 0f, 1f);
        if (circleAlpha > 0.01f)
        {
            dc.StrokePath(s_unitCircle, ArcSpecialAiParts.WithAlpha(color, color.A * circleAlpha), stroke);
        }

        // Checkmark polyline: (-0.42, 0.04) -> (-0.12, 0.34) -> (0.44, -0.28)
        float checkT = Math.Clamp((clamped - 0.15f) / 0.85f, 0f, 1f);
        if (checkT > 0.01f)
        {
            const float x0 = -0.40f, y0 = 0.04f;
            const float x1 = -0.10f, y1 = 0.34f;
            const float x2 = 0.42f, y2 = -0.26f;

            var pb = new PathBuilder();
            pb.MoveTo(x0, y0);
            if (checkT <= 0.40f)
            {
                float seg = checkT / 0.40f;
                pb.LineTo(x0 + (x1 - x0) * seg, y0 + (y1 - y0) * seg);
            }
            else
            {
                float seg = (checkT - 0.40f) / 0.60f;
                pb.LineTo(x1, y1);
                pb.LineTo(x1 + (x2 - x1) * seg, y1 + (y2 - y1) * seg);
            }
            dc.StrokePath(pb.ToPath(), color, stroke);
        }

        dc.Restore();
    }

    private static VectorPath BuildArcPath(float startAngle, float sweepAngle, int segments)
    {
        var pb = new PathBuilder();
        int n = Math.Max(4, segments);
        for (int i = 0; i <= n; i++)
        {
            float a = startAngle + sweepAngle * (i / (float)n);
            float x = MathF.Cos(a);
            float y = MathF.Sin(a);
            if (i == 0) pb.MoveTo(x, y);
            else pb.LineTo(x, y);
        }
        return pb.ToPath();
    }
}

/// <summary>
/// Retained <see cref="DrawingSurface"/> engine for a provider row's left identity block:
/// 32x32 tinted rounded mark/monogram, provider name, and crossfading masked/revealed/removed key line,
/// or animated skeleton placeholder bars when <see cref="ProviderKeys.IsLoading"/> is true.
/// </summary>
internal sealed class ProviderKeysRowInfoEngine
{
    public bool Example { get; set; }
    private readonly ProviderKeysIconCache _icons;
    private ProviderKeyProvider _provider;
    private SvgDocument? _markDoc;
    private string? _markSvgSource;
    private ProviderKeysTextSwap _keySwap;
    private bool _keyMono;
    private bool _keyStrong;
    private bool _isPlaceholder;
    private float _shimmerPhase;

    private CachedTextLayout _monogramLayout;
    private CachedTextLayout _nameLayout;
    private CachedTextLayout _keyLayout;

    public ProviderKeysRowInfoEngine(ProviderKeysIconCache icons, ProviderKeyProvider provider)
    {
        _icons = icons;
        _provider = provider;
        SyncMark(provider);
    }

    public bool IsAnimating(ArcMotionLevel motion) => _keySwap.IsAnimating || (_isPlaceholder && motion != ArcMotionLevel.Off);

    public void Update(
        ProviderKeyProvider provider,
        string keyText,
        bool keyMono,
        bool keyStrong,
        bool isPlaceholder,
        ArcMotionLevel motionLevel,
        bool instant)
    {
        _provider = provider;
        SyncMark(provider);
        _keyMono = keyMono;
        _keyStrong = keyStrong;
        _isPlaceholder = isPlaceholder;
        _keySwap.Set(keyText, motionLevel, instant);
    }

    public bool Step(double dt, ArcMotionLevel motionLevel)
    {
        bool dirty = false;
        if (_keySwap.Step(dt, motionLevel))
        {
            dirty = true;
        }
        if (_isPlaceholder && motionLevel != ArcMotionLevel.Off)
        {
            double speed = motionLevel == ArcMotionLevel.Full ? 0.65 : 0.35;
            _shimmerPhase = (float)((_shimmerPhase + dt * speed) % 1.0);
            dirty = true;
        }
        return dirty;
    }

    public Size Measure(float availableWidth)
    {
        float w = float.IsFinite(availableWidth) && availableWidth > 1f ? availableWidth : 260f;
        return new Size(w, 40f);
    }

    public void Paint(DrawingSurfacePaintContext ctx, ArcDesignTokens tokens, ArcMotionLevel motionLevel)
    {
        var dc = ctx.DrawingContext;
        float w = ctx.ContentBox.Width;
        float h = ctx.ContentBox.Height;
        if (w <= 1f || h <= 1f) return;

        float markSize = Example ? 20f : ProviderKeysTokens.MarkSize;
        float markY = Example ? 1f : (h - markSize) * 0.5f;
        var markRect = new Rect(0f, markY, markSize, markSize);

        if (_isPlaceholder)
        {
            Color shimmer = motionLevel == ArcMotionLevel.Off
                ? tokens.SurfaceMuted
                : ProviderKeysTokens.ResolveShimmerColor(tokens, _shimmerPhase);
            dc.FillRoundRect(new RoundRect(markRect, ProviderKeysTokens.MarkCornerRadius), shimmer);

            float textX = ProviderKeysTokens.MarkSize + ProviderKeysTokens.MarkGap;
            dc.FillRoundRect(new RoundRect(new Rect(textX, 5f, MathF.Min(96f, MathF.Max(20f, w - textX)), ProviderKeysTokens.PlaceholderBarHeight), ProviderKeysTokens.PlaceholderCornerRadius), shimmer);
            dc.FillRoundRect(new RoundRect(new Rect(textX, 23f, MathF.Min(156f, MathF.Max(20f, w - textX)), ProviderKeysTokens.PlaceholderBarHeight), ProviderKeysTokens.PlaceholderCornerRadius), shimmer);
            return;
        }

        if (Example)
        {
            var mark = _provider.Id switch
            {
                "anthropic" => AiMarks.Anthropic,
                "openai" => AiMarks.OpenAi,
                "google" => AiMarks.Gemini,
                "mistral" => AiMarks.Mistral,
                _ => AiMarks.Xai,
            };
            _icons.Draw(dc, mark, markRect, tokens.Foreground);
        }
        else
        {
            // Provider mark box
            Color markBg = ProviderKeysTokens.ResolveMarkBackground(tokens, _provider.MarkColor);
            Color markFg = ProviderKeysTokens.ResolveMarkForeground(tokens, _provider.MarkColor);
            dc.FillRoundRect(new RoundRect(markRect, ProviderKeysTokens.MarkCornerRadius), markBg);
            dc.StrokeRoundRect(new RoundRect(markRect, ProviderKeysTokens.MarkCornerRadius), ArcSpecialAiParts.WithAlpha(tokens.BorderSubtle, 0.7f), new Stroke(1f));

            if (_markDoc is not null)
            {
                float pad = (ProviderKeysTokens.MarkSize - ProviderKeysTokens.MarkGlyphSize) * 0.5f;
                _icons.Draw(dc, _markDoc, new Rect(markRect.X + pad, markRect.Y + pad, ProviderKeysTokens.MarkGlyphSize, ProviderKeysTokens.MarkGlyphSize), markFg);
            }
            else if (ctx.TextEngine is { } te)
            {
                var ml = _monogramLayout.Get(te, _provider.ResolvedMonogram, ProviderKeysTokens.MarkFontSize, FontWeight.SemiBold, ProviderKeysTokens.MarkSize, ellipsis: false);
                float mx = markRect.X + (markRect.Width - ml.Width) * 0.5f;
                float my = markRect.Y + (markRect.Height - ml.Height) * 0.5f;
                ml.Paint(dc, new Point(mx, my), new Paint(markFg));
            }
        }

        if (ctx.TextEngine is not { } textEngine) return;

        float colX = markSize + ProviderKeysTokens.MarkGap;
        float avail = MathF.Max(24f, w - colX);

        // Provider name (14px medium)
        var nameLayout = _nameLayout.Get(textEngine, _provider.Name, Example ? 13f : ProviderKeysTokens.NameFontSize, FontWeight.Medium, avail);
        nameLayout.Paint(dc, new Point(colX, Example ? 2f : 1f), new Paint(tokens.Foreground));

        // Crossfading key line (12.5px mono when key present, foreground when revealed, muted otherwise)
        var (keyText, keyAlpha, keyOffsetY) = _keySwap.Sample(motionLevel);
        if (!string.IsNullOrEmpty(keyText) && keyAlpha > 0.01f)
        {
            float fontSize = Example ? 12f : _keyMono ? ProviderKeysTokens.KeyFontSize : ProviderKeysTokens.MetaFontSize;
            var keyLayout = _keyLayout.Get(textEngine, keyText, fontSize, FontWeight.Normal, avail, tabular: _keyMono, mono: _keyMono);
            Color baseColor = _keyStrong ? tokens.Foreground : tokens.TextMuted;
            keyLayout.Paint(dc, new Point(colX, (Example ? 24f : 21f) + keyOffsetY), new Paint(ArcSpecialAiParts.WithAlpha(baseColor, baseColor.A * keyAlpha)));
        }
    }

    private void SyncMark(ProviderKeyProvider provider)
    {
        if (string.Equals(_markSvgSource, provider.MarkSvg, StringComparison.Ordinal))
        {
            return;
        }
        _markSvgSource = provider.MarkSvg;
        if (string.IsNullOrWhiteSpace(provider.MarkSvg))
        {
            _markDoc = null;
            return;
        }
        try
        {
            _markDoc = SvgDocument.Parse(provider.MarkSvg);
        }
        catch
        {
            _markDoc = null;
        }
    }
}

/// <summary>
/// Retained <see cref="DrawingSurface"/> engine for a provider row's status + last-used column:
/// animated 270° spinner while testing, animated green checkmark draw-in on Connected, CircleAlert on Invalid,
/// CircleDashed on Unset, crossfading status &amp; meta labels, or skeleton bars when loading.
/// </summary>
internal sealed class ProviderKeysStatusEngine
{
    public bool Example { get; set; }
    private readonly ProviderKeysIconCache _icons;
    private string _kind = "unset";
    private ProviderKeysTextSwap _statusSwap;
    private ProviderKeysTextSwap _metaSwap;
    private float _spinnerAngle;
    private float _checkDraw = 1f;
    private bool _checkAnimating;
    private bool _isPlaceholder;
    private float _shimmerPhase;

    public bool SeparateMeta { get; set; }
    private CachedTextLayout _statusLayout;
    private CachedTextLayout _metaLayout;

    public ProviderKeysStatusEngine(ProviderKeysIconCache icons)
    {
        _icons = icons;
    }

    public bool IsAnimating(ArcMotionLevel motion) =>
        _statusSwap.IsAnimating
        || _metaSwap.IsAnimating
        || _checkAnimating
        || (_isPlaceholder && motion != ArcMotionLevel.Off)
        || (string.Equals(_kind, "testing", StringComparison.Ordinal) && motion != ArcMotionLevel.Off);

    public double SpinnerAngleDegrees => (_spinnerAngle * 180.0 / Math.PI) % 360.0;

    public void Update(
        string kind,
        string statusText,
        string metaText,
        bool isPlaceholder,
        ArcMotionLevel motionLevel,
        bool instant)
    {
        bool becameConnected = !instant
            && string.Equals(kind, "connected", StringComparison.Ordinal)
            && !string.Equals(_kind, "connected", StringComparison.Ordinal);

        _kind = kind;
        _isPlaceholder = isPlaceholder;
        _statusSwap.Set(statusText, motionLevel, instant);
        _metaSwap.Set(metaText, motionLevel, instant);

        if (becameConnected && motionLevel != ArcMotionLevel.Off)
        {
            _checkDraw = 0f;
            _checkAnimating = true;
        }
        else if (instant || motionLevel == ArcMotionLevel.Off || !string.Equals(kind, "connected", StringComparison.Ordinal))
        {
            _checkDraw = 1f;
            _checkAnimating = false;
        }
    }

    public bool Step(double dt, ArcMotionLevel motionLevel)
    {
        bool dirty = false;
        if (_statusSwap.Step(dt, motionLevel)) dirty = true;
        if (_metaSwap.Step(dt, motionLevel)) dirty = true;

        if (string.Equals(_kind, "testing", StringComparison.Ordinal) && motionLevel != ArcMotionLevel.Off)
        {
            double period = motionLevel == ArcMotionLevel.Full
                ? ProviderKeysTokens.SpinnerPeriodFull
                : ProviderKeysTokens.SpinnerPeriodReduced;
            _spinnerAngle = (float)((_spinnerAngle + dt * Math.Tau / period) % Math.Tau);
            dirty = true;
        }

        if (_checkAnimating)
        {
            if (motionLevel == ArcMotionLevel.Off)
            {
                _checkDraw = 1f;
                _checkAnimating = false;
                dirty = true;
            }
            else
            {
                _checkDraw = Math.Min(1f, _checkDraw + (float)(dt / ProviderKeysTokens.CheckDrawDuration));
                if (_checkDraw >= 1f) _checkAnimating = false;
                dirty = true;
            }
        }

        if (_isPlaceholder && motionLevel != ArcMotionLevel.Off)
        {
            double speed = motionLevel == ArcMotionLevel.Full ? 0.65 : 0.35;
            _shimmerPhase = (float)((_shimmerPhase + dt * speed) % 1.0);
            dirty = true;
        }

        return dirty;
    }

    public Size Measure(float availableWidth)
    {
        float w = float.IsFinite(availableWidth) && availableWidth > 1f
            ? MathF.Min(availableWidth, ProviderKeysTokens.StatusColumnWidth)
            : ProviderKeysTokens.StatusColumnWidth;
        return new Size(MathF.Max(110f, w), ProviderKeysTokens.StatusHeight);
    }

    public void Paint(DrawingSurfacePaintContext ctx, ArcDesignTokens tokens, ArcMotionLevel motionLevel)
    {
        var dc = ctx.DrawingContext;
        float w = ctx.ContentBox.Width;
        float h = ctx.ContentBox.Height;
        if (w <= 1f || h <= 1f) return;

        if (_isPlaceholder)
        {
            Color shimmer = motionLevel == ArcMotionLevel.Off
                ? tokens.SurfaceMuted
                : ProviderKeysTokens.ResolveShimmerColor(tokens, _shimmerPhase);
            dc.FillRoundRect(new RoundRect(new Rect(0f, 5f, MathF.Min(72f, w), ProviderKeysTokens.PlaceholderBarHeight), ProviderKeysTokens.PlaceholderCornerRadius), shimmer);
            dc.FillRoundRect(new RoundRect(new Rect(0f, 23f, MathF.Min(96f, w), ProviderKeysTokens.PlaceholderBarHeight), ProviderKeysTokens.PlaceholderCornerRadius), shimmer);
            return;
        }

        var (iconColor, textColor) = ProviderKeysTokens.ResolveStatusColors(tokens, _kind);
        var (statusText, statusAlpha, statusOffsetY) = _statusSwap.Sample(motionLevel);

        float iconSize = Example ? 12f : ProviderKeysTokens.StatusGlyphSize;
        float inset = 0f;
        float iconY = (Example ? 5f : 3f) + statusOffsetY;
        if (Example && ctx.TextEngine is { } engine && !string.IsNullOrEmpty(statusText))
        {
            var title = _statusLayout.Get(engine, statusText, 12f, FontWeight.Medium, w - 26);
            textColor = _kind == "unset" ? tokens.TextSecondary : iconColor;
            float pillWidth = MathF.Min(w - 1, title.Width + 34);
            if (SeparateMeta) inset = w - pillWidth - 1;
            var pill = new RoundRect(new Rect(inset + .5f, .5f + statusOffsetY, pillWidth, 21), 11);
            dc.FillRoundRect(pill, ArcSpecialAiParts.WithAlpha(textColor, .065f * statusAlpha));
            dc.StrokeRoundRect(pill, ArcSpecialAiParts.WithAlpha(textColor, .14f * statusAlpha), new Stroke(1));
        }

        float iconX = Example ? inset + 9f : 0f;
        var iconCenter = new Point(iconX + iconSize * 0.5f, iconY + iconSize * 0.5f);
        if (string.Equals(_kind, "testing", StringComparison.Ordinal))
        {
            ProviderKeysVectorPainter.DrawSpinner(dc, iconCenter, iconSize, 1.75f, _spinnerAngle, iconColor);
        }
        else if (string.Equals(_kind, "connected", StringComparison.Ordinal) && _checkAnimating && motionLevel == ArcMotionLevel.Full)
        {
            ProviderKeysVectorPainter.DrawAnimatedCircleCheck(dc, iconCenter, iconSize, _checkDraw, iconColor);
        }
        else
        {
            SvgDocument doc = _kind switch
            {
                "connected" => Example ? ArcIcons.Check : ArcIcons.CircleCheck,
                "invalid" => ArcIcons.CircleAlert,
                _ => ProviderKeysTokens.CircleDashed,
            };
            _icons.Draw(dc, doc, new Rect(iconX, iconY, iconSize, iconSize), ArcSpecialAiParts.WithAlpha(iconColor, iconColor.A * statusAlpha));
        }

        if (ctx.TextEngine is not { } textEngine) return;

        float textX = Example ? inset + 25f : iconSize + ProviderKeysTokens.StatusGap;
        float textAvail = MathF.Max(16f, w - textX);
        if (!string.IsNullOrEmpty(statusText) && statusAlpha > 0.01f)
        {
            var sl = _statusLayout.Get(textEngine, statusText, Example ? 12f : ProviderKeysTokens.StatusFontSize, FontWeight.Medium, Example ? w - 26 : textAvail);
            sl.Paint(dc, new Point(textX, (Example ? 3f : 1f) + statusOffsetY), new Paint(ArcSpecialAiParts.WithAlpha(textColor, textColor.A * statusAlpha)));
        }

        if (!SeparateMeta) PaintMeta(ctx, tokens, motionLevel);
    }

    public void PaintMeta(DrawingSurfacePaintContext ctx, ArcDesignTokens tokens, ArcMotionLevel motionLevel)
    {
        if (_isPlaceholder || ctx.TextEngine is not { } textEngine) return;
        float w = ctx.ContentBox.Width;
        if (w <= 1) return;
        var (metaText, metaAlpha, metaOffsetY) = _metaSwap.Sample(motionLevel);
        if (!string.IsNullOrEmpty(metaText) && metaAlpha > 0.01f)
        {
            var ml = _metaLayout.Get(textEngine, metaText, ProviderKeysTokens.MetaFontSize, FontWeight.Normal, w);
            Color metaColor = !Example && string.Equals(_kind, "invalid", StringComparison.Ordinal) ? tokens.Danger : tokens.TextMuted;
            float y = SeparateMeta ? (ctx.ContentBox.Height - ml.Height) / 2f : Example ? 24f : 21f;
            ml.Paint(ctx.DrawingContext, new Point(0f, y + metaOffsetY), new Paint(ArcSpecialAiParts.WithAlpha(metaColor, metaColor.A * metaAlpha)));
        }
    }
}

/// <summary>
/// Retained <see cref="DrawingSurface"/> engine for icon action buttons (Reveal with hairline countdown ring + Eye/EyeOff
/// scale+fade swap, Copy with Copy/CopyCheck swap, Rotate, Remove).
/// </summary>
internal sealed class ProviderKeysActionIconEngine
{
    private readonly ProviderKeysIconCache _icons;
    private SvgDocument _doc;
    private double _swapProgress = 1.0;
    private bool _swapAnimating;
    private bool _showRing;
    private double _ringFraction;
    private bool _isActiveTint;
    private bool _isDangerHover;
    private bool _isDisabled;

    public ProviderKeysActionIconEngine(ProviderKeysIconCache icons, SvgDocument initialDoc)
    {
        _icons = icons;
        _doc = initialDoc;
    }

    public bool IsAnimating => _swapAnimating;

    public double RingFraction => _ringFraction;

    public void SetIcon(SvgDocument doc, ArcMotionLevel motionLevel, bool instant)
    {
        if (ReferenceEquals(_doc, doc)) return;
        _doc = doc;
        if (instant || motionLevel == ArcMotionLevel.Off)
        {
            _swapProgress = 1.0;
            _swapAnimating = false;
        }
        else
        {
            _swapProgress = 0.0;
            _swapAnimating = true;
        }
    }

    public void SetState(bool isActiveTint, bool isDangerHover, bool isDisabled, bool showRing = false, double ringFraction = 0.0)
    {
        _isActiveTint = isActiveTint;
        _isDangerHover = isDangerHover;
        _isDisabled = isDisabled;
        _showRing = showRing;
        _ringFraction = Math.Clamp(ringFraction, 0.0, 1.0);
    }

    public bool Step(double dt, ArcMotionLevel motionLevel)
    {
        if (!_swapAnimating) return false;
        if (motionLevel == ArcMotionLevel.Off)
        {
            _swapProgress = 1.0;
            _swapAnimating = false;
            return true;
        }
        _swapProgress = Math.Min(1.0, _swapProgress + dt / ProviderKeysTokens.SwapDuration);
        if (_swapProgress >= 1.0)
        {
            _swapAnimating = false;
        }
        return true;
    }

    public Size Measure() => new(ProviderKeysTokens.IconButtonSize, ProviderKeysTokens.IconButtonSize);

    public void Paint(DrawingSurfacePaintContext ctx, ArcDesignTokens tokens, ArcMotionLevel motionLevel)
    {
        var dc = ctx.DrawingContext;
        float w = ctx.ContentBox.Width;
        float h = ctx.ContentBox.Height;
        if (w <= 1f || h <= 1f) return;

        var center = new Point(w * 0.5f, h * 0.5f);

        // Reveal hairline countdown ring (Full motion only, matching official TKCode.Arc)
        if (_showRing && motionLevel == ArcMotionLevel.Full && _ringFraction > 0.005)
        {
            ProviderKeysVectorPainter.DrawCountdownRing(
                dc,
                center,
                ProviderKeysTokens.RevealRingSize,
                ProviderKeysTokens.RevealRingThickness,
                _ringFraction,
                ArcSpecialAiParts.WithAlpha(tokens.Border, 0.45f),
                tokens.Accent);
        }

        Color fg = _isDisabled
            ? ArcSpecialAiParts.WithAlpha(tokens.TextMuted, 0.4f)
            : _isDangerHover
                ? tokens.Danger
                : _isActiveTint
                    ? tokens.Accent
                    : tokens.TextSecondary;

        float eased = (float)ProviderKeysTokens.StandardEase(_swapProgress);
        float alpha = Math.Clamp(eased, 0f, 1f);
        float scale = motionLevel == ArcMotionLevel.Full ? 0.6f + 0.4f * eased : 1f;

        float glyphSize = ProviderKeysTokens.IconGlyphSize;
        dc.Save();
        dc.Translate(center.X, center.Y);
        if (MathF.Abs(scale - 1f) > 0.002f)
        {
            dc.Transform(Matrix3x2.CreateScale(scale));
        }
        _icons.Draw(
            dc,
            _doc,
            new Rect(-glyphSize * 0.5f, -glyphSize * 0.5f, glyphSize, glyphSize),
            ArcSpecialAiParts.WithAlpha(fg, fg.A * alpha));
        dc.Restore();
    }
}

/// <summary>
/// Retained <see cref="DrawingSurface"/> engine for the inline Undo button's draining countdown ring + label.
/// </summary>
internal sealed class ProviderKeysUndoEngine
{
    private double _fraction = 1.0;
    private string _label = "Undo";
    private CachedTextLayout _textLayout;

    public double Fraction => _fraction;

    public void Update(string label, double fraction)
    {
        _label = label;
        _fraction = Math.Clamp(fraction, 0.0, 1.0);
    }

    public Size Measure() => new(76f, 28f);

    public void Paint(DrawingSurfacePaintContext ctx, ArcDesignTokens tokens, ArcMotionLevel motionLevel)
    {
        var dc = ctx.DrawingContext;
        float w = ctx.ContentBox.Width;
        float h = ctx.ContentBox.Height;
        if (w <= 1f || h <= 1f) return;

        bool drawRing = motionLevel == ArcMotionLevel.Full;
        float x = 4f;
        if (drawRing)
        {
            float ringSize = ProviderKeysTokens.UndoRingSize;
            ProviderKeysVectorPainter.DrawCountdownRing(
                dc,
                new Point(x + ringSize * 0.5f, h * 0.5f),
                ringSize,
                ProviderKeysTokens.UndoRingThickness,
                _fraction,
                ArcSpecialAiParts.WithAlpha(tokens.Border, 0.55f),
                tokens.Accent);
            x += ringSize + 6f;
        }

        if (ctx.TextEngine is { } te)
        {
            var tl = _textLayout.Get(te, _label, 12.5f, FontWeight.Medium, MathF.Max(16f, w - x), ellipsis: false);
            float ty = (h - tl.Height) * 0.5f;
            float tx = drawRing ? x : (w - tl.Width) * 0.5f;
            tl.Paint(dc, new Point(tx, ty), new Paint(tokens.Foreground));
        }
    }
}

/// <summary>
/// Retained <see cref="DrawingSurface"/> engine for the inline form's Save button (label or spinner + label).
/// </summary>
internal sealed class ProviderKeysSaveButtonEngine
{
    private string _label = "Save";
    private bool _saved;
    private bool _isLoading;
    private float _spinnerAngle;
    private CachedTextLayout _textLayout;

    public bool IsAnimating(ArcMotionLevel motion) => _isLoading && motion != ArcMotionLevel.Off;

    public void Update(string label, bool isLoading, bool saved)
    {
        _saved = saved;
        _label = label;
        _isLoading = isLoading;
    }

    public bool Step(double dt, ArcMotionLevel motionLevel)
    {
        if (!_isLoading || motionLevel == ArcMotionLevel.Off) return false;
        double period = motionLevel == ArcMotionLevel.Full
            ? ProviderKeysTokens.SpinnerPeriodFull
            : ProviderKeysTokens.SpinnerPeriodReduced;
        _spinnerAngle = (float)((_spinnerAngle + dt * Math.Tau / period) % Math.Tau);
        return true;
    }

    public Size Measure() => new(64f, 20f);

    public void Paint(DrawingSurfacePaintContext ctx, ArcDesignTokens tokens, ProviderKeysIconCache? icons)
    {
        var dc = ctx.DrawingContext;
        float w = ctx.ContentBox.Width;
        float h = ctx.ContentBox.Height;
        if (w <= 1f || h <= 1f) return;

        Color fg = tokens.AccentForeground;
        if (icons is not null && ctx.TextEngine is { } engine)
        {
            var label = _textLayout.Get(engine, _label, 13f, FontWeight.Medium, w);
            bool mark = (_isLoading || _saved) && w >= label.Width + 18;
            float x = (w - label.Width - (mark ? 18 : 0)) * .5f;
            if (mark)
            {
                if (_isLoading)
                    ProviderKeysVectorPainter.DrawSpinner(dc, new Point(x + 6, h * .5f), 12f, 1.4f, _spinnerAngle, fg);
                else
                    icons.Draw(dc, ArcIcons.Check, new Rect(x, h * .5f - 6, 12, 12), fg);
                x += 18;
            }
            label.Paint(dc, new Point(x, (h - label.Height) * .5f), new Paint(fg));
            return;
        }
        if (_isLoading)
        {
            ProviderKeysVectorPainter.DrawSpinner(dc, new Point(w * 0.5f, h * 0.5f), 14f, 1.75f, _spinnerAngle, fg);
            return;
        }

        if (ctx.TextEngine is { } te)
        {
            var tl = _textLayout.Get(te, _label, 12.5f, FontWeight.Medium, w, ellipsis: false);
            tl.Paint(dc, new Point((w - tl.Width) * 0.5f, (h - tl.Height) * 0.5f), new Paint(fg));
        }
    }
}

/// <summary>
/// Retained <see cref="DrawingSurface"/> engine for the inline form's live helper line:
/// animated spinner while testing, animated green checkmark draw-in on Connected, CircleCheck on valid format,
/// CircleAlert on format error/rejection, and crossfading helper text.
/// </summary>
internal sealed class ProviderKeysHelperEngine
{
    public bool Example { get; set; }
    private readonly ProviderKeysIconCache _icons;
    private string _kind = "hint";
    private ProviderKeysTextSwap _textSwap;
    private float _spinnerAngle;
    private float _checkDraw = 1f;
    private bool _checkAnimating;
    private CachedTextLayout _textLayout;

    public ProviderKeysHelperEngine(ProviderKeysIconCache icons)
    {
        _icons = icons;
    }

    public bool IsAnimating(ArcMotionLevel motion) =>
        _textSwap.IsAnimating
        || _checkAnimating
        || (string.Equals(_kind, "testing", StringComparison.Ordinal) && motion != ArcMotionLevel.Off);

    public string CurrentText => _textSwap.Current;
    public string CurrentKind => _kind;

    public void Update(string kind, string text, ArcMotionLevel motionLevel, bool instant)
    {
        bool becameConnected = !instant
            && string.Equals(kind, "connected", StringComparison.Ordinal)
            && !string.Equals(_kind, "connected", StringComparison.Ordinal);

        _kind = kind;
        _textSwap.Set(text, motionLevel, instant);

        if (becameConnected && motionLevel != ArcMotionLevel.Off)
        {
            _checkDraw = 0f;
            _checkAnimating = true;
        }
        else if (instant || motionLevel == ArcMotionLevel.Off || !string.Equals(kind, "connected", StringComparison.Ordinal))
        {
            _checkDraw = 1f;
            _checkAnimating = false;
        }
    }

    public bool Step(double dt, ArcMotionLevel motionLevel)
    {
        bool dirty = false;
        if (_textSwap.Step(dt, motionLevel)) dirty = true;

        if (string.Equals(_kind, "testing", StringComparison.Ordinal) && motionLevel != ArcMotionLevel.Off)
        {
            double period = motionLevel == ArcMotionLevel.Full
                ? ProviderKeysTokens.SpinnerPeriodFull
                : ProviderKeysTokens.SpinnerPeriodReduced;
            _spinnerAngle = (float)((_spinnerAngle + dt * Math.Tau / period) % Math.Tau);
            dirty = true;
        }

        if (_checkAnimating)
        {
            if (motionLevel == ArcMotionLevel.Off)
            {
                _checkDraw = 1f;
                _checkAnimating = false;
                dirty = true;
            }
            else
            {
                _checkDraw = Math.Min(1f, _checkDraw + (float)(dt / ProviderKeysTokens.CheckDrawDuration));
                if (_checkDraw >= 1f) _checkAnimating = false;
                dirty = true;
            }
        }

        return dirty;
    }

    public Size Measure(float availableWidth)
    {
        float w = float.IsFinite(availableWidth) && availableWidth > 1f ? availableWidth : 420f;
        return new Size(w, ProviderKeysTokens.HelperHeight);
    }

    public void Paint(DrawingSurfacePaintContext ctx, ArcDesignTokens tokens, ArcMotionLevel motionLevel)
    {
        var dc = ctx.DrawingContext;
        float w = ctx.ContentBox.Width;
        float h = ctx.ContentBox.Height;
        if (w <= 1f || h <= 1f) return;

        var (iconColor, textColor) = ProviderKeysTokens.ResolveStatusColors(tokens, _kind);
        var (text, alpha, offsetY) = _textSwap.Sample(motionLevel);
        if (string.IsNullOrEmpty(text) || alpha <= 0.01f) return;

        float x = 0f;
        float iconSize = ProviderKeysTokens.HelperGlyphSize;
        float iconY = (h - iconSize) * 0.5f + offsetY;
        var iconCenter = new Point(iconSize * 0.5f, iconY + iconSize * 0.5f);

        if (string.Equals(_kind, "testing", StringComparison.Ordinal))
        {
            ProviderKeysVectorPainter.DrawSpinner(dc, iconCenter, iconSize, 1.75f, _spinnerAngle, iconColor);
            x = iconSize + ProviderKeysTokens.HelperGap;
        }
        else if (string.Equals(_kind, "connected", StringComparison.Ordinal) && _checkAnimating && motionLevel == ArcMotionLevel.Full)
        {
            ProviderKeysVectorPainter.DrawAnimatedCircleCheck(dc, iconCenter, iconSize, _checkDraw, iconColor);
            x = iconSize + ProviderKeysTokens.HelperGap;
        }
        else if (_kind is "connected" or "valid" or "invalid")
        {
            SvgDocument doc = _kind == "invalid" ? ArcIcons.CircleAlert : Example ? ArcIcons.Check : ArcIcons.CircleCheck;
            _icons.Draw(dc, doc, new Rect(0f, iconY, iconSize, iconSize), ArcSpecialAiParts.WithAlpha(iconColor, iconColor.A * alpha));
            x = iconSize + ProviderKeysTokens.HelperGap;
        }

        if (ctx.TextEngine is { } te)
        {
            var tl = _textLayout.Get(te, text, ProviderKeysTokens.HelperFontSize, FontWeight.Normal, MathF.Max(20f, w - x));
            float ty = (h - tl.Height) * 0.5f + offsetY;
            tl.Paint(dc, new Point(x, ty), new Paint(ArcSpecialAiParts.WithAlpha(textColor, textColor.A * alpha)));
        }
    }
}
