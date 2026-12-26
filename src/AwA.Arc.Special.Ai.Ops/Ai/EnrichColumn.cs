using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIInput = AwAUI.UI.Input;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// 1:1 fidelity rebuild of official <c>TKCode.Arc.EnrichColumn</c> engineered for extreme performance
/// (0 per-frame DOM rebuilds, 0 idle timers when settled/unmounted, NativeAOT-safe):
/// <list type="bullet">
///   <item>Table card with an AI enrichment column: top bar (title, row count + sample note, Reset, Retry failed, Run/Stop/Re-run), header row (row header + AI column sparkle, name, prompt, edit control), critically damped fold-down column editor, 2 px progress hairline, rows with 16 px logo/monogram + 16 px multi-glyph status icon + crossfading/shimmering cell + source citation link + per-row Run/Retry control, and footer with model attribution + rolling tabular completion counter.</item>
///   <item>Concurrent worker queue (<see cref="Concurrency"/> workers staggered 140 ms apart) backed by <see cref="UIClock"/> for deterministic execution, supporting both backward-compatible synchronous <see cref="Enrich"/> and async <see cref="EnrichAsync"/> delegates plus built-in <see cref="Simulation"/> playback.</item>
///   <item>Retained <see cref="DrawingSurface"/> rendering + imperative <c>SetStyleOverride</c>/<c>SetAttributeOverride</c> so <see cref="BuildCount"/> stays strictly constant across 150+ enrichment run frames, with Light/Dark OKLCH palette and Full/Reduced/Off motion compliance.</item>
/// </list>
/// </summary>
public sealed partial class EnrichColumn : Component
{
    private static readonly TimeSpan s_frameInterval = TimeSpan.FromMilliseconds(16);

    private sealed class RowController
    {
        public required EnrichColumnRow Row { get; set; }
        public required EnrichColumnLogoEngine LogoEngine { get; init; }
        public required EnrichColumnStatusGlyphEngine StatusEngine { get; init; }
        public required EnrichColumnCellEngine CellEngine { get; init; }
        public required EnrichColumnSourceButtonEngine SourceEngine { get; init; }
        public required Ref<Element> RowRef { get; init; }
        public required Ref<Element> LogoSurfaceRef { get; init; }
        public required Ref<Element> StatusSurfaceRef { get; init; }
        public required Ref<Element> CellSurfaceRef { get; init; }
        public required Ref<Element> SourceBtnRef { get; init; }
        public required Ref<Element> SourceSurfaceRef { get; init; }
        public required Ref<Element> ActionBtnRef { get; init; }
        public required Ref<Element> ActionSurfaceRef { get; init; }
        public EnrichColumnCell Cell { get; set; } = EnrichColumnCell.Idle;
    }

    private sealed class RuntimeState
    {
        public readonly Ref<Element> RootRef = new();
        public readonly Ref<Element> RunBtnRef = new();
        public readonly Ref<Element> RunSurfaceRef = new();
        public readonly Ref<Element> ResetBtnRef = new();
        public readonly Ref<Element> RetryFailedBtnRef = new();
        public readonly Ref<Element> HeaderTextSurfaceRef = new();
        public readonly Ref<Element> EditBtnRef = new();
        public readonly Ref<Element> EditorRef = new();
        public readonly Ref<Element> ProgressSurfaceRef = new();
        public readonly Ref<Element> CounterSurfaceRef = new();
        public readonly Ref<Element> AnnouncerRef = new();

        public readonly EnrichColumnIconCache IconCache = new();
        public readonly EnrichColumnProgressEngine ProgressEngine = new();
        public readonly EnrichColumnCounterEngine CounterEngine = new();
        public readonly EnrichColumnRunButtonEngine RunBtnEngine = new();
        public readonly EnrichColumnHeaderTextEngine HeaderTextEngine = new();

        public readonly List<RowController> RowControllers = [];
        public readonly Dictionary<string, RowController> ById = new(StringComparer.Ordinal);
        public readonly List<string> AnnouncementHistory = [];
        public readonly State<int> StructuralRevision = new(0);

        public EnrichColumnUIClock UiClock = null!;
        public EnrichColumnRunner Runner = null!;
        public Action StepFrameAction = null!;
        public Action<ArcThemeState> OnThemeChanged = null!;
    }

    private RuntimeState? _rt;
    private RuntimeState Rt => _rt ??= CreateRuntime();

    private RuntimeState CreateRuntime()
    {
        var rt = new RuntimeState();
        rt.StepFrameAction = StepFrame;
        rt.OnThemeChanged = OnThemeChanged;
        rt.UiClock = new EnrichColumnUIClock(() => Root?.Clock);
        rt.Runner = new EnrichColumnRunner(
            () => _activeRows,
            () => EffectiveColumn,
            RunCellAsync,
            () => EffectiveLabels.UnknownError,
            rt.UiClock)
        {
            Concurrency = _concurrency,
        };
        if (_initialCells is not null)
        {
            rt.Runner.Seed(_initialCells);
        }
        rt.Runner.CellChanged += OnRunnerCellChanged;
        rt.Runner.Started += OnRunnerStarted;
        rt.Runner.Settled += OnRunnerSettled;
        return rt;
    }

    private Ref<Element> _rootRef => Rt.RootRef;
    private Ref<Element> _runBtnRef => Rt.RunBtnRef;
    private Ref<Element> _runSurfaceRef => Rt.RunSurfaceRef;
    private Ref<Element> _resetBtnRef => Rt.ResetBtnRef;
    private Ref<Element> _retryFailedBtnRef => Rt.RetryFailedBtnRef;
    private Ref<Element> _headerTextSurfaceRef => Rt.HeaderTextSurfaceRef;
    private Ref<Element> _editBtnRef => Rt.EditBtnRef;
    private Ref<Element> _editorRef => Rt.EditorRef;
    private Ref<Element> _progressSurfaceRef => Rt.ProgressSurfaceRef;
    private Ref<Element> _counterSurfaceRef => Rt.CounterSurfaceRef;
    private Ref<Element> _announcerRef => Rt.AnnouncerRef;

    private EnrichColumnIconCache _iconCache => Rt.IconCache;
    private EnrichColumnProgressEngine _progressEngine => Rt.ProgressEngine;
    private EnrichColumnCounterEngine _counterEngine => Rt.CounterEngine;
    private EnrichColumnRunButtonEngine _runBtnEngine => Rt.RunBtnEngine;
    private EnrichColumnHeaderTextEngine _headerTextEngine => Rt.HeaderTextEngine;

    private List<RowController> _rowControllers => Rt.RowControllers;
    private Dictionary<string, RowController> _byId => Rt.ById;
    private List<string> _announcementHistory => Rt.AnnouncementHistory;
    private EnrichColumnUIClock _uiClock => Rt.UiClock;
    private EnrichColumnRunner _runner => Rt.Runner;

    // ---- Explicit-set backing fields for 100% backward compat + Simulation fallback ----
    private string _title = "Prospects";
    private bool _titleExplicit;
    private string _columnName = "Pricing model";
    private bool _columnNameExplicit;
    private string _prompt = "Find starting price and whether a free tier exists";
    private bool _promptExplicit;
    private string _modelName = "Claude Sonnet 4";
    private bool _modelNameExplicit;
    private EnrichColumnDefinition? _column;
    private EnrichColumnDefinition? _editedColumn;
    private EnrichColumnSimulation? _simulation;
    private bool _simulationExplicit;
    private EnrichColumnSimulation? _cachedDefaultSim;
    private IReadOnlyDictionary<string, EnrichColumnCell>? _initialCells;
    private int _concurrency = 2;
    private EnrichColumnLabels? _customLabels;
    // ---- Runtime state (no per-frame State<T>!) ----
    private State<int> _structuralRevision => Rt.StructuralRevision;
    private IReadOnlyList<EnrichColumnRow> _activeRows = [];
    private bool _isEditing;
    private string _nameDraft = string.Empty;
    private string _promptDraft = string.Empty;
    private bool _didAutoRun;
    private bool _simulatedRun;
    private EnrichColumnDensity _density = EnrichColumnDensity.Regular;

    // Editor height spring animation
    private double _editorProgress;
    private double _editorFrom;
    private double _editorTarget;
    private double _editorElapsed = EnrichColumnTokens.EditorSpringSeconds;
    private bool _editorAnimating;

    // Unified UIClock animation loop
    private Action _stepFrameAction => Rt.StepFrameAction;
    private Action<ArcThemeState> _onThemeChanged => Rt.OnThemeChanged;
    private IDisposable? _animLoop;
    private TimeSpan _lastFrameTime;
    private bool _hasLastFrameTime;
    private bool _themeSubscribed;

    public EnrichColumn()
    {
    }

    protected override bool PropsEqual(Component other)
    {
        if (other is not EnrichColumn o) return false;
        return _titleExplicit == o._titleExplicit
            && string.Equals(_title, o._title, StringComparison.Ordinal)
            && _columnNameExplicit == o._columnNameExplicit
            && string.Equals(_columnName, o._columnName, StringComparison.Ordinal)
            && _promptExplicit == o._promptExplicit
            && string.Equals(_prompt, o._prompt, StringComparison.Ordinal)
            && _modelNameExplicit == o._modelNameExplicit
            && string.Equals(_modelName, o._modelName, StringComparison.Ordinal)
            && ReferenceEquals(Rows, o.Rows)
            && Equals(Enrich, o.Enrich)
            && Equals(EnrichAsync, o.EnrichAsync)
            && Equals(_column, o._column)
            && ReferenceEquals(_initialCells, o._initialCells)
            && _concurrency == o._concurrency
            && Equals(Model, o.Model)
            && string.Equals(Note, o.Note, StringComparison.Ordinal)
            && _simulationExplicit == o._simulationExplicit
            && (!_simulationExplicit || EnrichColumnSimulation.ContentEquals(_simulation, o._simulation))
            && ReferenceEquals(_customLabels, o._customLabels)
            && IsEditable == o.IsEditable
            && AutoRun == o.AutoRun
            && MotionLevelOverride == o.MotionLevelOverride
            && DensityOverride == o.DensityOverride
            && Equals(OnCellChanged, o.OnCellChanged)
            && Equals(OnCellStateChanged, o.OnCellStateChanged)
            && Equals(OnRunCompleted, o.OnRunCompleted)
            && Equals(OnRunSettled, o.OnRunSettled)
            && Equals(OnPromptChanged, o.OnPromptChanged)
            && Equals(OnColumnChanged, o.OnColumnChanged)
            && Equals(OnSourceRequested, o.OnSourceRequested)
            && Equals(OnReady, o.OnReady)
            && string.Equals(Class, o.Class, StringComparison.Ordinal)
            && EqualityComparer<AttributeDictionary?>.Default.Equals(Rest, o.Rest);
    }

    protected override void AdoptProps(Component other)
    {
        var o = (EnrichColumn)other;
        _title = o._title;
        _titleExplicit = o._titleExplicit;
        _columnName = o._columnName;
        _columnNameExplicit = o._columnNameExplicit;
        _prompt = o._prompt;
        _promptExplicit = o._promptExplicit;
        _modelName = o._modelName;
        _modelNameExplicit = o._modelNameExplicit;
        Rows = o.Rows;
        Enrich = o.Enrich;
        EnrichAsync = o.EnrichAsync;
        _column = o._column;
        InitialCells = o._initialCells;
        Concurrency = o._concurrency;
        Model = o.Model;
        Note = o.Note;
        _simulation = o._simulation;
        _simulationExplicit = o._simulationExplicit;
        if (!ReferenceEquals(_customLabels, o._customLabels))
        {
            Labels = o._customLabels;
        }
        IsEditable = o.IsEditable;
        AutoRun = o.AutoRun;
        MotionLevelOverride = o.MotionLevelOverride;
        DensityOverride = o.DensityOverride;
        OnCellChanged = o.OnCellChanged;
        OnCellStateChanged = o.OnCellStateChanged;
        OnRunCompleted = o.OnRunCompleted;
        OnRunSettled = o.OnRunSettled;
        OnPromptChanged = o.OnPromptChanged;
        OnColumnChanged = o.OnColumnChanged;
        OnSourceRequested = o.OnSourceRequested;
        OnReady = o.OnReady;
        Class = o.Class;
        Rest = o.Rest;
    }

    // ---- Public API (100% backward compatible + 1:1 TKCode.Arc parity) ----

    /// <summary>Table title in the top bar.</summary>
    public string Title
    {
        get => _title;
        set { _title = value; _titleExplicit = true; }
    }

    /// <summary>AI column heading.</summary>
    public string ColumnName
    {
        get => _columnName;
        set { _columnName = value; _columnNameExplicit = true; }
    }

    /// <summary>Prompt run for each row.</summary>
    public string Prompt
    {
        get => _prompt;
        set { _prompt = value; _promptExplicit = true; }
    }

    /// <summary>Model name shown in the footer.</summary>
    public string ModelName
    {
        get => _modelName;
        set { _modelName = value; _modelNameExplicit = true; }
    }

    /// <summary>Rows to display and enrich. When null, plays <see cref="Simulation"/> (or default simulation).</summary>
    public IReadOnlyList<EnrichColumnRow>? Rows { get; set; }

    /// <summary>Optional custom synchronous resolver for each row (row, prompt, attempt).</summary>
    public Func<EnrichColumnRow, string, int, EnrichColumnResult>? Enrich { get; set; }

    /// <summary>Optional custom asynchronous resolver matching official <c>TKCode.Arc.EnrichColumn.Enrich</c>.</summary>
    public Func<EnrichColumnRow, EnrichColumnContext, Task<EnrichColumnResult>>? EnrichAsync { get; set; }

    /// <summary>The AI column's name and prompt (takes precedence over <see cref="ColumnName"/>/<see cref="Prompt"/> when set).</summary>
    public EnrichColumnDefinition? Column
    {
        get => _column;
        set => _column = value;
    }

    /// <summary>Pre-populated cell values keyed by row ID.</summary>
    public IReadOnlyDictionary<string, EnrichColumnCell>? InitialCells
    {
        get => _initialCells;
        set
        {
            _initialCells = value;
            if (value is not null && _rt is not null)
            {
                _rt.Runner.Seed(value);
            }
        }
    }

    /// <summary>How many cells run concurrently (minimum 1; default 2, staggered 140 ms apart).</summary>
    public int Concurrency
    {
        get => _concurrency;
        set
        {
            _concurrency = Math.Max(1, value);
            if (_rt is not null)
            {
                _rt.Runner.Concurrency = _concurrency;
            }
        }
    }

    /// <summary>Footer model attribution (name, detail, mark).</summary>
    public EnrichColumnModel? Model { get; set; }

    /// <summary>Short note shown after the row count in the top bar (defaults to "sample data" while simulated).</summary>
    public string? Note { get; set; }

    /// <summary>Built-in simulation played when <see cref="Rows"/> is null. Set explicitly to null for an empty frame.</summary>
    public EnrichColumnSimulation? Simulation
    {
        get => _simulation;
        set { _simulation = value; _simulationExplicit = true; }
    }

    /// <summary>Localized labels and formatters.</summary>
    [System.Diagnostics.CodeAnalysis.AllowNull]
    public EnrichColumnLabels Labels
    {
        get => _customLabels ?? EnrichColumnLabels.FromLocalization(ArcLocalization.ResolveManager(this));
        set
        {
            if (ReferenceEquals(_customLabels, value)) return;
            _customLabels = value;
            if (IsMounted)
            {
                _ = _customLabels is null ? EnrichColumnLabels.FromLocalization(ArcLocalization.ResolveManager(this)) : null;
                SyncAllRowsImperative(instant: false);
                SyncChromeImperative();
                InvalidateAllSurfaces();
            }
        }
    }

    /// <summary>Whether the user can edit the AI column name &amp; prompt inline.</summary>
    public bool IsEditable { get; set; } = true;

    /// <summary>Automatically runs the enrichment pass on mount when no cells are pre-populated.</summary>
    public bool AutoRun { get; set; } = true;

    /// <summary>Optional motion level override for this instance; null inherits <see cref="ArcThemeState.MotionLevel"/>.</summary>
    public ArcMotionLevel? MotionLevelOverride { get; set; }

    /// <summary>Optional responsive density override (for demos/tests); null auto-detects from width.</summary>
    public EnrichColumnDensity? DensityOverride { get; set; }

    /// <summary>Backward-compatible callback invoked whenever a cell transitions state.</summary>
    public Action<EnrichColumnRow, EnrichColumnCellStatus, string?>? OnCellChanged { get; set; }

    /// <summary>TKCode.Arc parity callback with full immutable <see cref="EnrichColumnCell"/>.</summary>
    public Action<EnrichColumnRow, EnrichColumnCell>? OnCellStateChanged { get; set; }

    /// <summary>Backward-compatible callback invoked when a run finishes (doneCount, failedCount).</summary>
    public Action<int, int>? OnRunCompleted { get; set; }

    /// <summary>TKCode.Arc parity callback invoked when a run finishes or stops (cellsSnapshot, wasStopped).</summary>
    public Action<IReadOnlyDictionary<string, EnrichColumnCell>, bool>? OnRunSettled { get; set; }

    /// <summary>Backward-compatible callback invoked when the prompt is edited and saved.</summary>
    public Action<string>? OnPromptChanged { get; set; }

    /// <summary>TKCode.Arc parity callback invoked when the column name/prompt is edited and saved.</summary>
    public Action<EnrichColumnDefinition>? OnColumnChanged { get; set; }

    /// <summary>TKCode.Arc parity callback invoked when a source citation link is clicked.</summary>
    public Action<EnrichColumnRow, EnrichColumnSource>? OnSourceRequested { get; set; }

    /// <summary>Optional callback invoked on mount with the component instance (for programmatic control/tests).</summary>
    public Action<EnrichColumn>? OnReady { get; set; }

    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    // ---- Public state & imperative API ----

    /// <summary>Whether any cell is currently queued or running.</summary>
    public bool IsRunning => _runner.IsRunning;

    /// <summary>Whether the inline column editor is open.</summary>
    public bool IsEditing => _isEditing;

    /// <summary>Snapshot of every row's cell keyed by row ID.</summary>
    public IReadOnlyDictionary<string, EnrichColumnCell> Cells => _runner.Snapshot();

    /// <summary>Returns the current cell for a row ID (Idle if not yet run).</summary>
    public EnrichColumnCell GetCell(string rowId) => _runner.Get(rowId);

    /// <summary>Runs every row from the top (cancelling any in-flight run).</summary>
    public void Run()
    {
        if (!CanRun || _activeRows.Count == 0) return;
        _runner.Concurrency = _concurrency;
        _runner.RunAll();
        SyncChromeImperative();
        EnsureAnimLoop();
    }

    /// <summary>Stops the active run and restores queued/running cells to their prior state.</summary>
    public void Stop()
    {
        _runner.Stop();
        SyncChromeImperative();
        SyncAllRowsImperative(instant: false);
    }

    /// <summary>Resets all cells back to Idle and cancels any active run.</summary>
    public void Reset()
    {
        _runner.Reset();
        if (_initialCells is not null)
        {
            _runner.Seed(_initialCells);
        }
        SyncAllRowsImperative(instant: EffectiveMotionLevel == ArcMotionLevel.Off);
        SyncChromeImperative();
        EnsureAnimLoop();
    }

    /// <summary>Retries all currently Failed rows.</summary>
    public void RetryFailed()
    {
        if (!CanRun) return;
        _runner.Concurrency = _concurrency;
        _runner.RetryFailed();
        SyncChromeImperative();
        EnsureAnimLoop();
    }

    /// <summary>Runs or retries a single row by ID.</summary>
    public void RunRow(string rowId)
    {
        if (!CanRun) return;
        _runner.Concurrency = _concurrency;
        _runner.RunRow(rowId);
        SyncChromeImperative();
        EnsureAnimLoop();
    }

    /// <summary>Opens the inline column editor.</summary>
    public void BeginEdit()
    {
        if (_isEditing || !IsEditable) return;
        var col = EffectiveColumn;
        _nameDraft = col.Name;
        _promptDraft = col.Prompt;
        _isEditing = true;
        AnimateEditor(expand: true);
        SyncChromeImperative();
    }

    /// <summary>Closes the inline column editor without saving.</summary>
    public void CancelEdit()
    {
        if (!_isEditing) return;
        _isEditing = false;
        AnimateEditor(expand: false);
        SyncChromeImperative();
    }

    /// <summary>Saves the edited column name/prompt, notifies callbacks, and re-runs every row.</summary>
    public void SaveEdit(string? overrideName = null, string? overridePrompt = null)
    {
        if (!_isEditing && overrideName is null && overridePrompt is null) return;
        var old = EffectiveColumn;
        string rawName = (overrideName ?? _nameDraft).Trim();
        string rawPrompt = (overridePrompt ?? _promptDraft).Trim();
        var next = new EnrichColumnDefinition(
            string.IsNullOrEmpty(rawName) ? old.Name : rawName,
            string.IsNullOrEmpty(rawPrompt) ? old.Prompt : rawPrompt);

        _editedColumn = next;
        _isEditing = false;
        AnimateEditor(expand: false);

        OnPromptChanged?.Invoke(next.Prompt);
        OnColumnChanged?.Invoke(next);

        SyncChromeImperative();
        if (CanRun)
        {
            Run();
        }
    }

    // ---- Internal diagnostics & inspection hooks (for fidelity & perf tests) ----

    internal int BuildCount { get; private set; }
    internal bool HasActiveAnimationLoop => _animLoop is not null;
    internal bool HasActiveTimers => _uiClock.ActiveDelayCount > 0;
    internal EnrichColumnDensity EffectiveDensity => DensityOverride ?? _density;
    internal EnrichColumnLabels EffectiveLabels =>
        _customLabels ?? EnrichColumnLabels.ResolveCached(ArcLocalization.ResolveManager(this));
    internal ArcMotionLevel EffectiveMotionLevel => MotionLevelOverride ?? ArcThemeManager.Current.MotionLevel;
    internal IReadOnlyList<string> AnnouncementHistory => _announcementHistory;
    internal double ProgressDoneRatio => _progressEngine.DoneRatio;
    internal double ProgressFailedRatio => _progressEngine.FailedRatio;
    internal int DoneCount => Counts().Done;
    internal int FailedCount => Counts().Failed;
    internal int TotalCount => _activeRows.Count;
    internal string DisplayedTitle => _titleExplicit ? _title : (ShowsSimulation ? EffectiveSimulation!.Title : null) ?? _title;
    internal EnrichColumnDefinition EffectiveColumn =>
        _editedColumn
        ?? _column
        ?? (_columnNameExplicit || _promptExplicit
            ? new EnrichColumnDefinition(_columnName, _prompt)
            : (ShowsSimulation && EffectiveSimulation!.Column is not null
                ? EffectiveSimulation.Column
                : new EnrichColumnDefinition(_columnName, _prompt)));
    internal EnrichColumnModel? EffectiveModel =>
        Model
        ?? (_modelNameExplicit
            ? new EnrichColumnModel(_modelName)
            : (ShowsSimulation ? EffectiveSimulation!.Model : new EnrichColumnModel(_modelName)));
    internal bool ShowsSimulation => Rows is null && EffectiveSimulation is not null;
    internal bool IsSimulated => Enrich is null && EnrichAsync is null && ShowsSimulation;
    internal bool CanRun => Enrich is not null || EnrichAsync is not null || ShowsSimulation;

    internal EnrichColumnStatusGlyphEngine? GetStatusEngine(string rowId) =>
        _byId.TryGetValue(rowId, out var ctrl) ? ctrl.StatusEngine : null;

    internal EnrichColumnCellEngine? GetCellEngine(string rowId) =>
        _byId.TryGetValue(rowId, out var ctrl) ? ctrl.CellEngine : null;

    private EnrichColumnSimulation? EffectiveSimulation
    {
        get
        {
            if (_simulationExplicit) return _simulation;
            return _cachedDefaultSim ??= EnrichColumnSimulation.CreateDefault();
        }
    }

    // ---- Lifecycle ----

    protected override void OnMount()
    {
        if (!_themeSubscribed)
        {
            ArcThemeManager.Changed += _onThemeChanged;
            _themeSubscribed = true;
        }

        _runner.Concurrency = _concurrency;
        if (_initialCells is not null)
        {
            _runner.Seed(_initialCells);
        }

        SyncAllRowsImperative(instant: true);
        SyncChromeImperative();
        ApplyEditorStyleImperative();
        OnReady?.Invoke(this);

        if (AutoRun && !_didAutoRun && CanRun && _activeRows.Count > 0 && !HasAnySeededValue())
        {
            _didAutoRun = true;
            Run();
        }
    }

    protected override void OnUnmount()
    {
        if (_themeSubscribed)
        {
            ArcThemeManager.Changed -= _onThemeChanged;
            _themeSubscribed = false;
        }
        _runner.Stop();
        StopAnimLoop();
        _iconCache.Clear();
    }

    private bool HasAnySeededValue()
    {
        for (int i = 0; i < _activeRows.Count; i++)
        {
            if (_runner.Get(_activeRows[i].Id).HasValue) return true;
        }
        return false;
    }

    private void OnThemeChanged(ArcThemeState _)
    {
        if (!IsMounted) return;
        _iconCache.Clear();
        SyncChromeImperative();
        InvalidateAllSurfaces();
    }

    // ---- Runner Integration ----

    private Task<EnrichColumnResult> RunCellAsync(EnrichColumnRow row, EnrichColumnContext context)
    {
        if (EnrichAsync is { } asyncFn)
        {
            return asyncFn(row, context);
        }
        if (Enrich is { } syncFn)
        {
            return RunSyncWithStaggerAsync(row, context, syncFn);
        }
        if (ShowsSimulation)
        {
            return EffectiveSimulation!.RunAsync(row, context, _uiClock);
        }
        return Task.FromException<EnrichColumnResult>(new InvalidOperationException(string.Empty));
    }

    private async Task<EnrichColumnResult> RunSyncWithStaggerAsync(
        EnrichColumnRow row,
        EnrichColumnContext context,
        Func<EnrichColumnRow, string, int, EnrichColumnResult> syncFn)
    {
        context.SetActivity(EffectiveLabels.Working(row));
        await _uiClock.Delay(TimeSpan.FromMilliseconds(260), context.CancellationToken);
        return syncFn(row, context.Prompt, context.Attempt);
    }

    private void OnRunnerCellChanged(EnrichColumnRow row, EnrichColumnCell cell)
    {
        if (_byId.TryGetValue(row.Id, out var ctrl))
        {
            ctrl.Cell = cell;
            SyncRowImperative(ctrl, instant: false);
        }

        SyncChromeImperative();
        EnsureAnimLoop();

        string? legacyPayload = cell.Status == EnrichColumnCellStatus.Done
            ? cell.Value
            : cell.Status == EnrichColumnCellStatus.Failed
                ? cell.Error
                : null;
        OnCellChanged?.Invoke(row, cell.Status, legacyPayload);
        OnCellStateChanged?.Invoke(row, cell);
    }

    private void OnRunnerStarted(int count)
    {
        _simulatedRun = IsSimulated;
        string text = EffectiveLabels.AnnounceRun(count);
        Announce(_simulatedRun ? text + " " + EffectiveLabels.AnnounceSimulated : text);
        SyncChromeImperative();
        EnsureAnimLoop();
    }

    private void OnRunnerSettled(EnrichColumnSettle settle)
    {
        var (done, failed, total) = Counts();
        Announce(settle == EnrichColumnSettle.Stopped
            ? EffectiveLabels.AnnounceStopped(done, total)
            : EffectiveLabels.AnnounceFinished(done, failed, total));

        SyncChromeImperative();
        EnsureAnimLoop();

        if (settle == EnrichColumnSettle.Finished)
        {
            OnRunCompleted?.Invoke(done, failed);
        }
        OnRunSettled?.Invoke(_runner.Snapshot(), settle == EnrichColumnSettle.Stopped);
    }

    private void Announce(string text)
    {
        if (string.IsNullOrEmpty(text)) return;
        _announcementHistory.Add(text);
        _announcerRef.Current?.SetAttributeOverride("data-announcement", text);
    }

    internal (int Done, int Failed, int Total) Counts()
    {
        int done = 0;
        int failed = 0;
        for (int i = 0; i < _activeRows.Count; i++)
        {
            var status = _runner.Get(_activeRows[i].Id).Status;
            if (status == EnrichColumnCellStatus.Done) done++;
            else if (status == EnrichColumnCellStatus.Failed) failed++;
        }
        return (done, failed, _activeRows.Count);
    }

    // ---- Unified UIClock Animation Loop (0 DOM rebuilds, 0 idle timers) ----

    private bool AnyAnimationActive()
    {
        var level = EffectiveMotionLevel;
        if (level == ArcMotionLevel.Off)
        {
            return false;
        }
        if (_editorAnimating) return true;
        if (_progressEngine.IsAnimating(level)) return true;
        if (_counterEngine.IsAnimating(level)) return true;
        for (int i = 0; i < _rowControllers.Count; i++)
        {
            var ctrl = _rowControllers[i];
            if (ctrl.StatusEngine.IsAnimating(level) || ctrl.CellEngine.IsAnimating(level))
            {
                return true;
            }
        }
        return false;
    }

    private void EnsureAnimLoop()
    {
        if (!IsMounted) return;
        if (!AnyAnimationActive())
        {
            StopAnimLoop();
            return;
        }
        if (_animLoop is not null) return;

        var clock = Root?.Clock;
        if (clock is null) return;

        _lastFrameTime = clock.Now;
        _hasLastFrameTime = true;
        _animLoop = clock.Schedule(s_frameInterval, _stepFrameAction);
    }

    private void StopAnimLoop()
    {
        _animLoop?.Dispose();
        _animLoop = null;
        _hasLastFrameTime = false;
    }

    private void StepFrame()
    {
        _animLoop = null;
        if (!IsMounted)
        {
            StopAnimLoop();
            return;
        }

        var clock = Root?.Clock;
        double dt = 0.016;
        if (clock is not null)
        {
            var now = clock.Now;
            if (_hasLastFrameTime)
            {
                double raw = (now - _lastFrameTime).TotalSeconds;
                if (raw > 0.0) dt = Math.Min(raw, 0.1);
            }
            _lastFrameTime = now;
            _hasLastFrameTime = true;
        }

        var level = EffectiveMotionLevel;

        // 1. Editor spring
        if (_editorAnimating)
        {
            if (level != ArcMotionLevel.Full)
            {
                _editorProgress = _editorTarget;
                _editorElapsed = EnrichColumnTokens.EditorSpringSeconds;
                _editorAnimating = false;
            }
            else
            {
                _editorElapsed = Math.Min(_editorElapsed + dt, EnrichColumnTokens.EditorSpringSeconds);
                double t = EnrichColumnEasing.CriticallyDamped(_editorElapsed / EnrichColumnTokens.EditorSpringSeconds);
                _editorProgress = _editorFrom + (_editorTarget - _editorFrom) * t;
                if (_editorElapsed >= EnrichColumnTokens.EditorSpringSeconds)
                {
                    _editorProgress = _editorTarget;
                    _editorAnimating = false;
                }
            }
            ApplyEditorStyleImperative();
        }

        // 2. Progress hairline
        if (_progressEngine.Step(dt, level))
        {
            InvalidateSurface(_progressSurfaceRef);
        }

        // 3. Rolling counter
        if (_counterEngine.Step(dt, level))
        {
            InvalidateSurface(_counterSurfaceRef);
        }

        // 4. Per-row status glyph + cell content surfaces
        for (int i = 0; i < _rowControllers.Count; i++)
        {
            var ctrl = _rowControllers[i];
            if (ctrl.StatusEngine.Step(dt, level))
            {
                InvalidateSurface(ctrl.StatusSurfaceRef);
            }
            if (ctrl.CellEngine.Step(dt, level))
            {
                InvalidateSurface(ctrl.CellSurfaceRef);
            }
        }

        if (AnyAnimationActive() && clock is not null)
        {
            _animLoop = clock.Schedule(s_frameInterval, _stepFrameAction);
        }
        else
        {
            _hasLastFrameTime = false;
        }
    }

    private void AnimateEditor(bool expand)
    {
        double target = expand ? 1.0 : 0.0;
        if (EffectiveMotionLevel != ArcMotionLevel.Full)
        {
            _editorProgress = _editorFrom = _editorTarget = target;
            _editorElapsed = EnrichColumnTokens.EditorSpringSeconds;
            _editorAnimating = false;
            ApplyEditorStyleImperative();
            return;
        }

        _editorFrom = _editorProgress;
        _editorTarget = target;
        _editorElapsed = 0.0;
        _editorAnimating = true;
        ApplyEditorStyleImperative();
        EnsureAnimLoop();
    }

    private void ApplyEditorStyleImperative()
    {
        var el = _editorRef.Current;
        if (el is null) return;
        bool visible = _editorProgress > 0.005 || _isEditing;
        el.SetStyleOverride("display", visible ? "flex" : "none");
        el.SetStyleOverride("height", FormattableString.Invariant($"{EnrichColumnTokens.EditorExpandedHeight * _editorProgress:0.##}px"));
        el.SetStyleOverride("opacity", FormattableString.Invariant($"{Math.Clamp(_editorProgress * 1.2, 0.0, 1.0):0.###}"));
        el.SetAttributeOverride("aria-hidden", _isEditing ? "false" : "true");
    }

    // ---- Imperative DOM Sync (Zero DOM Rebuilds) ----

    private void SyncChromeImperative()
    {
        var (done, failed, total) = Counts();
        bool running = IsRunning;
        bool hasValues = done > 0 || failed > 0;
        var level = EffectiveMotionLevel;
        var tokens = ArcThemeManager.PeekTokens();

        if (_rootRef.Current is { } root)
        {
            root.SetAttributeOverride("data-running", running ? "true" : "false");
            root.SetAttributeOverride("data-editing", _isEditing ? "true" : "false");
            root.SetAttributeOverride("data-density", EffectiveDensity.ToString().ToLowerInvariant());
            root.SetAttributeOverride("aria-busy", running ? "true" : "false");
        }

        if (_runBtnRef.Current is { } runBtn)
        {
            bool enabled = running || (CanRun && total > 0);
            string label = running ? EffectiveLabels.Stop : hasValues ? EffectiveLabels.Rerun : EffectiveLabels.RunColumn;
            runBtn.SetAttributeOverride("aria-label", label);
            runBtn.SetAttributeOverride("aria-disabled", enabled ? "false" : "true");
            runBtn.SetStyleOverride("opacity", enabled ? "1" : "0.45");
            runBtn.SetStyleOverride("pointer-events", enabled ? "auto" : "none");
            runBtn.SetStyleOverride("background-color", running
                ? ArcSpecialAiParts.CssColor(tokens.SurfaceMuted)
                : ArcSpecialAiParts.CssColor(tokens.Accent));
            runBtn.SetStyleOverride("border-color", running
                ? ArcSpecialAiParts.CssColor(tokens.Border)
                : "transparent");
        }
        InvalidateSurface(_runSurfaceRef);

        if (_resetBtnRef.Current is { } resetBtn)
        {
            bool showReset = hasValues && !running;
            resetBtn.SetStyleOverride("display", showReset ? "inline-flex" : "none");
        }

        if (_retryFailedBtnRef.Current is { } retryFailedBtn)
        {
            bool showRetry = failed > 0 && !running && CanRun;
            retryFailedBtn.SetStyleOverride("display", showRetry ? "inline-flex" : "none");
        }

        if (_editBtnRef.Current is { } editBtn)
        {
            editBtn.SetStyleOverride("display", IsEditable ? "inline-flex" : "none");
            editBtn.SetAttributeOverride("aria-expanded", _isEditing ? "true" : "false");
        }

        InvalidateSurface(_headerTextSurfaceRef);

        _progressEngine.SetTarget(done, failed, total, running, level);
        InvalidateSurface(_progressSurfaceRef);

        _counterEngine.Update(done, failed, total, level);
        InvalidateSurface(_counterSurfaceRef);
    }

    private void SyncAllRowsImperative(bool instant)
    {
        for (int i = 0; i < _rowControllers.Count; i++)
        {
            var ctrl = _rowControllers[i];
            ctrl.Cell = _runner.Get(ctrl.Row.Id);
            SyncRowImperative(ctrl, instant);
        }
    }

    private void SyncRowImperative(RowController ctrl, bool instant)
    {
        var cell = ctrl.Cell;
        var level = EffectiveMotionLevel;
        var density = EffectiveDensity;

        if (instant)
        {
            ctrl.StatusEngine.SetInstantly(cell.Status);
        }
        else
        {
            ctrl.StatusEngine.TransitionTo(cell.Status, level);
        }
        InvalidateSurface(ctrl.StatusSurfaceRef);

        ctrl.CellEngine.Update(ctrl.Row, cell, EffectiveLabels, density, level, instant);
        InvalidateSurface(ctrl.CellSurfaceRef);

        if (ctrl.RowRef.Current is { } rowEl)
        {
            rowEl.SetAttributeOverride("data-status", cell.Status.ToString().ToLowerInvariant());
            rowEl.SetAttributeOverride("aria-label", ctrl.Row.Primary + ": " + SpokenStatus(cell, ctrl.Row));
        }

        // Source citation link
        bool hasSource = cell.Status == EnrichColumnCellStatus.Done && cell.Source is not null;
        if (ctrl.SourceBtnRef.Current is { } srcBtn)
        {
            srcBtn.SetStyleOverride("display", hasSource ? "inline-flex" : "none");
            if (hasSource)
            {
                srcBtn.SetAttributeOverride("aria-label", EffectiveLabels.OpenSource(cell.Source!.Label));
                srcBtn.SetAttributeOverride("title", cell.Source.Href);
            }
        }
        InvalidateSurface(ctrl.SourceSurfaceRef);

        // Per-row action (Run / Re-run / Retry)
        bool busy = cell.Status is EnrichColumnCellStatus.Queued or EnrichColumnCellStatus.Running;
        bool failed = cell.Status == EnrichColumnCellStatus.Failed;
        if (ctrl.ActionBtnRef.Current is { } actBtn)
        {
            bool visible = !busy && CanRun;
            actBtn.SetStyleOverride("opacity", visible ? (failed ? "1" : "0.75") : "0");
            actBtn.SetStyleOverride("pointer-events", visible ? "auto" : "none");
            actBtn.SetAttributeOverride("aria-label", failed ? EffectiveLabels.RetryRow(ctrl.Row.Primary) : EffectiveLabels.RunRow(ctrl.Row.Primary));
            actBtn.SetAttributeOverride("data-action", failed ? "retry" : "run");
        }
        InvalidateSurface(ctrl.ActionSurfaceRef);
    }

    private string SpokenStatus(EnrichColumnCell cell, EnrichColumnRow row) => cell.Status switch
    {
        EnrichColumnCellStatus.Queued => EffectiveLabels.Queued,
        EnrichColumnCellStatus.Running => cell.Activity ?? EffectiveLabels.Working(row),
        EnrichColumnCellStatus.Done => cell.Value ?? string.Empty,
        EnrichColumnCellStatus.Failed => EffectiveLabels.Failed + ", " + (cell.Error ?? EffectiveLabels.UnknownError),
        _ => EffectiveLabels.NotRun,
    };

    private void InvalidateAllSurfaces()
    {
        InvalidateSurface(_runSurfaceRef);
        InvalidateSurface(_headerTextSurfaceRef);
        InvalidateSurface(_progressSurfaceRef);
        InvalidateSurface(_counterSurfaceRef);
        for (int i = 0; i < _rowControllers.Count; i++)
        {
            var c = _rowControllers[i];
            InvalidateSurface(c.LogoSurfaceRef);
            InvalidateSurface(c.StatusSurfaceRef);
            InvalidateSurface(c.CellSurfaceRef);
            InvalidateSurface(c.SourceSurfaceRef);
            InvalidateSurface(c.ActionSurfaceRef);
        }
    }

    private static void InvalidateSurface(Ref<Element> r)
    {
        if (r.Current is DrawingSurfaceElement dse)
        {
            dse.InvalidatePaint();
        }
    }

    // ---- Row Controller Reconciliation ----

    private IReadOnlyList<EnrichColumnRow> ResolveRows()
    {
        if (Rows is not null) return Rows;
        if (EffectiveSimulation?.Rows is { } simRows)
        {
            var arr = new EnrichColumnRow[simRows.Count];
            for (int i = 0; i < simRows.Count; i++) arr[i] = simRows[i];
            return arr;
        }
        return [];
    }

    private void ReconcileControllers(IReadOnlyList<EnrichColumnRow> rows)
    {
        _activeRows = rows;
        var next = new List<RowController>(rows.Count);
        var seen = new HashSet<string>(StringComparer.Ordinal);
        for (int i = 0; i < rows.Count; i++)
        {
            var row = rows[i];
            if (row is null || !seen.Add(row.Id)) continue;
            if (_byId.TryGetValue(row.Id, out var existing))
            {
                existing.Row = row;
                existing.Cell = _runner.Get(row.Id);
                existing.CellEngine.Update(row, existing.Cell, EffectiveLabels, EffectiveDensity, EffectiveMotionLevel, instant: true);
                next.Add(existing);
            }
            else
            {
                var ctrl = new RowController
                {
                    Row = row,
                    LogoEngine = new EnrichColumnLogoEngine(),
                    StatusEngine = new EnrichColumnStatusGlyphEngine(),
                    CellEngine = new EnrichColumnCellEngine(),
                    SourceEngine = new EnrichColumnSourceButtonEngine(),
                    RowRef = new Ref<Element>(),
                    LogoSurfaceRef = new Ref<Element>(),
                    StatusSurfaceRef = new Ref<Element>(),
                    CellSurfaceRef = new Ref<Element>(),
                    SourceBtnRef = new Ref<Element>(),
                    SourceSurfaceRef = new Ref<Element>(),
                    ActionBtnRef = new Ref<Element>(),
                    ActionSurfaceRef = new Ref<Element>(),
                    Cell = _runner.Get(row.Id),
                };
                ctrl.StatusEngine.SetInstantly(ctrl.Cell.Status);
                ctrl.CellEngine.Update(row, ctrl.Cell, EffectiveLabels, EffectiveDensity, EffectiveMotionLevel, instant: true);
                _byId[row.Id] = ctrl;
                next.Add(ctrl);
            }
        }

        if (_byId.Count != seen.Count)
        {
            var toRemove = new List<string>();
            foreach (var k in _byId.Keys)
            {
                if (!seen.Contains(k)) toRemove.Add(k);
            }
            for (int i = 0; i < toRemove.Count; i++) _byId.Remove(toRemove[i]);
        }

        _rowControllers.Clear();
        _rowControllers.AddRange(next);
    }

    // ---- Build (Executed ONCE per structural row set; 0 per-frame rebuilds!) ----

    protected override Node Build()
    {
        _ = _structuralRevision.Value;
        BuildCount++;
        _ = _customLabels is null ? EnrichColumnLabels.ResolveCached(ArcLocalization.ResolveManager(this)) : null;

        var rows = ResolveRows();
        ReconcileControllers(rows);

        var (done, failed, total) = Counts();
        bool running = IsRunning;
        bool hasValues = done > 0 || failed > 0;
        var density = EffectiveDensity;
        string gutterClass = density == EnrichColumnDensity.Narrow ? "px-4" : "px-5";
        var col = EffectiveColumn;
        var model = EffectiveModel;
        string? note = Note ?? (IsSimulated ? EffectiveLabels.SampleNote : null);
        string metaText = string.IsNullOrEmpty(note)
            ? EffectiveLabels.Rows(total)
            : EffectiveLabels.Rows(total) + " · " + note;

        _progressEngine.SetTarget(done, failed, total, running, EffectiveMotionLevel);
        _counterEngine.Update(done, failed, total, EffectiveMotionLevel);

        // ---- 1. Top Bar ----
        var runSurface = new DrawingSurface(ctx =>
        {
            var (d, f, _) = Counts();
            _runBtnEngine.Paint(
                ctx.DrawingContext, ctx.TextEngine, new Size(ctx.ContentBox.Width, ctx.ContentBox.Height),
                IsRunning, d > 0 || f > 0, EffectiveLabels, ArcThemeManager.PeekTokens(), _iconCache);
        })
        {
            Ref = _runSurfaceRef,
            Class = "block shrink-0 pointer-events-none",
            Measure = ctx =>
            {
                var (d, f, _) = Counts();
                return _runBtnEngine.Measure(ctx.TextEngine, IsRunning, d > 0 || f > 0, EffectiveLabels);
            },
        };
        runSurface.Attributes["aria-hidden"] = "true";

        var runBtn = new UIButton
        {
            Ref = _runBtnRef,
            Class = "inline-flex h-[30px] items-center justify-center rounded-pill border border-transparent bg-accent px-3 text-xs font-medium cursor-pointer transition-colors",
            OnClick = _ =>
            {
                if (IsRunning) Stop();
                else Run();
            },
            Children = [runSurface],
        };
        runBtn.Attributes["data-slot"] = "arc-enrich-column-run";
        runBtn.Attributes["aria-label"] = running ? EffectiveLabels.Stop : hasValues ? EffectiveLabels.Rerun : EffectiveLabels.RunColumn;

        var retryFailedBtn = new UIButton
        {
            Ref = _retryFailedBtnRef,
            Class = "inline-flex h-[30px] items-center gap-1 rounded-pill border border-danger/30 bg-danger-subtle px-2.5 text-xs font-medium text-danger cursor-pointer",
            Style = (failed > 0 && !running && CanRun) ? "display:inline-flex" : "display:none",
            OnClick = _ => RetryFailed(),
            Children =
            [
                ArcSpecialAiParts.Glyph(ArcIcons.RotateCcw, "size-3 shrink-0"),
                new UIText(EffectiveLabels.RetryFailed),
            ],
        };
        retryFailedBtn.Attributes["data-slot"] = "arc-enrich-column-retry-failed";

        var resetBtn = new UIButton
        {
            Ref = _resetBtnRef,
            Class = "inline-flex h-[30px] items-center gap-1 rounded-pill border border-border-subtle bg-surface px-2.5 text-xs font-medium text-secondary hover:text-foreground cursor-pointer",
            Style = (hasValues && !running) ? "display:inline-flex" : "display:none",
            OnClick = _ => Reset(),
            Children = [new UIText(EffectiveLabels.Reset)],
        };
        resetBtn.Attributes["data-slot"] = "arc-enrich-column-reset";

        var topBar = new Div
        {
            Class = ArcSpecialAiParts.Cn("flex h-[56px] items-center justify-between gap-3", gutterClass),
            Children =
            [
                new Div
                {
                    Class = "flex min-w-0 items-center gap-2",
                    Children =
                    [
                        ArcSpecialAiParts.Glyph(ArcIcons.Table, "size-4 shrink-0 text-muted"),
                        new UIText(DisplayedTitle) { Class = "truncate text-sm font-medium text-foreground" },
                        new UIText(metaText) { Class = "truncate text-xs text-muted tabular-nums" },
                    ],
                },
                new Div
                {
                    Class = "flex shrink-0 items-center gap-1.5",
                    Children = [retryFailedBtn, resetBtn, runBtn],
                },
            ],
        };

        // ---- 2. Column Header Row ----
        var headerTextSurface = new DrawingSurface(ctx =>
        {
            _headerTextEngine.Paint(ctx.DrawingContext, ctx.TextEngine, new Size(ctx.ContentBox.Width, ctx.ContentBox.Height), EffectiveColumn, ArcThemeManager.PeekTokens());
        })
        {
            Ref = _headerTextSurfaceRef,
            Class = "block min-w-0 flex-1 h-[36px] pointer-events-none",
            Measure = ctx => new Size(float.IsFinite(ctx.AvailableWidth) && ctx.AvailableWidth > 1f ? ctx.AvailableWidth : 240f, 36f),
            Role = Role.Image,
        };
        headerTextSurface.Attributes["aria-label"] = col.Name + ": " + col.Prompt;

        var editBtn = new UIButton
        {
            Ref = _editBtnRef,
            Class = "inline-flex size-[26px] shrink-0 items-center justify-center rounded-[8px] text-muted hover:bg-surface-muted hover:text-foreground cursor-pointer",
            Style = IsEditable ? "display:inline-flex" : "display:none",
            OnClick = _ =>
            {
                if (_isEditing) CancelEdit();
                else BeginEdit();
            },
            Children = [ArcSpecialAiParts.Glyph(ArcIcons.Pencil, "size-3.5 shrink-0")],
        };
        editBtn.Attributes["data-slot"] = "arc-enrich-column-edit";
        editBtn.Attributes["aria-label"] = EffectiveLabels.EditColumn;

        var headerRow = new Div
        {
            Class = ArcSpecialAiParts.Cn(
                "grid h-[52px] grid-cols-[2fr_3fr] items-center gap-4 border-t border-border-subtle bg-surface-muted/70",
                gutterClass),
            Children =
            [
                new UIText(EffectiveLabels.RowHeader) { Class = "truncate text-xs font-medium text-muted" },
                new Div
                {
                    Class = "flex min-w-0 items-center gap-2",
                    Children =
                    [
                        ArcSpecialAiParts.Glyph(ArcIcons.Sparkles, "size-4 shrink-0 text-accent"),
                        headerTextSurface,
                        editBtn,
                    ],
                },
            ],
        };

        // ---- 3. Fold-Down Column Editor (0 DOM rebuilds on open/close/save) ----
        var nameInput = new UIInput
        {
            Value = col.Name,
            Placeholder = EffectiveLabels.ColumnName,
            Class = "w-full rounded-control border border-border bg-background px-2.5 py-1.5 text-xs text-foreground outline-none",
            OnInput = e => _nameDraft = e.Value,
            OnSubmit = _ => SaveEdit(),
        };
        nameInput.Attributes["data-slot"] = "arc-enrich-column-name-input";
        nameInput.Attributes["aria-label"] = EffectiveLabels.ColumnName;

        var promptInput = new UIInput
        {
            Value = col.Prompt,
            Placeholder = EffectiveLabels.Prompt,
            Class = "w-full rounded-control border border-border bg-background px-2.5 py-1.5 text-xs text-foreground outline-none",
            OnInput = e => _promptDraft = e.Value,
            OnSubmit = _ => SaveEdit(),
        };
        promptInput.Attributes["data-slot"] = "arc-enrich-column-prompt-input";
        promptInput.Attributes["aria-label"] = EffectiveLabels.Prompt;

        var cancelBtn = new UIButton
        {
            Class = "inline-flex h-[30px] items-center rounded-pill px-3 text-xs font-medium text-secondary hover:bg-surface-muted hover:text-foreground cursor-pointer",
            OnClick = _ => CancelEdit(),
            Children = [new UIText(EffectiveLabels.Cancel)],
        };
        cancelBtn.Attributes["data-slot"] = "arc-enrich-column-cancel";

        var saveBtn = new UIButton
        {
            Class = "inline-flex h-[30px] items-center rounded-pill bg-accent px-3 text-xs font-medium text-accent-foreground cursor-pointer",
            OnClick = _ => SaveEdit(),
            Children = [new UIText(EffectiveLabels.SaveAndRun)],
        };
        saveBtn.Attributes["data-slot"] = "arc-enrich-column-save";

        var editorPanel = new Div
        {
            Ref = _editorRef,
            Class = ArcSpecialAiParts.Cn(
                "flex-col justify-center gap-2.5 overflow-hidden border-t border-border-subtle bg-surface-muted/35 py-3.5",
                gutterClass),
            Style = "display:none;height:0px",
            Children =
            [
                new Div
                {
                    Class = "flex flex-col gap-1",
                    Children =
                    [
                        new UIText(EffectiveLabels.ColumnName) { Class = "text-[11px] font-medium text-muted" },
                        nameInput,
                    ],
                },
                new Div
                {
                    Class = "flex flex-col gap-1",
                    Children =
                    [
                        new UIText(EffectiveLabels.Prompt) { Class = "text-[11px] font-medium text-muted" },
                        promptInput,
                    ],
                },
                new Div
                {
                    Class = "flex items-center justify-between gap-3 pt-0.5",
                    Children =
                    [
                        new UIText(EffectiveLabels.SaveHint) { Class = "truncate text-xs text-muted" },
                        new Div
                        {
                            Class = "flex shrink-0 items-center gap-2",
                            Children = [cancelBtn, saveBtn],
                        },
                    ],
                },
            ],
        };
        editorPanel.Attributes["data-slot"] = "arc-enrich-column-editor";

        // ---- 4. Progress Hairline (2 px retained DrawingSurface) ----
        var progressSurface = new DrawingSurface(ctx =>
        {
            _progressEngine.Paint(ctx.DrawingContext, new Size(ctx.ContentBox.Width, ctx.ContentBox.Height), ArcThemeManager.PeekTokens(), EffectiveMotionLevel);
        })
        {
            Ref = _progressSurfaceRef,
            Class = "block w-full h-[2px] pointer-events-none",
            Measure = ctx => new Size(float.IsFinite(ctx.AvailableWidth) && ctx.AvailableWidth > 1f ? ctx.AvailableWidth : 600f, EnrichColumnTokens.ProgressHairlineHeight),
        };
        progressSurface.Attributes["data-slot"] = "arc-enrich-column-progress-bar";
        progressSurface.Attributes["aria-hidden"] = "true";

        // ---- 5. Rows ----
        var rowNodes = new NodeList();
        string rowHeightClass = density == EnrichColumnDensity.Narrow ? "h-[60px]" : "h-[44px]";
        float cellSurfaceHeight = density == EnrichColumnDensity.Narrow ? 38f : 22f;

        for (int i = 0; i < _rowControllers.Count; i++)
        {
            var ctrl = _rowControllers[i];
            var row = ctrl.Row;

            var logoSurface = new DrawingSurface(ctx =>
            {
                ctrl.LogoEngine.Paint(ctx.DrawingContext, ctx.TextEngine, new Size(ctx.ContentBox.Width, ctx.ContentBox.Height), ctrl.Row, ArcThemeManager.PeekTokens(), _iconCache);
            })
            {
                Ref = ctrl.LogoSurfaceRef,
                Class = "block size-4 shrink-0 pointer-events-none",
                Measure = _ => new Size(EnrichColumnTokens.LogoSize, EnrichColumnTokens.LogoSize),
            };
            logoSurface.Attributes["aria-hidden"] = "true";

            var statusSurface = new DrawingSurface(ctx =>
            {
                ctrl.StatusEngine.Paint(ctx.DrawingContext, new Size(ctx.ContentBox.Width, ctx.ContentBox.Height), ArcThemeManager.PeekTokens(), _iconCache);
            })
            {
                Ref = ctrl.StatusSurfaceRef,
                Class = "block size-4 shrink-0 pointer-events-none",
                Measure = _ => new Size(EnrichColumnTokens.StatusSize, EnrichColumnTokens.StatusSize),
            };
            statusSurface.Attributes["data-slot"] = "arc-enrich-column-status";
            statusSurface.Attributes["aria-hidden"] = "true";

            var cellSurface = new DrawingSurface(ctx =>
            {
                ctrl.CellEngine.Paint(ctx.DrawingContext, ctx.TextEngine, new Size(ctx.ContentBox.Width, ctx.ContentBox.Height), ArcThemeManager.PeekTokens(), EffectiveMotionLevel);
            })
            {
                Ref = ctrl.CellSurfaceRef,
                Class = "block min-w-0 flex-1 pointer-events-none",
                Measure = ctx => new Size(float.IsFinite(ctx.AvailableWidth) && ctx.AvailableWidth > 1f ? ctx.AvailableWidth : 180f, cellSurfaceHeight),
            };
            cellSurface.Attributes["data-slot"] = "arc-enrich-column-cell";
            cellSurface.Attributes["aria-hidden"] = "true";

            var sourceSurface = new DrawingSurface(ctx =>
            {
                ctrl.SourceEngine.Paint(ctx.DrawingContext, ctx.TextEngine, new Size(ctx.ContentBox.Width, ctx.ContentBox.Height), ctrl.Cell.Source, EffectiveDensity, ArcThemeManager.PeekTokens(), _iconCache);
            })
            {
                Ref = ctrl.SourceSurfaceRef,
                Class = "block shrink-0 pointer-events-none",
                Measure = ctx => ctrl.SourceEngine.Measure(ctx.TextEngine, ctrl.Cell.Source, EffectiveDensity),
            };
            sourceSurface.Attributes["aria-hidden"] = "true";

            var sourceBtn = new UIButton
            {
                Ref = ctrl.SourceBtnRef,
                Class = "inline-flex shrink-0 items-center rounded-[6px] px-1 py-0.5 text-muted hover:text-accent cursor-pointer",
                Style = (ctrl.Cell.Status == EnrichColumnCellStatus.Done && ctrl.Cell.Source is not null) ? "display:inline-flex" : "display:none",
                OnClick = _ =>
                {
                    if (ctrl.Cell.Source is { } src)
                    {
                        OnSourceRequested?.Invoke(ctrl.Row, src);
                    }
                },
                Children = [sourceSurface],
            };
            sourceBtn.Attributes["data-slot"] = "arc-enrich-column-source";

            var actionSurface = new DrawingSurface(ctx =>
            {
                var tokens = ArcThemeManager.PeekTokens();
                var st = ctrl.Cell.Status;
                var icon = st == EnrichColumnCellStatus.Failed
                    ? ArcIcons.RotateCcw
                    : st == EnrichColumnCellStatus.Done
                        ? ArcIcons.RefreshCw
                        : ArcIcons.Play;
                var colInk = st == EnrichColumnCellStatus.Failed ? tokens.Danger : tokens.TextMuted;
                _iconCache.Draw(ctx.DrawingContext, icon, new Rect(0f, 0f, ctx.ContentBox.Width, ctx.ContentBox.Height), colInk);
            })
            {
                Ref = ctrl.ActionSurfaceRef,
                Class = "block size-3.5 shrink-0 pointer-events-none",
                Measure = _ => new Size(EnrichColumnTokens.IconSize, EnrichColumnTokens.IconSize),
            };
            actionSurface.Attributes["aria-hidden"] = "true";

            var actionBtn = new UIButton
            {
                Ref = ctrl.ActionBtnRef,
                Class = "inline-flex size-[26px] shrink-0 items-center justify-center rounded-[8px] text-muted hover:bg-surface-muted hover:text-foreground cursor-pointer transition-opacity",
                OnClick = _ => RunRow(ctrl.Row.Id),
                Children = [actionSurface],
            };
            actionBtn.Attributes["data-slot"] = "arc-enrich-column-retry";
            actionBtn.Attributes["aria-label"] = EffectiveLabels.RunRow(row.Primary);

            var nameChildren = new NodeList
            {
                new UIText(row.Primary) { Class = "truncate text-[13px] font-medium text-foreground" },
            };
            if (density == EnrichColumnDensity.Regular && !string.IsNullOrEmpty(row.Domain))
            {
                nameChildren.Add(new UIText(row.Domain) { Class = "truncate text-[12px] text-muted" });
            }

            var rowNode = new Div
            {
                Key = "enrich-row-" + row.Id,
                Ref = ctrl.RowRef,
                Class = ArcSpecialAiParts.Cn(
                    "grid grid-cols-[2fr_3fr] items-center gap-4 border-t border-border-subtle hover:bg-surface-muted/45 transition-colors",
                    rowHeightClass,
                    gutterClass),
                Children =
                [
                    new Div
                    {
                        Class = "flex min-w-0 items-center gap-2",
                        Children =
                        [
                            logoSurface,
                            new Div
                            {
                                Class = "flex min-w-0 items-baseline gap-2",
                                Children = nameChildren,
                            },
                        ],
                    },
                    new Div
                    {
                        Class = "flex min-w-0 items-center gap-2",
                        Children =
                        [
                            statusSurface,
                            cellSurface,
                            sourceBtn,
                            actionBtn,
                        ],
                    },
                ],
            };
            rowNode.Attributes["data-slot"] = "arc-enrich-column-row";
            rowNode.Attributes["data-row-id"] = row.Id;
            rowNode.Attributes["data-status"] = ctrl.Cell.Status.ToString().ToLowerInvariant();
            rowNodes.Add(rowNode);
        }

        // ---- 6. Footer ----
        var footerLeftChildren = new NodeList();
        if (model is not null)
        {
            footerLeftChildren.Add(ArcSpecialAiParts.Glyph(model.Mark ?? ArcIcons.Sparkles, "size-3.5 shrink-0 text-accent"));
            footerLeftChildren.Add(new UIText(model.Name) { Class = "text-xs text-secondary" });
            if (density == EnrichColumnDensity.Regular && !string.IsNullOrEmpty(model.Detail))
            {
                footerLeftChildren.Add(new UIText("· " + model.Detail) { Class = "truncate text-xs text-muted" });
            }
        }

        var counterSurface = new DrawingSurface(ctx =>
        {
            _counterEngine.Paint(ctx.DrawingContext, ctx.TextEngine, new Size(ctx.ContentBox.Width, ctx.ContentBox.Height), EffectiveLabels, ArcThemeManager.PeekTokens(), EffectiveMotionLevel);
        })
        {
            Ref = _counterSurfaceRef,
            Class = "block shrink-0 pointer-events-none",
            Measure = ctx => _counterEngine.Measure(ctx.TextEngine, EffectiveLabels),
        };
        counterSurface.Attributes["data-slot"] = "arc-enrich-column-counter";
        counterSurface.Attributes["aria-hidden"] = "true";

        var footer = new Div
        {
            Class = ArcSpecialAiParts.Cn(
                "flex h-[44px] items-center justify-between gap-3 border-t border-border-subtle",
                gutterClass),
            Children =
            [
                new Div
                {
                    Class = "flex min-w-0 items-center gap-1.5",
                    Children = footerLeftChildren,
                },
                counterSurface,
            ],
        };

        var announcer = new Span { Ref = _announcerRef, Class = "sr-only" };
        announcer.Attributes["data-slot"] = "arc-enrich-column-announcer";
        announcer.Attributes["aria-live"] = "polite";
        announcer.Attributes["role"] = "status";

        var root = new Div
        {
            Ref = _rootRef,
            Children =
            [
                topBar,
                headerRow,
                editorPanel,
                progressSurface,
                new Div { Class = "flex flex-col", Children = rowNodes },
                footer,
                announcer,
            ],
        };
        root.Attributes["role"] = "region";
        root.Attributes["aria-label"] = DisplayedTitle;
        root.Attributes["data-running"] = running ? "true" : "false";
        root.Attributes["data-editing"] = _isEditing ? "true" : "false";
        root.Attributes["data-density"] = density.ToString().ToLowerInvariant();

        return ArcSpecialAiParts.Style(
            root,
            "arc-enrich-column",
            "flex w-full max-w-[680px] flex-col overflow-hidden rounded-[16px] border border-border bg-surface shadow-resting",
            Class,
            Rest);
    }
}
