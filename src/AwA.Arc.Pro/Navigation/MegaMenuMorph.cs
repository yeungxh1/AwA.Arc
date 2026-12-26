using System;
using System.Collections.Generic;
using System.Globalization;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Platform;
using AwAUI.Svg;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Pro;

/// <summary>Single navigation link card inside a <see cref="MegaMenuMorph"/> section.</summary>
public sealed record MegaMenuLink(
    string Title,
    string Description,
    SvgDocument? Icon = null,
    string? Badge = null,
    Action? OnClick = null);

/// <summary>Top-level navigation section in <see cref="MegaMenuMorph"/>.</summary>
public sealed record MegaMenuSection(
    string Id,
    string Label,
    IReadOnlyList<MegaMenuLink> Links,
    int Columns = 2,
    double PanelWidth = 520,
    string? FeaturedTitle = null,
    string? FeaturedDescription = null,
    string? GroupHeading = null,
    string? FeaturedCta = null,
    string? FooterText = null);

/// <summary>Action button rendered at the trailing end of the <see cref="MegaMenuMorph"/> header bar.</summary>
public sealed record MegaMenuAction(
    string Label,
    bool Primary = false,
    Action? OnClick = null);

/// <summary>
/// Arc Pro site navigation bar whose dropdowns share one floating morphing surface (1:1 with official
/// <c>TKCode.Arc.MegaMenuMorph</c>): hovering a trigger glides a pill highlight on <see cref="ArcMotionPresets.Snappy"/>,
/// opens after a hover-intent delay (<see cref="OpenDelay"/> = 80 ms), morphs <c>(X, Width, Height)</c> and the caret
/// on <c>SpringSpec.FromVisual(0.38, 0)</c> when moving between neighbours, crossfade-slides leaving and entering pages
/// 36 px from the travel direction, and fades/lifts cleanly on open and close.
/// All 60 fps continuous motion runs via direct <see cref="Element.SetStyleOverrides"/> mutations on retained handles
/// with zero per-frame component rebuilds.
/// </summary>
public sealed partial class MegaMenuMorph : Component
{
    private static readonly TimeSpan s_frameInterval = TimeSpan.FromMilliseconds(16);

    // Discrete states ONLY — NEVER mutated during 60 fps spring/tween frames.
    private readonly State<int> _activeIndex = new(-1);
    private readonly State<bool> _viewportMounted = new(false);

    // Zero-allocation physics & tween engine
    private readonly MegaMenuMorphAnimator _anim = new();

    // Persistent element refs for zero-DOM-rebuild imperative motion
    private readonly Ref<Element> _rootRef = new();
    private readonly Ref<Element> _barRef = new();
    private readonly Ref<Element> _highlightRef = new();
    private readonly Ref<Element> _viewportRef = new();
    private readonly Ref<Element> _surfaceRef = new();
    private readonly Ref<Element> _caretRef = new();
    private readonly Ref<Element> _activePageRef = new();
    private readonly Ref<Element> _leavingPageRef = new();
    private readonly List<Ref<Element>> _triggerRefs = new();
    private readonly List<Ref<Element>> _chevronRefs = new();
    private readonly List<Ref<Element>> _plainRefs = new();
    private readonly Dictionary<string, double> _measuredHeights = new(StringComparer.Ordinal);

    // Timers & interaction tracking
    private IDisposable? _openTimer;
    private IDisposable? _closeTimer;
    private IDisposable? _animTimer;
    private Action? _onAnimFrameDelegate;
    private double _lastHlW = double.NaN;
    private bool? _lastHlVis;
    private readonly List<double> _lastChevronAngles = new();
    private double _lastVpW = double.NaN;
    private double _lastVpH = double.NaN;
    private TimeSpan _lastAnimTime;
    private bool _hasLastAnimTime;
    private TimeSpan _openedByHoverTime = TimeSpan.MinValue;
    private UIRoot? _subscribedRoot;

    private int _renderedIndex = -1;
    private int _leavingIndex = -1;
    private int _pendingOpenIndex = -1;
    private int _hoverBarIndex = -1;
    private bool _pointerInPanel;
    private bool _lastInputKeyboard;
    private bool _defaultApplied;
    private bool _unmounted;
    private bool _wasOpenBeforeLastActivate;
    private bool _pendingFocusPanelFirst;
    private int _pendingFocusTriggerIndex = -1;
    private int _buildCount;

    // ────────────────────────── Public API (100% Backward Compatible + TKCode.Arc Parity) ──────────────────────────

    /// <summary>Optional brand mark and wordmark rendered at the start of the header bar.</summary>
    public string? BrandName { get; set; }

    /// <summary>Top-level navigation sections that open the shared morphing panel.</summary>
    public IReadOnlyList<MegaMenuSection> Sections { get; set; } = Array.Empty<MegaMenuSection>();

    /// <summary>Top-level plain link labels rendered beside sections without a dropdown panel.</summary>
    public IReadOnlyList<string>? PlainLinks { get; set; }

    /// <summary>Trailing header action buttons (e.g. Sign in, Start now).</summary>
    public IReadOnlyList<MegaMenuAction>? Actions { get; set; }

    /// <summary>Marks the section belonging to the current page with full foreground color and accent indicator.</summary>
    public string? CurrentSectionId { get; set; }

    /// <summary>Shows a subtle indicator badge when diagonal hover-intent safe area protection is active.</summary>
    public bool ShowSafeArea { get; set; }

    /// <summary>Hover-intent delay before opening a closed panel (default 80 ms; switches while open are instant).</summary>
    public TimeSpan OpenDelay { get; set; } = MegaMenuMorphTokens.DefaultOpenDelay;

    /// <summary>Hover-intent grace delay before closing when pointer leaves both bar and panel (default 220 ms).</summary>
    public TimeSpan CloseDelay { get; set; } = MegaMenuMorphTokens.DefaultCloseDelay;

    /// <summary>Maximum panel width in pixels (default 760 px).</summary>
    public double MaxPanelWidth { get; set; } = MegaMenuMorphTokens.DefaultMaxPanelWidth;

    /// <summary>When false, hovering only glides the highlight and panels open exclusively on click, tap, or keyboard.</summary>
    public bool OpensOnHover { get; set; } = true;

    /// <summary>Accessible name for the navigation landmark (<c>aria-label</c>).</summary>
    public string Label { get; set; } = "Main";

    /// <summary>Optional section index to open immediately on initial mount.</summary>
    public int? DefaultOpenIndex { get; set; }

    /// <summary>Optional motion level override; defaults to <see cref="ArcThemeManager"/>'s active motion level.</summary>
    public ArcMotionLevel? MotionLevel { get; set; }

    /// <summary>Invoked when a link inside a panel is activated.</summary>
    public Action<MegaMenuLink>? OnLinkSelect { get; set; }

    /// <summary>Invoked when any destination (link, featured card, plain link, brand, or action) is activated.</summary>
    public Action<string>? OnNavigate { get; set; }

    /// <summary>Optional callback invoked after mount with this component instance.</summary>
    public Action<MegaMenuMorph>? OnReady { get; set; }

    /// <summary>Additional CSS classes applied to the root navigation container.</summary>
    public string? Class { get; set; }

    /// <summary>Unmatched HTML/ARIA attributes forwarded to the root element.</summary>
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    // ────────────────────────── Imperative Control & Runtime Telemetry ──────────────────────────

    /// <summary>Currently open section index, or -1 when closed.</summary>
    public int OpenIndex => _activeIndex.Peek();

    /// <summary>True while a section panel is open.</summary>
    public bool IsOpen => _activeIndex.Peek() >= 0;

    /// <summary>Total number of times <see cref="Build"/> has executed (0 during spring animation frames).</summary>
    public int BuildCount => _buildCount;

    /// <summary>True while any spring or tween animation is actively stepping.</summary>
    public bool IsAnimating => _animTimer is not null || _anim.HasActiveMotion;

    /// <summary>True while any scheduled timer (open intent, close intent, or animation loop) is active.</summary>
    public bool HasActiveTimers => _animTimer is not null || _openTimer is not null || _closeTimer is not null;

    /// <summary>True while an open hover-intent timer is pending.</summary>
    public bool IsOpenPending => _openTimer is not null;

    /// <summary>True while a close hover-intent timer is pending.</summary>
    public bool IsClosePending => _closeTimer is not null;

    /// <summary>Current animated floating panel rectangle in menu coordinates.</summary>
    public Rect CurrentPanelRect => _anim.CurrentPanelRect;

    /// <summary>Target floating panel rectangle once the current spring settles.</summary>
    public Rect TargetPanelRect => _anim.TargetPanelRect;

    /// <summary>Current animated caret X anchor in menu coordinates.</summary>
    public double CurrentCaretX => _anim.CaretX;

    /// <summary>Current animated panel presence (0..1).</summary>
    public double CurrentPresence => _anim.Presence;

    /// <summary>Current animated trigger highlight pill rectangle in trigger-bar coordinates.</summary>
    public Rect CurrentHighlightRect => _anim.CurrentHighlightRect;

    /// <summary>Current animated trigger highlight pill opacity (0..1).</summary>
    public double CurrentHighlightOpacity => _anim.PillOpacity;

    /// <summary>Index of the section currently sliding out during a swap, or -1 when idle.</summary>
    public int LeavingSectionIndex => _anim.IsSwapping ? _leavingIndex : -1;

    /// <summary>Current horizontal slide offset (px) of the incoming page.</summary>
    public double CurrentIncomingShiftX => _anim.IncomingState.Offset;

    /// <summary>Current horizontal slide offset (px) of the outgoing page.</summary>
    public double CurrentOutgoingShiftX => _anim.OutgoingState.Offset;

    /// <summary>Current opacity (0..1) of the incoming page.</summary>
    public double CurrentIncomingOpacity => _anim.IncomingState.Opacity;

    /// <summary>Current opacity (0..1) of the outgoing page.</summary>
    public double CurrentOutgoingOpacity => _anim.OutgoingState.Opacity;

    /// <summary>Opens the section panel at <paramref name="index"/> (out-of-range indices are ignored).</summary>
    public void Open(int index, bool focusPanel = false)
    {
        var sections = Sections ?? Array.Empty<MegaMenuSection>();
        if (index < 0 || index >= sections.Count)
        {
            return;
        }
        CancelOpen();
        CancelClose();
        if (focusPanel)
        {
            _pendingFocusPanelFirst = true;
        }
        ActivateSection(index, sections, byHover: false);
    }

    /// <summary>Closes the currently open panel cleanly.</summary>
    public void Close() => CloseNow();

    protected override void OnMount()
    {
        if (_defaultApplied)
        {
            return;
        }
        _defaultApplied = true;
        var sections = Sections ?? Array.Empty<MegaMenuSection>();
        if (DefaultOpenIndex is { } initIdx && initIdx >= 0 && initIdx < sections.Count && _activeIndex.Peek() < 0)
        {
            var motion = EffectiveMotionLevel;
            _renderedIndex = initIdx;
            var initSec = sections[initIdx];
            var (tx, tw, th, caretX) = ComputePanelTarget(initIdx, initSec);
            _anim.EnsureTriggerCount(sections.Count);
            _anim.MovePanel(tx, tw, th, caretX, motion, animate: false);
            _anim.EnterPresence(motion, animate: false);
            _anim.SetOpenTrigger(initIdx, motion, animate: false);
            _viewportMounted.Value = true;
            _activeIndex.Value = initIdx;
        }
    }

    protected override void OnUnmount()
    {
        _unmounted = true;
        UnsubscribeRootInput();
        CancelOpen();
        CancelClose();
        StopAnimTimer();
        _anim.ResetPanel();
        _triggerRefs.Clear();
        _chevronRefs.Clear();
        _plainRefs.Clear();
    }

    private ArcMotionLevel EffectiveMotionLevel => MotionLevel ?? ArcThemeManager.Peek().MotionLevel;

    private double EffectiveMaxPanelWidth => MaxPanelWidth > MegaMenuMorphTokens.MinPanelWidth
        ? MaxPanelWidth
        : MegaMenuMorphTokens.DefaultMaxPanelWidth;

    private bool IsSiteHeader => !string.IsNullOrEmpty(BrandName) || Actions is { Count: > 0 };

    private static void EnsureRefCount(List<Ref<Element>> list, int count)
    {
        if (count < 0) count = 0;
        while (list.Count < count)
        {
            list.Add(new Ref<Element>());
        }
        if (list.Count > count)
        {
            list.RemoveRange(count, list.Count - count);
        }
    }

    // ────────────────────────── Build (Discrete State Changes Only — 0 Calls During 60fps Frames) ──────────────────────────

    protected override Node Build()
    {
        _buildCount++;

        var tokens = ArcThemeManager.Tokens;
        var motion = MotionLevel ?? tokens.MotionLevel;
        bool fullMotion = motion == ArcMotionLevel.Full;

        var sections = Sections ?? Array.Empty<MegaMenuSection>();
        var plainLinks = PlainLinks;
        int plainCount = plainLinks?.Count ?? 0;

        EnsureRefCount(_triggerRefs, sections.Count);
        EnsureRefCount(_chevronRefs, sections.Count);
        EnsureRefCount(_plainRefs, plainCount);
        _anim.EnsureTriggerCount(sections.Count);

        int active = _activeIndex.Value;
        bool viewportMounted = _viewportMounted.Value;

        bool outOfRange = active >= sections.Count;
        if (outOfRange)
        {
            active = -1;
            viewportMounted = false;
        }

        bool open = active >= 0 && active < sections.Count;
        if (open)
        {
            _renderedIndex = active;
        }

        // 1. Trigger row with ALWAYS-MOUNTED highlight pill (glides & fades with 0 DOM rebuilds!)
        var triggerRowChildren = new NodeList(sections.Count + plainCount + 1);
        bool hlVisible = _anim.PillInitialized && (_anim.PillOpacity > 0.002 || _anim.PillVisible);
        string hlVis = hlVisible ? "visible" : "hidden";
        double initPillW = Math.Max(0.0, _anim.PillW);
        _lastHlW = initPillW;
        _lastHlVis = hlVisible;
        var hl = new Span
        {
            Key = "__arc-mega-hl",
            Ref = _highlightRef,
            Class = "pointer-events-none absolute top-1 left-0 z-0 h-9 rounded-pill bg-surface-muted",
            Style = FormattableString.Invariant($"width:{initPillW:0.##}px;visibility:{hlVis};"),
        };
        hl.Attributes["aria-hidden"] = "true";
        hl.Attributes["data-slot"] = "arc-mega-menu-highlight";
        triggerRowChildren.Add(hl);

        for (int i = 0; i < sections.Count; i++)
        {
            int idx = i;
            var sec = sections[i];
            bool isActive = active == idx;
            bool isCurrent = !string.IsNullOrEmpty(CurrentSectionId)
                && string.Equals(sec.Id, CurrentSectionId, StringComparison.Ordinal);

            var chevron = new AwAUI.UI.Svg(ArcIcons.ChevronDown)
            {
                Ref = _chevronRefs[idx],
                Class = ArcProParts.Cn(
                    "size-3.5 shrink-0 pointer-events-none",
                    isActive ? "text-foreground" : "text-muted"),
            };
            chevron.Attributes["aria-hidden"] = "true";

            var btnChildren = new NodeList(3) { new UIText(sec.Label), chevron };
            if (isCurrent)
            {
                btnChildren.Add(new Span
                {
                    Class = "pointer-events-none absolute bottom-1 left-3.5 right-3.5 h-[2px] rounded-pill bg-accent",
                });
            }

            var btn = new UIButton
            {
                Key = sec.Id,
                Ref = _triggerRefs[idx],
                Class = ArcProParts.Cn(
                    "relative z-10 inline-flex h-9 items-center gap-1.5 rounded-pill border-0 bg-transparent px-3.5 text-sm font-medium transition-colors cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                    isActive || isCurrent ? "text-foreground" : "text-secondary hover:text-foreground"),
                OnPointerEnter = e => OnTriggerPointerEnter(idx, sections, e),
                OnFocusIn = _ => OnBarItemFocusIn(idx),
                OnClick = _ => OnTriggerClick(idx, sections),
                Children = btnChildren,
            };
            btn.Attributes["type"] = "button";
            btn.Attributes["aria-expanded"] = isActive ? "true" : "false";
            btn.Attributes["aria-haspopup"] = "true";
            btn.Attributes["data-slot"] = "arc-mega-menu-trigger";
            btn.Attributes["data-state"] = isActive ? "open" : "closed";
            btn.Attributes["data-has-panel"] = "true";
            if (isCurrent)
            {
                btn.Attributes["data-current"] = "true";
                btn.Attributes["aria-current"] = "page";
            }
            triggerRowChildren.Add(btn);
        }

        if (plainLinks is { Count: > 0 })
        {
            for (int i = 0; i < plainLinks.Count; i++)
            {
                int pIdx = i;
                string lbl = plainLinks[i];
                var pl = new UIButton(lbl)
                {
                    Key = "plain-" + lbl,
                    Ref = _plainRefs[pIdx],
                    Class = "relative z-10 inline-flex h-9 items-center rounded-pill border-0 bg-transparent px-3.5 text-sm font-medium text-secondary hover:text-foreground transition-colors cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                    OnPointerEnter = e => OnPlainLinkPointerEnter(pIdx, sections.Count, e),
                    OnFocusIn = _ => OnBarItemFocusIn(sections.Count + pIdx),
                    OnClick = _ =>
                    {
                        CloseNow();
                        OnNavigate?.Invoke(lbl);
                    },
                };
                pl.Attributes["type"] = "button";
                pl.Attributes["data-slot"] = "arc-mega-menu-plain-link";
                pl.Attributes["data-has-panel"] = "false";
                triggerRowChildren.Add(pl);
            }
        }

        var triggersHost = new Div
        {
            Ref = _barRef,
            Class = "relative inline-flex items-center gap-0.5 p-1",
            OnPointerLeave = OnBarPointerLeave,
            Children = triggerRowChildren,
        };

        var headerRowChildren = new NodeList(3);
        if (!string.IsNullOrEmpty(BrandName))
        {
            string brand = BrandName;
            var brandBtn = new UIButton
            {
                Class = "inline-flex items-center gap-2 rounded-control border-0 bg-transparent px-2 py-1 text-sm font-semibold tracking-tight text-foreground cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                OnClick = _ =>
                {
                    CloseNow();
                    OnNavigate?.Invoke(brand);
                },
                Children =
                [
                    new Span
                    {
                        Class = "inline-flex size-6 items-center justify-center rounded-[7px] bg-foreground text-background",
                        Children = [ArcProParts.Glyph(ArcIcons.Sparkles, "size-3.5")],
                    },
                    new UIText(brand),
                ],
            };
            brandBtn.Attributes["type"] = "button";
            brandBtn.Attributes["data-slot"] = "arc-mega-menu-brand";
            headerRowChildren.Add(brandBtn);
        }

        headerRowChildren.Add(triggersHost);

        if (Actions is { Count: > 0 } actions)
        {
            var actNodes = new NodeList(actions.Count);
            for (int i = 0; i < actions.Count; i++)
            {
                var act = actions[i];
                var ab = new UIButton(act.Label)
                {
                    Key = "act-" + act.Label,
                    Class = act.Primary
                        ? "inline-flex h-8 items-center rounded-pill border-0 bg-foreground px-3.5 text-xs font-medium text-background arc-press-96 hover:opacity-90 transition-opacity cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring"
                        : "inline-flex h-8 items-center rounded-pill border-0 bg-transparent px-2.5 text-xs font-medium text-secondary hover:text-foreground transition-colors cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                    OnClick = _ =>
                    {
                        CloseNow();
                        act.OnClick?.Invoke();
                        OnNavigate?.Invoke(act.Label);
                    },
                };
                ab.Attributes["type"] = "button";
                actNodes.Add(ab);
            }
            headerRowChildren.Add(new Div { Class = "ml-auto flex items-center gap-1.5", Children = actNodes });
        }

        bool isSiteHeader = IsSiteHeader;
        var bar = new Div
        {
            Class = isSiteHeader
                ? "relative z-20 flex w-full items-center justify-between gap-2 rounded-panel border border-border bg-surface px-3 py-1 shadow-resting"
                : "relative z-20 inline-flex items-center gap-0.5 rounded-pill border border-border bg-surface shadow-resting",
            Children = headerRowChildren,
        };
        bar.Attributes["data-slot"] = "arc-mega-menu-bar";

        var rootChildren = new NodeList(3) { bar };

        // 2. Shared floating morphing viewport panel (stays mounted during 150 ms exit fade, unmounts when hidden)
        bool renderPanel = viewportMounted
            && (open || _anim.Presence > 0.002)
            && _renderedIndex >= 0
            && _renderedIndex < sections.Count;

        if (renderPanel)
        {
            int curIdx = open ? active : _renderedIndex;
            var curSec = sections[curIdx];
            double curW = ClampPanelWidth(curSec);
            double drawW = _anim.PanelInitialized ? Math.Max(MegaMenuMorphTokens.MinPanelWidth, _anim.PanelW) : curW;
            double drawH = _anim.PanelInitialized ? Math.Max(80.0, _anim.PanelH) : EstimateSectionHeight(curSec);
            double drawX = _anim.PanelInitialized ? _anim.PanelX : 0.0;
            double drawCaretLocalX = MegaMenuMorphMath.CaretLocalX(_anim.CaretX, drawX, drawW);
            double originPct = MegaMenuMorphMath.TransformOriginXPercent(_anim.CaretX, drawX, drawW);
            var (presOp, liftY, scale) = MegaMenuMorphMath.EvaluatePresence(
                motion == ArcMotionLevel.Off ? (open ? 1.0 : 0.0) : _anim.Presence,
                fullMotion);

            bool hasLeaving = _anim.IsSwapping
                && _leavingIndex >= 0
                && _leavingIndex < sections.Count
                && _leavingIndex != curIdx;

            var pageLayerChildren = new NodeList(2);
            if (hasLeaving)
            {
                var leavingSec = sections[_leavingIndex];
                double leaveW = ClampPanelWidth(leavingSec);
                var (outDx, outOp) = _anim.OutgoingState;
                var leavingEl = new Div
                {
                    Key = "leave-" + leavingSec.Id,
                    Ref = _leavingPageRef,
                    Class = "pointer-events-none absolute top-0 left-0",
                    Style = FormattableString.Invariant(
                        $"width:{leaveW:0.##}px;transform:translate3d({outDx:0.##}px, 0, 0);opacity:{outOp:0.###};visibility:{(outOp > 0.002 ? "visible" : "hidden")};"),
                    Children = [BuildSectionContent(leavingSec, interactive: false)],
                };
                leavingEl.Attributes["aria-hidden"] = "true";
                leavingEl.Attributes["data-slot"] = "arc-mega-menu-leaving-page";
                pageLayerChildren.Add(leavingEl);
            }

            var (inDx, inOp) = hasLeaving ? _anim.IncomingState : (0.0, 1.0);
            var activePage = new Div
            {
                Key = "active-" + curSec.Id,
                Ref = _activePageRef,
                Class = "relative",
                Style = FormattableString.Invariant(
                    $"width:{curW:0.##}px;transform:translate3d({inDx:0.##}px, 0, 0);opacity:{inOp:0.###};"),
                Children = [BuildSectionContent(curSec, interactive: open)],
            };
            activePage.Attributes["role"] = "region";
            activePage.Attributes["aria-label"] = curSec.Label;
            activePage.Attributes["data-slot"] = "arc-mega-menu-active-page";
            pageLayerChildren.Add(activePage);

            var caret = new Span
            {
                Key = "__arc-mega-caret",
                Ref = _caretRef,
                Class = "pointer-events-none absolute -top-[5px] left-0 z-10 size-2.5 border-t border-l border-border bg-surface-raised",
                Style = FormattableString.Invariant(
                    $"transform:translate3d({drawCaretLocalX - 5.0:0.##}px, 0, 0) rotate(45deg);"),
            };
            caret.Attributes["aria-hidden"] = "true";
            caret.Attributes["data-slot"] = "arc-mega-menu-caret";

            var cardSurface = new Div
            {
                Key = "__arc-mega-surface",
                Ref = _surfaceRef,
                Class = "relative overflow-visible rounded-panel border border-border bg-surface-raised shadow-floating",
                Style = FormattableString.Invariant($"width:{drawW:0.##}px;height:{drawH:0.##}px;"),
                Children =
                [
                    caret,
                    new Div
                    {
                        Class = "relative h-full w-full overflow-hidden rounded-panel",
                        Children = pageLayerChildren,
                    },
                ],
            };
            cardSurface.Attributes["data-slot"] = "arc-mega-menu-surface";

            // Floating bridge wrapper (pt-2.5 = 10px PanelGap eliminates any pointer dead zone between bar and panel)
            var viewport = new Div
            {
                Key = "__arc-mega-viewport",
                Ref = _viewportRef,
                Class = ArcProParts.Cn(
                    "absolute top-full left-0 z-40 pt-2.5",
                    open ? "pointer-events-auto" : "pointer-events-none"),
                Style = FormattableString.Invariant(
                    $"width:{drawW:0.##}px;transform-origin:{originPct:0.##}% 0%;transform:{FormatViewportTransform(drawX, liftY, scale)};opacity:{presOp:0.###};"),
                OnPointerEnter = e =>
                {
                    if (e.PointerType != PointerType.Touch)
                    {
                        _pointerInPanel = true;
                        CancelClose();
                    }
                },
                OnPointerLeave = e =>
                {
                    _pointerInPanel = false;
                    if (e.PointerType != PointerType.Touch && _activeIndex.Peek() >= 0 && OpensOnHover && _hoverBarIndex < 0)
                    {
                        ScheduleClose();
                    }
                },
                Children = [cardSurface],
            };
            viewport.Attributes["data-slot"] = "arc-mega-menu-viewport";
            viewport.Attributes["data-section"] = curSec.Id;
            viewport.Attributes["data-state"] = open ? "open" : "closed";
            rootChildren.Add(viewport);

            if (ShowSafeArea && open)
            {
                rootChildren.Add(new Div
                {
                    Class = "pointer-events-none absolute top-full right-2 z-50 mt-1 rounded-pill bg-accent-subtle px-2.5 py-0.5 text-[10px] font-medium text-accent shadow-resting",
                    Children = [new UIText("Safe triangle active")],
                });
            }
        }

        var root = new Div
        {
            Ref = _rootRef,
            Role = Role.Navigation,
            OnPointerEnter = e =>
            {
                if (e.PointerType != PointerType.Touch)
                {
                    CancelClose();
                }
            },
            OnPointerLeave = e =>
            {
                if (e.PointerType != PointerType.Touch)
                {
                    _hoverBarIndex = -1;
                    _pointerInPanel = false;
                    CancelOpen();
                    if (_activeIndex.Peek() >= 0)
                    {
                        if (OpensOnHover) ScheduleClose();
                    }
                    else
                    {
                        _anim.HidePill(EffectiveMotionLevel, animate: true);
                        ApplyHighlightVisuals();
                        EnsureAnimLoop();
                    }
                }
            },
            OnKeyDown = e => HandleKeyDown(e, sections, plainLinks),
            Children = rootChildren,
        };
        root.Attributes["aria-label"] = Label;
        root.Attributes["data-state"] = open ? "open" : "closed";

        UseEffect(() =>
        {
            OnReady?.Invoke(this);
            return null;
        });

        UseEffect(() =>
        {
            if (_activeIndex.Peek() >= sections.Count)
            {
                _activeIndex.Value = -1;
                _viewportMounted.Value = false;
                _anim.ResetPanel();
            }

            SyncRootSubscriptions(_activeIndex.Peek() >= 0);
            ApplyAnimVisuals();

            void SyncAfterLayout()
            {
                if (_unmounted) return;
                MeasureAndSyncAfterLayout();
            }

            if (Root is { } rootInst)
            {
                rootInst.RequestAfterLayout(SyncAfterLayout);
            }
            else
            {
                SyncAfterLayout();
            }
            return null;
        }, active, viewportMounted, sections.Count, plainCount, tokens.IsDark, tokens.AccentPreset, motion, MaxPanelWidth);

        return ArcProParts.Style(
            root,
            "arc-mega-menu-morph",
            isSiteHeader ? "relative flex w-full flex-col items-center" : "relative inline-flex flex-col items-center",
            Class,
            Rest);
    }

    // ────────────────────────── Section Content Builder ──────────────────────────

    private Node BuildSectionContent(MegaMenuSection sec, bool interactive)
    {
        int cols = Math.Clamp(sec.Columns, 1, 3);
        string colsClass = cols switch
        {
            1 => "grid-cols-1",
            3 => "grid-cols-3",
            _ => "grid-cols-2",
        };

        var linkNodes = new NodeList(sec.Links.Count);
        for (int i = 0; i < sec.Links.Count; i++)
        {
            var link = sec.Links[i];
            var rowChildren = new NodeList(2);
            if (link.Icon is not null)
            {
                // Matches MegaMenuMorphTheme.axaml: 36x36 tile, 18px icon, AccentSubtle bg + Accent icon on hover/focus
                rowChildren.Add(new Div
                {
                    Class = "flex size-9 shrink-0 items-center justify-center rounded-[10px] border border-border-subtle bg-surface-muted text-secondary transition-colors group-hover/link:bg-accent-subtle group-hover/link:text-accent group-hover/link:border-border",
                    Children = [ArcProParts.Glyph(link.Icon, "size-[18px] pointer-events-none")],
                });
            }

            var titleChildren = new NodeList(2)
            {
                new UIText(link.Title) { Class = "text-sm font-medium text-foreground" },
            };
            if (!string.IsNullOrEmpty(link.Badge))
            {
                titleChildren.Add(new Span(link.Badge)
                {
                    Class = "rounded-pill bg-accent-subtle px-1.5 py-0.5 text-[10px] font-semibold text-accent",
                });
            }

            rowChildren.Add(new Div
            {
                Class = "flex min-w-0 flex-1 flex-col gap-0.5 text-left",
                Children =
                [
                    new Div { Class = "flex items-center gap-1.5", Children = titleChildren },
                    new UIText(link.Description) { Class = "whitespace-normal text-xs leading-[18px] text-secondary" },
                ],
            });

            var linkBtn = new UIButton
            {
                Key = link.Title,
                Class = "group/link flex w-full min-w-0 items-start gap-3 rounded-[14px] border-0 bg-transparent p-2.5 text-left whitespace-normal hover:bg-surface-muted transition-colors cursor-pointer outline-none focus-visible:bg-surface-muted focus-visible:ring-2 focus-visible:ring-focus-ring",
                OnClick = _ =>
                {
                    if (!interactive) return;
                    bool returnFocus = _lastInputKeyboard;
                    int ownerIndex = _activeIndex.Peek();
                    link.OnClick?.Invoke();
                    OnLinkSelect?.Invoke(link);
                    OnNavigate?.Invoke(link.Title);
                    CloseNow();
                    if (returnFocus && ownerIndex >= 0 && ownerIndex < _triggerRefs.Count)
                    {
                        _triggerRefs[ownerIndex].Current?.Focus();
                    }
                },
                Children = rowChildren,
            };
            linkBtn.Attributes["type"] = "button";
            if (interactive)
            {
                linkBtn.Attributes["data-slot"] = "arc-mega-menu-link";
            }
            linkNodes.Add(linkBtn);
        }

        var mainColChildren = new NodeList(2);
        if (!string.IsNullOrEmpty(sec.GroupHeading))
        {
            mainColChildren.Add(new UIText(sec.GroupHeading)
            {
                Class = "px-2.5 pb-1 text-[11px] font-semibold uppercase tracking-wider text-muted",
            });
        }
        mainColChildren.Add(new Div
        {
            Class = ArcProParts.Cn("grid gap-1", colsClass),
            Children = linkNodes,
        });

        var stageChildren = new NodeList(2)
        {
            new Div { Class = "flex flex-1 min-w-0 flex-col", Children = mainColChildren },
        };

        if (!string.IsNullOrEmpty(sec.FeaturedTitle))
        {
            string featuredTitle = sec.FeaturedTitle;
            var featBtn = new UIButton
            {
                Class = "flex w-[196px] shrink-0 flex-col justify-between rounded-[14px] border border-border-subtle bg-surface-muted/75 p-3.5 text-left hover:bg-surface-muted transition-colors cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                OnClick = _ =>
                {
                    if (!interactive) return;
                    bool returnFocus = _lastInputKeyboard;
                    int ownerIndex = _activeIndex.Peek();
                    OnNavigate?.Invoke(featuredTitle);
                    CloseNow();
                    if (returnFocus && ownerIndex >= 0 && ownerIndex < _triggerRefs.Count)
                    {
                        _triggerRefs[ownerIndex].Current?.Focus();
                    }
                },
                Children =
                [
                    new Div
                    {
                        Class = "flex flex-col gap-1",
                        Children =
                        [
                            new Span("Featured") { Class = "text-[10px] font-semibold uppercase tracking-wider text-accent" },
                            new UIText(featuredTitle) { Class = "text-sm font-semibold text-foreground whitespace-normal" },
                            new UIText(sec.FeaturedDescription ?? "") { Class = "text-xs leading-relaxed text-secondary whitespace-normal" },
                        ],
                    },
                    new Span(sec.FeaturedCta ?? "Read more →") { Class = "mt-3 text-xs font-medium text-foreground" },
                ],
            };
            featBtn.Attributes["type"] = "button";
            if (interactive)
            {
                featBtn.Attributes["data-slot"] = "arc-mega-menu-featured";
            }
            stageChildren.Add(featBtn);
        }

        var contentChildren = new NodeList(2)
        {
            new Div { Class = "flex items-stretch gap-3 p-3", Children = stageChildren },
        };

        if (!string.IsNullOrEmpty(sec.FooterText))
        {
            contentChildren.Add(new Div
            {
                Class = "flex items-center gap-2 border-t border-border-subtle bg-surface-muted/60 px-4 py-2.5 text-xs text-secondary",
                Children =
                [
                    new Span { Class = "size-2 rounded-pill bg-success shrink-0" },
                    new UIText(sec.FooterText),
                ],
            });
        }

        return new Div { Class = "flex w-full flex-col", Children = contentChildren };
    }

    // ────────────────────────── Pointer & Hover-Intent ──────────────────────────

    private void OnTriggerPointerEnter(int index, IReadOnlyList<MegaMenuSection> sections, PointerEvent e)
    {
        if (e.PointerType == PointerType.Touch)
        {
            return;
        }
        _lastInputKeyboard = false;
        _hoverBarIndex = index;
        CancelClose();
        MovePillToBarItem(index, animate: true);

        if (!OpensOnHover)
        {
            return;
        }

        if (_activeIndex.Peek() >= 0)
        {
            // Moving between triggers while already open is instant (exact TKCode.Arc behavior).
            CancelOpen();
            if (_activeIndex.Peek() != index)
            {
                ActivateSection(index, sections, byHover: true);
            }
        }
        else
        {
            ScheduleOpen(index, sections);
        }
    }

    private void OnPlainLinkPointerEnter(int plainIndex, int sectionCount, PointerEvent e)
    {
        if (e.PointerType == PointerType.Touch)
        {
            return;
        }
        _lastInputKeyboard = false;
        int barIndex = sectionCount + plainIndex;
        _hoverBarIndex = barIndex;
        CancelOpen();
        CancelClose();
        MovePillToBarItem(barIndex, animate: true);

        if (OpensOnHover && _activeIndex.Peek() >= 0)
        {
            ScheduleClose();
        }
    }

    private void OnBarPointerLeave(PointerEvent e)
    {
        if (e.PointerType == PointerType.Touch)
        {
            return;
        }
        _hoverBarIndex = -1;
        CancelOpen();
        if (_activeIndex.Peek() >= 0)
        {
            if (OpensOnHover && !_pointerInPanel)
            {
                ScheduleClose();
            }
        }
        else
        {
            _anim.HidePill(EffectiveMotionLevel, animate: true);
            ApplyHighlightVisuals();
            EnsureAnimLoop();
        }
    }

    private void OnTriggerClick(int index, IReadOnlyList<MegaMenuSection> sections)
    {
        CancelOpen();
        CancelClose();
        bool sameOpen = _activeIndex.Peek() == index;
        bool openedByHoverJustNow = false;
        if (sameOpen && !_lastInputKeyboard && OpensOnHover && Root?.Clock is { } clk && _openedByHoverTime != TimeSpan.MinValue)
        {
            openedByHoverJustNow = (clk.Now - _openedByHoverTime).TotalMilliseconds < 150.0;
        }

        if (sameOpen && !openedByHoverJustNow)
        {
            CloseNow();
        }
        else
        {
            ActivateSection(index, sections, byHover: false);
        }
    }

    private void OnBarItemFocusIn(int barIndex)
    {
        MovePillToBarItem(barIndex, animate: true);
    }

    private void ScheduleOpen(int index, IReadOnlyList<MegaMenuSection> sections)
    {
        CancelOpen();
        _pendingOpenIndex = index;
        if (OpenDelay <= TimeSpan.Zero || Root?.Clock is not { } clock)
        {
            _pendingOpenIndex = -1;
            ActivateSection(index, sections, byHover: true);
            return;
        }

        _openTimer = clock.Schedule(OpenDelay, () =>
        {
            _openTimer = null;
            int pending = _pendingOpenIndex;
            _pendingOpenIndex = -1;
            if (!_unmounted && pending >= 0 && pending == _hoverBarIndex)
            {
                var curSections = Sections ?? Array.Empty<MegaMenuSection>();
                if (pending < curSections.Count)
                {
                    ActivateSection(pending, curSections, byHover: true);
                }
            }
        });
    }

    private void CancelOpen()
    {
        _pendingOpenIndex = -1;
        _openTimer?.Dispose();
        _openTimer = null;
    }

    private void ScheduleClose()
    {
        CancelClose();
        if (CloseDelay <= TimeSpan.Zero || Root?.Clock is not { } clock)
        {
            CloseNow();
            return;
        }

        _closeTimer = clock.Schedule(CloseDelay, () =>
        {
            _closeTimer = null;
            if (_unmounted) return;
            if (_pointerInPanel || (_hoverBarIndex >= 0 && _hoverBarIndex == _activeIndex.Peek()))
            {
                return;
            }
            CloseNow();
        });
    }

    private void CancelClose()
    {
        _closeTimer?.Dispose();
        _closeTimer = null;
    }

    // ────────────────────────── Open / Switch / Close Transitions ──────────────────────────

    private void ActivateSection(int index, IReadOnlyList<MegaMenuSection> sections, bool byHover)
    {
        if (index < 0 || index >= sections.Count)
        {
            return;
        }

        CancelOpen();
        CancelClose();

        var motion = EffectiveMotionLevel;
        int prev = _activeIndex.Peek();
        bool wasOpen = prev >= 0 && prev < sections.Count && _anim.PanelInitialized && _anim.Presence > 0.01;
        _wasOpenBeforeLastActivate = wasOpen;

        if (byHover && Root?.Clock is { } clk)
        {
            _openedByHoverTime = clk.Now;
        }
        else
        {
            _openedByHoverTime = TimeSpan.MinValue;
        }

        if (wasOpen && prev != index)
        {
            _leavingIndex = prev;
            int dir = MegaMenuMorphMath.Direction(prev, index);
            _anim.StartSwap(dir, motion, animate: motion != ArcMotionLevel.Off);
        }
        else if (!wasOpen)
        {
            _leavingIndex = -1;
            _anim.StopSwap();
        }

        _renderedIndex = index;
        _viewportMounted.Value = true;
        _activeIndex.Value = index;

        var sec = sections[index];
        var (targetX, targetW, targetH, caretX) = ComputePanelTarget(index, sec);
        _anim.MovePanel(targetX, targetW, targetH, caretX, motion, animate: wasOpen);
        _anim.EnterPresence(motion, animate: motion != ArcMotionLevel.Off);
        _anim.SetOpenTrigger(index, motion, animate: true);
        MovePillToBarItem(index, animate: true);

        ApplyAnimVisuals();
        EnsureAnimLoop();
    }

    private void CloseNow()
    {
        CancelOpen();
        CancelClose();

        var motion = EffectiveMotionLevel;
        bool wasOpen = _activeIndex.Peek() >= 0;
        _activeIndex.Value = -1;
        _anim.SetOpenTrigger(-1, motion, animate: true);

        if (_hoverBarIndex < 0)
        {
            _anim.HidePill(motion, animate: true);
        }

        if (!wasOpen && !_viewportMounted.Peek())
        {
            ApplyHighlightVisuals();
            ApplyChevronVisuals();
            EnsureAnimLoop();
            return;
        }

        _anim.ExitPresence(motion, animate: motion != ArcMotionLevel.Off);
        if (_anim.JustFinishedHiding || motion == ArcMotionLevel.Off)
        {
            _leavingIndex = -1;
            _renderedIndex = -1;
            _viewportMounted.Value = false;
        }

        ApplyAnimVisuals();
        EnsureAnimLoop();
    }

    // ────────────────────────── Placement & Post-Layout Measurement ──────────────────────────

    private double ClampPanelWidth(MegaMenuSection sec)
    {
        double desired = Math.Clamp(sec.PanelWidth, MegaMenuMorphTokens.MinPanelWidth, EffectiveMaxPanelWidth);
        if (IsSiteHeader && _rootRef.Current is { IsAttached: true } r && r.BoundingRect.Width > 320f)
        {
            return Math.Min(desired, r.BoundingRect.Width);
        }
        var (minX, maxX) = HorizontalRange(desired);
        double available = maxX - minX;
        if (available > MegaMenuMorphTokens.MinPanelWidth)
        {
            return Math.Min(desired, available);
        }
        return desired;
    }

    private (double MinX, double MaxX) HorizontalRange(double desiredWidth)
    {
        double hostW = _rootRef.Current is { IsAttached: true } rootEl && rootEl.BoundingRect.Width > 0f
            ? rootEl.BoundingRect.Width
            : desiredWidth;

        if (IsSiteHeader && _rootRef.Current is { IsAttached: true } hdr && hdr.BoundingRect.Width > 320f)
        {
            return (0.0, hdr.BoundingRect.Width);
        }

        if (_rootRef.Current is { IsAttached: true } rEl && Root?.RootElement is { IsAttached: true } vpEl)
        {
            var rRect = rEl.BoundingRect;
            var vpRect = vpEl.BoundingRect;
            if (rRect.IsFinite && vpRect.IsFinite && vpRect.Width > 0f)
            {
                double minX = vpRect.Left + MegaMenuMorphTokens.ViewportMargin - rRect.Left;
                double maxX = vpRect.Right - MegaMenuMorphTokens.ViewportMargin - rRect.Left;
                if (maxX > minX)
                {
                    return (minX, maxX);
                }
            }
        }

        return (0.0, Math.Max(hostW, Math.Max(EffectiveMaxPanelWidth, desiredWidth)));
    }

    private (double X, double W, double H, double CaretX) ComputePanelTarget(int index, MegaMenuSection sec)
    {
        double targetW = ClampPanelWidth(sec);
        double targetH = EstimateSectionHeight(sec);
        double rootLeft = _rootRef.Current is { IsAttached: true } rEl && rEl.BoundingRect.IsFinite
            ? rEl.BoundingRect.Left
            : 0.0;
        double rootWidth = _rootRef.Current is { IsAttached: true } rEl2 && rEl2.BoundingRect.Width > 0f
            ? rEl2.BoundingRect.Width
            : targetW;

        double anchorX = rootWidth * 0.5;
        if (index >= 0 && index < _triggerRefs.Count && _triggerRefs[index].Current is { IsAttached: true } trigEl)
        {
            var tRect = trigEl.BoundingRect;
            if (tRect.IsFinite && tRect.Width > 0f)
            {
                anchorX = (tRect.Left + tRect.Width * 0.5) - rootLeft;
            }
        }

        var (minX, maxX) = HorizontalRange(targetW);
        var (x, _, w, h) = MegaMenuMorphMath.PanelBounds(anchorX, targetW, targetH, minX, maxX);
        return (x, w, h, anchorX);
    }

    private double EstimateSectionHeight(MegaMenuSection sec)
    {
        if (_measuredHeights.TryGetValue(sec.Id, out double cached))
        {
            return cached;
        }
        int cols = Math.Clamp(sec.Columns, 1, 3);
        int rows = Math.Max(1, (sec.Links.Count + cols - 1) / cols);
        double h = 24.0 + (string.IsNullOrEmpty(sec.GroupHeading) ? 0.0 : 22.0) + rows * 68.0;
        if (!string.IsNullOrEmpty(sec.FeaturedTitle)) h = Math.Max(h, 198.0);
        if (!string.IsNullOrEmpty(sec.FooterText)) h += 38.0;
        return h;
    }

    private void MovePillToBarItem(int barIndex, bool animate)
    {
        var itemEl = BarItemElementAt(barIndex);
        if (itemEl is null || !itemEl.IsAttached || _barRef.Current is not { IsAttached: true } barEl)
        {
            return;
        }
        var bRect = barEl.BoundingRect;
        var tRect = itemEl.BoundingRect;
        if (!bRect.IsFinite || !tRect.IsFinite || tRect.Width <= 0f)
        {
            return;
        }

        _anim.MovePill(tRect.Left - bRect.Left, tRect.Width, EffectiveMotionLevel, animate);
        ApplyHighlightVisuals();
        EnsureAnimLoop();
    }

    private void MeasureAndSyncAfterLayout()
    {
        var sections = Sections ?? Array.Empty<MegaMenuSection>();
        int active = _activeIndex.Peek();
        var motion = EffectiveMotionLevel;
        bool open = active >= 0 && active < sections.Count;

        if (open)
        {
            var sec = sections[active];
            bool startedMotion = false;

            // 1. Measure real laid-out height of active page (BoundingRect is unscaled by viewport scale transform)
            if (_activePageRef.Current is { IsAttached: true } pageEl)
            {
                var pr = pageEl.BoundingRect;
                if (pr.IsFinite && pr.Height > 40f)
                {
                    double h = Math.Ceiling(pr.Height);
                    _measuredHeights[sec.Id] = h;
                    startedMotion |= _anim.RetargetHeight(h, motion, animate: _wasOpenBeforeLastActivate && motion == ArcMotionLevel.Full);
                }
            }

            // 2. Sync real horizontal placement & highlight pill if opened before first layout
            var (tx, tw, _, caretX) = ComputePanelTarget(active, sec);
            startedMotion |= _anim.RetargetPlacement(tx, tw, caretX, motion, animate: _wasOpenBeforeLastActivate && motion == ArcMotionLevel.Full);
            if (!_anim.PillInitialized)
            {
                MovePillToBarItem(active, animate: false);
            }

            ApplyAnimVisuals();
            if (startedMotion || _anim.HasActiveMotion)
            {
                EnsureAnimLoop();
            }
        }

        // Apply pending keyboard focus after newly mounted panel is laid out
        if (_pendingFocusPanelFirst)
        {
            _pendingFocusPanelFirst = false;
            FocusPanel(first: true);
        }
        if (_pendingFocusTriggerIndex >= 0)
        {
            int idx = _pendingFocusTriggerIndex;
            _pendingFocusTriggerIndex = -1;
            BarItemElementAt(idx)?.Focus();
        }
    }

    // ────────────────────────── Keyboard Navigation (1:1 TKCode.Arc) ──────────────────────────

    private void HandleKeyDown(KeyEvent e, IReadOnlyList<MegaMenuSection> sections, IReadOnlyList<string>? plainLinks)
    {
        _lastInputKeyboard = true;
        int sectionCount = sections.Count;
        int plainCount = plainLinks?.Count ?? 0;
        int totalBar = sectionCount + plainCount;
        var focused = Root?.FocusManager.FocusedElement;

        // 1. Focus inside the open floating panel
        if (_activeIndex.Peek() >= 0 && focused is not null && IsInsideElement(focused, _viewportRef.Current))
        {
            switch (e.Key)
            {
                case "Escape":
                {
                    e.PreventDefault();
                    int owner = _activeIndex.Peek();
                    CloseNow();
                    if (owner >= 0 && owner < _triggerRefs.Count)
                    {
                        _triggerRefs[owner].Current?.Focus();
                    }
                    return;
                }
                case "ArrowDown":
                    if (MovePanelFocus(+1)) e.PreventDefault();
                    return;
                case "ArrowUp":
                    if (MovePanelFocus(-1)) e.PreventDefault();
                    return;
                case "Home":
                    if (FocusPanel(first: true)) e.PreventDefault();
                    return;
                case "End":
                    if (FocusPanel(first: false)) e.PreventDefault();
                    return;
                case "Tab":
                    if (TabOutOfPanel((e.Modifiers & KeyModifiers.Shift) != 0, totalBar))
                    {
                        e.PreventDefault();
                    }
                    return;
            }
        }

        // 2. Focus on a top-level trigger or plain link
        if (focused is not null && TryFindFocusedBarIndex(focused, sectionCount, plainCount, out int barIdx))
        {
            switch (e.Key)
            {
                case "ArrowRight" when totalBar > 0:
                    e.PreventDefault();
                    MoveBarFocus((barIdx + 1) % totalBar, sections, totalBar);
                    return;
                case "ArrowLeft" when totalBar > 0:
                    e.PreventDefault();
                    MoveBarFocus((barIdx - 1 + totalBar) % totalBar, sections, totalBar);
                    return;
                case "Home" when totalBar > 0:
                    e.PreventDefault();
                    MoveBarFocus(0, sections, totalBar);
                    return;
                case "End" when totalBar > 0:
                    e.PreventDefault();
                    MoveBarFocus(totalBar - 1, sections, totalBar);
                    return;
                case "ArrowDown" when barIdx < sectionCount:
                    e.PreventDefault();
                    Open(barIdx, focusPanel: true);
                    if (_activeIndex.Peek() == barIdx && _activePageRef.Current is { IsAttached: true })
                    {
                        _pendingFocusPanelFirst = false;
                        FocusPanel(first: true);
                    }
                    return;
                case "Escape" when _activeIndex.Peek() >= 0:
                    e.PreventDefault();
                    CloseNow();
                    return;
            }
        }

        // Fallback Escape anywhere inside navigation root
        if (string.Equals(e.Key, "Escape", StringComparison.Ordinal) && _activeIndex.Peek() >= 0)
        {
            e.PreventDefault();
            CloseNow();
        }
    }

    private void MoveBarFocus(int targetIndex, IReadOnlyList<MegaMenuSection> sections, int totalBar)
    {
        if (totalBar <= 0) return;
        targetIndex = ((targetIndex % totalBar) + totalBar) % totalBar;
        BarItemElementAt(targetIndex)?.Focus();
        MovePillToBarItem(targetIndex, animate: true);

        if (_activeIndex.Peek() >= 0)
        {
            if (targetIndex < sections.Count)
            {
                ActivateSection(targetIndex, sections, byHover: false);
            }
            else
            {
                CloseNow();
            }
        }
    }

    private bool FocusPanel(bool first)
    {
        var items = CollectPanelFocusables();
        if (items.Count == 0) return false;
        items[first ? 0 : items.Count - 1].Focus();
        return true;
    }

    private bool MovePanelFocus(int step)
    {
        var items = CollectPanelFocusables();
        if (items.Count == 0) return false;
        var focused = Root?.FocusManager.FocusedElement;
        int current = -1;
        for (int i = 0; i < items.Count; i++)
        {
            if (ReferenceEquals(items[i], focused) || IsInsideElement(focused, items[i]))
            {
                current = i;
                break;
            }
        }
        int next = current < 0 ? 0 : Math.Clamp(current + step, 0, items.Count - 1);
        items[next].Focus();
        return true;
    }

    private bool TabOutOfPanel(bool backwards, int totalBar)
    {
        var items = CollectPanelFocusables();
        var focused = Root?.FocusManager.FocusedElement;
        int current = -1;
        for (int i = 0; i < items.Count; i++)
        {
            if (ReferenceEquals(items[i], focused) || IsInsideElement(focused, items[i]))
            {
                current = i;
                break;
            }
        }
        if (current < 0) return false;

        int owner = _activeIndex.Peek();
        if (backwards)
        {
            if (current > 0)
            {
                items[current - 1].Focus();
            }
            else if (owner >= 0 && owner < _triggerRefs.Count)
            {
                _triggerRefs[owner].Current?.Focus();
            }
            return true;
        }

        if (current < items.Count - 1)
        {
            items[current + 1].Focus();
            return true;
        }

        int nextBarIdx = owner + 1;
        CloseNow();
        if (nextBarIdx >= 0 && nextBarIdx < totalBar)
        {
            BarItemElementAt(nextBarIdx)?.Focus();
        }
        else if (totalBar > 0)
        {
            BarItemElementAt(totalBar - 1)?.Focus();
        }
        return true;
    }

    private List<Element> CollectPanelFocusables()
    {
        var list = new List<Element>();
        if (_activePageRef.Current is not { IsAttached: true } page)
        {
            return list;
        }
        CollectButtons(page, list);
        return list;
    }

    private static void CollectButtons(Element root, List<Element> target)
    {
        var stack = new Stack<Element>();
        stack.Push(root);
        while (stack.Count > 0)
        {
            var cur = stack.Pop();
            if (string.Equals(cur.Tag, "button", StringComparison.OrdinalIgnoreCase))
            {
                target.Add(cur);
            }
            for (int i = cur.Children.Count - 1; i >= 0; i--)
            {
                stack.Push(cur.Children[i]);
            }
        }
    }

    private bool TryFindFocusedBarIndex(Element focused, int sectionCount, int plainCount, out int barIndex)
    {
        for (int i = 0; i < sectionCount && i < _triggerRefs.Count; i++)
        {
            if (IsInsideElement(focused, _triggerRefs[i].Current))
            {
                barIndex = i;
                return true;
            }
        }
        for (int i = 0; i < plainCount && i < _plainRefs.Count; i++)
        {
            if (IsInsideElement(focused, _plainRefs[i].Current))
            {
                barIndex = sectionCount + i;
                return true;
            }
        }
        barIndex = -1;
        return false;
    }

    private Element? BarItemElementAt(int barIndex)
    {
        if (barIndex < 0) return null;
        if (barIndex < _triggerRefs.Count) return _triggerRefs[barIndex].Current;
        int plainIdx = barIndex - _triggerRefs.Count;
        return plainIdx >= 0 && plainIdx < _plainRefs.Count ? _plainRefs[plainIdx].Current : null;
    }

    private static bool IsInsideElement(Element? target, Element? ancestor)
    {
        if (target is null || ancestor is null) return false;
        for (var cur = target; cur is not null; cur = cur.Parent)
        {
            if (ReferenceEquals(cur, ancestor)) return true;
        }
        return false;
    }

    // ────────────────────────── Outside Click Handling ──────────────────────────

    private void SyncRootSubscriptions(bool watch)
    {
        var root = Root;
        if (!watch || root is null)
        {
            UnsubscribeRootInput();
            return;
        }
        if (ReferenceEquals(_subscribedRoot, root))
        {
            return;
        }
        UnsubscribeRootInput();
        _subscribedRoot = root;
        _subscribedRoot.Input.PreviewPointerDown += OnRootPreviewPointerDown;
    }

    private void UnsubscribeRootInput()
    {
        if (_subscribedRoot is not null)
        {
            _subscribedRoot.Input.PreviewPointerDown -= OnRootPreviewPointerDown;
            _subscribedRoot = null;
        }
    }

    private void OnRootPreviewPointerDown(PointerEvent e)
    {
        if (_activeIndex.Peek() < 0)
        {
            return;
        }
        if (IsInsideElement(e.Target, _rootRef.Current))
        {
            return;
        }
        CloseNow();
    }

    // ────────────────────────── Zero-DOM-Rebuild 60fps Animation Loop ──────────────────────────

    private void EnsureAnimLoop()
    {
        if (_unmounted || _animTimer is not null || !_anim.HasActiveMotion || Root?.Clock is not { } clock)
        {
            return;
        }
        _lastAnimTime = clock.Now;
        _hasLastAnimTime = true;
        _onAnimFrameDelegate ??= OnAnimFrame;
        _animTimer = clock.Schedule(s_frameInterval, _onAnimFrameDelegate);
    }

    private void StopAnimTimer()
    {
        _animTimer?.Dispose();
        _animTimer = null;
        _hasLastAnimTime = false;
    }

    private void OnAnimFrame()
    {
        _animTimer = null;
        if (_unmounted || Root?.Clock is not { } clk)
        {
            return;
        }

        double dt = _hasLastAnimTime ? (clk.Now - _lastAnimTime).TotalSeconds : 0.016;
        _lastAnimTime = clk.Now;
        _hasLastAnimTime = true;
        if (dt <= 0.0005 || dt > 0.08)
        {
            dt = 0.016;
        }

        bool moving = _anim.Step(dt, EffectiveMotionLevel);

        // Apply ALL visual changes directly via retained Element style overrides (0 Build() calls!).
        ApplyAnimVisuals();

        if (_anim.JustFinishedSwap)
        {
            // Hide leaving page imperatively without triggering a component rebuild!
            if (_leavingPageRef.Current is { } leaveEl)
            {
                ReadOnlySpan<KeyValuePair<string, string>> hideLeave =
                [
                    new("opacity", "0"),
                    new("visibility", "hidden"),
                ];
                leaveEl.SetStyleOverrides(hideLeave);
            }
            _leavingIndex = -1;
        }

        if (_anim.JustFinishedHiding && _activeIndex.Peek() < 0)
        {
            // Single discrete unmount once exit fade completely reaches 0.
            _leavingIndex = -1;
            _renderedIndex = -1;
            _viewportMounted.Value = false;
        }

        if (moving)
        {
            _onAnimFrameDelegate ??= OnAnimFrame;
            _animTimer = clk.Schedule(s_frameInterval, _onAnimFrameDelegate);
        }
        else
        {
            _hasLastAnimTime = false;
        }
    }

    private void ApplyAnimVisuals()
    {
        ApplyHighlightVisuals();
        ApplyChevronVisuals();
        ApplyViewportVisuals();
    }

    private void ApplyHighlightVisuals()
    {
        if (_highlightRef.Current is not { } hlEl)
        {
            return;
        }

        bool visible = _anim.PillInitialized && (_anim.PillOpacity > 0.002 || _anim.PillVisible);
        double w = Math.Max(0.0, _anim.PillW);

        if (_lastHlVis != visible)
        {
            _lastHlVis = visible;
            hlEl.SetStyleOverride("visibility", visible ? "visible" : "hidden");
        }
        if (double.IsNaN(_lastHlW) || Math.Abs(w - _lastHlW) > 0.05)
        {
            _lastHlW = w;
            hlEl.SetStyleOverride("width", FormattableString.Invariant($"{w:0.##}px"));
        }

        if (!visible)
        {
            hlEl.SetVisualOverride(new VisualProps { Opacity = 0f });
        }
        else
        {
            hlEl.SetVisualOverride(new VisualProps
            {
                TranslateX = (float)_anim.PillX,
                Opacity = (float)Math.Clamp(_anim.PillOpacity, 0.0, 1.0),
            });
        }
    }

    private void ApplyChevronVisuals()
    {
        while (_lastChevronAngles.Count < _chevronRefs.Count)
        {
            _lastChevronAngles.Add(double.NaN);
        }
        for (int i = 0; i < _chevronRefs.Count; i++)
        {
            if (_chevronRefs[i].Current is { } chevEl)
            {
                double deg = _anim.GetChevronAngle(i);
                if (double.IsNaN(_lastChevronAngles[i]) || Math.Abs(deg - _lastChevronAngles[i]) > 0.01)
                {
                    _lastChevronAngles[i] = deg;
                    if (Math.Abs(deg) < 0.01)
                    {
                        chevEl.ClearVisualOverride();
                    }
                    else
                    {
                        chevEl.SetVisualOverride(new VisualProps
                        {
                            RotationRad = (float)(deg * (Math.PI / 180.0)),
                        });
                    }
                }
            }
        }
    }

    private void ApplyViewportVisuals()
    {
        if (_viewportRef.Current is not { } vpEl)
        {
            _lastVpW = double.NaN;
            _lastVpH = double.NaN;
            return;
        }

        var motion = EffectiveMotionLevel;
        bool fullMotion = motion == ArcMotionLevel.Full;
        bool open = _activeIndex.Peek() >= 0;

        double drawW = Math.Max(MegaMenuMorphTokens.MinPanelWidth, _anim.PanelW);
        double drawH = Math.Max(80.0, _anim.PanelH);
        double drawX = _anim.PanelX;
        double caretLocalX = MegaMenuMorphMath.CaretLocalX(_anim.CaretX, drawX, drawW);
        double originPct = MegaMenuMorphMath.TransformOriginXPercent(_anim.CaretX, drawX, drawW);
        var (presOp, liftY, scale) = MegaMenuMorphMath.EvaluatePresence(
            motion == ArcMotionLevel.Off ? (open ? 1.0 : 0.0) : _anim.Presence,
            fullMotion);

        bool sizeWChanged = double.IsNaN(_lastVpW) || Math.Abs(drawW - _lastVpW) > 0.05;
        bool sizeHChanged = double.IsNaN(_lastVpH) || Math.Abs(drawH - _lastVpH) > 0.05;
        string? widthCss = sizeWChanged ? FormattableString.Invariant($"{drawW:0.##}px") : null;
        string? heightCss = sizeHChanged ? FormattableString.Invariant($"{drawH:0.##}px") : null;

        if (sizeWChanged)
        {
            _lastVpW = drawW;
            ReadOnlySpan<KeyValuePair<string, string>> vpOverrides =
            [
                new("width", widthCss!),
                new("transform-origin", FormattableString.Invariant($"{originPct:0.##}% 0%")),
                new("transform", FormatViewportTransform(drawX, liftY, scale)),
                new("opacity", presOp.ToString("0.###", CultureInfo.InvariantCulture)),
            ];
            vpEl.SetStyleOverrides(vpOverrides);
        }
        else
        {
            ReadOnlySpan<KeyValuePair<string, string>> vpOverrides =
            [
                new("transform-origin", FormattableString.Invariant($"{originPct:0.##}% 0%")),
                new("transform", FormatViewportTransform(drawX, liftY, scale)),
                new("opacity", presOp.ToString("0.###", CultureInfo.InvariantCulture)),
            ];
            vpEl.SetStyleOverrides(vpOverrides);
        }

        if (_surfaceRef.Current is { } surfEl && (sizeWChanged || sizeHChanged))
        {
            _lastVpH = drawH;
            if (sizeWChanged && sizeHChanged)
            {
                ReadOnlySpan<KeyValuePair<string, string>> surfOverrides =
                [
                    new("width", widthCss!),
                    new("height", heightCss!),
                ];
                surfEl.SetStyleOverrides(surfOverrides);
            }
            else if (sizeWChanged)
            {
                surfEl.SetStyleOverride("width", widthCss!);
            }
            else
            {
                surfEl.SetStyleOverride("height", heightCss!);
            }
        }

        if (_caretRef.Current is { } caretEl)
        {
            caretEl.SetStyleOverride(
                "transform",
                FormattableString.Invariant($"translate3d({caretLocalX - 5.0:0.##}px, 0, 0) rotate(45deg)"));
        }

        if (_activePageRef.Current is { } activeEl)
        {
            var (inDx, inOp) = _anim.IncomingState;
            ReadOnlySpan<KeyValuePair<string, string>> activeOverrides =
            [
                new("transform", FormattableString.Invariant($"translate3d({inDx:0.##}px, 0, 0)")),
                new("opacity", inOp.ToString("0.###", CultureInfo.InvariantCulture)),
            ];
            activeEl.SetStyleOverrides(activeOverrides);
        }

        if (_leavingPageRef.Current is { } leaveEl)
        {
            var (outDx, outOp) = _anim.OutgoingState;
            bool showLeave = _anim.IsSwapping && outOp > 0.002;
            ReadOnlySpan<KeyValuePair<string, string>> leaveOverrides =
            [
                new("transform", FormattableString.Invariant($"translate3d({outDx:0.##}px, 0, 0)")),
                new("opacity", outOp.ToString("0.###", CultureInfo.InvariantCulture)),
                new("visibility", showLeave ? "visible" : "hidden"),
            ];
            leaveEl.SetStyleOverrides(leaveOverrides);
        }
    }

    private static string FormatViewportTransform(double x, double liftY, double scale)
    {
        if (Math.Abs(scale - 1.0) <= 0.0002 && Math.Abs(liftY) <= 0.02)
        {
            return FormattableString.Invariant($"translate3d({x:0.##}px, 0, 0)");
        }
        return FormattableString.Invariant($"translate3d({x:0.##}px, {liftY:0.##}px, 0) scale({scale:0.####})");
    }
}
