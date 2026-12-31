using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Text;
using AwA.Arc.Gallery.Catalog;
using AwA.Arc.Special.Ai;
using AwAUI;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Gallery.Demos.Components;

/// <summary>
/// Dedicated 1:1 ArcGallery showcase and interactive Playground for <see cref="SocialProofToast"/>,
/// overriding <c>"social-proof-toast"</c> and its <c>special-ai-platform</c> item via
/// <see cref="ModuleInitializerAttribute"/>.
/// </summary>
public static partial class SocialProofToastDemo
{
#pragma warning disable CA2255
    [ModuleInitializer]
#pragma warning restore CA2255
    internal static void Register()
    {
        ComponentDemoRegistry.RegisterComponent("social-proof-toast", BuildSpec);
        ComponentDemoRegistry.RegisterSpecialItem(
            "special-ai-platform",
            "SocialProofToast",
            new SpecialDemoItem(
                "SocialProofToast",
                "1:1 Arc live social proof toast stack: bounce-free MoveSpring entrance & fan-out, hover/focus pause with dwell progress hairline, avatar/monogram/logo marks, verified badge row, and 0 per-frame DOM rebuilds.",
                static () => new SocialProofToast()));
    }

    public static ComponentPageSpec BuildSpec()
    {
        var playground = AiPreview.CSharpPlayground(
            "SocialProofToast",
            [
                new PlaygroundKnob(
                    "MaxVisible",
                    PlaygroundKnobKind.Choice,
                    "3",
                    Group: "Stack",
                    Choices:
                    [
                        new("2", "2 toasts"),
                        new("3", "3 toasts (Default)"),
                        new("4", "4 toasts"),
                    ]),
                new PlaygroundKnob(
                    "ExpandOnHover",
                    PlaygroundKnobKind.Choice,
                    "Yes",
                    Group: "Interaction",
                    Choices:
                    [
                        new("Yes", "Fan out on hover"),
                        new("No", "Pause only"),
                    ]),
                new PlaygroundKnob(
                    "Selectable",
                    PlaygroundKnobKind.Choice,
                    "Yes",
                    Group: "Interaction",
                    Choices:
                    [
                        new("Yes", "Selectable cards"),
                        new("No", "Read-only cards"),
                    ]),
                new PlaygroundKnob(
                    "Motion",
                    PlaygroundKnobKind.Choice,
                    "Full",
                    Group: "Motion",
                    Choices:
                    [
                        new("Full", "Full"),
                        new("Reduced", "Reduced"),
                        new("Off", "Off"),
                    ]),
            ],
            (values, _) =>
            {
                int maxVisible = KnobString(values, "MaxVisible", "3") switch
                {
                    "2" => 2,
                    "4" => 4,
                    _ => 3,
                };
                bool expand = KnobString(values, "ExpandOnHover", "Yes") == "Yes";
                bool selectable = KnobString(values, "Selectable", "Yes") == "Yes";
                var motion = ParseMotion(KnobString(values, "Motion", "Full"));
                string key = FormattableString.Invariant($"spt-pg-{maxVisible}-{expand}-{selectable}-{motion}");

                return new Div
                {
                    Class = "flex w-full justify-center py-2",
                    Children =
                    [
                        new SocialProofToast
                        {
                            Key = key,
                            Simulation = SocialProofToastSimulation.CreateSample(),
                            Prefill = Math.Min(3, maxVisible),
                            MaxVisible = maxVisible,
                            ExpandOnHover = expand,
                            IsSelectable = selectable,
                            Interval = TimeSpan.FromMilliseconds(3600),
                            MotionLevelOverride = motion,
                        },
                    ],
                };
            },
            values =>
            {
                string maxStr = KnobString(values, "MaxVisible", "3");
                bool expand = KnobString(values, "ExpandOnHover", "Yes") == "Yes";
                bool selectable = KnobString(values, "Selectable", "Yes") == "Yes";
                string motion = KnobString(values, "Motion", "Full");

                var sb = new StringBuilder();
                sb.AppendLine("new SocialProofToast");
                sb.AppendLine("{");
                sb.AppendLine("    Simulation = SocialProofToastSimulation.CreateSample(),");
                sb.AppendLine($"    MaxVisible = {maxStr},");
                sb.AppendLine($"    Prefill = {Math.Min(3, int.Parse(maxStr))},");
                if (!expand) sb.AppendLine("    ExpandOnHover = false,");
                if (selectable) sb.AppendLine("    IsSelectable = true,");
                if (motion != "Full") sb.AppendLine($"    MotionLevelOverride = ArcMotionLevel.{motion},");
                sb.Append("};");
                return sb.ToString();
            });

        return new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Interactive Playground",
                    "Hover or focus to pause the feed and expand the stack. Press Escape to dismiss a notification.",
                    _ => new Div
                    {
                        Class = "flex h-[300px] w-full items-start justify-center px-4 pt-16",
                        Children = [SocialProofToast.CreateActivity()],
                    },
                    "SocialProofToast.CreateActivity();",
                    IsHero: true,
                    Playground: playground),
                new ComponentDemoSection(
                    "Live Push & Imperative Controls",
                    "Push real-time billing or signup events immediately to the front of the stack, pause/resume while keeping remaining dwell time, or restart the feed.",
                    _ => new LivePushControlDemo(),
                    """
                    new SocialProofToast
                    {
                        OnReady = toast =>
                        {
                            toast.Push(new SocialProofEvent(
                                "live-1",
                                "Elena Vance",
                                "upgraded to Enterprise",
                                Meta: "64 seats",
                                Time: DateTimeOffset.Now,
                                Actor: SocialProofActor.Person,
                                IsVerified: true,
                                VerifiedLabel: "Verified purchase"));
                        },
                    };
                    """),
            ],
            [
                new("Events", "IReadOnlyList<SocialProofEvent>?", "Default feed", "Ordered feed (oldest first). Wins over Simulation when non-empty."),
                new("Simulation", "SocialProofToastSimulation?", "null", "Simulated feed whose relative times are recomputed fresh on each pass so copy never drifts."),
                new("MaxVisible / Prefill", "int / int", "3 / 3", "Maximum stacked toasts (1–5) and how many appear immediately without an entrance."),
                new("Interval / InitialDelay", "TimeSpan", "3.6 s / 800 ms", "Dwell time between toasts (preserved across hover/focus pauses) and delay before the first toast."),
                new("Position", "SocialProofToastPosition", "Inline", "Inline in layout or pinned to BottomLeft, BottomRight, TopLeft, or TopRight (top corners stack downward)."),
                new("ExpandOnHover / IsPaused", "bool", "true / false", "Fan stack out on hover/focus and externally pause the cycle without losing remaining dwell time."),
                new("IsSelectable / Loop / Limit", "bool / bool / int?", "false / true / null", "Enable card click selection, looping after the last event, or capping total session impressions."),
                new("Labels / MotionLevelOverride", "SocialProofToastLabels / ArcMotionLevel?", "Default / Theme", "Full localization table and Full / Reduced / Off motion compliance."),
            ]);
    }

    private sealed partial class LivePushControlDemo : Component
    {
        private readonly State<bool> _paused = new(false);
        private readonly State<string> _lastAction = new("Hover a toast to pause & fan out, or push a live event.");
        private SocialProofToast? _toast;
        private int _liveCounter;

        private static readonly (string Name, string Action, string Meta, SocialProofActor Actor, string Badge)[] s_liveTemplates =
        [
            ("Elena Vance", "upgraded to Enterprise", "64 seats", SocialProofActor.Person, "Verified purchase"),
            ("Helios Robotics", "deployed 12 agents", "Zurich", SocialProofActor.Company, "Verified"),
            ("Marcus Chen", "switched to Annual Pro", "Singapore", SocialProofActor.Person, "Verified purchase"),
            ("Aurelia Cloud", "renewed Business plan", "32 seats", SocialProofActor.Company, "Verified purchase"),
        ];

        protected override Node Build()
        {
            bool paused = _paused.Value;
            return new Div
            {
                Class = "flex flex-col items-center gap-4 w-full",
                Children =
                [
                    new Div
                    {
                        Class = "flex flex-wrap items-center justify-center gap-2",
                        Children =
                        [
                            new UIButton
                            {
                                Class = "rounded-control border border-border bg-surface px-3 py-1.5 text-xs font-medium text-foreground hover:bg-surface-muted cursor-pointer",
                                OnClick = _ => PushLive(),
                                Children = [new UIText("Push live event")],
                            },
                            new UIButton
                            {
                                Class = "rounded-control border border-border bg-surface px-3 py-1.5 text-xs font-medium text-secondary hover:bg-surface-muted cursor-pointer",
                                OnClick = _ =>
                                {
                                    bool next = !_paused.Peek();
                                    _paused.Value = next;
                                    if (_toast is not null) _toast.IsPaused = next;
                                    _lastAction.Value = next ? "Cycle paused (remaining dwell preserved)." : "Cycle resumed.";
                                },
                                Children = [new UIText(paused ? "Resume cycle" : "Pause cycle")],
                            },
                            new UIButton
                            {
                                Class = "rounded-control border border-border bg-surface px-3 py-1.5 text-xs font-medium text-secondary hover:bg-surface-muted cursor-pointer",
                                OnClick = _ =>
                                {
                                    _toast?.Restart();
                                    _lastAction.Value = "Feed restarted from first event.";
                                },
                                Children = [new UIText("Restart")],
                            },
                        ],
                    },
                    new SocialProofToast
                    {
                        Simulation = SocialProofToastSimulation.CreateSample(),
                        Prefill = 3,
                        IsSelectable = true,
                        IsPaused = paused,
                        OnReady = t => _toast = t,
                        OnSelect = ev => _lastAction.Value = $"Selected: {ev.Sentence}",
                        OnDismiss = ev => _lastAction.Value = $"Dismissed: {ev.Sentence}",
                    },
                    new UIText(_lastAction.Value)
                    {
                        Class = "text-xs text-muted",
                    },
                ],
            };
        }

        private void PushLive()
        {
            if (_toast is null) return;
            var tpl = s_liveTemplates[_liveCounter++ % s_liveTemplates.Length];
            var ev = new SocialProofEvent(
                FormattableString.Invariant($"live-{_liveCounter}"),
                tpl.Name,
                tpl.Action,
                Meta: tpl.Meta,
                Time: DateTimeOffset.Now,
                Actor: tpl.Actor,
                IsVerified: true,
                VerifiedLabel: tpl.Badge);
            _toast.Push(ev);
            _lastAction.Value = $"Pushed live: {ev.Sentence}";
        }
    }

    private static string KnobString(IReadOnlyDictionary<string, object> values, string key, string fallback)
        => values.TryGetValue(key, out var raw) && raw is string s && !string.IsNullOrEmpty(s) ? s : fallback;

    private static ArcMotionLevel ParseMotion(string value) => value switch
    {
        "Reduced" => ArcMotionLevel.Reduced,
        "Off" => ArcMotionLevel.Off,
        _ => ArcMotionLevel.Full,
    };
}
