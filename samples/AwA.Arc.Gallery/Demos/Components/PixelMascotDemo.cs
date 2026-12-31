using System;
using System.Collections.Generic;
using System.Globalization;
using System.Runtime.CompilerServices;
using AwA.Arc;
using AwA.Arc.Gallery.Catalog;
using AwA.Arc.Special.Ai;
using AwAUI;
using AwAUI.Tailwind;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Gallery.Demos.Components;

/// <summary>
/// Dedicated 1:1 ArcGallery showcase and interactive Playground for <see cref="PixelMascot"/>,
/// registered via both <see cref="ComponentDemoRegistry.RegisterComponent"/> (<c>"pixel-mascot"</c>)
/// and <see cref="ComponentDemoRegistry.RegisterSpecialItem"/> (<c>"special-ai-mascots"</c> / <c>"PixelMascot"</c>).
/// </summary>
public static partial class PixelMascotDemo
{
#pragma warning disable CA2255
    [ModuleInitializer]
#pragma warning restore CA2255
    internal static void Register()
    {
        ComponentDemoRegistry.RegisterComponent("pixel-mascot", BuildSpec);
        ComponentDemoRegistry.RegisterSpecialItem(
            "special-ai-mascots",
            "PixelMascot",
            new SpecialDemoItem(
                "PixelMascot",
                "Crisp 24×24 pixel-art AI assistant sprite on a fixed 40ms step clock with one-pixel-per-tick pose morphing, whole-device-pixel nearest-neighbor bitmap scaling, OKLCH eye glow, shared PixelMascotLoop synchronization, hover gaze & tap reactions, and zero per-frame DOM rebuilds.",
                static () => new MascotPreview { Kind = MascotKind.Pixel }));
    }

    public static ComponentPageSpec BuildSpec() => new(
        [
            new ComponentDemoSection(
                "Interactive Pixel Mascot",
                "Frame-stepped 24×24 pixel robot on a fixed 40ms clock. Switch states mid-animation to watch eyes close before morphing shapes, the thought bubble expand before its dots light, and the keyboard slide cleanly in or reverse mid-stroke. Hover while idle to guide its gaze, or click to cycle states.",
                _ => new MascotPreview { Kind = MascotKind.Pixel },
                """
                new PixelMascot { Scale = 6, HeadOnly = true, AssistantName = "Atlas", ShowStatusLabel = false };
                """,
                IsHero: true,
                Playground: BuildPlayground()),
            new ComponentDemoSection(
                "All Five States & Accent Palettes",
                "Every status has a distinct resting silhouette and frame-stepped animation: Idle (2s bob, 8s blink & glance), Thinking (1.12s thought-bubble dots), Writing (1.6s 8-stroke chest bar + alternating hands), Done (jump curve + corner sparkles), and Error (crossed danger eyes + screen tint + shake).",
                _ => new PixelMascotAllStatesView(),
                """
                new Div
                {
                    Class = "flex flex-wrap items-end justify-center gap-6",
                    Children =
                    [
                        new PixelMascot { Status = PixelMascotStatus.Idle },
                        new PixelMascot { Status = PixelMascotStatus.Thinking },
                        new PixelMascot { Status = PixelMascotStatus.Writing },
                        new PixelMascot { Status = PixelMascotStatus.Done },
                        new PixelMascot { Status = PixelMascotStatus.Error },
                    ],
                };
                """),
            new ComponentDemoSection(
                "Crisp Integer Scales & Shared Loop",
                "Each sprite pixel snaps to whole device pixels from Scale 1 (24px) to Scale 8 (192px). Pass a single PixelMascotLoop to keep multiple mascots synchronized on one boundary timer with zero per-frame loop overhead.",
                _ => new PixelMascotSharedLoopScalesView(),
                """
                Node BuildExample()
                {
                    var sharedLoop = new PixelMascotLoop();

                    return new Div
                    {
                        Class = "flex flex-wrap items-end justify-center gap-6",
                        Children =
                        [
                            new PixelMascot { Loop = sharedLoop, Scale = 1, ShowStatusLabel = false },
                            new PixelMascot { Loop = sharedLoop, Scale = 2, ShowStatusLabel = false },
                            new PixelMascot { Loop = sharedLoop, Scale = 4 },
                            new PixelMascot { Loop = sharedLoop, Scale = 6, ShowStatusLabel = false },
                        ],
                    };
                }
                """),
            new ComponentDemoSection(
                "Motion Compliance & Localization",
                "Full motion plays the 40ms step machine; Reduced motion holds clear resting poses while uncontrolled loops still step at state boundaries; Off motion stops all timers completely. Replace PixelMascotLabels for localized accessible names.",
                _ => new PixelMascotMotionAndLabelsView(),
                """
                new PixelMascot
                {
                    Status = PixelMascotStatus.Thinking,
                    MotionLevelOverride = ArcMotionLevel.Reduced,
                    AssistantName = "Atlas",
                    Labels = new PixelMascotLabels
                    {
                        Thinking = "{0} is analyzing your request",
                    },
                };
                """),
        ],
        [
            new("Status", "PixelMascotStatus?", "null", "Explicit assistant status (Idle, Thinking, Writing/Typing, Done, Error). Leave null to play the built-in 7-step loop or follow Loop."),
            new("Scale", "int", "4", "Logical pixel size of each sprite pixel, clamped to 1..8 (24px to 192px) and snapped to whole device pixels."),
            new("Loop", "PixelMascotLoop?", "null", "Optional shared boundary-clock loop to keep multiple uncontrolled mascots strictly synchronized."),
            new("AccentColor", "Color?", "null", "Optional accent override for the antenna light, chest light/bar, sparkles, and OKLCH-lifted eye glow (defaults to theme Accent)."),
            new("ShowStatusLabel", "bool", "true", "Displays a zero-allocation retained status pill beneath the sprite."),
            new("IsPaused", "bool", "false", "Freezes animation on the exact current frame without resetting pose or tick count."),
            new("AssistantName", "string", "\"Assistant\"", "Assistant name interpolated into PixelMascotLabels for aria-label announcements."),
            new("Label", "string?", "null", "Overrides the generated accessible label when non-null."),
            new("Labels", "PixelMascotLabels", "Default", "Templates for each status's accessible description ({0} = AssistantName)."),
            new("Announce", "bool?", "null", "Controls aria-live polite announcements (null = polite when Status is set, off for built-in loop)."),
            new("MotionLevelOverride", "ArcMotionLevel?", "null", "Optional Full / Reduced / Off motion override."),
            new("ShownStatus", "PixelMascotStatus", "Idle", "Read-only currently displayed status (explicit Status, shared Loop, or built-in loop step)."),
            new("OnStatusChanged / ShownStatusChanged", "Action / Event", "null", "Raised whenever ShownStatus transitions to a new state."),
        ],
        Guidance: "Use PixelMascot as an expressive, ultra-lightweight AI presence indicator beside chat headers, agent status cards, or empty states. Because it renders a single 24×24 nearest-neighbor bitmap on a retained DrawingSurface with zero per-frame DOM rebuilds, dozens of mascots can animate smoothly side by side.");

    private static ComponentPlaygroundSpec BuildPlayground() => new(
        "PixelMascot",
        [
            new PlaygroundKnob(
                "Mode",
                PlaygroundKnobKind.Choice,
                "Auto Loop",
                Group: "State",
                Choices:
                [
                    new("Auto Loop", "Auto Loop"),
                    new("Idle", "Idle"),
                    new("Thinking", "Thinking"),
                    new("Writing", "Writing"),
                    new("Done", "Done"),
                    new("Error", "Error"),
                ]),
            new PlaygroundKnob("Scale", PlaygroundKnobKind.Number, 4.0, Group: "Appearance", Min: 1, Max: 8, Step: 1, IsInteger: true),
            new PlaygroundKnob("ShowStatusLabel", PlaygroundKnobKind.Switch, true, Group: "Appearance"),
            new PlaygroundKnob("IsPaused", PlaygroundKnobKind.Switch, false, Group: "Playback"),
            new PlaygroundKnob("AssistantName", PlaygroundKnobKind.Text, "Assistant", Group: "Accessibility"),
        ],
        (values, _) =>
        {
            string mode = KnobString(values, "Mode", "Auto Loop");
            PixelMascotStatus? status = mode switch
            {
                "Idle" => PixelMascotStatus.Idle,
                "Thinking" => PixelMascotStatus.Thinking,
                "Writing" => PixelMascotStatus.Writing,
                "Done" => PixelMascotStatus.Done,
                "Error" => PixelMascotStatus.Error,
                _ => null,
            };
            return new Div
            {
                Class = "flex min-h-[220px] items-center justify-center p-4",
                Children =
                [
                    new PixelMascot
                    {
                        Status = status,
                        Scale = (int)KnobDouble(values, "Scale", 4),
                        ShowStatusLabel = KnobBool(values, "ShowStatusLabel", true),
                        IsPaused = KnobBool(values, "IsPaused", false),
                        AssistantName = KnobString(values, "AssistantName", "Assistant"),
                    },
                ],
            };
        },
        values =>
        {
            string mode = KnobString(values, "Mode", "Auto Loop");
            string statusAttr = mode == "Auto Loop" ? "" : $"\n             Status=\"PixelMascotStatus.{mode}\"";
            return string.Format(
                CultureInfo.InvariantCulture,
                """
                @using AwA.Arc.Special.Ai

                <PixelMascot Scale="{0}"{1}
                             ShowStatusLabel="{2}"
                             IsPaused="{3}"
                             AssistantName="{4}" />
                """,
                (int)KnobDouble(values, "Scale", 4),
                statusAttr,
                KnobBool(values, "ShowStatusLabel", true) ? "true" : "false",
                KnobBool(values, "IsPaused", false) ? "true" : "false",
                KnobString(values, "AssistantName", "Assistant"));
        },
        values =>
        {
            string mode = KnobString(values, "Mode", "Auto Loop");
            string statusLine = mode == "Auto Loop" ? "    // Status = null plays the built-in 7-step loop" : $"    Status = PixelMascotStatus.{mode},";
            return string.Format(
                CultureInfo.InvariantCulture,
                """
                new PixelMascot
                {{
                {0}
                    Scale = {1},
                    ShowStatusLabel = {2},
                    IsPaused = {3},
                    AssistantName = "{4}",
                }};
                """,
                statusLine,
                (int)KnobDouble(values, "Scale", 4),
                KnobBool(values, "ShowStatusLabel", true) ? "true" : "false",
                KnobBool(values, "IsPaused", false) ? "true" : "false",
                KnobString(values, "AssistantName", "Assistant"));
        });

    private static bool KnobBool(IReadOnlyDictionary<string, object> values, string key, bool fallback)
        => values.TryGetValue(key, out var v) && v is bool b ? b : fallback;

    private static double KnobDouble(IReadOnlyDictionary<string, object> values, string key, double fallback)
        => values.TryGetValue(key, out var v) ? v switch
        {
            double d => d,
            float f => f,
            int i => i,
            _ => fallback,
        } : fallback;

    private static string KnobString(IReadOnlyDictionary<string, object> values, string key, string fallback)
        => values.TryGetValue(key, out var v) && v is string s ? s : fallback;
}

internal sealed partial class PixelMascotAllStatesView : Component
{
    private static readonly (PixelMascotStatus Status, Color? Accent)[] s_states =
    [
        (PixelMascotStatus.Idle, null),
        (PixelMascotStatus.Thinking, Color.Parse("#7747FF")),
        (PixelMascotStatus.Writing, Color.Parse("#0562EF")),
        (PixelMascotStatus.Done, Color.Parse("#0DB879")),
        (PixelMascotStatus.Error, Color.Parse("#F15F55")),
    ];

    protected override Node Build()
    {
        var cards = new NodeList(s_states.Length);
        for (int i = 0; i < s_states.Length; i++)
        {
            var (status, accent) = s_states[i];
            cards.Add(new Div
            {
                Class = "flex flex-col items-center gap-2 rounded-[12px] border border-border-subtle bg-surface px-5 py-4",
                Children =
                [
                    new PixelMascot
                    {
                        Status = status,
                        Scale = 4,
                        AccentColor = accent,
                        ShowStatusLabel = true,
                    },
                ],
            });
        }
        return new Div
        {
            Class = "flex w-full flex-wrap items-center justify-center gap-4",
            Children = cards,
        };
    }
}

internal sealed partial class PixelMascotSharedLoopScalesView : Component
{
    private readonly PixelMascotLoop _sharedLoop = new();
    private readonly State<bool> _enabled = new(true);

    protected override void OnUnmount()
    {
        _sharedLoop.Dispose();
        base.OnUnmount();
    }

    protected override Node Build()
    {
        bool enabled = _enabled.Value;
        _sharedLoop.IsEnabled = enabled;

        var stepBtn = new UIButton
        {
            Class = "rounded-pill border border-border bg-surface px-3 py-1 text-xs font-medium text-secondary hover:bg-surface-muted hover:text-foreground cursor-pointer",
            OnClick = _ => _sharedLoop.Advance(),
            Children = [new UIText("Advance step")],
        };
        stepBtn.Attributes["type"] = "button";

        var toggleBtn = new UIButton
        {
            Class = "rounded-pill border border-border bg-surface px-3 py-1 text-xs font-medium text-secondary hover:bg-surface-muted hover:text-foreground cursor-pointer",
            OnClick = _ => _enabled.Value = !enabled,
            Children = [new UIText(enabled ? "Hold loop" : "Resume loop")],
        };
        toggleBtn.Attributes["type"] = "button";

        var resetBtn = new UIButton
        {
            Class = "rounded-pill border border-border bg-surface px-3 py-1 text-xs font-medium text-secondary hover:bg-surface-muted hover:text-foreground cursor-pointer",
            OnClick = _ => _sharedLoop.Reset(),
            Children = [new UIText("Reset")],
        };
        resetBtn.Attributes["type"] = "button";

        return new Div
        {
            Class = "flex w-full flex-col items-center gap-5 rounded-[14px] border border-border-subtle bg-surface/50 p-6",
            Children =
            [
                new Div
                {
                    Class = "flex flex-wrap items-end justify-center gap-6",
                    Children =
                    [
                        ScaleTile(1, _sharedLoop),
                        ScaleTile(2, _sharedLoop),
                        ScaleTile(4, _sharedLoop),
                        ScaleTile(6, _sharedLoop),
                    ],
                },
                new Div
                {
                    Class = "flex flex-wrap items-center justify-center gap-2",
                    Children = [stepBtn, toggleBtn, resetBtn],
                },
            ],
        };
    }

    private static Node ScaleTile(int scale, PixelMascotLoop loop) => new Div
    {
        Class = "flex flex-col items-center gap-2",
        Children =
        [
            new PixelMascot
            {
                Loop = loop,
                Scale = scale,
                ShowStatusLabel = false,
            },
            new Span
            {
                Class = "font-mono text-[11px] text-muted",
                Children = [new UIText(FormattableString.Invariant($"{scale}× · {scale * 24}px"))],
            },
        ],
    };
}

internal sealed partial class PixelMascotMotionAndLabelsView : Component
{
    private static readonly PixelMascotLabels s_customLabels = new()
    {
        Idle = "{0} is standing by",
        Thinking = "{0} is reasoning",
        Writing = "{0} is drafting code",
        Done = "{0} finished",
        Error = "{0} needs attention",
    };

    protected override Node Build() => new Div
    {
        Class = "flex w-full flex-wrap items-center justify-center gap-5",
        Children =
        [
            MotionCard("Full motion", "40ms step clock + morphing", ArcMotionLevel.Full, null),
            MotionCard("Reduced motion", "Boundary steps + resting poses", ArcMotionLevel.Reduced, null),
            MotionCard("Off motion", "Static resting pose, 0 timers", ArcMotionLevel.Off, PixelMascotStatus.Thinking),
        ],
    };

    private static Node MotionCard(string title, string caption, ArcMotionLevel level, PixelMascotStatus? status) => new Div
    {
        Class = "flex min-w-[180px] flex-col items-center gap-2.5 rounded-[12px] border border-border-subtle bg-surface p-4",
        Children =
        [
            new UIText(title) { Class = "text-xs font-semibold text-foreground" },
            new PixelMascot
            {
                Status = status,
                Scale = 4,
                MotionLevelOverride = level,
                AssistantName = "Atlas",
                Labels = s_customLabels,
            },
            new UIText(caption) { Class = "text-[11px] text-muted text-center" },
        ],
    };
}
