using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;

namespace AwA.Arc;

/// <summary>What clicking a <see cref="DonutChart"/> legend row does.</summary>
public enum DonutLegendAction
{
    /// <summary>Shows or hides the segment; the rest of the ring redistributes smoothly.</summary>
    Toggle,

    /// <summary>Pins or unpins the segment as the selected one (<see cref="DonutChart.ActiveKey"/>).</summary>
    Select,
}

/// <summary>An original datum folded into the synthetic "Other" slice.</summary>
public sealed record DonutSliceMember(string Key, string Label, double Value);

/// <summary>A resolved slice of a <see cref="DonutChart"/> (a data item, or "Other" holding grouped small parts).</summary>
public sealed class DonutChartSlice
{
    public required string Key { get; init; }
    public required string Label { get; init; }
    public double Value { get; init; }
    public Color? Color { get; init; }
    public int DataIndex { get; init; } = -1;
    public IReadOnlyList<DonutSliceMember>? Members { get; init; }
}

/// <summary>
/// Pure geometry, polar hit testing, color mixing, formatting, and closed-form spring/tween math for
/// <see cref="DonutChart"/>, porting official <c>TKCode.Arc/Charts/DonutChart</c> and <c>ChartGeometry.Sector</c> 1:1.
/// </summary>
public static class DonutChartMath
{
    public const double Tau = Math.PI * 2.0;

    /// <summary>Stable key of the synthetic grouped "Other" segment.</summary>
    public const string OtherKey = "__other";

    /// <summary>Radial pop-out translation along the active slice's angular midpoint (4px).</summary>
    public const double Lift = 4.0;

    /// <summary>Outer radius expansion on hover/select (+2px outer, -1px inner => +3px band growth, +6px reach).</summary>
    public const double GrowBy = 2.0;

    /// <summary>Margin reserved inside the ring diameter box so radial lift + growth never clips (7px).</summary>
    public const double RingMargin = 7.0;

    /// <summary>Parallel pixel gap between neighboring annular sectors (3px).</summary>
    public const double Gap = 3.0;

    /// <summary>Maximum fillet corner radius of each sector (4px, clamped to thickness / 4).</summary>
    public const double Corner = 4.0;

    /// <summary>Default ring outer diameter in logical pixels (TKCode.Arc: 208).</summary>
    public const double DefaultDiameter = 208.0;

    /// <summary>Default ring thickness in logical pixels (TKCode.Arc: 24).</summary>
    public const double DefaultThickness = 24.0;

    /// <summary>Default minimum share threshold below which 2+ small parts fold into "Other" (4%).</summary>
    public const double DefaultGroupBelow = 0.04;

    /// <summary>Default maximum number of drawn segments including "Other" (6).</summary>
    public const int DefaultMaxSegments = 6;

    /// <summary>Opacity reduction applied to dimmed non-active siblings (0.55 => dimmed opacity 0.45).</summary>
    public const double DimAlphaReduction = 0.55;

    /// <summary>Legend layout breakpoint (460px): side-by-side at >= 460px, stacked centered below.</summary>
    public const double LayoutBreakpoint = 460.0;

    /// <summary>Gap between ring and legend when placed side-by-side (32px).</summary>
    public const double LayoutSideGap = 32.0;

    /// <summary>Gap between ring and legend when stacked vertically (24px).</summary>
    public const double LayoutStackGap = 24.0;

    /// <summary>Minimum legend row height in logical pixels (40px).</summary>
    public const double MinLegendRowHeight = 40.0;

    /// <summary>Vertical gap between legend rows (2px).</summary>
    public const double LegendRowGap = 2.0;

    /// <summary>Maximum simulation delta per tick to keep springs stable across tab pauses.</summary>
    public const double MaxFrameDt = 0.05;

    /// <summary>Target animation frame cadence (~60fps).</summary>
    public static readonly TimeSpan FrameInterval = TimeSpan.FromMilliseconds(16);

    /// <summary>Culture used for en-US grouped numeric and share formatting.</summary>
    public static readonly CultureInfo EnUs = global::AwA.Arc.ArcCulture.Get("en-US");

    // Exact TKCode.Arc spring specifications
    /// <summary>First-view sweep reveal spring: <c>SpringSpec.FromVisual(0.72, 0)</c>.</summary>
    public static readonly SpringSpec RevealSpring = SpringSpec.FromVisual(0.72, 0.0);

    /// <summary>Data update &amp; slice toggle reflow spring: <c>SpringSpec.FromVisual(0.5, 0)</c>.</summary>
    public static readonly SpringSpec SettleSpring = SpringSpec.FromVisual(0.5, 0.0);

    /// <summary>Active slice radial pop-out spring: <c>SpringSpec.FromVisual(0.26, 0.12)</c>.</summary>
    public static readonly SpringSpec PopSpring = SpringSpec.FromVisual(0.26, 0.12);

    /// <summary>Legend value &amp; share counting spring: <c>SpringSpec.FromVisual(0.4, 0)</c>.</summary>
    public static readonly SpringSpec CountSpring = SpringSpec.FromVisual(0.4, 0.0);

    /// <summary>Legend entering/leaving row height spring (<c>ArcSpring.Smooth</c>).</summary>
    public static readonly SpringSpec RowPresenceSpring = ArcMotionPresets.Smooth;

    public const double InstantTweenSeconds = 0.12;
    public const double FastTweenSeconds = 0.16;
    public const double StandardTweenSeconds = 0.24;
    public const double ConsideredTweenSeconds = 0.48;
    public const double DrumRollSeconds = 0.24;
    public const double RevealBaseDelaySeconds = 0.04;
    public const double RevealStaggerSeconds = 0.035;

    // Neutral fallback ramp for 5th+ segments matching ChartPalette.s_donutSteps
    private static readonly double[] s_donutNeutralSteps = [0.56, 0.42, 0.32];

    /// <summary>Computed local ring coordinates for a surface box.</summary>
    public readonly record struct RingGeometry(
        double Scale,
        double CenterCoord,
        double Outer,
        double Inner,
        double OffsetX,
        double OffsetY,
        double Corner);

    /// <summary>Computes the ring layout geometry inside a surface box of (<paramref name="width"/>, <paramref name="height"/>).</summary>
    public static RingGeometry ComputeRingGeometry(double width, double height, double diameter, double thickness)
    {
        double d = Math.Max(80.0, double.IsFinite(diameter) ? diameter : DefaultDiameter);
        double minBox = Math.Max(1.0, Math.Min(width, height));
        double scale = Math.Min(1.0, minBox / d);
        double c = d * 0.5;
        double outer = Math.Max(10.0, c - RingMargin);
        double clampedThick = Math.Clamp(double.IsFinite(thickness) ? thickness : DefaultThickness, 4.0, Math.Max(4.0, outer - 8.0));
        double inner = Math.Max(8.0, outer - clampedThick);
        double offsetX = (width - d * scale) * 0.5;
        double offsetY = (height - d * scale) * 0.5;
        double corner = Math.Min(Corner, clampedThick * 0.25);
        return new RingGeometry(scale, c, outer, inner, offsetX, offsetY, corner);
    }

    /// <summary>
    /// Exact 1:1 port of TKCode.Arc's <c>ChartPalette.SeriesColor(order, ChartNeutralRamp.Donut)</c>:
    /// Series1..4 first, then OKLab foreground-in-surface neutral steps (56%, 42%, 32%).
    /// </summary>
    public static Color SeriesColor(ArcDesignTokens tokens, int order)
    {
        if (order < 4)
        {
            return Math.Max(0, order) switch
            {
                0 => tokens.Series1,
                1 => tokens.Series2,
                2 => tokens.Series3,
                _ => tokens.Series4,
            };
        }

        double share = s_donutNeutralSteps[(order - 4) % s_donutNeutralSteps.Length];
        return Oklch.MixOklab(tokens.Surface, tokens.Foreground, share);
    }

    /// <summary>Exact 1:1 port of TKCode.Arc's <c>ChartPalette.OtherColor</c> (26% foreground mixed into surface).</summary>
    public static Color OtherColor(ArcDesignTokens tokens)
        => Oklch.MixOklab(tokens.Surface, tokens.Foreground, 0.26);

    /// <summary>Quantizes a 0..1 fade to 24 discrete steps matching <c>ChartPalette.Step</c>.</summary>
    public static double Step(double t)
        => Math.Round(Math.Clamp(t, 0.0, 1.0) * 24.0) / 24.0;

    /// <summary>Straight sRGB color interpolation matching <c>ChartPalette.Lerp</c>.</summary>
    public static Color LerpColor(Color a, Color b, double t)
    {
        float f = (float)Math.Clamp(t, 0.0, 1.0);
        return new Color(
            a.R + (b.R - a.R) * f,
            a.G + (b.G - a.G) * f,
            a.B + (b.B - a.B) * f,
            a.A + (b.A - a.A) * f);
    }

    /// <summary>Arc's standard ease-out curve approximating <c>cubic-bezier(0.2, 0, 0, 1)</c>.</summary>
    public static double EaseStandard(double t)
    {
        t = Math.Clamp(t, 0.0, 1.0);
        double inv = 1.0 - t;
        return 1.0 - inv * inv * inv;
    }

    /// <summary>Arc's default number format: en-US grouping, at most one fractional digit.</summary>
    public static string Grouped(double value)
        => double.IsFinite(value) ? value.ToString("#,0.#", EnUs) : "0";

    /// <summary>Exact TKCode.Arc <c>DonutChart.Share</c>: <c>&lt;1%</c> for tiny positive shares, else rounded percentage.</summary>
    public static string Share(double share)
    {
        if (!double.IsFinite(share) || share <= 0.0)
        {
            return "0%";
        }
        return share < 0.01 ? "<1%" : share.ToString("0%", EnUs);
    }

    /// <summary>Formats the grouped member summary shown under the "Other" legend row.</summary>
    public static string? MembersText(IReadOnlyList<DonutSliceMember>? members)
    {
        if (members is null || members.Count == 0)
        {
            return null;
        }
        if (members.Count > 2)
        {
            return $"{members[0].Label}, {members[1].Label} and {members.Count - 2} more";
        }
        if (members.Count == 2)
        {
            return $"{members[0].Label} and {members[1].Label}";
        }
        return members[0].Label;
    }

    /// <summary>
    /// Exact 1:1 port of TKCode.Arc's <c>ChartGeometry.Sector</c>:
    /// annular sector between turns <paramref name="t0"/> and <paramref name="t1"/> (clockwise from 12 o'clock)
    /// with parallel radial gap walls and smoothly filleted corners. Returns null when nothing should be drawn.
    /// </summary>
    public static VectorPath? BuildSectorPath(
        Point center,
        double outer,
        double inner,
        double t0,
        double t1,
        double gap = Gap,
        double corner = Corner)
    {
        double turns = t1 - t0;
        if (turns <= 1e-6 || outer <= 0.5 || outer - inner < 0.5)
        {
            return null;
        }

        var pb = new PathBuilder();
        if (turns >= 1.0 - 1e-6)
        {
            pb.FillRule = FillRule.EvenOdd;
            pb.AddCircle(center, (float)outer);
            if (inner > 0.5)
            {
                pb.AddCircle(center, (float)inner);
            }
            return pb.ToPath();
        }

        // Half the gap on each side; a lone segment closes its gap smoothly as the rest of the ring empties.
        double p = Math.Min(gap * 0.5, (1.0 - turns) * Tau * outer * 0.5);
        double a0 = t0 * Tau - Math.PI * 0.5;
        double a1 = t1 * Tau - Math.PI * 0.5;
        double half = (a1 - a0) * 0.5;
        double s = Math.Sin(Math.Min(half, Math.PI * 0.5));
        if (s * outer <= p + 1e-6)
        {
            return null;
        }

        Point Side(double t, double angle, int sign) => new(
            (float)(center.X + t * Math.Cos(angle) - sign * p * Math.Sin(angle)),
            (float)(center.Y + t * Math.Sin(angle) + sign * p * Math.Cos(angle)));

        Point At(double r, double angle) => new(
            (float)(center.X + r * Math.Cos(angle)),
            (float)(center.Y + r * Math.Sin(angle)));

        double band = Math.Max(0.0, (outer - inner) * 0.5);
        double ro = Math.Max(0.0, Math.Min(Math.Min(corner, band),
            s >= 0.9999 ? double.PositiveInfinity : (s * outer - p) / (1.0 + s)));
        double dO = outer > ro + 1e-6 ? Math.Asin(Math.Clamp((p + ro) / (outer - ro), -1.0, 1.0)) : 0.0;
        double tO = Math.Sqrt(Math.Max(0.0, (outer - ro) * (outer - ro) - (p + ro) * (p + ro)));

        pb.MoveTo(Side(tO, a0, 1));

        if (ro > 0.01)
        {
            var cStart = At(outer - ro, a0 + dO);
            AddFilletArc(pb, cStart, ro, Side(tO, a0, 1), At(outer, a0 + dO), clockwise: true);
        }

        double oArcStart = a0 + dO;
        double oArcSweep = Math.Max(0.0, (a1 - dO) - oArcStart);
        if (oArcSweep > 1e-6)
        {
            pb.AddArc(center, (float)outer, (float)outer, (float)oArcStart, (float)oArcSweep, connect: true);
        }
        else
        {
            pb.LineTo(At(outer, a1 - dO));
        }

        if (ro > 0.01)
        {
            var cEnd = At(outer - ro, a1 - dO);
            AddFilletArc(pb, cEnd, ro, At(outer, a1 - dO), Side(tO, a1, -1), clockwise: true);
        }

        if (inner > 0.5 && (s * inner > p + 1e-6 || s >= 0.9999))
        {
            double ri = Math.Max(0.0, Math.Min(Math.Min(corner, band),
                s >= 0.9999 ? double.PositiveInfinity : (s * inner - p) / (1.0 - s)));
            double dI = Math.Asin(Math.Clamp((p + ri) / (inner + ri), -1.0, 1.0));
            double tI = Math.Sqrt(Math.Max(0.0, (inner + ri) * (inner + ri) - (p + ri) * (p + ri)));

            pb.LineTo(Side(tI, a1, -1));

            if (ri > 0.01)
            {
                var cEndI = At(inner + ri, a1 - dI);
                AddFilletArc(pb, cEndI, ri, Side(tI, a1, -1), At(inner, a1 - dI), clockwise: true);
            }

            double iArcStart = a1 - dI;
            double iArcSweep = Math.Max(0.0, iArcStart - (a0 + dI));
            if (iArcSweep > 1e-6)
            {
                pb.AddArc(center, (float)inner, (float)inner, (float)iArcStart, (float)(-iArcSweep), connect: true);
            }
            else
            {
                pb.LineTo(At(inner, a0 + dI));
            }

            if (ri > 0.01)
            {
                var cStartI = At(inner + ri, a0 + dI);
                AddFilletArc(pb, cStartI, ri, At(inner, a0 + dI), Side(tI, a0, 1), clockwise: true);
            }
        }
        else
        {
            pb.LineTo(At(p / Math.Max(s, 1e-6), (a0 + a1) * 0.5));
        }

        pb.Close();
        return pb.ToPath();
    }

    /// <summary>
    /// Exact 1:1 port of TKCode.Arc's <c>ChartGeometry.SectorBreadth</c>:
    /// half the pixel width of the sector's outer edge once the gap is cut (thin slivers fade cleanly).
    /// </summary>
    public static double SectorBreadth(double outer, double t0, double t1, double gap = Gap)
    {
        double turns = t1 - t0;
        if (turns >= 1.0 - 1e-6)
        {
            return double.PositiveInfinity;
        }
        if (turns <= 0.0)
        {
            return -gap * 0.5;
        }
        return Math.Sin(Math.Min(turns * Math.PI, Math.PI * 0.5)) * outer
             - Math.Min(gap * 0.5, (1.0 - turns) * Tau * outer * 0.5);
    }

    /// <summary>
    /// Polar annulus hit test matching TKCode.Arc's <c>DonutChart.Hit</c>:
    /// checks annulus <c>[inner - 6, c]</c> and converts angle clockwise from 12 o'clock to turn <c>[0, 1)</c>.
    /// </summary>
    public static bool TryPolarToTurn(Point localPoint, in RingGeometry geom, out double turn)
    {
        turn = 0.0;
        if (geom.Scale <= 1e-6)
        {
            return false;
        }
        double x = (localPoint.X - geom.OffsetX) / geom.Scale - geom.CenterCoord;
        double y = (localPoint.Y - geom.OffsetY) / geom.Scale - geom.CenterCoord;
        double r = Math.Sqrt(x * x + y * y);
        if (r < geom.Inner - 6.0 || r > geom.CenterCoord)
        {
            return false;
        }
        double t = (Math.Atan2(y, x) + Math.PI * 0.5) / Tau;
        if (t < 0.0)
        {
            t += 1.0;
        }
        if (t >= 1.0)
        {
            t -= 1.0;
        }
        turn = t;
        return true;
    }

    /// <summary>Returns the local surface midpoint of a sector spanning turns [<paramref name="t0"/>, <paramref name="t1"/>].</summary>
    public static Point SectorMidpoint(in RingGeometry geom, double t0, double t1, double radialFraction = 0.5)
    {
        double midTurn = (t0 + t1) * 0.5;
        double angle = midTurn * Tau - Math.PI * 0.5;
        double r = geom.Inner + (geom.Outer - geom.Inner) * Math.Clamp(radialFraction, 0.0, 1.0);
        double x = geom.OffsetX + (geom.CenterCoord + r * Math.Cos(angle)) * geom.Scale;
        double y = geom.OffsetY + (geom.CenterCoord + r * Math.Sin(angle)) * geom.Scale;
        return new Point((float)x, (float)y);
    }

    private static void AddFilletArc(PathBuilder pb, Point filletCenter, double radius, Point from, Point to, bool clockwise)
    {
        double aStart = Math.Atan2(from.Y - filletCenter.Y, from.X - filletCenter.X);
        double aEnd = Math.Atan2(to.Y - filletCenter.Y, to.X - filletCenter.X);
        double sweep = aEnd - aStart;
        if (clockwise)
        {
            while (sweep < 0.0) sweep += Tau;
            while (sweep >= Tau) sweep -= Tau;
        }
        else
        {
            while (sweep > 0.0) sweep -= Tau;
            while (sweep <= -Tau) sweep += Tau;
        }

        if (Math.Abs(sweep) > 1e-5 && Math.Abs(sweep) < Math.PI + 0.2)
        {
            pb.AddArc(filletCenter, (float)radius, (float)radius, (float)aStart, (float)sweep, connect: true);
        }
        else
        {
            pb.LineTo(to);
        }
    }

    /// <summary>
    /// Zero-allocation closed-form damped harmonic spring with velocity preservation and optional start delay
    /// (used for staggered sweep reveal, settle reflow, radial pop-out, and legend counting numbers).
    /// </summary>
    internal struct ScalarSpring
    {
        public double Value;
        public double Velocity;
        public double Start;
        public double StartVelocity;
        public double Target;
        public double Elapsed;
        public double Delay;
        public double RestDelta;
        public SpringSpec Spec;
        public bool IsAnimating;

        public ScalarSpring(double initial)
        {
            Value = initial;
            Velocity = 0.0;
            Start = initial;
            StartVelocity = 0.0;
            Target = initial;
            Elapsed = 0.0;
            Delay = 0.0;
            RestDelta = 0.0005;
            Spec = SettleSpring;
            IsAnimating = false;
        }

        public void Jump(double value)
        {
            Value = value;
            Velocity = 0.0;
            Start = value;
            StartVelocity = 0.0;
            Target = value;
            Elapsed = 0.0;
            Delay = 0.0;
            IsAnimating = false;
        }

        public void AnimateTo(double target, SpringSpec spec, double delaySeconds = 0.0, double restDelta = 0.0005)
        {
            double clampedDelay = Math.Max(0.0, delaySeconds);
            if (Math.Abs(Target - target) <= 1e-9 && (IsAnimating || Math.Abs(Value - target) <= 1e-9))
            {
                return;
            }
            if (Math.Abs(Value - target) <= restDelta * 0.5 && Math.Abs(Velocity) <= restDelta * 10.0 && clampedDelay <= 1e-6)
            {
                Jump(target);
                return;
            }
            Start = Value;
            StartVelocity = Velocity;
            Target = target;
            Spec = spec;
            Elapsed = 0.0;
            Delay = clampedDelay;
            RestDelta = Math.Max(1e-6, restDelta);
            IsAnimating = true;
        }

        public bool Step(double dt)
        {
            if (!IsAnimating)
            {
                return false;
            }

            if (Delay > 0.0)
            {
                if (dt < Delay)
                {
                    Delay -= dt;
                    return true;
                }
                dt -= Delay;
                Delay = 0.0;
                Start = Value;
                StartVelocity = Velocity;
                Elapsed = 0.0;
            }

            Elapsed += dt;
            var (x, v) = SpringSolver.Evaluate(Spec, Start - Target, StartVelocity, Elapsed);
            Value = Target + x;
            Velocity = v;

            double speedLimit = RestDelta * 125.0;
            if ((Math.Abs(x) <= RestDelta && Math.Abs(v) <= speedLimit) || Elapsed >= 8.0)
            {
                Value = Target;
                Velocity = 0.0;
                IsAnimating = false;
                return false;
            }
            return true;
        }
    }

    /// <summary>Zero-allocation ease-out scalar tween for dimming, hover wash, hidden dot fade, and press scale.</summary>
    internal struct ScalarTween
    {
        public double Value;
        public double From;
        public double Target;
        public double Elapsed;
        public double Duration;
        public bool IsAnimating;

        public ScalarTween(double initial)
        {
            Value = initial;
            From = initial;
            Target = initial;
            Elapsed = 0.0;
            Duration = FastTweenSeconds;
            IsAnimating = false;
        }

        public void Jump(double value)
        {
            Value = value;
            From = value;
            Target = value;
            Elapsed = Duration;
            IsAnimating = false;
        }

        public void AnimateTo(double target, double durationSeconds)
        {
            if (Math.Abs(Target - target) <= 1e-9 && (IsAnimating || Math.Abs(Value - target) <= 1e-9))
            {
                return;
            }
            From = Value;
            Target = target;
            Elapsed = 0.0;
            Duration = Math.Max(0.001, durationSeconds);
            if (Math.Abs(Value - Target) <= 1e-5)
            {
                Value = Target;
                IsAnimating = false;
                return;
            }
            IsAnimating = true;
        }

        public bool Step(double dt)
        {
            if (!IsAnimating)
            {
                return false;
            }
            Elapsed += dt;
            if (Elapsed >= Duration)
            {
                Value = Target;
                IsAnimating = false;
                return false;
            }
            double t = EaseStandard(Elapsed / Duration);
            Value = From + (Target - From) * t;
            return true;
        }
    }

    /// <summary>
    /// Rolling-drum typography line matching TKCode.Arc's <c>ArcContentSwap Mode="Roll"</c>:
    /// slides outgoing text out and incoming text in along the drum direction with smooth opacity crossfade.
    /// </summary>
    internal struct DrumLine
    {
        public string CurrentText;
        public string PreviousText;
        public int Direction;
        public bool Slide;
        public ScalarTween Progress;

        public DrumLine(string initial)
        {
            CurrentText = initial;
            PreviousText = string.Empty;
            Direction = 1;
            Slide = true;
            Progress = new ScalarTween(1.0);
        }

        public bool IsAnimating => Progress.IsAnimating;

        public void Set(string text, int direction, ArcMotionLevel motion, bool immediate)
        {
            text ??= string.Empty;
            if (string.Equals(CurrentText, text, StringComparison.Ordinal))
            {
                return;
            }

            if (immediate || motion == ArcMotionLevel.Off)
            {
                PreviousText = string.Empty;
                CurrentText = text;
                Direction = direction >= 0 ? 1 : -1;
                Slide = false;
                Progress.Jump(1.0);
                return;
            }

            PreviousText = CurrentText;
            CurrentText = text;
            Direction = direction >= 0 ? 1 : -1;
            Slide = motion == ArcMotionLevel.Full;
            Progress.Jump(0.0);
            Progress.AnimateTo(1.0, motion == ArcMotionLevel.Full ? DrumRollSeconds : FastTweenSeconds);
        }

        public void Settle()
        {
            PreviousText = string.Empty;
            Progress.Jump(1.0);
        }

        public bool Step(double dt)
        {
            bool moving = Progress.Step(dt);
            if (!moving)
            {
                PreviousText = string.Empty;
            }
            return moving;
        }
    }
}
