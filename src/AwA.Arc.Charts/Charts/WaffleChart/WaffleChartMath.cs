using System;
using System.Collections.Generic;
using System.Globalization;
using AwA.Arc.Motion;
using AwAUI;

namespace AwA.Arc;

/// <summary>
/// Color-free second visual channel for <see cref="WaffleChart"/> cells and swatches,
/// matching official <c>TKCode.Arc/Charts/_SharedB/ChartsBTooltip.cs</c> (<c>ChartsBSwatchShape</c>).
/// </summary>
public enum WaffleSwatchShape
{
    /// <summary>Rounded unit square (radius 22% of cell size; 3px on 10px legend swatches).</summary>
    Square,

    /// <summary>Circular disc cell (radius 50% of cell size).</summary>
    Round,

    /// <summary>Rounded square with a thin surface-colored inner frame ring.</summary>
    Framed,
}

/// <summary>
/// Fill direction for discrete unit cells in a <see cref="WaffleChart"/>.
/// </summary>
public enum WaffleFillOrientation
{
    /// <summary>Column by column from the bottom-left corner, like a glass filling up (TKCode.Arc default).</summary>
    ColumnBottomUp,

    /// <summary>Row by row from the bottom-left corner upward.</summary>
    RowBottomUp,

    /// <summary>Row by row from the top-left corner downward.</summary>
    RowTopDown,

    /// <summary>Column by column from the top-left corner rightward.</summary>
    ColumnTopDown,
}

/// <summary>
/// Read-only snapshot of a single animated cell in a <see cref="WaffleChart"/> for diagnostics and deterministic tests.
/// </summary>
public readonly record struct WaffleCellSnapshot(
    int Id,
    int Slot,
    string? Key,
    double Col,
    double VisualRow,
    double Scale,
    double Opacity,
    Color Color,
    double Round,
    double Frame,
    double Dim,
    double HoverPop);

/// <summary>
/// Pure largest-remainder allocation, slot geometry, OKLab/OKLCH color &amp; shape channel resolution,
/// cubic-bezier easings, and zero-allocation spring/tween math for <see cref="WaffleChart"/>,
/// ported 1:1 from official <c>TKCode.Arc/Charts/WaffleChart</c> and <c>Charts/_SharedB</c>.
/// </summary>
public static class WaffleChartMath
{
    // Official TKCode.Arc WaffleChartToken & WaffleGrid constants
    public const int DefaultRows = 10;
    public const int DefaultColumns = 10;
    public const float DefaultCellSize = 20f;
    public const float DefaultCellGap = 3f;
    public const double GridMaxSize = 300.0;
    public const double SideLegendBreakpoint = 420.0;

    /// <summary>Total stagger window across the grid for entrance, morph travel, and recolor waves (320ms).</summary>
    public const double StaggerSeconds = 0.32;

    /// <summary>Duration of the mid-flight scale dip (<c>[1, 0.62, 1]</c>, low point at 42%) when a cell travels.</summary>
    public const double DipDurationSeconds = 0.62;
    public const double DipLowPoint = 0.42;
    public const double DipMinScale = 0.62;

    /// <summary>Opacity of dimmed non-focused grid cells (TKCode.Arc: 0.26 over 240ms).</summary>
    public const double GridDimOpacity = 0.26;

    /// <summary>Opacity reduction on dimmed legend rows (1 - 0.5 * dim => 0.50).</summary>
    public const double LegendDimReduction = 0.50;

    /// <summary>Scale reduction when pressing a legend row (1 - 0.02 * press => 0.98).</summary>
    public const double LegendPressScaleDelta = 0.02;

    /// <summary>Subtle scale pop added to the actively spotlighted/hovered cell.</summary>
    public const double HoverCellPopScale = 0.055;
    public const double SpotlightCategoryPopScale = 0.025;

    /// <summary>Legend layout metrics matching official TKCode.Arc <c>WaffleLegendItem</c>.</summary>
    public const double LegendRowMinHeight = 36.0;
    public const double LegendRowGap = 2.0;
    public const double LegendPaddingX = 10.0;
    public const double LegendMinWidth = 172.0;
    public const double LegendMaxWidth = 320.0;
    public const double PreviewClearDelaySeconds = 0.060;

    /// <summary>Floating tooltip metrics matching official TKCode.Arc <c>ChartsBTooltip</c> / <c>WaffleGrid</c>.</summary>
    public const double TooltipPaddingX = 12.0;
    public const double TooltipPaddingY = 8.0;
    public const double TooltipMinWidth = 150.0;
    public const double TooltipMaxWidth = 240.0;
    public const double TooltipRadius = 14.0;
    public const double TooltipRowGap = 2.0;
    public const double TooltipColumnGap = 12.0;
    public const double TooltipAnchorGap = 10.0;

    /// <summary>Maximum simulation delta per frame to keep springs rock-solid across pauses.</summary>
    public const double MaxFrameDt = 0.05;

    /// <summary>Target animation frame cadence (~60fps).</summary>
    public static readonly TimeSpan FrameInterval = TimeSpan.FromMilliseconds(16);

    /// <summary>en-US culture matching official TKCode.Arc <c>ChartsBMath.EnUs</c>.</summary>
    public static readonly CultureInfo EnUs = global::AwA.Arc.ArcCulture.Get("en-US");

    /// <summary>Floating tooltip follow spring: <c>SpringSpec.FromPhysical(520, 44)</c> (exact TKCode.Arc).</summary>
    public static readonly SpringSpec TooltipFollowSpring = SpringSpec.FromPhysical(520.0, 44.0);

    /// <summary>Cached settle durations for <see cref="ArcMotionPresets.Morph"/> and <see cref="ArcMotionPresets.Snappy"/>.</summary>
    public static readonly double MorphSettleSeconds = ArcMotionPresets.Morph.EstimateSettle().TotalSeconds;
    public static readonly double SnappySettleSeconds = ArcMotionPresets.Snappy.EstimateSettle().TotalSeconds;

    /// <summary>Neutral fallback foreground-in-surface OKLab shades for 5th+ categories (exact TKCode.Arc <c>s_shades</c>).</summary>
    private static readonly double[] s_neutralShades = [0.40, 0.20, 0.30, 0.14];

    public static double Clamp(double value, double low, double high)
        => value < low ? low : value > high ? high : value;

    public static double Mix(double a, double b, double t) => a + (b - a) * t;

    /// <summary>CSS <c>color-mix(in oklab, color percent%, other)</c>.</summary>
    public static Color MixIn(Color color, double percent, Color other)
        => Oklch.MixOklab(other, color, Clamp(percent, 0.0, 1.0));

    /// <summary>Multiplies a color's alpha channel by <paramref name="alpha"/>.</summary>
    public static Color WithAlpha(Color color, double alpha)
        => Oklch.WithAlpha(color, color.A * Clamp(alpha, 0.0, 1.0));

    /// <summary>Straight sRGB interpolation matching official TKCode.Arc <c>ChartsBMath.Lerp</c>.</summary>
    public static Color LerpSrgb(Color a, Color b, double t)
    {
        float u = (float)Clamp(t, 0.0, 1.0);
        return new Color(
            a.R + (b.R - a.R) * u,
            a.G + (b.G - a.G) * u,
            a.B + (b.B - a.B) * u,
            a.A + (b.A - a.A) * u);
    }

    /// <summary>Arc's default grouped number format (<c>#,0.#</c>, en-US).</summary>
    public static string Grouped(double value)
        => double.IsFinite(value) ? value.ToString("#,0.#", EnUs) : "0";

    /// <summary>Formats a share percentage with <paramref name="decimals"/> fractional digits (en-US).</summary>
    public static string ShareText(double sharePercent, int decimals)
    {
        int d = Math.Clamp(decimals, 0, 4);
        double safe = double.IsFinite(sharePercent) ? sharePercent : 0.0;
        return d switch
        {
            0 => safe.ToString("F0", EnUs) + "%",
            1 => safe.ToString("F1", EnUs) + "%",
            2 => safe.ToString("F2", EnUs) + "%",
            3 => safe.ToString("F3", EnUs) + "%",
            _ => safe.ToString("F4", EnUs) + "%",
        };
    }

    /// <summary>
    /// Converts a logical fill slot index (<c>0..cols*rows-1</c>) into visual grid coordinates <c>(Col, VisualRow)</c>
    /// where <c>(0, 0)</c> is the top-left cell and <c>(0, rows - 1)</c> is the bottom-left cell.
    /// </summary>
    public static (double Col, double VisualRow) SlotToGrid(int slot, int cols, int rows, WaffleFillOrientation orientation)
    {
        int safeCols = Math.Max(1, cols);
        int safeRows = Math.Max(1, rows);
        int s = Math.Max(0, slot);

        return orientation switch
        {
            WaffleFillOrientation.RowBottomUp => (s % safeCols, safeRows - 1 - (s / safeCols)),
            WaffleFillOrientation.RowTopDown => (s % safeCols, s / safeCols),
            WaffleFillOrientation.ColumnTopDown => (s / safeRows, s % safeRows),
            _ => (s / safeRows, safeRows - 1 - (s % safeRows)),
        };
    }

    /// <summary>
    /// Converts visual grid coordinates <c>(col, visualRow)</c> into the logical fill slot index.
    /// </summary>
    public static int GridToSlot(int col, int visualRow, int cols, int rows, WaffleFillOrientation orientation)
    {
        int safeCols = Math.Max(1, cols);
        int safeRows = Math.Max(1, rows);
        int c = Math.Clamp(col, 0, safeCols - 1);
        int r = Math.Clamp(visualRow, 0, safeRows - 1);

        return orientation switch
        {
            WaffleFillOrientation.RowBottomUp => (safeRows - 1 - r) * safeCols + c,
            WaffleFillOrientation.RowTopDown => r * safeCols + c,
            WaffleFillOrientation.ColumnTopDown => c * safeRows + r,
            _ => c * safeRows + (safeRows - 1 - r),
        };
    }

    /// <summary>
    /// Zero-allocation Hamilton largest-remainder integer cell allocator matching official TKCode.Arc and
    /// <see cref="WaffleAllocator.Allocate"/> 1:1 (tie-breaking by original category order).
    /// </summary>
    public static double AllocateInto(
        IReadOnlyList<WaffleCategory> categories,
        Span<int> counts,
        Span<(int Index, double Rem)> remainders,
        int totalCells)
    {
        int n = categories.Count;
        counts.Slice(0, n).Clear();
        if (n == 0 || totalCells <= 0)
        {
            return 0.0;
        }

        double total = 0.0;
        for (int i = 0; i < n; i++)
        {
            double v = categories[i].Value;
            if (double.IsFinite(v) && v > 0.0)
            {
                total += v;
            }
        }
        if (total <= 0.0)
        {
            return 0.0;
        }

        int assigned = 0;
        for (int i = 0; i < n; i++)
        {
            double v = categories[i].Value;
            double safe = double.IsFinite(v) && v > 0.0 ? v : 0.0;
            double exact = safe / total * totalCells;
            int floor = (int)Math.Floor(exact);
            counts[i] = floor;
            assigned += floor;
            remainders[i] = (i, exact - floor);
        }

        // Stable insertion sort descending by remainder, ascending by original index (zero heap allocations)
        for (int i = 1; i < n; i++)
        {
            var cur = remainders[i];
            int j = i - 1;
            while (j >= 0 && (remainders[j].Rem < cur.Rem
                || (remainders[j].Rem == cur.Rem && remainders[j].Index > cur.Index)))
            {
                remainders[j + 1] = remainders[j];
                j--;
            }
            remainders[j + 1] = cur;
        }

        int leftover = totalCells - assigned;
        for (int k = 0; k < leftover && k < n; k++)
        {
            counts[remainders[k].Index]++;
        }

        return total;
    }

    /// <summary>
    /// Resolves the category fill color matching official TKCode.Arc <c>WaffleChart.ColorOf</c>:
    /// explicit <see cref="WaffleCategory.Color"/> wins; else the effective accent category takes <c>Series1</c>,
    /// the next three categories take <c>Series2..Series4</c>, and subsequent categories take OKLab neutral steps
    /// <c>[40%, 20%, 30%, 14%]</c> of Foreground mixed into Surface.
    /// </summary>
    public static Color ResolveCategoryColor(
        WaffleCategory category,
        string? effectiveAccent,
        int neutralRank,
        ArcDesignTokens tokens)
    {
        if (category.Color is { } explicitColor)
        {
            return explicitColor;
        }
        if (effectiveAccent is not null && string.Equals(category.Key, effectiveAccent, StringComparison.Ordinal))
        {
            return tokens.Series1;
        }
        return neutralRank switch
        {
            0 => tokens.Series2,
            1 => tokens.Series3,
            2 => tokens.Series4,
            _ => MixIn(tokens.Foreground, s_neutralShades[(Math.Max(3, neutralRank) - 3) % s_neutralShades.Length], tokens.Surface),
        };
    }

    /// <summary>
    /// Resolves the color-free second channel shape matching official TKCode.Arc <c>WaffleChart.ShapeOf</c>:
    /// accent category is always <see cref="WaffleSwatchShape.Square"/>; non-accent categories cycle
    /// Square → Round → Framed by neutral rank.
    /// </summary>
    public static WaffleSwatchShape ResolveCategoryShape(
        string? key,
        string? effectiveAccent,
        int neutralRank,
        bool showShapeChannel)
    {
        if (!showShapeChannel || key is null || (effectiveAccent is not null && string.Equals(key, effectiveAccent, StringComparison.Ordinal)))
        {
            return WaffleSwatchShape.Square;
        }
        if (neutralRank < 0)
        {
            return WaffleSwatchShape.Square;
        }
        return (WaffleSwatchShape)(neutralRank % 3);
    }

    /// <summary>Returns the cell corner roundness fraction and frame ring intensity for <paramref name="shape"/>.</summary>
    public static (double Round, double Frame) ShapeMetrics(WaffleSwatchShape shape) => shape switch
    {
        WaffleSwatchShape.Round => (0.50, 0.0),
        WaffleSwatchShape.Framed => (0.22, 1.0),
        _ => (0.22, 0.0),
    };

    /// <summary>Evaluates Arc's <c>--ease-standard</c> cubic-bezier(0.22, 1, 0.36, 1).</summary>
    public static double EaseStandard(double t)
    {
        t = Clamp(t, 0.0, 1.0);
        if (t <= 0.0) return 0.0;
        if (t >= 1.0) return 1.0;
        return CubicBezierY(0.22, 1.0, 0.36, 1.0, t);
    }

    /// <summary>Evaluates Arc's <c>--ease-in-out</c> cubic-bezier(0.45, 0, 0.55, 1) used for cell travel dip.</summary>
    public static double EaseInOut(double t)
    {
        t = Clamp(t, 0.0, 1.0);
        if (t <= 0.0) return 0.0;
        if (t >= 1.0) return 1.0;
        return CubicBezierY(0.45, 0.0, 0.55, 1.0, t);
    }

    private static double CubicBezierY(double x1, double y1, double x2, double y2, double x)
    {
        double u = x;
        for (int i = 0; i < 6; i++)
        {
            double cx = SampleBezier(x1, x2, u) - x;
            double dx = SampleBezierDerivative(x1, x2, u);
            if (Math.Abs(cx) < 1e-6 || Math.Abs(dx) < 1e-6) break;
            u = Clamp(u - cx / dx, 0.0, 1.0);
        }
        return SampleBezier(y1, y2, u);
    }

    private static double SampleBezier(double p1, double p2, double u)
    {
        double inv = 1.0 - u;
        return 3.0 * inv * inv * u * p1 + 3.0 * inv * u * u * p2 + u * u * u;
    }

    private static double SampleBezierDerivative(double p1, double p2, double u)
    {
        double inv = 1.0 - u;
        return 3.0 * inv * inv * p1 + 6.0 * inv * u * (p2 - p1) + 3.0 * u * u * (1.0 - p2);
    }

    /// <summary>Closed-form damped harmonic spring evaluation matching TKCode.Arc <c>ChartsBMath.Spring</c>.</summary>
    public static (double Value, double Velocity) EvaluateSpring(in SpringSpec spec, double from, double to, double velocity, double t)
    {
        if (t <= 0.0)
        {
            return (from, velocity);
        }
        var (x, v) = SpringSolver.Evaluate(spec, from - to, velocity, t);
        return (to + x, v);
    }

    /// <summary>Zero-allocation closed-form spring channel.</summary>
    internal struct SpringChannel
    {
        public double Value;
        public double Target;
        public double Velocity;
        public SpringSpec Spec;
        public bool Active;

        public SpringChannel(double initial, SpringSpec spec)
        {
            Value = initial;
            Target = initial;
            Velocity = 0.0;
            Spec = spec;
            Active = false;
        }

        public void Jump(double value)
        {
            Value = value;
            Target = value;
            Velocity = 0.0;
            Active = false;
        }

        public void AnimateTo(double target, SpringSpec spec, bool animate)
        {
            Spec = spec;
            Target = target;
            if (!animate || (Math.Abs(Value - target) <= 0.0005 && Math.Abs(Velocity) <= 0.005))
            {
                Jump(target);
                return;
            }
            Active = true;
        }

        public bool Step(double dt)
        {
            if (!Active) return false;
            var (x, v) = SpringSolver.Evaluate(Spec, Value - Target, Velocity, dt);
            Value = Target + x;
            Velocity = v;
            if (Math.Abs(x) <= 0.002 && Math.Abs(v) <= 0.02)
            {
                Value = Target;
                Velocity = 0.0;
                Active = false;
                return false;
            }
            return true;
        }
    }

    /// <summary>Zero-allocation eased tween channel.</summary>
    internal struct TweenChannel
    {
        public double From;
        public double Target;
        public double Value;
        public double Elapsed;
        public double Duration;
        public bool Active;

        public TweenChannel(double initial)
        {
            From = initial;
            Target = initial;
            Value = initial;
            Elapsed = 0.0;
            Duration = 0.0;
            Active = false;
        }

        public void Jump(double value)
        {
            From = value;
            Target = value;
            Value = value;
            Elapsed = 0.0;
            Duration = 0.0;
            Active = false;
        }

        public void AnimateTo(double target, double durationSeconds, bool animate)
        {
            if (!animate || durationSeconds <= 0.001 || Math.Abs(Value - target) <= 0.0005)
            {
                Jump(target);
                return;
            }
            From = Value;
            Target = target;
            Elapsed = 0.0;
            Duration = durationSeconds;
            Active = true;
        }

        public bool Step(double dt)
        {
            if (!Active) return false;
            Elapsed += dt;
            if (Elapsed >= Duration)
            {
                Value = Target;
                From = Target;
                Elapsed = Duration;
                Active = false;
                return false;
            }
            double p = EaseStandard(Elapsed / Duration);
            Value = From + (Target - From) * p;
            return true;
        }
    }
}
