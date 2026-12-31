using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Globalization;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Platform;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// Grounded citation cards for AI answers (1:1 fidelity rebuild of official <c>TKCode.Arc.SourceCards</c>)
/// built on retained <see cref="DrawingSurface"/> layers and imperative style/attribute overrides driven by a
/// single <see cref="UIClock"/> loop with 0 per-frame DOM rebuilds and 0 idle timers:
/// <list type="bullet">
///   <item>Status line: retained <see cref="SourceCardsStatusLineEngine"/> with 14px crossfading status icon (450°/s spinner, globe, circle-alert, search-x), shimmering <c>"Searching"</c> word, rolling tabular count (<c>"3 of 7"</c> / <c>"7 sources"</c>), and crossfading muted meta (query / <c>"· 2.1s"</c> / error detail), paired with <c>Retry</c> / <c>Search again</c> and <c>Show all</c> / <c>Show less</c> pill toggles.</item>
///   <item>Answer box: hosts user <see cref="Content"/> or live streaming <see cref="SourceCardsSimulation"/> answer with inline <see cref="SourceCitation"/> pills automatically linked via component context.</item>
///   <item>Responsive card grid (<c>Max + 1</c> columns at <c>&gt;= 540px</c>, 2 columns below 540px): 84px cards with 14px site mark/monogram, domain, citation chip, 2-line title, 4px entrance rise, 160ms hover wash, and 2px accent highlight outline; pulsing 1.6s reserved skeleton slots while searching; and overlapping ringed favicon stack tile (<c>"+4 more"</c>) with rolling count.</item>
///   <item>Interactive hover/focus preview (<see cref="SourceCardsPreviewEngine"/>): 320ms hover intent, immediate switch + glide between cards, 90ms exit grace, instant keyboard focus open, <c>Escape</c> dismiss, and automatic left/right edge alignment.</item>
/// </list>
/// </summary>
public sealed partial class SourceCards : Component
{
    private static readonly TimeSpan s_frameInterval = TimeSpan.FromMilliseconds(16);

    private sealed class Runtime
    {
        public readonly Ref<Element> RootRef = new();
        public readonly Ref<Element> StatusRowRef = new();
        public readonly Ref<Element> StatusLeftRef = new();
        public readonly Ref<Element> StatusSurfaceRef = new();
        public readonly Ref<Element> RetryBtnRef = new();
        public readonly Ref<Element> RetryTextRef = new();
        public readonly Ref<Element> SearchAgainTextRef = new();
        public readonly Ref<Element> ToggleBtnRef = new();
        public readonly Ref<Element> ShowAllTextRef = new();
        public readonly Ref<Element> ShowLessTextRef = new();
        public readonly Ref<Element> AnswerWrapRef = new();
        public readonly Ref<Element> AnswerClipRef = new();
        public readonly SourceCardsHeightEngine AnswerHeightEngine = new();
        public readonly Ref<Element> GridClipRef = new();
        public readonly Ref<Element> GridRef = new();
        public readonly Ref<Element> StackBtnRef = new();
        public readonly Ref<Element> StackSurfaceRef = new();
        public readonly Ref<Element> PreviewWrapRef = new();
        public readonly Ref<Element> PreviewSurfaceRef = new();
        public readonly Ref<Element> AnnouncerRef = new();

        public readonly SourceCardsIconCache Icons = new();
        public readonly SourceCardsStatusLineEngine StatusEngine = new();
        public readonly SourceCardsStackEngine StackEngine = new();
        public readonly SourceCardsPreviewEngine PreviewEngine = new();
        public readonly SourceCardsHeightEngine GridHeightEngine = new();

        public readonly Dictionary<string, SourceCardsCardEngine> CardEngines = new(StringComparer.Ordinal);
        public readonly Dictionary<string, Ref<Element>> CardBtnRefs = new(StringComparer.Ordinal);
        public readonly Dictionary<string, Ref<Element>> CardSurfaceRefs = new(StringComparer.Ordinal);
        public readonly List<Ref<Element>> SkeletonSurfaceRefs = new(8);
        public readonly List<SourceCitation> Citations = new(8);
        public readonly List<string> Announcements = new(8);
        public List<SourceCardsCell> Plan = new(8);

        public readonly Action StepFrameAction;
        public readonly Action<ArcThemeState> OnThemeChanged;
        public readonly Action<DrawingSurfacePaintContext> PaintStatus;
        public readonly Action<DrawingSurfacePaintContext> PaintStack;
        public readonly Action<DrawingSurfacePaintContext> PaintSkeleton;
        public readonly Action<DrawingSurfacePaintContext> PaintPreview;
        public readonly Func<DrawingSurfaceMeasureContext, Size> MeasurePreview;
        public readonly Action<SourceCardsSimulatedAnswerHost> AttachSimAnswerHost;

        public Runtime(SourceCards owner)
        {
            StepFrameAction = owner.StepFrame;
            OnThemeChanged = owner.HandleThemeChanged;
            PaintStatus = owner.PaintStatusSurface;
            PaintStack = owner.PaintStackSurface;
            PaintSkeleton = owner.PaintSkeletonSurface;
            PaintPreview = owner.PaintPreviewSurface;
            MeasurePreview = ctx => PreviewEngine.Measure(ctx.TextEngine);
            AttachSimAnswerHost = host => owner._simAnswerHost = host;
        }
    }

    private Runtime? _rt;
    private Runtime Rt => _rt ??= new Runtime(this);
    private SourceCardsSimulatedAnswerHost? _simAnswerHost;

    // Element refs (lazily allocated so discarded parent-rebuild carriers allocate zero engines/caches/refs)
    private Ref<Element> _rootRef => Rt.RootRef;
    private Ref<Element> _statusRowRef => Rt.StatusRowRef;
    private Ref<Element> _statusLeftRef => Rt.StatusLeftRef;
    private Ref<Element> _statusSurfaceRef => Rt.StatusSurfaceRef;
    private Ref<Element> _retryBtnRef => Rt.RetryBtnRef;
    private Ref<Element> _retryTextRef => Rt.RetryTextRef;
    private Ref<Element> _searchAgainTextRef => Rt.SearchAgainTextRef;
    private Ref<Element> _toggleBtnRef => Rt.ToggleBtnRef;
    private Ref<Element> _showAllTextRef => Rt.ShowAllTextRef;
    private Ref<Element> _showLessTextRef => Rt.ShowLessTextRef;
    private Ref<Element> _answerWrapRef => Rt.AnswerWrapRef;
    private SourceCardsHeightEngine _answerHeightEngine => Rt.AnswerHeightEngine;
    private Ref<Element> _gridClipRef => Rt.GridClipRef;
    private Ref<Element> _gridRef => Rt.GridRef;
    private Ref<Element> _stackBtnRef => Rt.StackBtnRef;
    private Ref<Element> _stackSurfaceRef => Rt.StackSurfaceRef;
    private Ref<Element> _previewWrapRef => Rt.PreviewWrapRef;
    private Ref<Element> _previewSurfaceRef => Rt.PreviewSurfaceRef;
    private Ref<Element> _announcerRef => Rt.AnnouncerRef;

    // Retained rendering engines
    private SourceCardsIconCache _icons => Rt.Icons;
    private SourceCardsStatusLineEngine _statusEngine => Rt.StatusEngine;
    private SourceCardsStackEngine _stackEngine => Rt.StackEngine;
    private SourceCardsPreviewEngine _previewEngine => Rt.PreviewEngine;
    private SourceCardsHeightEngine _gridHeightEngine => Rt.GridHeightEngine;

    private Dictionary<string, SourceCardsCardEngine> _cardEngines => Rt.CardEngines;
    private Dictionary<string, Ref<Element>> _cardBtnRefs => Rt.CardBtnRefs;
    private Dictionary<string, Ref<Element>> _cardSurfaceRefs => Rt.CardSurfaceRefs;
    private List<Ref<Element>> _skeletonSurfaceRefs => Rt.SkeletonSurfaceRefs;
    private List<SourceCitation> _citations => Rt.Citations;
    private List<string> _announcements => Rt.Announcements;

    // Cached delegates (zero per-frame delegate allocation)
    private Action _stepFrameAction => Rt.StepFrameAction;
    private Action<ArcThemeState> _onThemeChanged => Rt.OnThemeChanged;
    private Action<DrawingSurfacePaintContext> _paintStatus => Rt.PaintStatus;
    private Action<DrawingSurfacePaintContext> _paintStack => Rt.PaintStack;
    private Action<DrawingSurfacePaintContext> _paintSkeleton => Rt.PaintSkeleton;
    private Action<DrawingSurfacePaintContext> _paintPreview => Rt.PaintPreview;
    private Func<DrawingSurfaceMeasureContext, Size> _measurePreview => Rt.MeasurePreview;

    // Property backing fields
    private IReadOnlyList<SourceCardsSource>? _sources;
    private bool _sourcesExplicit;
    private SourceCardsStatus _status = SourceCardsStatus.Done;
    private int? _total;
    private string? _query;
    private TimeSpan? _duration;
    private int _durationMs;
    private bool _durationMsExplicit;
    private int _max = 3;
    private bool _isExpanded;
    private int? _highlighted;
    private bool _opensLinks = true;
    private bool _allowsRetry;
    private string? _errorText;
    private bool _isStatusVisible = true;
    private SourceCardsSimulation? _simulation;
    private bool _hadSimulation;
    private SourceCardsLabels? _labels;
    private Node? _content;
    private ArcMotionLevel? _motionLevelOverride;

    // Runtime state
    private INotifyCollectionChanged? _observedSources;
    private SourceCardsSimulation? _hookedSim;
    private List<SourceCardsCell> _plan
    {
        get => Rt.Plan;
        set => Rt.Plan = value;
    }
    private int _columns = 4;
    private float _containerWidth = 700f;
    private bool _hasMeasuredWidth;
    private double _skeletonPhase;
    private bool _themeSubscribed;
    private bool _initialized;
    private bool _readyFired;
    private bool _simulatedAnnounced;
    private string? _announcedKey;
    private string _lastAnnouncement = string.Empty;
    private int _buildCount;

    // Highlight & hover-citation runtime state
    private int? _hoverCitationNumber;
    private int? _timedHighlightNumber;
    private double _highlightRemainingSec;

    // Hover/focus preview runtime state
    private int? _hoveredCardNumber;
    private int? _focusedCardNumber;
    private int? _previewedCardNumber;
    private double _previewIntentRemainingSec;
    private double _previewGraceRemainingSec;
    private bool _pendingFocusAfterStackExpand;

    // Single UIClock frame loop
    private IDisposable? _frameTimer;
    private DemoViewport? _viewport;
    private TimeSpan _lastClock;
    private bool _hasClock;

    // Build structural snapshot (prevents unnecessary rebuilds)
    private int _builtCellHash;
    private bool _builtSimulating;
    private Node? _builtContent;
    private SourceCardsLabels? _builtLabels;
    private bool _lastHasSimAnswer;

    public SourceCards()
    {
    }

    protected override bool PropsEqual(Component other)
    {
        if (other is not SourceCards o) return false;
        return _sourcesExplicit == o._sourcesExplicit
            && SourcesSequenceEqual(_sources, o._sources)
            && _status == o._status
            && _total == o._total
            && string.Equals(_query, o._query, StringComparison.Ordinal)
            && _duration == o._duration
            && _durationMsExplicit == o._durationMsExplicit
            && _durationMs == o._durationMs
            && _max == o._max
            && _isExpanded == o._isExpanded
            && _highlighted == o._highlighted
            && _opensLinks == o._opensLinks
            && _allowsRetry == o._allowsRetry
            && string.Equals(_errorText, o._errorText, StringComparison.Ordinal)
            && _isStatusVisible == o._isStatusVisible
            && ReferenceEquals(_simulation, o._simulation)
            && ReferenceEquals(_labels, o._labels)
            && Equals(_content, o._content)
            && _motionLevelOverride == o._motionLevelOverride
            && Equals(OnOpenSource, o.OnOpenSource)
            && Equals(OnSourceInvoked, o.OnSourceInvoked)
            && Equals(OnRetry, o.OnRetry)
            && Equals(OnExpandedChanged, o.OnExpandedChanged)
            && Equals(OnHighlightChanged, o.OnHighlightChanged)
            && Equals(OnReady, o.OnReady)
            && string.Equals(Class, o.Class, StringComparison.Ordinal)
            && Equals(Rest, o.Rest);
    }

    protected override void AdoptProps(Component other)
    {
        var o = (SourceCards)other;
        if (o._sourcesExplicit)
        {
            if (!_sourcesExplicit || !SourcesSequenceEqual(_sources, o._sources))
            {
                Sources = o._sources;
            }
        }
        else if (_sourcesExplicit)
        {
            _sourcesExplicit = false;
            _sources = null;
        }
        Status = o._status;
        Total = o._total;
        Query = o._query;
        Duration = o._duration;
        if (o._durationMsExplicit) DurationMs = o._durationMs;
        Max = o._max;
        IsExpanded = o._isExpanded;
        Highlighted = o._highlighted;
        OpensLinks = o._opensLinks;
        AllowsRetry = o._allowsRetry;
        ErrorText = o._errorText;
        IsStatusVisible = o._isStatusVisible;
        Simulation = o._simulation;
        if (!ReferenceEquals(_labels, o._labels)) Labels = o._labels;
        Content = o._content;
        MotionLevelOverride = o._motionLevelOverride;
        OnOpenSource = o.OnOpenSource;
        OnSourceInvoked = o.OnSourceInvoked;
        OnRetry = o.OnRetry;
        OnExpandedChanged = o.OnExpandedChanged;
        OnHighlightChanged = o.OnHighlightChanged;
        OnReady = o.OnReady;
        Class = o.Class;
        Rest = o.Rest;
    }

    private static bool SourcesSequenceEqual(IReadOnlyList<SourceCardsSource>? a, IReadOnlyList<SourceCardsSource>? b)
    {
        if (ReferenceEquals(a, b)) return true;
        if (a is null || b is null || a.Count != b.Count) return false;
        for (int i = 0; i < a.Count; i++)
        {
            if (!Equals(a[i], b[i])) return false;
        }
        return true;
    }

    // ------------------------------------------------------------------ Public API (100% backward compatible + 1:1 TKCode.Arc)

    /// <summary>
    /// The sources in citation order (source 1 is cited as [1]). Leave unset with <see cref="Simulation"/> null for the
    /// built-in 6-source showcase; assign <c>null</c> or an empty list explicitly to show the empty state (<c>"No sources found"</c>).
    /// If the list implements <see cref="INotifyCollectionChanged"/>, additions/removals are tracked live.
    /// </summary>
    public IReadOnlyList<SourceCardsSource>? Sources
    {
        get => _sources;
        set
        {
            bool wasExplicit = _sourcesExplicit;
            _sourcesExplicit = true;
            if (wasExplicit && ReferenceEquals(_sources, value)) return;
            _sources = value;
            if (IsMounted)
            {
                ObserveSources(value);
                UpdateSimulationHook();
                RefreshAfterStateChange(animate: true);
            }
        }
    }

    /// <summary>Where the search stands: <see cref="SourceCardsStatus.Searching"/>, <see cref="SourceCardsStatus.Done"/> (<see cref="SourceCardsStatus.Ready"/>), or <see cref="SourceCardsStatus.Error"/>.</summary>
    public SourceCardsStatus Status
    {
        get => _status;
        set
        {
            if (_status == value) return;
            _status = value;
            if (IsMounted)
            {
                RefreshAfterStateChange(animate: true);
            }
        }
    }

    /// <summary>Expected total sources while searching; drives <c>"Searching 3 of 7"</c> and reserves skeleton slots.</summary>
    public int? Total
    {
        get => _total;
        set
        {
            if (_total == value) return;
            _total = value;
            if (IsMounted)
            {
                RefreshAfterStateChange(animate: true);
            }
        }
    }

    /// <summary>The search query shown muted after the status while searching or when nothing was found.</summary>
    public string? Query
    {
        get => _query;
        set
        {
            if (string.Equals(_query, value, StringComparison.Ordinal)) return;
            _query = value;
            if (IsMounted)
            {
                RefreshAfterStateChange(animate: true);
            }
        }
    }

    /// <summary>The search duration shown after the count when done (<c>"7 sources · 2.1s"</c>).</summary>
    public TimeSpan? Duration
    {
        get => _duration;
        set
        {
            if (_duration == value) return;
            _duration = value;
            if (IsMounted)
            {
                RefreshAfterStateChange(animate: true);
            }
        }
    }

    /// <summary>Backward-compatible millisecond duration (used when <see cref="Duration"/> is not set).</summary>
    public int DurationMs
    {
        get => _durationMs;
        set
        {
            _durationMsExplicit = true;
            if (_durationMs == value) return;
            _durationMs = value;
            if (IsMounted)
            {
                RefreshAfterStateChange(animate: true);
            }
        }
    }

    /// <summary>Cards shown before the rest collapse into the overlapping favicon stack (coerced to <c>&gt;= 1</c>).</summary>
    public int Max
    {
        get => _max;
        set => SetMaxCore(value);
    }

    /// <summary>Backward-compatible alias for <see cref="Max"/>.</summary>
    public int MaxCollapsed
    {
        get => _max;
        set => SetMaxCore(value);
    }

    private void SetMaxCore(int value)
    {
        int clamped = Math.Max(1, value);
        if (_max == clamped) return;
        _max = clamped;
        if (IsMounted)
        {
            RefreshAfterStateChange(animate: true);
        }
    }

    /// <summary>Whether the stack is open and every card is shown.</summary>
    public bool IsExpanded
    {
        get => _isExpanded;
        set
        {
            if (_isExpanded == value) return;
            _isExpanded = value;
            if (IsMounted)
            {
                RefreshAfterStateChange(animate: true);
            }
        }
    }

    /// <summary>The 1-based highlighted source number, or <c>null</c>. Set directly to hold a highlight.</summary>
    public int? Highlighted
    {
        get => _highlighted;
        set
        {
            if (_highlighted == value) return;
            _highlighted = value;
            if (IsMounted)
            {
                SyncHighlightImperative();
                UpdateClock();
            }
        }
    }

    /// <summary>Whether pressing a card opens its link when unhandled; reflected in card accessible names.</summary>
    public bool OpensLinks
    {
        get => _opensLinks;
        set
        {
            if (_opensLinks == value) return;
            _opensLinks = value;
            if (IsMounted)
            {
                SyncCardAccessibleNamesImperative();
            }
        }
    }

    /// <summary>Shows <c>Retry</c> after a failed search and <c>Search again</c> when nothing was found.</summary>
    public bool AllowsRetry
    {
        get => _allowsRetry;
        set
        {
            if (_allowsRetry == value) return;
            _allowsRetry = value;
            if (IsMounted)
            {
                SyncStatusRowImperative();
            }
        }
    }

    /// <summary>The detail shown after <c>"Search failed"</c>.</summary>
    public string? ErrorText
    {
        get => _errorText;
        set
        {
            if (string.Equals(_errorText, value, StringComparison.Ordinal)) return;
            _errorText = value;
            if (IsMounted)
            {
                RefreshAfterStateChange(animate: true);
            }
        }
    }

    /// <summary>Whether the left status line shows; the <c>Show all</c> toggle and <c>Retry</c> stay visible when needed.</summary>
    public bool IsStatusVisible
    {
        get => _isStatusVisible;
        set
        {
            if (_isStatusVisible == value) return;
            _isStatusVisible = value;
            if (IsMounted)
            {
                SyncStatusRowImperative();
            }
        }
    }

    /// <summary>A simulated search played while <see cref="Sources"/> is null/unset.</summary>
    public SourceCardsSimulation? Simulation
    {
        get => _simulation;
        set
        {
            if (ReferenceEquals(_simulation, value)) return;
            if (value is not null) _hadSimulation = true;
            _simulation = value;
            if (IsMounted)
            {
                UpdateSimulationHook();
                RefreshAfterStateChange(animate: true);
            }
        }
    }

    /// <summary>Localized/customizable labels for every visible and spoken string.</summary>
    [System.Diagnostics.CodeAnalysis.AllowNull]
    public SourceCardsLabels Labels
    {
        get => _labels ?? SourceCardsLabels.FromLocalization(ArcLocalization.ResolveManager(this));
        set
        {
            if (ReferenceEquals(_labels, value)) return;
            _labels = value;
            if (IsMounted)
            {
                RefreshAfterStateChange(animate: false);
            }
        }
    }

    /// <summary>Optional AI answer content placed between the status line and the card grid (may contain <see cref="SourceCitation"/> chips).</summary>
    public Node? Content
    {
        get => _content;
        set
        {
            if (ReferenceEquals(_content, value)) return;
            _content = value;
            if (IsMounted)
            {
                Invalidate();
            }
        }
    }

    /// <summary>Optional per-instance motion override (defaults to <see cref="ArcThemeManager.State"/> motion level).</summary>
    public ArcMotionLevel? MotionLevelOverride
    {
        get => _motionLevelOverride;
        set
        {
            if (_motionLevelOverride == value) return;
            _motionLevelOverride = value;
            if (IsMounted)
            {
                if (EffectiveMotionLevel == ArcMotionLevel.Off)
                {
                    SnapAllEngines();
                }
                SyncStatusRowImperative();
                InvalidateAllSurfaces();
                UpdateClock();
            }
        }
    }

    /// <summary>Backward-compatible callback invoked when a card is activated (source, 0-based index).</summary>
    public Action<SourceCardsSource, int>? OnOpenSource { get; set; }

    /// <summary>Callback invoked when a card is activated (source, 1-based citation number).</summary>
    public Action<SourceCardsSource, int>? OnSourceInvoked { get; set; }

    /// <summary>Callback invoked when <c>Retry</c> or <c>Search again</c> is pressed.</summary>
    public Action? OnRetry { get; set; }

    /// <summary>Callback invoked when the stack opens or closes.</summary>
    public Action<bool>? OnExpandedChanged { get; set; }

    /// <summary>Callback invoked when a citation highlights a card or the highlight ends.</summary>
    public Action<int?>? OnHighlightChanged { get; set; }

    /// <summary>Optional callback invoked after mount with this component instance.</summary>
    public Action<SourceCards>? OnReady { get; set; }

    /// <summary>Optional extra CSS classes on the root container.</summary>
    public string? Class { get; set; }

    /// <summary>Unmatched HTML/ARIA attributes forwarded to the root container.</summary>
    [CaptureUnmatchedAttributes]
    public AttributeDictionary? Rest { get; set; }

    /// <summary>Raised when a card is pressed.</summary>
    public event EventHandler<SourceCardsSourceEventArgs>? SourceInvoked;

    /// <summary>Raised when the stack opens or closes.</summary>
    public event EventHandler<SourceCardsExpandedEventArgs>? ExpandedChanged;

    /// <summary>Raised when a citation highlights its card, or when that highlight ends.</summary>
    public event EventHandler<SourceCardsHighlightEventArgs>? HighlightChanged;

    /// <summary>Raised when <c>Retry</c> or <c>Search again</c> is pressed.</summary>
    public event EventHandler? RetryRequested;

    /// <summary>
    /// Highlights source <paramref name="number"/> (1-based) as a citation press would: opens the stack when the card
    /// is hidden inside it and clears the highlight after 2.6s.
    /// </summary>
    public void HighlightSource(int number) => HighlightCore(number, fromCitation: false);

    // ------------------------------------------------------------------ Derived State & Test Inspection Internals

    internal SourceCardsLabels EffectiveLabels =>
        _labels ?? SourceCardsLabels.ResolveCached(ArcLocalization.ResolveManager(this));

    internal ArcMotionLevel EffectiveMotionLevel => _motionLevelOverride ?? ArcThemeManager.MotionLevel;

    /// <summary>Whether the cards play their <see cref="Simulation"/> (one is set and explicit non-null <see cref="Sources"/> is not).</summary>
    internal bool IsSimulating => _sources is null && _simulation is not null;

    internal SourceCardsSimulation? ActiveSimulation => _sources is null ? _simulation : null;

    /// <summary>The sources currently displayed, in citation order.</summary>
    internal IReadOnlyList<SourceCardsSource> DisplayedSources
    {
        get
        {
            if (ActiveSimulation is { } sim) return sim.Arrived;
            if (_sources is not null) return _sources;
            if (_sourcesExplicit || _hadSimulation) return Array.Empty<SourceCardsSource>();
            return SourceCardsSimulation.DefaultSampleSources;
        }
    }

    internal bool IsWebhookExample => ActiveSimulation?.SecondCitation is not null;
    internal ArcDesignTokens CardTokens => IsWebhookExample ? ArcSpecialAiParts.ExampleTokens : ArcThemeManager.PeekTokens();

    internal SourceCardsStatus EffectiveStatus => ActiveSimulation?.Status ?? _status;

    internal int? EffectiveTotal => ActiveSimulation is { } sim ? sim.Total : _total;

    internal string? EffectiveQuery => ActiveSimulation is { } sim ? sim.ShownQuery : _query;

    internal TimeSpan? EffectiveDuration
    {
        get
        {
            if (ActiveSimulation is { } sim) return sim.ShownDuration;
            if (_duration.HasValue) return _duration;
            if (_durationMsExplicit && _durationMs > 0) return TimeSpan.FromMilliseconds(_durationMs);
            if (!_sourcesExplicit && !_hadSimulation && _sources is null) return TimeSpan.FromMilliseconds(2100);
            return null;
        }
    }

    internal string? EffectiveError => ActiveSimulation is { } sim ? sim.ShownError : _errorText;

    internal bool EffectiveAllowsRetry => IsSimulating || _allowsRetry || OnRetry is not null;

    internal bool EffectiveOpensLinks => !IsSimulating && _opensLinks;

    /// <summary>Whether the status is Done with nothing found.</summary>
    internal bool IsEmptyResult => EffectiveStatus == SourceCardsStatus.Done && DisplayedSources.Count == 0;

    /// <summary>The active 1-based highlighted source (explicit/timed takes precedence over hover citation).</summary>
    internal int? EffectiveHighlighted => _highlighted ?? _hoverCitationNumber;

    internal string DisplayedWord => EffectiveStatus switch
    {
        SourceCardsStatus.Searching => EffectiveLabels.Searching,
        SourceCardsStatus.Error => EffectiveLabels.Failed,
        _ => IsEmptyResult ? EffectiveLabels.Empty : string.Empty,
    };

    internal string DisplayedCount
    {
        get
        {
            int count = DisplayedSources.Count;
            return EffectiveStatus switch
            {
                SourceCardsStatus.Searching => EffectiveLabels.Progress(count, EffectiveTotal),
                SourceCardsStatus.Done when count > 0 => EffectiveLabels.Count(count),
                _ => string.Empty,
            };
        }
    }

    internal string DisplayedMeta
    {
        get
        {
            switch (EffectiveStatus)
            {
                case SourceCardsStatus.Searching:
                    return EffectiveQuery ?? string.Empty;
                case SourceCardsStatus.Error:
                    return EffectiveError ?? string.Empty;
                default:
                    if (IsEmptyResult) return EffectiveQuery ?? string.Empty;
                    return EffectiveDuration is { } time ? "· " + EffectiveLabels.Duration(time) : string.Empty;
            }
        }
    }

    internal IReadOnlyList<SourceCardsCell> CellPlan => _plan;
    internal int Columns => _columns;
    internal IReadOnlyList<SourceCitation> Citations => _citations;
    internal IReadOnlyList<string> Announcements => _announcements;
    internal bool IsPreviewOpen => _previewEngine.IsOpen && _previewedCardNumber.HasValue;
    internal int? PreviewedNumber => _previewedCardNumber;
    internal SourceCardsPreviewEngine PreviewEngine => _previewEngine;
    internal SourceCardsStackEngine StackEngine => _stackEngine;
    internal SourceCardsStatusLineEngine StatusEngine => _statusEngine;
    internal bool HasActiveTimer => _frameTimer is not null;
    internal int BuildCount => _buildCount;

    internal SourceCardsCardEngine? CardEngineOf(int number)
    {
        var sources = DisplayedSources;
        return number >= 1 && number <= sources.Count && _cardEngines.TryGetValue(sources[number - 1].Key, out var eng)
            ? eng
            : null;
    }

    internal Element? CardElementOf(int number)
    {
        var sources = DisplayedSources;
        return number >= 1 && number <= sources.Count && _cardBtnRefs.TryGetValue(sources[number - 1].Key, out var r)
            ? r.Current
            : null;
    }

    /// <summary>Advances the active simulation by <paramref name="seconds"/> (deterministic test helper).</summary>
    internal bool StepSimulation(double seconds)
    {
        if (ActiveSimulation is not { } sim) return false;
        bool more = sim.Advance(seconds);
        UpdateClock();
        return more;
    }

    /// <summary>Ends the timed highlight of <paramref name="number"/> unless the highlight has moved on.</summary>
    internal void EndHighlight(int number)
    {
        _timedHighlightNumber = null;
        _highlightRemainingSec = 0.0;
        if (_highlighted == number)
        {
            _highlighted = null;
            SyncHighlightImperative();
            RaiseHighlightChanged(null);
            UpdateClock();
        }
    }

    /// <summary>Opens the preview anchored to 1-based source <paramref name="number"/> immediately.</summary>
    internal void ShowPreviewForSource(int number)
    {
        var sources = DisplayedSources;
        if (number < 1 || number > sources.Count) return;
        ShowPreviewCore(sources[number - 1], number);
    }

    /// <summary>Closes the hover/focus preview.</summary>
    internal void HidePreview(bool immediately)
    {
        _previewIntentRemainingSec = 0.0;
        _previewGraceRemainingSec = 0.0;
        if (_previewedCardNumber is { } prevNum && CardElementOf(prevNum) is { } prevEl)
        {
            prevEl.SetAttributeOverride("aria-description", null);
        }
        _previewedCardNumber = null;
        _previewEngine.Hide(immediately, EffectiveMotionLevel);
        SyncPreviewWrapImperative();
        (_previewSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        UpdateClock();
    }

    // ------------------------------------------------------------------ Lifecycle

    protected override void OnMount()
    {
        base.OnMount();
        if (!_themeSubscribed)
        {
            ArcThemeManager.Changed += _onThemeChanged;
            _themeSubscribed = true;
        }
        ObserveSources(_sources);
        UpdateSimulationHook();
        _initialized = true;

        SyncAllEngines(animate: false);
        SyncGridDimensionsImperative(animateHeight: false);
        SyncStatusRowImperative();
        SyncHighlightImperative();
        SyncCitationsImperative();
        SyncPreviewWrapImperative();
        AnnounceState(EffectiveStatus, DisplayedSources.Count, IsEmptyResult);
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
        ObserveSources(null);
        UnhookSimulation();
        if (_themeSubscribed)
        {
            ArcThemeManager.Changed -= _onThemeChanged;
            _themeSubscribed = false;
        }
        _icons.Clear();
        _previewEngine.Hide(immediately: true, ArcMotionLevel.Off);
        _previewedCardNumber = null;
        _hoveredCardNumber = null;
        _focusedCardNumber = null;
        _previewIntentRemainingSec = 0.0;
        _previewGraceRemainingSec = 0.0;
        _highlightRemainingSec = 0.0;
        _timedHighlightNumber = null;
        base.OnUnmount();
    }

    // ------------------------------------------------------------------ Build (structural only; 0 per-frame rebuilds!)

    protected override Node Build()
    {
        _buildCount++;
        _ = Labels is null ? SourceCardsLabels.ResolveCached(ArcLocalization.ResolveManager(this)) : null;

        var status = EffectiveStatus;
        var sources = DisplayedSources;
        var labels = EffectiveLabels;
        bool empty = IsEmptyResult;

        RebuildCellPlan(status, sources);
        PruneStaleCards(sources);
        SyncAllEngines(animate: false);

        _builtCellHash = ComputePlanHash(_plan, sources);
        _builtSimulating = IsSimulating;
        _builtContent = _content;
        _builtLabels = labels;

        // 1. Status row (left retained DrawingSurface + right action pill buttons)
        var statusSurface = new DrawingSurface(_paintStatus)
        {
            Ref = _statusSurfaceRef,
            ClipToBounds = false,
            Class = "block h-[24px] w-full pointer-events-none",
            OnContentBoxChanged = (box, _) =>
            {
                if (_rootRef.Current is { } rootEl && rootEl.BoundingRect.IsFinite && rootEl.BoundingRect.Width > 1f)
                {
                    UpdateContainerWidth(rootEl.BoundingRect.Width);
                }
                else if (box.Width > 1f)
                {
                    UpdateContainerWidth(box.Width);
                }
            },
        };
        statusSurface.Attributes["aria-hidden"] = "true";

        var statusLeft = new Div
        {
            Ref = _statusLeftRef,
            Class = "min-w-0 flex-1 flex items-center",
            Style = _isStatusVisible ? "display:flex;" : "display:none;",
            Children = [statusSurface],
        };
        statusLeft.Attributes["data-slot"] = "arc-source-cards-status-left";

        bool overflow = sources.Count > _max;
        bool showRetry = EffectiveAllowsRetry && (status == SourceCardsStatus.Error || empty);
        bool showToggle = overflow && !showRetry;
        bool showRow = _isStatusVisible || overflow || showRetry;

        var retryLabel = new Span
        {
            Ref = _retryTextRef,
            Style = status == SourceCardsStatus.Error ? "display:inline;" : "display:none;",
            Children = [new UIText(labels.Retry)],
        };
        var searchAgainLabel = new Span
        {
            Ref = _searchAgainTextRef,
            Style = status == SourceCardsStatus.Error ? "display:none;" : "display:inline;",
            Children = [new UIText(labels.SearchAgain)],
        };
        var retryBtn = new UIButton
        {
            Ref = _retryBtnRef,
            AriaLabel = status == SourceCardsStatus.Error ? labels.Retry : labels.SearchAgain,
            Class = IsWebhookExample
                ? "inline-flex h-7 cursor-pointer items-center rounded-[14px] border border-border-subtle bg-surface px-3 text-xs font-medium text-foreground transition-colors hover:bg-surface-muted focus-visible:ring-2 focus-visible:ring-focus-ring"
                : "inline-flex h-[24px] cursor-pointer items-center rounded-pill border-0 bg-transparent px-2 text-xs font-medium text-secondary transition-colors hover:bg-surface-muted hover:text-foreground focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
            Style = showRetry ? "display:inline-flex;" : "display:none;",
            OnClick = _ => HandleRetryClick(),
            Children = IsWebhookExample
                ? [ArcSpecialAiParts.Glyph(ArcIcons.RotateCcw, "size-3.5 mr-2"), retryLabel, searchAgainLabel]
                : [retryLabel, searchAgainLabel],
        };
        retryBtn.Attributes["type"] = "button";
        retryBtn.Attributes["data-slot"] = "arc-source-cards-retry";

        var showAllLabel = new Span
        {
            Ref = _showAllTextRef,
            Class = "inline-flex items-center gap-2",
            Style = _isExpanded ? "display:none;" : "display:inline-flex;",
            Children = IsWebhookExample
                ? [new UIText(labels.ShowAll), ArcSpecialAiParts.Glyph(ArcIcons.ChevronDown, "size-3.5 text-muted")]
                : [new UIText(labels.ShowAll)],
        };
        var showLessLabel = new Span
        {
            Ref = _showLessTextRef,
            Class = "inline-flex items-center gap-2",
            Style = _isExpanded ? "display:inline-flex;" : "display:none;",
            Children = IsWebhookExample
                ? [new UIText(labels.ShowLess), ArcSpecialAiParts.Glyph(ArcIcons.ChevronUp, "size-3.5 text-muted")]
                : [new UIText(labels.ShowLess)],
        };
        var toggleBtn = new UIButton
        {
            Ref = _toggleBtnRef,
            AriaLabel = _isExpanded ? labels.ShowLess : labels.ShowAll,
            Class = IsWebhookExample
                ? "inline-flex h-7 w-[114px] cursor-pointer items-center justify-center rounded-[14px] border-0 bg-transparent text-xs font-medium text-secondary transition-colors hover:bg-surface-muted hover:text-foreground focus-visible:ring-2 focus-visible:ring-focus-ring"
                : "inline-flex h-[24px] cursor-pointer items-center rounded-pill border-0 bg-transparent px-2 text-xs font-medium text-secondary transition-colors hover:bg-surface-muted hover:text-foreground focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
            Style = showToggle ? "display:inline-flex;" : "display:none;",
            OnClick = _ => SetExpandedCore(!_isExpanded),
            Children = [showAllLabel, showLessLabel],
        };
        toggleBtn.Attributes["type"] = "button";
        toggleBtn.Attributes["aria-expanded"] = _isExpanded ? "true" : "false";
        toggleBtn.Attributes["data-slot"] = "arc-source-cards-expand";

        var statusRight = new Div
        {
            Class = "ml-2 flex shrink-0 items-center gap-1",
            Children = [retryBtn, toggleBtn],
        };

        var statusRow = new Div
        {
            Ref = _statusRowRef,
            Class = "flex h-7 w-full items-center justify-between",
            Style = showRow ? "display:flex;margin-bottom:12px;" : "display:none;margin-bottom:0px;",
            Children = [statusLeft, statusRight],
        };
        statusRow.Attributes["data-slot"] = "arc-source-cards-status";

        // 2. Answer container (wrapped in Provide<SourceCards>(this, ...) so inline SourceCitation auto-links!)
        Node? answerContent = BuildAnswerContent();
        bool hasAnswer = IsSimulating
            ? (ActiveSimulation is { } activeSim && activeSim.AnswerShown > 0)
            : answerContent is not null;
        _lastHasSimAnswer = hasAnswer;
        var answerBox = new Div
        {
            Ref = _answerWrapRef,
            // Reserve the citation buttons' horizontal hit slop when a chip starts a new line.
            Class = "w-full px-1 text-[13px] leading-5 text-foreground",
            Style = !hasAnswer ? "margin-bottom:0px;" : IsWebhookExample ? "margin-bottom:16px;" : "margin-bottom:12px;",
            Children = answerContent is not null ? [answerContent] : [],
        };
        answerBox.Attributes["data-slot"] = "arc-source-cards-answer";
        answerBox.Attributes["data-has-answer"] = hasAnswer ? "true" : "false";
        Node providedAnswer = Provide(this, answerBox);
        if (IsWebhookExample)
        {
            // Measure the intrinsic answer inside a separate clip so a wrapped line
            // doesn't push every source card down in one frame.
            answerBox.Class = "relative w-full shrink-0 text-[13px] leading-[19px] text-foreground";
            answerBox.Children.Add(new DrawingSurface
            {
                Class = "absolute inset-0 h-full w-full pointer-events-none",
                OnContentBoxChanged = (box, _) => SetAnswerHeight(box.Height),
            });
            if (!_answerHeightEngine.IsInitialized) _answerHeightEngine.SetTarget(0, EffectiveMotionLevel, false);
            providedAnswer = new Div
            {
                Ref = Rt.AnswerClipRef,
                Class = "flex w-full flex-col",
                Style = BuildClipStyle(_answerHeightEngine),
                Children = [providedAnswer],
            };
        }

        // 3. Responsive Card Grid inside spring-animated clip container
        var gridChildren = new NodeList(_plan.Count);
        _skeletonSurfaceRefs.Clear();

        for (int i = 0; i < _plan.Count; i++)
        {
            var cell = _plan[i];
            switch (cell.Kind)
            {
                case SourceCardsCellKind.Card:
                    gridChildren.Add(BuildCardNode(sources[cell.Index], cell.Index + 1, labels));
                    break;
                case SourceCardsCellKind.Skeleton:
                    gridChildren.Add(BuildSkeletonNode(cell.Index));
                    break;
                default:
                    gridChildren.Add(BuildStackNode(sources, labels));
                    break;
            }
        }

        string gridTemplateCols = FormattableString.Invariant($"repeat({_columns}, minmax(0, 1fr))");
        var grid = new Div
        {
            Ref = _gridRef,
            Role = Role.List,
            AriaLabel = labels.List,
            Class = "grid w-full gap-[8px]",
            Style = "grid-template-columns:" + gridTemplateCols + ";",
            Children = gridChildren,
        };
        grid.Attributes["data-slot"] = "arc-source-cards-grid";
        grid.Attributes["data-columns"] = _columns.ToString(CultureInfo.InvariantCulture);
        grid.Attributes["aria-busy"] = status == SourceCardsStatus.Searching ? "true" : "false";
        if (status == SourceCardsStatus.Searching)
        {
            grid.Attributes["data-item-status"] = labels.Busy;
        }

        float targetGridH = ComputeGridHeight(_plan.Count, _columns);
        if (!_gridHeightEngine.IsInitialized)
        {
            _gridHeightEngine.SetTarget(targetGridH, EffectiveMotionLevel, animate: false);
        }
        var gridClip = new Div
        {
            Ref = _gridClipRef,
            Class = "w-full",
            Style = BuildClipStyle(_gridHeightEngine),
            Children = [grid],
        };
        gridClip.Attributes["data-slot"] = "arc-source-cards-grid-box";

        // 4. Retained Hover/Focus Preview Overlay (always mounted; 0 DOM rebuilds on open/switch/close!)
        var previewSurface = new DrawingSurface(_paintPreview)
        {
            Ref = _previewSurfaceRef,
            Measure = _measurePreview,
            ClipToBounds = false,
            PaintOverflow = new Thickness(40.0, 36.0, 40.0, 48.0),
            Class = "block pointer-events-none",
        };
        previewSurface.Attributes["aria-hidden"] = "true";

        var previewWrap = new Div
        {
            Ref = _previewWrapRef,
            Class = "pointer-events-none absolute z-40",
            Style = BuildPreviewWrapStyle(),
            Children = [previewSurface],
        };
        previewWrap.Attributes["data-slot"] = "arc-source-cards-preview";
        previewWrap.Attributes["data-open"] = IsPreviewOpen ? "true" : "false";
        previewWrap.Attributes["data-placement"] = _previewEngine.Placement.ToString();
        previewWrap.Attributes["aria-hidden"] = IsPreviewOpen ? "false" : "true";

        // 5. Polite screen-reader live region
        var announcer = new Span
        {
            Ref = _announcerRef,
            Class = "sr-only",
            AriaLabel = _lastAnnouncement,
        };
        announcer.Attributes["role"] = "status";
        announcer.Attributes["aria-live"] = "polite";
        announcer.Attributes["aria-atomic"] = "true";
        announcer.Attributes["data-slot"] = "arc-source-cards-announcer";

        // 6. Width observer probe (0 paint cost; keeps container width exact even if status row is hidden)
        var widthProbe = new DrawingSurface(static _ => { })
        {
            Measure = static _ => new Size(0f, 0f),
            Class = "pointer-events-none absolute inset-x-0 top-0 h-0 block",
            OnContentBoxChanged = (box, _) =>
            {
                if (box.Width > 1f)
                {
                    UpdateContainerWidth(box.Width);
                }
            },
        };
        widthProbe.Attributes["aria-hidden"] = "true";

        var root = new Div
        {
            Ref = _rootRef,
            OnPointerDownCapture = _ => MarkInteracted(),
            OnKeyDownCapture = e =>
            {
                if (e.Key != "Tab" && e.Key != "Shift")
                {
                    MarkInteracted();
                }
            },
            OnKeyDown = e =>
            {
                if (e.Key == "Escape" && IsPreviewOpen)
                {
                    e.PreventDefault();
                    e.StopPropagation();
                    HidePreview(immediately: false);
                }
            },
            Children = [widthProbe, statusRow, providedAnswer, gridClip, previewWrap, announcer],
        };

        ApplyRootDataAttributes(root, status, _isExpanded, empty);

        return ArcSpecialAiParts.Style(
            root,
            "arc-source-cards",
            "relative flex w-full flex-col text-foreground",
            Class,
            Rest);
    }

    private Node? BuildAnswerContent()
    {
        if (IsSimulating)
        {
            return new SourceCardsSimulatedAnswerHost
            {
                Key = "sim-answer-host",
                InitialSimulation = ActiveSimulation,
                OnHostMounted = Rt.AttachSimAnswerHost,
            };
        }

        return _content;
    }

    private Node BuildCardNode(SourceCardsSource source, int number, SourceCardsLabels labels)
    {
        string key = source.Key;
        string domain = SourceCardsFormat.Domain(source.Url);
        string letter = SourceCardsFormat.Monogram(domain, source.Site ?? source.Title);

        if (!_cardEngines.TryGetValue(key, out var engine))
        {
            engine = new SourceCardsCardEngine();
            engine.StartEnter(EffectiveMotionLevel, animate: _initialized);
            _cardEngines[key] = engine;
        }
        engine.SetHighlighted(EffectiveHighlighted == number, EffectiveMotionLevel);

        if (!_cardBtnRefs.TryGetValue(key, out var btnRef))
        {
            btnRef = new Ref<Element>();
            _cardBtnRefs[key] = btnRef;
        }
        if (!_cardSurfaceRefs.TryGetValue(key, out var surfRef))
        {
            surfRef = new Ref<Element>();
            _cardSurfaceRefs[key] = surfRef;
        }

        var srcCaptured = source;
        int numCaptured = number;
        string domCaptured = source.DisplayDomain ?? domain;
        string letCaptured = letter;

        var surface = new DrawingSurface(ctx =>
        {
            engine.Paint(
                ctx.DrawingContext,
                ctx.TextEngine,
                new Size(ctx.ContentBox.Width, ctx.ContentBox.Height),
                srcCaptured,
                numCaptured,
                domCaptured,
                letCaptured,
                CardTokens,
                _icons, IsWebhookExample, _containerWidth < 360);
        })
        {
            Ref = surfRef,
            Measure = static ctx => new Size(float.IsFinite(ctx.AvailableWidth) ? ctx.AvailableWidth : 180f, SourceCardsTokens.CardHeight),
            ClipToBounds = false,
            PaintOverflow = new Thickness(6.0, 8.0, 6.0, 8.0),
            Class = "block h-[84px] w-full pointer-events-none",
        };
        surface.Attributes["aria-hidden"] = "true";

        string cardName = labels.CardName(number, source.Title, domain, EffectiveOpensLinks);
        var btn = new UIButton
        {
            Key = "card-" + key,
            Ref = btnRef,
            AriaLabel = cardName,
            Class = "relative block h-[84px] w-full cursor-pointer border-0 bg-transparent p-0 text-left focus-visible:outline-none",
            OnClick = _ => HandleCardClick(srcCaptured, numCaptured),
            OnPointerEnter = e => HandleCardPointerEnter(numCaptured, e.PointerType),
            OnPointerLeave = _ => HandleCardPointerLeave(numCaptured),
            OnFocus = _ => HandleCardFocus(numCaptured),
            OnBlur = _ => HandleCardBlur(numCaptured),
            OnKeyDown = e =>
            {
                if (e.Key == "Enter" || e.Key == " ")
                {
                    e.PreventDefault();
                    HandleCardClick(srcCaptured, numCaptured);
                }
                else if (e.Key == "Escape" && IsPreviewOpen)
                {
                    e.PreventDefault();
                    e.StopPropagation();
                    HidePreview(immediately: false);
                }
            },
            Children = [surface],
        };
        btn.Attributes["type"] = "button";
        btn.Attributes["role"] = "listitem";
        btn.Attributes["data-slot"] = "arc-source-cards-item";
        btn.Attributes["data-number"] = SourceCardsFormat.Number(number);
        btn.Attributes["data-highlighted"] = engine.IsHighlighted ? "true" : "false";
        btn.Attributes["data-domain"] = domain;
        return btn;
    }

    private Node BuildSkeletonNode(int index)
    {
        var surfRef = new Ref<Element>();
        _skeletonSurfaceRefs.Add(surfRef);

        var surface = new DrawingSurface(_paintSkeleton)
        {
            Ref = surfRef,
            Measure = static ctx => new Size(float.IsFinite(ctx.AvailableWidth) ? ctx.AvailableWidth : 180f, SourceCardsTokens.CardHeight),
            ClipToBounds = false,
            Class = "block h-[84px] w-full pointer-events-none",
        };
        surface.Attributes["aria-hidden"] = "true";

        var slot = new Div
        {
            Key = FormattableString.Invariant($"skeleton-{index}"),
            Class = "h-[84px] w-full pointer-events-none",
            Children = [surface],
        };
        slot.Attributes["aria-hidden"] = "true";
        slot.Attributes["data-slot"] = "arc-source-cards-skeleton";
        return slot;
    }

    private Node BuildStackNode(IReadOnlyList<SourceCardsSource> sources, SourceCardsLabels labels)
    {
        int hiddenCount = Math.Max(0, sources.Count - _max);
        string sites = _stackEngine.SitesText;
        string stackName = labels.StackName(hiddenCount, sites);

        var surface = new DrawingSurface(_paintStack)
        {
            Ref = _stackSurfaceRef,
            Measure = static ctx => new Size(float.IsFinite(ctx.AvailableWidth) ? ctx.AvailableWidth : 180f, SourceCardsTokens.CardHeight),
            ClipToBounds = false,
            PaintOverflow = new Thickness(6.0, 8.0, 6.0, 8.0),
            Class = "block h-[84px] w-full pointer-events-none",
        };
        surface.Attributes["aria-hidden"] = "true";

        var btn = new UIButton
        {
            Key = "source-cards-stack",
            Ref = _stackBtnRef,
            AriaLabel = stackName,
            Class = "relative block h-[84px] w-full cursor-pointer border-0 bg-transparent p-0 text-left focus-visible:outline-none",
            OnClick = _ => HandleStackClick(fromKeyboard: false),
            OnPointerEnter = _ => HandleStackHover(true),
            OnPointerLeave = _ => HandleStackHover(false),
            OnFocus = _ =>
            {
                _stackEngine.IsFocused = true;
                (_stackSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
            },
            OnBlur = _ =>
            {
                _stackEngine.IsFocused = false;
                (_stackSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
            },
            OnKeyDown = e =>
            {
                if (e.Key == "Enter" || e.Key == " ")
                {
                    e.PreventDefault();
                    HandleStackClick(fromKeyboard: true);
                }
            },
            Children = [surface],
        };
        btn.Attributes["type"] = "button";
        btn.Attributes["data-slot"] = "arc-source-cards-stack";
        btn.Attributes["data-hidden-count"] = hiddenCount.ToString(CultureInfo.InvariantCulture);
        btn.Attributes["data-highlighted"] = _stackEngine.IsHighlighted ? "true" : "false";
        return btn;
    }

    // ------------------------------------------------------------------ Interactions (Cards, Stack, Retry, Citations, Preview)

    private void HandleCardClick(SourceCardsSource source, int number)
    {
        MarkInteracted();
        HidePreview(immediately: false);
        var args = new SourceCardsSourceEventArgs(source, number);
        SourceInvoked?.Invoke(this, args);
        OnSourceInvoked?.Invoke(source, number);
        OnOpenSource?.Invoke(source, number - 1);
    }

    private void HandleCardPointerEnter(int number, PointerType pointerType)
    {
        if (pointerType == PointerType.Touch) return;

        var motion = EffectiveMotionLevel;
        if (CardEngineOf(number) is { } eng && eng.SetHovered(true, motion))
        {
            InvalidateCardSurface(number);
        }

        _hoveredCardNumber = number;
        _previewGraceRemainingSec = 0.0;

        if (IsPreviewOpen)
        {
            // An open preview switches to the next card immediately and glides.
            ShowPreviewForSource(number);
        }
        else
        {
            _previewIntentRemainingSec = SourceCardsTokens.PreviewIntent.TotalSeconds;
        }
        UpdateClock();
    }

    private void HandleCardPointerLeave(int number)
    {
        var motion = EffectiveMotionLevel;
        if (CardEngineOf(number) is { } eng && eng.SetHovered(false, motion))
        {
            InvalidateCardSurface(number);
        }

        if (_hoveredCardNumber != number) return;
        _hoveredCardNumber = null;
        _previewIntentRemainingSec = 0.0;

        if (!IsPreviewOpen || _focusedCardNumber == number)
        {
            UpdateClock();
            return;
        }

        _previewGraceRemainingSec = SourceCardsTokens.PreviewGrace.TotalSeconds;
        UpdateClock();
    }

    private void HandleCardFocus(int number)
    {
        _focusedCardNumber = number;
        if (CardEngineOf(number) is { } eng)
        {
            eng.IsFocused = true;
            InvalidateCardSurface(number);
        }
        // Keyboard focus opens preview immediately.
        ShowPreviewForSource(number);
    }

    private void HandleCardBlur(int number)
    {
        if (_focusedCardNumber == number) _focusedCardNumber = null;
        if (CardEngineOf(number) is { } eng)
        {
            eng.IsFocused = false;
            InvalidateCardSurface(number);
        }
        if (_previewedCardNumber == number && _hoveredCardNumber != number)
        {
            HidePreview(immediately: false);
        }
    }

    private void HandleStackHover(bool hovered)
    {
        if (_stackEngine.SetHovered(hovered, EffectiveMotionLevel))
        {
            (_stackSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
            UpdateClock();
        }
    }

    private void HandleStackClick(bool fromKeyboard)
    {
        MarkInteracted();
        _pendingFocusAfterStackExpand = fromKeyboard;
        SetExpandedCore(true);
    }

    private void HandleRetryClick()
    {
        MarkInteracted();
        ActiveSimulation?.Restart();
        OnRetry?.Invoke();
        RetryRequested?.Invoke(this, EventArgs.Empty);
        UpdateClock();
    }

    private void SetExpandedCore(bool expanded)
    {
        if (_isExpanded == expanded) return;
        _isExpanded = expanded;
        RefreshAfterStateChange(animate: true);
        OnExpandedChanged?.Invoke(expanded);
        ExpandedChanged?.Invoke(this, new SourceCardsExpandedEventArgs(expanded));
    }

    // ------------------------------------------------------------------ Citations & Highlight

    internal void RegisterCitation(SourceCitation citation)
    {
        if (!_citations.Contains(citation))
        {
            _citations.Add(citation);
        }
        SyncCitation(citation);
    }

    internal void UnregisterCitation(SourceCitation citation) => _citations.Remove(citation);

    internal string ComputeCitationName(int number)
    {
        var sources = DisplayedSources;
        var src = number >= 1 && number <= sources.Count ? sources[number - 1] : null;
        return EffectiveLabels.CitationName(
            number,
            src?.Title,
            src is null ? null : SourceCardsFormat.Domain(src.Url));
    }

    internal void SyncCitation(SourceCitation citation)
    {
        citation.SetAccessibleName(ComputeCitationName(citation.Number));
        citation.SetHighlighted(EffectiveHighlighted is { } h && h == citation.Number);
    }

    internal void OnCitationClicked(SourceCitation citation)
    {
        MarkInteracted();
        _hoverCitationNumber = null;
        HighlightCore(citation.Number, fromCitation: true);
    }

    internal void OnCitationHoverStarted(SourceCitation citation)
    {
        if (_hoverCitationNumber == citation.Number) return;
        _hoverCitationNumber = citation.Number;
        SyncHighlightImperative();
        UpdateClock();
    }

    internal void OnCitationHoverEnded(SourceCitation citation)
    {
        if (_hoverCitationNumber != citation.Number) return;
        _hoverCitationNumber = null;
        SyncHighlightImperative();
        UpdateClock();
    }

    private void HighlightCore(int number, bool fromCitation)
    {
        if (number < 1) return;
        if (number > _max && number <= DisplayedSources.Count && !_isExpanded)
        {
            SetExpandedCore(true);
        }
        _highlighted = number;
        _timedHighlightNumber = number;
        _highlightRemainingSec = SourceCardsTokens.HighlightFor.TotalSeconds;
        SyncHighlightImperative();
        if (fromCitation)
        {
            RaiseHighlightChanged(number);
        }
        UpdateClock();
    }

    private void RaiseHighlightChanged(int? number)
    {
        OnHighlightChanged?.Invoke(number);
        HighlightChanged?.Invoke(this, new SourceCardsHighlightEventArgs(number));
    }

    // ------------------------------------------------------------------ Preview Positioning (0 DOM rebuilds!)

    private void ShowPreviewCore(SourceCardsSource source, int number)
    {
        _previewIntentRemainingSec = 0.0;
        _previewGraceRemainingSec = 0.0;

        if (_previewedCardNumber is { } prev && prev != number && CardElementOf(prev) is { } prevEl)
        {
            prevEl.SetAttributeOverride("aria-description", null);
        }

        float containerW = ResolveContainerWidth();
        float wanted = SourceCardsTokens.PreviewWidth;
        float previewW = containerW > 1f ? MathF.Min(wanted, containerW) : wanted;

        float cardLeft = 0f;
        float cardRight = previewW;
        float cardTop = 0f;
        float cardBottom = SourceCardsTokens.CardHeight;

        if (CardElementOf(number) is { } cardEl && _rootRef.Current is { } rootEl
            && cardEl.BoundingRect.IsFinite && rootEl.BoundingRect.IsFinite)
        {
            var cr = cardEl.BoundingRect;
            var rr = rootEl.BoundingRect;
            cardLeft = cr.X - rr.X;
            cardRight = cr.Right - rr.X;
            cardTop = cr.Y - rr.Y;
            cardBottom = cr.Bottom - rr.Y;
        }
        else
        {
            // Fallback geometric estimate before layout
            int idx = number - 1;
            int col = idx % Math.Max(1, _columns);
            int row = idx / Math.Max(1, _columns);
            float cellW = MathF.Max(120f, (containerW - SourceCardsTokens.GridGap * (_columns - 1)) / Math.Max(1, _columns));
            cardLeft = col * (cellW + SourceCardsTokens.GridGap);
            cardRight = cardLeft + cellW;
            cardTop = SourceCardsTokens.StatusHeight + SourceCardsTokens.StatusMarginBottom + row * (SourceCardsTokens.CardHeight + SourceCardsTokens.GridGap);
            cardBottom = cardTop + SourceCardsTokens.CardHeight;
        }

        bool fitsLeft = containerW <= 1f || cardLeft + previewW <= containerW + 0.5f;
        float targetX = fitsLeft ? cardLeft : MathF.Max(0f, cardRight - previewW);
        float estH = MathF.Max(100f, _previewEngine.MeasuredHeight);
        float aboveY = cardTop - estH - SourceCardsTokens.PreviewOffset;
        bool placeBelow = false; // Official placement defaults above (TopEdgeAlignedLeft / TopEdgeAlignedRight)
        float targetY = placeBelow ? cardBottom + SourceCardsTokens.PreviewOffset : aboveY;

        var placement = (placeBelow, fitsLeft) switch
        {
            (false, true) => SourceCardsPreviewPlacement.TopEdgeAlignedLeft,
            (false, false) => SourceCardsPreviewPlacement.TopEdgeAlignedRight,
            (true, true) => SourceCardsPreviewPlacement.BottomEdgeAlignedLeft,
            (true, false) => SourceCardsPreviewPlacement.BottomEdgeAlignedRight,
        };

        _previewedCardNumber = number;
        if (CardElementOf(number) is { } curEl)
        {
            string help = string.IsNullOrWhiteSpace(source.Snippet) ? source.Title : source.Snippet!;
            curEl.SetAttributeOverride("aria-description", help);
        }

        _previewEngine.Show(source, targetX, targetY, previewW, placement, EffectiveMotionLevel);
        SyncPreviewWrapImperative();
        if (_previewSurfaceRef.Current is DrawingSurfaceElement surfEl)
        {
            surfEl.InvalidateLayout();
            surfEl.InvalidatePaint();
        }
        UpdateClock();
    }

    // ------------------------------------------------------------------ State Refresh & Imperative DOM Sync

    private void RefreshAfterStateChange(bool animate)
    {
        var status = EffectiveStatus;
        var sources = DisplayedSources;
        bool empty = IsEmptyResult;

        RebuildCellPlan(status, sources);
        PruneStaleCards(sources);
        SyncAllEngines(animate);

        if (IsSimulating)
        {
            var sim = ActiveSimulation;
            _simAnswerHost?.Sync(sim);
            bool hasSimAns = sim is not null && sim.AnswerShown > 0;
            if (hasSimAns != _lastHasSimAnswer && _answerWrapRef.Current is { } aw)
            {
                _lastHasSimAnswer = hasSimAns;
                aw.SetStyleOverride("margin-bottom", !hasSimAns ? "0px" : IsWebhookExample ? "16px" : "12px");
                aw.SetAttributeOverride("data-has-answer", hasSimAns ? "true" : "false");
                if (IsWebhookExample && !hasSimAns) SetAnswerHeight(0);
            }
        }

        bool needsRebuild = NeedsStructuralRebuild(sources);
        if (needsRebuild)
        {
            Invalidate();
        }

        // Always sync imperative overrides so previously applied SetStyleOverride / SetAttributeOverride
        // values never go stale across reconciled structural rebuilds.
        SyncStatusRowImperative();
        SyncGridDimensionsImperative(animateHeight: animate);
        SyncHighlightImperative();
        SyncCitationsImperative();
        SyncCardAccessibleNamesImperative();
        InvalidateAllSurfaces();

        AnnounceState(status, sources.Count, empty);
        UpdateClock();

        if (_pendingFocusAfterStackExpand)
        {
            _pendingFocusAfterStackExpand = false;
            int targetNum = _max + 1;
            if (CardElementOf(targetNum) is { } nextCard)
            {
                nextCard.Focus();
            }
        }
    }

    private bool NeedsStructuralRebuild(IReadOnlyList<SourceCardsSource> sources)
    {
        int planHash = ComputePlanHash(_plan, sources);
        return planHash != _builtCellHash
            || IsSimulating != _builtSimulating
            || !ReferenceEquals(_content, _builtContent)
            || !ReferenceEquals(EffectiveLabels, _builtLabels);
    }

    private void RebuildCellPlan(SourceCardsStatus status, IReadOnlyList<SourceCardsSource> sources)
    {
        int reserved = status == SourceCardsStatus.Searching ? EffectiveTotal ?? 0 : 0;
        _plan = SourceCardsFormat.Plan(sources.Count, reserved, _max, _isExpanded);
        _columns = SourceCardsFormat.Columns(ResolveContainerWidth(), _max);
    }

    private void PruneStaleCards(IReadOnlyList<SourceCardsSource> sources)
    {
        if (_cardEngines.Count <= sources.Count) return;
        var active = new HashSet<string>(StringComparer.Ordinal);
        for (int i = 0; i < sources.Count; i++) active.Add(sources[i].Key);

        List<string>? dead = null;
        foreach (string key in _cardEngines.Keys)
        {
            if (!active.Contains(key))
            {
                (dead ??= new List<string>(4)).Add(key);
            }
        }
        if (dead is null) return;
        for (int i = 0; i < dead.Count; i++)
        {
            _cardEngines.Remove(dead[i]);
            _cardBtnRefs.Remove(dead[i]);
            _cardSurfaceRefs.Remove(dead[i]);
        }
    }

    private void SyncAllEngines(bool animate)
    {
        var status = EffectiveStatus;
        var sources = DisplayedSources;
        var labels = EffectiveLabels;
        var motion = EffectiveMotionLevel;

        string meta = DisplayedMeta;
        if (IsWebhookExample && (status != SourceCardsStatus.Done || IsEmptyResult) && meta.Length > 0) meta = "· " + meta;
        _statusEngine.Configure(status, IsEmptyResult, DisplayedWord, DisplayedCount, meta, motion, animate);

        if (sources.Count > _max)
        {
            var hidden = new List<SourceCardsSource>(sources.Count - _max);
            var siteNames = new List<string>(sources.Count - _max);
            for (int i = _max; i < sources.Count; i++)
            {
                var src = sources[i];
                hidden.Add(src);
                siteNames.Add(string.IsNullOrWhiteSpace(src.Site) ? SourceCardsFormat.Domain(src.Url) : src.Site!);
            }
            string sitesSummary = SourceCardsFormat.Sites(siteNames);
            _stackEngine.Configure(hidden, labels.More(hidden.Count), sitesSummary, motion, animate);
            _stackBtnRef.Current?.SetAttributeOverride("aria-label", labels.StackName(hidden.Count, sitesSummary));
        }

        float targetGridH = ComputeGridHeight(_plan.Count, _columns);
        _gridHeightEngine.SetTarget(targetGridH, motion, animate && _initialized);
    }

    private void SyncStatusRowImperative()
    {
        var status = EffectiveStatus;
        var sources = DisplayedSources;
        var labels = EffectiveLabels;
        bool empty = IsEmptyResult;
        bool overflow = sources.Count > _max;
        bool showRetry = EffectiveAllowsRetry && (status == SourceCardsStatus.Error || empty);
        bool showToggle = overflow && !showRetry;
        bool showRow = _isStatusVisible || overflow || showRetry;

        if (_rootRef.Current is { } rootEl)
        {
            rootEl.SetAttributeOverride("data-status", StatusAttribute(status));
            rootEl.SetAttributeOverride("data-expanded", _isExpanded ? "true" : "false");
            rootEl.SetAttributeOverride("data-empty", empty ? "true" : "false");
            rootEl.SetAttributeOverride("data-simulating", IsSimulating ? "true" : "false");
            rootEl.SetAttributeOverride("data-motion", EffectiveMotionLevel.ToString().ToLowerInvariant());
        }

        if (_statusRowRef.Current is { } rowEl)
        {
            rowEl.SetStyleOverride("display", showRow ? "flex" : "none");
            rowEl.SetStyleOverride("margin-bottom", showRow ? "12px" : "0px");
        }
        if (_statusLeftRef.Current is { } leftEl)
        {
            leftEl.SetStyleOverride("display", _isStatusVisible ? "flex" : "none");
        }
        if (_retryBtnRef.Current is { } retryEl)
        {
            retryEl.SetStyleOverride("display", showRetry ? "inline-flex" : "none");
            retryEl.SetAttributeOverride("aria-label", status == SourceCardsStatus.Error ? labels.Retry : labels.SearchAgain);
        }
        if (_retryTextRef.Current is { } rtEl)
        {
            rtEl.SetStyleOverride("display", status == SourceCardsStatus.Error ? "inline" : "none");
        }
        if (_searchAgainTextRef.Current is { } saEl)
        {
            saEl.SetStyleOverride("display", status == SourceCardsStatus.Error ? "none" : "inline");
        }
        if (_toggleBtnRef.Current is { } togEl)
        {
            togEl.SetStyleOverride("display", showToggle ? "inline-flex" : "none");
            togEl.SetAttributeOverride("aria-expanded", _isExpanded ? "true" : "false");
            togEl.SetAttributeOverride("aria-label", _isExpanded ? labels.ShowLess : labels.ShowAll);
        }
        if (_showAllTextRef.Current is { } allEl)
        {
            allEl.SetStyleOverride("display", _isExpanded ? "none" : "inline-flex");
        }
        if (_showLessTextRef.Current is { } lessEl)
        {
            lessEl.SetStyleOverride("display", _isExpanded ? "inline-flex" : "none");
        }
        (_statusSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
    }

    private void SyncGridDimensionsImperative(bool animateHeight)
    {
        var motion = EffectiveMotionLevel;
        float targetH = ComputeGridHeight(_plan.Count, _columns);
        _gridHeightEngine.SetTarget(targetH, motion, animateHeight && _initialized);

        if (_gridRef.Current is { } gridEl)
        {
            gridEl.SetStyleOverride("grid-template-columns", FormattableString.Invariant($"repeat({_columns}, minmax(0, 1fr))"));
            gridEl.SetAttributeOverride("data-columns", _columns.ToString(CultureInfo.InvariantCulture));
            gridEl.SetAttributeOverride("aria-busy", EffectiveStatus == SourceCardsStatus.Searching ? "true" : "false");
            gridEl.SetAttributeOverride("data-item-status", EffectiveStatus == SourceCardsStatus.Searching ? EffectiveLabels.Busy : null);
        }
        SyncGridClipImperative();
    }

    private void SetAnswerHeight(float height)
    {
        if (!IsMounted || !IsWebhookExample) return;
        double target = height > .5 && _lastHasSimAnswer ? height + 16 : 0;
        if (Math.Abs(target - _answerHeightEngine.TargetHeight) < .25) return;
        _answerHeightEngine.SetTarget(target, EffectiveMotionLevel, animate: true);
        SyncClip(Rt.AnswerClipRef, _answerHeightEngine);
        UpdateClock();
    }

    private void SyncGridClipImperative() => SyncClip(_gridClipRef, _gridHeightEngine);

    private void SyncClip(Ref<Element> clip, SourceCardsHeightEngine engine)
    {
        if (clip.Current is not { } clipEl) return;
        if (engine.IsAnimating(EffectiveMotionLevel))
        {
            clipEl.SetStyleOverride("height", FormattableString.Invariant($"{Math.Max(0.0, engine.CurrentHeight):0.##}px"));
            clipEl.SetStyleOverride("overflow", "hidden");
        }
        else
        {
            // "auto", not null: a rebuild during the height animation bakes an intermediate height into the node.
            clipEl.SetStyleOverride("height", "auto");
            clipEl.SetStyleOverride("overflow", "visible");
        }
    }

    private string BuildClipStyle(SourceCardsHeightEngine engine)
    {
        if (engine.IsAnimating(EffectiveMotionLevel))
        {
            return FormattableString.Invariant($"height:{Math.Max(0.0, engine.CurrentHeight):0.##}px;overflow:hidden;");
        }
        return "overflow:visible;";
    }

    private void SyncHighlightImperative()
    {
        int? hl = EffectiveHighlighted;
        var sources = DisplayedSources;
        var motion = EffectiveMotionLevel;

        if (_rootRef.Current is { } rootEl)
        {
            rootEl.SetAttributeOverride("data-highlighted", hl?.ToString(CultureInfo.InvariantCulture));
        }

        for (int i = 0; i < sources.Count; i++)
        {
            bool isHl = hl == i + 1;
            string key = sources[i].Key;
            if (_cardEngines.TryGetValue(key, out var eng) && eng.SetHighlighted(isHl, motion))
            {
                if (_cardSurfaceRefs.TryGetValue(key, out var sr))
                {
                    (sr.Current as DrawingSurfaceElement)?.InvalidatePaint();
                }
            }
            if (_cardBtnRefs.TryGetValue(key, out var br) && br.Current is { } btnEl)
            {
                btnEl.SetAttributeOverride("data-highlighted", isHl ? "true" : "false");
            }
        }

        bool stackHl = hl is { } n && n > _max && !_isExpanded;
        if (_stackEngine.SetHighlighted(stackHl, motion))
        {
            (_stackSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        }
        if (_stackBtnRef.Current is { } stackEl)
        {
            stackEl.SetAttributeOverride("data-highlighted", stackHl ? "true" : "false");
        }

        SyncCitationsImperative();
    }

    private void SyncCitationsImperative()
    {
        for (int i = 0; i < _citations.Count; i++)
        {
            SyncCitation(_citations[i]);
        }
    }

    private void SyncCardAccessibleNamesImperative()
    {
        var sources = DisplayedSources;
        var labels = EffectiveLabels;
        bool opens = EffectiveOpensLinks;
        for (int i = 0; i < sources.Count; i++)
        {
            var src = sources[i];
            if (_cardBtnRefs.TryGetValue(src.Key, out var br) && br.Current is { } btnEl)
            {
                string dom = SourceCardsFormat.Domain(src.Url);
                btnEl.SetAttributeOverride("aria-label", labels.CardName(i + 1, src.Title, dom, opens));
            }
        }
    }

    private void SyncPreviewWrapImperative()
    {
        if (_previewWrapRef.Current is not { } wrapEl) return;
        bool visible = _previewEngine.IsVisible;
        wrapEl.SetAttributeOverride("data-open", IsPreviewOpen ? "true" : "false");
        wrapEl.SetAttributeOverride("data-placement", _previewEngine.Placement.ToString());
        wrapEl.SetAttributeOverride("aria-hidden", IsPreviewOpen ? "false" : "true");
        wrapEl.SetStyleOverride("visibility", visible ? "visible" : "hidden");
        wrapEl.SetStyleOverride("left", FormattableString.Invariant($"{_previewEngine.GlideX.Value:0.##}px"));
        wrapEl.SetStyleOverride("top", FormattableString.Invariant($"{_previewEngine.GlideY.Value:0.##}px"));
        wrapEl.SetStyleOverride("width", FormattableString.Invariant($"{_previewEngine.Width:0.##}px"));
    }

    private string BuildPreviewWrapStyle()
    {
        string vis = _previewEngine.IsVisible ? "visible" : "hidden";
        return FormattableString.Invariant(
            $"visibility:{vis};left:{_previewEngine.GlideX.Value:0.##}px;top:{_previewEngine.GlideY.Value:0.##}px;width:{_previewEngine.Width:0.##}px;");
    }

    private void UpdateContainerWidth(float width)
    {
        if (MathF.Abs(_containerWidth - width) < 0.5f && _hasMeasuredWidth) return;
        _containerWidth = width;
        _hasMeasuredWidth = true;
        int nextCols = SourceCardsFormat.Columns(width, _max);
        if (nextCols != _columns)
        {
            _columns = nextCols;
            SyncGridDimensionsImperative(animateHeight: false);
        }
    }

    private float ResolveContainerWidth()
    {
        if (_rootRef.Current is { } rootEl && rootEl.BoundingRect.IsFinite && rootEl.BoundingRect.Width > 1f)
        {
            _containerWidth = rootEl.BoundingRect.Width;
            _hasMeasuredWidth = true;
        }
        return _containerWidth;
    }

    private static float ComputeGridHeight(int cellCount, int columns)
    {
        int rows = SourceCardsFormat.Rows(cellCount, columns);
        return rows <= 0 ? 0f : rows * SourceCardsTokens.CardHeight + (rows - 1) * SourceCardsTokens.GridGap;
    }

    // ------------------------------------------------------------------ Observable Sources & Simulation Hooks

    private void ObserveSources(IReadOnlyList<SourceCardsSource>? sources)
    {
        if (_observedSources is not null)
        {
            _observedSources.CollectionChanged -= OnSourcesCollectionChanged;
            _observedSources = null;
        }
        if (sources is INotifyCollectionChanged obs && IsMounted)
        {
            _observedSources = obs;
            _observedSources.CollectionChanged += OnSourcesCollectionChanged;
        }
    }

    private void OnSourcesCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        if (!IsMounted) return;
        RefreshAfterStateChange(animate: true);
    }

    private void UpdateSimulationHook()
    {
        var wanted = IsMounted ? ActiveSimulation : null;
        if (!ReferenceEquals(wanted, _hookedSim))
        {
            UnhookSimulation();
            _hookedSim = wanted;
            if (_hookedSim is not null)
            {
                _hookedSim.Changed += OnSimulationChanged;
                _hookedSim.Cued += OnSimulationCued;
            }
        }
        if (wanted is null)
        {
            UpdateClock();
            return;
        }
        if (!wanted.HasStarted)
        {
            if (!_simulatedAnnounced)
            {
                _simulatedAnnounced = true;
                Announce(EffectiveLabels.AnnounceSimulated);
            }
            wanted.Restart();
        }
        UpdateClock();
    }

    private void UnhookSimulation()
    {
        if (_hookedSim is null) return;
        _hookedSim.Changed -= OnSimulationChanged;
        _hookedSim.Cued -= OnSimulationCued;
        _hookedSim = null;
    }

    private void OnSimulationChanged(object? sender, EventArgs e)
    {
        if (!IsMounted || !ReferenceEquals(sender, ActiveSimulation)) return;
        // Restart publishes the initial search synchronously during mount.
        RefreshAfterStateChange(animate: _initialized);
    }

    private void OnSimulationCued(SourceCardsSimulationCue cue)
    {
        if (!IsMounted) return;
        switch (cue)
        {
            case SourceCardsSimulationCue.Reset:
                _isExpanded = false;
                _highlighted = null;
                _timedHighlightNumber = null;
                _highlightRemainingSec = 0.0;
                SyncHighlightImperative();
                break;
            case SourceCardsSimulationCue.FirstTour:
                Tour(2);
                break;
            case SourceCardsSimulationCue.SecondTour:
                Tour(ActiveSimulation?.SecondCitation ?? _max + 2);
                break;
            case SourceCardsSimulationCue.Collapse:
                _isExpanded = false;
                RefreshAfterStateChange(animate: true);
                break;
        }
    }

    private void Tour(int number)
    {
        int count = DisplayedSources.Count;
        if (count > 0)
        {
            HighlightCore(Math.Min(number, count), fromCitation: false);
        }
    }

    private void MarkInteracted()
    {
        if (ActiveSimulation is { } sim)
        {
            sim.Interacted = true;
        }
    }

    // ------------------------------------------------------------------ Announcements

    private void AnnounceState(SourceCardsStatus status, int count, bool empty)
    {
        string key = status switch
        {
            SourceCardsStatus.Searching => "searching:" + EffectiveQuery,
            SourceCardsStatus.Error => "error:" + EffectiveError,
            _ => empty ? "empty" : "done",
        };
        if (string.Equals(key, _announcedKey, StringComparison.Ordinal)) return;

        bool first = _announcedKey is null;
        _announcedKey = key;
        if (first && status == SourceCardsStatus.Done && !empty)
        {
            // A finished list shown from the start (history) has nothing to announce.
            return;
        }

        var labels = EffectiveLabels;
        string msg = status switch
        {
            SourceCardsStatus.Searching => labels.AnnounceSearching(EffectiveQuery),
            SourceCardsStatus.Error => labels.AnnounceFailed(EffectiveError),
            _ => empty ? labels.Empty : labels.AnnounceFound(count),
        };
        Announce(msg);
    }

    private void Announce(string text)
    {
        if (string.IsNullOrWhiteSpace(text)) return;
        _lastAnnouncement = text;
        _announcements.Add(text);
        _announcerRef.Current?.SetAttributeOverride("aria-label", text);
    }

    // ------------------------------------------------------------------ Theme & Surface Paint Callbacks

    private void HandleThemeChanged(ArcThemeState state)
    {
        if (!IsMounted) return;
        _icons.Clear();
        if (EffectiveMotionLevel == ArcMotionLevel.Off)
        {
            SnapAllEngines();
        }
        SyncStatusRowImperative();
        for (int i = 0; i < _citations.Count; i++)
        {
            _citations[i].RefreshThemeImperative();
        }
        InvalidateAllSurfaces();
        UpdateClock();
    }

    private void PaintStatusSurface(DrawingSurfacePaintContext ctx)
        => _statusEngine.Paint(
            ctx.DrawingContext,
            ctx.TextEngine,
            new Size(ctx.ContentBox.Width, ctx.ContentBox.Height),
            ArcThemeManager.PeekTokens(),
            EffectiveMotionLevel,
            _icons);

    private void PaintStackSurface(DrawingSurfacePaintContext ctx)
        => _stackEngine.Paint(
            ctx.DrawingContext,
            ctx.TextEngine,
            new Size(ctx.ContentBox.Width, ctx.ContentBox.Height),
            CardTokens,
            _icons, IsWebhookExample, _containerWidth < 360);

    private void PaintSkeletonSurface(DrawingSurfacePaintContext ctx)
        => SourceCardsSkeletonPainter.Paint(
            ctx.DrawingContext,
            new Size(ctx.ContentBox.Width, ctx.ContentBox.Height),
            CardTokens,
            _skeletonPhase,
            EffectiveMotionLevel, IsWebhookExample && _containerWidth < 360);

    private void PaintPreviewSurface(DrawingSurfacePaintContext ctx)
        => _previewEngine.Paint(
            ctx.DrawingContext,
            ctx.TextEngine,
            ArcThemeManager.PeekTokens(),
            EffectiveMotionLevel,
            _icons);

    private void InvalidateCardSurface(int number)
    {
        var sources = DisplayedSources;
        if (number < 1 || number > sources.Count) return;
        if (_cardSurfaceRefs.TryGetValue(sources[number - 1].Key, out var sr))
        {
            (sr.Current as DrawingSurfaceElement)?.InvalidatePaint();
        }
    }

    private void InvalidateAllSurfaces()
    {
        (_statusSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        (_stackSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        (_previewSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        foreach (var sr in _cardSurfaceRefs.Values)
        {
            (sr.Current as DrawingSurfaceElement)?.InvalidatePaint();
        }
        for (int i = 0; i < _skeletonSurfaceRefs.Count; i++)
        {
            (_skeletonSurfaceRefs[i].Current as DrawingSurfaceElement)?.InvalidatePaint();
        }
    }

    private void SnapAllEngines()
    {
        _statusEngine.Snap();
        _stackEngine.Snap();
        _previewEngine.Snap();
        _gridHeightEngine.Snap();
        _answerHeightEngine.Snap();
        SyncClip(Rt.AnswerClipRef, _answerHeightEngine);
        foreach (var eng in _cardEngines.Values) eng.Snap();
        SyncGridClipImperative();
        SyncPreviewWrapImperative();
    }

    // ------------------------------------------------------------------ Single UIClock Frame Loop (0 idle timers, 0 DOM rebuilds!)

    private bool HasVisibleSkeletons()
    {
        for (int i = 0; i < _plan.Count; i++)
        {
            if (_plan[i].Kind == SourceCardsCellKind.Skeleton) return true;
        }
        return false;
    }

    // A delayed preview, dismiss or highlight must still expire on time.
    private bool HasInteractionDeadline() =>
        _previewIntentRemainingSec > 0.0 || _previewGraceRemainingSec > 0.0 ||
        (_highlightRemainingSec > 0.0 && _timedHighlightNumber.HasValue);

    private bool NeedsClock()
    {
        if (!IsMounted) return false;
        if (ActiveSimulation is { HasMoreBeats: true }) return true;
        if (HasInteractionDeadline()) return true;

        var motion = EffectiveMotionLevel;
        if (motion == ArcMotionLevel.Off) return false;

        if (_statusEngine.IsAnimating(motion)) return true;
        if (_stackEngine.IsAnimating(motion)) return true;
        if (_previewEngine.IsAnimating(motion)) return true;
        if (_gridHeightEngine.IsAnimating(motion) || _answerHeightEngine.IsAnimating(motion)) return true;
        if (motion == ArcMotionLevel.Full && HasVisibleSkeletons()) return true;

        foreach (var eng in _cardEngines.Values)
        {
            if (eng.IsAnimating(motion)) return true;
        }
        return false;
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
        if (!DemoViewport.Enabled && IsSimulating && AiVisibleTimer.WaitIfHidden(_rootRef, _stepFrameAction, out _frameTimer))
        {
            _hasClock = false;
            return;
        }

        if (DemoViewport.Enabled && !HasInteractionDeadline() && !_previewedCardNumber.HasValue &&
            (_viewport ??= new(_rootRef, UpdateClock)).WaitIfHidden(Root))
            return;

        double rawDt = 0.016;
        if (Root?.Clock is { } clock)
        {
            var now = clock.Now;
            if (_hasClock)
            {
                rawDt = Math.Max(0.0, (now - _lastClock).TotalSeconds);
            }
            _lastClock = now;
            _hasClock = true;
        }

        // Simulation & behavioral timers use full elapsed dt so AdvanceClock(500) works deterministically in one jump.
        if (ActiveSimulation is { HasMoreBeats: true } sim)
        {
            sim.Advance(rawDt);
        }

        if (_previewIntentRemainingSec > 0.0)
        {
            _previewIntentRemainingSec -= rawDt;
            if (_previewIntentRemainingSec <= 0.0)
            {
                _previewIntentRemainingSec = 0.0;
                if (_hoveredCardNumber is { } hov)
                {
                    ShowPreviewForSource(hov);
                }
            }
        }

        if (_previewGraceRemainingSec > 0.0)
        {
            _previewGraceRemainingSec -= rawDt;
            if (_previewGraceRemainingSec <= 0.0)
            {
                _previewGraceRemainingSec = 0.0;
                if (_hoveredCardNumber is null)
                {
                    HidePreview(immediately: false);
                }
            }
        }

        if (_highlightRemainingSec > 0.0 && _timedHighlightNumber is { } hlNum)
        {
            _highlightRemainingSec -= rawDt;
            if (_highlightRemainingSec <= 0.0)
            {
                EndHighlight(hlNum);
            }
        }

        // Visual engines step smoothly (clamped dt <= 0.1s per frame for spring stability).
        double visualDt = Math.Clamp(rawDt, 0.0, 0.1);
        StepVisualEngines(visualDt, EffectiveMotionLevel);

        if (NeedsClock() && Root?.Clock is { } nextClock)
        {
            if (_frameTimer is null)
            {
                _frameTimer = nextClock.Schedule(s_frameInterval, _stepFrameAction);
            }
        }
        else
        {
            StopClock();
        }
    }

    private void StepVisualEngines(double dt, ArcMotionLevel motion)
    {
        if (_statusEngine.Step(dt, motion))
        {
            (_statusSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        }

        if (_stackEngine.Step(dt, motion))
        {
            (_stackSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        }

        if (_previewEngine.Step(dt, motion))
        {
            SyncPreviewWrapImperative();
            (_previewSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        }

        if (_answerHeightEngine.Step(dt, motion))
        {
            SyncClip(Rt.AnswerClipRef, _answerHeightEngine);
        }
        if (_gridHeightEngine.Step(dt, motion))
        {
            SyncGridClipImperative();
        }

        if (motion == ArcMotionLevel.Full && HasVisibleSkeletons())
        {
            _skeletonPhase += dt;
            for (int i = 0; i < _skeletonSurfaceRefs.Count; i++)
            {
                (_skeletonSurfaceRefs[i].Current as DrawingSurfaceElement)?.InvalidatePaint();
            }
        }

        foreach (var kv in _cardEngines)
        {
            if (kv.Value.Step(dt, motion) && _cardSurfaceRefs.TryGetValue(kv.Key, out var sr))
            {
                (sr.Current as DrawingSurfaceElement)?.InvalidatePaint();
            }
        }
    }

    // ------------------------------------------------------------------ Helpers

    private static int ComputePlanHash(List<SourceCardsCell> plan, IReadOnlyList<SourceCardsSource> sources)
    {
        var hc = new HashCode();
        hc.Add(plan.Count);
        for (int i = 0; i < plan.Count; i++)
        {
            var cell = plan[i];
            hc.Add((int)cell.Kind);
            hc.Add(cell.Index);
            if (cell.Kind == SourceCardsCellKind.Card && cell.Index < sources.Count)
            {
                hc.Add(sources[cell.Index].Key, StringComparer.Ordinal);
                hc.Add(sources[cell.Index].Title, StringComparer.Ordinal);
            }
        }
        return hc.ToHashCode();
    }

    private void ApplyRootDataAttributes(Div root, SourceCardsStatus status, bool expanded, bool empty)
    {
        root.Attributes["data-status"] = StatusAttribute(status);
        root.Attributes["data-expanded"] = expanded ? "true" : "false";
        root.Attributes["data-empty"] = empty ? "true" : "false";
        root.Attributes["data-simulating"] = IsSimulating ? "true" : "false";
        root.Attributes["data-motion"] = EffectiveMotionLevel.ToString().ToLowerInvariant();
        if (EffectiveHighlighted is { } hl)
        {
            root.Attributes["data-highlighted"] = hl.ToString(CultureInfo.InvariantCulture);
        }
    }

    private static string StatusAttribute(SourceCardsStatus status) => status switch
    {
        SourceCardsStatus.Searching => "searching",
        SourceCardsStatus.Error => "error",
        _ => "done",
    };
}

/// <summary>
/// Tiny isolated host for simulated streaming answer text so word-by-word streaming
/// never forces a structural rebuild of the parent <see cref="SourceCards"/> component.
/// </summary>
internal sealed partial class SourceCardsSimulatedAnswerHost : Component
{
    private SourceCardsSimulation? _sim;
    private int _shown;

    public SourceCardsSimulation? InitialSimulation { get; set; }
    public Action<SourceCardsSimulatedAnswerHost>? OnHostMounted { get; set; }

    protected override void OnMount()
    {
        _sim = InitialSimulation;
        _shown = _sim?.AnswerShown ?? 0;
        OnHostMounted?.Invoke(this);
    }

    public void Sync(SourceCardsSimulation? sim)
    {
        int nextShown = sim?.AnswerShown ?? 0;
        if (ReferenceEquals(_sim, sim) && _shown == nextShown) return;
        _sim = sim;
        _shown = nextShown;
        if (IsMounted) Invalidate();
    }

    protected override Node Build()
    {
        var sim = _sim ?? InitialSimulation;
        int shown = sim is not null ? Math.Min(sim.AnswerShown, sim.AnswerWords.Count) : 0;
        if (sim is null || shown <= 0)
        {
            return new Div { Style = "display:none;" };
        }

        var parts = new NodeList(shown * 2);
        for (int i = 0; i < shown; i++)
        {
            string token = sim.AnswerWords[i];
            if (SourceCardsFormat.CitationOf(token, out string trailing) is { } num)
            {
                parts.Add(new SourceCitation { Key = $"citation-{i}", Number = num });
                if (trailing.Length > 0) parts.Add(new UIText(trailing));
            }
            else if (token.Length > 2 && token[0] == '`' && token[^1] == '`')
            {
                parts.Add(new UIText(token[1..^1])
                {
                    Key = i,
                    Class = "rounded-[5px] bg-surface-muted px-1 font-mono text-[11px] leading-4",
                    Style = "font-family:'Geist Mono',monospace;font-size:11.18px;",
                });
            }
            else
            {
                parts.Add(new UIText(token) { Key = i });
            }
        }

        return new Div
        {
            Class = "flex flex-wrap items-center gap-x-1 text-[13px] leading-[19px] text-foreground",
            Style = sim.SecondCitation.HasValue ? "padding-top:1px;" : null,
            Children = parts,
        };
    }
}
