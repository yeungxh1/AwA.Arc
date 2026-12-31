using System;
using System.Diagnostics.CodeAnalysis;
using AwAUI;
using AwAUI.UI;

namespace AwA.Arc;

/// <summary>
/// Let an offscreen showcase wait for a scroll or layout change without
/// keeping a timer alive. Only autonomous demo clocks may opt in.
/// </summary>
internal sealed class DemoViewport(Ref<Element> element, Action resume)
{
    private const string SwitchName = "AwA.Arc.PauseOffscreenDemos";
    private UIRoot? _listening;

    [FeatureSwitchDefinition(SwitchName)]
    internal static bool Enabled => AppContext.TryGetSwitch(SwitchName, out bool enabled) && enabled;

    internal static bool IsOffscreen(UIRoot root, Element? view)
    {
        if (view is not { IsAttached: true }) return false;

        // Most animation ticks are visible. Skip ancestor walks in that case.
        // A transform may bring an offscreen layout box into view, so confirm
        // the projected bounds before stopping its clock. Nested clipping alone
        // is not a reason to suspend an example inside the viewport.
        var size = root.ViewportSize;
        var viewport = new Rect(0, 0, size.Width, size.Height);
        return !viewport.IsEmpty && IsOutside(view.BoundingRect, viewport) &&
            IsOutside(view.GetBoundingClientRect(), viewport);
    }

    // Wait for a real layout before suspending. Keep partially visible content animating.
    internal static bool IsOutside(Rect box, Rect clip) =>
        box.IsFinite && !box.IsEmpty && clip.IsFinite &&
        (clip.IsEmpty || box.Bottom <= clip.Top || box.Top >= clip.Bottom ||
         box.Right <= clip.Left || box.Left >= clip.Right);

    internal bool WaitIfHidden(UIRoot? root)
    {
        if (root is null || !IsOffscreen(root, element.Current))
        {
            if (_listening is not null) Cancel();
            return false;
        }
        if (!ReferenceEquals(root, _listening))
        {
            Cancel();
            _listening = root;
            root.LayoutCompleted += CheckVisibility;
        }
        return true;
    }

    internal void Cancel()
    {
        if (_listening is not { } root) return;
        _listening = null;
        root.LayoutCompleted -= CheckVisibility;
    }

    private void CheckVisibility(UIRoot root)
    {
        if (!ReferenceEquals(root, _listening) || IsOffscreen(root, element.Current)) return;
        Cancel();
        // The original scheduler takes a fresh timestamp, so time spent hidden
        // does not advance the script or cause a burst of catch-up frames.
        resume();
    }
}
