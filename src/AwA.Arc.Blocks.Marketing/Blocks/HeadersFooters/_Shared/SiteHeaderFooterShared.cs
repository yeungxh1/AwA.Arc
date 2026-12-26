// Ported from Arc's free headers-and-footers blocks (MIT, Copyright (c) 2026 Elia Kuratli).
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using AwAUI.Svg;
using AwAUI.Text;
using AwAUI.UI;

namespace AwA.Arc.Blocks;

/// <summary>
/// Official Arc motion springs, easing curves and durations for the Headers and footers block group. Every spring
/// matches Arc's <c>(visualDuration, bounce)</c> specification (<c>GROW 0.44</c>, <c>SHRINK 0.34</c>, <c>GLIDE 0.30</c>,
/// <c>SLIDE 0.40</c>, <c>MORPH 0.42</c>, <c>SMOOTH 0.40</c>, <c>SNAPPY 0.26</c>).
/// </summary>
internal static class SiteMotion
{
    public static readonly SpringSpec Grow = SpringSpec.FromVisual(0.44, 0.0);
    public static readonly SpringSpec Shrink = SpringSpec.FromVisual(0.34, 0.0);
    public static readonly SpringSpec Glide = SpringSpec.FromVisual(0.30, 0.0);
    public static readonly SpringSpec Slide = SpringSpec.FromVisual(0.40, 0.0);
    public static readonly SpringSpec Morph = SpringSpec.FromVisual(0.42, 0.0);
    public static readonly SpringSpec Smooth = SpringSpec.FromVisual(0.40, 0.0);
    public static readonly SpringSpec Snappy = SpringSpec.FromVisual(0.26, 0.0);

    public const double Instant = 0.12;
    public const double Fast = 0.16;
    public const double Exit = 0.18;
    public const double Standard = 0.24;
    public const double Considered = 0.48;

    public static double Ease(SiteEase ease, double t) => ease switch
    {
        SiteEase.Enter => Bezier(0.16, 1.0, 0.30, 1.0, t),
        SiteEase.Standard => Bezier(0.22, 1.0, 0.36, 1.0, t),
        SiteEase.InOut => Bezier(0.65, 0.0, 0.35, 1.0, t),
        _ => Math.Clamp(t, 0.0, 1.0),
    };

    /// <summary>CSS <c>cubic-bezier(x1, y1, x2, y2)</c>: solves x(s) = t with Newton steps and a bisection fallback.</summary>
    private static double Bezier(double x1, double y1, double x2, double y2, double t)
    {
        if (!(t > 0.0)) return 0.0;
        if (t >= 1.0) return 1.0;
        double cx = 3.0 * x1, bx = 3.0 * (x2 - x1) - cx, ax = 1.0 - cx - bx;
        double cy = 3.0 * y1, by = 3.0 * (y2 - y1) - cy, ay = 1.0 - cy - by;
        double s = t;
        for (int i = 0; i < 6; i++)
        {
            double err = ((ax * s + bx) * s + cx) * s - t;
            if (Math.Abs(err) < 1e-5) return ((ay * s + by) * s + cy) * s;
            double slope = (3.0 * ax * s + 2.0 * bx) * s + cx;
            if (Math.Abs(slope) < 1e-6) break;
            s -= err / slope;
        }
        double lo = 0.0, hi = 1.0;
        for (int i = 0; i < 24; i++)
        {
            s = (lo + hi) * 0.5;
            if (((ax * s + bx) * s + cx) * s < t) lo = s; else hi = s;
        }
        return ((ay * s + by) * s + cy) * s;
    }

    public static double Approach(double current, double target, double tau, double dt, double epsilon = 1e-3)
    {
        double diff = target - current;
        if (Math.Abs(diff) <= epsilon) return target;
        if (!(tau > 0) || !(dt > 0)) return target;
        double next = current + diff * (1.0 - Math.Exp(-dt / tau));
        return Math.Abs(target - next) <= epsilon ? target : next;
    }

    /// <summary>Evaluates Arc's 360ms error shake curve (0, -6, 5, -3, 1, 0).</summary>
    public static double EvalShakePx(double elapsedSeconds)
    {
        const double duration = 0.36;
        if (elapsedSeconds <= 0 || elapsedSeconds >= duration) return 0;
        double p = elapsedSeconds / duration * 5.0; // 5 segments across 6 keyframes
        int seg = Math.Clamp((int)Math.Floor(p), 0, 4);
        double f = p - seg;
        // ease-out per segment
        double e = 1.0 - (1.0 - f) * (1.0 - f);
        ReadOnlySpan<double> keys = [0.0, -6.0, 5.0, -3.0, 1.0, 0.0];
        return keys[seg] + (keys[seg + 1] - keys[seg]) * e;
    }
}

internal enum SiteEase : byte
{
    Linear,
    Enter,
    Standard,
    InOut,
}

/// <summary>
/// One component's frame loop. It is aligned with the display refresh (<see cref="UIClock.ScheduleFrame"/>), advances by the
/// time that really passed, so 120 Hz screens and dropped frames keep the same speed, and stops by itself once nothing moves.
/// </summary>
internal sealed class SiteFrameLoop
{
    /// <summary>Longest step taken after a stall, so an animation resumes instead of jumping to its end.</summary>
    private const double MaxStep = 0.064;

    private readonly Func<double, bool> _step;
    private readonly Action _onFrame;
    private UIClock? _clock;
    private IDisposable? _pending;
    private TimeSpan _last;

    /// <param name="step">Advances by the given seconds; returns true while another frame is needed.</param>
    public SiteFrameLoop(Func<double, bool> step)
    {
        _step = step;
        _onFrame = OnFrame;
    }

    public bool IsActive => _pending is not null;

    public void Start(UIClock? clock)
    {
        if (_pending is not null || clock is null) return;
        _clock = clock;
        _last = clock.Now;
        _pending = clock.ScheduleFrame(_onFrame);
    }

    public void Stop()
    {
        _pending?.Dispose();
        _pending = null;
    }

    private void OnFrame()
    {
        _pending = null;
        var clock = _clock!;
        var now = clock.Now;
        double dt = Math.Clamp((now - _last).TotalSeconds, 0.0, MaxStep);
        _last = now;
        if (_step(dt) && _pending is null) _pending = clock.ScheduleFrame(_onFrame);
    }
}

/// <summary>Zero-allocation closed-form damped spring scalar for smooth velocity-preserving motion.</summary>
internal struct SiteSpringChannel
{
    public double Value;
    public double Velocity;
    public double Target;
    public SpringSpec Spec;
    public double RestDelta;
    public double RestSpeed;
    public bool IsMoving;

    public SiteSpringChannel(double initial, double restDelta = 0.05, double restSpeed = 0.25)
    {
        Value = initial;
        Target = initial;
        Velocity = 0;
        Spec = SiteMotion.Smooth;
        RestDelta = restDelta;
        RestSpeed = restSpeed;
        IsMoving = false;
    }

    public void Jump(double value)
    {
        Value = value;
        Target = value;
        Velocity = 0;
        IsMoving = false;
    }

    public void SpringTo(double target, in SpringSpec spec, bool animate = true)
    {
        if (!animate)
        {
            Jump(target);
            return;
        }
        Target = target;
        Spec = spec;
        IsMoving = Math.Abs(Value - target) > RestDelta || Math.Abs(Velocity) > RestSpeed;
        if (!IsMoving) Jump(target);
    }

    /// <summary>
    /// Advances the spring. Returns true when <see cref="Value"/> changed, including the last step that lands exactly on
    /// <see cref="Target"/>, so callers always present the resting value. <see cref="IsMoving"/> tells whether to go on.
    /// </summary>
    public bool Step(double dt)
    {
        if (!IsMoving || !(dt > 0)) return false;
        var (disp, vel) = SpringSolver.Evaluate(Spec, Value - Target, Velocity, dt);
        Value = Target + disp;
        Velocity = vel;
        if (Math.Abs(disp) <= RestDelta && Math.Abs(Velocity) <= RestSpeed) Jump(Target);
        return true;
    }
}

/// <summary>Zero-allocation eased tween scalar with an optional delay; retargeting starts from the value on screen.</summary>
internal struct SiteTween
{
    private double _from;
    private double _elapsed;
    private double _duration;
    private SiteEase _ease;

    public double Value;
    public double Target;
    public bool IsMoving;

    public SiteTween(double initial)
    {
        Value = initial;
        Target = initial;
    }

    public void Jump(double value)
    {
        Value = value;
        Target = value;
        IsMoving = false;
    }

    public void To(double target, double duration, SiteEase ease, bool animate = true, double delay = 0.0)
    {
        if (!animate || !(duration > 0) || Value == target)
        {
            Jump(target);
            return;
        }
        if (IsMoving && Target == target) return;
        _from = Value;
        _elapsed = -delay;
        _duration = duration;
        _ease = ease;
        Target = target;
        IsMoving = true;
    }

    /// <summary>Advances the tween. Returns true when <see cref="Value"/> changed.</summary>
    public bool Step(double dt)
    {
        if (!IsMoving || !(dt > 0)) return false;
        _elapsed += dt;
        if (_elapsed <= 0) return false;
        if (_elapsed >= _duration)
        {
            Jump(Target);
            return true;
        }
        Value = _from + (Target - _from) * SiteMotion.Ease(_ease, _elapsed / _duration);
        return true;
    }
}

/// <summary>
/// Reports how much of an element is on screen. It reads geometry only on frames that ran layout or scrolled, and costs
/// nothing while the window is idle.
/// </summary>
internal sealed class SiteViewObserver
{
    private readonly Ref<Element> _target;
    private readonly Action<double> _onFraction;
    private readonly Action<UIRoot> _onLayout;
    private UIRoot? _root;

    public SiteViewObserver(Ref<Element> target, Action<double> onFraction)
    {
        _target = target;
        _onFraction = onFraction;
        _onLayout = OnLayout;
    }

    public void Attach(UIRoot? root)
    {
        if (ReferenceEquals(root, _root)) return;
        Detach();
        if (root is null) return;
        _root = root;
        root.LayoutCompleted += _onLayout;
    }

    public void Detach()
    {
        if (_root is not { } root) return;
        root.LayoutCompleted -= _onLayout;
        _root = null;
    }

    private void OnLayout(UIRoot root)
    {
        if (_target.Current is not { IsAttached: true } el) return;
        var box = el.BoundingRect;
        if (!(box.Width > 0f) || !(box.Height > 0f)) return;
        var visible = box.Intersect(el.GetClippingRect());
        double shown = visible.Width > 0f && visible.Height > 0f
            ? visible.Width * (double)visible.Height / (box.Width * (double)box.Height)
            : 0.0;
        _onFraction(shown);
    }
}

/// <summary>
/// Replaces a short line of content: the new one rises in while the old one, taken out of flow, lifts away. Both run on
/// compositor slots, so a message changing next to other motion does not add style or layout work to its frames.
/// </summary>
internal sealed partial class SiteSwap : Component
{
    private readonly Ref<Element> _inRef = new();
    private readonly Ref<Element> _outRef = new();
    private readonly SiteFrameLoop _loop;
    private SiteTween _in = new(1);
    private SiteTween _out;
    private string? _key;
    private Node? _content;
    private Node? _leaving;
    private int _generation;

    public SiteSwap() => _loop = new SiteFrameLoop(Step);

    public string ContentKey { get; set; } = "";
    public Node? Content { get; set; }
    public ArcMotionLevel MotionLevel { get; set; } = ArcMotionLevel.Full;

    protected override void OnUnmount()
    {
        _loop.Stop();
        base.OnUnmount();
    }

    private bool Step(double dt)
    {
        if (!IsMounted) return false;
        if (_in.Step(dt) | _out.Step(dt)) Apply();
        if (_leaving is not null && !_out.IsMoving)
        {
            _leaving = null;
            Invalidate();
        }
        return _in.IsMoving || _out.IsMoving;
    }

    private void Apply()
    {
        float shown = (float)_in.Value, gone = (float)_out.Value;
        _inRef.Current?.SetVisualOverride(new VisualProps { TranslateY = 4f * (1f - shown), Opacity = shown });
        _outRef.Current?.SetVisualOverride(new VisualProps { TranslateY = -4f * (1f - gone), Opacity = gone });
    }

    protected override Node Build()
    {
        if (_key is not null && !string.Equals(_key, ContentKey, StringComparison.Ordinal))
        {
            _generation++;
            bool animate = MotionLevel == ArcMotionLevel.Full;
            _leaving = animate ? _content : null;
            double visible = _in.Value;
            _in.Jump(animate ? 0 : 1);
            _in.To(1, SiteMotion.Standard, SiteEase.Enter, animate);
            _out.Jump(animate ? visible : 0);
            _out.To(0, SiteMotion.Instant, SiteEase.Standard, animate);
        }
        _key = ContentKey;
        _content = Content;

        UseEffect(() =>
        {
            Apply();
            if (_in.IsMoving || _out.IsMoving) _loop.Start(Root?.Clock);
            return null;
        }, _generation);

        var layers = new NodeList { new Div { Key = $"swap-{_generation}", Ref = _inRef, Children = [Content ?? new Fragment()] } };
        if (_leaving is not null)
        {
            var leaving = new Div { Key = $"swap-{_generation - 1}", Ref = _outRef, Class = "pointer-events-none absolute inset-x-0 top-0", Children = [_leaving] };
            leaving.Attributes["aria-hidden"] = "true";
            layers.Add(leaving);
        }
        return new Div { Class = "relative min-w-0", Children = layers };
    }
}

/// <summary>AOT-safe email validator matching Arc's <c>^[^\s@]+@[^\s@]+\.[^\s@]{2,}$</c>.</summary>
internal static partial class SiteEmail
{
    [GeneratedRegex(@"^[^\s@]+@[^\s@]+\.[^\s@]{2,}$", RegexOptions.CultureInvariant)]
    private static partial Regex EmailPattern();

    public static bool IsValid(string? email)
    {
        if (string.IsNullOrWhiteSpace(email)) return false;
        return EmailPattern().IsMatch(email.Trim());
    }
}

/// <summary>Arc's fixed brand gradient palette (<c>--arc-gradient-from</c>, <c>--arc-gradient-to</c>, <c>--arc-gradient-soft</c>).</summary>
internal static class SiteBrandPalette
{
    public static Color GradientFrom(bool isDark) => isDark
        ? Color.FromRgb(84, 70, 108)   // oklch(38% .05 300)
        : Color.FromRgb(221, 214, 240); // oklch(90% .045 300)

    public static Color GradientTo(bool isDark) => isDark
        ? Color.FromRgb(94, 78, 60)    // oklch(40% .045 60)
        : Color.FromRgb(242, 224, 200); // oklch(92% .045 65)

    public static Color SoftFrom(bool isDark) => isDark
        ? Color.FromRgb(32, 29, 40)    // oklch(23.5% .016 300)
        : Color.FromRgb(247, 245, 252); // oklch(97.5% .016 300)

    public static Color SoftTo(bool isDark) => isDark
        ? Color.FromRgb(36, 33, 29)    // oklch(24% .014 65)
        : Color.FromRgb(252, 248, 243); // oklch(98% .016 65)

    public static bool IsDarkTheme(ArcDesignTokens tokens) =>
        (tokens.Background.R * 0.2126f + tokens.Background.G * 0.7152f + tokens.Background.B * 0.0722f) < 0.45f;

    public static Color Mix(Color a, Color b, float t)
    {
        t = Math.Clamp(t, 0f, 1f);
        return Color.FromRgba(
            (byte)MathF.Round((a.R + (b.R - a.R) * t) * 255f),
            (byte)MathF.Round((a.G + (b.G - a.G) * t) * 255f),
            (byte)MathF.Round((a.B + (b.B - a.B) * t) * 255f),
            (byte)MathF.Round((a.A + (b.A - a.A) * t) * 255f));
    }

    public static string ToCssRgb(Color c) =>
        string.Create(CultureInfo.InvariantCulture,
            $"rgb({(int)MathF.Round(c.R * 255f)}, {(int)MathF.Round(c.G * 255f)}, {(int)MathF.Round(c.B * 255f)})");
}

/// <summary>
/// Shared vector brand marks, procedural portraits, story thumbnails, and architectural artwork
/// rendered on zero-allocation <see cref="DrawingSurface"/>s (zero external image files, 100% AOT safe).
/// </summary>
internal static class SiteArtwork
{
    /// <summary>Arc's signature three-stroke arch mark (viewBox 0 0 64 64, strokeWidth 5.5).</summary>
    public static readonly SvgDocument ArcMarkSvg = SvgDocument.Parse(
        """<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 64 64" fill="none" stroke="currentColor" stroke-width="5.5" stroke-linecap="round" stroke-linejoin="round"><path d="M9 48V29C9 15 19 7 32 7s23 8 23 22v19"/><path d="M20 48V31c0-8 5-13 12-13s12 5 12 13v17"/><path d="M32 38v10"/></svg>""");

    /// <summary>Northwind 4-point concave editorial star SVG (viewBox 0 0 24 24).</summary>
    public static readonly SvgDocument EditorialStarSvg = SvgDocument.Parse(
        """<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 24 24" fill="currentColor"><path d="M12 1C12.7 7.6 16.4 11.3 23 12C16.4 12.7 12.7 16.4 12 23C11.3 16.4 7.6 12.7 1 12C7.6 11.3 11.3 7.6 12 1Z"/></svg>""");

    public static readonly SvgDocument ArrowUpRightSvg = SvgDocument.Parse(
        """<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round"><path d="M7 7h10v10"/><path d="M7 17 17 7"/></svg>""");

    public static readonly SvgDocument ArrowUpSvg = SvgDocument.Parse(
        """<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round"><path d="m5 12 7-7 7 7"/><path d="M12 19V5"/></svg>""");

    public static readonly SvgDocument BoxesSvg = SvgDocument.Parse(
        """<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.75" stroke-linecap="round" stroke-linejoin="round"><path d="M2.97 12.92A2 2 0 0 0 2 14.63v3.24a2 2 0 0 0 .97 1.71l3 1.8a2 2 0 0 0 2.06 0L12 19v-5.5l-5-3-4.03 2.42Z"/><path d="m7 16.5-4.74-2.85"/><path d="m7 16.5 5-3"/><path d="M7 16.5v5.17"/><path d="M12 13.5V19l3.97 2.38a2 2 0 0 0 2.06 0l3-1.8a2 2 0 0 0 .97-1.71v-3.24a2 2 0 0 0-.97-1.71L17 10.5l-5 3Z"/><path d="m17 16.5-5-3"/><path d="m17 16.5 4.74-2.85"/><path d="M17 16.5v5.17"/><path d="M7.97 4.42A2 2 0 0 0 7 6.13v4.37l5 3 5-3V6.13a2 2 0 0 0-.97-1.71l-3-1.8a2 2 0 0 0-2.06 0l-3 1.8Z"/><path d="M12 8 7.26 5.15"/><path d="m12 8 4.74-2.85"/><path d="M12 13.5V8"/></svg>""");

    public static readonly SvgDocument PanelsTopLeftSvg = SvgDocument.Parse(
        """<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.75" stroke-linecap="round" stroke-linejoin="round"><rect width="18" height="18" x="3" y="3" rx="2"/><path d="M3 9h18"/><path d="M9 21V9"/></svg>""");

    public static readonly SvgDocument RouteSvg = SvgDocument.Parse(
        """<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.75" stroke-linecap="round" stroke-linejoin="round"><circle cx="6" cy="19" r="3"/><path d="M9 19h8.5a3.5 3.5 0 0 0 0-7h-11a3.5 3.5 0 0 1 0-7H15"/><circle cx="18" cy="5" r="3"/></svg>""");

    public static readonly SvgDocument HistorySvg = SvgDocument.Parse(
        """<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.75" stroke-linecap="round" stroke-linejoin="round"><path d="M3 12a9 9 0 1 0 9-9 9.75 9.75 0 0 0-6.74 2.74L3 8"/><path d="M3 3v5h5"/><path d="M12 7v5l4 2"/></svg>""");

    public static readonly SvgDocument MessagesSquareSvg = SvgDocument.Parse(
        """<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.75" stroke-linecap="round" stroke-linejoin="round"><path d="M14 9a2 2 0 0 1-2 2H6l-4 4V4a2 2 0 0 1 2-2h8a2 2 0 0 1 2 2z"/><path d="M18 9h2a2 2 0 0 1 2 2v11l-4-4h-6a2 2 0 0 1-2-2v-1"/></svg>""");

    /// <summary>Portrait descriptors matching Arc's CTA &amp; Newsletter generated faces.</summary>
    public readonly record struct PortraitSpec(Color GroundTop, Color GroundBottom, Color Shirt, Color Skin, Color Hair, int HairStyle);

    public static readonly PortraitSpec[] Portraits =
    [
        new(Color.FromRgb(186, 212, 198), Color.FromRgb(140, 174, 156), Color.FromRgb(64, 114, 92), Color.FromRgb(196, 144, 112), Color.FromRgb(40, 28, 24), 0),
        new(Color.FromRgb(186, 202, 228), Color.FromRgb(138, 158, 196), Color.FromRgb(68, 92, 138), Color.FromRgb(232, 200, 176), Color.FromRgb(190, 160, 110), 1),
        new(Color.FromRgb(226, 200, 186), Color.FromRgb(188, 152, 134), Color.FromRgb(132, 76, 62), Color.FromRgb(214, 168, 136), Color.FromRgb(24, 22, 26), 2),
        new(Color.FromRgb(218, 212, 184), Color.FromRgb(176, 168, 134), Color.FromRgb(92, 86, 108), Color.FromRgb(120, 80, 60), Color.FromRgb(20, 18, 16), 1),
        new(Color.FromRgb(228, 196, 208), Color.FromRgb(190, 148, 164), Color.FromRgb(140, 74, 96), Color.FromRgb(236, 206, 184), Color.FromRgb(140, 70, 44), 0),
        new(Color.FromRgb(184, 212, 216), Color.FromRgb(138, 172, 178), Color.FromRgb(54, 106, 114), Color.FromRgb(150, 104, 78), Color.FromRgb(30, 24, 22), 1),
        new(Color.FromRgb(224, 214, 184), Color.FromRgb(186, 172, 132), Color.FromRgb(134, 104, 52), Color.FromRgb(180, 126, 96), Color.FromRgb(34, 24, 20), 2),
        new(Color.FromRgb(204, 198, 228), Color.FromRgb(158, 150, 192), Color.FromRgb(74, 78, 132), Color.FromRgb(226, 190, 160), Color.FromRgb(22, 20, 24), 1),
    ];

    public static void PaintPortrait(DrawingContext dc, Rect bounds, int index)
    {
        var p = Portraits[((index % Portraits.Length) + Portraits.Length) % Portraits.Length];
        float s = MathF.Min(bounds.Width, bounds.Height);
        float cx = bounds.Left + bounds.Width * 0.5f;
        float cy = bounds.Top + bounds.Height * 0.5f;
        float r = s * 0.5f;

        dc.Save();
        dc.ClipRoundRect(new RoundRect(bounds, r));

        // Ground
        dc.FillRect(bounds, p.GroundTop);
        dc.FillRect(new Rect(bounds.Left, cy, bounds.Width, bounds.Height * 0.5f), ArcColor.WithOpacity(p.GroundBottom, 0.55));

        // Shoulders
        dc.FillCircle(new Point(cx, bounds.Top + s * 0.96f), s * 0.42f, p.Shirt);

        // Back hair for fuller styles
        if (p.HairStyle == 2)
            dc.FillCircle(new Point(cx, bounds.Top + s * 0.42f), s * 0.25f, p.Hair);

        // Neck & head
        dc.FillRoundRect(new RoundRect(new Rect(cx - s * 0.08f, bounds.Top + s * 0.52f, s * 0.16f, s * 0.18f), s * 0.05f), p.Skin);
        dc.FillCircle(new Point(cx, bounds.Top + s * 0.40f), s * 0.19f, p.Skin);

        // Hair cap
        dc.FillCircle(new Point(cx, bounds.Top + s * 0.34f), s * 0.195f, p.Hair);
        dc.FillCircle(new Point(cx, bounds.Top + s * 0.42f), s * 0.175f, p.Skin);

        if (p.HairStyle == 0)
        {
            dc.FillRoundRect(new RoundRect(new Rect(cx - s * 0.22f, bounds.Top + s * 0.35f, s * 0.08f, s * 0.32f), s * 0.04f), p.Hair);
            dc.FillRoundRect(new RoundRect(new Rect(cx + s * 0.14f, bounds.Top + s * 0.35f, s * 0.08f, s * 0.32f), s * 0.04f), p.Hair);
        }

        dc.Restore();
    }

    private static readonly Action<DrawingSurfacePaintContext>[] s_portraitPainters = CreatePortraitPainters();

    private static Action<DrawingSurfacePaintContext>[] CreatePortraitPainters()
    {
        var painters = new Action<DrawingSurfacePaintContext>[Portraits.Length];
        for (int i = 0; i < painters.Length; i++)
        {
            int index = i;
            painters[i] = ctx => PaintPortrait(ctx.DrawingContext, ctx.ContentBox, index);
        }
        return painters;
    }

    /// <summary>
    /// Creates an overlapping stack of circular avatars. <paramref name="diameter"/> includes the 2px ring, as in Arc.
    /// Rebuilding reuses one painter per portrait, so the avatars are not drawn again.
    /// </summary>
    public static Node BuildFaceStack(int startIndex, int count, int diameter = 26, int overlap = 6, string ringClass = "border-surface", Ref<Element>[]? refs = null)
    {
        var items = new NodeList(count);
        for (int i = 0; i < count; i++)
        {
            var avatar = new Div
            {
                Class = $"shrink-0 overflow-hidden rounded-full border-2 {ringClass}",
                Style = $"width: {diameter}px; height: {diameter}px;{(i > 0 ? $" margin-left: -{overlap}px;" : "")}",
                Children = [new DrawingSurface(s_portraitPainters[(startIndex + i) % s_portraitPainters.Length]) { Class = "block h-full w-full" }],
            };
            if (refs is not null) avatar.Ref = refs[i];
            items.Add(avatar);
        }
        return new Div { Class = "inline-flex items-center shrink-0", Children = items };
    }

    private static readonly Stroke s_facadeBandStroke = new(1.1f);
    private static readonly Stroke s_facadeJointStroke = new(0.75f);
    private static readonly Stroke s_archStroke = new(3.4f, StrokeCap.Round, StrokeJoin.Round);
    private static readonly GradientStop[] s_archFadeStops =
    [
        new(0.00f, Color.Black),
        new(0.18f, Color.Black),
        new(0.96f, Color.FromRgba(0, 0, 0, 0)),
        new(1.00f, Color.FromRgba(0, 0, 0, 0)),
    ];
    private static readonly VectorPath s_outerArchPath = BuildArchPath(9f, 48f, 29f, 15f, 19f, 7f);
    private static readonly VectorPath s_innerArchPath = BuildArchPath(20f, 48f, 31f, 23f, 25f, 18f);

    // Each arch carries the whole gradient across its own width, like the SVG's objectBoundingBox gradient
    private static readonly Paint[] s_archPaintsLight = CreateArchPaints(false);
    private static readonly Paint[] s_archPaintsDark = CreateArchPaints(true);

    private static Paint[] CreateArchPaints(bool dark)
    {
        GradientStop[] stops = [new(0f, SiteBrandPalette.GradientFrom(dark)), new(1f, SiteBrandPalette.GradientTo(dark))];
        return
        [
            new Paint(new LinearGradientBrush(new Point(9f, 0f), new Point(55f, 0f), stops)),
            new Paint(new LinearGradientBrush(new Point(20f, 0f), new Point(44f, 0f), stops)),
        ];
    }

    private static float s_cachedFacadeL = -1f, s_cachedFacadeT = -1f, s_cachedFacadeW = -1f, s_cachedFacadeH = -1f;
    private static VectorPath[]? s_cachedFacadeBands;
    private static float s_cachedMaskTop = float.NaN, s_cachedMaskBottom = float.NaN;
    private static Paint s_cachedArchMaskPaint;

    /// <summary>One arch of the mark, symmetric around x = 32: two legs joined by two cubic curves.</summary>
    private static VectorPath BuildArchPath(float left, float bottom, float spring, float control, float shoulder, float top)
    {
        var pb = new PathBuilder();
        pb.MoveTo(new Point(left, bottom));
        pb.LineTo(new Point(left, spring));
        pb.CubicTo(new Point(left, control), new Point(shoulder, top), new Point(32f, top));
        pb.CubicTo(new Point(64f - shoulder, top), new Point(64f - left, control), new Point(64f - left, spring));
        pb.LineTo(new Point(64f - left, bottom));
        return pb.ToPath();
    }

    /// <summary>Paints Arc's curved tiled architectural facade (16:10) for the SiteHeader feature card.</summary>
    public static void PaintFacade(DrawingContext dc, Rect bounds)
    {
        float w = bounds.Width;
        float h = bounds.Height;
        if (w <= 1f || h <= 1f) return;

        dc.FillRect(bounds, Color.FromRgb(226, 228, 232));
        dc.FillRect(new Rect(bounds.Left, bounds.Top + h * 0.45f, w, h * 0.55f), Color.FromRgba(182, 186, 194, 140));

        // 5 sculpted curved balcony bands (cached per bounds for 0-alloc repaints)
        if (s_cachedFacadeBands is null
            || MathF.Abs(s_cachedFacadeL - bounds.Left) > 0.25f
            || MathF.Abs(s_cachedFacadeT - bounds.Top) > 0.25f
            || MathF.Abs(s_cachedFacadeW - w) > 0.25f
            || MathF.Abs(s_cachedFacadeH - h) > 0.25f)
        {
            var bands = new VectorPath[5];
            var pb = new PathBuilder();
            for (int band = 0; band < 5; band++)
            {
                float top = bounds.Top + h * (0.08f + band * 0.185f);
                float bandH = h * 0.095f;
                pb.Clear();
                pb.MoveTo(new Point(bounds.Left - 8f, top + bandH * 0.7f));
                pb.CubicTo(
                    new Point(bounds.Left + w * 0.25f, top - bandH * 0.8f),
                    new Point(bounds.Left + w * 0.50f, top + bandH * 1.9f),
                    new Point(bounds.Left + w * 0.76f, top + bandH * 0.3f));
                pb.LineTo(new Point(bounds.Right + 8f, top + bandH * 0.1f));
                pb.LineTo(new Point(bounds.Right + 8f, top + bandH * 1.0f));
                pb.LineTo(new Point(bounds.Left + w * 0.76f, top + bandH * 1.25f));
                pb.CubicTo(
                    new Point(bounds.Left + w * 0.50f, top + bandH * 2.85f),
                    new Point(bounds.Left + w * 0.25f, top + bandH * 0.15f),
                    new Point(bounds.Left - 8f, top + bandH * 1.6f));
                pb.Close();
                bands[band] = pb.ToPath();
            }
            s_cachedFacadeBands = bands;
            s_cachedFacadeL = bounds.Left;
            s_cachedFacadeT = bounds.Top;
            s_cachedFacadeW = w;
            s_cachedFacadeH = h;
        }

        var shadowCol = Color.FromRgba(90, 86, 80, 65);
        for (int band = 0; band < s_cachedFacadeBands.Length; band++)
        {
            var path = s_cachedFacadeBands[band];
            dc.FillPath(path, band % 2 == 0 ? Color.FromRgb(250, 248, 245) : Color.FromRgb(242, 239, 234));
            dc.StrokePath(path, shadowCol, s_facadeBandStroke);
        }

        // Subtle tile grid joints
        var jointColor = Color.FromRgba(70, 72, 80, 28);
        float stepX = MathF.Max(14f, w / 10f);
        float stepY = MathF.Max(14f, h / 6f);
        for (float x = bounds.Left + stepX; x < bounds.Right; x += stepX)
            dc.DrawLine(new Point(x, bounds.Top), new Point(x, bounds.Bottom), jointColor, s_facadeJointStroke);
        for (float y = bounds.Top + stepY; y < bounds.Bottom; y += stepY)
            dc.DrawLine(new Point(bounds.Left, y), new Point(bounds.Right, y), jointColor, s_facadeJointStroke);
    }

    private static readonly ConcurrentDictionary<string, Action<DrawingSurfacePaintContext>> s_storyPainters = new(StringComparer.Ordinal);

    /// <summary>One shared painter per thumbnail, so rebuilding an issue card does not draw its thumbnails again.</summary>
    public static Action<DrawingSurfacePaintContext> StoryPainter(string kind) =>
        s_storyPainters.GetOrAdd(kind, static key => ctx => PaintStoryTile(ctx.DrawingContext, ctx.ContentBox, key));

    /// <summary>Paints a 44×44 procedural editorial thumbnail for a <see cref="NewsletterSignup"/> story.</summary>
    public static void PaintStoryTile(DrawingContext dc, Rect bounds, string kind)
    {
        float w = bounds.Width;
        float h = bounds.Height;
        if (w <= 1f || h <= 1f) return;

        (Color sky, Color lower, Color ink, Color pale) = kind switch
        {
            "reading-chair" => (Color.FromRgb(176, 206, 188), Color.FromRgb(126, 162, 140), Color.FromRgb(42, 62, 52), Color.FromRgb(242, 246, 243)),
            "stacked-bowls" => (Color.FromRgb(220, 198, 178), Color.FromRgb(174, 146, 122), Color.FromRgb(64, 50, 42), Color.FromRgb(246, 242, 236)),
            "concert-hall" => (Color.FromRgb(178, 202, 228), Color.FromRgb(126, 156, 194), Color.FromRgb(40, 56, 78), Color.FromRgb(242, 246, 250)),
            "sunroom" => (Color.FromRgb(226, 214, 178), Color.FromRgb(186, 168, 124), Color.FromRgb(74, 62, 42), Color.FromRgb(248, 245, 236)),
            "ceramic-lamp" => (Color.FromRgb(228, 206, 184), Color.FromRgb(186, 156, 132), Color.FromRgb(72, 54, 44), Color.FromRgb(248, 244, 238)),
            "lisbon-tram" => (Color.FromRgb(224, 214, 180), Color.FromRgb(184, 170, 130), Color.FromRgb(66, 58, 40), Color.FromRgb(234, 194, 68)),
            "mountain-ridges" => (Color.FromRgb(228, 192, 180), Color.FromRgb(178, 134, 124), Color.FromRgb(64, 44, 48), Color.FromRgb(142, 126, 148)),
            "table-lamp" => (Color.FromRgb(204, 194, 224), Color.FromRgb(154, 142, 184), Color.FromRgb(56, 48, 76), Color.FromRgb(245, 242, 250)),
            "curved-facade" => (Color.FromRgb(190, 210, 222), Color.FromRgb(142, 168, 186), Color.FromRgb(50, 66, 78), Color.FromRgb(246, 248, 250)),
            "glass-carafe" => (Color.FromRgb(186, 214, 214), Color.FromRgb(138, 174, 176), Color.FromRgb(44, 68, 70), Color.FromRgb(240, 248, 248)),
            "home-office" => (Color.FromRgb(178, 206, 192), Color.FromRgb(128, 164, 146), Color.FromRgb(44, 64, 54), Color.FromRgb(240, 244, 242)),
            _ => (Color.FromRgb(226, 198, 182), Color.FromRgb(182, 146, 128), Color.FromRgb(74, 48, 42), Color.FromRgb(246, 240, 236)),
        };

        dc.FillRect(bounds, sky);
        dc.FillRect(new Rect(bounds.Left, bounds.Top + h * 0.52f, w, h * 0.48f), lower);

        float cx = bounds.Left + w * 0.5f;
        float cy = bounds.Top + h * 0.5f;
        switch (kind)
        {
            case "reading-chair":
                dc.FillRoundRect(new RoundRect(new Rect(cx - w * 0.23f, cy - h * 0.16f, w * 0.46f, h * 0.34f), 4f), ink);
                dc.FillRoundRect(new RoundRect(new Rect(cx - w * 0.30f, cy + h * 0.02f, w * 0.60f, h * 0.26f), 4f), ink);
                break;
            case "stacked-bowls":
                dc.FillRoundRect(new RoundRect(new Rect(cx - w * 0.30f, cy + h * 0.02f, w * 0.60f, h * 0.28f), 8f), pale);
                dc.FillRoundRect(new RoundRect(new Rect(cx - w * 0.22f, cy - h * 0.16f, w * 0.44f, h * 0.22f), 7f), ink);
                break;
            case "concert-hall":
                for (int i = 0; i < 4; i++)
                    dc.FillCircle(new Point(bounds.Left + w * (0.20f + i * 0.20f), bounds.Bottom - h * 0.16f), w * 0.22f, i % 2 == 0 ? pale : ink);
                break;
            case "sunroom":
                dc.FillRoundRect(new RoundRect(new Rect(bounds.Left + w * 0.16f, bounds.Top + h * 0.16f, w * 0.27f, h * 0.45f), 6f), pale);
                dc.FillRoundRect(new RoundRect(new Rect(bounds.Left + w * 0.57f, bounds.Top + h * 0.16f, w * 0.27f, h * 0.45f), 6f), pale);
                dc.FillRoundRect(new RoundRect(new Rect(cx - w * 0.24f, bounds.Bottom - h * 0.26f, w * 0.48f, h * 0.14f), 5f), ink);
                break;
            case "ceramic-lamp":
            case "table-lamp":
                dc.FillRect(new Rect(cx - w * 0.04f, cy - h * 0.04f, w * 0.08f, h * 0.36f), ink);
                dc.FillRoundRect(new RoundRect(new Rect(cx - w * 0.24f, bounds.Top + h * 0.20f, w * 0.48f, h * 0.28f), 5f), pale);
                break;
            case "lisbon-tram":
                dc.FillRoundRect(new RoundRect(new Rect(bounds.Left + w * 0.14f, bounds.Top + h * 0.34f, w * 0.72f, h * 0.36f), 4f), pale);
                dc.FillCircle(new Point(bounds.Left + w * 0.30f, bounds.Bottom - h * 0.24f), w * 0.07f, ink);
                dc.FillCircle(new Point(bounds.Left + w * 0.70f, bounds.Bottom - h * 0.24f), w * 0.07f, ink);
                break;
            case "mountain-ridges":
                dc.FillCircle(new Point(bounds.Left + w * 0.32f, bounds.Bottom), w * 0.44f, pale);
                dc.FillCircle(new Point(bounds.Left + w * 0.72f, bounds.Bottom + h * 0.06f), w * 0.46f, ink);
                break;
            case "curved-facade":
                for (int i = 0; i < 3; i++)
                    dc.FillRoundRect(new RoundRect(new Rect(bounds.Left + w * (0.08f + i * 0.30f), bounds.Top + h * 0.34f, w * 0.24f, h * 0.56f), 6f), pale);
                break;
            case "glass-carafe":
                dc.FillRoundRect(new RoundRect(new Rect(cx - w * 0.14f, bounds.Top + h * 0.28f, w * 0.28f, h * 0.50f), 6f), pale);
                dc.FillRect(new Rect(cx - w * 0.07f, bounds.Top + h * 0.14f, w * 0.14f, h * 0.16f), ink);
                break;
            case "home-office":
                dc.FillRect(new Rect(bounds.Left + w * 0.12f, cy + h * 0.04f, w * 0.76f, h * 0.08f), ink);
                dc.FillRect(new Rect(bounds.Left + w * 0.18f, cy + h * 0.12f, w * 0.06f, h * 0.26f), ink);
                dc.FillRect(new Rect(bounds.Right - w * 0.24f, cy + h * 0.12f, w * 0.06f, h * 0.26f), ink);
                dc.FillRoundRect(new RoundRect(new Rect(cx - w * 0.15f, bounds.Top + h * 0.24f, w * 0.30f, h * 0.24f), 3f), pale);
                break;
            default:
                dc.FillCircle(new Point(cx - w * 0.05f, cy + h * 0.04f), w * 0.28f, pale);
                dc.FillCircle(new Point(cx - w * 0.05f, cy + h * 0.04f), w * 0.12f, Color.FromRgb(216, 128, 88));
                dc.FillRoundRect(new RoundRect(new Rect(bounds.Right - w * 0.24f, bounds.Top + h * 0.30f, w * 0.12f, h * 0.42f), 4f), ink);
                break;
        }
    }

    /// <summary>Painter for the closing arch: the top of the mark, cropped to a 64 by 30 view and fading toward its bottom edge.</summary>
    public static Action<DrawingSurfacePaintContext> FooterArchPainter(bool dark) => dark ? s_paintArchDark : s_paintArchLight;

    private static readonly Action<DrawingSurfacePaintContext> s_paintArchLight = static ctx => PaintFooterArch(ctx.DrawingContext, ctx.ContentBox, s_archPaintsLight);
    private static readonly Action<DrawingSurfacePaintContext> s_paintArchDark = static ctx => PaintFooterArch(ctx.DrawingContext, ctx.ContentBox, s_archPaintsDark);

    private static void PaintFooterArch(DrawingContext dc, Rect bounds, Paint[] paints)
    {
        if (bounds.Width <= 2f || bounds.Height <= 2f) return;
        if (s_cachedMaskTop != bounds.Top || s_cachedMaskBottom != bounds.Bottom)
        {
            s_cachedMaskTop = bounds.Top;
            s_cachedMaskBottom = bounds.Bottom;
            s_cachedArchMaskPaint = new Paint(new LinearGradientBrush(new Point(0f, bounds.Top), new Point(0f, bounds.Bottom), s_archFadeStops));
        }

        float scale = bounds.Width / 64f;
        dc.Save();
        dc.ClipRect(bounds);
        dc.PushLayer(new LayerOptions(1f, BlendMode.SrcOver, bounds));
        dc.Save();
        dc.Translate(bounds.Left, bounds.Top - 3.5f * scale);
        dc.Transform(System.Numerics.Matrix3x2.CreateScale(scale));
        dc.StrokePath(s_outerArchPath, paints[0], s_archStroke);
        dc.StrokePath(s_innerArchPath, paints[1], s_archStroke);
        dc.Restore();
        dc.PushLayer(new LayerOptions(1f, BlendMode.DstIn, bounds));
        dc.FillRect(bounds, s_cachedArchMaskPaint);
        dc.PopLayer();
        dc.PopLayer();
        dc.Restore();
    }
}
