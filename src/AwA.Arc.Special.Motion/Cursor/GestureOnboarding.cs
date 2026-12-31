using System;
using System.Collections.Generic;
using System.Globalization;
using AwA.Arc;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Platform;
using AwAUI.Svg;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special;

/// <summary>Interactive gesture practiced in a <see cref="GestureOnboardingStep"/>.</summary>
public enum GestureKind
{
    /// <summary>Swipe an inbox message row horizontally past the threshold to reveal and trigger Archive.</summary>
    Swipe,

    /// <summary>Press and hold a target while a radial ring fills to open a peek preview and quick actions.</summary>
    PressAndHold,

    /// <summary>Double tap a media card to pop a springy heart burst at the tap point and like the post.</summary>
    DoubleTap,

    /// <summary>Pull an activity feed downward with rubber-band resistance to spin the indicator and load a new row.</summary>
    PullToRefresh,
}

/// <summary>One interactive onboarding slide for <see cref="GestureOnboarding"/>.</summary>
public sealed record GestureOnboardingStep(
    string Id,
    GestureKind Gesture,
    string Title,
    string Description,
    string Hint,
    string CompletedLabel,
    string? Label = null)
{
    /// <summary>Whether this step can be selected and practiced (default <see langword="true"/>).</summary>
    public bool IsEnabled { get; init; } = true;

    /// <summary>Whether this step is shown in the carousel (default <see langword="true"/>).</summary>
    public bool IsVisible { get; init; } = true;

    internal string EffectiveLabel => string.IsNullOrWhiteSpace(Label) ? Title : Label;

    internal string EffectiveCompletedLabel => string.IsNullOrWhiteSpace(CompletedLabel) ? "Done" : CompletedLabel;
}

/// <summary>
/// An interactive gesture-teaching onboarding carousel matching official Arc <c>GestureOnboarding</c> 1:1.
/// Each slide pairs a live 10:9 mini-interface (inbox swipe, photo album press-and-hold peek, media post double-tap
/// heart burst, and activity pull-to-refresh) with a translucent animated hand coach, floating done pill, smooth
/// progress ring, labelled step list (wide) / expanding dot strip (compact), and full keyboard &amp; reduced-motion support.
/// </summary>
public sealed partial class GestureOnboarding : Component
{
    private static readonly TimeSpan s_frameTick = TimeSpan.FromMilliseconds(16);

    private static readonly GestureOnboardingStep[] s_defaultSteps =
    [
        new("swipe", GestureKind.Swipe, "Swipe to archive",
            "Drag a message left past the threshold to tuck it out of your inbox and let the list close up cleanly.",
            "Swipe the unread message left", "Archived", "Swipe"),
        new("press-and-hold", GestureKind.PressAndHold, "Press and hold to peek",
            "Hold down on an item until the ring fills to lift a quick preview and reveal contextual actions.",
            "Press and hold the highlighted photo", "Peek opened", "Press & hold"),
        new("double-tap", GestureKind.DoubleTap, "Double tap to like",
            "Tap twice anywhere on a post to drop a quick reaction without reaching for the toolbar.",
            "Double tap the photo card", "Liked", "Double tap"),
        new("pull-to-refresh", GestureKind.PullToRefresh, "Pull to refresh",
            "Drag the feed downward until the indicator turns active, then release to pull in the latest updates.",
            "Pull the activity feed down", "Refreshed", "Pull to refresh"),
    ];

    private readonly Ref<Element> _rootRef = new();
    private readonly Ref<Element> _stageRef = new();
    private readonly Ref<Element> _progressRingRef = new();
    private readonly Ref<Element> _summaryGlyphRef = new();

    private readonly State<int> _currentIndex = new(0);
    private readonly State<bool> _tourCompleted = new(false);
    private readonly State<int> _doneVersion = new(0);
    private readonly State<bool> _detectedCompact = new(false);

    private readonly HashSet<string> _doneIds = new(StringComparer.Ordinal);
    private readonly GestureOnboardingSimulation _sim = new();
    private readonly GestureOnboardingStageRenderer _renderer = new();

    private IDisposable? _loopTimer;
    private DemoViewport? _viewport;
    private Action? _loopTickDelegate;
    private IDisposable? _advanceTimer;
    private bool _syncedOnce;
    private bool _readyFired;
    private int _announceCount;
    private string _lastAnnouncement = string.Empty;

    /// <summary>Optional custom slides; defaults to the four curated gesture steps.</summary>
    public IReadOnlyList<GestureOnboardingStep>? Steps { get; set; }

    /// <summary>Optional controlled active slide index.</summary>
    public int? CurrentIndex { get; set; }

    /// <summary>Optional controlled completion state.</summary>
    public bool? IsCompleted { get; set; }

    /// <summary>Whether completing a step automatically advances to the next slide after 1.3 s (default true).</summary>
    public bool AutoAdvance { get; set; } = true;

    /// <summary>Whether to show the Skip control on incomplete slides (default true).</summary>
    public bool ShowSkip { get; set; } = true;

    /// <summary>Whether to show the step list / progress dots and completion ring (default true).</summary>
    public bool ShowProgress { get; set; } = true;

    /// <summary>How long the animated coach waits before reappearing after user interaction stops (default 2.4 s).</summary>
    public TimeSpan CoachDelay { get; set; } = GestureOnboardingTokens.DefaultCoachDelay;

    /// <summary>Speed multiplier of the animated coach hint; 0 holds the coach in its canonical key pose (default 1.0).</summary>
    public double Speed { get; set; } = 1.0;

    /// <summary>Holds the animated coach in its canonical key pose while keeping all interactive gestures active.</summary>
    public bool IsPaused { get; set; }

    /// <summary>Optional accent color overriding ripples, trail, rings, archive tray, heart burst and completion marks.</summary>
    public Color? AccentColor { get; set; }

    /// <summary>Optional motion level override (defaults to <see cref="ArcThemeManager.MotionLevel"/>).</summary>
    public ArcMotionLevel? MotionLevel { get; set; }

    /// <summary>Optional layout mode override (when null, automatically switches to compact below 600 px).</summary>
    public bool? Compact { get; set; }

    /// <summary>Accessible name for the onboarding carousel.</summary>
    public string Label { get; set; } = "Gesture onboarding";

    /// <summary>Invoked whenever an individual gesture step is completed.</summary>
    public Action<GestureOnboardingStep, int>? OnStepCompleted { get; set; }

    /// <summary>Invoked when the entire tour finishes.</summary>
    public Action? OnCompleted { get; set; }

    /// <summary>Invoked when the user skips a step via the Skip button or Escape key.</summary>
    public Action? OnSkipped { get; set; }

    /// <summary>Invoked when the active slide index changes.</summary>
    public Action<int>? OnSelectionChanged { get; set; }

    /// <summary>Invoked once when the component mounts, passing this instance for programmatic control.</summary>
    public Action<GestureOnboarding>? OnReady { get; set; }

    /// <summary>Additional Tailwind classes merged onto the root container.</summary>
    public string? Class { get; set; }

    /// <summary>Optional inline CSS style appended to the root container.</summary>
    public string? Style { get; set; }

    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    /// <summary>Creates the four default gesture onboarding slides.</summary>
    public static IReadOnlyList<GestureOnboardingStep> CreateDefaultSteps() => s_defaultSteps;

    internal GestureOnboardingSimulation Simulation => _sim;
    internal string LastAnnouncement => _lastAnnouncement;

    private IReadOnlyList<GestureOnboardingStep> EffectiveSteps =>
        Steps is { Count: > 0 } custom ? custom : s_defaultSteps;

    private ArcMotionLevel EffectiveMotionLevel =>
        MotionLevel ?? ArcThemeManager.Peek().MotionLevel;

    private bool IsFullMotion =>
        !IsPaused && EffectiveMotionLevel == ArcMotionLevel.Full;

    private bool CoachAnimates =>
        IsFullMotion && !double.IsNaN(Speed) && Speed > 0.0;

    private int ResolvedIndex(IReadOnlyList<GestureOnboardingStep> steps) =>
        steps.Count == 0 ? 0 : Math.Clamp(CurrentIndex ?? _currentIndex.Peek(), 0, steps.Count - 1);

    private bool ResolvedCompleted() => IsCompleted ?? _tourCompleted.Peek();

    /// <summary>Advances to the next visible enabled slide, or enters the completion summary after the final slide.</summary>
    public void Next()
    {
        StopAutoAdvance();
        var steps = EffectiveSteps;
        if (steps.Count == 0)
        {
            CompleteTour();
            return;
        }
        if (ResolvedCompleted())
        {
            return;
        }
        int cur = ResolvedIndex(steps);
        int nextIdx = FindNextStepIndex(steps, cur, direction: 1);
        if (nextIdx >= 0)
        {
            SelectStep(steps, nextIdx);
        }
        else
        {
            CompleteTour();
        }
    }

    /// <summary>Moves to the previous visible enabled slide, or returns from the completion summary to the last slide.</summary>
    public void Previous()
    {
        StopAutoAdvance();
        var steps = EffectiveSteps;
        if (steps.Count == 0) return;

        if (ResolvedCompleted())
        {
            int last = FindNextStepIndex(steps, steps.Count, direction: -1);
            _tourCompleted.Value = false;
            if (last >= 0 && last != ResolvedIndex(steps))
            {
                SelectStep(steps, last);
            }
            else
            {
                SyncSimulation(snap: false);
                KickLoop();
            }
            return;
        }

        int prevIdx = FindNextStepIndex(steps, ResolvedIndex(steps), direction: -1);
        if (prevIdx >= 0)
        {
            SelectStep(steps, prevIdx);
        }
    }

    /// <summary>Navigates directly to the slide at <paramref name="index"/>.</summary>
    public void GoTo(int index)
    {
        StopAutoAdvance();
        var steps = EffectiveSteps;
        if (steps.Count == 0) return;

        int clamped = Math.Clamp(index, 0, steps.Count - 1);
        if (!steps[clamped].IsEnabled) return;

        if (_tourCompleted.Peek())
        {
            _tourCompleted.Value = false;
        }
        SelectStep(steps, clamped);
    }

    /// <summary>Completes the currently active step, plays its success state, and triggers auto-advance when enabled.</summary>
    public void CompleteCurrentStep()
    {
        var steps = EffectiveSteps;
        if (ResolvedCompleted() || steps.Count == 0) return;
        int idx = ResolvedIndex(steps);
        var step = steps[idx];
        if (!step.IsEnabled) return;

        _sim.TriggerCurrentStepSuccess(IsFullMotion);
        MarkStepCompleted(steps, idx, step);
        KickLoop();
    }

    /// <summary>Skips the current slide, raising <see cref="OnSkipped"/> and advancing to the next slide or summary.</summary>
    public void Skip()
    {
        if (ResolvedCompleted()) return;
        StopAutoAdvance();
        OnSkipped?.Invoke();
        var steps = EffectiveSteps;
        int nextIdx = FindNextStepIndex(steps, ResolvedIndex(steps), direction: 1);
        if (nextIdx >= 0)
        {
            SelectStep(steps, nextIdx);
        }
        else
        {
            CompleteTour();
        }
    }

    /// <summary>Resets all steps, live practice stages and completion state, returning to the first slide.</summary>
    public void Reset()
    {
        StopAutoAdvance();
        _doneIds.Clear();
        _sim.ResetAll(CoachAnimates);
        var steps = EffectiveSteps;
        int first = FindNextStepIndex(steps, -1, direction: 1);
        int target = first >= 0 ? first : 0;
        _tourCompleted.Value = false;
        _currentIndex.Value = target;
        _doneVersion.Update(v => v + 1);
        SyncSimulation(snap: false);
        AnnounceCurrentSlide(steps, target);
        KickLoop();
    }

    internal void StepSimulation(double seconds)
    {
        _sim.Step(seconds, IsFullMotion, CoachAnimates, SafeSpeed(), SafeCoachDelay(), OnStageGestureCompleted);
        InvalidateVisuals();
    }

    protected override void OnUnmount()
    {
        StopLoop();
        StopAutoAdvance();
    }

    protected override Node Build()
    {
        _ = _doneVersion.Value;
        var tokens = ArcThemeManager.Tokens;
        var steps = EffectiveSteps;
        bool completed = IsCompleted ?? _tourCompleted.Value;
        int rawIndex = CurrentIndex ?? _currentIndex.Value;
        int idx = steps.Count == 0 ? 0 : Math.Clamp(rawIndex, 0, steps.Count - 1);

        if (!_readyFired)
        {
            _readyFired = true;
            OnReady?.Invoke(this);
        }

        bool compact = ResolveCompact();
        var visible = VisibleStepsWithIndices(steps);
        int activeVisibleIndex = FindVisibleIndex(visible, idx);
        var currentStep = !completed && activeVisibleIndex >= 0 && activeVisibleIndex < visible.Count
            ? visible[activeVisibleIndex].Step
            : null;
        bool stepDone = !completed && currentStep is not null && _doneIds.Contains(currentStep.Id);

        SyncSimulation(steps, visible, activeVisibleIndex, completed, snap: !_syncedOnce);
        _syncedOnce = true;

        if (_sim.NeedsLoop(IsFullMotion, CoachAnimates))
        {
            EnsureLoop();
        }

        Color accent = GestureOnboardingTokens.ResolveAccent(tokens, AccentColor);
        Color onAccent = GestureOnboardingTokens.ResolveOnAccent(tokens, AccentColor);
        Color stageBg = GestureOnboardingTokens.StageBackground(tokens);
        Color stageHighlight = GestureOnboardingTokens.StageHighlightColor(tokens);
        Color donePillBg = GestureOnboardingTokens.DonePillBackground(tokens);
        Color stepActiveBg = GestureOnboardingTokens.StepActiveBackground(tokens);
        Color accentSubtle = Oklch.WithAlpha(accent, tokens.IsDark ? 0.22 : 0.13);

        // --- Stage Surface (10:9 interactive practice canvas) -------------------------------------------------------
        var stageSurface = new DrawingSurface(ctx =>
        {
            _renderer.RenderStage(ctx.DrawingContext, ctx.ContentBox, ctx.TextEngine, _sim, ArcThemeManager.PeekTokens(), AccentColor);
        })
        {
            Ref = _stageRef,
            Measure = static ctx =>
            {
                const float aspect = (float)GestureOnboardingTokens.StageAspect;
                float w = float.IsFinite(ctx.AvailableWidth) && ctx.AvailableWidth > 0f
                    ? ctx.AvailableWidth
                    : (float)GestureOnboardingTokens.DesignWidth;
                float h = w / aspect;
                if (float.IsFinite(ctx.AvailableHeight) && ctx.AvailableHeight > 0f && h > ctx.AvailableHeight)
                {
                    h = ctx.AvailableHeight;
                    w = h * aspect;
                }
                return new Size(w, h);
            },
            OnContentBoxChanged = (_, _) => CheckResponsiveWidth(),
            TabIndex = 0,
            Role = Role.Button,
            AriaLabel = BuildStageAriaName(currentStep, activeVisibleIndex, visible.Count, completed),
            Class = "block w-full select-none outline-none focus-visible:ring-2 focus-visible:ring-focus-ring rounded-[16px] cursor-grab active:cursor-grabbing",
            OnPointerDown = OnStagePointerDown,
            OnPointerMove = OnStagePointerMove,
            OnPointerUp = OnStagePointerUp,
            OnPointerCancel = OnStagePointerCancel,
            OnKeyDown = OnStageKeyDown,
            OnKeyUp = OnStageKeyUp,
            OnBlur = _ =>
            {
                _sim.HandleStageFocusLost();
                KickLoop();
            },
        };
        stageSurface.Attributes["data-slot"] = "arc-gesture-onboarding-stage";
        stageSurface.Attributes["data-gesture"] = currentStep?.Gesture.ToString() ?? "Summary";

        var stageFrameChildren = new NodeList { stageSurface };

        // Celebratory floating done check pill over top-center of stage when current step completes
        if (stepDone && currentStep is not null)
        {
            string donePillShadow = tokens.IsDark
                ? FormattableString.Invariant($"0 0 0 1px {ArcSpecialParts.CssColor(tokens.Border)}, 0 10px 26px rgba(0,0,0,0.37)")
                : FormattableString.Invariant($"0 0 0 1px {ArcSpecialParts.CssColor(tokens.Border)}, 0 8px 24px rgba(0,0,0,0.10), 0 2px 6px rgba(0,0,0,0.05)");

            var donePill = new Div
            {
                Class = "pointer-events-none absolute top-3 left-1/2 -translate-x-1/2 inline-flex items-center gap-1.5 rounded-pill",
                Style = FormattableString.Invariant(
                    $"padding:6px 12px;background:{ArcSpecialParts.CssColor(donePillBg)};box-shadow:{donePillShadow};"),
                Children =
                [
                    new Div
                    {
                        Style = FormattableString.Invariant($"color:{ArcSpecialParts.CssColor(accent)};display:inline-flex;align-items:center;"),
                        Children = [ArcSpecialParts.Glyph(ArcIcons.Check, "size-3.5 pointer-events-none")],
                    },
                    new UIText(currentStep.EffectiveCompletedLabel)
                    {
                        Class = "font-medium text-foreground",
                        Style = "font-size:13px;line-height:16px;",
                    },
                ],
            };
            donePill.Attributes["data-slot"] = "arc-gesture-onboarding-done-pill";
            stageFrameChildren.Add(donePill);
        }

        string stageFrameStyle = FormattableString.Invariant(
            $"background:{ArcSpecialParts.CssColor(stageBg)};border:1px solid {ArcSpecialParts.CssColor(tokens.BorderSubtle)};border-radius:{(tokens.RadiusSurface <= 0.01 ? 0 : 16)}px;box-shadow:inset 0 1px 0 0 {ArcSpecialParts.CssColor(stageHighlight)};");

        var stageFrame = new Div
        {
            Class = "relative overflow-hidden w-full self-center",
            Style = stageFrameStyle,
            Children = stageFrameChildren,
        };
        stageFrame.Attributes["data-slot"] = "arc-gesture-onboarding-stage-frame";

        // --- Right / Bottom Copy Column ----------------------------------------------------------------------------
        var (doneCount, totalCount) = CompletionCounts(visible);
        string eyebrowText = completed
            ? "COMPLETE"
            : FormattableString.Invariant($"STEP {activeVisibleIndex + 1} OF {Math.Max(1, visible.Count)}");

        var eyebrowRowChildren = new NodeList
        {
            new UIText(eyebrowText)
            {
                Class = "font-medium text-muted uppercase",
                Style = "font-size:12px;letter-spacing:0.8px;font-variant-numeric:tabular-nums;",
            },
        };
        ((ElementNode)eyebrowRowChildren[0]).Attributes["data-slot"] = "arc-gesture-onboarding-eyebrow";

        if (ShowProgress)
        {
            var ringSurface = new DrawingSurface(ctx =>
            {
                GestureOnboardingStageRenderer.RenderProgressRing(ctx.DrawingContext, ctx.ContentBox, _sim.ProgressRingValue, ArcThemeManager.PeekTokens(), AccentColor);
            })
            {
                Ref = _progressRingRef,
                Width = 20f,
                Height = 20f,
                Class = "block shrink-0 pointer-events-none",
                Style = "width:20px;height:20px;",
            };
            ringSurface.Attributes["data-slot"] = "arc-gesture-onboarding-progress-ring";
            eyebrowRowChildren.Add(ringSurface);
        }

        var topStack = new NodeList
        {
            new Div
            {
                Class = "flex items-center justify-between gap-2 w-full",
                Children = eyebrowRowChildren,
            },
        };

        if (completed)
        {
            var summaryCheckSurface = new DrawingSurface(ctx =>
            {
                GestureOnboardingStageRenderer.RenderSummaryCheckGlyph(ctx.DrawingContext, ctx.ContentBox, _sim.SummaryGlyphProgress, ArcThemeManager.PeekTokens(), AccentColor);
            })
            {
                Ref = _summaryGlyphRef,
                Width = 20f,
                Height = 20f,
                Class = "block pointer-events-none",
                Style = "width:20px;height:20px;",
            };
            var emblem = new Div
            {
                Class = "flex items-center justify-center rounded-pill shrink-0",
                Style = FormattableString.Invariant($"width:40px;height:40px;background:{ArcSpecialParts.CssColor(accentSubtle)};"),
                Children = [summaryCheckSurface],
            };
            emblem.Attributes["data-slot"] = "arc-gesture-onboarding-summary-emblem";
            topStack.Add(emblem);
        }

        string titleText = completed ? "You're all set" : (currentStep?.Title ?? string.Empty);
        var titleNode = new UIText(titleText)
        {
            Class = "font-semibold text-foreground",
            Style = FormattableString.Invariant(
                $"font-size:{(compact ? GestureOnboardingTokens.TitleFontSizeCompact : GestureOnboardingTokens.TitleFontSize):0}px;letter-spacing:{GestureOnboardingTokens.TitleLetterSpacing:0.##}px;line-height:1.25;"),
        };
        titleNode.Attributes["data-slot"] = "arc-gesture-onboarding-title";
        topStack.Add(titleNode);

        string descText = completed
            ? FormattableString.Invariant($"You practiced {doneCount} of {totalCount} gestures. Jump to any slide or replay the tour anytime.")
            : (currentStep?.Description ?? string.Empty);
        var descNode = new UIText(descText)
        {
            Class = "text-secondary",
            Style = "font-size:14px;line-height:20px;",
        };
        descNode.Attributes["data-slot"] = "arc-gesture-onboarding-description";
        topStack.Add(descNode);

        if (!completed && currentStep is not null)
        {
            var promptIcon = stepDone ? ArcIcons.Check : GlyphFor(currentStep.Gesture);
            string promptText = stepDone ? currentStep.EffectiveCompletedLabel : currentStep.Hint;
            string promptStyle = stepDone
                ? FormattableString.Invariant(
                    $"padding:6px 10px;background:{ArcSpecialParts.CssColor(accentSubtle)};border:1px solid {ArcSpecialParts.CssColor(accent)};")
                : FormattableString.Invariant(
                    $"padding:6px 10px;background:{ArcSpecialParts.CssColor(tokens.SurfaceMuted)};border:1px solid {ArcSpecialParts.CssColor(tokens.BorderSubtle)};");
            string promptTextColor = stepDone ? ArcSpecialParts.CssColor(accent) : ArcSpecialParts.CssColor(tokens.Foreground);

            var promptBadge = new Div
            {
                Class = "inline-flex items-center gap-1.5 self-start rounded-pill",
                Style = promptStyle,
                Children =
                [
                    new Div
                    {
                        Style = FormattableString.Invariant($"color:{ArcSpecialParts.CssColor(accent)};display:inline-flex;align-items:center;"),
                        Children = [ArcSpecialParts.Glyph(promptIcon, "size-3.5 shrink-0 pointer-events-none")],
                    },
                    new UIText(promptText)
                    {
                        Class = "font-medium",
                        Style = FormattableString.Invariant($"font-size:13px;line-height:17px;color:{promptTextColor};"),
                    },
                ],
            };
            promptBadge.Attributes["data-slot"] = "arc-gesture-onboarding-prompt";
            topStack.Add(promptBadge);
        }

        // --- Middle: Step List (wide) or Dot Tabs (compact) ---------------------------------------------------------
        Node? stepSection = null;
        if (ShowProgress && visible.Count > 0)
        {
            var stepItems = new NodeList(visible.Count);
            for (int i = 0; i < visible.Count; i++)
            {
                int capturedStepIndex = visible[i].Index;
                int capturedVisiblePos = i;
                var s = visible[i].Step;
                bool isActive = !completed && capturedStepIndex == idx;
                bool isDone = _doneIds.Contains(s.Id);

                if (compact)
                {
                    float dotW = isActive ? GestureOnboardingTokens.ActiveDotWidth : (isDone ? 16f : GestureOnboardingTokens.DotSize);
                    float dotH = isDone ? 16f : GestureOnboardingTokens.DotSize;
                    Color dotBg = (isActive || isDone) ? accent : tokens.BorderStrong;

                    var dotFace = new Div
                    {
                        Class = "flex items-center justify-center rounded-pill",
                        Style = FormattableString.Invariant(
                            $"width:{dotW:0}px;height:{dotH:0}px;background:{ArcSpecialParts.CssColor(dotBg)};color:{ArcSpecialParts.CssColor(onAccent)};"),
                        Children = isDone ? [ArcSpecialParts.Glyph(ArcIcons.Check, "size-2.5 pointer-events-none")] : [],
                    };

                    var dotBtn = new UIButton
                    {
                        Key = s.Id,
                        Disabled = !s.IsEnabled,
                        Role = Role.Tab,
                        AriaLabel = BuildTabAriaName(i, visible.Count, s, isDone),
                        Class = "inline-flex items-center justify-center bg-transparent p-0 cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring disabled:opacity-45 disabled:cursor-default",
                        Style = "min-width:16px;min-height:18px;",
                        OnClick = _ => GoTo(capturedStepIndex),
                        OnKeyDown = e => OnStepStripKeyDown(e, visible, capturedVisiblePos),
                        Children = [dotFace],
                    };
                    dotBtn.Attributes["type"] = "button";
                    dotBtn.Attributes["aria-selected"] = isActive ? "true" : "false";
                    dotBtn.Attributes["data-slot"] = "arc-gesture-onboarding-step";
                    dotBtn.Attributes["data-active"] = isActive ? "true" : "false";
                    dotBtn.Attributes["data-done"] = isDone ? "true" : "false";
                    stepItems.Add(dotBtn);
                }
                else
                {
                    Color badgeBg = isDone ? accent : tokens.SurfaceMuted;
                    Color badgeBorder = (isDone || isActive) ? accent : tokens.Border;
                    Color badgeFg = isDone ? onAccent : (isActive ? accent : tokens.TextSecondary);

                    var badge = new Div
                    {
                        Class = "flex items-center justify-center rounded-pill shrink-0",
                        Style = FormattableString.Invariant(
                            $"width:22px;height:22px;background:{ArcSpecialParts.CssColor(badgeBg)};border:1px solid {ArcSpecialParts.CssColor(badgeBorder)};color:{ArcSpecialParts.CssColor(badgeFg)};"),
                        Children = isDone
                            ? [ArcSpecialParts.Glyph(ArcIcons.Check, "size-3 pointer-events-none")]
                            : [new UIText((i + 1).ToString(CultureInfo.InvariantCulture)) { Style = "font-size:11px;font-weight:600;font-variant-numeric:tabular-nums;" }],
                    };

                    string rowBg = isActive ? ArcSpecialParts.CssColor(stepActiveBg) : "transparent";
                    string labelColor = isActive ? ArcSpecialParts.CssColor(tokens.Foreground) : ArcSpecialParts.CssColor(tokens.TextSecondary);
                    var rowBtn = new UIButton
                    {
                        Key = s.Id,
                        Disabled = !s.IsEnabled,
                        Role = Role.Tab,
                        AriaLabel = BuildTabAriaName(i, visible.Count, s, isDone),
                        Class = "flex w-full items-center justify-start gap-2.5 text-left transition-colors cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring hover:bg-surface-muted/70 disabled:opacity-45 disabled:cursor-default",
                        Style = FormattableString.Invariant(
                            $"padding:8px 10px;border-radius:{(tokens.RadiusSurface <= 0.01 ? 0 : 12)}px;background:{rowBg};"),
                        OnClick = _ => GoTo(capturedStepIndex),
                        OnKeyDown = e => OnStepStripKeyDown(e, visible, capturedVisiblePos),
                        Children =
                        [
                            badge,
                            new UIText(s.EffectiveLabel)
                            {
                                Class = isActive ? "font-medium truncate" : "font-normal truncate",
                                Style = FormattableString.Invariant($"font-size:13px;line-height:18px;color:{labelColor};"),
                            },
                        ],
                    };
                    rowBtn.Attributes["type"] = "button";
                    rowBtn.Attributes["aria-selected"] = isActive ? "true" : "false";
                    rowBtn.Attributes["data-slot"] = "arc-gesture-onboarding-step";
                    rowBtn.Attributes["data-active"] = isActive ? "true" : "false";
                    rowBtn.Attributes["data-done"] = isDone ? "true" : "false";
                    stepItems.Add(rowBtn);
                }
            }

            stepSection = new Div
            {
                Role = Role.TabList,
                AriaLabel = "Onboarding steps",
                Class = compact
                    ? "flex flex-row items-center justify-center gap-2"
                    : "flex flex-col gap-1 w-full",
                Children = stepItems,
            };
        }

        // --- Bottom Footer Actions ----------------------------------------------------------------------------------
        bool hasPrev = completed ? visible.Count > 0 : FindNextStepIndex(steps, idx, direction: -1) >= 0;
        bool hasNext = FindNextStepIndex(steps, idx, direction: 1) >= 0;

        var prevBtn = new UIButton
        {
            Disabled = !hasPrev,
            AriaLabel = "Previous step",
            Class = "inline-flex items-center justify-center rounded-pill border border-border bg-surface-muted text-foreground hover:bg-control-track transition-colors cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring disabled:opacity-45 disabled:pointer-events-none",
            Style = "width:36px;height:36px;padding:0;",
            OnClick = _ => Previous(),
            Children = [ArcSpecialParts.Glyph(ArcIcons.ChevronLeft, "size-4 pointer-events-none")],
        };
        prevBtn.Attributes["type"] = "button";
        prevBtn.Attributes["data-slot"] = "arc-gesture-onboarding-prev";

        var rightActions = new NodeList();
        if (ShowSkip && !completed && !stepDone)
        {
            var skipBtn = new UIButton
            {
                Key = "skip",
                AriaLabel = "Skip step",
                Class = "inline-flex items-center justify-center rounded-pill bg-transparent text-secondary hover:text-foreground hover:bg-surface-muted transition-colors cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring font-medium",
                Style = "height:36px;padding:0 12px;font-size:13px;",
                OnClick = _ => Skip(),
                Children = [new UIText("Skip")],
            };
            skipBtn.Attributes["type"] = "button";
            skipBtn.Attributes["data-slot"] = "arc-gesture-onboarding-skip";
            rightActions.Add(skipBtn);
        }

        if (!completed)
        {
            bool nextIsPrimary = stepDone || !ShowSkip;
            string nextStyle = nextIsPrimary
                ? FormattableString.Invariant(
                    $"height:36px;padding:0 14px;font-size:13px;background:{ArcSpecialParts.CssColor(accent)};color:{ArcSpecialParts.CssColor(onAccent)};border:1px solid transparent;")
                : "height:36px;padding:0 14px;font-size:13px;";

            var nextBtn = new UIButton
            {
                Key = "next",
                AriaLabel = hasNext ? "Next step" : "Finish onboarding",
                Class = ArcSpecialParts.Cn(
                    "inline-flex items-center justify-center gap-1.5 rounded-pill font-medium transition-colors cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                    nextIsPrimary ? "hover:opacity-90" : "border border-border bg-surface-muted text-foreground hover:bg-control-track"),
                Style = nextStyle,
                OnClick = _ => Next(),
                Children = hasNext
                    ? [new UIText("Next"), ArcSpecialParts.Glyph(ArcIcons.ChevronRight, "size-[15px] pointer-events-none")]
                    : [new UIText("Finish"), ArcSpecialParts.Glyph(ArcIcons.Check, "size-[15px] pointer-events-none")],
            };
            nextBtn.Attributes["type"] = "button";
            nextBtn.Attributes["data-slot"] = "arc-gesture-onboarding-next";
            rightActions.Add(nextBtn);
        }
        else
        {
            var replayBtn = new UIButton
            {
                Key = "replay",
                AriaLabel = "Replay tour",
                Class = "inline-flex items-center justify-center gap-1.5 rounded-pill font-medium transition-colors cursor-pointer hover:opacity-90 outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                Style = FormattableString.Invariant(
                    $"height:36px;padding:0 14px;font-size:13px;background:{ArcSpecialParts.CssColor(accent)};color:{ArcSpecialParts.CssColor(onAccent)};border:1px solid transparent;"),
                OnClick = _ => Reset(),
                Children = [ArcSpecialParts.Glyph(ArcIcons.RotateCcw, "size-[15px] pointer-events-none"), new UIText("Replay")],
            };
            replayBtn.Attributes["type"] = "button";
            replayBtn.Attributes["data-slot"] = "arc-gesture-onboarding-replay";
            rightActions.Add(replayBtn);
        }

        var footer = new Div
        {
            Class = "flex items-center justify-between gap-2 w-full",
            Children =
            [
                prevBtn,
                new Div { Class = "flex items-center gap-2", Children = rightActions },
            ],
        };

        var copyChildren = new NodeList
        {
            new Div { Class = "flex flex-col gap-2.5 w-full", Children = topStack },
        };
        if (stepSection is not null)
        {
            copyChildren.Add(new Div { Class = "flex flex-1 items-center w-full", Children = [stepSection] });
        }
        copyChildren.Add(footer);

        var copyColumn = new Div
        {
            Class = "flex flex-col justify-between w-full",
            Style = "gap:14px;",
            Children = copyChildren,
        };

        // Hidden polite live region matching PART_Status
        var statusNode = new UIText(_announceCount % 2 == 0 && _lastAnnouncement.Length > 0 ? _lastAnnouncement + "\u200B" : _lastAnnouncement)
        {
            Style = "position:absolute;width:1px;height:1px;opacity:0;overflow:hidden;pointer-events:none;",
        };
        statusNode.Attributes["aria-live"] = "polite";
        statusNode.Attributes["data-slot"] = "arc-gesture-onboarding-status";

        // Responsive 2-column (1.12fr / 0.88fr) vs stacked compact layout
        var layoutGrid = new Div
        {
            Class = compact ? "flex flex-col w-full" : "grid w-full items-stretch",
            Style = compact
                ? FormattableString.Invariant($"gap:{GestureOnboardingTokens.ContentGapCompact:0}px;")
                : FormattableString.Invariant($"grid-template-columns:1.12fr 0.88fr;column-gap:{GestureOnboardingTokens.ContentGap:0}px;"),
            Children = [stageFrame, copyColumn],
        };

        string rootBaseStyle = FormattableString.Invariant(
            $"padding:{(compact ? GestureOnboardingTokens.CardPaddingCompact : GestureOnboardingTokens.CardPadding):0}px;border-radius:{(tokens.RadiusSurface <= 0.01 ? 0 : 24)}px;");
        string rootStyle = string.IsNullOrWhiteSpace(Style) ? rootBaseStyle : rootBaseStyle + Style;

        var root = new Div
        {
            Ref = _rootRef,
            Role = Role.Group,
            AriaLabel = Label,
            OnKeyDown = OnCarouselKeyDown,
            Style = rootStyle,
            Children = [statusNode, layoutGrid],
        };
        root.Attributes["data-compact"] = compact ? "true" : "false";
        root.Attributes["data-completed"] = completed ? "true" : "false";
        root.Attributes["data-step-done"] = stepDone ? "true" : "false";
        root.Attributes["data-index"] = idx.ToString(CultureInfo.InvariantCulture);

        return ArcSpecialParts.Style(
            root,
            "arc-gesture-onboarding",
            "relative flex w-full max-w-[820px] flex-col border border-border bg-surface text-foreground shadow-resting",
            Class,
            Rest);
    }

    // --- Event Handlers --------------------------------------------------------------------------------------------

    private void OnStagePointerDown(PointerEvent e)
    {
        if (e.PointerType == PointerType.Mouse && e.Button != PointerButtons.Left) return;
        e.PreventDefault();
        _stageRef.Current?.Focus();
        e.CurrentTarget?.SetPointerCapture(e.PointerId);
        var (localPt, bounds) = GetStageLocalPoint(e);
        if (_sim.HandlePointerDown(e.PointerId, localPt, bounds, IsFullMotion, OnStageGestureCompleted))
        {
            KickLoop();
        }
    }

    private void OnStagePointerMove(PointerEvent e)
    {
        var (localPt, bounds) = GetStageLocalPoint(e);
        if (_sim.HandlePointerMove(e.PointerId, localPt, bounds))
        {
            KickLoop();
        }
    }

    private void OnStagePointerUp(PointerEvent e)
    {
        e.CurrentTarget?.ReleasePointerCapture(e.PointerId);
        var (_, bounds) = GetStageLocalPoint(e);
        if (_sim.HandlePointerUp(e.PointerId, bounds, cancelled: false, IsFullMotion, OnStageGestureCompleted))
        {
            KickLoop();
        }
    }

    private void OnStagePointerCancel(PointerEvent e)
    {
        e.CurrentTarget?.ReleasePointerCapture(e.PointerId);
        var (_, bounds) = GetStageLocalPoint(e);
        if (_sim.HandlePointerUp(e.PointerId, bounds, cancelled: true, IsFullMotion, OnStageGestureCompleted))
        {
            KickLoop();
        }
    }

    private void OnStageKeyDown(KeyEvent e)
    {
        if (e.Modifiers != KeyModifiers.None) return;
        if (_sim.HandleStageKeyDown(e.Key, IsFullMotion, OnStageGestureCompleted))
        {
            e.PreventDefault();
            e.StopPropagation();
            KickLoop();
        }
    }

    private void OnStageKeyUp(KeyEvent e)
    {
        if (_sim.HandleStageKeyUp(e.Key))
        {
            e.PreventDefault();
            e.StopPropagation();
            KickLoop();
        }
    }

    private void OnCarouselKeyDown(KeyEvent e)
    {
        if (e.DefaultPrevented || e.Modifiers != KeyModifiers.None) return;
        switch (e.Key)
        {
            case "ArrowRight":
                e.PreventDefault();
                Next();
                break;
            case "ArrowLeft":
                e.PreventDefault();
                Previous();
                break;
            case "Escape":
                if (_sim.ClosePeekIfOpen(IsFullMotion))
                {
                    e.PreventDefault();
                    KickLoop();
                }
                else if (ShowSkip && !ResolvedCompleted())
                {
                    e.PreventDefault();
                    Skip();
                }
                break;
        }
    }

    private void OnStepStripKeyDown(KeyEvent e, List<(int Index, GestureOnboardingStep Step)> visible, int currentVisiblePos)
    {
        if (e.Modifiers != KeyModifiers.None || visible.Count == 0) return;
        int targetVisible = -1;
        switch (e.Key)
        {
            case "ArrowDown":
            case "ArrowRight":
                for (int i = currentVisiblePos + 1; i < visible.Count; i++)
                {
                    if (visible[i].Step.IsEnabled) { targetVisible = i; break; }
                }
                break;
            case "ArrowUp":
            case "ArrowLeft":
                for (int i = currentVisiblePos - 1; i >= 0; i--)
                {
                    if (visible[i].Step.IsEnabled) { targetVisible = i; break; }
                }
                break;
            case "Home":
                for (int i = 0; i < visible.Count; i++)
                {
                    if (visible[i].Step.IsEnabled) { targetVisible = i; break; }
                }
                break;
            case "End":
                for (int i = visible.Count - 1; i >= 0; i--)
                {
                    if (visible[i].Step.IsEnabled) { targetVisible = i; break; }
                }
                break;
        }
        if (targetVisible >= 0 && targetVisible != currentVisiblePos)
        {
            e.PreventDefault();
            e.StopPropagation();
            GoTo(visible[targetVisible].Index);
        }
    }

    // --- State & Animation Loop ------------------------------------------------------------------------------------

    private void SelectStep(IReadOnlyList<GestureOnboardingStep> steps, int nextIdx)
    {
        int oldIdx = ResolvedIndex(steps);
        if (oldIdx == nextIdx && !ResolvedCompleted())
        {
            SyncSimulation(snap: false);
            KickLoop();
            return;
        }
        _currentIndex.Value = nextIdx;
        OnSelectionChanged?.Invoke(nextIdx);
        AnnounceCurrentSlide(steps, nextIdx);
        SyncSimulation(snap: false);
        KickLoop();
    }

    private void OnStageGestureCompleted(int visibleSlideIndex)
    {
        var steps = EffectiveSteps;
        var visible = VisibleStepsWithIndices(steps);
        if (visibleSlideIndex < 0 || visibleSlideIndex >= visible.Count) return;
        var (stepIndex, step) = visible[visibleSlideIndex];
        MarkStepCompleted(steps, stepIndex, step);
    }

    private void MarkStepCompleted(IReadOnlyList<GestureOnboardingStep> steps, int stepIndex, GestureOnboardingStep step)
    {
        bool newlyCompleted = _doneIds.Add(step.Id);
        _doneVersion.Update(v => v + 1);
        SyncSimulation(snap: false);
        InvalidateVisuals();

        if (!newlyCompleted) return;

        Announce(string.Format(CultureInfo.InvariantCulture, "{0}. Step done.", step.EffectiveCompletedLabel));
        OnStepCompleted?.Invoke(step, stepIndex);

        if (AutoAdvance && !ResolvedCompleted() && stepIndex == ResolvedIndex(steps))
        {
            ScheduleAutoAdvance(stepIndex);
        }
    }

    private void CompleteTour()
    {
        StopAutoAdvance();
        if (!ResolvedCompleted())
        {
            _tourCompleted.Value = true;
            var visible = VisibleStepsWithIndices(EffectiveSteps);
            var (done, total) = CompletionCounts(visible);
            Announce(string.Format(CultureInfo.InvariantCulture, "Onboarding complete. {0} of {1} gestures practiced.", done, total));
            OnCompleted?.Invoke();
        }
        SyncSimulation(snap: false);
        KickLoop();
    }

    private void ScheduleAutoAdvance(int completedIndex)
    {
        StopAutoAdvance();
        if (Root?.Clock is null) return;
        _advanceTimer = Root.Clock.Schedule(GestureOnboardingTokens.AutoAdvanceDelay, () =>
        {
            _advanceTimer = null;
            if (!IsMounted || !AutoAdvance || ResolvedCompleted()) return;
            if (ResolvedIndex(EffectiveSteps) != completedIndex) return;
            Next();
        });
    }

    private void StopAutoAdvance()
    {
        _advanceTimer?.Dispose();
        _advanceTimer = null;
    }

    private void SyncSimulation(bool snap)
    {
        var steps = EffectiveSteps;
        var visible = VisibleStepsWithIndices(steps);
        bool completed = ResolvedCompleted();
        int idx = ResolvedIndex(steps);
        int activeVis = FindVisibleIndex(visible, idx);
        SyncSimulation(steps, visible, activeVis, completed, snap);
    }

    private void SyncSimulation(
        IReadOnlyList<GestureOnboardingStep> _,
        List<(int Index, GestureOnboardingStep Step)> visible,
        int activeVisibleIndex,
        bool completed,
        bool snap)
    {
        var visibleSteps = new GestureOnboardingStep[visible.Count];
        for (int i = 0; i < visible.Count; i++)
        {
            visibleSteps[i] = visible[i].Step;
        }
        _sim.SyncSlides(visibleSteps, _doneIds, Math.Max(0, activeVisibleIndex), completed, snap, IsFullMotion, CoachAnimates);
    }

    private void KickLoop()
    {
        InvalidateVisuals();
        if (_sim.NeedsLoop(IsFullMotion, CoachAnimates))
        {
            EnsureLoop();
        }
    }

    private void EnsureLoop()
    {
        if (_loopTimer is not null || Root?.Clock is null || !IsMounted) return;
        _loopTickDelegate ??= OnLoopTick;
        _loopTimer = Root.Clock.Schedule(s_frameTick, _loopTickDelegate);
    }

    private void StopLoop()
    {
        _viewport?.Cancel();
        _loopTimer?.Dispose();
        _loopTimer = null;
    }

    private void OnLoopTick()
    {
        _loopTimer = null;
        if (!IsMounted) return;

        if (DemoViewport.Enabled && !_sim.NeedsLoop(fullMotion: false, coachAnimates: false) &&
            (_viewport ??= new(_rootRef, KickLoop)).WaitIfHidden(Root))
            return;

        bool keepRunning = _sim.Step(
            s_frameTick.TotalSeconds,
            IsFullMotion,
            CoachAnimates,
            SafeSpeed(),
            SafeCoachDelay(),
            OnStageGestureCompleted);

        InvalidateVisuals();

        if (keepRunning)
        {
            EnsureLoop();
        }
    }

    private void InvalidateVisuals()
    {
        (_stageRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        (_progressRingRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        (_summaryGlyphRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
    }

    private bool ResolveCompact()
    {
        if (Compact.HasValue) return Compact.Value;
        var rootEl = _rootRef.Current;
        if (rootEl is not null)
        {
            var b = rootEl.BoundingRect;
            if (b.IsFinite && b.Width > 1f)
            {
                return b.Width < GestureOnboardingTokens.CompactWidth;
            }
        }
        float vw = Root?.ViewportSize.Width ?? 0f;
        if (vw > 1f)
        {
            return vw < GestureOnboardingTokens.CompactWidth;
        }
        return _detectedCompact.Value;
    }

    private void CheckResponsiveWidth()
    {
        if (Compact.HasValue || !IsMounted) return;
        var rootEl = _rootRef.Current;
        if (rootEl is null) return;
        var b = rootEl.BoundingRect;
        if (!b.IsFinite || b.Width <= 1f) return;
        bool shouldCompact = b.Width < GestureOnboardingTokens.CompactWidth;
        if (shouldCompact != _detectedCompact.Peek())
        {
            _detectedCompact.Value = shouldCompact;
        }
    }

    private (Point LocalPt, Rect Bounds) GetStageLocalPoint(PointerEvent e)
    {
        var el = _stageRef.Current ?? e.CurrentTarget;
        if (el is null) return (e.Position, new Rect(0f, 0f, (float)GestureOnboardingTokens.DesignWidth, (float)GestureOnboardingTokens.DesignHeight));
        var b = el.BoundingRect;
        if (!b.IsFinite || b.Width <= 0f) b = el.GetBoundingClientRect();
        var localBounds = new Rect(0f, 0f, MathF.Max(1f, b.Width), MathF.Max(1f, b.Height));
        var pt = new Point(e.Position.X - b.Left, e.Position.Y - b.Top);
        return (pt, localBounds);
    }

    private double SafeSpeed() => double.IsNaN(Speed) || Speed < 0 ? 0.0 : Speed;

    private TimeSpan SafeCoachDelay() => CoachDelay < TimeSpan.Zero ? TimeSpan.Zero : CoachDelay;

    private void AnnounceCurrentSlide(IReadOnlyList<GestureOnboardingStep> steps, int index)
    {
        var visible = VisibleStepsWithIndices(steps);
        for (int i = 0; i < visible.Count; i++)
        {
            if (visible[i].Index == index)
            {
                var step = visible[i].Step;
                bool done = _doneIds.Contains(step.Id);
                Announce(string.Format(
                    CultureInfo.InvariantCulture,
                    "Step {0} of {1}: {2}. {3}",
                    i + 1,
                    visible.Count,
                    step.Title,
                    done ? step.EffectiveCompletedLabel : step.Hint));
                return;
            }
        }
    }

    private void Announce(string message)
    {
        _lastAnnouncement = message;
        _announceCount++;
    }

    private static List<(int Index, GestureOnboardingStep Step)> VisibleStepsWithIndices(IReadOnlyList<GestureOnboardingStep> steps)
    {
        var list = new List<(int, GestureOnboardingStep)>(steps.Count);
        for (int i = 0; i < steps.Count; i++)
        {
            if (steps[i].IsVisible)
            {
                list.Add((i, steps[i]));
            }
        }
        return list;
    }

    private static int FindVisibleIndex(List<(int Index, GestureOnboardingStep Step)> visible, int stepIndex)
    {
        for (int i = 0; i < visible.Count; i++)
        {
            if (visible[i].Index == stepIndex) return i;
        }
        return visible.Count > 0 ? 0 : -1;
    }

    private (int Done, int Total) CompletionCounts(List<(int Index, GestureOnboardingStep Step)> visible)
    {
        int done = 0;
        for (int i = 0; i < visible.Count; i++)
        {
            if (_doneIds.Contains(visible[i].Step.Id)) done++;
        }
        return (done, visible.Count);
    }

    private static int FindNextStepIndex(IReadOnlyList<GestureOnboardingStep> steps, int fromIndex, int direction)
    {
        for (int i = fromIndex + direction; i >= 0 && i < steps.Count; i += direction)
        {
            if (steps[i].IsVisible && steps[i].IsEnabled)
            {
                return i;
            }
        }
        return -1;
    }

    private static SvgDocument GlyphFor(GestureKind gesture) => gesture switch
    {
        GestureKind.Swipe => ArcIcons.ArrowLeft,
        GestureKind.PressAndHold => ArcIcons.Eye,
        GestureKind.DoubleTap => ArcIcons.Heart,
        GestureKind.PullToRefresh => ArcIcons.ArrowDown,
        _ => ArcIcons.Sparkles,
    };

    private static string BuildTabAriaName(int visiblePos, int total, GestureOnboardingStep step, bool done) =>
        done
            ? string.Format(CultureInfo.InvariantCulture, "{0} of {1}: {2}, done", visiblePos + 1, total, step.EffectiveLabel)
            : string.Format(CultureInfo.InvariantCulture, "{0} of {1}: {2}", visiblePos + 1, total, step.EffectiveLabel);

    private static string BuildStageAriaName(GestureOnboardingStep? step, int visibleIndex, int total, bool completed)
    {
        if (completed || step is null)
        {
            return "Onboarding complete summary";
        }
        string target = step.Gesture switch
        {
            GestureKind.Swipe => "Unread message from Elena Lin: Release 2.4 notes",
            GestureKind.PressAndHold => "Photo album tile: Alpine dawn",
            GestureKind.DoubleTap => "Post by Mina Kim: Kyoto sunset",
            GestureKind.PullToRefresh => "Activity feed",
            _ => step.Title,
        };
        return string.Format(CultureInfo.InvariantCulture, "{0} of {1}: {2}", visibleIndex + 1, Math.Max(1, total), target);
    }
}
