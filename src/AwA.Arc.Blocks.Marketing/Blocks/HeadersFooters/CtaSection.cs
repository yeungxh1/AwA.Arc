// Ported from Arc's free cta-section block (MIT, Copyright (c) 2026 Elia Kuratli).
using System;
using System.Collections.Generic;
using System.Globalization;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Blocks;

/// <summary>Presentation variant of <see cref="CtaSection"/>.</summary>
public enum CtaVariant
{
    /// <summary>Centered closing card with headline, description, two actions, overlapping faces, and note.</summary>
    Centered,
    /// <summary>Two-column layout with benefit checklist on the left and a self-completing workspace setup card on the right.</summary>
    Split,
    /// <summary>Compact single-row dismissible banner with smooth spring height collapse.</summary>
    Banner,
}

/// <summary>An action button or link inside <see cref="CtaSection"/>.</summary>
public sealed record CtaAction(string Label, string? Href = null, string? ConfirmedLabel = null);

/// <summary>Event payload raised when a <see cref="CtaSection"/> action is activated.</summary>
public sealed record CtaActionEventArgs(CtaAction Action, bool IsPrimary, bool IsConfirmed);

/// <summary>
/// Call to action ported from Arc's cta-section block: a closing card (<see cref="CtaVariant.Centered"/>), copy beside a setup
/// card that completes itself once it is in view (<see cref="CtaVariant.Split"/>), and a banner that closes its gap when
/// dismissed (<see cref="CtaVariant.Banner"/>). It adapts to the width of its container.
/// </summary>
/// <remarks>The setup card is built once: its whole timeline runs on compositor slots, without rebuilds, layout or repaints.</remarks>
public sealed partial class CtaSection : Component
{
    private static readonly string[] DefaultPoints =
    [
        "Import from any tracker in one step",
        "Single sign-on and audit logs included",
        "Cancel anytime from settings",
    ];

    private static readonly string[] DefaultSetupSteps =
    [
        "Create workspace",
        "Import 214 issues",
        "Invite 4 teammates",
    ];

    private readonly State<bool> _primaryConfirmed = new(false);
    private readonly State<bool> _secondaryConfirmed = new(false);
    private readonly State<bool> _isOpen = new(true);
    /// <summary>The moving parts of one setup step. Every visual state is its own layer, so a state change is a cross-fade.</summary>
    private sealed class StepView
    {
        public readonly Ref<Element> Highlight = new();
        public readonly Ref<Element> Label = new();
        public readonly Ref<Element> Dashed = new();
        public readonly Ref<Element> Ring = new();
        public readonly Ref<Element> Disc = new();
        public readonly Ref<Element> Check = new();
        public SiteTween Reached; // active or done
        public SiteTween Done;
        public SiteTween CheckAlpha;
        public SiteSpringChannel CheckScale = new(0.5, 0.002, 0.02);
    }

    private const int FaceCount = 4;
    private const double FaceStagger = 0.060;

    private readonly Ref<Element> _bannerRef = new();
    private readonly Ref<Element> _stageRef = new();
    private readonly Ref<Element> _setupRef = new();
    private readonly Ref<Element> _progressRef = new();
    private readonly Ref<Element> _pendingRef = new();
    private readonly Ref<Element> _readyRef = new();
    private readonly Ref<Element>[] _faceRefs = [new(), new(), new(), new()];
    private readonly List<StepView> _steps = new(3);
    private readonly SiteTween[] _faceAlpha = new SiteTween[FaceCount];
    private readonly SiteTween[] _faceSlide = new SiteTween[FaceCount];

    private readonly SiteFrameLoop _loop;
    private readonly SiteViewObserver _stageView;
    private readonly SiteViewObserver _setupView;
    private SiteTween _stage;
    private SiteTween _progress;
    private SiteTween _ready;
    private SiteSpringChannel _bannerHeight = new(0, 0.5, 2.0);
    private SiteTween _bannerAlpha = new(1);
    private bool _dismissing;
    private bool _stageSeen;
    private int _completed;

    private readonly List<IDisposable> _stepTimers = new(4);
    private bool _setupStarted;
    private bool _readyFired;

    public CtaSection()
    {
        _loop = new SiteFrameLoop(Step);
        _stageView = new SiteViewObserver(_stageRef, OnStageView);
        _setupView = new SiteViewObserver(_setupRef, OnSetupView);
    }

    internal int BuildCount { get; private set; }
    internal bool IsAnimationLoopActive => _loop.IsActive;

    public CtaVariant Variant { get; set; } = CtaVariant.Centered;
    public string? Title { get; set; }
    public string? Description { get; set; }
    public CtaAction? PrimaryAction { get; set; }
    public CtaAction? SecondaryAction { get; set; }
    public bool IsSecondaryActionVisible { get; set; } = true;
    public string? Note { get; set; } = "No credit card required";
    public bool ShowFaces { get; set; } = true;
    public IReadOnlyList<string>? Points { get; set; }
    public Node? Visual { get; set; }
    public string SetupWorkspace { get; set; } = "Northwind";
    public IReadOnlyList<string>? SetupSteps { get; set; }
    public bool IsDismissible { get; set; }
    public bool CompactLayout { get; set; }
    public ArcMotionLevel? MotionLevel { get; set; }
    public Action<CtaActionEventArgs>? OnActionInvoked { get; set; }
    public Action? OnDismiss { get; set; }
    public Action<CtaSection>? OnReady { get; set; }

    // Legacy compatibility aliases
    public string? Heading { get; set; }
    public string? Subheading { get; set; }

    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    public bool IsOpen => _isOpen.Peek();
    public int CompletedSteps => _completed;

    private ArcMotionLevel EffectiveMotionLevel => MotionLevel ?? ArcThemeManager.Peek().MotionLevel;
    private bool Animates => EffectiveMotionLevel == ArcMotionLevel.Full;

    /// <summary>Restores a dismissed banner.</summary>
    public void Show()
    {
        _dismissing = false;
        _isOpen.Value = true;
        _bannerAlpha.Jump(1);
        _bannerHeight.Jump(0);
        if (_bannerRef.Current is { } banner)
        {
            banner.SetStyleOverride("height", null);
            banner.SetVisualOverride(VisualProps.Identity);
        }
    }

    /// <summary>Dismisses the banner: it fades in 160ms while its gap closes on a spring.</summary>
    public void Dismiss()
    {
        if (!_isOpen.Peek() || _dismissing) return;
        if (!Animates || _bannerRef.Current is not { IsAttached: true } banner)
        {
            _isOpen.Value = false;
            OnDismiss?.Invoke();
            return;
        }
        _dismissing = true;
        _bannerHeight.Jump(banner.BoundingRect.Height);
        _bannerHeight.SpringTo(0, SiteMotion.Smooth);
        _bannerAlpha.Jump(1);
        _bannerAlpha.To(0, SiteMotion.Fast, SiteEase.Standard);
        _loop.Start(Root?.Clock);
    }

    /// <summary>Replays the Split setup card's automatic 3-step completion timeline.</summary>
    public void ReplaySetup()
    {
        ClearStepTimers();
        _setupStarted = false;
        SetCompleted(0, animate: false);
        StartSetupTimeline();
    }

    protected override void OnMount()
    {
        base.OnMount();
        if (!_readyFired && OnReady is not null)
        {
            _readyFired = true;
            OnReady(this);
        }
    }

    protected override void OnUnmount()
    {
        ClearStepTimers();
        _stageView.Detach();
        _setupView.Detach();
        _loop.Stop();
        base.OnUnmount();
    }

    private void ClearStepTimers()
    {
        for (int i = 0; i < _stepTimers.Count; i++) _stepTimers[i].Dispose();
        _stepTimers.Clear();
    }

    private void OnStageView(double shown)
    {
        if (shown < 0.35) return;
        _stageSeen = true;
        _stageView.Detach();
        _stage.To(1, SiteMotion.Considered, SiteEase.Enter);
        _loop.Start(Root?.Clock);
    }

    private void OnSetupView(double shown)
    {
        if (shown < 0.5) return;
        _setupView.Detach();
        StartSetupTimeline();
    }

    private void StartSetupTimeline()
    {
        if (_setupStarted) return;
        _setupStarted = true;
        int total = EffectiveSetupSteps().Count;
        if (!Animates || Root?.Clock is not { } clock)
        {
            SetCompleted(total, animate: false);
            return;
        }
        for (int i = 0; i < total; i++)
        {
            int done = i + 1;
            _stepTimers.Add(clock.Schedule(TimeSpan.FromMilliseconds(520 + i * 620), () =>
            {
                if (IsMounted) SetCompleted(done, animate: true);
            }));
        }
    }

    /// <summary>Moves every layer of the setup card toward the state for <paramref name="completed"/> finished steps.</summary>
    private void SetCompleted(int completed, bool animate)
    {
        _completed = completed;
        int total = EffectiveSetupSteps().Count;
        while (_steps.Count < total) _steps.Add(new StepView());
        for (int i = 0; i < _steps.Count; i++)
        {
            var step = _steps[i];
            bool done = i < completed;
            step.Reached.To(i <= completed ? 1 : 0, SiteMotion.Standard, SiteEase.Standard, animate);
            step.Done.To(done ? 1 : 0, SiteMotion.Standard, SiteEase.Standard, animate);
            step.CheckAlpha.To(done ? 1 : 0, SiteMotion.Fast, SiteEase.Standard, animate);
            step.CheckScale.SpringTo(done ? 1 : 0.5, SiteMotion.Morph, animate);
        }
        bool facesShown = total > 0 && completed >= total - 1;
        for (int i = 0; i < FaceCount; i++)
        {
            _faceAlpha[i].To(facesShown ? 1 : 0, SiteMotion.Standard, SiteEase.Standard, animate, i * FaceStagger);
            _faceSlide[i].To(facesShown ? 1 : 0, 0.58, SiteEase.Enter, animate, i * FaceStagger);
        }
        _progress.To(total > 0 ? (double)completed / total : 0, SiteMotion.Considered, SiteEase.InOut, animate);
        _ready.To(total > 0 && completed >= total ? 1 : 0, SiteMotion.Standard, SiteEase.Standard, animate);
        ApplySetup();
        if (animate) _loop.Start(Root?.Clock);
    }

    private bool Step(double dt)
    {
        if (!IsMounted) return false;
        if (_stage.Step(dt)) ApplyStage();

        bool setup = _progress.Step(dt) | _ready.Step(dt);
        for (int i = 0; i < _steps.Count; i++)
        {
            var step = _steps[i];
            setup |= step.Reached.Step(dt) | step.Done.Step(dt) | step.CheckAlpha.Step(dt) | step.CheckScale.Step(dt);
        }
        for (int i = 0; i < FaceCount; i++) setup |= _faceAlpha[i].Step(dt) | _faceSlide[i].Step(dt);
        if (setup) ApplySetup();

        if (_dismissing && (_bannerHeight.Step(dt) | _bannerAlpha.Step(dt)))
        {
            ApplyBanner();
            if (!_bannerHeight.IsMoving && !_bannerAlpha.IsMoving)
            {
                _dismissing = false;
                _isOpen.Value = false;
                OnDismiss?.Invoke();
            }
        }
        return HasMotion();
    }

    private bool HasMotion()
    {
        if (_stage.IsMoving || _progress.IsMoving || _ready.IsMoving || _dismissing) return true;
        for (int i = 0; i < _steps.Count; i++)
        {
            var step = _steps[i];
            if (step.Reached.IsMoving || step.Done.IsMoving || step.CheckAlpha.IsMoving || step.CheckScale.IsMoving) return true;
        }
        for (int i = 0; i < FaceCount; i++)
            if (_faceAlpha[i].IsMoving || _faceSlide[i].IsMoving) return true;
        return false;
    }

    private void ApplyBanner()
    {
        if (_bannerRef.Current is not { } banner) return;
        banner.SetStyleOverride("height", string.Create(CultureInfo.InvariantCulture, $"{Math.Max(0, Math.Round(_bannerHeight.Value * 2) / 2):0.#}px"));
        banner.SetVisualOverride(new VisualProps { Opacity = (float)_bannerAlpha.Value });
    }

    private void ApplyStage() => _stageRef.Current?.SetVisualOverride(new VisualProps
    {
        TranslateY = 24f * (1f - (float)_stage.Value),
        Opacity = (float)_stage.Value,
    });

    private void ApplySetup()
    {
        for (int i = 0; i < _steps.Count; i++)
        {
            var step = _steps[i];
            float reached = (float)step.Reached.Value, done = (float)step.Done.Value;
            SetOpacity(step.Highlight, reached * (1f - done));
            SetOpacity(step.Label, reached);
            SetOpacity(step.Dashed, 1f - reached);
            SetOpacity(step.Ring, reached * (1f - done));
            SetOpacity(step.Disc, done);
            float scale = (float)step.CheckScale.Value;
            step.Check.Current?.SetVisualOverride(new VisualProps { ScaleX = scale, ScaleY = scale, Opacity = (float)step.CheckAlpha.Value });
        }
        for (int i = 0; i < FaceCount; i++)
        {
            float slide = (float)_faceSlide[i].Value;
            _faceRefs[i].Current?.SetVisualOverride(new VisualProps
            {
                TranslateX = -6f * (1f - slide),
                ScaleX = 0.9f + 0.1f * slide,
                ScaleY = 0.9f + 0.1f * slide,
                Opacity = (float)_faceAlpha[i].Value,
            });
        }
        _progressRef.Current?.SetVisualOverride(new VisualProps { ScaleX = Math.Max(0.0001f, (float)_progress.Value), OriginX = 0f });
        float ready = (float)_ready.Value;
        _pendingRef.Current?.SetVisualOverride(new VisualProps { TranslateY = 4f * ready, Opacity = 1f - ready });
        _readyRef.Current?.SetVisualOverride(new VisualProps { TranslateY = 4f * (1f - ready), Opacity = ready });

        static void SetOpacity(Ref<Element> target, float opacity) =>
            target.Current?.SetVisualOverride(new VisualProps { Opacity = opacity });
    }

    private string DisplayTitle() => (Title ?? Heading) ?? Variant switch
    {
        CtaVariant.Split => "Your team, set up before lunch",
        CtaVariant.Banner => "Workflows are here",
        _ => "Start building in minutes",
    };

    private string DisplayDescription() => (Description ?? Subheading) ?? Variant switch
    {
        CtaVariant.Split => "Import your projects, bring everyone in, and keep working the way you already do.",
        CtaVariant.Banner => "Automate handoffs between teams with no code.",
        _ => "Set up a workspace, invite your team, and ship the first project this week. Free for 14 days.",
    };

    private CtaAction EffectivePrimary() => PrimaryAction ?? Variant switch
    {
        CtaVariant.Split => new("Create a workspace", ConfirmedLabel: "Workspace created"),
        CtaVariant.Banner => new("See how it works", ConfirmedLabel: "Opened"),
        _ => new("Start free trial", ConfirmedLabel: "Trial started"),
    };

    private CtaAction EffectiveSecondary() => SecondaryAction ?? Variant switch
    {
        CtaVariant.Split => new("Book a demo", ConfirmedLabel: "Demo requested"),
        _ => new("Talk to sales", ConfirmedLabel: "We'll email you"),
    };

    private IReadOnlyList<string> EffectivePoints() => Points ?? DefaultPoints;
    private IReadOnlyList<string> EffectiveSetupSteps() => SetupSteps is { Count: > 0 } s ? s : DefaultSetupSteps;

    private void HandleAction(CtaAction action, bool isPrimary)
    {
        bool confirmed = false;
        if (string.IsNullOrEmpty(action.Href))
        {
            if (isPrimary)
            {
                confirmed = !_primaryConfirmed.Peek();
                _primaryConfirmed.Value = confirmed;
            }
            else
            {
                confirmed = !_secondaryConfirmed.Peek();
                _secondaryConfirmed.Value = confirmed;
            }
        }
        OnActionInvoked?.Invoke(new CtaActionEventArgs(action, isPrimary, confirmed));
    }

    /// <summary>Joins the wide classes with the ones for narrow containers; <see cref="CompactLayout"/> forces the narrow ones.</summary>
    private string Responsive(string wide, string narrow, string container) =>
        CompactLayout ? narrow : $"{wide} {container}";

    private Node BuildActionButton(CtaAction action, bool isPrimary, bool compactSize)
    {
        bool confirmed = isPrimary ? _primaryConfirmed.Value : _secondaryConfirmed.Value;
        var kids = new NodeList();
        if (confirmed)
        {
            kids.Add(BlockParts.Glyph(ArcIcons.Check, "size-4 shrink-0"));
            kids.Add(new UIText(action.ConfirmedLabel ?? action.Label));
        }
        else
        {
            kids.Add(new UIText(action.Label));
            if (isPrimary)
                kids.Add(BlockParts.Glyph(ArcIcons.ArrowRight, "size-4 shrink-0 transition-transform duration-[160ms] group-hover:translate-x-[3px]"));
        }
        return new Button
        {
            Variant = isPrimary ? ButtonVariant.Primary : ButtonVariant.Secondary,
            Size = compactSize ? ControlSize.Small : ControlSize.Large,
            Class = compactSize ? "group" : Responsive("group", "group w-full", "@max-[560px]:w-full"),
            OnClick = _ => HandleAction(action, isPrimary),
            Children = kids,
        };
    }

    private Node BuildActions(string wide, string margin)
    {
        var secondary = EffectiveSecondary();
        var kids = new NodeList { BuildActionButton(EffectivePrimary(), isPrimary: true, compactSize: false) };
        if (IsSecondaryActionVisible && !string.IsNullOrEmpty(secondary.Label))
            kids.Add(BuildActionButton(secondary, isPrimary: false, compactSize: false));
        return new Div
        {
            Class = BlockParts.Cn(margin, Responsive(wide, "flex w-full flex-col gap-3", "@max-[560px]:w-full @max-[560px]:flex-col")),
            Children = kids,
        };
    }

    private Node BuildTitle(string? extra) => new UIText(DisplayTitle())
    {
        Class = BlockParts.Cn(
            CompactLayout ? "text-[30px]" : "text-[clamp(1.875rem,calc(1rem+3.4cqi),3.25rem)]",
            "leading-[1.1] font-medium tracking-[-0.03em] text-balance text-foreground whitespace-normal",
            extra),
    };

    private Node BuildDescription(string? extra) => new UIText(DisplayDescription())
    {
        Class = BlockParts.Cn(
            Responsive("text-lg", "text-base", "@max-[560px]:text-base"),
            "leading-[1.4] text-secondary whitespace-normal",
            extra),
    };

    private Node BuildSetupCard()
    {
        var steps = EffectiveSetupSteps();
        while (_steps.Count < steps.Count) _steps.Add(new StepView());

        var rows = new NodeList(steps.Count);
        for (int i = 0; i < steps.Count; i++)
        {
            var step = _steps[i];
            var rowKids = new NodeList
            {
                new Div { Ref = step.Highlight, Class = "pointer-events-none absolute inset-0 rounded-[14px] bg-surface-muted" },
                new Div
                {
                    Class = "relative size-5 shrink-0",
                    Children =
                    [
                        new Div { Ref = step.Dashed, Class = "absolute inset-0 rounded-full border-[1.5px] border-dashed border-border-strong" },
                        new Div { Ref = step.Ring, Class = "absolute inset-0 rounded-full border-[1.5px] border-muted" },
                        new Div { Ref = step.Disc, Class = "absolute inset-0 rounded-full bg-success" },
                        new Div
                        {
                            Ref = step.Check,
                            Class = "absolute inset-0 flex items-center justify-center text-background",
                            Children = [BlockParts.Glyph(ArcIcons.Check, "size-3")],
                        },
                    ],
                },
                new Div
                {
                    Class = "relative min-w-0 text-sm",
                    Children =
                    [
                        new UIText(steps[i]) { Class = "truncate text-muted" },
                        new Div { Ref = step.Label, Class = "absolute inset-0", Children = [new UIText(steps[i]) { Class = "truncate text-foreground" }] },
                    ],
                },
            };
            if (i == steps.Count - 1 && ShowFaces)
            {
                rowKids.Add(new Div
                {
                    Class = "ml-auto",
                    Children = [SiteArtwork.BuildFaceStack(4, FaceCount, 22, 6, "border-surface-raised", _faceRefs)],
                });
            }
            rows.Add(new Div { Class = "relative flex min-h-[44px] items-center gap-3 px-2.5", Children = rowKids });
        }

        string initial = string.IsNullOrEmpty(SetupWorkspace) ? "N" : SetupWorkspace[..1].ToUpperInvariant();
        var card = new Div
        {
            Ref = _setupRef,
            Class = "w-full max-w-[360px] overflow-hidden rounded-panel border border-border bg-surface-raised shadow-raised flex flex-col",
            Children =
            [
                new Div
                {
                    Class = "px-[18px] pt-4 pb-3.5 flex items-center gap-2.5",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex size-7 shrink-0 items-center justify-center rounded-[8px] bg-foreground text-background text-sm font-medium",
                            Children = [new UIText(initial)],
                        },
                        new UIText(SetupWorkspace) { Class = "text-sm font-medium text-foreground flex-1 min-w-0 truncate" },
                        new Div
                        {
                            Class = "relative shrink-0 text-xs",
                            Children =
                            [
                                new Div { Ref = _pendingRef, Children = [new UIText("Setting up") { Class = "text-muted whitespace-nowrap" }] },
                                new Div { Ref = _readyRef, Class = "absolute right-0 top-0", Children = [new UIText("Ready") { Class = "font-medium text-success whitespace-nowrap" }] },
                            ],
                        },
                    ],
                },
                new Div
                {
                    Class = "mx-[18px] h-[2px] rounded-[1px] bg-border overflow-hidden",
                    Children = [new Div { Ref = _progressRef, Class = "h-full w-full bg-success" }],
                },
                new Div { Class = "px-2 pt-2.5 pb-3 flex flex-col gap-0.5", Children = rows },
            ],
        };
        card.Attributes["aria-hidden"] = "true"; // an illustration, as in Arc
        return card;
    }

    private Node BuildBanner()
    {
        var actions = new NodeList { BuildActionButton(EffectivePrimary(), isPrimary: true, compactSize: true) };
        if (IsDismissible)
        {
            var dismiss = new UIButton
            {
                Class = "border-0 bg-transparent inline-flex items-center justify-center size-9 rounded-full text-muted hover:bg-surface-muted hover:text-foreground active:scale-[0.94] cursor-pointer transition duration-[160ms] shrink-0",
                OnClick = _ => Dismiss(),
                Children = [BlockParts.Glyph(ArcIcons.X, "size-4")],
            };
            dismiss.Attributes["type"] = "button";
            dismiss.Attributes["aria-label"] = "Dismiss";
            actions.Add(dismiss);
        }
        return new Div
        {
            Key = "banner",
            Ref = _bannerRef,
            Class = "w-full overflow-hidden",
            Children =
            [
                // The query container sits inside the collapsing box: its size stays put, so closing does not evaluate queries again
                new Div { Class = "@container w-full", Children = [
                new Div
                {
                    Class = Responsive("mx-auto max-w-[1184px] px-8 py-6", "mx-auto max-w-[1184px] p-4", "@max-[560px]:p-4"),
                    Children =
                    [
                        new Div
                        {
                            Class = Responsive(
                                "rounded-[20px] border border-border bg-surface py-2.5 pr-2.5 pl-5 flex items-center justify-between gap-4",
                                "rounded-[20px] border border-border bg-surface p-4 flex flex-col items-start gap-4",
                                "@max-[560px]:flex-col @max-[560px]:items-start @max-[560px]:p-4"),
                            Children =
                            [
                                new Div
                                {
                                    Class = "flex flex-wrap items-baseline gap-x-2 gap-y-0.5 min-w-0 text-sm leading-[1.4]",
                                    Children =
                                    [
                                        new UIText(DisplayTitle()) { Class = "font-medium text-foreground" },
                                        new UIText(DisplayDescription()) { Class = "text-secondary whitespace-normal" },
                                    ],
                                },
                                new Div
                                {
                                    Class = Responsive(
                                        "flex shrink-0 items-center gap-1",
                                        "flex w-full items-center justify-between gap-1",
                                        "@max-[560px]:w-full @max-[560px]:justify-between"),
                                    Children = actions,
                                },
                            ],
                        },
                    ],
                },
                ] },
            ],
        };
    }

    private Node BuildSplit()
    {
        UseEffect(() =>
        {
            if (_stageSeen || !Animates) { _stageSeen = true; _stage.Jump(1); }
            else _stageView.Attach(Root);
            ApplyStage();
            if (Visual is null)
            {
                if (_setupStarted) ApplySetup();
                else
                {
                    SetCompleted(0, animate: false);
                    if (Animates) _setupView.Attach(Root);
                    else StartSetupTimeline();
                }
            }
            return null;
        }, BuildCount);

        var points = EffectivePoints();
        var pointNodes = new NodeList(points.Count);
        for (int i = 0; i < points.Count; i++)
        {
            pointNodes.Add(new Div
            {
                Class = "flex items-center gap-3",
                Children =
                [
                    BlockParts.Glyph(ArcIcons.Check, "size-4 text-success shrink-0"),
                    new UIText(points[i]) { Class = "text-sm text-secondary" },
                ],
            });
        }

        var copy = new NodeList { BuildTitle(null), BuildDescription(null) };
        if (points.Count > 0) copy.Add(new Div { Class = "mt-2 flex flex-col gap-2", Children = pointNodes });
        copy.Add(BuildActions("flex flex-wrap items-center gap-3", "mt-4"));

        return new Div
        {
            Key = "split",
            Class = Responsive(
                "mx-auto grid max-w-[1120px] grid-cols-2 items-center gap-16 px-8 py-24",
                "mx-auto grid max-w-[1120px] grid-cols-1 gap-10 px-4 py-12",
                "@max-[860px]:grid-cols-1 @max-[860px]:gap-10 @max-[860px]:py-16 @max-[560px]:px-4 @max-[560px]:py-12"),
            Children =
            [
                new Div { Class = "flex min-w-0 flex-col items-start gap-4 text-left", Children = copy },
                new Div
                {
                    Ref = _stageRef,
                    Class = BlockParts.Cn(
                        "flex min-w-0 items-center justify-center border border-border bg-[color-mix(in_oklab,var(--arc-surface-muted)_55%,var(--arc-surface))]",
                        Responsive(
                            "min-h-[380px] rounded-surface p-8",
                            "min-h-[320px] rounded-[28px] p-5",
                            "@max-[860px]:min-h-[320px] @max-[560px]:rounded-[28px] @max-[560px]:p-5")),
                    Children = [Visual ?? BuildSetupCard()],
                },
            ],
        };
    }

    private Node BuildCentered()
    {
        var card = new NodeList
        {
            BuildTitle("max-w-[18ch] text-center"),
            BuildDescription("max-w-[34rem] text-center"),
            BuildActions("flex flex-wrap items-center justify-center gap-3", "mt-4"),
        };
        if (ShowFaces || !string.IsNullOrEmpty(Note))
        {
            var note = new NodeList();
            if (ShowFaces) note.Add(SiteArtwork.BuildFaceStack(0, 4));
            if (!string.IsNullOrEmpty(Note)) note.Add(new UIText(Note) { Class = "text-sm text-muted" });
            card.Add(new Div { Class = "mt-3 flex flex-wrap items-center justify-center gap-3", Children = note });
        }
        return new Div
        {
            Key = "centered",
            Class = Responsive("mx-auto max-w-[1120px] px-8 py-16", "mx-auto max-w-[1120px] px-4 py-10", "@max-[560px]:px-4 @max-[560px]:py-10"),
            Children =
            [
                new Div
                {
                    Class = BlockParts.Cn(
                        "flex flex-col items-center gap-4 border border-border text-center bg-[color-mix(in_oklab,var(--arc-surface-muted)_45%,var(--arc-surface))]",
                        Responsive("rounded-surface px-8 py-24", "rounded-[28px] px-5 py-16", "@max-[560px]:rounded-[28px] @max-[560px]:px-5 @max-[560px]:py-16")),
                    Children = card,
                },
            ],
        };
    }

    protected override Node Build()
    {
        BuildCount++;
        bool open = _isOpen.Value;
        var root = new Div
        {
            Class = BlockParts.Cn(Variant != CtaVariant.Banner ? "@container w-full bg-background" : open ? "w-full bg-background" : null, Class),
            Children = Variant switch
            {
                CtaVariant.Banner => open ? [BuildBanner()] : [],
                CtaVariant.Split => [BuildSplit()],
                _ => [BuildCentered()],
            },
        };
        root.Attributes["data-slot"] = "arc-block-cta-section";
        if (Rest is not null) foreach (var kv in Rest) root.Attributes[kv.Key] = kv.Value?.ToString() ?? "";
        return root;
    }
}
