using System;
using System.Numerics;
using AwAUI;
using AwAUI.Graphics;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// Geometry, timing, spring physics, and vector icon tokens of <see cref="TrainingRun"/>
/// (1:1 port of official <c>TKCode.Arc.TrainingRunToken</c> &amp; <c>TrainingRunGlyphs</c>).
/// </summary>
internal static class TrainingRunTokens
{
    // Card frame & responsive breakpoint
    internal static Color TriageBlue(ArcDesignTokens palette)
        => palette.IsDark ? Color.FromRgb(96, 160, 255) : Color.FromRgb(12, 102, 242);

    public const float CardCornerRadius = 20f;
    public const float CardPadding = 20f;
    public const float CardPaddingNarrow = 16f;
    public const float CardMaxWidth = 640f;
    public const float NarrowBreakpoint = 440f;
    // Container queries use the inner width after the border and horizontal padding.
    public const float TriageTightWidth = 354f;
    public const float TriageNarrowWidth = 482f;
    public const float TriageStackWidth = 320f;
    public const float SectionGap = 16f;

    // Header
    public const float MarkSize = 24f;
    public const float MarkCornerRadius = 7f;
    public const float HeadGap = 12f;
    public const float TitleFontSize = 15f;
    public const float SubtitleFontSize = 13f;
    public const float StatusGlyphSize = 14f;
    public const float StatusGap = 6f;
    public const float HeadHeight = 38f;

    // Legend & chart
    public const float LegendFontSize = 12f;
    public const float LegendSwatchSize = 8f;
    public const float LegendHeight = 18f;
    public const float LegendChartGap = 10f;
    public const float ChartHeight = 176f;
    public const float ChartGutter = 30f;
    public const float ChartLabelFontSize = 11f;
    public const float CurveStrokeWidth = 2f;
    public const float RawStrokeWidth = 1f;
    public const float RawOpacity = 0.30f;
    public const float HeadDotRadius = 3.5f;
    public const float SampleDotRadius = 2.5f;
    public const float BandOpacity = 0.55f;
    public const float ProgressHeight = 4f;
    public const float EpochGap = 3f;
    public const float ProgressMargin = 8f;
    public const float FocusCornerRadius = 8f;

    // Stats & results
    public const float StatLabelFontSize = 12f;
    public const float StatValueFontSize = 15f;
    public const float StatHintFontSize = 12f;
    public const float StatHintHeight = 16f;
    public const float StatRowHeight = 56f;
    public const float StatColGap = 12f;
    public const float StatRowGap = 4f;

    // Event log
    public const int VisibleEventRows = 3;
    public const float EventRowHeight = 28f;
    public const float EventGlyphSize = 14f;
    public const float EventFontSize = 13f;

    // Footer & actions
    public const float DatasetMarkSize = 14f;
    public const float FooterFontSize = 13f;
    public const float FooterPaddingTop = 14f;
    public const float FooterStackGap = 10f;
    public const float ActionHeight = 32f;
    public const float ActionInlinePadX = 12f;

    // Motion & timing constants (1:1 TKCode.Arc)
    public const double ChartEaseSeconds = 0.12;
    public const double EventSlideVisualDuration = 0.24;
    public const double EventSlideOmega = 2.0 * Math.PI / EventSlideVisualDuration;
    public const double SpinnerTurnSeconds = 0.8;
    public const double PulsePeriodSeconds = 1.6;
    public const double ShimmerPeriodSeconds = 1.8;
    public const double CrossfadeSeconds = 0.16;
    public const double ReadoutRollSeconds = 0.20;
    public const double CopiedFeedbackSeconds = 1.6;
    public static readonly TimeSpan ConfirmCancelWindow = TimeSpan.FromSeconds(3);
    public static readonly TimeSpan SimulatedDeployDuration = TimeSpan.FromMilliseconds(1600);

    public static readonly string[] UiFonts = ["Geist", "Inter", "SF Pro Display", "Segoe UI", "system-ui", "sans-serif"];
    public static readonly string[] MonoFonts = ["Geist Mono", "JetBrains Mono", "SF Mono", "ui-monospace", "monospace"];

    /// <summary>Arc standard easing (<c>cubic-bezier(0.2, 0, 0, 1)</c>).</summary>
    public static double StandardEase(double x)
    {
        if (x <= 0.0) return 0.0;
        if (x >= 1.0) return 1.0;
        double t = x;
        for (int i = 0; i < 6; i++)
        {
            double inv = 1.0 - t;
            double bx = 3.0 * inv * inv * t * 0.2 + t * t * t;
            double dx = 3.0 * inv * inv * 0.2 + 6.0 * inv * t * (-0.2) + 3.0 * t * t;
            if (Math.Abs(dx) < 1e-6) break;
            t = Math.Clamp(t - (bx - x) / dx, 0.0, 1.0);
        }
        double u = 1.0 - t;
        return 3.0 * u * t * t + t * t * t;
    }

    /// <summary>Exact analytical step for a bounce-free critically damped spring (<c>zeta = 1</c>).</summary>
    public static bool StepCriticallyDamped(ref double position, ref double velocity, double target, double dt, double omega = EventSlideOmega)
    {
        double disp = position - target;
        if (Math.Abs(disp) < 0.0005 && Math.Abs(velocity) < 0.005)
        {
            position = target;
            velocity = 0.0;
            return false;
        }

        double a = disp;
        double b = velocity + omega * disp;
        double exp = Math.Exp(-omega * dt);
        position = target + (a + b * dt) * exp;
        velocity = (b - omega * (a + b * dt)) * exp;

        if (Math.Abs(position - target) < 0.0005 && Math.Abs(velocity) < 0.005)
        {
            position = target;
            velocity = 0.0;
            return false;
        }
        return true;
    }

    /// <summary>Smooth breathing alpha in [0.35, 1.0] for reduced-motion spinner.</summary>
    public static float BreathingOpacity(double phaseSeconds)
    {
        double t = (phaseSeconds % PulsePeriodSeconds) / PulsePeriodSeconds;
        double wave = 0.5 + 0.5 * Math.Cos(t * Math.PI * 2.0);
        return (float)(0.35 + 0.65 * wave);
    }

    /// <summary>Semantic status color matching official TKCode.Arc TrainingRunTheme.</summary>
    public static Color StatusColor(TrainingRunStatus status, ArcDesignTokens tokens) => status switch
    {
        TrainingRunStatus.Running => tokens.Accent,
        TrainingRunStatus.Paused => tokens.TextSecondary,
        TrainingRunStatus.Completed => tokens.Success,
        TrainingRunStatus.Failed => tokens.Danger,
        _ => tokens.TextMuted,
    };

    /// <summary>Semantic event kind color matching official TKCode.Arc TrainingRunGlyphs.</summary>
    public static Color EventColor(TrainingRunEventKind kind, ArcDesignTokens tokens) => kind switch
    {
        TrainingRunEventKind.Start => tokens.Accent,
        TrainingRunEventKind.Eval => tokens.Series2,
        TrainingRunEventKind.Warning => tokens.Warning,
        TrainingRunEventKind.Error => tokens.Danger,
        TrainingRunEventKind.Done => tokens.Success,
        TrainingRunEventKind.Info => tokens.TextMuted,
        _ => tokens.TextSecondary,
    };
}

/// <summary>
/// Pre-built 24×24 and 16×16 Lucide <see cref="VectorPath"/> icons for <see cref="TrainingRun"/>
/// (zero allocations on paint).
/// </summary>
internal static class TrainingRunIcons
{
    public static readonly VectorPath QuarterArc16 = BuildQuarterArc16();
    public static readonly VectorPath SpinnerTrack16 = VectorPath.FromEllipse(new Rect(2f, 2f, 12f, 12f));

    // Status & footer icons (24×24 coordinate space)
    public static readonly VectorPath Clock24 = BuildClock24();
    public static readonly VectorPath Pause24 = BuildPause24();
    public static readonly VectorPath Play24 = BuildPlay24();
    public static readonly VectorPath CircleCheck24 = BuildCircleCheck24();
    public static readonly VectorPath CircleAlert24 = BuildCircleAlert24();
    public static readonly VectorPath Ban24 = BuildBan24();
    public static readonly VectorPath Database24 = BuildDatabase24();
    public static readonly VectorPath Sparkles24 = BuildSparkles24();
    public static readonly VectorPath Copy24 = BuildCopy24();
    public static readonly VectorPath Check24 = BuildCheck24();

    // Event log icons (24×24 coordinate space)
    public static readonly VectorPath Save24 = BuildSave24();
    public static readonly VectorPath Gauge24 = BuildGauge24();
    public static readonly VectorPath Flag24 = BuildFlag24();
    public static readonly VectorPath TriangleAlert24 = BuildTriangleAlert24();
    public static readonly VectorPath Info24 = BuildInfo24();

    internal static AwAUI.Svg.SvgDocument Rocket => field ??= AwAUI.Svg.SvgDocument.Parse(
        "<svg xmlns='http://www.w3.org/2000/svg' viewBox='0 0 24 24' fill='none' stroke='currentColor' stroke-width='1.6' stroke-linecap='round' stroke-linejoin='round'>" +
        "<path d='M7 13C10 6 15 2 22 2c0 7-4 12-11 15zM9 9 4 8l-2 3 5 2m8 2 1 5-3 2-2-5m-4-1-4 1-1 5 5-1 1-4'/><circle cx='16' cy='8' r='2'/></svg>");

    internal static AwAUI.Svg.SvgDocument Flask => field ??= AwAUI.Svg.SvgDocument.Parse(
        "<svg xmlns='http://www.w3.org/2000/svg' viewBox='0 0 24 24' fill='none' stroke='currentColor' stroke-width='1.6' stroke-linecap='round' stroke-linejoin='round'>" +
        "<path d='M8 2h8M10 2v8l-6 9a2 2 0 0 0 1.8 3h12.4a2 2 0 0 0 1.8-3l-6-9V2M7 15c4-3 6 3 10 0'/></svg>");

    public static VectorPath ForEvent(TrainingRunEventKind kind) => kind switch
    {
        TrainingRunEventKind.Start => Play24,
        TrainingRunEventKind.Checkpoint => Save24,
        TrainingRunEventKind.Eval => Gauge24,
        TrainingRunEventKind.Epoch => Flag24,
        TrainingRunEventKind.Warning => TriangleAlert24,
        TrainingRunEventKind.Error => CircleAlert24,
        TrainingRunEventKind.Done => CircleCheck24,
        _ => Info24,
    };

    public static VectorPath ForStatus(TrainingRunStatus status) => status switch
    {
        TrainingRunStatus.Queued => Clock24,
        TrainingRunStatus.Paused => Pause24,
        TrainingRunStatus.Completed => CircleCheck24,
        TrainingRunStatus.Failed => CircleAlert24,
        TrainingRunStatus.Cancelled => Ban24,
        _ => Clock24,
    };

    /// <summary>Draws a 24×24 stroked icon centered inside <paramref name="box"/>.</summary>
    public static void PaintIcon24(DrawingContext dc, VectorPath path, Rect box, Color color, float strokeWidth = 2f)
    {
        float size = MathF.Min(box.Width, box.Height);
        if (size <= 0.5f) return;
        float scale = size / 24f;
        float ox = box.X + (box.Width - size) * 0.5f;
        float oy = box.Y + (box.Height - size) * 0.5f;
        dc.Save();
        dc.Translate(ox, oy);
        dc.Transform(Matrix3x2.CreateScale(scale));
        dc.StrokePath(path, color, new Stroke(strokeWidth, StrokeCap.Round, StrokeJoin.Round));
        dc.Restore();
    }

    /// <summary>Draws the 0.8s quarter-arc spinner centered inside <paramref name="box"/>.</summary>
    public static void PaintSpinner16(DrawingContext dc, Rect box, Color color, float angleDeg, float opacity = 1f)
    {
        float size = MathF.Min(box.Width, box.Height);
        if (size <= 0.5f) return;
        float scale = size / 16f;
        float ox = box.X + (box.Width - size) * 0.5f;
        float oy = box.Y + (box.Height - size) * 0.5f;
        var stroke = new Stroke(1.75f, StrokeCap.Round, StrokeJoin.Round);

        dc.Save();
        dc.Translate(ox, oy);
        dc.Transform(Matrix3x2.CreateScale(scale));
        dc.StrokePath(SpinnerTrack16, ArcSpecialAiParts.WithAlpha(color, color.A * 0.22f * opacity), stroke);
        dc.Translate(8f, 8f);
        dc.Transform(Matrix3x2.CreateRotation(angleDeg * (MathF.PI / 180f)));
        dc.StrokePath(QuarterArc16, ArcSpecialAiParts.WithAlpha(color, color.A * opacity), stroke);
        dc.Restore();
    }

    private static VectorPath BuildQuarterArc16()
    {
        var pb = new PathBuilder();
        const int segs = 14;
        for (int i = 0; i <= segs; i++)
        {
            float a = -MathF.PI * 0.5f + (MathF.PI * 0.5f) * (i / (float)segs);
            float x = MathF.Cos(a) * 6f;
            float y = MathF.Sin(a) * 6f;
            if (i == 0) pb.MoveTo(x, y);
            else pb.LineTo(x, y);
        }
        return pb.ToPath();
    }

    private static VectorPath BuildClock24()
    {
        var pb = new PathBuilder();
        pb.AddEllipse(new Rect(2f, 2f, 20f, 20f));
        pb.MoveTo(12f, 6f);
        pb.LineTo(12f, 12f);
        pb.LineTo(16f, 14f);
        return pb.ToPath();
    }

    private static VectorPath BuildPause24()
    {
        var pb = new PathBuilder();
        pb.AddRoundRect(new RoundRect(new Rect(6f, 4f, 4f, 16f), 1f));
        pb.AddRoundRect(new RoundRect(new Rect(14f, 4f, 4f, 16f), 1f));
        return pb.ToPath();
    }

    private static VectorPath BuildPlay24()
    {
        var pb = new PathBuilder();
        pb.MoveTo(6f, 4f);
        pb.LineTo(20f, 12f);
        pb.LineTo(6f, 20f);
        pb.Close();
        return pb.ToPath();
    }

    private static VectorPath BuildCircleCheck24()
    {
        var pb = new PathBuilder();
        pb.AddEllipse(new Rect(2f, 2f, 20f, 20f));
        pb.MoveTo(9f, 12f);
        pb.LineTo(11f, 14f);
        pb.LineTo(15f, 10f);
        return pb.ToPath();
    }

    private static VectorPath BuildCircleAlert24()
    {
        var pb = new PathBuilder();
        pb.AddEllipse(new Rect(2f, 2f, 20f, 20f));
        pb.MoveTo(12f, 8f);
        pb.LineTo(12f, 12f);
        pb.MoveTo(12f, 16f);
        pb.LineTo(12.01f, 16f);
        return pb.ToPath();
    }

    private static VectorPath BuildBan24()
    {
        var pb = new PathBuilder();
        pb.AddEllipse(new Rect(2f, 2f, 20f, 20f));
        pb.MoveTo(4.93f, 4.93f);
        pb.LineTo(19.07f, 19.07f);
        return pb.ToPath();
    }

    private static VectorPath BuildDatabase24()
    {
        var pb = new PathBuilder();
        pb.AddEllipse(new Rect(3f, 2f, 18f, 6f));
        pb.MoveTo(3f, 5f);
        pb.LineTo(3f, 19f);
        pb.QuadTo(new Point(3f, 22f), new Point(12f, 22f));
        pb.QuadTo(new Point(21f, 22f), new Point(21f, 19f));
        pb.LineTo(21f, 5f);
        pb.MoveTo(3f, 12f);
        pb.QuadTo(new Point(3f, 15f), new Point(12f, 15f));
        pb.QuadTo(new Point(21f, 15f), new Point(21f, 12f));
        return pb.ToPath();
    }

    private static VectorPath BuildSparkles24()
    {
        var pb = new PathBuilder();
        pb.MoveTo(12f, 3f);
        pb.LineTo(14.1f, 9.9f);
        pb.LineTo(21f, 12f);
        pb.LineTo(14.1f, 14.1f);
        pb.LineTo(12f, 21f);
        pb.LineTo(9.9f, 14.1f);
        pb.LineTo(3f, 12f);
        pb.LineTo(9.9f, 9.9f);
        pb.Close();
        return pb.ToPath();
    }

    private static VectorPath BuildCopy24()
    {
        var pb = new PathBuilder();
        pb.AddRoundRect(new RoundRect(new Rect(8f, 8f, 14f, 14f), 2f));
        pb.MoveTo(4f, 16f);
        pb.LineTo(4f, 4f);
        pb.LineTo(16f, 4f);
        return pb.ToPath();
    }

    private static VectorPath BuildCheck24()
    {
        var pb = new PathBuilder();
        pb.MoveTo(20f, 6f);
        pb.LineTo(9f, 17f);
        pb.LineTo(4f, 12f);
        return pb.ToPath();
    }

    private static VectorPath BuildSave24()
    {
        var pb = new PathBuilder();
        pb.MoveTo(5f, 3f);
        pb.LineTo(16f, 3f);
        pb.LineTo(21f, 8f);
        pb.LineTo(21f, 19f);
        pb.QuadTo(new Point(21f, 21f), new Point(19f, 21f));
        pb.LineTo(5f, 21f);
        pb.QuadTo(new Point(3f, 21f), new Point(3f, 19f));
        pb.LineTo(3f, 5f);
        pb.QuadTo(new Point(3f, 3f), new Point(5f, 3f));
        pb.MoveTo(7f, 21f);
        pb.LineTo(7f, 13f);
        pb.LineTo(17f, 13f);
        pb.LineTo(17f, 21f);
        pb.MoveTo(7f, 3f);
        pb.LineTo(7f, 8f);
        pb.LineTo(15f, 8f);
        return pb.ToPath();
    }

    private static VectorPath BuildGauge24()
    {
        var pb = new PathBuilder();
        // Semi-circle arc from ~210° to ~-30° around (12, 14), radius 9
        const int segs = 16;
        float startA = 205f * (MathF.PI / 180f);
        float endA = -25f * (MathF.PI / 180f);
        for (int i = 0; i <= segs; i++)
        {
            float a = startA + (endA - startA) * (i / (float)segs);
            float x = 12f + MathF.Cos(a) * 9f;
            float y = 14f - MathF.Sin(a) * 9f;
            if (i == 0) pb.MoveTo(x, y);
            else pb.LineTo(x, y);
        }
        pb.MoveTo(12f, 14f);
        pb.LineTo(16.5f, 9.5f);
        return pb.ToPath();
    }

    private static VectorPath BuildFlag24()
    {
        var pb = new PathBuilder();
        pb.MoveTo(4f, 22f);
        pb.LineTo(4f, 4f);
        pb.LineTo(19f, 4f);
        pb.LineTo(16f, 9f);
        pb.LineTo(19f, 14f);
        pb.LineTo(4f, 14f);
        return pb.ToPath();
    }

    private static VectorPath BuildTriangleAlert24()
    {
        var pb = new PathBuilder();
        pb.MoveTo(12f, 3f);
        pb.LineTo(21.5f, 20f);
        pb.LineTo(2.5f, 20f);
        pb.Close();
        pb.MoveTo(12f, 9f);
        pb.LineTo(12f, 13.5f);
        pb.MoveTo(12f, 17f);
        pb.LineTo(12.01f, 17f);
        return pb.ToPath();
    }

    private static VectorPath BuildInfo24()
    {
        var pb = new PathBuilder();
        pb.AddEllipse(new Rect(2f, 2f, 20f, 20f));
        pb.MoveTo(12f, 16f);
        pb.LineTo(12f, 12f);
        pb.MoveTo(12f, 8f);
        pb.LineTo(12.01f, 8f);
        return pb.ToPath();
    }
}
