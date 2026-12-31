using System;
using AwAUI.UI;
using ArcButton = AwA.Arc.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Blocks;

/// <summary>In-product AI feature launch announcement with interactive looping preview demo, highlights, Try now CTA, and dismiss-with-reason flow.</summary>
public sealed partial class AiFeatureLaunch : Component
{
    private static readonly (string Stage, string Prompt, string Result)[] s_frames =
    [
        ("1 · Select passage", "“Our webhook delivery pipeline retries failed hooks intermittently.”", "Selected 9 words in docs/webhooks.md"),
        ("2 · Describe edit", "Instruction: “Make exact with 8 exponential retries over 24h.”", "Synthesizing grounded rewrite..."),
        ("3 · Review inline diff", "Word diff ready (+6 / -1 words)", "“Our webhook delivery pipeline retries failed hooks 8 times with exponential backoff over 24 hours.”"),
    ];

    private static readonly string[] s_dismissReasons =
    [
        "Not relevant to my workflow",
        "Remind me next week",
        "Already using an external tool",
    ];

    private readonly State<int> _frameIndex = new(2);
    private readonly State<bool> _paused = new(false);
    private readonly State<bool> _tried = new(false);
    private readonly State<bool> _showDismiss = new(false);
    private readonly State<string?> _dismissedReason = new((string?)null);
    private readonly State<string> _announcement = new("");
    private IDisposable? _timer;
    private Ref<Element>? _demoRoot;
    private DemoViewport? _viewport;

    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override void OnUnmount()
    {
        StopTimer();
    }

    private void StopTimer()
    {
        _viewport?.Cancel();
        _viewport = null;
        _timer?.Dispose();
        _timer = null;
    }

    protected override Node Build()
    {
        int frameIdx = _frameIndex.Value;
        bool paused = _paused.Value;
        bool tried = _tried.Value;
        bool showDismiss = _showDismiss.Value;
        string? dismissedReason = _dismissedReason.Value;
        var motion = ArcThemeManager.MotionLevel;
        bool isDismissed = !string.IsNullOrEmpty(dismissedReason);

        UseEffect(() =>
        {
            StopTimer();
            if (paused || isDismissed || motion != ArcMotionLevel.Full || Root?.Clock is not { } clock) return null;

            void ScheduleNext()
            {
                _timer = clock.Schedule(TimeSpan.FromMilliseconds(1800), () =>
                {
                    _timer = null;
                    if (!IsMounted || _paused.Peek() || !string.IsNullOrEmpty(_dismissedReason.Peek())) return;
                    if (_demoRoot is { } view && (_viewport ??= new(view, ScheduleNext)).WaitIfHidden(Root)) return;
                    _frameIndex.Value = (_frameIndex.Peek() + 1) % s_frames.Length;
                    ScheduleNext();
                });
            }

            ScheduleNext();
            return StopTimer;
        }, paused, isDismissed, motion);

        if (!string.IsNullOrEmpty(dismissedReason))
        {
            return BlockParts.Shell(
                "arc-block-ai-feature-launch",
                Class,
                Rest,
                [
                    new Div
                    {
                        Class = "flex items-center justify-between gap-3 p-5 flex-wrap",
                        Children =
                        [
                            new Div
                            {
                                Class = "flex flex-col gap-0.5",
                                Children =
                                [
                                    new Div { Class = "text-sm font-semibold text-foreground", Children = [new UIText("Announcement dismissed")] },
                                    new Div { Class = "text-xs text-secondary", Children = [new UIText($"Saved feedback: “{dismissedReason}”.")] },
                                ],
                            },
                            new ArcButton
                            {
                                Variant = ButtonVariant.Secondary,
                                Size = ControlSize.Small,
                                OnClick = _ =>
                                {
                                    _dismissedReason.Value = null;
                                    _showDismiss.Value = false;
                                },
                                Children = [new UIText("Restore preview")],
                            },
                        ],
                    },
                ]);
        }

        var frame = s_frames[frameIdx % s_frames.Length];

        var stepDots = new NodeList();
        for (int i = 0; i < s_frames.Length; i++)
        {
            int idx = i;
            stepDots.Add(BlockParts.PillButton($"Step {i + 1}", frameIdx == idx, () => _frameIndex.Value = idx));
        }

        var demoStage = new Div
        {
            Class = "flex flex-col gap-3 rounded-panel border border-accent/30 bg-accent-subtle/20 p-4",
            Children =
            [
                new Div
                {
                    Class = "flex items-center justify-between gap-2 flex-wrap",
                    Children =
                    [
                        new Badge { Variant = BadgeVariant.Secondary, ShowDot = true, Children = [new UIText(frame.Stage)] },
                        new Div
                        {
                            Class = "flex items-center gap-1.5",
                            Children =
                            [
                                new ArcButton
                                {
                                    Variant = ButtonVariant.Ghost,
                                    Size = ControlSize.Small,
                                    OnClick = _ =>
                                    {
                                        if (paused)
                                        {
                                            _paused.Value = false;
                                            if (ArcThemeManager.Peek().MotionLevel != ArcMotionLevel.Full)
                                            {
                                                _frameIndex.Value = (frameIdx + 1) % s_frames.Length;
                                            }
                                            _announcement.Value = "Preview resumed.";
                                        }
                                        else
                                        {
                                            StopTimer();
                                            _paused.Value = true;
                                            _announcement.Value = "Preview paused.";
                                        }
                                    },
                                    Children =
                                    [
                                        BlockParts.Glyph(paused ? ArcIcons.Play : ArcIcons.Pause, "size-3.5 mr-1"),
                                        new UIText(paused ? "Resume" : "Pause"),
                                    ],
                                },
                                new ArcButton
                                {
                                    Variant = ButtonVariant.Secondary,
                                    Size = ControlSize.Small,
                                    OnClick = _ => _frameIndex.Value = (frameIdx + 1) % s_frames.Length,
                                    Children = [new UIText("Next frame")],
                                },
                            ],
                        },
                    ],
                },
                new Div { Class = "rounded-control border border-border bg-surface px-3.5 py-2.5 text-xs text-secondary", Children = [new UIText(frame.Prompt)] },
                new Div { Class = "rounded-control border border-accent/30 bg-surface-raised px-3.5 py-2.5 text-xs font-medium text-foreground", Children = [new UIText(frame.Result)] },
                new Div { Class = "flex items-center gap-1.5 flex-wrap", Children = stepDots },
            ],
        };

        var highlights = new Div
        {
            Class = "grid grid-cols-1 sm:grid-cols-3 gap-2.5",
            Children =
            [
                HighlightTile("Word-level diffs", "Accept or reject individual phrasing changes inline."),
                HighlightTile("Workspace grounded", "Cites your live runbooks and schemas automatically."),
                HighlightTile("Zero data retention", "Prompts never train external foundation models."),
            ],
        };

        var footer = new NodeList
        {
            new Div
            {
                Class = "flex items-center justify-between gap-3 flex-wrap pt-1",
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center gap-2",
                        Children =
                        [
                            new ArcButton
                            {
                                Variant = ButtonVariant.Primary,
                                Size = ControlSize.Small,
                                OnClick = _ =>
                                {
                                    _tried.Value = true;
                                    _announcement.Value = "Inline AI Editor enabled for this workspace.";
                                },
                                Children =
                                [
                                    BlockParts.Glyph(tried ? ArcIcons.Check : ArcIcons.Sparkles, "size-3.5 mr-1"),
                                    new UIText(tried ? "Enabled in editor" : "Try now"),
                                ],
                            },
                            new ArcButton
                            {
                                Variant = ButtonVariant.Ghost,
                                Size = ControlSize.Small,
                                OnClick = _ => _showDismiss.Value = !showDismiss,
                                Children = [new UIText("Dismiss")],
                            },
                        ],
                    },
                    new Span { Class = "text-[11px] text-muted", Children = [new UIText(paused ? "Demo paused" : "Interactive preview")] },
                ],
            },
        };

        if (showDismiss)
        {
            var reasonBtns = new NodeList();
            foreach (var r in s_dismissReasons)
            {
                string reason = r;
                reasonBtns.Add(BlockParts.PillButton(reason, false, () =>
                {
                    _dismissedReason.Value = reason;
                    _announcement.Value = $"Dismissed feature announcement: {reason}";
                }));
            }
            footer.Add(new Div
            {
                Class = "flex flex-col gap-2 rounded-control border border-border bg-surface-raised p-3",
                Children =
                [
                    new Span { Class = "text-xs font-medium text-secondary", Children = [new UIText("Tell us why so we can tailor future announcements:")] },
                    new Div { Class = "flex items-center gap-2 flex-wrap", Children = reasonBtns },
                ],
            });
        }

        var shell = BlockParts.Shell(
            "arc-block-ai-feature-launch",
            Class,
            Rest,
            [
                BlockParts.HeaderBar(
                    "Introducing Inline AI Rewrite",
                    "Refine technical docs and release notes directly inside any paragraph with instant word diffs.",
                    new Badge { Variant = BadgeVariant.Accent, Children = [new UIText("New")] },
                    ArcIcons.Sparkles),
                new Div
                {
                    Class = "flex flex-col gap-4 p-5",
                    Children =
                    [
                        demoStage,
                        highlights,
                        .. footer,
                    ],
                },
                new BlockAnnouncer { Message = _announcement.Value },
            ]);
        if (DemoViewport.Enabled) shell.Ref = _demoRoot ??= new();
        return shell;
    }

    private static Div HighlightTile(string title, string desc) => new()
    {
        Class = "flex flex-col gap-1 rounded-control border border-border-subtle bg-surface-raised p-3",
        Children =
        [
            new Div { Class = "text-xs font-semibold text-foreground", Children = [new UIText(title)] },
            new Div { Class = "text-[11px] text-secondary leading-snug", Children = [new UIText(desc)] },
        ],
    };
}
