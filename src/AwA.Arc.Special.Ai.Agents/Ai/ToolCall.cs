using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using AwAUI.Svg;
using AwAUI.Text;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// One tool call of an agent transcript (1:1 fidelity rebuild of official <c>TKCode.Arc.ToolCall</c>)
/// built on retained <see cref="DrawingSurface"/> layers and imperative style/attribute overrides driven by a
/// single <see cref="UIClock"/> loop with 0 per-frame DOM rebuilds and 0 idle timers:
/// <list type="bullet">
///   <item>Header: tool mark (16 px SVG), shimmering/swapping verb-phrase title (<see cref="ToolCallTextEngine"/>), quiet tabular meta (<c>"4 results · 1.2s"</c> or live running timer), inline pill actions (Retry / Deny + Allow), 16 px vector status glyph (450°/s spinner, 330 ms check stroke draw-in, circle-alert, shield-question, ban), and spring-rotating chevron.</item>
///   <item>Collapsible Input / Output panel: smooth spring height animation, monospace Input key/value grid, and rich Output well (List, Table, syntax-tinted JSON via <see cref="ToolCallJsonEngine"/>, Text, Error, placeholders, or custom <see cref="OutputTemplate"/>), with smooth spring folding (<c>"Show N more lines/rows"</c>) and morphing Copy → Check buttons (1.9 s hold).</item>
///   <item>Responsive <c>&lt; 440 px</c> compact and <c>&lt; 370 px</c> tight breakpoints, standalone 16 px frame vs flush group mode, Light/Dark OKLCH palette, and Full/Reduced/Off motion compliance.</item>
/// </list>
/// </summary>
public sealed partial class ToolCall : Component
{
    private static readonly TimeSpan s_frameInterval = TimeSpan.FromMilliseconds(16);

    private static readonly ToolCallItem s_defaultItem = new(
        "tc-1",
        "finance_tickets",
        "Post monthly close summary to #finance-ops",
        ToolCallStatus.Approval,
        [
            new("channel", "#finance-ops"),
            new("period", "2026-10"),
            new("include_deltas", "true"),
        ],
        "4 reconciled items",
        "This tool will post a message visible to 18 workspace members.",
        "{ \"posted\": true, \"channel\": \"#finance-ops\", \"items\": 4, \"delta_usd\": 0 }",
        640)
    {
        ToolMark = ArcIcons.Send,
        RunningTitle = "Posting monthly close summary to #finance-ops",
        ApprovalTitle = "Post monthly close summary to #finance-ops",
    };

    private static readonly ToolCallItem s_emptyItem = new(
        string.Empty,
        string.Empty,
        string.Empty,
        ToolCallStatus.Success,
        Array.Empty<ToolCallArgument>());

    // Element refs for zero-DOM-rebuild imperative updates
    private readonly Ref<Element> _rootRef = new();
    private readonly Ref<Element> _backdropRef = new();
    private readonly Ref<Element> _headBtnRef = new();
    private readonly Ref<Element> _headContentRef = new();
    private readonly Ref<Element> _titleSurfaceRef = new();
    private readonly Ref<Element> _metaSurfaceRef = new();
    private readonly Ref<Element> _statusSurfaceRef = new();
    private readonly Ref<Element> _chevronSurfaceRef = new();
    private readonly Ref<Element> _actionsWrapRef = new();
    private readonly Ref<Element> _noteRef = new();
    private readonly Ref<Element> _bodyClipRef = new();
    private readonly Ref<Element> _bodyInnerRef = new();
    private readonly Ref<Element> _foldClipRef = new();
    private readonly Ref<Element> _foldInnerRef = new();
    private readonly Ref<Element> _foldBtnRef = new();
    private readonly Ref<Element> _foldMoreLabelRef = new();
    private readonly Ref<Element> _foldLessLabelRef = new();
    private readonly Ref<Element> _foldChevronRef = new();
    private readonly Ref<Element> _jsonSurfaceRef = new();
    private readonly Ref<Element> _inputCopySurfaceRef = new();
    private readonly Ref<Element> _outputCopySurfaceRef = new();
    private readonly Ref<Element> _announcerRef = new();

    // Retained rendering engines
    private readonly ToolCallIconCache _icons = new();
    private readonly ToolCallStatusGlyphEngine _statusEngine = new();
    private readonly ToolCallTextEngine _titleEngine = new()
    {
        SwapMode = ToolCallTextSwap.Rise,
        FontSize = ToolCallTokens.TitleFontSize,
        LineHeight = ToolCallTokens.TitleLineHeight,
        LetterSpacing = ToolCallTokens.TitleLetterSpacing,
        FontWeight = FontWeight.Normal,
    };
    private readonly ToolCallMetaEngine _metaEngine = new();
    private readonly ToolCallChevronEngine _chevronEngine = new();
    private readonly ToolCallBackdropEngine _backdropEngine = new();
    private readonly ToolCallHeightEngine _bodyHeightEngine = new();
    private readonly ToolCallHeightEngine _foldHeightEngine = new();
    private readonly ToolCallChevronEngine _foldChevronEngine = new();
    private readonly ToolCallCopyGlyphEngine _inputCopyEngine = new();
    private readonly ToolCallCopyGlyphEngine _outputCopyEngine = new();
    private readonly ToolCallJsonEngine _jsonEngine = new();

    // Cached delegates (zero per-frame delegate allocation)
    private readonly Action _stepFrameAction;
    private readonly Action<ArcThemeState> _onThemeChanged;
    private readonly Action<DrawingSurfacePaintContext> _paintBackdrop;
    private readonly Func<DrawingSurfaceMeasureContext, Size> _measureTitle;
    private readonly Action<DrawingSurfacePaintContext> _paintTitle;
    private readonly Func<DrawingSurfaceMeasureContext, Size> _measureMeta;
    private readonly Action<DrawingSurfacePaintContext> _paintMeta;
    private readonly Action<DrawingSurfacePaintContext> _paintStatus;
    private readonly Action<DrawingSurfacePaintContext> _paintChevron;
    private readonly Action<DrawingSurfacePaintContext> _paintFoldChevron;
    private readonly Func<DrawingSurfaceMeasureContext, Size> _measureJson;
    private readonly Action<DrawingSurfacePaintContext> _paintJson;
    private readonly Action<DrawingSurfacePaintContext> _paintInputCopy;
    private readonly Action<DrawingSurfacePaintContext> _paintOutputCopy;

    // Property backing fields
    private ToolCallItem? _item;
    private bool _itemExplicit;
    private bool _defaultExpanded = true;
    private bool _defaultExpandedExplicit;
    private bool? _isExpandedProp;
    private bool _isFlush;
    private ToolCallLabels? _labels;
    private Func<ToolCallItem, Node?>? _outputTemplate;
    private ArcMotionLevel? _motionLevelOverride;
    private bool _showLiveDuration;
    private bool _showRetry = true;
    private bool _managedActions;

    // Runtime state
    private bool? _uncontrolledExpanded;
    private ToolCallStatus? _overrideStatus;
    private ToolCallStatus _shownStatus = ToolCallStatus.Approval;
    private bool _foldExpanded;
    private float _foldCollapsedHeight;
    private float _foldFullHeight;
    private float _bodyNaturalHeight;
    private bool _isCompact;
    private bool _isTight;
    private bool _headHovered;
    private bool _inputCopyHovered;
    private bool _outputCopyHovered;
    private bool _themeSubscribed;
    private bool _initialized;
    private bool _readyFired;
    private string? _pendingAnnouncementNote;
    private string _lastAnnouncement = string.Empty;
    private readonly List<string> _announcements = new(8);
    private string? _lastCopiedInput;
    private string? _lastCopiedOutput;
    private int _buildCount;

    // Clocks & timers
    private IDisposable? _frameTimer;
    private DemoViewport? _viewport;
    private IDisposable? _actionTimer;
    private TimeSpan _lastClock;
    private bool _hasClock;

    // Build structural snapshot (prevents unnecessary rebuilds)
    private ToolCallStatus _builtStatus;
    private bool _builtEmpty;
    private string? _builtItemId;
    private string? _builtMessage;
    private int _builtArgCount;
    private ToolCallOutput? _builtOutput;

    public ToolCall()
    {
        _stepFrameAction = StepFrame;
        _onThemeChanged = HandleThemeChanged;
        _paintBackdrop = PaintBackdropSurface;
        _measureTitle = ctx =>
        {
            ApplyTitleStyle(ctx.Style);
            return _titleEngine.Measure(ctx.TextEngine, ctx.AvailableWidth);
        };
        _paintTitle = PaintTitleSurface;
        _measureMeta = ctx =>
        {
            ApplyMetaStyle(ctx.Style);
            return _metaEngine.Measure(ctx.TextEngine);
        };
        _paintMeta = PaintMetaSurface;
        _paintStatus = PaintStatusSurface;
        _paintChevron = PaintChevronSurface;
        _paintFoldChevron = PaintFoldChevronSurface;
        _measureJson = ctx => _jsonEngine.Measure(ctx.TextEngine, ArcThemeManager.PeekTokens());
        _paintJson = PaintJsonSurface;
        _paintInputCopy = PaintInputCopySurface;
        _paintOutputCopy = PaintOutputCopySurface;
    }

    protected override bool PropsEqual(Component other) => other is ToolCall o
        && _itemExplicit == o._itemExplicit
        && Equals(_item, o._item)
        && _defaultExpandedExplicit == o._defaultExpandedExplicit
        && _defaultExpanded == o._defaultExpanded
        && _isExpandedProp == o._isExpandedProp
        && _isFlush == o._isFlush
        && ReleaseReview == o.ReleaseReview
        && ReferenceEquals(_labels, o._labels)
        && _outputTemplate == o._outputTemplate
        && _showLiveDuration == o._showLiveDuration
        && _showRetry == o._showRetry
        && _managedActions == o._managedActions
        && _motionLevelOverride == o._motionLevelOverride
        && OnApprove == o.OnApprove
        && OnDeny == o.OnDeny
        && OnRetry == o.OnRetry
        && OnExpandedChanged == o.OnExpandedChanged
        && OnCopied == o.OnCopied
        && OnReady == o.OnReady
        && string.Equals(Class, o.Class, StringComparison.Ordinal)
        && EqualityComparer<AttributeDictionary?>.Default.Equals(Rest, o.Rest);

    protected override void AdoptProps(Component other)
    {
        var o = (ToolCall)other;
        ReleaseReview = o.ReleaseReview;
        if (o._itemExplicit) Item = o._item;
        else if (_itemExplicit)
        {
            _itemExplicit = false;
            _item = null;
        }
        if (o._defaultExpandedExplicit) DefaultExpanded = o._defaultExpanded;
        IsExpanded = o._isExpandedProp;
        IsFlush = o._isFlush;
        if (!ReferenceEquals(_labels, o._labels)) Labels = o._labels!;
        OutputTemplate = o._outputTemplate;
        ShowLiveDuration = o._showLiveDuration;
        ShowRetry = o._showRetry;
        ManagedActions = o._managedActions;
        MotionLevelOverride = o._motionLevelOverride;
        OnApprove = o.OnApprove;
        OnDeny = o.OnDeny;
        OnRetry = o.OnRetry;
        OnExpandedChanged = o.OnExpandedChanged;
        OnCopied = o.OnCopied;
        OnReady = o.OnReady;
        Class = o.Class;
        Rest = o.Rest;
    }

    // ------------------------------------------------------------------ Public API (100% backward compatible + 1:1 TKCode.Arc)

    /// <summary>
    /// The tool invocation shown. Leave unset for the built-in default approval showcase card;
    /// assign <c>null</c> explicitly to render the <c>TKCode.Arc</c> empty row (<c>"No tool call"</c>).
    /// </summary>
    public ToolCallItem? Item
    {
        get => _item;
        set
        {
            bool wasExplicit = _itemExplicit;
            _itemExplicit = true;
            if (wasExplicit && Equals(_item, value)) return;

            var prevEffective = DisplayedItem;
            var prevStatus = EffectiveStatus;
            _item = value;
            _overrideStatus = null;
            CancelActionTimer();

            if (!string.Equals(prevEffective.Id, DisplayedItem.Id, StringComparison.Ordinal))
            {
                _foldExpanded = false;
                _foldHeightEngine.SetExpanded(false, EffectiveMotionLevel, animate: false);
                _foldChevronEngine.SetExpanded(false, EffectiveMotionLevel, animate: false);
            }

            if (IsMounted)
            {
                var nextStatus = EffectiveStatus;
                bool statusChanged = nextStatus != prevStatus && !IsEmpty;
                _shownStatus = nextStatus;
                SyncVisualEngines(animate: statusChanged);
                if (statusChanged)
                {
                    AnnounceStatus(nextStatus);
                }
                // Reconciliation retains the header button, including any previous attribute overrides.
                SyncImperativeDom();
                if (NeedsStructuralRebuild())
                {
                    Invalidate();
                }
                UpdateClock();
            }
        }
    }

    /// <summary>Initial expanded state when uncontrolled. Defaults to <c>true</c> standalone, <c>false</c> when <see cref="IsFlush"/>.</summary>
    public bool DefaultExpanded
    {
        get => _defaultExpanded;
        set
        {
            _defaultExpandedExplicit = true;
            _defaultExpanded = value;
        }
    }

    /// <summary>Controlled expanded state; null (default) manages expand/collapse internally from <see cref="DefaultExpanded"/>.</summary>
    public bool? IsExpanded
    {
        get => _isExpandedProp;
        set
        {
            if (_isExpandedProp == value) return;
            _isExpandedProp = value;
            if (IsMounted)
            {
                ApplyExpandedVisual(EffectiveExpanded, animate: true, automatic: false);
            }
        }
    }

    /// <summary>Drops the standalone 1 px Surface frame (used inside <see cref="ToolCallGroup"/>).</summary>
    public bool IsFlush
    {
        get => _isFlush;
        set
        {
            if (_isFlush == value) return;
            _isFlush = value;
            if (IsMounted) Invalidate();
        }
    }

    /// <summary>Localizable labels, formatters, and announcements.</summary>
    [System.Diagnostics.CodeAnalysis.AllowNull]
    public ToolCallLabels Labels
    {
        get => _labels ?? ToolCallLabels.FromLocalization(ArcLocalization.ResolveManager(this));
        set
        {
            _labels = value;
            if (IsMounted)
            {
                SyncVisualEngines(animate: false);
                Invalidate();
            }
        }
    }

    /// <summary>Optional custom output renderer; returning null falls back to the built-in List/Table/JSON/Text output well.</summary>
    public Func<ToolCallItem, Node?>? OutputTemplate
    {
        get => _outputTemplate;
        set
        {
            _outputTemplate = value;
            if (IsMounted) Invalidate();
        }
    }

    /// <summary>When true, displays a live tabular elapsed duration counter while <see cref="ToolCallStatus.Running"/> (0 DOM rebuilds).</summary>
    public bool ShowLiveDuration
    {
        get => _showLiveDuration;
        set
        {
            if (_showLiveDuration == value) return;
            _showLiveDuration = value;
            if (IsMounted)
            {
                SyncVisualEngines(animate: false);
                UpdateClock();
            }
        }
    }

    /// <summary>When true (default), renders the Retry button on failed tool calls.</summary>
    public bool ShowRetry
    {
        get => _showRetry;
        set
        {
            if (_showRetry == value) return;
            _showRetry = value;
            if (IsMounted) Invalidate();
        }
    }

    /// <summary>
    /// When true, clicking Allow, Deny, or Retry only invokes callbacks without auto-transitioning internal status.
    /// Defaults to false for backward compatibility with standalone self-simulating cards.
    /// </summary>
    public bool ManagedActions
    {
        get => _managedActions;
        set => _managedActions = value;
    }

    /// <summary>Optional per-instance motion override (defaults to <see cref="ArcThemeManager.MotionLevel"/>).</summary>
    public ArcMotionLevel? MotionLevelOverride
    {
        get => _motionLevelOverride;
        set
        {
            if (_motionLevelOverride == value) return;
            _motionLevelOverride = value;
            if (IsMounted)
            {
                OnMotionLevelChanged();
            }
        }
    }

    // Callbacks (100% backward compatible + 1:1 TKCode.Arc)
    public Action<ToolCallItem>? OnApprove { get; set; }
    public Action<ToolCallItem>? OnDeny { get; set; }
    public Action<ToolCallItem>? OnRetry { get; set; }
    public Action<bool, bool>? OnExpandedChanged { get; set; }
    public Action<ToolCallItem, string>? OnCopied { get; set; }
    public Action<ToolCall>? OnReady { get; set; }

    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    /// <summary>The item rendered on screen (<see cref="Item"/>, default showcase item, or empty item).</summary>
    public ToolCallItem DisplayedItem => _itemExplicit ? (_item ?? s_emptyItem) : s_defaultItem;

    /// <summary>Whether the row is in the explicit empty state (<c>Item = null</c>).</summary>
    public bool IsEmpty => _itemExplicit && _item is null;

    /// <summary>Effective execution status currently displayed.</summary>
    public ToolCallStatus EffectiveStatus => _overrideStatus ?? DisplayedItem.Status;

    /// <summary>Whether the Input/Output panel is currently expanded.</summary>
    public bool EffectiveExpanded
    {
        get
        {
            if (IsEmpty) return false;
            if (_isExpandedProp.HasValue) return _isExpandedProp.Value;
            if (_uncontrolledExpanded.HasValue) return _uncontrolledExpanded.Value;
            if (_defaultExpandedExplicit) return _defaultExpanded;
            return !_isFlush;
        }
    }

    /// <summary>Meta string currently shown on the right of the head (or null).</summary>
    public string? MetaText => IsEmpty ? null : ToolCallFormat.MetaText(DisplayedItem, EffectiveLabels, _isCompact, _isTight, EffectiveStatus);

    // Internal hooks for ToolCallGroup & Fidelity tests
    internal Action? OnUserToggledInternal { get; set; }
    internal Func<ToolCallItem, ToolCallActionKind, bool>? OnGroupActionInternal { get; set; }

    internal int BuildCount => _buildCount;
    internal bool IsClockRunning => _frameTimer is not null;
    internal bool IsCompact => _isCompact;
    internal bool ReleaseReview { get; set; }
    private ArcDesignTokens CallTokens => ReleaseReview ? ArcSpecialAiParts.ExampleTokens : ArcThemeManager.PeekTokens();
    internal bool IsTight => _isTight;
    internal bool IsFoldExpanded => _foldExpanded;
    internal string LastAnnouncement => _lastAnnouncement;
    internal IReadOnlyList<string> Announcements => _announcements;
    internal string? LastCopiedInput => _lastCopiedInput;
    internal string? LastCopiedOutput => _lastCopiedOutput;
    internal ToolCallStatusGlyphEngine StatusGlyphEngine => _statusEngine;
    internal ToolCallTextEngine TitleTextEngine => _titleEngine;
    internal ToolCallChevronEngine ChevronEngine => _chevronEngine;
    internal ToolCallCopyGlyphEngine InputCopyEngine => _inputCopyEngine;
    internal ToolCallCopyGlyphEngine OutputCopyEngine => _outputCopyEngine;
    internal ToolCallJsonEngine JsonEngine => _jsonEngine;
    internal ToolCallHeightEngine BodyHeightEngine => _bodyHeightEngine;
    internal ToolCallBackdropEngine BackdropEngine => _backdropEngine;

    internal void Advance(double seconds) => StepEngines(Math.Max(0.0, seconds), EffectiveMotionLevel);

    private ArcMotionLevel EffectiveMotionLevel => _motionLevelOverride ?? ArcThemeManager.MotionLevel;
    private ToolCallLabels EffectiveLabels =>
        _labels ?? ToolCallLabels.ResolveCached(ArcLocalization.ResolveManager(this));

    // ------------------------------------------------------------------ Public actions

    /// <summary>Toggles the Input/Output disclosure panel as the user would.</summary>
    public void Toggle()
    {
        if (IsEmpty && !EffectiveExpanded)
        {
            return;
        }
        bool next = !EffectiveExpanded;
        if (!_isExpandedProp.HasValue)
        {
            _uncontrolledExpanded = next;
        }
        ApplyExpandedVisual(next, animate: true, automatic: false);
        OnUserToggledInternal?.Invoke();
    }

    /// <summary>Triggers the Allow action on an Approval call.</summary>
    public void Approve() => HandleAction(ToolCallActionKind.Approve);

    /// <summary>Triggers the Deny action on an Approval call.</summary>
    public void Deny() => HandleAction(ToolCallActionKind.Deny);

    /// <summary>Triggers the Retry action on an Error call.</summary>
    public void Retry() => HandleAction(ToolCallActionKind.Retry);

    /// <summary>Toggles the Output fold ("Show N more" / "Show less") smoothly with 0 DOM rebuilds.</summary>
    public void ToggleFold()
    {
        if (_foldCollapsedHeight <= 0f) return;
        _foldExpanded = !_foldExpanded;
        var motion = EffectiveMotionLevel;
        _foldHeightEngine.SetExpanded(_foldExpanded, motion, animate: true);
        _foldChevronEngine.SetExpanded(_foldExpanded, motion, animate: true);
        SyncFoldImperative();
        UpdateClock();
    }

    // ------------------------------------------------------------------ Lifecycle

    protected override void OnMount()
    {
        if (!_themeSubscribed)
        {
            ArcThemeManager.Changed += _onThemeChanged;
            _themeSubscribed = true;
        }
        EnsureInitialized();
        SyncVisualEngines(animate: false);
        SyncImperativeDom();
        UpdateClock();

        if (!_readyFired)
        {
            _readyFired = true;
            OnReady?.Invoke(this);
        }
    }

    protected override void OnUnmount()
    {
        StopClock();
        CancelActionTimer();
        _inputCopyEngine.Reset();
        _outputCopyEngine.Reset();
        if (_themeSubscribed)
        {
            ArcThemeManager.Changed -= _onThemeChanged;
            _themeSubscribed = false;
        }
    }

    private void EnsureInitialized()
    {
        if (_initialized) return;
        _initialized = true;
        var motion = EffectiveMotionLevel;
        _shownStatus = EffectiveStatus;
        _statusEngine.SetStatus(_shownStatus, motion, animate: false);
        _bodyHeightEngine.SetExpanded(EffectiveExpanded, motion, animate: false);
        _chevronEngine.SetExpanded(EffectiveExpanded, motion, animate: false);
        _foldHeightEngine.SetExpanded(_foldExpanded, motion, animate: false);
        _foldChevronEngine.SetExpanded(_foldExpanded, motion, animate: false);
        _backdropEngine.SetApproval(!IsEmpty && _shownStatus == ToolCallStatus.Approval, motion, animate: false);
    }

    private void HandleThemeChanged(ArcThemeState _)
    {
        if (!IsMounted) return;
        _icons.Clear();
        _jsonEngine.InvalidateTheme();
        SyncVisualEngines(animate: false);
        InvalidateAllSurfaces();
        UpdateClock();
    }

    private void OnMotionLevelChanged()
    {
        var motion = EffectiveMotionLevel;
        if (motion != ArcMotionLevel.Full)
        {
            _statusEngine.Snap();
            _titleEngine.Snap(motion);
            _chevronEngine.Snap();
            _backdropEngine.Snap();
            _bodyHeightEngine.Snap();
            _foldHeightEngine.Snap();
            _foldChevronEngine.Snap();
            SyncImperativeDom();
        }
        InvalidateAllSurfaces();
        UpdateClock();
    }

    // ------------------------------------------------------------------ Build (structural DOM only — 0 per-frame rebuilds!)

    protected override Node Build()
    {
        _buildCount++;
        _ = _labels is null ? ToolCallLabels.ResolveCached(ArcLocalization.ResolveManager(this)) : null;
        EnsureInitialized();

        var item = DisplayedItem;
        var status = EffectiveStatus;
        var labels = EffectiveLabels;
        bool empty = IsEmpty;
        bool expanded = EffectiveExpanded;

        _builtStatus = status;
        _builtEmpty = empty;
        _builtItemId = item.Id;
        _builtMessage = item.Message;
        _builtArgCount = item.Input.Count;
        _builtOutput = item.EffectiveOutput;

        SyncVisualEngines(animate: false);

        // 1. Retained backdrop surface (Approval 3% Accent fill + 50% Accent 1px outline + Head 75% SurfaceMuted hover wash)
        var backdrop = new DrawingSurface(_paintBackdrop)
        {
            Ref = _backdropRef,
            ClipToBounds = false,
            Class = "pointer-events-none absolute inset-0 block",
            OnContentBoxChanged = (box, _) =>
            {
                if (box.Width > 1f)
                {
                    UpdateWidth(box.Width);
                }
                if (_headContentRef.Current is { } headEl && headEl.BoundingRect.IsFinite && headEl.BoundingRect.Height > 1f)
                {
                    _backdropEngine.HeadHeight = headEl.BoundingRect.Height;
                }
            },
        };
        backdrop.Attributes["aria-hidden"] = "true";

        // 2. Head row: Mark | Title (shimmer/swap surface) | Meta (tabular surface) / Actions | Status | Chevron
        var markNode = ArcSpecialAiParts.Glyph(
            empty ? ArcIcons.Wrench : (item.ToolMark ?? ArcIcons.Wrench),
            ArcSpecialAiParts.Cn("shrink-0 pointer-events-none", empty || status == ToolCallStatus.Denied ? "text-muted" : "text-foreground"));
        if (!empty && item.ToolMarkColor is { } markColor)
        {
            markNode.Style = "color:" + ArcSpecialAiParts.CssColor(markColor) + ";";
        }
        markNode.Attributes["data-slot"] = "arc-tool-call-mark";

        var titleSurface = new DrawingSurface(_paintTitle)
        {
            Ref = _titleSurfaceRef,
            Measure = _measureTitle,
            ClipToBounds = false,
            Class = "block w-full min-w-0 text-[13px] leading-[20px] select-none pointer-events-none",
        };
        titleSurface.Attributes["data-slot"] = "arc-tool-call-title";

        var metaSurface = new DrawingSurface(_paintMeta)
        {
            Ref = _metaSurfaceRef,
            Measure = _measureMeta,
            ClipToBounds = false,
            Class = "block shrink-0 text-[12px] leading-[16.8px] select-none pointer-events-none",
        };
        metaSurface.Attributes["data-slot"] = "arc-tool-call-meta";

        var statusSurface = new DrawingSurface(_paintStatus)
        {
            Ref = _statusSurfaceRef,
            Measure = static ctx =>
            {
                float sz = ToolCallTokens.ResolveIconSize(ctx.Style, "--arc-tool-call-icon-size", null, ToolCallTokens.HeadCell);
                return new Size(sz, sz);
            },
            ClipToBounds = false,
            Role = Role.Image,
            AriaLabel = empty ? string.Empty : ToolCallFormat.StatusWords(item, labels, status),
            Class = empty ? "hidden" : "block shrink-0 select-none pointer-events-none",
        };
        statusSurface.Attributes["data-slot"] = "arc-tool-call-status";

        var chevronSurface = new DrawingSurface(_paintChevron)
        {
            Ref = _chevronSurfaceRef,
            Measure = static ctx =>
            {
                float sz = ToolCallTokens.ResolveIconSize(ctx.Style, "--arc-tool-call-chevron-size", "--arc-tool-call-icon-size", ToolCallTokens.HeadCell);
                return new Size(sz, sz);
            },
            ClipToBounds = false,
            Class = empty ? "hidden" : "block shrink-0 select-none pointer-events-none",
        };
        chevronSurface.Attributes["aria-hidden"] = "true";
        chevronSurface.Attributes["data-slot"] = "arc-tool-call-chevron";

        // Inline action buttons (Retry / Deny + Allow) rendered only for Error / Approval
        bool showActions = !empty && (status == ToolCallStatus.Approval || (status == ToolCallStatus.Error && _showRetry));
        Node? actionsNode = showActions
            ? BuildActionsNode(item, status, labels)
            : null;

        bool withNote = !empty && ToolCallFormat.ShowsNote(status, item.Message);
        var titleColumn = new Div
        {
            Class = "flex min-w-0 flex-1 flex-col gap-0.5",
            Children = [titleSurface],
        };
        var topLineChildren = new NodeList(6) { markNode, titleColumn };
        if (actionsNode is not null && !_isCompact)
        {
            topLineChildren.Add(actionsNode);
        }
        else if (!empty)
        {
            topLineChildren.Add(metaSurface);
        }
        if (!empty)
        {
            topLineChildren.Add(statusSurface);
            topLineChildren.Add(chevronSurface);
        }

        var topLine = new Div
        {
            Class = "flex w-full items-center gap-2 min-h-[20px]",
            Children = topLineChildren,
        };
        var headRows = new NodeList(3) { topLine };
        if (withNote)
        {
            var note = new UIText(item.Message!)
            {
                Ref = _noteRef,
                Class = "text-xs leading-4 text-secondary pointer-events-none "
                    + (_isCompact ? "mt-0.5 pl-6 whitespace-normal" : "truncate"),
            };
            note.Attributes["data-slot"] = "arc-tool-call-note";
            if (_isCompact) headRows.Add(note);
            else
            {
                titleColumn.Children.Add(note);
                // The side action is centered across both lines. The icons follow the title.
                markNode.Class = markNode.Class.Text + " self-start mt-0.5";
                statusSurface.Class = statusSurface.Class.Text + " self-start mt-0.5";
                chevronSurface.Class = chevronSurface.Class.Text + " self-start mt-0.5";
            }
        }
        if (actionsNode is not null && _isCompact)
        {
            headRows.Add(new Div
            {
                Class = "pl-6 pt-2.5 flex items-center gap-1.5",
                Children = [actionsNode],
            });
        }

        // Full-row toggle button sits behind the interactive actions so clicking anywhere on the row expands/collapses
        var toggleBgBtn = new UIButton
        {
            Ref = _headBtnRef,
            AriaLabel = empty ? labels.EmptyTitle : ToolCallFormat.RowName(item, labels, status),
            Class = ArcSpecialAiParts.Cn(
                "absolute inset-0 h-full w-full rounded-[12px] border-0 bg-transparent focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-inset focus-visible:ring-focus-ring",
                empty ? "cursor-default" : "cursor-pointer"),
            OnClick = _ => Toggle(),
            OnPointerEnter = _ => SetHeadHovered(true),
            OnPointerLeave = _ => SetHeadHovered(false),
        };
        toggleBgBtn.Attributes["type"] = "button";
        toggleBgBtn.Attributes["aria-expanded"] = expanded ? "true" : "false";
        toggleBgBtn.Attributes["data-slot"] = "arc-tool-call-header";

        var headContent = new Div
        {
            Ref = _headContentRef,
            Class = "relative z-10 flex w-full min-h-[42px] flex-col justify-center px-2.5 py-2.5 pointer-events-none",
            Children = headRows,
        };

        var headWrap = new Div
        {
            Class = "relative w-full min-h-[42px]",
            Children = [toggleBgBtn, headContent],
        };

        // 3. Collapsible Input / Output body (animated imperatively via _bodyHeightEngine -> 0 per-frame DOM rebuilds!)
        var rootChildren = new NodeList(4) { backdrop, headWrap };

        if (!empty)
        {
            var bodyContent = BuildBodyContent(item, status, labels);
            var bodyInner = new Div
            {
                Ref = _bodyInnerRef,
                Class = _isCompact ? "flex flex-col px-2.5 pb-2.5" : "flex flex-col pl-[34px] pr-2.5 pb-2.5",
                Children = [bodyContent],
            };

            var bodyClip = new Div
            {
                Ref = _bodyClipRef,
                Class = "w-full overflow-hidden",
                Style = BuildBodyClipStyle(),
                Children = [bodyInner],
            };
            bodyClip.Attributes["data-slot"] = "arc-tool-call-body";
            bodyClip.Attributes["data-open"] = expanded ? "true" : "false";
            bodyClip.Attributes["aria-hidden"] = expanded ? "false" : "true";
            rootChildren.Add(bodyClip);
        }

        // 4. Polite screen-reader live region
        var announcer = new Span
        {
            Ref = _announcerRef,
            Class = "sr-only",
            AriaLabel = _lastAnnouncement,
        };
        announcer.Attributes["role"] = "status";
        announcer.Attributes["aria-live"] = "polite";
        announcer.Attributes["aria-atomic"] = "true";
        announcer.Attributes["data-slot"] = "arc-tool-call-announcer";
        rootChildren.Add(announcer);

        var innerPanel = new Div
        {
            Class = "relative flex w-full flex-col rounded-[12px]",
            Children = rootChildren,
        };

        var root = new Div
        {
            Ref = _rootRef,
            Children = [innerPanel],
        };
        ApplyRootDataAttributes(root, status, expanded, empty);

        string frameClass = _isFlush
            ? "relative flex w-full flex-col rounded-[12px] bg-transparent p-0 text-foreground"
            : "relative flex w-full max-w-[560px] flex-col rounded-[16px] border border-border bg-surface p-1 text-foreground";

        return ArcSpecialAiParts.Style(root, "arc-tool-call", frameClass, Class, Rest);
    }

    private Node BuildActionsNode(ToolCallItem item, ToolCallStatus status, ToolCallLabels labels)
    {
        string title = item.TitleFor(status);
        var buttons = new NodeList(2);

        if (status == ToolCallStatus.Error)
        {
            var retryBtn = new UIButton
            {
                AriaLabel = labels.ActionName(labels.Retry, title),
                Class = "pointer-events-auto inline-flex h-8 cursor-pointer items-center gap-2 rounded-[12px] border border-border bg-surface px-3 text-[13px] font-medium text-foreground transition-colors hover:bg-surface-muted focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                OnClick = e =>
                {
                    e.StopPropagation();
                    HandleAction(ToolCallActionKind.Retry);
                },
                Children =
                [
                    ArcSpecialAiParts.Glyph(ArcIcons.RotateCcw, "size-4 shrink-0 pointer-events-none"),
                    new UIText(labels.Retry),
                ],
            };
            retryBtn.Attributes["type"] = "button";
            retryBtn.Attributes["data-slot"] = "arc-tool-call-retry";
            buttons.Add(retryBtn);
        }
        else if (status == ToolCallStatus.Approval)
        {
            var denyBtn = new UIButton
            {
                AriaLabel = labels.ActionName(labels.Deny, title),
                Class = "pointer-events-auto inline-flex h-8 cursor-pointer items-center rounded-[12px] border border-border bg-surface px-3 text-[13px] font-medium text-foreground transition-colors hover:bg-surface-muted focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                OnClick = e =>
                {
                    e.StopPropagation();
                    HandleAction(ToolCallActionKind.Deny);
                },
                Children = [new UIText(labels.Deny)],
            };
            denyBtn.Attributes["type"] = "button";
            denyBtn.Attributes["data-slot"] = "arc-tool-call-deny";

            var allowBtn = new UIButton
            {
                AriaLabel = labels.ActionName(labels.Allow, title),
                Class = "pointer-events-auto inline-flex h-8 cursor-pointer items-center rounded-[12px] border-0 bg-accent px-3.5 text-[13px] font-medium text-accent-foreground transition-colors hover:bg-accent-strong focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                OnClick = e =>
                {
                    e.StopPropagation();
                    HandleAction(ToolCallActionKind.Approve);
                },
                Children = [new UIText(labels.Allow)],
            };
            allowBtn.Attributes["type"] = "button";
            allowBtn.Attributes["data-slot"] = "arc-tool-call-approve";

            buttons.Add(denyBtn);
            buttons.Add(allowBtn);
        }

        var wrap = new Div
        {
            Ref = _actionsWrapRef,
            Class = "pointer-events-auto flex shrink-0 items-center gap-1",
            Children = buttons,
        };
        wrap.Attributes["data-slot"] = "arc-tool-call-actions";
        return wrap;
    }

    private Node BuildBodyContent(ToolCallItem item, ToolCallStatus status, ToolCallLabels labels)
    {
        var sections = new NodeList(2);

        // Reset fold tracking before building output
        _foldCollapsedHeight = 0f;
        _foldFullHeight = 0f;

        if (item.Input.Count > 0)
        {
            sections.Add(BuildInputSection(item, labels));
        }

        sections.Add(BuildOutputSection(item, status, labels));

        return new Div
        {
            Class = "flex w-full flex-col gap-2",
            Children = sections,
        };
    }

    private Node BuildInputSection(ToolCallItem item, ToolCallLabels labels)
    {
        var rows = new NodeList(item.Input.Count);
        for (int i = 0; i < item.Input.Count; i++)
        {
            var arg = item.Input[i];
            rows.Add(new Div
            {
                Key = FormattableString.Invariant($"arg-{i}-{arg.Key}"),
                Class = "flex items-baseline gap-4 font-mono text-xs leading-5",
                Children =
                [
                    new UIText(arg.Key) { Class = "shrink-0 text-muted" },
                    new UIText(arg.Value) { Class = "min-w-0 flex-1 break-all text-foreground" },
                ],
            });
        }

        var well = BuildWell(new Div { Class = "flex flex-col", Children = rows }, "px-3 py-2");
        var copyBtn = BuildCopyButton(
            labels.CopyInput,
            "arc-tool-call-copy-input",
            _inputCopySurfaceRef,
            _paintInputCopy,
            isInput: true,
            () => ToolCallJson.FormatArguments(item.Input));

        return BuildSection(labels.Input, "arc-tool-call-input", well, copyBtn);
    }

    private Node BuildOutputSection(ToolCallItem item, ToolCallStatus status, ToolCallLabels labels)
    {
        switch (status)
        {
            case ToolCallStatus.Error:
            {
                string reason = string.IsNullOrEmpty(item.Message) ? labels.FailedStatus(null) : item.Message!;
                var errWell = BuildWell(
                    new UIText(reason) { Class = "text-sm leading-[19.6px] text-foreground whitespace-pre-wrap" },
                    "px-3 py-2.5");
                var copyErr = BuildCopyButton(
                    labels.CopyError,
                    "arc-tool-call-copy-error",
                    _outputCopySurfaceRef,
                    _paintOutputCopy,
                    isInput: false,
                    () => reason);
                return BuildSection(labels.Error, "arc-tool-call-output", errWell, copyErr);
            }
            case ToolCallStatus.Approval:
                return BuildSection(labels.Output, "arc-tool-call-output", BuildPlaceholderWell(labels.ApprovalPlaceholder), null);
            case ToolCallStatus.Denied:
                return BuildSection(labels.Output, "arc-tool-call-output", BuildPlaceholderWell(labels.DeniedPlaceholder), null);
            case ToolCallStatus.Running:
                return BuildSection(labels.Output, "arc-tool-call-output", BuildPlaceholderWell(labels.RunningPlaceholder), null);
        }

        // Custom OutputTemplate takes precedence when matched
        if (_outputTemplate is not null && _outputTemplate(item) is { } custom)
        {
            return BuildSection(labels.Output, "arc-tool-call-output", BuildWell(custom, "px-3 py-2.5"), null);
        }

        var output = item.EffectiveOutput;
        var copyOut = output is null
            ? null
            : BuildCopyButton(
                labels.CopyOutput,
                "arc-tool-call-copy-output",
                _outputCopySurfaceRef,
                _paintOutputCopy,
                isInput: false,
                output.ToClipboardText);

        Node well = output switch
        {
            ToolCallListOutput list => BuildListWell(list, labels),
            ToolCallTableOutput table => BuildTableWell(table, labels),
            ToolCallJsonOutput json => BuildJsonWell(json, labels),
            ToolCallTextOutput text => BuildWell(
                new UIText(text.Text) { Class = "text-sm leading-[19.6px] text-secondary whitespace-pre-wrap" },
                "px-3 py-2.5"),
            _ => BuildPlaceholderWell(labels.EmptyOutput),
        };

        return BuildSection(labels.Output, "arc-tool-call-output", well, copyOut);
    }

    private Node BuildListWell(ToolCallListOutput list, ToolCallLabels labels)
    {
        var rows = new NodeList(list.Items.Count);
        for (int i = 0; i < list.Items.Count; i++)
        {
            var entry = list.Items[i];
            var cells = new NodeList(3);
            if (!string.IsNullOrEmpty(entry.Lead))
            {
                cells.Add(new UIText(entry.Lead!) { Class = "shrink-0 font-mono text-xs leading-[16.8px] tabular-nums text-muted" });
            }
            cells.Add(new UIText(entry.Title) { Class = "min-w-0 flex-1 truncate text-sm leading-[19.6px] text-foreground" });
            if (!string.IsNullOrEmpty(entry.Tag))
            {
                cells.Add(new UIText(entry.Tag!) { Class = "shrink-0 text-xs leading-[16.8px] text-secondary" });
            }
            rows.Add(new Div
            {
                Key = FormattableString.Invariant($"list-{i}"),
                Class = "flex h-8 items-center gap-3",
                Children = cells,
            });
        }

        var listNode = new Div { Class = "flex w-full flex-col", Children = rows };
        int hidden = list.Items.Count - ToolCallTokens.FoldRows;
        float foldedH = ToolCallTokens.FoldRows * ToolCallTokens.ListRowHeight;
        float fullH = list.Items.Count * ToolCallTokens.ListRowHeight;
        return BuildFoldableWell(listNode, hidden, foldedH, fullH, labels.ShowMoreRows, labels, "px-3 py-[3px]", "px-3 pt-1 pb-1.5");
    }

    private Node BuildTableWell(ToolCallTableOutput table, ToolCallLabels labels)
    {
        int colCount = table.Columns.Count;
        for (int r = 0; r < table.Rows.Count; r++)
        {
            colCount = Math.Max(colCount, table.Rows[r].Count);
        }

        var rows = new NodeList(table.Rows.Count + 1);

        // Header row with hairline bottom border
        var headerCells = new NodeList(colCount);
        for (int c = 0; c < colCount; c++)
        {
            string colName = c < table.Columns.Count ? table.Columns[c] : string.Empty;
            headerCells.Add(new UIText(colName)
            {
                Key = FormattableString.Invariant($"th-{c}"),
                Class = c == colCount - 1
                    ? "min-w-[80px] flex-1 text-xs leading-[16.8px] text-muted"
                    : "min-w-[96px] shrink-0 text-xs leading-[16.8px] text-muted",
            });
        }
        rows.Add(new Div
        {
            Key = "thead",
            Class = "flex h-[30px] items-center gap-4 border-b border-border",
            Children = headerCells,
        });

        // Body rows
        for (int r = 0; r < table.Rows.Count; r++)
        {
            var dataRow = table.Rows[r];
            var cells = new NodeList(colCount);
            for (int c = 0; c < colCount; c++)
            {
                cells.Add(new UIText(ToolCallTableOutput.CellText(dataRow, c))
                {
                    Key = FormattableString.Invariant($"td-{r}-{c}"),
                    Class = c == colCount - 1
                        ? "min-w-[80px] flex-1 font-mono text-xs leading-[16.8px] tabular-nums text-foreground"
                        : "min-w-[96px] shrink-0 font-mono text-xs leading-[16.8px] tabular-nums text-foreground",
                });
            }
            rows.Add(new Div
            {
                Key = FormattableString.Invariant($"tr-{r}"),
                Class = "flex h-[30px] items-center gap-4",
                Children = cells,
            });
        }

        var scroller = new Div
        {
            Class = "w-full overflow-x-auto",
            Children = [new Div { Class = "flex min-w-max flex-col", Children = rows }],
        };

        int hidden = table.Rows.Count - ToolCallTokens.FoldRows;
        float foldedH = (ToolCallTokens.FoldRows + 1) * ToolCallTokens.TableRowHeight;
        float fullH = (table.Rows.Count + 1) * ToolCallTokens.TableRowHeight;
        return BuildFoldableWell(scroller, hidden, foldedH, fullH, labels.ShowMoreRows, labels, "px-3 py-1", "px-3 pt-1 pb-1.5");
    }

    private Node BuildJsonWell(ToolCallJsonOutput json, ToolCallLabels labels)
    {
        string formatted = json.Json;
        _jsonEngine.SetJson(formatted);

        var jsonSurface = new DrawingSurface(_paintJson)
        {
            Ref = _jsonSurfaceRef,
            Measure = _measureJson,
            ClipToBounds = false,
            Role = Role.Image,
            AriaLabel = formatted,
            Class = "block select-none",
        };
        jsonSurface.Attributes["data-slot"] = "arc-tool-call-json";

        var scroller = new Div
        {
            Class = "w-full overflow-x-auto",
            Children = [jsonSurface],
        };

        int hidden = _jsonEngine.LineCount - ToolCallTokens.FoldLines;
        float foldedH = ToolCallTokens.FoldLines * ToolCallTokens.JsonLineHeight;
        float fullH = _jsonEngine.NaturalHeight;
        return BuildFoldableWell(scroller, hidden, foldedH, fullH, labels.ShowMoreLines, labels, "px-3 py-2.5", "px-3 pt-2.5 pb-1.5");
    }

    private Node BuildFoldableWell(
        Node content,
        int hidden,
        float foldedHeight,
        float fullHeight,
        Func<int, string> showMore,
        ToolCallLabels labels,
        string normalPadding,
        string foldedPadding)
    {
        if (hidden <= 0)
        {
            return BuildWell(content, normalPadding);
        }

        _foldCollapsedHeight = foldedHeight;
        _foldFullHeight = MathF.Max(foldedHeight, fullHeight);

        var inner = new Div
        {
            Ref = _foldInnerRef,
            Children = [content],
        };

        var clip = new Div
        {
            Ref = _foldClipRef,
            Class = "w-full overflow-hidden",
            Style = BuildFoldClipStyle(),
            Children = [inner],
        };

        string moreText = showMore(hidden);
        string foldText = _foldExpanded ? labels.ShowLess : moreText;
        var foldChevron = new DrawingSurface(_paintFoldChevron)
        {
            Ref = _foldChevronRef,
            Measure = static _ => new Size(14f, 14f),
            ClipToBounds = false,
            Class = "block size-3.5 shrink-0 pointer-events-none",
        };
        foldChevron.Attributes["aria-hidden"] = "true";

        var foldMoreLabel = new UIText(moreText)
        {
            Ref = _foldMoreLabelRef,
            Class = "text-xs leading-[16.8px]",
            Style = _foldExpanded ? "display:none;" : "display:inline;",
        };

        var foldLessLabel = new UIText(labels.ShowLess)
        {
            Ref = _foldLessLabelRef,
            Class = "text-xs leading-[16.8px]",
            Style = _foldExpanded ? "display:inline;" : "display:none;",
        };

        var foldBtn = new UIButton
        {
            Ref = _foldBtnRef,
            AriaLabel = foldText,
            Class = "mt-1 -ml-1.5 inline-flex h-7 cursor-pointer items-center gap-1.5 rounded-[8px] border-0 bg-transparent pl-1.5 pr-2 text-xs text-secondary transition-colors hover:bg-border hover:text-foreground focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
            OnClick = _ => ToggleFold(),
            Children = [foldChevron, foldMoreLabel, foldLessLabel],
        };
        foldBtn.Attributes["type"] = "button";
        foldBtn.Attributes["aria-expanded"] = _foldExpanded ? "true" : "false";
        foldBtn.Attributes["data-slot"] = "arc-tool-call-fold";
        foldBtn.Attributes["data-hidden-count"] = hidden.ToString(CultureInfo.InvariantCulture);

        return BuildWell(new Div { Class = "flex flex-col items-start", Children = [clip, foldBtn] }, foldedPadding);
    }

    private static Node BuildSection(string heading, string slot, Node well, Node? copyButton)
    {
        var headChildren = new NodeList(2)
        {
            new UIText(heading) { Class = "text-xs leading-[16.8px] text-muted select-none" },
        };
        if (copyButton is not null)
        {
            headChildren.Add(copyButton);
        }

        var section = new Div
        {
            Role = Role.Group,
            AriaLabel = heading,
            Class = "flex w-full flex-col",
            Children =
            [
                new Div
                {
                    Class = "flex h-6 items-center justify-between",
                    Children = headChildren,
                },
                well,
            ],
        };
        section.Attributes["data-slot"] = slot;
        return section;
    }

    private static Node BuildWell(Node content, string paddingClass)
        => new Div
        {
            Class = ArcSpecialAiParts.Cn("w-full rounded-[14px] bg-surface-muted", paddingClass),
            Children = [content],
        };

    private static Node BuildPlaceholderWell(string text)
        => BuildWell(new UIText(text) { Class = "text-sm leading-[19.6px] text-muted" }, "px-3 py-2.5");

    private Node BuildCopyButton(
        string label,
        string slot,
        Ref<Element> surfaceRef,
        Action<DrawingSurfacePaintContext> paint,
        bool isInput,
        Func<string> textProvider)
    {
        var surface = new DrawingSurface(paint)
        {
            Ref = surfaceRef,
            Measure = static _ => new Size(ToolCallTokens.CopyIconSize, ToolCallTokens.CopyIconSize),
            ClipToBounds = false,
            Class = "block size-4 pointer-events-none",
        };
        surface.Attributes["aria-hidden"] = "true";

        var btn = new UIButton
        {
            AriaLabel = label,
            Class = "-mr-1 inline-flex size-6 cursor-pointer items-center justify-center rounded-[9px] border-0 bg-transparent text-secondary transition-colors hover:bg-surface-muted hover:text-foreground focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
            OnPointerEnter = _ =>
            {
                if (isInput) _inputCopyHovered = true;
                else _outputCopyHovered = true;
                (surfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
            },
            OnPointerLeave = _ =>
            {
                if (isInput) _inputCopyHovered = false;
                else _outputCopyHovered = false;
                (surfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
            },
            OnClick = _ => HandleCopy(label, isInput, textProvider),
            Children = [surface],
        };
        btn.Attributes["type"] = "button";
        btn.Attributes["data-slot"] = slot;
        return btn;
    }

    // ------------------------------------------------------------------ Actions & Imperative Sync

    internal enum ToolCallActionKind { Approve, Deny, Retry }

    private void HandleAction(ToolCallActionKind kind)
    {
        if (IsEmpty) return;
        var item = DisplayedItem;

        // 1. Let enclosing ToolCallGroup handle bubbling first
        if (OnGroupActionInternal is not null && OnGroupActionInternal(item, kind))
        {
            return;
        }

        // 2. Fire local callbacks
        switch (kind)
        {
            case ToolCallActionKind.Approve: OnApprove?.Invoke(item); break;
            case ToolCallActionKind.Deny: OnDeny?.Invoke(item); break;
            case ToolCallActionKind.Retry: OnRetry?.Invoke(item); break;
        }

        if (_managedActions)
        {
            return;
        }

        // 3. Forward to Simulation if item is simulation-driven
        if (item.Simulation is { } sim)
        {
            if (kind != ToolCallActionKind.Deny)
            {
                _pendingAnnouncementNote = EffectiveLabels.SimulatedNote;
            }
            bool taken = kind switch
            {
                ToolCallActionKind.Approve => sim.Approve(item),
                ToolCallActionKind.Deny => sim.Deny(item),
                _ => sim.Retry(item),
            };
            if (taken) return;
        }

        // 4. Standalone self-contained behavior (100% backward compatible with existing AwA.Arc ToolCall)
        if (kind == ToolCallActionKind.Deny)
        {
            TransitionLocalStatus(ToolCallStatus.Denied);
        }
        else
        {
            TransitionLocalStatus(ToolCallStatus.Running);
            CancelActionTimer();
            var clock = Root?.Clock;
            if (clock is null)
            {
                TransitionLocalStatus(ToolCallStatus.Success);
                return;
            }
            _actionTimer = clock.Schedule(TimeSpan.FromMilliseconds(650), () =>
            {
                _actionTimer = null;
                TransitionLocalStatus(ToolCallStatus.Success);
            });
        }
    }

    private void TransitionLocalStatus(ToolCallStatus next)
    {
        if (EffectiveStatus == next) return;
        _overrideStatus = next;
        _shownStatus = next;
        SyncVisualEngines(animate: true);
        AnnounceStatus(next);
        SyncImperativeDom();
        Invalidate();
        UpdateClock();
    }

    private void CancelActionTimer()
    {
        _actionTimer?.Dispose();
        _actionTimer = null;
    }

    private void HandleCopy(string label, bool isInput, Func<string> textProvider)
    {
        string text = textProvider() ?? string.Empty;
        if (isInput) _lastCopiedInput = text;
        else _lastCopiedOutput = text;

        bool copied = true;
        try
        {
            if (Root?.Input.Clipboard is { } clipboard)
            {
                _ = clipboard.SetTextAsync(text);
            }
        }
        catch
        {
            copied = false;
        }

        var labels = EffectiveLabels;
        Announce($"{label}: {(copied ? labels.Copied : labels.CopyFailed)}");
        OnCopied?.Invoke(DisplayedItem, text);

        if (copied)
        {
            var engine = isInput ? _inputCopyEngine : _outputCopyEngine;
            engine.TriggerCopied(EffectiveMotionLevel);
            ((isInput ? _inputCopySurfaceRef : _outputCopySurfaceRef).Current as DrawingSurfaceElement)?.InvalidatePaint();
            UpdateClock();
        }
    }

    private void SetHeadHovered(bool hovered)
    {
        if (_headHovered == hovered) return;
        _headHovered = hovered;
        var motion = EffectiveMotionLevel;
        _backdropEngine.SetHovered(hovered && !IsEmpty, motion);
        _chevronEngine.SetHovered(hovered && !IsEmpty, motion);
        (_backdropRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        (_chevronSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        UpdateClock();
    }

    private void UpdateWidth(float width)
    {
        bool compact = width < ToolCallTokens.CompactWidth;
        bool tight = width < ToolCallTokens.TightWidth;
        if (compact == _isCompact && tight == _isTight) return;

        bool compactChanged = compact != _isCompact;
        _isCompact = compact;
        _isTight = tight;

        SyncVisualEngines(animate: false);
        SyncImperativeDom();
        // If actions need to relocate between inline and stacked-below-note on compact breakpoint, rebuild once.
        if (compactChanged && ToolCallFormat.ShowsActions(EffectiveStatus))
        {
            Invalidate();
        }
    }

    private void ApplyExpandedVisual(bool open, bool animate, bool automatic)
    {
        var motion = EffectiveMotionLevel;
        _bodyHeightEngine.SetExpanded(open, motion, animate);
        _chevronEngine.SetExpanded(open, motion, animate);
        SyncImperativeDom();
        (_chevronSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        OnExpandedChanged?.Invoke(open, automatic);
        UpdateClock();
    }

    private void SyncVisualEngines(bool animate)
    {
        var item = DisplayedItem;
        var status = EffectiveStatus;
        var labels = EffectiveLabels;
        var tokens = ArcThemeManager.PeekTokens();
        var motion = EffectiveMotionLevel;
        bool empty = IsEmpty;

        string titleText = empty ? labels.EmptyTitle : item.TitleFor(status);
        Color titleColor = (empty || status == ToolCallStatus.Denied) ? tokens.TextMuted : tokens.Foreground;
        bool shimmering = !empty && status == ToolCallStatus.Running;

        _statusEngine.SetStatus(status, motion, animate);
        if (_titleEngine.Configure(titleText, titleColor, shimmering, motion, animate))
        {
            (_titleSurfaceRef.Current as DrawingSurfaceElement)?.InvalidateLayout();
        }
        (_titleSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();

        string? meta = empty ? null : ToolCallFormat.MetaText(item, labels, _isCompact, _isTight, status);
        bool liveRunning = !empty && _showLiveDuration && status == ToolCallStatus.Running && !_isTight;
        if (_metaEngine.Configure(meta, liveRunning, motion, animate))
        {
            (_metaSurfaceRef.Current as DrawingSurfaceElement)?.InvalidateLayout();
        }
        (_metaSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();

        _backdropEngine.SetApproval(!empty && status == ToolCallStatus.Approval, motion, animate);
        (_backdropRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        (_statusSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
    }

    private void SyncImperativeDom()
    {
        var item = DisplayedItem;
        var status = EffectiveStatus;
        var labels = EffectiveLabels;
        bool empty = IsEmpty;
        bool expanded = EffectiveExpanded;

        if (_rootRef.Current is { } root)
        {
            root.SetAttributeOverride("data-status", StatusAttribute(status));
            root.SetAttributeOverride("data-expanded", expanded ? "true" : "false");
            root.SetAttributeOverride("data-compact", _isCompact ? "true" : "false");
            root.SetAttributeOverride("data-tight", _isTight ? "true" : "false");
            root.SetAttributeOverride("data-flush", _isFlush ? "true" : "false");
            root.SetAttributeOverride("data-empty", empty ? "true" : "false");
        }

        if (_headBtnRef.Current is { } btn)
        {
            btn.SetAttributeOverride("aria-expanded", expanded ? "true" : "false");
            btn.SetAttributeOverride("aria-label", empty ? labels.EmptyTitle : ToolCallFormat.RowName(item, labels, status));
        }

        if (_statusSurfaceRef.Current is { } stEl)
        {
            stEl.SetAttributeOverride("aria-label", empty ? string.Empty : ToolCallFormat.StatusWords(item, labels, status));
        }

        if (_bodyInnerRef.Current is { } innerEl)
        {
            innerEl.SetStyleOverride("padding-left", _isCompact ? "10px" : "34px");
        }

        SyncBodyClipImperative();
        SyncFoldImperative();
    }

    private void SyncBodyClipImperative()
    {
        if (_bodyClipRef.Current is not { } clip) return;
        double p = _bodyHeightEngine.Progress;
        bool open = EffectiveExpanded;
        bool animating = _bodyHeightEngine.IsAnimating(EffectiveMotionLevel);

        clip.SetAttributeOverride("data-open", open ? "true" : "false");
        clip.SetAttributeOverride("aria-hidden", open ? "false" : "true");

        if (!open && !animating && p <= 0.005)
        {
            clip.SetStyleOverride("display", "none");
            clip.SetStyleOverride("max-height", "0px");
            clip.SetStyleOverride("opacity", "0");
            return;
        }

        clip.SetStyleOverride("display", "block");
        if (_bodyInnerRef.Current is { } bodyEl && bodyEl.BoundingRect.IsFinite && bodyEl.BoundingRect.Height > 10f)
        {
            _bodyNaturalHeight = bodyEl.BoundingRect.Height;
        }
        if (open && !animating && p >= 0.995)
        {
            clip.SetStyleOverride("max-height", "none");
            clip.SetStyleOverride("opacity", "1");
        }
        else
        {
            float targetH = _bodyNaturalHeight > 10f ? _bodyNaturalHeight : EstimateBodyHeight();
            float curH = MathF.Max(0f, targetH * (float)p);
            clip.SetStyleOverride("max-height", FormattableString.Invariant($"{curH:0.##}px"));
            clip.SetStyleOverride("opacity", FormattableString.Invariant($"{Math.Clamp(p, 0.0, 1.0):0.###}"));
        }
    }

    private string BuildBodyClipStyle()
    {
        double p = _bodyHeightEngine.Progress;
        bool open = EffectiveExpanded;
        if (!open && p <= 0.005)
        {
            return "display:none;max-height:0px;opacity:0;";
        }
        if (open && p >= 0.995)
        {
            return "display:block;max-height:none;opacity:1;";
        }
        float h = EstimateBodyHeight() * (float)p;
        return FormattableString.Invariant($"display:block;max-height:{h:0.##}px;opacity:{Math.Clamp(p, 0.0, 1.0):0.###};");
    }

    private void SyncFoldImperative()
    {
        if (_foldCollapsedHeight <= 0f) return;
        if (_foldClipRef.Current is { } clip)
        {
            double p = _foldHeightEngine.Progress;
            bool animating = _foldHeightEngine.IsAnimating(EffectiveMotionLevel);
            if (_foldExpanded && !animating && p >= 0.995)
            {
                clip.SetStyleOverride("max-height", "none");
            }
            else
            {
                float h = _foldCollapsedHeight + (_foldFullHeight - _foldCollapsedHeight) * (float)p;
                clip.SetStyleOverride("max-height", FormattableString.Invariant($"{h:0.##}px"));
            }
        }
        if (_foldInnerRef.Current is { } foldEl && foldEl.BoundingRect.IsFinite && foldEl.BoundingRect.Height > _foldCollapsedHeight)
        {
            _foldFullHeight = foldEl.BoundingRect.Height;
        }
        if (_foldBtnRef.Current is { } btn)
        {
            btn.SetAttributeOverride("aria-expanded", _foldExpanded ? "true" : "false");
            string text = ResolveFoldButtonText();
            btn.SetAttributeOverride("aria-label", text);
        }
        if (_foldMoreLabelRef.Current is { } moreLbl)
        {
            moreLbl.SetStyleOverride("display", _foldExpanded ? "none" : "inline");
        }
        if (_foldLessLabelRef.Current is { } lessLbl)
        {
            lessLbl.SetStyleOverride("display", _foldExpanded ? "inline" : "none");
        }
        (_foldChevronRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
    }

    private string BuildFoldClipStyle()
    {
        double p = _foldHeightEngine.Progress;
        if (_foldExpanded && p >= 0.995)
        {
            return "max-height:none;";
        }
        float h = _foldCollapsedHeight + (_foldFullHeight - _foldCollapsedHeight) * (float)p;
        return FormattableString.Invariant($"max-height:{h:0.##}px;");
    }

    private string ResolveFoldButtonText()
    {
        var labels = EffectiveLabels;
        if (_foldExpanded) return labels.ShowLess;
        var output = DisplayedItem.EffectiveOutput;
        return output switch
        {
            ToolCallListOutput list => labels.ShowMoreRows(Math.Max(1, list.Items.Count - ToolCallTokens.FoldRows)),
            ToolCallTableOutput table => labels.ShowMoreRows(Math.Max(1, table.Rows.Count - ToolCallTokens.FoldRows)),
            ToolCallJsonOutput => labels.ShowMoreLines(Math.Max(1, _jsonEngine.LineCount - ToolCallTokens.FoldLines)),
            _ => labels.ShowLess,
        };
    }

    private float EstimateBodyHeight()
    {
        var item = DisplayedItem;
        float h = 10f;
        if (item.Input.Count > 0)
        {
            h += ToolCallTokens.SectionHeadHeight + 16f + item.Input.Count * 20f + ToolCallTokens.SectionGap;
        }
        h += ToolCallTokens.SectionHeadHeight;
        // Before the first layout, include the well padding and the folded control (4px margin + 28px button).
        var output = EffectiveStatus == ToolCallStatus.Success ? item.EffectiveOutput : null;
        h += output switch
        {
            ToolCallListOutput l => (l.Items.Count > ToolCallTokens.FoldRows ? 10f + 32f : 6f)
                + Math.Min(l.Items.Count, ToolCallTokens.FoldRows) * ToolCallTokens.ListRowHeight,
            ToolCallTableOutput t => (t.Rows.Count > ToolCallTokens.FoldRows ? 10f + 32f : 8f)
                + (Math.Min(t.Rows.Count, ToolCallTokens.FoldRows) + 1) * ToolCallTokens.TableRowHeight,
            ToolCallJsonOutput => (_jsonEngine.LineCount > ToolCallTokens.FoldLines ? 16f + 32f : 20f)
                + Math.Min(_jsonEngine.LineCount, ToolCallTokens.FoldLines) * ToolCallTokens.JsonLineHeight,
            _ => 40f,
        };
        return MathF.Max(80f, h);
    }

    private bool NeedsStructuralRebuild()
    {
        var item = DisplayedItem;
        return _builtEmpty != IsEmpty
            || _builtStatus != EffectiveStatus
            || !string.Equals(_builtItemId, item.Id, StringComparison.Ordinal)
            || !string.Equals(_builtMessage, item.Message, StringComparison.Ordinal)
            || _builtArgCount != item.Input.Count
            || !ReferenceEquals(_builtOutput, item.EffectiveOutput);
    }

    private void AnnounceStatus(ToolCallStatus status)
    {
        if (IsEmpty) return;
        string text = ToolCallFormat.Announcement(DisplayedItem, EffectiveLabels, status);
        if (_pendingAnnouncementNote is { } note && status == ToolCallStatus.Running)
        {
            text += ". " + note;
            _pendingAnnouncementNote = null;
        }
        Announce(text);
    }

    internal void Announce(string text)
    {
        if (string.IsNullOrWhiteSpace(text)) return;
        _lastAnnouncement = text;
        _announcements.Add(text);
        if (_announcerRef.Current is { } el)
        {
            el.SetAttributeOverride("aria-label", text);
        }
    }

    private void ApplyRootDataAttributes(Div root, ToolCallStatus status, bool expanded, bool empty)
    {
        root.Attributes["data-status"] = StatusAttribute(status);
        root.Attributes["data-expanded"] = expanded ? "true" : "false";
        root.Attributes["data-compact"] = _isCompact ? "true" : "false";
        root.Attributes["data-tight"] = _isTight ? "true" : "false";
        root.Attributes["data-flush"] = _isFlush ? "true" : "false";
        root.Attributes["data-empty"] = empty ? "true" : "false";
    }

    private static string StatusAttribute(ToolCallStatus status) => status switch
    {
        ToolCallStatus.Running => "running",
        ToolCallStatus.Success => "success",
        ToolCallStatus.Error => "error",
        ToolCallStatus.Approval => "approval",
        _ => "denied",
    };

    // ------------------------------------------------------------------ Surface Paint Callbacks

    private void PaintBackdropSurface(DrawingSurfacePaintContext ctx)
        => _backdropEngine.Paint(ctx.DrawingContext, new Size(ctx.ContentBox.Width, ctx.ContentBox.Height), CallTokens);

    private void ApplyTitleStyle(AwAUI.Css.ComputedStyle? style)
    {
        var (fs, lh) = ToolCallTokens.ResolveFontMetrics(
            style,
            "--arc-tool-call-title-size",
            "--arc-tool-call-title-line-height",
            ToolCallTokens.TitleFontSize,
            ToolCallTokens.TitleLineHeight);
        _titleEngine.FontSize = fs;
        _titleEngine.LineHeight = lh;
    }

    private void ApplyMetaStyle(AwAUI.Css.ComputedStyle? style)
    {
        var (fs, lh) = ToolCallTokens.ResolveFontMetrics(
            style,
            "--arc-tool-call-meta-size",
            "--arc-tool-call-meta-line-height",
            ToolCallTokens.MetaFontSize,
            ToolCallTokens.MetaLineHeight);
        _metaEngine.FontSize = fs;
        _metaEngine.LineHeight = lh;
    }

    private void PaintTitleSurface(DrawingSurfacePaintContext ctx)
    {
        ApplyTitleStyle(ctx.Style);
        _titleEngine.Paint(ctx.DrawingContext, ctx.TextEngine, new Size(ctx.ContentBox.Width, ctx.ContentBox.Height), ArcThemeManager.PeekTokens().TextMuted, EffectiveMotionLevel);
    }

    private void PaintMetaSurface(DrawingSurfacePaintContext ctx)
    {
        ApplyMetaStyle(ctx.Style);
        _metaEngine.Paint(ctx.DrawingContext, ctx.TextEngine, new Size(ctx.ContentBox.Width, ctx.ContentBox.Height), ArcThemeManager.PeekTokens());
    }

    private void PaintStatusSurface(DrawingSurfacePaintContext ctx)
        => _statusEngine.Paint(ctx.DrawingContext, new Size(ctx.ContentBox.Width, ctx.ContentBox.Height), CallTokens, EffectiveMotionLevel, _icons);

    private void PaintChevronSurface(DrawingSurfacePaintContext ctx)
    {
        float sz = MathF.Min(ctx.ContentBox.Width, ctx.ContentBox.Height);
        if (sz <= 0.5f) sz = ToolCallTokens.ResolveIconSize(ctx.Style, "--arc-tool-call-chevron-size", "--arc-tool-call-icon-size", 16f);
        _chevronEngine.Paint(ctx.DrawingContext, new Size(ctx.ContentBox.Width, ctx.ContentBox.Height), ArcThemeManager.PeekTokens(), _icons, sz);
    }

    private void PaintFoldChevronSurface(DrawingSurfacePaintContext ctx)
        => _foldChevronEngine.Paint(ctx.DrawingContext, new Size(ctx.ContentBox.Width, ctx.ContentBox.Height), ArcThemeManager.PeekTokens(), _icons, 14f);

    private void PaintJsonSurface(DrawingSurfacePaintContext ctx)
        => _jsonEngine.Paint(ctx.DrawingContext, ctx.TextEngine, ArcThemeManager.PeekTokens());

    private void PaintInputCopySurface(DrawingSurfacePaintContext ctx)
        => _inputCopyEngine.Paint(ctx.DrawingContext, new Size(ctx.ContentBox.Width, ctx.ContentBox.Height), ArcThemeManager.PeekTokens(), _inputCopyHovered, _icons);

    private void PaintOutputCopySurface(DrawingSurfacePaintContext ctx)
        => _outputCopyEngine.Paint(ctx.DrawingContext, new Size(ctx.ContentBox.Width, ctx.ContentBox.Height), ArcThemeManager.PeekTokens(), _outputCopyHovered, _icons);

    private void InvalidateAllSurfaces()
    {
        (_backdropRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        (_titleSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        (_metaSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        (_statusSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        (_chevronSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        (_foldChevronRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        (_jsonSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        (_inputCopySurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        (_outputCopySurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
    }

    // ------------------------------------------------------------------ Single UIClock Frame Loop (0 idle timers, 0 DOM rebuilds!)

    private bool NeedsClock()
    {
        if (!IsMounted) return false;
        var motion = EffectiveMotionLevel;
        return _statusEngine.IsAnimating(motion)
            || _titleEngine.IsAnimating(motion)
            || _metaEngine.IsAnimating(motion)
            || _chevronEngine.IsAnimating(motion)
            || _backdropEngine.IsAnimating(motion)
            || _bodyHeightEngine.IsAnimating(motion)
            || _foldHeightEngine.IsAnimating(motion)
            || _foldChevronEngine.IsAnimating(motion)
            || _inputCopyEngine.IsAnimating(motion)
            || _outputCopyEngine.IsAnimating(motion);
    }

    private void UpdateClock()
    {
        if (!NeedsClock())
        {
            StopClock();
            return;
        }
        if (_frameTimer is not null) return;
        if (Root?.Clock is not { } clock) return;
        _lastClock = clock.Now;
        _hasClock = true;
        _frameTimer = clock.Schedule(s_frameInterval, _stepFrameAction);
    }

    private void StopClock()
    {
        _viewport?.Cancel();
        _frameTimer?.Dispose();
        _frameTimer = null;
        _hasClock = false;
    }

    private void StepFrame()
    {
        _frameTimer = null;
        if (!IsMounted)
        {
            _hasClock = false;
            return;
        }

        if (DemoViewport.Enabled &&
            !_bodyHeightEngine.IsAnimating(EffectiveMotionLevel) && !_foldHeightEngine.IsAnimating(EffectiveMotionLevel) &&
            (_viewport ??= new(_rootRef, UpdateClock)).WaitIfHidden(Root))
            return;

        double dt = 0.016;
        if (Root?.Clock is { } clock)
        {
            var now = clock.Now;
            if (_hasClock)
            {
                dt = Math.Clamp((now - _lastClock).TotalSeconds, 0.0, 0.1);
            }
            _lastClock = now;
            _hasClock = true;
        }

        StepEngines(dt, EffectiveMotionLevel);

        if (NeedsClock() && Root?.Clock is { } nextClock)
        {
            _frameTimer = nextClock.Schedule(s_frameInterval, _stepFrameAction);
        }
        else
        {
            _hasClock = false;
        }
    }

    private void StepEngines(double dt, ArcMotionLevel motion)
    {
        if (_statusEngine.Step(dt, motion))
        {
            (_statusSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        }
        if (_titleEngine.Step(dt, motion))
        {
            (_titleSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        }
        if (_metaEngine.Step(dt, motion, out bool metaLayoutChanged))
        {
            if (_metaSurfaceRef.Current is DrawingSurfaceElement metaEl)
            {
                if (metaLayoutChanged)
                {
                    metaEl.InvalidateLayout();
                }
                metaEl.InvalidatePaint();
            }
        }
        if (_chevronEngine.Step(dt, motion))
        {
            (_chevronSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        }
        if (_backdropEngine.Step(dt, motion))
        {
            (_backdropRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        }
        if (_bodyHeightEngine.Step(dt, motion))
        {
            SyncBodyClipImperative();
        }
        if (_foldHeightEngine.Step(dt, motion))
        {
            SyncFoldImperative();
        }
        if (_foldChevronEngine.Step(dt, motion))
        {
            (_foldChevronRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        }
        if (_inputCopyEngine.Step(dt, motion))
        {
            (_inputCopySurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        }
        if (_outputCopyEngine.Step(dt, motion))
        {
            (_outputCopySurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        }
    }
}
