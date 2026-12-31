using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using AwAUI.UI;

namespace AwA.Arc.Motion;

/// <summary>Looping motion that <see cref="ArcAmbientMotion"/> drives on the compositor.</summary>
public enum ArcAmbientEffect
{
    /// <summary>One clockwise turn every 0.7s at constant speed, around the element's center.</summary>
    Spin,

    /// <summary>Sweep from one element width left of the box to two widths right of it every 1.5s. The element stays hidden until it has a width.</summary>
    SkeletonWave,

    /// <summary>Opacity 0.52 → 1 → 0.52 every 1.8s.</summary>
    Breathe,
}

/// <summary>How an element driven by <see cref="ArcAmbientMotion"/> first appears.</summary>
public enum ArcAmbientEntrance
{
    /// <summary>Starts at full size and opacity.</summary>
    None,

    /// <summary>Grows from 76% size and fades in over 180ms.</summary>
    Pop,

    /// <summary>Fades in over 120ms.</summary>
    Fade,
}

/// <summary>
/// Runs endless loading motion (spinners, skeleton sheens, breathing fills) for every element mounted on the same
/// <see cref="UIRoot"/> from one frame callback, as compositor visual overrides: a frame in which only these move
/// needs no build, style, layout or repaint. Elements of the same effect move in phase.
/// </summary>
public static class ArcAmbientMotion
{
    private const double SpinPeriod = 0.7;
    private const double WavePeriod = 1.5;
    private const double BreathePeriod = 1.8;
    private const float BreatheMinOpacity = 0.52f;
    private const double PopSeconds = 0.18;
    private const float PopStartScale = 0.76f;
    private const double FadeSeconds = 0.12;

    private static readonly ConditionalWeakTable<UIRoot, Hub> s_hubs = new();

    /// <summary>
    /// Starts <paramref name="effect"/> on the element <paramref name="target"/> points to, following the ref if it is
    /// filled later or re-pointed. Dispose the handle to stop and restore the element. Returns null without a root.
    /// </summary>
    public static IDisposable? Attach(UIRoot? root, Ref<Element> target, ArcAmbientEffect effect)
        => Attach(root, target, effect, ArcAmbientEntrance.None);

    /// <summary>
    /// Starts <paramref name="effect"/> like <see cref="Attach(UIRoot?, Ref{Element}, ArcAmbientEffect)"/>, and plays
    /// <paramref name="entrance"/> on the same override first, so the element needs no CSS animation to appear.
    /// </summary>
    public static IDisposable? Attach(UIRoot? root, Ref<Element> target, ArcAmbientEffect effect, ArcAmbientEntrance entrance)
    {
        ArgumentNullException.ThrowIfNull(target);
        if (root is null)
        {
            return null;
        }
        return s_hubs.GetValue(root, static r => new Hub(r)).Add(target, effect, entrance);
    }

    /// <summary>Number of elements currently driven on <paramref name="root"/>.</summary>
    public static int GetActiveCount(UIRoot? root)
        => root is not null && s_hubs.TryGetValue(root, out var hub) ? hub.Count : 0;

    internal static VisualProps Sample(ArcAmbientEffect effect, double seconds, float width)
    {
        switch (effect)
        {
            case ArcAmbientEffect.Spin:
                return new VisualProps { RotationRad = (float)(Phase(seconds, SpinPeriod) * Math.Tau) };

            case ArcAmbientEffect.SkeletonWave:
                if (!(width > 0f))
                {
                    return new VisualProps { Opacity = 0f };
                }
                double sweep = CubicBezier(0.4, 0.0, 0.2, 1.0, Phase(seconds, WavePeriod));
                return new VisualProps { TranslateX = (float)((sweep * 3.0 - 1.0) * width) };

            default:
                double phase = Phase(seconds, BreathePeriod) * 2.0;
                double rise = CubicBezier(0.65, 0.0, 0.35, 1.0, phase <= 1.0 ? phase : phase - 1.0);
                double level = phase <= 1.0 ? rise : 1.0 - rise;
                return new VisualProps { Opacity = BreatheMinOpacity + (1f - BreatheMinOpacity) * (float)level };
        }
    }

    internal static void Enter(ref VisualProps props, ArcAmbientEntrance entrance, double elapsedSeconds)
    {
        if (entrance == ArcAmbientEntrance.Pop && elapsedSeconds < PopSeconds)
        {
            float t = (float)CubicBezier(0.16, 1.0, 0.3, 1.0, Math.Max(0.0, elapsedSeconds) / PopSeconds);
            float scale = PopStartScale + (1f - PopStartScale) * t;
            props.ScaleX *= scale;
            props.ScaleY *= scale;
            props.Opacity *= t;
        }
        else if (entrance == ArcAmbientEntrance.Fade && elapsedSeconds < FadeSeconds)
        {
            props.Opacity *= (float)CubicBezier(0.22, 1.0, 0.36, 1.0, Math.Max(0.0, elapsedSeconds) / FadeSeconds);
        }
    }

    private static double Phase(double seconds, double period)
    {
        double phase = seconds % period / period;
        return phase < 0.0 ? phase + 1.0 : phase;
    }

    // CSS cubic-bezier(x1, y1, x2, y2): solve the curve parameter for x, then evaluate y
    private static double CubicBezier(double x1, double y1, double x2, double y2, double x)
    {
        if (x <= 0.0) return 0.0;
        if (x >= 1.0) return 1.0;

        double t = x;
        for (int i = 0; i < 8; i++)
        {
            double error = Curve(x1, x2, t) - x;
            if (Math.Abs(error) < 1e-5) break;
            double slope = Slope(x1, x2, t);
            if (Math.Abs(slope) < 1e-6) break;
            t = Math.Clamp(t - error / slope, 0.0, 1.0);
        }
        return Curve(y1, y2, t);
    }

    private static double Curve(double p1, double p2, double t)
    {
        double u = 1.0 - t;
        return 3.0 * u * u * t * p1 + 3.0 * u * t * t * p2 + t * t * t;
    }

    private static double Slope(double p1, double p2, double t)
    {
        double u = 1.0 - t;
        return 3.0 * u * u * p1 + 6.0 * u * t * (p2 - p1) + 3.0 * t * t * (1.0 - p2);
    }

    private sealed class Hub
    {
        private readonly UIRoot _root;
        private readonly List<Entry> _entries = [];
        private readonly Action _tick;
        private IDisposable? _timer;
        private bool _ticking;
        private bool _removedWhileTicking;

        public Hub(UIRoot root)
        {
            _root = root;
            _tick = OnTick;
        }

        public int Count => _entries.Count;

        public IDisposable Add(Ref<Element> target, ArcAmbientEffect effect, ArcAmbientEntrance entrance)
        {
            double now = _root.Clock?.Now.TotalSeconds ?? 0.0;
            var entry = new Entry(this, target, effect, entrance, now);
            _entries.Add(entry);
            if (_root.Clock is { } clock)
            {
                if (_waiting) StopWaiting();
                entry.Apply(now);
                _timer ??= clock.ScheduleFrame(_tick);
            }
            return entry;
        }

        public void Remove(Entry entry)
        {
            if (_ticking)
            {
                _removedWhileTicking = true;
                return;
            }
            _entries.Remove(entry);
            if (_entries.Count == 0)
            {
                if (_waiting) StopWaiting();
                _timer?.Dispose();
                _timer = null;
            }
        }

        // A root shares one frame callback. If every target is outside the
        // viewport, replace it with a single listener until a target returns.
        private bool _waiting;

        private void StopWaiting()
        {
            _root.LayoutCompleted -= CheckVisibility;
            _waiting = false;
        }

        private void CheckVisibility(UIRoot root)
        {
            if (!_waiting || root.Clock is not { } clock) return;
            for (int i = 0; i < _entries.Count; i++)
            {
                if (_entries[i].IsHidden(root)) continue;
                StopWaiting();
                _timer ??= clock.ScheduleFrame(_tick);
                return;
            }
        }

        private void OnTick()
        {
            _timer = null;
            if (_root.Clock is not { } clock)
            {
                return;
            }

            double seconds = clock.Now.TotalSeconds;
            bool filter = DemoViewport.Enabled;
            bool hasVisibleTarget = false;
            _ticking = true;
            try
            {
                for (int i = 0; i < _entries.Count; i++)
                {
                    if (filter && _entries[i].IsHidden(_root)) continue;
                    hasVisibleTarget = true;
                    _entries[i].Apply(seconds);
                }
            }
            finally
            {
                _ticking = false;
            }

            if (_removedWhileTicking)
            {
                _removedWhileTicking = false;
                _entries.RemoveAll(static e => e.Stopped);
            }
            if (_entries.Count == 0 || _timer is not null) return;
            if (hasVisibleTarget)
            {
                _timer = clock.ScheduleFrame(_tick);
            }
            else
            {
                _waiting = true;
                _root.LayoutCompleted += CheckVisibility;
            }
        }
    }

    private sealed class Entry(Hub hub, Ref<Element> target, ArcAmbientEffect effect, ArcAmbientEntrance entrance, double startSeconds) : IDisposable
    {
        private Element? _driven;

        public bool Stopped { get; private set; }

        public bool IsHidden(UIRoot root) => DemoViewport.IsOffscreen(root, target.Current);

        public void Apply(double seconds)
        {
            if (Stopped)
            {
                return;
            }

            var element = target.Current;
            if (!ReferenceEquals(element, _driven))
            {
                _driven?.ClearVisualOverride();
                _driven = element;
            }
            if (element is not { IsAttached: true })
            {
                return;
            }

            float width = effect == ArcAmbientEffect.SkeletonWave ? element.BoundingRect.Width : 0f;
            var props = Sample(effect, seconds, width);
            if (entrance != ArcAmbientEntrance.None)
            {
                Enter(ref props, entrance, seconds - startSeconds);
            }
            element.SetVisualOverride(props);
        }

        public void Dispose()
        {
            if (Stopped)
            {
                return;
            }
            Stopped = true;
            _driven?.ClearVisualOverride();
            _driven = null;
            hub.Remove(this);
        }
    }
}
