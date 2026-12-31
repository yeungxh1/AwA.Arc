using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Platform;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// Interactive LLM context-window token budget visualizer (1:1 fidelity rebuild of official
/// <c>TKCode.Arc.Special.Ai.ContextWindow</c>) built on retained <see cref="DrawingSurface"/> layers driven by a
/// single <see cref="UIClock"/> frame loop with 0 per-frame DOM rebuilds and 0 idle timers:
/// <list type="bullet">
///   <item>Header readout: 36 px display rolling token count (400 ms ease-out cubic), baseline-aligned window size,
///     used percentage (can exceed 100% on overflow) with warning/critical tinting, free tokens, and interactive
///     model switcher pill with spring-rotating chevron and keyboard-navigable dropdown menu.</item>
///   <item>Proportional 5 px segmented token-budget meter bar + 200-cell (20×10) OKLab waffle grid with dashed
///     compaction threshold line on row boundary, cumulative half-away-from-zero rounding, Append (9 ms/cell), Insert
///     (3 ms/cell), and Relayout (1.4 ms/cell) OKLab premultiplied recolor waves, and 720 ms fold sweep.</item>
///   <item>7-row interactive breakdown legend (System prompt, Tools, Files &amp; memory, Summary, Conversation, Free,
///     Output reserve) with rolling tabular counts &amp; percentages, 160 ms hover/click category isolation (cells 0.28,
///     rows 0.45), and crisp floating OKLCH cell hover tooltip.</item>
///   <item>Send message, Attach file, Compact now (plus optional Trim oldest &amp; Clear actions) with automatic
///     threshold (540 ms) and smaller-model (600 ms) compaction, 700 ms summarizing phase, crossfading status line,
///     responsive breakpoints (640 px stacked legend, 420 px stacked header), Light/Dark OKLCH palette, and
///     <c>Full</c>/<c>Reduced</c>/<c>Off</c> motion compliance.</item>
/// </list>
/// </summary>
public sealed partial class ContextWindow : Component
{
    private static readonly TimeSpan s_frameInterval = TimeSpan.FromMilliseconds(16);

    private sealed class RuntimeState
    {
        public readonly Ref<Element> RootRef = new();
        public readonly Ref<Element> HeaderRef = new();
        public readonly Ref<Element> ReadoutSurfaceRef = new();
        public readonly Ref<Element> PillWrapRef = new();
        public readonly Ref<Element> PillBtnRef = new();
        public readonly Ref<Element> PillSurfaceRef = new();
        public readonly Ref<Element> MenuRef = new();
        public readonly Ref<Element> BodyRef = new();
        public readonly Ref<Element> GridSurfaceRef = new();
        public readonly Ref<Element> LegendSurfaceRef = new();
        public readonly Ref<Element> FooterRef = new();
        public readonly Ref<Element> SendBtnRef = new();
        public readonly Ref<Element> AttachBtnRef = new();
        public readonly Ref<Element> TrimBtnRef = new();
        public readonly Ref<Element> ClearBtnRef = new();
        public readonly Ref<Element> CompactBtnRef = new();
        public readonly Ref<Element> CompactIconRef = new();
        public readonly Ref<Element> StatusSurfaceRef = new();
        public readonly Ref<Element> AnnouncerRef = new();
        public readonly Ref<Element> FocusHolderRef = new();

        public readonly ContextWindowReadoutEngine Readout = new();
        public readonly ContextWindowGridEngine Grid = new();
        public readonly ContextWindowLegendEngine Legend = new();
        public readonly ContextWindowStatusEngine Status = new();
        public readonly ContextWindowModelPillEngine Pill = new();

        public readonly ContextWindowRollValue[] PartValues = new ContextWindowRollValue[7];
        public readonly long[] SumScratch = new long[5];
        public readonly double[] BarScratch = new double[7];
        public readonly List<string> Announcements = new(16);
        public readonly List<Ref<Element>> MenuOptionRefs = new(8);

        public IContextWindowTimers Timers = null!;
        public Action StepFrameAction = null!;
        public Action<ArcThemeState> OnThemeChanged = null!;
        public Func<DrawingSurfaceMeasureContext, Size> MeasureReadout = null!;
        public Action<DrawingSurfacePaintContext> PaintReadout = null!;
        public Func<DrawingSurfaceMeasureContext, Size> MeasurePill = null!;
        public Action<DrawingSurfacePaintContext> PaintPill = null!;
        public Func<DrawingSurfaceMeasureContext, Size> MeasureGrid = null!;
        public Action<DrawingSurfacePaintContext> PaintGrid = null!;
        public Func<DrawingSurfaceMeasureContext, Size> MeasureLegend = null!;
        public Action<DrawingSurfacePaintContext> PaintLegend = null!;
        public Func<DrawingSurfaceMeasureContext, Size> MeasureStatus = null!;
        public Action<DrawingSurfacePaintContext> PaintStatus = null!;
    }

    private RuntimeState? _rt;
    private RuntimeState Rt => _rt ??= CreateRuntime();

    private RuntimeState CreateRuntime()
    {
        var rt = new RuntimeState();
        rt.Grid.ShowBudgetBar = _showBudgetBar;
        rt.Timers = _timersOverride ?? new ContextWindowUiClockTimers(() => Root?.Clock);
        rt.StepFrameAction = StepFrame;
        rt.OnThemeChanged = HandleThemeChanged;

        rt.MeasureReadout = ctx => rt.Readout.Measure(ctx.TextEngine, ctx.AvailableWidth);
        rt.PaintReadout = ctx => rt.Readout.Paint(ctx, Tokens);
        rt.MeasurePill = ctx => rt.Pill.Measure(ctx.TextEngine);
        rt.PaintPill = ctx => rt.Pill.Paint(ctx, Tokens);
        rt.MeasureGrid = ctx => rt.Grid.Measure(ctx.TextEngine, ctx.AvailableWidth);
        rt.PaintGrid = ctx => rt.Grid.Paint(ctx, Tokens);
        rt.MeasureLegend = ctx => rt.Legend.Measure(ctx.AvailableWidth, _stacked);
        rt.PaintLegend = ctx => rt.Legend.Paint(ctx, rt.Grid, Tokens);
        rt.MeasureStatus = ctx => rt.Status.Measure(ctx.TextEngine, ctx.AvailableWidth);
        rt.PaintStatus = ctx => rt.Status.Paint(ctx, Tokens);
        return rt;
    }

    private Ref<Element> _rootRef => Rt.RootRef;
    private Ref<Element> _headerRef => Rt.HeaderRef;
    private Ref<Element> _readoutSurfaceRef => Rt.ReadoutSurfaceRef;
    private Ref<Element> _pillWrapRef => Rt.PillWrapRef;
    private Ref<Element> _pillBtnRef => Rt.PillBtnRef;
    private Ref<Element> _pillSurfaceRef => Rt.PillSurfaceRef;
    private Ref<Element> _menuRef => Rt.MenuRef;
    private Ref<Element> _bodyRef => Rt.BodyRef;
    private Ref<Element> _gridSurfaceRef => Rt.GridSurfaceRef;
    private Ref<Element> _legendSurfaceRef => Rt.LegendSurfaceRef;
    private Ref<Element> _footerRef => Rt.FooterRef;
    private Ref<Element> _sendBtnRef => Rt.SendBtnRef;
    private Ref<Element> _attachBtnRef => Rt.AttachBtnRef;
    private Ref<Element> _trimBtnRef => Rt.TrimBtnRef;
    private Ref<Element> _clearBtnRef => Rt.ClearBtnRef;
    private Ref<Element> _compactBtnRef => Rt.CompactBtnRef;
    private Ref<Element> _statusSurfaceRef => Rt.StatusSurfaceRef;
    private Ref<Element> _announcerRef => Rt.AnnouncerRef;
    private Ref<Element> _focusHolderRef => Rt.FocusHolderRef;

    private ContextWindowReadoutEngine _readout => Rt.Readout;
    private ContextWindowGridEngine _grid => Rt.Grid;
    private ContextWindowLegendEngine _legend => Rt.Legend;
    private ContextWindowStatusEngine _status => Rt.Status;
    private ContextWindowModelPillEngine _pill => Rt.Pill;

    // Rolling numbers (1 used + 7 legend parts) & pre-allocated scratch buffers
    private ContextWindowRollValue _usedValue;
    private ContextWindowRollValue[] _partValues => Rt.PartValues;
    private long[] _sumScratch => Rt.SumScratch;
    private double[] _barScratch => Rt.BarScratch;
    private double _numbersNow;
    private double _shownWindow;

    // Cached delegates (zero per-build closure allocations)
    private Action _stepFrameAction => Rt.StepFrameAction;
    private Action<ArcThemeState> _onThemeChanged => Rt.OnThemeChanged;
    private Func<DrawingSurfaceMeasureContext, Size> _measureReadout => Rt.MeasureReadout;
    private Action<DrawingSurfacePaintContext> _paintReadout => Rt.PaintReadout;
    private Func<DrawingSurfaceMeasureContext, Size> _measurePill => Rt.MeasurePill;
    private Action<DrawingSurfacePaintContext> _paintPill => Rt.PaintPill;
    private Func<DrawingSurfaceMeasureContext, Size> _measureGrid => Rt.MeasureGrid;
    private Action<DrawingSurfacePaintContext> _paintGrid => Rt.PaintGrid;
    private Func<DrawingSurfaceMeasureContext, Size> _measureLegend => Rt.MeasureLegend;
    private Action<DrawingSurfacePaintContext> _paintLegend => Rt.PaintLegend;
    private Func<DrawingSurfaceMeasureContext, Size> _measureStatus => Rt.MeasureStatus;
    private Action<DrawingSurfacePaintContext> _paintStatus => Rt.PaintStatus;

    // Backing fields for public properties
    private IReadOnlyList<ContextWindowModel>? _modelsProp;
    private bool _modelsExplicit;
    private ContextWindowModel? _selectedModelProp;
    private IReadOnlyList<ContextWindowItem>? _itemsProp;
    private bool _itemsExplicit;
    private IReadOnlyList<ContextWindowItem>? _initialItemsProp;
    private bool _initialItemsExplicit;
    private IReadOnlyList<ContextWindowTurn>? _turnsProp;
    private bool _turnsExplicit;
    private IReadOnlyList<ContextWindowTurn>? _filesProp;
    private bool _filesExplicit;
    private double _threshold = 0.80;
    private Func<IReadOnlyList<ContextWindowItem>, long>? _summarizer;
    private int _keepRecentMessages = 2;
    private bool _autoCompact = true;
    private ContextWindowLabels? _labels;
    private bool _showBudgetBar = true;
    private bool _showTrimAction;
    private bool _showClearAction;
    private ArcMotionLevel? _motionLevelOverride;
    private double? _containerWidthOverride;

    // Effective runtime data
    private List<ContextWindowItem> _items = [];
    private IReadOnlyList<ContextWindowModel> _models = Array.Empty<ContextWindowModel>();
    private IReadOnlyList<ContextWindowTurn> _turns = Array.Empty<ContextWindowTurn>();
    private IReadOnlyList<ContextWindowTurn> _files = Array.Empty<ContextWindowTurn>();
    private ContextWindowModel? _model;
    private ContextWindowLayout? _layout;
    private bool _dataInitialized;
    private int _turnCursor;
    private int _fileCursor;
    private int _createdSeq;

    // Phase, status, hover/pin, menu, breakpoints
    private ContextWindowPhase _phase = ContextWindowPhase.Idle;
    private ContextWindowCompactReason _summarizingReason = ContextWindowCompactReason.Manual;
    private string _statusText = string.Empty;
    private ContextWindowTone _statusTone = ContextWindowTone.Info;
    private bool _statusIsIdle = true;
    private ContextWindowPart? _hoveredPart;
    private ContextWindowPart? _pinnedPart;
    private bool _menuOpen;
    private int _menuHighlightIndex = -1;
    private bool _stacked;
    internal bool UseExampleTheme { get; set; }
    private ArcDesignTokens Tokens => UseExampleTheme ? ArcSpecialAiParts.ExampleTokens : ArcThemeManager.PeekTokens();
    private bool _compactHeader;
    private bool _compactActions;
    private bool _tightActions;
    private bool _themeSubscribed;
    private bool _readyFired;
    private int _buildCount;
    private int _renderedModelCount = -1;
    private List<string> _announcements => Rt.Announcements;
    private List<Ref<Element>> _menuOptionRefs => Rt.MenuOptionRefs;
    private Element? _restoreFocusEl;

    // Single frame clock + action timers
    private IContextWindowTimers? _timersOverride;
    private IContextWindowTimers _timers
    {
        get => Rt.Timers;
        set
        {
            _timersOverride = value;
            if (_rt is not null) _rt.Timers = value;
        }
    }
    private IDisposable? _frameTimer;
    private TimeSpan _lastClock;
    private bool _hasClock;
    private IDisposable? _pendingCompaction;
    private IDisposable? _pendingLanding;

    public ContextWindow()
    {
    }

    protected override bool PropsEqual(Component other)
    {
        if (other is not ContextWindow o) return false;
        return _modelsExplicit == o._modelsExplicit
            && SeqEquals(_modelsProp, o._modelsProp)
            && Equals(_selectedModelProp, o._selectedModelProp)
            && _initialItemsExplicit == o._initialItemsExplicit
            && SeqEquals(_initialItemsProp, o._initialItemsProp)
            && _itemsExplicit == o._itemsExplicit
            && SeqEquals(_itemsProp, o._itemsProp)
            && _turnsExplicit == o._turnsExplicit
            && SeqEquals(_turnsProp, o._turnsProp)
            && _filesExplicit == o._filesExplicit
            && SeqEquals(_filesProp, o._filesProp)
            && Math.Abs(_threshold - o._threshold) < 1e-9
            && Equals(_summarizer, o._summarizer)
            && _keepRecentMessages == o._keepRecentMessages
            && _autoCompact == o._autoCompact
            && ContextWindowLabels.ContentEquals(_labels, o._labels)
            && UseExampleTheme == o.UseExampleTheme
            && _showBudgetBar == o._showBudgetBar
            && _showTrimAction == o._showTrimAction
            && _showClearAction == o._showClearAction
            && _motionLevelOverride == o._motionLevelOverride
            && _containerWidthOverride == o._containerWidthOverride
            && Equals(OnModelChanged, o.OnModelChanged)
            && Equals(OnCompacted, o.OnCompacted)
            && Equals(OnCompactedDetail, o.OnCompactedDetail)
            && Equals(OnItemsChanged, o.OnItemsChanged)
            && Equals(OnReady, o.OnReady)
            && string.Equals(Class, o.Class, StringComparison.Ordinal)
            && EqualityComparer<AttributeDictionary?>.Default.Equals(Rest, o.Rest);
    }

    protected override void AdoptProps(Component other)
    {
        var o = (ContextWindow)other;
        UseExampleTheme = o.UseExampleTheme;
        if (_modelsExplicit != o._modelsExplicit || !SeqEquals(_modelsProp, o._modelsProp)) Models = o._modelsProp;
        if (!Equals(_selectedModelProp, o._selectedModelProp)) SelectedModel = o._selectedModelProp;
        if (_initialItemsExplicit != o._initialItemsExplicit || !SeqEquals(_initialItemsProp, o._initialItemsProp)) InitialItems = o._initialItemsProp;
        if (_itemsExplicit != o._itemsExplicit || !SeqEquals(_itemsProp, o._itemsProp)) Items = o._itemsProp;
        if (_turnsExplicit != o._turnsExplicit || !SeqEquals(_turnsProp, o._turnsProp)) Turns = o._turnsProp;
        if (_filesExplicit != o._filesExplicit || !SeqEquals(_filesProp, o._filesProp)) Files = o._filesProp;
        Threshold = o._threshold;
        Summarizer = o._summarizer;
        KeepRecentMessages = o._keepRecentMessages;
        AutoCompact = o._autoCompact;
        if (!ContextWindowLabels.ContentEquals(_labels, o._labels)) Labels = o._labels;
        ShowBudgetBar = o._showBudgetBar;
        ShowTrimAction = o._showTrimAction;
        ShowClearAction = o._showClearAction;
        MotionLevelOverride = o._motionLevelOverride;
        ContainerWidthOverride = o._containerWidthOverride;
        OnModelChanged = o.OnModelChanged;
        OnCompacted = o.OnCompacted;
        OnCompactedDetail = o.OnCompactedDetail;
        OnItemsChanged = o.OnItemsChanged;
        OnReady = o.OnReady;
        Class = o.Class;
        Rest = o.Rest;
    }

    private static bool SeqEquals<T>(IReadOnlyList<T>? a, IReadOnlyList<T>? b)
    {
        if (ReferenceEquals(a, b)) return true;
        if (a is null || b is null || a.Count != b.Count) return false;
        var cmp = EqualityComparer<T>.Default;
        for (int i = 0; i < a.Count; i++)
        {
            if (!cmp.Equals(a[i], b[i])) return false;
        }
        return true;
    }

    // ------------------------------------------------------------------ Public API (100% backward compatible + 1:1 TKCode.Arc)

    /// <summary>Selectable models. Null uses built-in defaults (Atlas 1, Cirrus M, Kestrel S); an empty list shows no model.</summary>
    public IReadOnlyList<ContextWindowModel>? Models
    {
        get => _modelsProp;
        set
        {
            _modelsProp = value;
            _modelsExplicit = value is not null;
            if (IsMounted)
            {
                ReloadModels(relayout: true);
            }
        }
    }

    /// <summary>Active model (null picks the first model in <see cref="Models"/>).</summary>
    public ContextWindowModel? SelectedModel
    {
        get => _selectedModelProp ?? _model;
        set
        {
            if (ReferenceEquals(_selectedModelProp, value) && ReferenceEquals(_model, value)) return;
            _selectedModelProp = value;
            if (IsMounted)
            {
                ApplySelectedModel(value, fromUser: false);
            }
        }
    }

    /// <summary>Initial items seed (backward-compatible AwA.Arc API). When null and <see cref="Items"/> is null, loads default session.</summary>
    public IReadOnlyList<ContextWindowItem>? InitialItems
    {
        get => _initialItemsProp;
        set
        {
            _initialItemsProp = value;
            _initialItemsExplicit = value is not null;
            if (IsMounted && !_itemsExplicit)
            {
                _items = value is null ? new List<ContextWindowItem>(ContextWindowPresets.CreateItems()) : new List<ContextWindowItem>(value);
                RebuildLayout(ContextWindowWave.Insert);
            }
        }
    }

    /// <summary>Items in the window (TKCode.Arc API). Takes precedence over <see cref="InitialItems"/> when set.</summary>
    public IReadOnlyList<ContextWindowItem>? Items
    {
        get => _itemsProp;
        set
        {
            _itemsProp = value;
            _itemsExplicit = value is not null;
            if (IsMounted)
            {
                _items = value is null ? [] : new List<ContextWindowItem>(value);
                RebuildLayout(ContextWindowWave.Insert);
            }
        }
    }

    /// <summary>Turns added by Send message (null uses built-in 5 turns; empty hides Send message).</summary>
    public IReadOnlyList<ContextWindowTurn>? Turns
    {
        get => _turnsProp;
        set
        {
            _turnsProp = value;
            _turnsExplicit = value is not null;
            if (IsMounted)
            {
                _turns = value ?? Array.Empty<ContextWindowTurn>();
                SyncButtonsImperative();
            }
        }
    }

    /// <summary>Files added by Attach file (null uses built-in 3 files; empty hides Attach file).</summary>
    public IReadOnlyList<ContextWindowTurn>? Files
    {
        get => _filesProp;
        set
        {
            _filesProp = value;
            _filesExplicit = value is not null;
            if (IsMounted)
            {
                _files = value ?? Array.Empty<ContextWindowTurn>();
                SyncButtonsImperative();
            }
        }
    }

    /// <summary>Share of the window at which compaction triggers (default 0.80, clamped to 0.01..1.0).</summary>
    public double Threshold
    {
        get => _threshold;
        set
        {
            double coerced = double.IsFinite(value) ? Math.Clamp(value, 0.01, 1.0) : 0.80;
            if (Math.Abs(_threshold - coerced) < 1e-9) return;
            _threshold = coerced;
            if (IsMounted)
            {
                RebuildLayout(ContextWindowWave.Insert);
                if (_statusIsIdle) ShowIdleStatus(announce: false);
            }
        }
    }

    /// <summary>Custom summary token-size estimator for folded messages. Null uses 6% clamped to 4K..24K.</summary>
    public Func<IReadOnlyList<ContextWindowItem>, long>? Summarizer
    {
        get => _summarizer;
        set => _summarizer = value;
    }

    /// <summary>Number of newest conversation messages preserved by compaction (default 2).</summary>
    public int KeepRecentMessages
    {
        get => _keepRecentMessages;
        set
        {
            int coerced = Math.Max(0, value);
            if (_keepRecentMessages == coerced) return;
            _keepRecentMessages = coerced;
            if (IsMounted)
            {
                RebuildLayout(ContextWindowWave.Insert);
            }
        }
    }

    /// <summary>Automatically compacts after crossing threshold or switching to an overfull model (default true).</summary>
    public bool AutoCompact
    {
        get => _autoCompact;
        set => _autoCompact = value;
    }

    /// <summary>Localized labels and formatters (1:1 TKCode.Arc).</summary>
    [System.Diagnostics.CodeAnalysis.AllowNull]
    public ContextWindowLabels Labels
    {
        get => _labels ?? ContextWindowLabels.FromLocalization(ArcLocalization.ResolveManager(this));
        set
        {
            _labels = value;
            if (IsMounted)
            {
                _ = _labels is null ? ContextWindowLabels.FromLocalization(ArcLocalization.ResolveManager(this)) : null;
                ApplyLabelsImperative();
            }
        }
    }

    /// <summary>Shows the proportional 5 px segmented token-budget meter bar above the 200-cell grid (default true).</summary>
    public bool ShowBudgetBar
    {
        get => _showBudgetBar;
        set
        {
            if (_showBudgetBar == value) return;
            _showBudgetBar = value;
            if (_rt is not null) _rt.Grid.ShowBudgetBar = value;
            if (IsMounted)
            {
                (_gridSurfaceRef.Current as DrawingSurfaceElement)?.InvalidateLayout();
                InvalidateGridPaint();
            }
        }
    }

    /// <summary>Shows the optional "Trim oldest" button in the footer (default false).</summary>
    public bool ShowTrimAction
    {
        get => _showTrimAction;
        set
        {
            if (_showTrimAction == value) return;
            _showTrimAction = value;
            if (IsMounted) SyncButtonsImperative();
        }
    }

    /// <summary>Shows the optional "Clear" button in the footer (default false).</summary>
    public bool ShowClearAction
    {
        get => _showClearAction;
        set
        {
            if (_showClearAction == value) return;
            _showClearAction = value;
            if (IsMounted) SyncButtonsImperative();
        }
    }

    /// <summary>Optional motion level override for deterministic previews and tests.</summary>
    public ArcMotionLevel? MotionLevelOverride
    {
        get => _motionLevelOverride;
        set
        {
            if (_motionLevelOverride == value) return;
            _motionLevelOverride = value;
            if (IsMounted) HandleMotionChanged();
        }
    }

    /// <summary>Optional card width override (px) for deterministic responsive breakpoint previews and tests.</summary>
    public double? ContainerWidthOverride
    {
        get => _containerWidthOverride;
        set
        {
            if (_containerWidthOverride == value) return;
            _containerWidthOverride = value;
            if (IsMounted && value is > 0)
            {
                UpdateBreakpoints((float)value.Value - ContextWindowTokens.OverrideInset);
            }
        }
    }

    // Legacy AwA.Arc callbacks (100% preserved)
    public Action<ContextWindowModel>? OnModelChanged { get; set; }
    public Action<long>? OnCompacted { get; set; }

    // Extended callbacks & 1:1 TKCode.Arc events
    public Action<ContextWindowCompactedEventArgs>? OnCompactedDetail { get; set; }
    public Action<ContextWindowItemsChangedEventArgs>? OnItemsChanged { get; set; }
    public Action<ContextWindow>? OnReady { get; set; }
    public event EventHandler<ContextWindowModelChangedEventArgs>? ModelChanged;
    public event EventHandler<ContextWindowCompactedEventArgs>? Compacted;
    public event EventHandler<ContextWindowItemsChangedEventArgs>? ItemsChanged;

    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    // Read-only state properties (1:1 TKCode.Arc)
    public ContextWindowPhase Phase => _phase;
    public long UsedTokens => _layout?.Used ?? 0;
    public long FreeTokens => _layout?.Free ?? 0;
    public bool CanCompact => _phase == ContextWindowPhase.Idle && ContextWindowBudget.FoldableCount(_items, _keepRecentMessages) > 0;
    public bool IsWarning => _layout?.IsWarning ?? false;
    public bool IsOver => _layout?.IsOver ?? false;
    public bool IsStacked => _stacked;
    public bool IsCompactHeader => _compactHeader;
    public ContextWindowModel? ActiveModel => _model;

    // Internal testability surface
    internal IContextWindowTimers Timers { get => _timers; set => _timers = value ?? new ContextWindowUiClockTimers(() => Root?.Clock); }
    internal int BuildCount => _buildCount;
    internal bool HasActiveFrameLoop => _frameTimer is not null;
    internal bool HasPendingActionTimers => _pendingCompaction is not null || _pendingLanding is not null;
    internal ContextWindowLayout? CurrentLayout => _layout;
    internal IReadOnlyList<ContextWindowItem> EffectiveItems => _items;
    internal IReadOnlyList<ContextWindowModel> EffectiveModels => _models;
    internal ContextWindowModel? EffectiveModel => _model;
    internal string StatusText => _statusText;
    internal ContextWindowTone StatusTone => _statusTone;
    internal IReadOnlyList<string> Announcements => _announcements;
    internal ContextWindowGridEngine GridEngine => _grid;
    internal ContextWindowReadoutEngine ReadoutEngine => _readout;
    internal ContextWindowLegendEngine LegendEngine => _legend;
    internal ContextWindowStatusEngine StatusEngine => _status;
    internal ContextWindowModelPillEngine PillEngine => _pill;
    internal bool IsMenuOpen => _menuOpen;
    internal int MenuHighlightIndex => _menuHighlightIndex;
    internal ContextWindowPart? HoveredPart => _hoveredPart;
    internal ContextWindowPart? PinnedPart => _pinnedPart;

    private ContextWindowLabels EffectiveLabels =>
        _labels ?? ContextWindowLabels.ResolveCached(ArcLocalization.ResolveManager(this));
    private ArcMotionLevel EffectiveMotionLevel => _motionLevelOverride ?? ArcThemeManager.Current.MotionLevel;
    private bool IsFullMotion => EffectiveMotionLevel == ArcMotionLevel.Full;
    private int ThresholdPercent => ContextWindowFormat.ThresholdPercent(_threshold);

    // ------------------------------------------------------------------ Public Interactive Actions

    /// <summary>Appends the next queued turn as a conversation message (1:1 TKCode.Arc).</summary>
    public void Send()
    {
        EnsureDataInitialized();
        if (_phase != ContextWindowPhase.Idle || _turns.Count == 0) return;

        var turn = _turns[_turnCursor % _turns.Count];
        _turnCursor = (_turnCursor + 1) % _turns.Count;
        var item = new ContextWindowItem($"turn-{++_createdSeq}", turn.Label, ContextWindowCategory.Messages, turn.Tokens);
        InsertItem(item);
        RebuildLayout(ContextWindowWave.Append);
        ReportAddition(item, EffectiveLabels.Sent(turn.Label, ContextWindowFormat.Tokens(turn.Tokens)), ContextWindowChange.Sent);
    }

    /// <summary>Attaches the next queued file at the end of Files &amp; memory (1:1 TKCode.Arc).</summary>
    public void Attach()
    {
        EnsureDataInitialized();
        if (_phase != ContextWindowPhase.Idle || _files.Count == 0) return;

        var file = _files[_fileCursor % _files.Count];
        _fileCursor = (_fileCursor + 1) % _files.Count;
        var item = new ContextWindowItem($"file-{++_createdSeq}", file.Label, ContextWindowCategory.Files, file.Tokens);
        InsertItem(item);
        RebuildLayout(ContextWindowWave.Insert);
        ReportAddition(item, EffectiveLabels.Attached(file.Label, ContextWindowFormat.Tokens(file.Tokens)), ContextWindowChange.Attached);
    }

    /// <summary>Adds an arbitrary item with the same wave, status, and threshold checks as Send/Attach (1:1 TKCode.Arc).</summary>
    public void AddItem(ContextWindowItem item)
    {
        ArgumentNullException.ThrowIfNull(item);
        EnsureDataInitialized();
        if (_phase != ContextWindowPhase.Idle) return;

        int index = InsertItem(item);
        var wave = item.Category == ContextWindowCategory.Messages && index == _items.Count - 1
            ? ContextWindowWave.Append
            : ContextWindowWave.Insert;
        RebuildLayout(wave);
        string tokText = ContextWindowFormat.Tokens(item.Tokens);
        string text = item.Category == ContextWindowCategory.Files
            ? EffectiveLabels.Attached(item.Label, tokText)
            : EffectiveLabels.Added(item.Label, tokText);
        ReportAddition(item, text, ContextWindowChange.Added);
    }

    /// <summary>Folds all messages except the newest <see cref="KeepRecentMessages"/> into the summary (1:1 TKCode.Arc).</summary>
    public void Compact()
    {
        EnsureDataInitialized();
        if (!CanCompact) return;
        CancelPendingCompaction();
        BeginSummarizing(ContextWindowCompactReason.Manual);
    }

    /// <summary>Removes the oldest conversation message (or oldest file if no messages remain) with smooth reflow.</summary>
    public void TrimOldest()
    {
        EnsureDataInitialized();
        if (_phase != ContextWindowPhase.Idle) return;
        CancelPendingCompaction();

        int idx = -1;
        for (int i = 0; i < _items.Count; i++)
        {
            if (_items[i].Category == ContextWindowCategory.Messages)
            {
                idx = i;
                break;
            }
        }
        if (idx < 0)
        {
            for (int i = 0; i < _items.Count; i++)
            {
                if (_items[i].Category == ContextWindowCategory.Files)
                {
                    idx = i;
                    break;
                }
            }
        }
        if (idx < 0)
        {
            SetStatus(EffectiveLabels.NothingToClear, ContextWindowTone.Info);
            return;
        }

        var removed = _items[idx];
        _items.RemoveAt(idx);
        RebuildLayout(ContextWindowWave.Insert);
        SetStatus(EffectiveLabels.Trimmed(removed.Label, ContextWindowFormat.Tokens(removed.Tokens)), ContextWindowTone.Info);
        RaiseItemsChanged(ContextWindowChange.Trimmed, removed);
    }

    /// <summary>Clears all conversation messages and summary while keeping system prompt, tools, and files.</summary>
    public void Clear()
    {
        EnsureDataInitialized();
        if (_phase != ContextWindowPhase.Idle) return;
        CancelPendingCompaction();

        long clearedTokens = 0;
        var kept = new List<ContextWindowItem>(_items.Count);
        for (int i = 0; i < _items.Count; i++)
        {
            var it = _items[i];
            if (it.Category is ContextWindowCategory.Messages or ContextWindowCategory.Summary)
            {
                clearedTokens += Math.Max(0, it.Tokens);
            }
            else
            {
                kept.Add(it);
            }
        }
        if (clearedTokens == 0 && kept.Count == _items.Count)
        {
            SetStatus(EffectiveLabels.NothingToClear, ContextWindowTone.Info);
            return;
        }

        _items = kept;
        RebuildLayout(ContextWindowWave.Insert);
        SetStatus(EffectiveLabels.Cleared(ContextWindowFormat.Tokens(clearedTokens)), ContextWindowTone.Success);
        RaiseItemsChanged(ContextWindowChange.Cleared, null);
    }

    /// <summary>Resets items back to initial state with smooth reflow.</summary>
    public void Reset()
    {
        CancelPendingCompaction();
        _pendingLanding?.Dispose();
        _pendingLanding = null;
        _grid.EndFold();
        _phase = ContextWindowPhase.Idle;
        _turnCursor = 0;
        _fileCursor = 0;
        _pinnedPart = null;
        _hoveredPart = null;
        _grid.ClearCellHover();

        if (_itemsExplicit)
        {
            _items = _itemsProp is null ? [] : new List<ContextWindowItem>(_itemsProp);
        }
        else if (_initialItemsExplicit)
        {
            _items = _initialItemsProp is null ? [] : new List<ContextWindowItem>(_initialItemsProp);
        }
        else
        {
            _items = new List<ContextWindowItem>(ContextWindowPresets.CreateItems());
        }

        RebuildLayout(ContextWindowWave.Insert);
        ApplyHighlight(animate: IsFullMotion);
        ShowIdleStatus(announce: false);
        RaiseItemsChanged(ContextWindowChange.Reset, null);
    }

    /// <summary>Selects a model by reference or Id (programmatic switcher).</summary>
    public void SelectModel(ContextWindowModel model)
    {
        ArgumentNullException.ThrowIfNull(model);
        EnsureDataInitialized();
        if (_phase != ContextWindowPhase.Idle) return;
        _selectedModelProp = model;
        ApplySelectedModel(model, fromUser: true);
    }

    /// <summary>Highlights a legend category and dims others (cells 0.28, rows 0.45); null clears transient hover.</summary>
    internal void SetHover(ContextWindowPart? part)
    {
        if (_hoveredPart == part) return;
        _hoveredPart = part;
        ApplyHighlight(animate: IsFullMotion);
    }

    /// <summary>Toggles pinned category isolation (clicking a legend row or grid cell).</summary>
    internal void TogglePin(ContextWindowPart part)
    {
        _pinnedPart = _pinnedPart == part ? null : part;
        ApplyHighlight(animate: IsFullMotion);
        RefreshTooltipText();
    }

    /// <summary>Clears any active pinned isolation.</summary>
    public void ClearIsolation()
    {
        if (_pinnedPart is null && _hoveredPart is null) return;
        _pinnedPart = null;
        _hoveredPart = null;
        _grid.ClearCellHover();
        ApplyHighlight(animate: IsFullMotion);
    }

    /// <summary>Lands a summarizing compaction immediately (tests).</summary>
    internal void LandNow()
    {
        _pendingLanding?.Dispose();
        _pendingLanding = null;
        Land();
    }

    /// <summary>Advances the retained visual clock directly (tests).</summary>
    internal void AdvanceAnimation(double seconds)
    {
        if (seconds <= 0.0) return;
        StepAnimation(seconds);
    }

    // ------------------------------------------------------------------ Lifecycle

    protected override void OnMount()
    {
        if (!_themeSubscribed)
        {
            _themeSubscribed = true;
            ArcThemeManager.Changed += _onThemeChanged;
        }

        EnsureDataInitialized();
        SyncBreakpointsFromHost();
        SyncAllImperative();
        UpdateFrameLoop();

        if (!_readyFired)
        {
            _readyFired = true;
            OnReady?.Invoke(this);
        }
    }

    protected override void OnUnmount()
    {
        if (_themeSubscribed)
        {
            _themeSubscribed = false;
            ArcThemeManager.Changed -= _onThemeChanged;
        }
        CloseMenu(returnFocus: false);
        CancelPendingCompaction();
        if (_phase == ContextWindowPhase.Summarizing)
        {
            _pendingLanding?.Dispose();
            _pendingLanding = null;
            Land();
        }
        StopFrameLoop();
        SettleAnimations();
    }

    private void EnsureDataInitialized()
    {
        if (_dataInitialized) return;
        _dataInitialized = true;

        _grid.ShowBudgetBar = _showBudgetBar;
        _legend.SetLabels(EffectiveLabels);

        if (_modelsExplicit)
        {
            _models = _modelsProp is { Count: > 0 } m ? m : (_selectedModelProp is { } only ? [only] : Array.Empty<ContextWindowModel>());
        }
        else if (_selectedModelProp is { } onlySelected)
        {
            _models = [onlySelected];
        }
        else
        {
            _models = ContextWindowPresets.CreateModels();
        }
        _model = ResolveModel(_selectedModelProp);

        if (_itemsExplicit)
        {
            _items = _itemsProp is null ? [] : new List<ContextWindowItem>(_itemsProp);
        }
        else if (_initialItemsExplicit)
        {
            _items = _initialItemsProp is null ? [] : new List<ContextWindowItem>(_initialItemsProp);
        }
        else
        {
            _items = new List<ContextWindowItem>(ContextWindowPresets.CreateItems());
        }

        _turns = _turnsExplicit ? (_turnsProp ?? Array.Empty<ContextWindowTurn>()) : ContextWindowPresets.CreateTurns();
        _files = _filesExplicit ? (_filesProp ?? Array.Empty<ContextWindowTurn>()) : ContextWindowPresets.CreateFiles();

        RebuildLayout(ContextWindowWave.None);
        ShowIdleStatus(announce: false);
    }

    private ContextWindowModel? ResolveModel(ContextWindowModel? selected)
    {
        if (selected is not null)
        {
            for (int i = 0; i < _models.Count; i++)
            {
                if (ReferenceEquals(_models[i], selected)) return _models[i];
            }
            if (selected.Id.Length > 0)
            {
                for (int i = 0; i < _models.Count; i++)
                {
                    if (string.Equals(_models[i].Id, selected.Id, StringComparison.Ordinal)) return _models[i];
                }
            }
        }
        return _models.Count > 0 ? _models[0] : selected;
    }

    private void ReloadModels(bool relayout)
    {
        var previous = _model;
        _models = _modelsProp is { Count: > 0 } m
            ? m
            : (_selectedModelProp is { } only ? [only] : Array.Empty<ContextWindowModel>());
        _model = ResolveModel(_selectedModelProp);
        if (_renderedModelCount != _models.Count)
        {
            Invalidate();
        }
        UpdatePillImperative(animate: false);
        if (relayout)
        {
            RebuildLayout(ReferenceEquals(previous, _model) ? ContextWindowWave.Insert : ContextWindowWave.Relayout);
        }
        SyncMenuImperative();
    }

    private void ApplySelectedModel(ContextWindowModel? candidate, bool fromUser)
    {
        EnsureDataInitialized();
        var previous = _model;
        var resolved = ResolveModel(candidate);
        if (ReferenceEquals(previous, resolved))
        {
            SyncMenuImperative();
            return;
        }
        _model = resolved;
        UpdatePillImperative(animate: IsFullMotion);
        SyncMenuImperative();
        RebuildLayout(ContextWindowWave.Relayout);

        if (_phase == ContextWindowPhase.Idle && _model is { } model)
        {
            var layout = _layout!;
            if (layout.IsOver)
            {
                SetStatus(EffectiveLabels.OverModel(ContextWindowFormat.Tokens(layout.Used), ThresholdPercent, model.Name), ContextWindowTone.Warning);
                if (_autoCompact)
                {
                    ScheduleCompaction(ContextWindowCompactReason.ModelSwitch, ContextWindowTokens.ModelCompactionDelay);
                }
            }
            else
            {
                CancelPendingCompaction();
                SetStatus(EffectiveLabels.Switched(model.Name, ContextWindowFormat.Tokens(model.WindowTokens)), ContextWindowTone.Info);
            }
        }

        if (_model is not null)
        {
            OnModelChanged?.Invoke(_model);
        }
        ModelChanged?.Invoke(this, new ContextWindowModelChangedEventArgs(previous, _model));
    }

    // ------------------------------------------------------------------ Layout, Numbers & Compaction

    private int InsertItem(ContextWindowItem item)
    {
        int index = _items.Count;
        if (item.Category != ContextWindowCategory.Messages)
        {
            index = 0;
            for (int i = 0; i < _items.Count; i++)
            {
                if (_items[i].Category <= item.Category)
                {
                    index = i + 1;
                }
            }
        }
        _items.Insert(index, item);
        return index;
    }

    private void RebuildLayout(ContextWindowWave wave)
    {
        EnsureDataInitialized();
        long window = _model?.WindowTokens ?? 0;
        long reserve = _model?.ReserveTokens ?? 0;
        ContextWindowBudget.SumInto(_items, _sumScratch);
        var layout = ContextWindowBudget.Compute(window, reserve, _threshold, _sumScratch);
        var previous = _layout;
        _layout = layout;

        int start = wave == ContextWindowWave.Relayout ? 0 : ContextWindowBudget.FirstChange(previous?.Kinds, layout.Kinds);
        var gridWave = previous is null || start < 0 ? ContextWindowWave.None : wave;
        _grid.Apply(layout.Kinds, layout.ThresholdRow, gridWave, Math.Max(0, start), IsFullMotion, Tokens);

        UpdateRollingNumbers(animate: previous is not null && wave != ContextWindowWave.None);
        UpdateLayoutTexts();
        SyncAllImperative();
        UpdateFrameLoop();
    }

    private void UpdateRollingNumbers(bool animate)
    {
        var layout = _layout;
        if (layout is null) return;

        bool roll = animate && IsFullMotion;
        double now = _numbersNow;
        if (roll)
        {
            _usedValue.Tween(layout.Used, now, ContextWindowTokens.NumberDuration);
            for (int p = 0; p < 7; p++)
            {
                _partValues[p].Tween(layout.TokensOf((ContextWindowPart)p), now, ContextWindowTokens.NumberDuration);
            }
        }
        else
        {
            _usedValue.Jump(layout.Used);
            for (int p = 0; p < 7; p++)
            {
                _partValues[p].Jump(layout.TokensOf((ContextWindowPart)p));
            }
        }
        _shownWindow = layout.Window;
        PushNumbers();
    }

    private void PushNumbers()
    {
        double now = _numbersNow;
        bool readoutDirty = _readout.Show(_usedValue.Value(now), _shownWindow);
        bool legendDirty = false;
        for (int p = 0; p < 7; p++)
        {
            double val = _partValues[p].Value(now);
            _barScratch[p] = val;
            if (_legend.Show((ContextWindowPart)p, val, _shownWindow))
            {
                legendDirty = true;
            }
        }
        _grid.SetBudgetBarShares(_barScratch, _shownWindow, _threshold);

        if (readoutDirty) InvalidateReadoutPaint();
        if (legendDirty) InvalidateLegendPaint();
        if (_showBudgetBar) InvalidateGridPaint();
    }

    private void UpdateLayoutTexts()
    {
        var layout = _layout;
        if (layout is null) return;
        var labels = EffectiveLabels;
        int pct = ThresholdPercent;
        string windowText = ContextWindowFormat.Tokens(layout.Window);
        string usedText = ContextWindowFormat.Tokens(layout.Used);
        string ofText = labels.OfTokens(windowText);
        string freeText = labels.FreeTokens(ContextWindowFormat.Tokens(layout.Free));

        if (_readout.SetTexts(ofText, labels.Used, freeText, layout.IsWarning, layout.IsOver))
        {
            (_readoutSurfaceRef.Current as DrawingSurfaceElement)?.InvalidateLayout();
            InvalidateReadoutPaint();
        }

        _grid.SetCaptions(
            labels.CellSize(ContextWindowFormat.Tokens(layout.PerCell)),
            labels.CompactsAt(pct));
        InvalidateGridPaint();

        var partDescs = new string[7];
        for (int p = 0; p < 7; p++)
        {
            var part = (ContextWindowPart)p;
            long tok = layout.TokensOf(part);
            string name = PartName(part);
            string tokText = ContextWindowFormat.Tokens(tok);
            partDescs[p] = labels.GridPart(name, tokText);

            string? placeholder = null;
            if (tok <= 0)
            {
                placeholder = part == ContextWindowPart.Summary ? labels.NoSummary : tokText;
            }
            _legend.SetPlaceholder(part, placeholder);
        }
        InvalidateLegendPaint();

        // Accessible labels synced imperatively (zero DOM rebuilds)
        _rootRef.Current?.SetAttributeOverride("aria-label", labels.Region);
        _readoutSurfaceRef.Current?.SetAttributeOverride("aria-label",
            $"{usedText} {ofText}, {ContextWindowFormat.HeaderPercentText(layout.Used, layout.Window)} {labels.Used}, {freeText}");
        _gridSurfaceRef.Current?.SetAttributeOverride("aria-label",
            labels.GridDescription(_model?.Name ?? string.Empty, usedText, windowText, string.Join(", ", partDescs), pct));
        _legendSurfaceRef.Current?.SetAttributeOverride("aria-label", labels.Legend);

        RefreshTooltipText();
    }

    private void ApplyLabelsImperative()
    {
        _legend.SetLabels(EffectiveLabels);
        UpdatePillImperative(animate: false);
        UpdateLayoutTexts();
        if (_statusIsIdle) ShowIdleStatus(announce: false);
        SyncButtonsImperative();
        InvalidateAllSurfaces();
    }

    private string PartName(ContextWindowPart part)
    {
        var labels = EffectiveLabels;
        return part switch
        {
            ContextWindowPart.System => labels.SystemPrompt,
            ContextWindowPart.Tools => labels.Tools,
            ContextWindowPart.Files => labels.Files,
            ContextWindowPart.Summary => labels.Summary,
            ContextWindowPart.Messages => labels.Messages,
            ContextWindowPart.Free => labels.Free,
            _ => labels.Reserve,
        };
    }

    private void SetStatus(string text, ContextWindowTone tone, bool announce = true, bool idle = false)
    {
        _statusText = text;
        _statusTone = tone;
        _statusIsIdle = idle;
        _status.Show(text, tone, animate: IsMounted && IsFullMotion);
        (_statusSurfaceRef.Current as DrawingSurfaceElement)?.InvalidateLayout();
        InvalidateStatusPaint();
        _statusSurfaceRef.Current?.SetAttributeOverride("aria-label", text);
        _focusHolderRef.Current?.SetAttributeOverride("aria-label", text);
        if (announce && !string.IsNullOrEmpty(text))
        {
            _announcements.Add(text);
            _announcerRef.Current?.SetAttributeOverride("aria-label", text);
        }
        UpdateFrameLoop();
    }

    private void ShowIdleStatus(bool announce)
        => SetStatus(EffectiveLabels.Idle(ThresholdPercent), ContextWindowTone.Info, announce, idle: true);

    private void ReportAddition(ContextWindowItem item, string text, ContextWindowChange change)
    {
        var layout = _layout!;
        int pct = ThresholdPercent;
        if (layout.IsOver)
        {
            SetStatus(text + EffectiveLabels.PastThreshold(pct), ContextWindowTone.Warning);
            if (_autoCompact)
            {
                ScheduleCompaction(ContextWindowCompactReason.Threshold, ContextWindowTokens.ThresholdCompactionDelay);
            }
        }
        else if (layout.IsWarning)
        {
            SetStatus(text + EffectiveLabels.NearThreshold(pct), ContextWindowTone.Warning);
        }
        else
        {
            SetStatus(text, ContextWindowTone.Info);
        }
        RaiseItemsChanged(change, item);
    }

    private void ScheduleCompaction(ContextWindowCompactReason reason, TimeSpan delay)
    {
        CancelPendingCompaction();
        _pendingCompaction = _timers.Start(IsFullMotion ? delay : TimeSpan.Zero, () =>
        {
            _pendingCompaction = null;
            if (!IsMounted) return;
            RunAutomaticCompaction(reason);
        });
    }

    private void CancelPendingCompaction()
    {
        _pendingCompaction?.Dispose();
        _pendingCompaction = null;
    }

    private void RunAutomaticCompaction(ContextWindowCompactReason reason)
    {
        if (_phase != ContextWindowPhase.Idle || _layout is not { IsOver: true }) return;
        if (ContextWindowBudget.FoldableCount(_items, _keepRecentMessages) <= 0)
        {
            SetStatus(EffectiveLabels.NothingToFold, ContextWindowTone.Info);
            return;
        }
        BeginSummarizing(reason);
    }

    private void BeginSummarizing(ContextWindowCompactReason reason)
    {
        int count = ContextWindowBudget.FoldableCount(_items, _keepRecentMessages);
        if (count <= 0) return;

        _summarizingReason = reason;
        CloseMenu(returnFocus: false);
        HoldFocus();
        _phase = ContextWindowPhase.Summarizing;
        SyncAllImperative();

        if (_layout is { } layout)
        {
            _grid.BeginFold(layout.MessageStart, layout.MessageCells, IsFullMotion);
            InvalidateGridPaint();
        }

        var labels = EffectiveLabels;
        string text = reason switch
        {
            ContextWindowCompactReason.Threshold => labels.FoldingPastThreshold(ThresholdPercent, count),
            ContextWindowCompactReason.ModelSwitch => labels.FoldingForModel(_model?.Name ?? string.Empty, count),
            _ => labels.Folding(count),
        };
        SetStatus(text, ContextWindowTone.Working);

        _pendingLanding?.Dispose();
        _pendingLanding = _timers.Start(IsFullMotion ? ContextWindowTokens.SummarizingDuration : TimeSpan.Zero, () =>
        {
            _pendingLanding = null;
            if (!IsMounted) return;
            Land();
        });
        UpdateFrameLoop();
    }

    private void Land()
    {
        if (_phase != ContextWindowPhase.Summarizing) return;

        var result = ContextWindowBudget.Compact(_items, _keepRecentMessages, _summarizer, EffectiveLabels.SummaryItem);
        _grid.EndFold();
        _phase = ContextWindowPhase.Idle;

        if (result is null)
        {
            SyncAllImperative();
            ReleaseFocus();
            UpdateFrameLoop();
            return;
        }

        _items = new List<ContextWindowItem>(result.Items);
        RebuildLayout(ContextWindowWave.Insert);

        var layout = _layout!;
        string foldedText = ContextWindowFormat.Tokens(result.FoldedTokens);
        if (layout.IsOver)
        {
            SetStatus(EffectiveLabels.StillOver(foldedText, ThresholdPercent), ContextWindowTone.Warning);
        }
        else
        {
            SetStatus(EffectiveLabels.Folded(foldedText, ContextWindowFormat.Tokens(result.SummaryTokens)), ContextWindowTone.Success);
        }

        ReleaseFocus();

        var args = new ContextWindowCompactedEventArgs(
            result.Folded,
            result.FoldedTokens,
            result.SummaryTokens,
            result.Before,
            result.After,
            _summarizingReason);
        OnCompacted?.Invoke(args.SavedTokens);
        OnCompactedDetail?.Invoke(args);
        Compacted?.Invoke(this, args);
        RaiseItemsChanged(ContextWindowChange.Compacted, result.Summary);
    }

    private void RaiseItemsChanged(ContextWindowChange change, ContextWindowItem? item)
    {
        var args = new ContextWindowItemsChangedEventArgs(_items.ToArray(), change, item);
        OnItemsChanged?.Invoke(args);
        ItemsChanged?.Invoke(this, args);
    }

    // ------------------------------------------------------------------ Focus Retention (1:1 TKCode.Arc)

    private void HoldFocus()
    {
        var focused = Root?.FocusManager.FocusedElement;
        if (focused is null || _focusHolderRef.Current is not { } holder) return;
        if (ReferenceEquals(focused, _pillBtnRef.Current)
            || ReferenceEquals(focused, _sendBtnRef.Current)
            || ReferenceEquals(focused, _attachBtnRef.Current)
            || ReferenceEquals(focused, _trimBtnRef.Current)
            || ReferenceEquals(focused, _clearBtnRef.Current)
            || ReferenceEquals(focused, _compactBtnRef.Current))
        {
            _restoreFocusEl = focused;
            holder.Focus();
        }
    }

    private void ReleaseFocus()
    {
        var restore = _restoreFocusEl;
        _restoreFocusEl = null;
        if (_focusHolderRef.Current is not { } holder || !ReferenceEquals(Root?.FocusManager.FocusedElement, holder))
        {
            return;
        }
        if (restore is not null && IsElementFocusableAction(restore))
        {
            restore.Focus();
            return;
        }
        Element?[] candidates = [_sendBtnRef.Current, _attachBtnRef.Current, _compactBtnRef.Current, _pillBtnRef.Current];
        for (int i = 0; i < candidates.Length; i++)
        {
            if (candidates[i] is { } cand && IsElementFocusableAction(cand))
            {
                cand.Focus();
                return;
            }
        }
    }

    private bool IsElementFocusableAction(Element el)
    {
        if (ReferenceEquals(el, _sendBtnRef.Current)) return _turns.Count > 0 && _phase == ContextWindowPhase.Idle;
        if (ReferenceEquals(el, _attachBtnRef.Current)) return _files.Count > 0 && _phase == ContextWindowPhase.Idle;
        if (ReferenceEquals(el, _compactBtnRef.Current)) return CanCompact;
        if (ReferenceEquals(el, _pillBtnRef.Current)) return _model is not null && _phase == ContextWindowPhase.Idle;
        if (ReferenceEquals(el, _trimBtnRef.Current)) return _showTrimAction && _phase == ContextWindowPhase.Idle;
        if (ReferenceEquals(el, _clearBtnRef.Current)) return _showClearAction && _phase == ContextWindowPhase.Idle;
        return false;
    }

    // ------------------------------------------------------------------ Hover, Pin, Tooltip & Model Menu

    private void ApplyHighlight(bool animate)
    {
        var active = _hoveredPart ?? _pinnedPart;
        _grid.SetHover(active, animate);
        _legend.SetHighlight(_hoveredPart, _pinnedPart, animate);
        InvalidateGridPaint();
        InvalidateLegendPaint();
        UpdateFrameLoop();
    }

    private void OnGridPointerMove(PointerEvent e)
    {
        if (_gridSurfaceRef.Current is not { } el) return;
        var rect = el.GetBoundingClientRect();
        var local = new Point(e.Position.X - rect.X, e.Position.Y - rect.Y);
        int cell = _grid.HitTestCell(local, rect.Width);
        if (cell < 0)
        {
            if (_grid.HoveredCell >= 0)
            {
                _grid.ClearCellHover();
                _hoveredPart = null;
                ApplyHighlight(animate: IsFullMotion);
            }
            return;
        }

        var part = ContextWindowGridEngine.PartOf(_grid.KindAt(cell));
        bool changed = cell != _grid.HoveredCell || _hoveredPart != part;
        if (!changed) return;

        _hoveredPart = part;
        UpdateTooltipForCell(cell, part);
        ApplyHighlight(animate: IsFullMotion);
    }

    private void OnGridPointerLeave(PointerEvent _)
    {
        if (_grid.HoveredCell < 0 && _hoveredPart is null) return;
        _grid.ClearCellHover();
        _hoveredPart = null;
        ApplyHighlight(animate: IsFullMotion);
    }

    private void OnGridClick(PointerEvent e)
    {
        if (_gridSurfaceRef.Current is not { } el) return;
        var rect = el.GetBoundingClientRect();
        var local = new Point(e.Position.X - rect.X, e.Position.Y - rect.Y);
        int cell = _grid.HitTestCell(local, rect.Width);
        if (cell < 0)
        {
            ClearIsolation();
            return;
        }
        var part = ContextWindowGridEngine.PartOf(_grid.KindAt(cell));
        TogglePin(part);
        UpdateTooltipForCell(cell, part);
        InvalidateGridPaint();
    }

    private void UpdateTooltipForCell(int cell, ContextWindowPart part)
    {
        var layout = _layout;
        if (layout is null) return;
        long tok = layout.TokensOf(part);
        int cells = layout.CellsOf(part);
        string title = PartName(part);
        string pct = layout.Window > 0 ? ContextWindowFormat.LegendPercent(tok, layout.Window) : "0.0%";
        string tokStr = ContextWindowFormat.Tokens(tok);
        string cellWord = cells == 1 ? "cell" : "cells";
        string meta = FormattableString.Invariant($"{tokStr} ({pct}) · {cells} {cellWord}");
        string hint = _pinnedPart == part ? "Isolated · click to clear" : "Click to isolate";
        _grid.SetTooltip(cell, part, title, meta, hint, _pinnedPart == part);
    }

    private void RefreshTooltipText()
    {
        int cell = _grid.HoveredCell;
        if (cell >= 0 && cell < ContextWindowBudget.CellCount)
        {
            var part = ContextWindowGridEngine.PartOf(_grid.KindAt(cell));
            UpdateTooltipForCell(cell, part);
        }
    }

    private void OnLegendPointerMove(PointerEvent e)
    {
        if (_legendSurfaceRef.Current is not { } el) return;
        var rect = el.GetBoundingClientRect();
        var local = new Point(e.Position.X - rect.X, e.Position.Y - rect.Y);
        var part = _legend.HitTestRow(local, rect.Width);
        if (_hoveredPart == part) return;
        _grid.ClearCellHover();
        _hoveredPart = part;
        ApplyHighlight(animate: IsFullMotion);
    }

    private void OnLegendPointerLeave(PointerEvent _)
    {
        if (_hoveredPart is null) return;
        _hoveredPart = null;
        ApplyHighlight(animate: IsFullMotion);
    }

    private void OnLegendClick(PointerEvent e)
    {
        if (_legendSurfaceRef.Current is not { } el) return;
        var rect = el.GetBoundingClientRect();
        var local = new Point(e.Position.X - rect.X, e.Position.Y - rect.Y);
        var part = _legend.HitTestRow(local, rect.Width);
        if (part is { } hit)
        {
            TogglePin(hit);
        }
    }

    // ------------------------------------------------------------------ Model Switcher Pill & Menu (0 DOM rebuilds on toggle!)

    internal void ToggleMenu(bool keyboard = false)
    {
        if (_phase != ContextWindowPhase.Idle || _models.Count == 0) return;
        if (_menuOpen)
        {
            CloseMenu(returnFocus: keyboard);
        }
        else
        {
            OpenMenu(keyboard);
        }
    }

    private void OpenMenu(bool keyboard)
    {
        if (_menuOpen || _models.Count == 0) return;
        _menuOpen = true;
        _menuHighlightIndex = FindSelectedModelIndex();
        UpdatePillImperative(animate: IsFullMotion);
        SyncMenuImperative();
        if (keyboard && _menuHighlightIndex >= 0 && _menuHighlightIndex < _menuOptionRefs.Count)
        {
            _menuOptionRefs[_menuHighlightIndex].Current?.Focus();
        }
        UpdateFrameLoop();
    }

    private void CloseMenu(bool returnFocus)
    {
        if (!_menuOpen) return;
        _menuOpen = false;
        _menuHighlightIndex = -1;
        UpdatePillImperative(animate: IsFullMotion);
        SyncMenuImperative();
        if (returnFocus)
        {
            _pillBtnRef.Current?.Focus();
        }
        UpdateFrameLoop();
    }

    private int FindSelectedModelIndex()
    {
        for (int i = 0; i < _models.Count; i++)
        {
            if (ReferenceEquals(_models[i], _model)) return i;
        }
        return _models.Count > 0 ? 0 : -1;
    }

    private void OnPillKeyDown(KeyEvent e)
    {
        if (_phase != ContextWindowPhase.Idle) return;
        switch (e.PhysicalKey)
        {
            case PhysicalKey.ArrowDown:
            case PhysicalKey.ArrowUp:
                if (!_menuOpen)
                {
                    e.PreventDefault();
                    OpenMenu(keyboard: true);
                }
                else
                {
                    e.PreventDefault();
                    MoveMenuHighlight(e.PhysicalKey == PhysicalKey.ArrowDown ? 1 : -1);
                }
                break;
            case PhysicalKey.Escape:
                if (_menuOpen)
                {
                    e.PreventDefault();
                    CloseMenu(returnFocus: true);
                }
                break;
            case PhysicalKey.Enter:
            case PhysicalKey.Space:
                e.PreventDefault();
                ToggleMenu(keyboard: true);
                break;
        }
    }

    private void OnMenuOptionKeyDown(KeyEvent e, int idx)
    {
        switch (e.PhysicalKey)
        {
            case PhysicalKey.ArrowDown:
                e.PreventDefault();
                MoveMenuHighlight(1);
                break;
            case PhysicalKey.ArrowUp:
                e.PreventDefault();
                MoveMenuHighlight(-1);
                break;
            case PhysicalKey.Escape:
                e.PreventDefault();
                CloseMenu(returnFocus: true);
                break;
            case PhysicalKey.Enter:
            case PhysicalKey.Space:
                e.PreventDefault();
                SelectModelIndex(idx, returnFocus: true);
                break;
        }
    }

    private void MoveMenuHighlight(int delta)
    {
        if (_models.Count == 0) return;
        int cur = _menuHighlightIndex < 0 ? FindSelectedModelIndex() : _menuHighlightIndex;
        int next = ((cur + delta) % _models.Count + _models.Count) % _models.Count;
        _menuHighlightIndex = next;
        SyncMenuImperative();
        if (next < _menuOptionRefs.Count)
        {
            _menuOptionRefs[next].Current?.Focus();
        }
    }

    private void SelectModelIndex(int idx, bool returnFocus)
    {
        if (idx < 0 || idx >= _models.Count || _phase != ContextWindowPhase.Idle) return;
        var chosen = _models[idx];
        CloseMenu(returnFocus);
        _selectedModelProp = chosen;
        ApplySelectedModel(chosen, fromUser: true);
    }

    private void OnCardKeyDown(KeyEvent e)
    {
        if (e.PhysicalKey == PhysicalKey.Escape)
        {
            if (_menuOpen)
            {
                e.PreventDefault();
                CloseMenu(returnFocus: true);
            }
            else if (_pinnedPart is not null)
            {
                e.PreventDefault();
                ClearIsolation();
            }
        }
    }

    // ------------------------------------------------------------------ Imperative DOM Synchronization (0 DOM Rebuilds)

    private void SyncAllImperative()
    {
        var layout = _layout;
        bool idle = _phase == ContextWindowPhase.Idle;
        bool warn = layout?.IsWarning ?? false;
        bool over = layout?.IsOver ?? false;

        if (_rootRef.Current is { } rootEl)
        {
            rootEl.SetAttributeOverride("data-phase", idle ? "idle" : "summarizing");
            rootEl.SetAttributeOverride("data-warning", warn ? "true" : "false");
            rootEl.SetAttributeOverride("data-over", over ? "true" : "false");
            rootEl.SetAttributeOverride("data-stacked", _stacked ? "true" : "false");
            rootEl.SetAttributeOverride("data-compact-header", _compactHeader ? "true" : "false");
        }

        UpdatePillImperative(animate: false);
        SyncMenuImperative();
        SyncButtonsImperative();
        SyncBreakpointStylesImperative();
    }

    private void UpdatePillImperative(bool animate)
    {
        bool layoutChanged = _pill.Update(_model, _menuOpen, animate);
        if (layoutChanged)
        {
            (_pillSurfaceRef.Current as DrawingSurfaceElement)?.InvalidateLayout();
        }
        InvalidatePillPaint();

        bool visible = _model is not null;
        bool idle = _phase == ContextWindowPhase.Idle;

        if (_pillWrapRef.Current is { } wrap)
        {
            wrap.SetStyleOverride("display", visible ? "flex" : "none");
        }
        if (_pillBtnRef.Current is { } btn)
        {
            btn.SetAttributeOverride("aria-expanded", _menuOpen ? "true" : "false");
            btn.SetAttributeOverride("aria-label",
                _model is null ? string.Empty : EffectiveLabels.ModelPill(_model.Name, ContextWindowFormat.Tokens(_model.WindowTokens)));
            btn.SetAttributeOverride("data-open", _menuOpen ? "true" : "false");
            btn.SetAttributeOverride("disabled", idle ? null : "");
            btn.SetStyleOverride("opacity", idle ? "1" : "0.55");
            btn.SetStyleOverride("pointer-events", idle ? "auto" : "none");
        }
    }

    private void SyncMenuImperative()
    {
        if (_menuRef.Current is { } menuEl)
        {
            menuEl.SetStyleOverride("display", _menuOpen ? "flex" : "none");
        }
        for (int i = 0; i < _menuOptionRefs.Count && i < _models.Count; i++)
        {
            if (_menuOptionRefs[i].Current is not { } opt) continue;
            bool selected = ReferenceEquals(_models[i], _model);
            bool highlighted = i == _menuHighlightIndex;
            opt.SetAttributeOverride("aria-checked", selected ? "true" : "false");
            opt.SetAttributeOverride("data-selected", selected ? "true" : "false");
            opt.SetAttributeOverride("data-highlighted", highlighted ? "true" : "false");
        }
    }

    private void SyncButtonsImperative()
    {
        bool idle = _phase == ContextWindowPhase.Idle;
        bool canCompact = CanCompact;
        bool over = _layout?.IsOver ?? false;

        SyncButton(_sendBtnRef, visible: _turns.Count > 0, enabled: idle, ariaLabel: EffectiveLabels.Send);
        SyncButton(_attachBtnRef, visible: _files.Count > 0, enabled: idle, ariaLabel: EffectiveLabels.Attach);
        SyncButton(_trimBtnRef, visible: _showTrimAction, enabled: idle && _items.Count > 0, ariaLabel: EffectiveLabels.Trim);
        SyncButton(_clearBtnRef, visible: _showClearAction, enabled: idle && _items.Count > 0, ariaLabel: EffectiveLabels.Clear);
        SyncButton(_compactBtnRef, visible: true, enabled: canCompact, ariaLabel: EffectiveLabels.Compact);

        if (_compactBtnRef.Current is { } compactEl)
        {
            compactEl.SetAttributeOverride("data-over", over ? "true" : "false");
        }

        static void SyncButton(Ref<Element> btnRef, bool visible, bool enabled, string ariaLabel)
        {
            if (btnRef.Current is not { } el) return;
            el.SetStyleOverride("display", visible ? "inline-flex" : "none");
            el.SetAttributeOverride("disabled", enabled ? null : "");
            el.SetAttributeOverride("aria-label", ariaLabel);
            el.SetStyleOverride("opacity", enabled ? "1" : "0.45");
            el.SetStyleOverride("pointer-events", enabled ? "auto" : "none");
        }
    }

    private void SyncBreakpointsFromHost()
    {
        if (_containerWidthOverride is > 0)
            UpdateBreakpoints((float)_containerWidthOverride.Value - ContextWindowTokens.OverrideInset);
        else if (_headerRef.Current is { } header)
            UpdateBreakpoints(header.GetBoundingClientRect().Width);
    }

    private void UpdateBreakpoints(float content)
    {
        if (content <= 0f || !float.IsFinite(content)) return;
        bool stacked = content <= ContextWindowTokens.StackWidth;
        bool compactHeader = content <= ContextWindowTokens.HeaderStackWidth;
        bool compactActions = content <= ContextWindowTokens.CompactActionsWidth;
        bool tightActions = content <= ContextWindowTokens.TightActionsWidth;
        if (_stacked == stacked && _compactHeader == compactHeader &&
            _tightActions == tightActions && _compactActions == compactActions) return;

        _stacked = stacked;
        _compactHeader = compactHeader;
        _compactActions = compactActions;
        _tightActions = tightActions;
        _grid.IsStacked = stacked;

        SyncBreakpointStylesImperative();
        (_gridSurfaceRef.Current as DrawingSurfaceElement)?.InvalidateLayout();
        (_legendSurfaceRef.Current as DrawingSurfaceElement)?.InvalidateLayout();
        InvalidateGridPaint();
        InvalidateLegendPaint();
    }

    private void SyncBreakpointStylesImperative()
    {
        if (_rootRef.Current is { } rootEl)
        {
            rootEl.SetAttributeOverride("data-stacked", _stacked ? "true" : "false");
            rootEl.SetAttributeOverride("data-compact-header", _compactHeader ? "true" : "false");
        }
        if (_headerRef.Current is { } headerEl)
        {
            headerEl.SetStyleOverride("flex-direction", _compactHeader ? "column" : "row");
        }
        _menuRef.Current?.SetStyleOverride("left", _compactHeader ? "0px" : "auto");
        _menuRef.Current?.SetStyleOverride("right", _compactHeader ? "auto" : "0px");
        string padding = _tightActions ? "0 6px" : _compactActions ? "0 8px" : "0 12px";
        _sendBtnRef.Current?.SetStyleOverride("padding", padding);
        _attachBtnRef.Current?.SetStyleOverride("padding", padding);
        _compactBtnRef.Current?.SetStyleOverride("padding", padding);
        _compactBtnRef.Current?.SetStyleOverride("margin-left", _compactActions ? "0px" : "auto");
        Rt.CompactIconRef.Current?.SetStyleOverride("display", _tightActions ? "none" : "flex");
        _statusSurfaceRef.Current?.SetStyleOverride("min-height", _tightActions ? "38px" : "20px");
        if (_bodyRef.Current is { } bodyEl)
        {
            bodyEl.SetStyleOverride("flex-direction", _stacked ? "column" : "row");
            bodyEl.SetStyleOverride("gap", _stacked ? "18px" : "24px");
        }
        if (_legendSurfaceRef.Current is { } legendEl)
        {
            legendEl.SetStyleOverride("width", _stacked ? "100%" : "260px");
        }
    }

    // ------------------------------------------------------------------ Single UIClock Frame Loop (0 Idle Timers)

    private bool AnyNumberRolling()
    {
        if (_usedValue.IsMoving(_numbersNow)) return true;
        for (int p = 0; p < 7; p++)
        {
            if (_partValues[p].IsMoving(_numbersNow)) return true;
        }
        return false;
    }

    private bool WantsFrameLoop()
    {
        if (!IsMounted || !IsFullMotion) return false;
        return _grid.IsMoving
            || _legend.IsMoving
            || _status.IsAnimating
            || _pill.IsAnimating
            || AnyNumberRolling();
    }

    private void UpdateFrameLoop()
    {
        if (WantsFrameLoop())
        {
            if (_frameTimer is null && Root?.Clock is { } clock)
            {
                _lastClock = clock.Now;
                _hasClock = true;
                _frameTimer = clock.Schedule(s_frameInterval, _stepFrameAction);
            }
        }
        else
        {
            StopFrameLoop();
        }
    }

    private void StopFrameLoop()
    {
        _frameTimer?.Dispose();
        _frameTimer = null;
        _hasClock = false;
    }

    private void StepFrame()
    {
        _frameTimer = null;
        if (!IsMounted || Root?.Clock is not { } clock)
        {
            _hasClock = false;
            return;
        }

        double dt = _hasClock ? (clock.Now - _lastClock).TotalSeconds : s_frameInterval.TotalSeconds;
        _lastClock = clock.Now;
        if (dt <= 0.0001 || dt > 0.25)
        {
            dt = s_frameInterval.TotalSeconds;
        }

        StepAnimation(dt);

        if (WantsFrameLoop())
        {
            _frameTimer = clock.Schedule(s_frameInterval, _stepFrameAction);
        }
        else
        {
            _hasClock = false;
        }
    }

    private void StepAnimation(double dt)
    {
        bool gridMoving = _grid.IsMoving;
        bool legendMoving = _legend.IsMoving;
        bool statusMoving = _status.IsAnimating;
        bool pillMoving = _pill.IsAnimating;
        bool numbersMoving = AnyNumberRolling();

        if (gridMoving)
        {
            _grid.Advance(dt);
            InvalidateGridPaint();
        }
        if (legendMoving)
        {
            _legend.Advance(dt);
            InvalidateLegendPaint();
        }
        if (statusMoving)
        {
            _status.Advance(dt);
            InvalidateStatusPaint();
        }
        if (pillMoving)
        {
            _pill.Advance(dt);
            InvalidatePillPaint();
        }
        if (numbersMoving)
        {
            _numbersNow += dt;
            PushNumbers();
        }
    }

    private void SettleAnimations()
    {
        _grid.Settle();
        _legend.Settle();
        _status.Settle();
        _pill.Settle();
        _usedValue.Jump(_usedValue.Target);
        for (int p = 0; p < 7; p++)
        {
            _partValues[p].Jump(_partValues[p].Target);
        }
        PushNumbers();
        InvalidateAllSurfaces();
    }

    private void HandleThemeChanged(ArcThemeState _)
    {
        if (!IsMounted) return;
        _grid.SyncPalette(Tokens);
        HandleMotionChanged();
        InvalidateAllSurfaces();
    }

    private void HandleMotionChanged()
    {
        if (!IsFullMotion)
        {
            SettleAnimations();
            StopFrameLoop();
        }
        else
        {
            UpdateFrameLoop();
        }
    }

    private void InvalidateReadoutPaint() => (_readoutSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
    private void InvalidatePillPaint() => (_pillSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
    private void InvalidateGridPaint() => (_gridSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
    private void InvalidateLegendPaint() => (_legendSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
    private void InvalidateStatusPaint() => (_statusSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();

    private void InvalidateAllSurfaces()
    {
        InvalidateReadoutPaint();
        InvalidatePillPaint();
        InvalidateGridPaint();
        InvalidateLegendPaint();
        InvalidateStatusPaint();
    }

    // ------------------------------------------------------------------ Build (DOM constructed ONCE; 0 per-frame rebuilds!)

    protected override Node Build()
    {
        _buildCount++;
        _ = _labels is null ? ContextWindowLabels.ResolveCached(ArcLocalization.ResolveManager(this)) : null;
        EnsureDataInitialized();

        if (_containerWidthOverride is > 0)
        {
            double content = _containerWidthOverride.Value - ContextWindowTokens.OverrideInset;
            _stacked = content <= ContextWindowTokens.StackWidth + 0.01;
            _compactHeader = content <= ContextWindowTokens.HeaderStackWidth + 0.01;
            _grid.IsStacked = _stacked;
        }

        var labels = EffectiveLabels;
        if (IsMounted)
        {
            _legend.SetLabels(labels);
            UpdateLayoutTexts();
            if (_statusIsIdle) ShowIdleStatus(announce: false);
        }
        var layout = _layout!;
        bool idle = _phase == ContextWindowPhase.Idle;
        _renderedModelCount = _models.Count;

        // 1. Header: retained Readout surface + Model Pill with Dropdown menu
        var readoutSurface = new DrawingSurface(_paintReadout)
        {
            Ref = _readoutSurfaceRef,
            Measure = _measureReadout,
            Class = "block min-w-0 flex-1",
        };
        readoutSurface.Attributes["data-slot"] = "arc-context-window-readout";
        readoutSurface.Attributes["role"] = "text";

        var pillSurface = new DrawingSurface(_paintPill)
        {
            Ref = _pillSurfaceRef,
            Measure = _measurePill,
            Class = "block pointer-events-none",
        };

        var pillBtn = new UIButton
        {
            Ref = _pillBtnRef,
            Class = "inline-flex h-8 shrink-0 items-center rounded-[13px] border border-border bg-surface px-3 text-sm text-foreground hover:bg-surface-muted hover:border-border-strong transition-colors cursor-pointer",
            Style = idle ? null : "opacity:0.55;pointer-events:none;",
            OnClick = _ => ToggleMenu(keyboard: false),
            OnKeyDown = OnPillKeyDown,
            Children = [pillSurface],
        };
        pillBtn.Attributes["type"] = "button";
        pillBtn.Attributes["data-slot"] = "arc-context-window-pill";
        pillBtn.Attributes["aria-haspopup"] = "menu";
        pillBtn.Attributes["aria-expanded"] = _menuOpen ? "true" : "false";
        pillBtn.Attributes["aria-label"] = _model is null
            ? string.Empty
            : labels.ModelPill(_model.Name, ContextWindowFormat.Tokens(_model.WindowTokens));
        if (!idle) pillBtn.Attributes["disabled"] = "";

        // Dropdown menu options (kept in DOM with display:none/flex toggle so opening/selecting causes 0 DOM rebuilds)
        _menuOptionRefs.Clear();
        var menuChildren = new NodeList(_models.Count);
        for (int i = 0; i < _models.Count; i++)
        {
            int idx = i;
            var mdl = _models[i];
            bool selected = ReferenceEquals(mdl, _model);
            var optRef = new Ref<Element>();
            _menuOptionRefs.Add(optRef);
            string winText = ContextWindowFormat.Tokens(mdl.WindowTokens);

            var rowChildren = new NodeList(4);
            if (mdl.Mark is { } markSvg)
            {
                var markNode = new AwAUI.UI.Svg(markSvg)
                {
                    Class = "size-4 shrink-0 pointer-events-none",
                    Style = mdl.MarkColor.HasValue ? "color:" + ArcSpecialAiParts.CssColor(mdl.MarkColor.Value) + ";" : null,
                };
                markNode.Attributes["aria-hidden"] = "true";
                rowChildren.Add(markNode);
            }
            else
            {
                rowChildren.Add(new Span { Class = "size-4 shrink-0" });
            }
            rowChildren.Add(new UIText(mdl.Name) { Class = "flex-1 min-w-0 truncate text-left text-sm font-medium text-foreground" });
            rowChildren.Add(new UIText(winText) { Class = "text-sm text-muted tabular-nums" });
            rowChildren.Add(ArcSpecialAiParts.Glyph(ArcIcons.Check, ArcSpecialAiParts.Cn("size-4 shrink-0 text-accent", selected ? "opacity-100" : "opacity-0")));

            var optBtn = new UIButton
            {
                Ref = optRef,
                Key = "cw-mdl-" + mdl.Id + "-" + idx.ToString(CultureInfo.InvariantCulture),
                Class = "flex w-full min-h-[38px] items-center gap-2.5 rounded-control px-2.5 text-sm text-foreground hover:bg-surface-muted transition-colors cursor-pointer",
                OnClick = _ => SelectModelIndex(idx, returnFocus: false),
                OnKeyDown = e => OnMenuOptionKeyDown(e, idx),
                Children = rowChildren,
            };
            optBtn.Attributes["type"] = "button";
            optBtn.Attributes["role"] = "menuitemradio";
            optBtn.Attributes["aria-checked"] = selected ? "true" : "false";
            optBtn.Attributes["aria-label"] = labels.ModelOption(mdl.Name, winText);
            optBtn.Attributes["data-slot"] = "arc-context-window-model";
            optBtn.Attributes["data-model-id"] = mdl.Id;
            menuChildren.Add(optBtn);
        }

        var menuPanel = new Div
        {
            Ref = _menuRef,
            Class = "absolute right-0 top-[38px] z-30 min-w-[220px] max-w-[260px] flex-col gap-0.5 rounded-surface border border-border bg-surface p-1.5 shadow-elevated",
            Style = _menuOpen ? "display:flex;" : "display:none;",
            Children = menuChildren,
        };
        menuPanel.Attributes["role"] = "menu";
        menuPanel.Attributes["aria-label"] = labels.ModelMenu;
        menuPanel.Attributes["data-slot"] = "arc-context-window-menu";

        var pillWrap = new Div
        {
            Ref = _pillWrapRef,
            Class = "relative shrink-0",
            Style = _model is not null ? "display:flex;" : "display:none;",
            Children = [pillBtn, menuPanel],
        };

        var header = new Div
        {
            Ref = _headerRef,
            Class = "relative flex items-start justify-between gap-4",
            Style = _compactHeader ? "flex-direction:column;" : "flex-direction:row;",
            Children =
            [
                // The grid can initially have zero width beside the legend on phones.
                // Observe the full row independently of its children and any preview scale.
                new DrawingSurface
                {
                    Class = "absolute inset-x-0 top-0 h-px pointer-events-none",
                    OnContentBoxChanged = (box, _) =>
                    {
                        if (_containerWidthOverride is not > 0) UpdateBreakpoints(box.Width);
                    },
                },
                readoutSurface, pillWrap,
            ],
        };

        // 2. Body: retained 200-cell Grid (+ budget bar + captions + floating tooltip) beside 7-row Legend
        var gridSurface = new DrawingSurface(_paintGrid)
        {
            Ref = _gridSurfaceRef,
            Measure = _measureGrid,
            Role = Role.Image,
            TabIndex = -1,
            ClipToBounds = false,
            Class = "block min-w-0 flex-1 cursor-pointer outline-none",
            OnPointerMove = OnGridPointerMove,
            OnPointerLeave = OnGridPointerLeave,
            OnClick = OnGridClick,
        };
        gridSurface.Attributes["data-slot"] = "arc-context-window-grid";

        var legendSurface = new DrawingSurface(_paintLegend)
        {
            Ref = _legendSurfaceRef,
            Measure = _measureLegend,
            TabIndex = -1,
            ClipToBounds = false,
            Class = "block shrink-0 cursor-pointer outline-none",
            Style = _stacked ? "width:100%;" : "width:260px;",
            OnPointerMove = OnLegendPointerMove,
            OnPointerLeave = OnLegendPointerLeave,
            OnClick = OnLegendClick,
        };
        legendSurface.Attributes["data-slot"] = "arc-context-window-legend";
        legendSurface.Attributes["role"] = "list";
        legendSurface.Attributes["aria-label"] = labels.Legend;

        var body = new Div
        {
            Ref = _bodyRef,
            Class = "flex items-start",
            Style = _stacked ? "flex-direction:column;gap:18px;" : "flex-direction:row;gap:24px;",
            Children = [gridSurface, legendSurface],
        };

        // 3. Footer: Send message (Primary), Attach file (Secondary), optional Trim/Clear, Compact now (right-aligned Ghost) + Status line
        var sendBtn = new UIButton
        {
            Ref = _sendBtnRef,
            Class = "inline-flex h-8 items-center gap-2 rounded-[13px] border border-transparent bg-accent px-3 text-[13px] font-medium text-accent-foreground hover:bg-accent-strong transition-colors cursor-pointer",
            Style = _turns.Count > 0 ? "display:inline-flex;" : "display:none;",
            OnClick = _ => Send(),
            Children =
            [
                ArcSpecialAiParts.Glyph(ArcIcons.Send),
                new UIText(labels.Send),
            ],
        };
        sendBtn.Attributes["type"] = "button";
        sendBtn.Attributes["data-slot"] = "arc-context-window-add-turn";
        sendBtn.Attributes["aria-label"] = labels.Send;

        var attachBtn = new UIButton
        {
            Ref = _attachBtnRef,
            Class = "inline-flex h-8 items-center gap-2 rounded-[13px] border border-border bg-surface px-3 text-[13px] font-medium text-foreground hover:bg-surface-muted transition-colors cursor-pointer",
            Style = _files.Count > 0 ? "display:inline-flex;" : "display:none;",
            OnClick = _ => Attach(),
            Children =
            [
                ArcSpecialAiParts.Glyph(ContextWindowIcons.FilePlusCorner),
                new UIText(labels.Attach),
            ],
        };
        attachBtn.Attributes["type"] = "button";
        attachBtn.Attributes["data-slot"] = "arc-context-window-add-file";
        attachBtn.Attributes["aria-label"] = labels.Attach;

        var trimBtn = new UIButton
        {
            Ref = _trimBtnRef,
            Class = "inline-flex h-8 items-center gap-1.5 rounded-[13px] border border-border-subtle bg-transparent px-2.5 text-xs font-medium text-secondary hover:bg-surface-muted hover:text-foreground transition-colors cursor-pointer",
            Style = _showTrimAction ? "display:inline-flex;" : "display:none;",
            OnClick = _ => TrimOldest(),
            Children = [new UIText(labels.Trim)],
        };
        trimBtn.Attributes["type"] = "button";
        trimBtn.Attributes["data-slot"] = "arc-context-window-trim";
        trimBtn.Attributes["aria-label"] = labels.Trim;

        var clearBtn = new UIButton
        {
            Ref = _clearBtnRef,
            Class = "inline-flex h-8 items-center gap-1.5 rounded-[13px] border border-border-subtle bg-transparent px-2.5 text-xs font-medium text-secondary hover:bg-surface-muted hover:text-foreground transition-colors cursor-pointer",
            Style = _showClearAction ? "display:inline-flex;" : "display:none;",
            OnClick = _ => Clear(),
            Children =
            [
                ArcSpecialAiParts.Glyph(ArcIcons.RotateCcw, "size-3.5 shrink-0 pointer-events-none"),
                new UIText(labels.Clear),
            ],
        };
        clearBtn.Attributes["type"] = "button";
        clearBtn.Attributes["data-slot"] = "arc-context-window-clear";
        clearBtn.Attributes["aria-label"] = labels.Clear;

        var compactIcon = ArcSpecialAiParts.Glyph(ArcIcons.Shrink);
        compactIcon.Ref = Rt.CompactIconRef;
        var compactBtn = new UIButton
        {
            Ref = _compactBtnRef,
            Class = "ml-auto inline-flex h-8 items-center gap-2 rounded-[13px] border border-transparent bg-transparent px-3 text-[13px] font-medium text-secondary hover:bg-surface-muted transition-colors cursor-pointer",
            Style = CanCompact ? "opacity:1;" : "opacity:0.45;pointer-events:none;",
            OnClick = _ => Compact(),
            Children =
            [
                compactIcon,
                new UIText(labels.Compact),
            ],
        };
        compactBtn.Attributes["type"] = "button";
        compactBtn.Attributes["data-slot"] = "arc-context-window-compact";
        compactBtn.Attributes["aria-label"] = labels.Compact;
        if (!CanCompact) compactBtn.Attributes["disabled"] = "";

        var actionsRow = new Div
        {
            Class = "flex flex-wrap items-center gap-1.5",
            Children = [sendBtn, attachBtn, trimBtn, clearBtn, compactBtn],
        };

        var statusSurface = new DrawingSurface(_paintStatus)
        {
            Ref = _statusSurfaceRef,
            Measure = _measureStatus,
            Class = "block w-full",
        };
        statusSurface.Attributes["data-slot"] = "arc-context-window-status";
        statusSurface.Attributes["aria-label"] = _statusText;

        var footer = new Div
        {
            Ref = _footerRef,
            Class = "flex flex-col gap-[11px] border-t border-border-subtle pt-[18px]",
            Children = [actionsRow, statusSurface],
        };

        // Hidden live announcer + focus holder (1:1 TKCode.Arc accessibility)
        var announcer = new Div
        {
            Ref = _announcerRef,
            Class = "sr-only",
            Style = "position:absolute;width:1px;height:1px;overflow:hidden;pointer-events:none;",
        };
        announcer.Attributes["aria-live"] = "polite";
        announcer.Attributes["data-slot"] = "arc-context-window-announcer";

        var focusHolder = new Div
        {
            Ref = _focusHolderRef,
            TabIndex = -1,
            Style = "position:absolute;width:0;height:0;overflow:hidden;outline:none;",
        };
        focusHolder.Attributes["aria-label"] = _statusText;
        focusHolder.Attributes["data-slot"] = "arc-context-window-focus-holder";

        string? widthStyle = _containerWidthOverride is > 0
            ? FormattableString.Invariant($"width:{_containerWidthOverride.Value:0.##}px;max-width:{_containerWidthOverride.Value:0.##}px;")
            : "max-width:744px;";

        var card = new Div
        {
            Ref = _rootRef,
            TabIndex = -1,
            Style = widthStyle,
            OnKeyDown = OnCardKeyDown,
            Children = [header, body, footer, announcer, focusHolder],
        };
        card.Attributes["role"] = "region";
        card.Attributes["aria-label"] = labels.Region;
        card.Attributes["data-phase"] = idle ? "idle" : "summarizing";
        card.Attributes["data-warning"] = layout.IsWarning ? "true" : "false";
        card.Attributes["data-over"] = layout.IsOver ? "true" : "false";
        card.Attributes["data-stacked"] = _stacked ? "true" : "false";
        card.Attributes["data-compact-header"] = _compactHeader ? "true" : "false";

        return ArcSpecialAiParts.Style(
            card,
            "arc-context-window",
            "relative flex w-full flex-col gap-5 rounded-[24px] border border-border bg-surface p-5 text-foreground",
            Class,
            Rest);
    }
}
