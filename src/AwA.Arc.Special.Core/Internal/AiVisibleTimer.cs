using System;
using AwAUI;
using AwAUI.UI;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// A simulation delay measured in visible time. Geometry includes ancestor clips,
/// scroll offsets and the window viewport. Hidden previews subscribe to layout
/// instead of polling or replaying missed animation frames when they reappear.
/// </summary>
internal sealed class AiVisibleTimer : IDisposable
{
    private readonly UIRoot _root;
    private readonly Ref<Element> _anchor;
    private readonly float _minimum;
    private readonly Action _callback;
    private IDisposable? _pending;
    private TimeSpan _remaining;
    private TimeSpan _started;
    private bool _disposed;

    private AiVisibleTimer(UIRoot root, Ref<Element> anchor, TimeSpan delay, Action callback, float minimum)
    {
        _root = root;
        _anchor = anchor;
        _remaining = delay;
        _callback = callback;
        _minimum = minimum;
        root.LayoutCompleted += OnLayout;
        if (IsVisible(anchor.Current, minimum)) Start();
    }

    internal static AiVisibleTimer? Schedule(UIRoot? root, Ref<Element> anchor, TimeSpan delay, Action callback, float minimum = 0)
        => root?.Clock is null ? null : new AiVisibleTimer(root, anchor, delay, callback, minimum);

    /// <summary>
    /// Call at the beginning of a frame, before measuring elapsed time. The
    /// visible path allocates nothing. Dispose the returned wait as a frame timer.
    /// </summary>
    internal static bool WaitIfHidden(Ref<Element> anchor, Action resume, out IDisposable? wait, float minimum = 0)
    {
        wait = null;
        if (anchor.Current is not { Root: { Clock: not null } root } element || IsVisible(element, minimum))
            return false;

        wait = new AiVisibleTimer(root, anchor, TimeSpan.Zero, resume, minimum);
        return true;
    }

    internal static bool IsVisible(Element? element, float minimum = 0)
    {
        if (element?.Root is not { } root) return false;
        if (root.ViewportSize is not { Width: > 0, Height: > 0 }) return true;
        var box = element.GetBoundingClientRect();
        if (box.Width <= 0 || box.Height <= 0) return false;
        var visible = box.Intersect(element.GetClippingRect());
        return visible.Width > 0 && visible.Height > 0
            && (minimum <= 0 || visible.Width * visible.Height >= minimum * box.Width * box.Height);
    }

    internal TimeSpan Remaining
    {
        get
        {
            var elapsed = _pending is not null && _root.Clock is { } clock ? clock.Now - _started : TimeSpan.Zero;
            return elapsed < _remaining ? _remaining - elapsed : TimeSpan.Zero;
        }
    }

    private void OnLayout(UIRoot root)
    {
        if (_disposed || root.Clock is not { } clock) return;
        if (IsVisible(_anchor.Current, _minimum))
        {
            if (_pending is null) Start();
        }
        else if (_pending is not null)
        {
            _pending.Dispose();
            _pending = null;
            _remaining -= clock.Now - _started;
            if (_remaining < TimeSpan.Zero) _remaining = TimeSpan.Zero;
        }
    }

    private void Start()
    {
        if (_root.Clock is not { } clock) return;
        _started = clock.Now;
        _pending = clock.Schedule(_remaining, Fire);
    }

    private void Fire()
    {
        if (_disposed) return;
        _pending = null;
        _remaining = TimeSpan.Zero;
        if (!IsVisible(_anchor.Current, _minimum)) return;
        Dispose();
        _callback();
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        _root.LayoutCompleted -= OnLayout;
        _pending?.Dispose();
        _pending = null;
    }
}
