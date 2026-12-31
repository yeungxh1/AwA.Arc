using System;
using AwAUI.Controls.Primitives;
using AwAUI.UI;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// A dynamic stop in the keyboard navigation order. The focus manager reads Element.TabIndex,
/// so updating a string attribute on the retained element isn't enough.
/// Render just this control when its Tab position changes.
/// </summary>
internal sealed class AiTabStop
{
    private static readonly RovingFocusOptions s_loop = new() { Loop = true };

    public static int Move(KeyEvent e, int current, int count)
    {
        int target = RovingFocus.HandleKeyDown(e.Key, e.Modifiers, current, count, null, s_loop);
        if (target < 0) return -1;
        e.PreventDefault();
        e.StopPropagation();
        return target;
    }

    private readonly Ref<Element> _element = new();
    private State<bool>? _enabled;

    public Element? Current => _element.Current;

    public void SetTabStop(bool enabled)
    {
        if (_enabled is not null) _enabled.Value = enabled;
    }

    public Node Render(string key, bool enabled, Func<bool, ElementNode> content)
    {
        _enabled = new(enabled);
        return new AiTabStopView { Key = key, ElementRef = _element, Enabled = _enabled, Content = content };
    }
}

internal sealed partial class AiTabStopView : Component
{
    public required Ref<Element> ElementRef { get; set; }
    public required State<bool> Enabled { get; set; }
    public required Func<bool, ElementNode> Content { get; set; }

    protected override bool PropsEqual(Component other)
        => other is AiTabStopView view && Enabled == view.Enabled && ElementRef == view.ElementRef && Content == view.Content;

    protected override void AdoptProps(Component other)
    {
        var view = (AiTabStopView)other;
        ElementRef = view.ElementRef;
        Enabled = view.Enabled;
        Content = view.Content;
    }

    protected override Node Build()
    {
        bool enabled = Enabled.Value;
        var element = Content(enabled);
        element.Ref = ElementRef;
        element.TabIndex = enabled ? 0 : -1;
        return element;
    }
}
