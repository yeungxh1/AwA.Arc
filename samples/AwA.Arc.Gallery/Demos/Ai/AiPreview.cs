using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using AwA.Arc.Gallery.Catalog;
using AwAUI;
using AwAUI.Svg;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UISvg = AwAUI.UI.Svg;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Gallery.Demos.Components;

/// <summary>Shared controls for the interactive examples in the AI gallery.</summary>
internal static partial class AiPreview
{
    // Capture literal model initializers at compile time so that the copy button includes the
    // same records used by the live example, without serializing data or relying on reflection.
    internal readonly record struct Example<T>(T Value, string Code);

    internal static Example<T> Capture<T>(T value, [CallerArgumentExpression(nameof(value))] string code = "") =>
        new(value, code);

    internal static string Quote(string value) =>
        "\"" + value.Replace("\\", "\\\\", StringComparison.Ordinal)
            .Replace("\"", "\\\"", StringComparison.Ordinal)
            .Replace("\r", "\\r", StringComparison.Ordinal)
            .Replace("\n", "\\n", StringComparison.Ordinal) + "\"";

    // Rich samples with model collections and callbacks share one initializer in both code tabs.
    internal static ComponentPlaygroundSpec CSharpPlayground(
        string componentTag,
        IReadOnlyList<PlaygroundKnob> knobs,
        Func<IReadOnlyDictionary<string, object>, ToastStore, Node> preview,
        Func<IReadOnlyDictionary<string, object>, string> buildCode) =>
        new(componentTag, knobs, preview,
            values => Shell.GalleryDemoView.BuildFallbackAwaui(buildCode(values), isAi: true),
            buildCode);

    internal static void OpenSource(AwAUI.Platform.PlatformServices platform, string url)
    {
        if (Uri.TryCreate(url, UriKind.Absolute, out var uri) && uri.Scheme == Uri.UriSchemeHttps
            && platform.Launcher is { IsSupported: true } launcher && launcher.CanLaunchUri(uri))
        {
            _ = launcher.LaunchUriAsync(uri);
        }
    }

    internal static Node WidthProbe(Action<float> update) => new DrawingSurface
    {
        Class = "pointer-events-none absolute left-0 top-0 h-px w-full",
        OnContentBoxChanged = (box, _) =>
        {
            if (box.Width > 0) update(box.Width);
        },
    };

    internal static Node Tabs(IReadOnlyList<string> items, int selected, Action<int> select, string label = "Example", bool touch = false)
    {
        var options = new SegmentedOption[items.Count];
        for (int i = 0; i < items.Count; i++) options[i] = new(items[i], items[i]);
        var track = new Div
        {
            Class = "flex min-w-0 max-w-full shrink overflow-x-auto rounded-[14px]",
            Style = "--arc-radius-control:14px;--arc-control-sm:32px",
            Children =
            [
                new SegmentedControl
                {
                    Class = "shrink-0 rounded-[14px]",
                    Options = options,
                    UseRovingFocus = true,
                    Value = items[selected],
                    ValueChanged = value =>
                    {
                        for (int i = 0; i < items.Count; i++)
                        {
                            if (items[i] != value) continue;
                            select(i);
                            break;
                        }
                    },
                    Rest = new AttributeDictionary { ["aria-label"] = label },
                },
            ],
        };
        track.Attributes["data-slot"] = "ai-preview-tabs";
        if (touch) track.Attributes["data-touch"] = "true";
        return track;
    }

    internal static Node Toggle(string label, bool enabled, Action<bool> change, bool legacy = false)
    {
        var group = new Div
        {
            Class = legacy ? "flex h-10 cursor-pointer items-center gap-3" : "flex h-[38px] cursor-pointer items-center gap-3",
            OnClick = _ => change(!enabled),
            Children =
            [
                new Switch
                {
                    Checked = enabled,
                    CheckedChanged = change,
                    OnClick = e => e.StopPropagation(),
                    Rest = new AttributeDictionary { ["aria-label"] = label },
                },
                new UIText(label)
                {
                    Class = "select-none text-[13px] leading-5 text-foreground",
                },
            ],
        };
        group.Attributes["data-slot"] = "ai-preview-toggle";
        return group;
    }

    internal static UIButton Action(string label, SvgDocument icon, Action run, bool iconOnly = false)
    {
        var glyph = new UISvg(icon) { Class = "size-3.5 shrink-0 pointer-events-none" };
        glyph.Attributes["aria-hidden"] = "true";
        var button = new UIButton
        {
            Class = "inline-flex h-8 shrink-0 items-center justify-center gap-2 rounded-[12px] px-3 text-[13px] font-medium text-secondary cursor-pointer hover:bg-surface-muted hover:text-foreground focus-visible:ring-2 focus-visible:ring-focus-ring transition-colors",
            OnClick = _ => run(),
            Children = [glyph],
        };
        if (!iconOnly) button.Children.Add(new UIText(label));
        button.Attributes["aria-label"] = label;
        button.Attributes["type"] = "button";
        return button;
    }

    /// <summary>Reveal a short demo response in word groups on the UI clock.</summary>
    internal sealed partial class Stream : Component
    {
        private readonly State<int> _count = new(0);
        public required string Text { get; init; }
        public int Words { get; init; } = 3;
        public int IntervalMs { get; init; } = 100;
        public string? Class { get; init; }

        protected override Node Build()
        {
            int end = _count.Value;
            bool animate = ArcThemeManager.MotionLevel == ArcMotionLevel.Full;
            UseEffect(() =>
            {
                if (!animate || end >= Text.Length || Root?.Clock is not { } clock) return null;
                int next = end;
                for (int i = 0; i < Words; i++)
                {
                    int space = Text.IndexOf(' ', next);
                    if (space == -1)
                    {
                        next = Text.Length;
                        break;
                    }
                    next = space + 1;
                }
                var step = clock.Schedule(TimeSpan.FromMilliseconds(end == 0 ? 0 : IntervalMs), () => _count.Value = next);
                return step.Dispose;
            }, end, Text, animate);
            return new UIText(animate && end < Text.Length ? Text[..end] : Text)
            {
                Class = Class ?? "w-full text-[13px] leading-5 text-foreground",
                AriaLabel = Text,
            };
        }
    }

    /// <summary>Changing scenarios starts a new instance. Keep switches that affect a future action separate.</summary>
    internal sealed partial class Scenarios : Component
    {
        private readonly State<int> _selected = new(-1);
        public int InitialIndex { get; init; }
        private readonly State<int> _replay = new(0);
        public required IReadOnlyList<string> Names { get; init; }
        public required Func<int, Node> Example { get; init; }
        public string? ReplayLabel { get; init; }
        public bool Below { get; init; }
        public string? Class { get; init; }

        protected override Node Build()
        {
            int selected = _selected.Value < 0 ? InitialIndex : _selected.Value;
            var controls = new Div
            {
                Class = "flex min-w-0 max-w-full flex-wrap items-center justify-center gap-2",
                Children = [Names.Count > 1 ? Tabs(Names, selected, i => _selected.Value = i) : null],
            };
            if (ReplayLabel is { } replay)
                controls.Children.Add(Action(replay, ArcIcons.RotateCcw, () => _replay.Value = _replay.Peek() + 1));
            var body = new Div
            {
                Key = $"{selected}-{_replay.Value}",
                Class = "flex w-full min-w-0 flex-col items-center",
                Children = [Example(selected)],
            };
            return new Div
            {
                Class = Class ?? "flex w-full min-w-0 flex-col items-center gap-4",
                Children = Below ? [body, controls] : [controls, body],
            };
        }
    }
}
