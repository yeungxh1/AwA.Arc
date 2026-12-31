using System;
using System.Globalization;
using AwA.Arc.Motion;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// Pure numbers, formatting, axis tick rules, live axis growth steps, and easing/tween/spring primitives for
/// <see cref="AgentTimeline"/> (1:1 port of official <c>TKCode.Arc.AgentTimelineMath</c>).
/// </summary>
internal static class AgentTimelineMath
{
    /// <summary>Nice tick steps in seconds, smallest first.</summary>
    private static readonly double[] s_steps =
    [
        0.1, 0.2, 0.5, 1, 2, 5, 10, 15, 30, 60, 120, 300, 600, 900, 1800, 3600, 7200, 10800, 21600, 43200, 86400
    ];

    /// <summary>At most this many ticks (0 included) on the axis: 26.4 s shows 0 to 25 s in 5 s steps.</summary>
    public const int MaxTicks = 6;

    /// <summary>Ticks closer than this (px) take the next step up.</summary>
    public const double MinTickSpacing = 40;

    /// <summary>The live axis grows once the time passes this share of it.</summary>
    public const double LiveGrowAt = 0.9;

    /// <summary>The live axis grows to a nice length past this multiple of the time.</summary>
    public const double LiveGrowBy = 1.5;

    /// <summary>The shortest live axis in seconds.</summary>
    public const double LiveMinimumAxis = 5;

    private const long TenthsPerMinute = 600;
    private static readonly CultureInfo s_invariant = CultureInfo.InvariantCulture;

    /// <summary>Rounds to one decimal, half away from zero (0.05 -> 0.1).</summary>
    public static double RoundTenths(double seconds)
        => Math.Round(Math.Max(0, seconds) * 10, MidpointRounding.AwayFromZero) / 10;

    /// <summary>
    /// A time with one decimal: "0.1s", "26.4s"; from a minute on "1m 05.3s" (whole minutes, then seconds with two
    /// digits and one decimal so the width stays put while it counts).
    /// </summary>
    public static string Seconds(double seconds)
    {
        if (!double.IsFinite(seconds) || seconds <= 0)
        {
            return "0.0s";
        }
        long tenths = (long)Math.Round(seconds * 10.0, MidpointRounding.AwayFromZero);
        if (tenths < TenthsPerMinute)
        {
            return (tenths / 10.0).ToString("0.0", s_invariant) + "s";
        }
        long minutes = tenths / TenthsPerMinute;
        double rest = (tenths % TenthsPerMinute) / 10.0;
        return string.Create(s_invariant, $"{minutes}m {rest:00.0}s");
    }

    /// <summary>A tick label: "0s", "5s", "0.5s"; from a minute on "1m" or "1m 30s".</summary>
    public static string Tick(double seconds)
    {
        double t = Math.Round(Math.Max(0, seconds), 3);
        if (t < 60)
        {
            return t.ToString("0.#", s_invariant) + "s";
        }
        int minutes = (int)Math.Floor(t / 60);
        double rest = Math.Round(t - minutes * 60, 1);
        return rest <= 0
            ? minutes.ToString(s_invariant) + "m"
            : minutes.ToString(s_invariant) + "m " + rest.ToString("0.#", s_invariant) + "s";
    }

    /// <summary>Tokens with thousands separators: "1,040", "51,210".</summary>
    public static string Tokens(long tokens) => Math.Max(0, tokens).ToString("#,0", s_invariant);

    /// <summary>US dollars with two decimals, rounded half away from zero: 0.005248 -> "$0.01".</summary>
    public static string Cost(double dollars)
        => "$" + Math.Round(Math.Max(0, dollars), 2, MidpointRounding.AwayFromZero).ToString("0.00", s_invariant);

    /// <summary>A speedup with one decimal: 1.508 -> "1.5".</summary>
    public static string Speedup(double factor)
        => Math.Round(Math.Max(0, factor), 1, MidpointRounding.AwayFromZero).ToString("0.0", s_invariant);

    /// <summary>A playback speed: 0.5 -> "0.5", 1 -> "1", 2 -> "2".</summary>
    public static string Speed(double speed) => speed.ToString("0.##", s_invariant);

    /// <summary>Rounds a token count the way it is shown (half up).</summary>
    public static long RoundTokens(double tokens) => (long)Math.Floor(tokens + 0.5);

    /// <summary>
    /// The tick step for an axis of <paramref name="axis"/> seconds drawn <paramref name="width"/> px wide: the smallest
    /// nice step (0.1, 0.2, 0.5, 1, 2, 5, 10, 15, 30 s, 1, 2, 5, 10, 15, 30 min, ...) that gives at most six ticks from zero
    /// and keeps them at least <paramref name="minimumSpacing"/> px apart.
    /// </summary>
    public static double TickStep(double axis, double width = double.PositiveInfinity, double minimumSpacing = MinTickSpacing)
    {
        if (!(axis > 0) || !double.IsFinite(axis))
        {
            return 1;
        }
        for (int i = 0; i < s_steps.Length; i++)
        {
            double step = s_steps[i];
            int ticks = (int)Math.Floor(axis / step + 1e-9) + 1;
            if (ticks > MaxTicks)
            {
                continue;
            }
            if (double.IsFinite(width) && width > 0 && step / axis * width < minimumSpacing && ticks > 2)
            {
                continue;
            }
            return step;
        }
        return s_steps[^1];
    }

    /// <summary>The number of ticks from zero up to the axis length (the last one at or before the end).</summary>
    public static int TickCount(double axis, double step)
        => step > 0 && axis >= 0 ? (int)Math.Floor(axis / step + 1e-9) + 1 : 1;

    /// <summary><paramref name="seconds"/> rounded up to a whole tick step of itself (6.75 -> 8, 10.8 -> 12, 27 -> 30).</summary>
    public static double NiceCeiling(double seconds)
    {
        if (!(seconds > 0))
        {
            return LiveMinimumAxis;
        }
        double step = TickStep(seconds);
        return Math.Ceiling(seconds / step - 1e-9) * step;
    }

    /// <summary>
    /// The axis length of a live run at <paramref name="extent"/> seconds (the later of now and the last thing that
    /// happened). It only grows, and only in calm steps: 5 -> 8 -> 12 -> 20 -> 30 -> 50 s.
    /// </summary>
    public static double LiveAxis(double extent, double current)
    {
        extent = Math.Max(0, extent);
        if (current > 0 && extent <= current * LiveGrowAt)
        {
            return current;
        }
        return Math.Max(Math.Max(current, LiveMinimumAxis), NiceCeiling(Math.Max(extent, 0.01) * LiveGrowBy));
    }

    // ---- Cubic-bezier easings (exact 1:1 with TKCode.Arc ArcEasings) ----

    /// <summary>Arc standard easing: cubic-bezier(0.2, 0, 0, 1).</summary>
    public static double EaseStandard(double x) => EvalCubicBezier(x, 0.2, 0.0, 0.0, 1.0);

    /// <summary>Arc enter easing: cubic-bezier(0, 0, 0.2, 1).</summary>
    public static double EaseEnter(double x) => EvalCubicBezier(x, 0.0, 0.0, 0.2, 1.0);

    /// <summary>Arc in-out easing: cubic-bezier(0.4, 0, 0.2, 1).</summary>
    public static double EaseInOut(double x) => EvalCubicBezier(x, 0.4, 0.0, 0.2, 1.0);

    private static double EvalCubicBezier(double x, double x1, double y1, double x2, double y2)
    {
        if (x <= 0.0) return 0.0;
        if (x >= 1.0) return 1.0;

        double t = x;
        for (int i = 0; i < 6; i++)
        {
            double inv = 1.0 - t;
            double bx = 3.0 * inv * inv * t * x1 + 3.0 * inv * t * t * x2 + t * t * t;
            double dx = 3.0 * inv * inv * x1 + 6.0 * inv * t * (x2 - x1) + 3.0 * t * t * (1.0 - x2);
            if (Math.Abs(dx) < 1e-6) break;
            t = Math.Clamp(t - (bx - x) / dx, 0.0, 1.0);
        }

        double u = 1.0 - t;
        return 3.0 * u * u * t * y1 + 3.0 * u * t * t * y2 + t * t * t;
    }
}

/// <summary>Easing selector for allocation-free <see cref="TimelineTween"/> structs.</summary>
internal enum TimelineEase : byte
{
    Standard,
    Enter,
    InOut,
}

/// <summary>
/// Allocation-free wall-clock tween value (exact 1:1 equivalent of TKCode.Arc <c>ExplainerValue</c>).
/// </summary>
internal struct TimelineTween
{
    private double _from;
    private double _to;
    private double _startWall;
    private double _duration;
    private TimelineEase _ease;

    public TimelineTween(double initial)
    {
        _from = initial;
        _to = initial;
        _startWall = double.NegativeInfinity;
        _duration = 0.0;
        _ease = TimelineEase.Standard;
    }

    public readonly double Target => _to;

    public void Jump(double value)
    {
        _from = value;
        _to = value;
        _startWall = double.NegativeInfinity;
        _duration = 0.0;
    }

    public void Tween(double target, double wall, double duration, TimelineEase ease = TimelineEase.Standard, double delay = 0.0)
    {
        double current = Value(wall);
        _from = current;
        _to = target;
        _startWall = wall + Math.Max(0.0, delay);
        _duration = Math.Max(0.0, duration);
        _ease = ease;
        if (_duration <= 1e-9 && delay <= 1e-9)
        {
            _from = target;
            _startWall = double.NegativeInfinity;
        }
    }

    public readonly bool IsMoving(double wall)
        => !double.IsNegativeInfinity(_startWall) && wall < _startWall + _duration;

    public readonly double Value(double wall)
    {
        if (double.IsNegativeInfinity(_startWall) || _duration <= 1e-9)
        {
            return _to;
        }
        if (wall <= _startWall)
        {
            return _from;
        }
        double u = (wall - _startWall) / _duration;
        if (u >= 1.0)
        {
            return _to;
        }
        double eased = _ease switch
        {
            TimelineEase.Enter => AgentTimelineMath.EaseEnter(u),
            TimelineEase.InOut => AgentTimelineMath.EaseInOut(u),
            _ => AgentTimelineMath.EaseStandard(u),
        };
        return _from + (_to - _from) * eased;
    }
}

/// <summary>
/// Allocation-free 1D spring value using closed-form <see cref="SpringSolver"/> with velocity preservation on retarget.
/// </summary>
internal struct TimelineSpring
{
    private double _value;
    private double _velocity;
    private double _target;
    private bool _active;

    public TimelineSpring(double initial)
    {
        _value = initial;
        _target = initial;
        _velocity = 0.0;
        _active = false;
    }

    public readonly double Value => _value;
    public readonly double Target => _target;
    public readonly bool IsMoving => _active;

    public void Jump(double value)
    {
        _value = value;
        _target = value;
        _velocity = 0.0;
        _active = false;
    }

    public void SetTarget(double target, bool animate)
    {
        _target = target;
        if (!animate)
        {
            _value = target;
            _velocity = 0.0;
            _active = false;
            return;
        }
        if (Math.Abs(_value - _target) > 0.0005 || Math.Abs(_velocity) > 0.005)
        {
            _active = true;
        }
        else
        {
            _value = _target;
            _velocity = 0.0;
            _active = false;
        }
    }

    public bool Step(double dt, in SpringSpec spec, double restDelta = 0.0005, double restSpeed = 0.005)
    {
        if (!_active)
        {
            return false;
        }
        double clamped = Math.Clamp(dt, 0.0, 0.1);
        var (disp, vel) = SpringSolver.Evaluate(spec, _value - _target, _velocity, clamped);
        _value = _target + disp;
        _velocity = vel;
        if (Math.Abs(disp) < restDelta && Math.Abs(vel) < restSpeed)
        {
            _value = _target;
            _velocity = 0.0;
            _active = false;
            return true;
        }
        return true;
    }
}
