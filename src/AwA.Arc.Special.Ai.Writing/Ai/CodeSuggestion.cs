using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Platform;
using AwAUI.Svg;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// Inline AI code diff reviewer (1:1 fidelity rebuild of official <c>TKCode.Arc.CodeSuggestion</c>) built on retained
/// <see cref="DrawingSurface"/> layers driven by a single <see cref="UIClock"/> loop with 0 per-frame DOM rebuilds
/// and 0 idle timers when settled or unmounted:
/// <list type="bullet">
///   <item>Header: model mark box (28 × 28, 8 px radius), instruction title (14/20), model subtitle (12/16), Unified/Split diff toggle, and morphing Copy → Check patched code button (1.9 s hold).</item>
///   <item>Editor panel: file tab with language monogram (<c>C#</c>, <c>TS</c>, <c>PY</c>, …), file name, folder path (hides below 520 px), and retained tabular <c>+N −M</c> diff counts.</item>
///   <item>Code area: retained <see cref="CodeSuggestionViewEngine"/> with OKLCH Light/Dark syntax highlighting, cached per-line <c>TextLayout</c>s, pinned line-number gutter, <c>−</c>/<c>+</c> signs, 120 ms stream-in fade/open, 240 ms tint transitions, and 0.26 s settle spring folds.</item>
///   <item>Per-hunk review bars: 38 px bars opening on a 0.24 s critically damped spring with Reject / Accept actions, plus per-hunk and last-decision Undo (<c>Ctrl/Cmd+Z</c> or Undo button), bulk Accept all (<c>Ctrl/Cmd+Enter</c>) / Reject all (<c>Ctrl/Cmd+Backspace</c>), Stop, and Regenerate / Retry.</item>
///   <item>Full <see cref="CodeSuggestionSimulation"/> runner with 0.8 s reading, 240 ms hunk opening, 38 ms line streaming, alternating self-review autoplay, and instant handover on user interaction.</item>
///   <item>Responsive 520 / 440 px breakpoints, <c>Full / Reduced / Off</c> motion compliance, and 100% backward compatibility with all existing <c>AwA.Arc.Special.Ai.CodeSuggestion</c> properties, callbacks, and <c>data-slot</c> attributes.</item>
/// </list>
/// </summary>
public sealed partial class CodeSuggestion : Component
{
    private static readonly TimeSpan s_frameInterval = TimeSpan.FromMilliseconds(16);
    private const int DefaultBarPoolSize = 12;

    private enum SimStage : byte
    {
        Idle,
        Thinking,
        OpeningHunk,
        StreamingLines,
        AutoReviewWait,
        AutoReplayWait,
    }

    private sealed class PooledBarSlot
    {
        public readonly Ref<Element> ContainerRef = new();
        public readonly Ref<Element> SummarySurfaceRef = new();
        public readonly Ref<Element> RejectBtnRef = new();
        public readonly Ref<Element> AcceptBtnRef = new();
        public readonly CodeSuggestionSummaryEngine SummaryEngine = new();
        public readonly Action<DrawingSurfacePaintContext> PaintSummary;
        public string? BoundHunkId;

        // Cached last-applied imperative values so unchanged frames emit 0 SetStyleOverride / SetAttributeOverride / string formatting
        public bool HasSynced;
        public bool LastVisible;
        public bool LastInteractive;
        public bool LastIsNarrow;
        public float LastTop = float.NaN;
        public float LastHeight = float.NaN;
        public float LastOpacity = float.NaN;
        public string? LastHunkId;
        public string? LastSummary;
        public CodeSuggestionLabels? LastLabels;

        public PooledBarSlot()
        {
            PaintSummary = ctx => SummaryEngine.Paint(ctx.DrawingContext, ctx.ContentBox, ctx.TextEngine, ArcThemeManager.PeekTokens());
        }
    }

    private sealed class Runtime
    {
        public readonly Ref<Element> RootRef = new();
        public readonly Ref<Element> FolderRef = new();
        public readonly Ref<Element> CountsSurfaceRef = new();
        public readonly Ref<Element> ViewToggleBtnRef = new();
        public readonly Ref<Element> CopyBtnRef = new();
        public readonly Ref<Element> CopySurfaceRef = new();
        public readonly Ref<Element> CodeAreaRef = new();
        public readonly Ref<Element> CodeSurfaceRef = new();
        public readonly Ref<Element> FooterRef = new();
        public readonly Ref<Element> StatusSurfaceRef = new();
        public readonly Ref<Element> ActionsRowRef = new();
        public readonly Ref<Element> StopBtnRef = new();
        public readonly Ref<Element> UndoBtnRef = new();
        public readonly Ref<Element> RejectAllBtnRef = new();
        public readonly Ref<Element> AcceptAllBtnRef = new();
        public readonly Ref<Element> AcceptAllHintRef = new();
        public readonly Ref<Element> RegenerateBtnRef = new();
        public readonly Ref<Element> RetryBtnRef = new();
        public readonly Ref<Element> AnnouncerRef = new();

        public readonly List<PooledBarSlot> BarPool = new(DefaultBarPoolSize);

        public readonly CodeSuggestionIconCache Icons = new();
        public readonly CodeSuggestionViewEngine ViewEngine = new();
        public readonly CodeSuggestionStatusEngine StatusEngine = new();
        public readonly CodeSuggestionCopyEngine CopyEngine = new();
        public readonly CodeSuggestionCountsEngine CountsEngine = new();

        public readonly Action StepFrameAction;
        public readonly Action<ArcThemeState> OnThemeChanged;
        public readonly Func<DrawingSurfaceMeasureContext, Size> MeasureCounts;
        public readonly Action<DrawingSurfacePaintContext> PaintCounts;
        public readonly Action<DrawingSurfacePaintContext> PaintCopy;
        public readonly Action<DrawingSurfacePaintContext> PaintCode;
        public readonly Action<DrawingSurfacePaintContext> PaintStatus;

        public readonly Dictionary<string, CodeSuggestionRow> RowsByKey = new(StringComparer.Ordinal);
        public readonly Dictionary<string, CodeSuggestionHunkVisual> HunksById = new(StringComparer.Ordinal);
        public readonly Dictionary<string, CodeSuggestionDecision> Decisions = new(StringComparer.Ordinal);
        public readonly List<string> DecisionHistory = new(8);

        public Runtime(CodeSuggestion owner)
        {
            ViewEngine.ViewMode = owner._diffViewMode;
            StepFrameAction = owner.OnClockFrame;
            OnThemeChanged = owner.HandleThemeChanged;
            MeasureCounts = owner.MeasureCountsSurface;
            PaintCounts = owner.PaintCountsSurface;
            PaintCopy = owner.PaintCopySurface;
            PaintCode = owner.PaintCodeSurface;
            PaintStatus = owner.PaintStatusSurface;
        }
    }

    private Runtime? _rt;
    private Runtime Rt => _rt ??= new Runtime(this);

    // ---- Element Refs (lazily allocated so discarded parent-rebuild carriers allocate zero engines/refs) ----
    private Ref<Element> _rootRef => Rt.RootRef;
    private Ref<Element> _folderRef => Rt.FolderRef;
    private Ref<Element> _countsSurfaceRef => Rt.CountsSurfaceRef;
    private Ref<Element> _viewToggleBtnRef => Rt.ViewToggleBtnRef;
    private Ref<Element> _copyBtnRef => Rt.CopyBtnRef;
    private Ref<Element> _copySurfaceRef => Rt.CopySurfaceRef;
    private Ref<Element> _codeAreaRef => Rt.CodeAreaRef;
    private Ref<Element> _codeSurfaceRef => Rt.CodeSurfaceRef;
    private Ref<Element> _footerRef => Rt.FooterRef;
    private Ref<Element> _statusSurfaceRef => Rt.StatusSurfaceRef;
    private Ref<Element> _actionsRowRef => Rt.ActionsRowRef;
    private Ref<Element> _stopBtnRef => Rt.StopBtnRef;
    private Ref<Element> _undoBtnRef => Rt.UndoBtnRef;
    private Ref<Element> _rejectAllBtnRef => Rt.RejectAllBtnRef;
    private Ref<Element> _acceptAllBtnRef => Rt.AcceptAllBtnRef;
    private Ref<Element> _acceptAllHintRef => Rt.AcceptAllHintRef;
    private Ref<Element> _regenerateBtnRef => Rt.RegenerateBtnRef;
    private Ref<Element> _retryBtnRef => Rt.RetryBtnRef;
    private Ref<Element> _announcerRef => Rt.AnnouncerRef;

    private List<PooledBarSlot> _barPool => Rt.BarPool;

    // ---- Retained Rendering Engines ----
    private CodeSuggestionIconCache _icons => Rt.Icons;
    private CodeSuggestionViewEngine _viewEngine => Rt.ViewEngine;
    private CodeSuggestionStatusEngine _statusEngine => Rt.StatusEngine;
    private CodeSuggestionCopyEngine _copyEngine => Rt.CopyEngine;
    private CodeSuggestionCountsEngine _countsEngine => Rt.CountsEngine;

    // ---- Cached Delegates (zero per-frame delegate allocation) ----
    private Action _stepFrameAction => Rt.StepFrameAction;
    private Action<ArcThemeState> _onThemeChanged => Rt.OnThemeChanged;
    private Func<DrawingSurfaceMeasureContext, Size> _measureCounts => Rt.MeasureCounts;
    private Action<DrawingSurfacePaintContext> _paintCounts => Rt.PaintCounts;
    private Action<DrawingSurfacePaintContext> _paintCopy => Rt.PaintCopy;
    private Action<DrawingSurfacePaintContext> _paintCode => Rt.PaintCode;
    private Action<DrawingSurfacePaintContext> _paintStatus => Rt.PaintStatus;

    // ---- Diff & Review State ----
    private Dictionary<string, CodeSuggestionRow> _rowsByKey => Rt.RowsByKey;
    private Dictionary<string, CodeSuggestionHunkVisual> _hunksById => Rt.HunksById;
    private Dictionary<string, CodeSuggestionDecision> _decisions => Rt.Decisions;
    private List<string> _decisionHistory => Rt.DecisionHistory;
    private List<CodeSuggestionSpan> _spans = [];
    private static readonly string[] s_emptyLines = [""];
    private string[] _lines = s_emptyLines;
    private bool _resolvedRaised;
    private int _pendingCount;
    private int _lastAppliedCodeHeight = -1;

    // ---- Simulation & Regeneration State ----
    private CodeSuggestionStatus _internalStatus = CodeSuggestionStatus.Ready;
    private List<CodeSuggestionHunk> _sampleScript = [];
    private List<CodeSuggestionHunk> _sampleHunks = [];
    private CodeSuggestionStatus _sampleStatus = CodeSuggestionStatus.Ready;
    private SimStage _simStage = SimStage.Idle;
    private double _simClock;
    private int _streamHunk;
    private int _streamLine;
    private int _runCount;
    private bool _personInControl;
    private bool _regenPending;
    private double _regenClock;
    private CodeSuggestionSimulation? _subscribedSimulation;

    // ---- Interactive / Responsive State ----
    private CodeSuggestionDiffViewMode _diffViewMode = CodeSuggestionDiffViewMode.Unified;
    private bool _isCompact;
    private bool _isNarrow;
    private float _cardWidth = 680f;
    private bool _themeSubscribed;
    private bool _initialized;
    private int _buildCount;
    private string? _lastAnnouncement;
    private string? _lastCopiedCode;

    // ---- Single UIClock Loop ----
    private IDisposable? _frameTimer;
    private DemoViewport? _viewport;
    private TimeSpan _lastClock;
    private bool _hasClock;

    // ---- Public Properties (100% backward compatible + official TKCode.Arc extensions) ----

    /// <summary>The original file contents, lines split on <c>\n</c>. Leave null with <see cref="Simulation"/> to play a simulation.</summary>
    public string? Code { get; set; }

    /// <summary>The file name shown in the tab; its extension selects syntax highlighting and the language monogram.</summary>
    public string FileName { get; set; } = "RetryPolicy.cs";

    /// <summary>The folder/path shown after the file name above 520 px.</summary>
    public string? FilePath { get; set; } = "src/Net/RetryPolicy.cs";

    /// <summary>What the user asked for, shown as the header title.</summary>
    public string Instruction { get; set; } = "Use exponential backoff with jitter and skip 4xx errors";

    /// <summary>The model name shown under the instruction title.</summary>
    public string? ModelName { get; set; } = "Claude Sonnet";

    /// <summary>Optional custom 24 × 24 stroked model mark glyph (defaults to <see cref="ArcIcons.Sparkles"/>).</summary>
    public SvgDocument? ModelMark { get; set; }

    /// <summary>Optional tint color for <see cref="ModelMark"/>.</summary>
    public Color? ModelMarkColor { get; set; }

    /// <summary>Whether the file tab shows the 2-letter language monogram badge.</summary>
    public bool ShowsFileMark { get; set; } = true;

    /// <summary>The proposed diff hunks. When null and <see cref="Code"/> is null, uses <see cref="Simulation"/> or the default C# RetryPolicy sample.</summary>
    public IReadOnlyList<CodeSuggestionHunk>? Hunks { get; set; }

    /// <summary>Optional externally controlled status (null lets internal regeneration or <see cref="Simulation"/> drive status).</summary>
    public CodeSuggestionStatus? Status { get; set; }

    /// <summary>Message shown when <see cref="EffectiveStatus"/> is <see cref="CodeSuggestionStatus.Error"/>.</summary>
    public string ErrorText { get; set; } = "The model stopped responding. Nothing was changed.";

    /// <summary>Shows Stop while Thinking or Streaming (simulations always show Stop).</summary>
    public bool AllowsStop { get; set; }

    /// <summary>Shows Regenerate once resolved and Retry on error.</summary>
    public bool AllowsRegenerate { get; set; } = true;

    /// <summary>Simulation only: self-reviews after streaming and replays 2.6 s after resolving (Full motion only).</summary>
    public bool AutoPlay { get; set; } = true;

    /// <summary>Optional simulation played when <see cref="Code"/> and <see cref="Hunks"/> are both null.</summary>
    public CodeSuggestionSimulation? Simulation { get; set; }

    /// <summary>Enables Ctrl/Cmd+Enter (Accept all), Ctrl/Cmd+Backspace (Reject all), and Ctrl/Cmd+Z (Undo).</summary>
    public bool AreShortcutsEnabled { get; set; } = true;

    /// <summary>Optional maximum height for the code area (infinity shows all lines without vertical scroll).</summary>
    public float MaxCodeHeight { get; set; } = float.PositiveInfinity;

    /// <summary>Initial diff layout mode (<see cref="CodeSuggestionDiffViewMode.Unified"/> or <see cref="CodeSuggestionDiffViewMode.Split"/>).</summary>
    public CodeSuggestionDiffViewMode DiffViewMode
    {
        get => _diffViewMode;
        set
        {
            if (_diffViewMode == value) return;
            _diffViewMode = value;
            if (_rt is not null)
            {
                _rt.ViewEngine.ViewMode = value;
            }
            if (_initialized)
            {
                ReflowCode();
                SyncAllImperative();
            }
        }
    }

    /// <summary>Shows the Unified / Split diff mode toggle button in the header.</summary>
    public bool ShowViewModeToggle { get; set; } = true;

    /// <summary>Shows the Copy patched code button in the header.</summary>
    public bool ShowCopyButton { get; set; } = true;

    /// <summary>Localizable UI strings and screen-reader announcements.</summary>
    private CodeSuggestionLabels? _labelsOverride;
    [System.Diagnostics.CodeAnalysis.AllowNull]
    public CodeSuggestionLabels Labels
    {
        get => _labelsOverride ?? CodeSuggestionLabels.FromLocalization(ArcLocalization.ResolveManager(this));
        set { _labelsOverride = value; }
    }

    private CodeSuggestionLabels EffectiveLabels =>
        _labelsOverride ?? CodeSuggestionLabels.ResolveCached(ArcLocalization.ResolveManager(this));

    /// <summary>Optional motion level override (defaults to <see cref="ArcThemeState.MotionLevel"/>).</summary>
    public ArcMotionLevel? MotionLevelOverride { get; set; }

    /// <summary>When true, internal animations and simulation beats advance exclusively via <see cref="Advance"/>.</summary>
    public bool UsesManualTime { get; set; }

    /// <summary>Legacy callback invoked when a hunk decision changes.</summary>
    public Action<CodeSuggestionHunk, CodeSuggestionDecision>? OnDecision { get; set; }

    /// <summary>Official callback invoked with the hunk, decision, and patched file text.</summary>
    public Action<CodeSuggestionDecisionEvent>? OnDecisionMade { get; set; }

    /// <summary>Official callback invoked once every hunk has been decided.</summary>
    public Action<CodeSuggestionResolvedEvent>? OnResolved { get; set; }

    /// <summary>Invoked when Stop is pressed during Thinking or Streaming.</summary>
    public Action? OnStop { get; set; }

    /// <summary>Invoked when Regenerate or Retry is pressed.</summary>
    public Action? OnRegenerate { get; set; }

    /// <summary>Invoked when the patched code is copied.</summary>
    public Action<string>? OnCopy { get; set; }

    /// <summary>Invoked once mounted with this component instance (useful for imperative control and tests).</summary>
    public Action<CodeSuggestion>? OnReady { get; set; }

    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    // ---- Public Inspection & Control API ----

    /// <summary>How many hunks are currently awaiting a decision (0 unless <see cref="EffectiveStatus"/> is Ready).</summary>
    public int PendingCount => _pendingCount;

    /// <summary>The effective lifecycle status currently shown.</summary>
    public CodeSuggestionStatus EffectiveStatus => Status ?? (UsesSample ? _sampleStatus : _internalStatus);

    /// <summary>Whether this card is playing <see cref="Simulation"/>.</summary>
    public bool UsesSample => Code is null && Hunks is null && Simulation is not null;

    /// <summary>The current decision for hunk <paramref name="id"/>.</summary>
    public CodeSuggestionDecision GetDecision(string id) =>
        _decisions.TryGetValue(id, out var d) ? d : CodeSuggestionDecision.Pending;

    /// <summary>The file as it currently stands: accepted hunks applied, pending and rejected hunks left original.</summary>
    public string GetCode() =>
        CodeSuggestionDiff.Apply(_lines, _spans, span => GetDecision(span.Id) == CodeSuggestionDecision.Accepted);

    /// <summary>Accepts the pending hunk with <paramref name="id"/>.</summary>
    public bool Accept(string id) => DecideOne(id, CodeSuggestionDecision.Accepted);

    /// <summary>Rejects the pending hunk with <paramref name="id"/>.</summary>
    public bool Reject(string id) => DecideOne(id, CodeSuggestionDecision.Rejected);

    /// <summary>Reopens a previously accepted or rejected hunk back to <see cref="CodeSuggestionDecision.Pending"/>.</summary>
    public bool Undo(string id)
    {
        if (EffectiveStatus != CodeSuggestionStatus.Ready) return false;
        if (GetDecision(id) == CodeSuggestionDecision.Pending) return false;
        var span = FindSpan(id);
        if (span is null) return false;

        _decisions[id] = CodeSuggestionDecision.Pending;
        _resolvedRaised = false;
        RemoveFromHistory(id);
        if (_hunksById.TryGetValue(id, out var hv))
        {
            hv.Decision = CodeSuggestionDecision.Pending;
        }

        Sync(animate: true);
        OnDecision?.Invoke(span.Hunk, CodeSuggestionDecision.Pending);
        OnDecisionMade?.Invoke(new CodeSuggestionDecisionEvent(span.Hunk, CodeSuggestionDecision.Pending, GetCode()));
        Announce(EffectiveLabels.UndoneAnnouncement(SummaryOf(span)));
        return true;
    }

    /// <summary>Reopens the most recently decided hunk back to <see cref="CodeSuggestionDecision.Pending"/>.</summary>
    public bool UndoLast()
    {
        for (int i = _decisionHistory.Count - 1; i >= 0; i--)
        {
            string id = _decisionHistory[i];
            if (GetDecision(id) != CodeSuggestionDecision.Pending)
            {
                return Undo(id);
            }
        }
        return false;
    }

    /// <summary>Accepts every pending hunk; returns how many were accepted.</summary>
    public int AcceptAll() => DecideAll(CodeSuggestionDecision.Accepted);

    /// <summary>Rejects every pending hunk; returns how many were rejected.</summary>
    public int RejectAll() => DecideAll(CodeSuggestionDecision.Rejected);

    /// <summary>Stops an active Thinking/Streaming simulation or invokes <see cref="OnStop"/>.</summary>
    public void Stop()
    {
        HandOver();
        if (UsesSample)
        {
            StopSample();
            return;
        }
        if (_regenPending)
        {
            _regenPending = false;
            _internalStatus = CodeSuggestionStatus.Ready;
            Sync(animate: true);
        }
        OnStop?.Invoke();
    }

    /// <summary>Triggers Regenerate / Retry (restarts simulation when active, or runs regeneration flow).</summary>
    public void Regenerate()
    {
        if (UsesSample)
        {
            StartSimulationRun();
            if (InlineReview) HandOver();
            OnRegenerate?.Invoke();
            return;
        }

        ClearDecisions();
        _internalStatus = CodeSuggestionStatus.Thinking;
        _regenPending = true;
        _regenClock = 0.0;
        Sync(animate: true);
        AnnounceStatus();
        OnRegenerate?.Invoke();

        if (EffectiveMotionLevel != ArcMotionLevel.Full && !UsesManualTime && Root?.Clock is null)
        {
            _regenPending = false;
            _internalStatus = CodeSuggestionStatus.Ready;
            Sync(animate: false);
            return;
        }
        EnsureClock();
    }

    /// <summary>Copies the current patched code (<see cref="GetCode"/>) and triggers the Copy → Check morph.</summary>
    public void CopyCode()
    {
        string code = GetCode();
        _lastCopiedCode = code;
        if (Root?.Input.Clipboard is { } clipboard)
        {
            _ = clipboard.SetTextAsync(code);
        }
        _copyEngine.TriggerCopied(EffectiveMotionLevel);
        InvalidateCopySurface();
        SyncCopyAria();
        OnCopy?.Invoke(code);
        EnsureClock();
    }

    /// <summary>Switches between <see cref="CodeSuggestionDiffViewMode.Unified"/> and <see cref="CodeSuggestionDiffViewMode.Split"/>.</summary>
    public void SetDiffViewMode(CodeSuggestionDiffViewMode mode)
    {
        if (_diffViewMode == mode) return;
        _diffViewMode = mode;
        _viewEngine.ViewMode = mode;
        if (_initialized)
        {
            ReflowCode();
            SyncAllImperative();
        }
    }

    /// <summary>Deterministically advances all animations and simulation timers by <paramref name="seconds"/>.</summary>
    public void Advance(double seconds)
    {
        if (seconds <= 0.0) return;
        const double maxStep = 1.0 / 30.0;
        double remaining = seconds;
        while (remaining > 1e-6)
        {
            double step = Math.Min(remaining, maxStep);
            Step(step);
            remaining -= step;
        }
    }

    // ---- Internal Inspection Properties (tests) ----
    internal int BuildCount => _buildCount;
    internal bool IsClockActive => _frameTimer is not null;
    internal int ViewPaintCount => _viewEngine.PaintCount;
    internal int StatusPaintCount => _statusEngine.PaintCount;
    internal int CopyPaintCount => _copyEngine.PaintCount;
    internal int CachedLayoutCount => _viewEngine.CachedLayoutCount;
    internal int RunCount => _runCount;
    internal bool PersonInControl => _personInControl;
    internal bool IsCompact => _isCompact;
    internal bool IsNarrow => _isNarrow;
    internal string? LastAnnouncement => _lastAnnouncement;
    internal string? LastCopiedCode => _lastCopiedCode;
    internal IReadOnlyList<CodeSuggestionRow> Rows => _viewEngine.Rows;
    internal IReadOnlyList<CodeSuggestionHunkVisual> HunkVisuals => _viewEngine.Hunks;
    internal CodeSuggestionStatusState CurrentStatusState => _statusEngine.Current;
    internal int AddedCount => _countsEngine.Added;
    internal int RemovedCount => _countsEngine.Removed;
    internal string EffectiveFileName => UsesSample && !string.IsNullOrEmpty(Simulation?.FileName) ? Simulation!.FileName! : FileName;
    internal string? EffectiveFilePath => UsesSample && Simulation?.FilePath is not null ? Simulation.FilePath : FilePath;
    internal string EffectiveInstruction => UsesSample && !string.IsNullOrEmpty(Simulation?.Instruction) ? Simulation!.Instruction! : Instruction;
    internal string? EffectiveModelName => UsesSample && Simulation?.ModelName is not null ? Simulation.ModelName : ModelName;

    internal string AccessibleCode()
    {
        var labels = EffectiveLabels;
        var sb = new StringBuilder();
        var rows = _viewEngine.Rows;
        for (int i = 0; i < rows.Count; i++)
        {
            var row = rows[i];
            if (row.OpenTarget <= 0.0) continue;
            bool pending = row.Hunk is null || row.Hunk.Decision == CodeSuggestionDecision.Pending;
            if (sb.Length > 0) sb.Append('\n');
            if (pending && row.Kind == CodeSuggestionRowKind.Removed)
            {
                sb.Append(labels.Removed).Append(' ');
            }
            else if (pending && row.Kind == CodeSuggestionRowKind.Added)
            {
                sb.Append(labels.Added).Append(' ');
            }
            sb.Append(row.Text);
        }
        return sb.ToString();
    }

    private ArcMotionLevel EffectiveMotionLevel => MotionLevelOverride ?? ArcThemeManager.Current.MotionLevel;
    private bool InlineReview => UsesSample && Simulation?.InlineReview == true;
    private bool Quiet => UsesSample && !_personInControl;

    public CodeSuggestion()
    {
    }

    // ---- Lifecycle ----

    protected override void OnMount()
    {
        base.OnMount();
        SubscribeTheme();
        SubscribeSimulation();

        _viewEngine.ViewMode = _diffViewMode;
        _initialized = true;

        if (UsesSample)
        {
            StartSimulationRun();
        }
        else
        {
            Sync(animate: false);
        }

        OnReady?.Invoke(this);
    }

    protected override void OnUnmount()
    {
        StopClock();
        UnsubscribeTheme();
        UnsubscribeSimulation();
        _initialized = false;
        base.OnUnmount();
    }

    private void SubscribeTheme()
    {
        if (_themeSubscribed) return;
        ArcThemeManager.Changed += _onThemeChanged;
        _themeSubscribed = true;
    }

    private void UnsubscribeTheme()
    {
        if (!_themeSubscribed) return;
        ArcThemeManager.Changed -= _onThemeChanged;
        _themeSubscribed = false;
    }

    private void SubscribeSimulation()
    {
        if (ReferenceEquals(_subscribedSimulation, Simulation)) return;
        UnsubscribeSimulation();
        if (Simulation is { } sim)
        {
            sim.RestartRequested += OnSimulationRestart;
            _subscribedSimulation = sim;
        }
    }

    private void UnsubscribeSimulation()
    {
        if (_subscribedSimulation is { } sim)
        {
            sim.RestartRequested -= OnSimulationRestart;
            _subscribedSimulation = null;
        }
    }

    private void OnSimulationRestart(object? sender, EventArgs e)
    {
        if (UsesSample && _initialized)
        {
            StartSimulationRun();
        }
    }

    private void HandleThemeChanged(ArcThemeState _)
    {
        if (!IsMounted) return;
        if (InlineReview)
        {
            _codeAreaRef.Current?.Parent?.SetStyleOverride("background-color", ArcSpecialAiParts.CssColor(SurfaceTokens.Background));
        }
        InvalidateAllSurfaces();
        if (EffectiveMotionLevel != ArcMotionLevel.Full && _viewEngine.IsAnimating)
        {
            _viewEngine.Step(0.0, EffectiveMotionLevel);
            SyncBarsImperative();
        }
    }

    // ---- Core Sync (Rows, Spans, Targets, Line Numbers, Counts, Bars, Footer) ----

    private void Sync(bool animate)
    {
        var status = EffectiveStatus;
        bool showsHunks = status is CodeSuggestionStatus.Streaming or CodeSuggestionStatus.Ready;

        ResolveSourceLinesAndSpans(showsHunks, out _lines, out _spans);

        int pending = 0;
        for (int i = 0; i < _spans.Count; i++)
        {
            if (GetDecision(_spans[i].Id) == CodeSuggestionDecision.Pending)
            {
                pending++;
            }
        }
        _pendingCount = status == CodeSuggestionStatus.Ready ? pending : 0;

        bool fullMotion = EffectiveMotionLevel == ArcMotionLevel.Full;
        bool shouldAnimate = animate && _initialized && fullMotion && status != CodeSuggestionStatus.Thinking;
        bool streaming = status == CodeSuggestionStatus.Streaming;

        _statusEngine.InlineReview = _countsEngine.InlineReview = _viewEngine.InlineReview = InlineReview;
        _viewEngine.Language = CodeSuggestionDiff.LanguageOf(EffectiveFileName);
        _viewEngine.IsNarrow = _isNarrow;
        _viewEngine.ViewMode = _diffViewMode;

        var rows = _viewEngine.Rows;
        rows.Clear();
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var hv in _hunksById.Values)
        {
            hv.IsShown = false;
        }

        int cursor = 0;
        for (int s = 0; s < _spans.Count; s++)
        {
            var span = _spans[s];
            for (; cursor < span.Start && cursor < _lines.Length; cursor++)
            {
                rows.Add(GetOrCreateOriginalRow(cursor, CodeSuggestionRowKind.Context, null, seen));
            }
            var hv = GetOrCreateHunkVisual(span, s + 1);
            for (int r = span.Start; r < span.End && r < _lines.Length; r++)
            {
                rows.Add(GetOrCreateOriginalRow(r, CodeSuggestionRowKind.Removed, hv, seen));
            }
            for (int k = 0; k < span.Insert.Count; k++)
            {
                rows.Add(GetOrCreateAddedRow(span, hv, k, shouldAnimate && streaming, seen));
            }
            hv.BarAfter = rows.Count;
            cursor = span.End;
        }
        for (; cursor < _lines.Length; cursor++)
        {
            rows.Add(GetOrCreateOriginalRow(cursor, CodeSuggestionRowKind.Context, null, seen));
        }

        // Prune removed rows & hunks
        if (_rowsByKey.Count > seen.Count)
        {
            var staleRows = new List<string>();
            foreach (var key in _rowsByKey.Keys)
            {
                if (!seen.Contains(key)) staleRows.Add(key);
            }
            for (int i = 0; i < staleRows.Count; i++) _rowsByKey.Remove(staleRows[i]);
        }

        var hunksList = _viewEngine.Hunks;
        hunksList.Clear();
        var staleHunks = new List<string>();
        foreach (var kvp in _hunksById)
        {
            if (kvp.Value.IsShown)
            {
                hunksList.Add(kvp.Value);
            }
            else
            {
                staleHunks.Add(kvp.Key);
            }
        }
        for (int i = 0; i < staleHunks.Count; i++) _hunksById.Remove(staleHunks[i]);
        hunksList.Sort(static (a, b) => a.BarAfter != b.BarAfter ? a.BarAfter.CompareTo(b.BarAfter) : a.Span.Start.CompareTo(b.Span.Start));

        NumberRows();

        for (int i = 0; i < rows.Count; i++)
        {
            ApplyRowTargets(rows[i], shouldAnimate);
        }
        for (int i = 0; i < hunksList.Count; i++)
        {
            var hv = hunksList[i];
            double barTarget = status == CodeSuggestionStatus.Ready && hv.Decision == CodeSuggestionDecision.Pending ? 1.0 : 0.0;
            hv.SetBarTarget(barTarget, shouldAnimate);
        }

        ReflowCode();
        UpdateCounts();
        UpdateStatusEngine(shouldAnimate);
        SyncAllImperative();
        EnsureClock();
    }

    private void ResolveSourceLinesAndSpans(bool showsHunks, out string[] lines, out List<CodeSuggestionSpan> spans)
    {
        if (UsesSample)
        {
            lines = CodeSuggestionDiff.SplitLines(Simulation!.Code);
            spans = showsHunks ? CodeSuggestionDiff.Normalize(_sampleHunks, lines.Length) : [];
            return;
        }

        if (Code is not null)
        {
            lines = CodeSuggestionDiff.SplitLines(Code);
            spans = showsHunks && Hunks is { Count: > 0 } ? CodeSuggestionDiff.Normalize(Hunks, lines.Length) : [];
            return;
        }

        if (Hunks is { Count: > 0 } userHunks)
        {
            var (synthLines, synthSpans) = CodeSuggestionDiff.SynthesizeFromLegacyHunks(userHunks);
            lines = synthLines;
            spans = showsHunks ? synthSpans : [];
            return;
        }

        // Default built-in C# RetryPolicy sample (immediate Ready state for 100% backward compatibility)
        var def = CodeSuggestionSimulation.RetryPolicy;
        lines = CodeSuggestionDiff.SplitLines(def.Code);
        spans = showsHunks && def.Hunks is not null ? CodeSuggestionDiff.Normalize(def.Hunks, lines.Length) : [];
    }

    private CodeSuggestionRow GetOrCreateOriginalRow(int line, CodeSuggestionRowKind kind, CodeSuggestionHunkVisual? hunk, HashSet<string> seen)
    {
        string key = "o" + line.ToString(CultureInfo.InvariantCulture);
        seen.Add(key);
        if (!_rowsByKey.TryGetValue(key, out var row))
        {
            row = new CodeSuggestionRow(key);
            row.JumpOpen(1.0);
            row.FadeTween.Jump(1.0);
            row.TintTween.Jump(0.0);
            row.OpenTarget = 1.0;
            row.TintTarget = 0.0;
            _rowsByKey[key] = row;
        }
        row.Kind = kind;
        row.Text = _lines[line];
        row.OriginalLine = line;
        row.ProposedLine = -1;
        row.Hunk = hunk;
        return row;
    }

    private CodeSuggestionRow GetOrCreateAddedRow(CodeSuggestionSpan span, CodeSuggestionHunkVisual hunk, int index, bool streams, HashSet<string> seen)
    {
        string key = "a" + span.Id + "\u0001" + index.ToString(CultureInfo.InvariantCulture);
        seen.Add(key);
        if (!_rowsByKey.TryGetValue(key, out var row))
        {
            row = new CodeSuggestionRow(key);
            row.TintTween.Jump(1.0);
            row.TintTarget = 1.0;
            row.OpenTarget = 1.0;
            if (streams)
            {
                row.JumpOpen(0.0);
                row.FadeTween.Jump(0.0);
                row.AnimateOpenTween(1.0, CodeSuggestionToken.LineOpenSeconds);
                row.FadeTween.AnimateTo(1.0, CodeSuggestionToken.LineOpenSeconds);
            }
            else
            {
                row.JumpOpen(1.0);
                row.FadeTween.Jump(1.0);
            }
            _rowsByKey[key] = row;
        }
        row.Kind = CodeSuggestionRowKind.Added;
        row.Text = span.Insert[index] ?? string.Empty;
        row.OriginalLine = -1;
        row.ProposedLine = index;
        row.Hunk = hunk;
        return row;
    }

    private CodeSuggestionHunkVisual GetOrCreateHunkVisual(CodeSuggestionSpan span, int number)
    {
        if (!_hunksById.TryGetValue(span.Id, out var hv))
        {
            hv = new CodeSuggestionHunkVisual(span.Id);
            _hunksById[span.Id] = hv;
        }
        hv.Span = span;
        hv.Number = number;
        hv.Decision = GetDecision(span.Id);
        hv.IsShown = true;
        return hv;
    }

    /// <summary>Exact TKCode.Arc row open &amp; tint targets for each (Kind, Decision) pair.</summary>
    internal static (double Open, double Tint) TargetOf(CodeSuggestionRowKind kind, CodeSuggestionDecision decision) => kind switch
    {
        CodeSuggestionRowKind.Removed => decision switch
        {
            CodeSuggestionDecision.Accepted => (0.0, 1.0),
            CodeSuggestionDecision.Rejected => (1.0, 0.0),
            _ => (1.0, 1.0),
        },
        CodeSuggestionRowKind.Added => decision switch
        {
            CodeSuggestionDecision.Accepted => (1.0, 0.0),
            CodeSuggestionDecision.Rejected => (0.0, 1.0),
            _ => (1.0, 1.0),
        },
        _ => (1.0, 0.0),
    };

    private static void ApplyRowTargets(CodeSuggestionRow row, bool animate)
    {
        var (open, tint) = TargetOf(row.Kind, row.Hunk?.Decision ?? CodeSuggestionDecision.Pending);
        if (Math.Abs(open - row.OpenTarget) > 0.0005)
        {
            row.OpenTarget = open;
            if (animate)
            {
                row.AnimateOpenSpring(open);
            }
            else
            {
                row.JumpOpen(open);
                row.FadeTween.Jump(1.0);
            }
        }
        else if (!animate && !row.IsAnimating && Math.Abs(row.OpenValue - open) > 0.001)
        {
            row.JumpOpen(open);
        }

        if (Math.Abs(tint - row.TintTarget) > 0.0005)
        {
            row.TintTarget = tint;
            if (animate)
            {
                row.TintTween.AnimateTo(tint, CodeSuggestionToken.TintSeconds);
            }
            else
            {
                row.TintTween.Jump(tint);
            }
        }
    }

    private void NumberRows()
    {
        int number = 1;
        var rows = _viewEngine.Rows;
        for (int i = 0; i < rows.Count; i++)
        {
            var row = rows[i];
            var decision = row.Hunk?.Decision ?? CodeSuggestionDecision.Pending;
            bool inFile = row.Kind switch
            {
                CodeSuggestionRowKind.Removed => InlineReview ? decision == CodeSuggestionDecision.Rejected : decision != CodeSuggestionDecision.Accepted,
                CodeSuggestionRowKind.Added => InlineReview ? decision != CodeSuggestionDecision.Rejected : decision == CodeSuggestionDecision.Accepted,
                _ => true,
            };
            if (inFile)
            {
                row.Number = number.ToString(CultureInfo.InvariantCulture);
                number++;
            }
            else if (InlineReview || (row.Kind == CodeSuggestionRowKind.Added && decision == CodeSuggestionDecision.Pending))
            {
                row.Number = null;
            }
        }
    }

    // ---- Review Decisions ----

    private void ClearDecisions()
    {
        _decisions.Clear();
        _decisionHistory.Clear();
        _resolvedRaised = false;
    }

    private CodeSuggestionSpan? FindSpan(string id)
    {
        for (int i = 0; i < _spans.Count; i++)
        {
            if (string.Equals(_spans[i].Id, id, StringComparison.Ordinal)) return _spans[i];
        }
        return null;
    }

    private bool RecordDecision(string id, CodeSuggestionDecision decision)
    {
        if (decision == CodeSuggestionDecision.Pending || EffectiveStatus != CodeSuggestionStatus.Ready
            || GetDecision(id) != CodeSuggestionDecision.Pending || FindSpan(id) is null)
        {
            return false;
        }
        _decisions[id] = decision;
        RemoveFromHistory(id);
        _decisionHistory.Add(id);
        if (_hunksById.TryGetValue(id, out var hv))
        {
            hv.Decision = decision;
        }
        return true;
    }

    private void RemoveFromHistory(string id)
    {
        for (int i = _decisionHistory.Count - 1; i >= 0; i--)
        {
            if (string.Equals(_decisionHistory[i], id, StringComparison.Ordinal))
            {
                _decisionHistory.RemoveAt(i);
            }
        }
    }

    private bool DecideOne(string id, CodeSuggestionDecision decision)
    {
        if (!RecordDecision(id, decision)) return false;
        var span = FindSpan(id)!;
        Sync(animate: true);

        string code = GetCode();
        OnDecision?.Invoke(span.Hunk, decision);
        OnDecisionMade?.Invoke(new CodeSuggestionDecisionEvent(span.Hunk, decision, code));

        var labels = EffectiveLabels;
        string summary = SummaryOf(span);
        string said = decision == CodeSuggestionDecision.Accepted
            ? labels.AcceptedAnnouncement(summary)
            : labels.RejectedAnnouncement(summary);
        Announce(said + " " + (_pendingCount > 0 ? labels.ToReview(_pendingCount) : ResultText()));

        ResolveIfDone();
        return true;
    }

    private int DecideAll(CodeSuggestionDecision decision)
    {
        if (EffectiveStatus != CodeSuggestionStatus.Ready) return 0;

        var decided = new List<CodeSuggestionSpan>(_spans.Count);
        for (int i = 0; i < _spans.Count; i++)
        {
            var span = _spans[i];
            if (RecordDecision(span.Id, decision))
            {
                decided.Add(span);
            }
        }
        if (decided.Count == 0) return 0;

        Sync(animate: true);

        var accepted = new HashSet<string>(StringComparer.Ordinal);
        for (int i = 0; i < _spans.Count; i++)
        {
            var s = _spans[i];
            if (GetDecision(s.Id) == CodeSuggestionDecision.Accepted && !decided.Contains(s))
            {
                accepted.Add(s.Id);
            }
        }
        for (int i = 0; i < decided.Count; i++)
        {
            var span = decided[i];
            if (decision == CodeSuggestionDecision.Accepted)
            {
                accepted.Add(span.Id);
            }
            string code = CodeSuggestionDiff.Apply(_lines, _spans, s => accepted.Contains(s.Id));
            OnDecision?.Invoke(span.Hunk, decision);
            OnDecisionMade?.Invoke(new CodeSuggestionDecisionEvent(span.Hunk, decision, code));
        }

        Announce(ResultText());
        ResolveIfDone();
        return decided.Count;
    }

    private void ResolveIfDone()
    {
        if (_resolvedRaised || _spans.Count == 0) return;
        for (int i = 0; i < _spans.Count; i++)
        {
            if (GetDecision(_spans[i].Id) == CodeSuggestionDecision.Pending) return;
        }
        _resolvedRaised = true;

        var accepted = new List<string>();
        var rejected = new List<string>();
        for (int i = 0; i < _spans.Count; i++)
        {
            var id = _spans[i].Id;
            if (GetDecision(id) == CodeSuggestionDecision.Accepted) accepted.Add(id);
            else rejected.Add(id);
        }

        if (UsesSample)
        {
            Announce(ResultText() + " " + EffectiveLabels.Simulated);
        }
        OnResolved?.Invoke(new CodeSuggestionResolvedEvent(GetCode(), accepted, rejected));

        if (UsesSample && AutoPlay && !_personInControl && EffectiveMotionLevel == ArcMotionLevel.Full)
        {
            _simStage = SimStage.AutoReplayWait;
            _simClock = 0.0;
            EnsureClock();
        }
    }

    private string SummaryOf(CodeSuggestionSpan span)
    {
        if (!string.IsNullOrWhiteSpace(span.Hunk.Summary)) return span.Hunk.Summary;
        int idx = _spans.IndexOf(span);
        return EffectiveLabels.Change(idx >= 0 ? idx + 1 : 1);
    }

    private string ResultText()
    {
        var labels = EffectiveLabels;
        int total = _spans.Count;
        int accepted = 0;
        for (int i = 0; i < _spans.Count; i++)
        {
            if (GetDecision(_spans[i].Id) == CodeSuggestionDecision.Accepted) accepted++;
        }
        string text = total == 0
            ? labels.NoChanges
            : accepted > 0
                ? labels.Applied(accepted, total)
                : labels.RejectedAll(total);
        return text.EndsWith('.') ? text : text + ".";
    }

    // ---- Simulation Runner (1:1 TKCode.Arc CodeSuggestion.Sample.cs) ----

    internal void StartSimulationRun()
    {
        if (!UsesSample) return;
        _simStage = SimStage.Idle;
        _simClock = 0.0;
        _runCount++;
        _personInControl = false;
        ClearDecisions();

        _sampleScript = Simulation!.CopyHunks();
        _viewEngine.ScrollX = 0;
        if (_runCount == 1 && Simulation.FailFirstRun)
        {
            _sampleHunks = [];
            _sampleStatus = CodeSuggestionStatus.Error;
            Sync(animate: false);
            AnnounceStatus();
            return;
        }
        if (_sampleScript.Count == 0 || EffectiveMotionLevel != ArcMotionLevel.Full)
        {
            _sampleHunks = Simulation!.CopyHunks();
            _sampleStatus = CodeSuggestionStatus.Ready;
            Sync(animate: false);
            return;
        }

        _sampleHunks = [];
        _sampleStatus = CodeSuggestionStatus.Thinking;
        _simStage = SimStage.Thinking;
        _simClock = 0.0;
        Sync(animate: false);
        AnnounceStatus();
        EnsureClock();
    }

    private void StopSample()
    {
        var status = _sampleStatus;
        if (status is not (CodeSuggestionStatus.Thinking or CodeSuggestionStatus.Streaming)) return;

        _simStage = SimStage.Idle;
        _simClock = 0.0;

        if (status == CodeSuggestionStatus.Streaming && _sampleHunks.Count > 0 && _streamHunk < _sampleScript.Count
            && _sampleHunks[^1].Insert.Count < _sampleScript[_streamHunk].Insert.Count)
        {
            _sampleHunks.RemoveAt(_sampleHunks.Count - 1);
        }

        _sampleStatus = CodeSuggestionStatus.Ready;
        Sync(animate: true);
        AnnounceStatus();
    }

    private void HandOver()
    {
        if (!UsesSample || _personInControl) return;
        _personInControl = true;
        if (_simStage is SimStage.AutoReviewWait or SimStage.AutoReplayWait)
        {
            _simStage = SimStage.Idle;
            _simClock = 0.0;
        }
    }

    private void StepSimulation(double dt)
    {
        if (_regenPending)
        {
            _regenClock += dt;
            if (_regenClock >= 0.75)
            {
                _regenPending = false;
                _internalStatus = CodeSuggestionStatus.Ready;
                Sync(animate: true);
                AnnounceStatus();
            }
        }

        if (!UsesSample || _simStage == SimStage.Idle) return;

        _simClock += dt;
        switch (_simStage)
        {
            case SimStage.Thinking:
                double reading = InlineReview ? .82 : CodeSuggestionToken.SampleThinkingSeconds;
                if (_simClock >= reading)
                {
                    _simClock = InlineReview ? _simClock - reading : 0;
                    _streamHunk = 0;
                    _streamLine = 0;
                    _sampleStatus = CodeSuggestionStatus.Streaming;
                    AnnounceStatus();
                    OpenNextSimulationHunk();
                }
                break;

            case SimStage.OpeningHunk:
                // The first insert starts promptly. Later blocks hold on the
                // removed line before streaming its replacement.
                double opening = InlineReview ? _streamHunk == 0 ? .070 : .190 : CodeSuggestionToken.SampleHunkIntervalSeconds;
                if (_simClock >= opening)
                {
                    _simClock = InlineReview ? _simClock - opening : 0;
                    _simStage = SimStage.StreamingLines;
                    StreamNextSimulationLine();
                }
                break;

            case SimStage.StreamingLines:
                double interval = InlineReview
                    ? _streamLine == _sampleScript[_streamHunk].Insert.Count ? .148 : .043
                    : CodeSuggestionToken.SampleLineIntervalSeconds;
                if (_simClock >= interval)
                {
                    _simClock -= interval;
                    StreamNextSimulationLine();
                }
                break;

            case SimStage.AutoReviewWait:
                if (_personInControl || !AutoPlay || EffectiveMotionLevel != ArcMotionLevel.Full)
                {
                    _simStage = SimStage.Idle;
                    break;
                }
                double threshold = _decisionHistory.Count == 0
                    ? CodeSuggestionToken.SampleFirstDecisionSeconds
                    : CodeSuggestionToken.SampleDecisionIntervalSeconds;
                if (InlineReview)
                {
                    threshold = _decisionHistory.Count > 0 ? .84 : _runCount % 2 == 0 ? 1.68 : 1.48;
                }
                if (_simClock >= threshold)
                {
                    _simClock = 0.0;
                    PerformAutoReviewStep();
                }
                break;

            case SimStage.AutoReplayWait:
                if (_personInControl || !AutoPlay || EffectiveMotionLevel != ArcMotionLevel.Full)
                {
                    _simStage = SimStage.Idle;
                    break;
                }
                if (_simClock >= CodeSuggestionToken.SampleReplaySeconds)
                {
                    StartSimulationRun();
                }
                break;
        }
    }

    private void OpenNextSimulationHunk()
    {
        if (_streamHunk >= _sampleScript.Count)
        {
            _simStage = AutoPlay && !_personInControl && EffectiveMotionLevel == ArcMotionLevel.Full && _sampleScript.Count > 0
                ? SimStage.AutoReviewWait
                : SimStage.Idle;
            _simClock = 0.0;
            _sampleStatus = CodeSuggestionStatus.Ready;
            Sync(animate: true);
            AnnounceStatus();
            return;
        }

        var source = _sampleScript[_streamHunk];
        _sampleHunks.Add(new CodeSuggestionHunk(source.Id, source.Start, source.EffectiveRemove)
        {
            Summary = source.Summary,
        });
        _streamLine = 0;
        _simStage = SimStage.OpeningHunk;
        if (!InlineReview) _simClock = 0.0;
        Sync(animate: true);
    }

    private void StreamNextSimulationLine()
    {
        if (_streamHunk >= _sampleScript.Count)
        {
            OpenNextSimulationHunk();
            return;
        }
        var source = _sampleScript[_streamHunk];
        if (_streamLine < source.Insert.Count)
        {
            _sampleHunks[^1] = _sampleHunks[^1].WithAppendedLine(source.Insert[_streamLine++]);
            Sync(animate: true);
            return;
        }
        _streamHunk++;
        OpenNextSimulationHunk();
    }

    private void PerformAutoReviewStep()
    {
        if (EffectiveStatus != CodeSuggestionStatus.Ready || _pendingCount == 0)
        {
            _simStage = SimStage.Idle;
            return;
        }
        if (_runCount % 2 == 0)
        {
            AcceptAll();
            return;
        }
        for (int i = 0; i < _spans.Count; i++)
        {
            if (GetDecision(_spans[i].Id) == CodeSuggestionDecision.Pending)
            {
                var choices = Simulation?.Review;
                var decision = choices is not null && i < choices.Count ? choices[i]
                    : i % 2 == 0 ? CodeSuggestionDecision.Accepted : CodeSuggestionDecision.Rejected;
                if (decision == CodeSuggestionDecision.Pending) HandOver();
                else DecideOne(_spans[i].Id, decision);
                break;
            }
        }
        if (_pendingCount == 0 && _simStage != SimStage.AutoReplayWait)
        {
            _simStage = SimStage.Idle;
        }
    }

    // ---- Clock Loop (single UIClock timer, 0 idle timers when settled) ----

    private bool NeedsClock()
    {
        if (UsesManualTime) return false;
        var level = EffectiveMotionLevel;
        return _viewEngine.IsAnimating
            || _statusEngine.IsAnimating(level)
            || _copyEngine.IsAnimating(level)
            || _regenPending
            || (UsesSample && _simStage != SimStage.Idle);
    }

    private void EnsureClock()
    {
        if (!IsMounted || _frameTimer is not null || !NeedsClock()) return;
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

    private void OnClockFrame()
    {
        _frameTimer = null;
        if (!IsMounted) return;

        if (DemoViewport.Enabled && UsesSample && !_regenPending &&
            (_viewport ??= new(_rootRef, EnsureClock)).WaitIfHidden(Root))
            return;

        double dt = 0.016;
        if (Root?.Clock is { } clock)
        {
            var now = clock.Now;
            if (_hasClock)
            {
                dt = Math.Clamp((now - _lastClock).TotalSeconds, 0.001, 0.1);
            }
            _lastClock = now;
            _hasClock = true;
        }

        if (!UsesManualTime)
        {
            Step(dt);
        }

        if (NeedsClock() && Root?.Clock is { } nextClock)
        {
            if (_frameTimer is null)
            {
                _frameTimer = nextClock.Schedule(s_frameInterval, _stepFrameAction);
            }
        }
        else if (_frameTimer is null)
        {
            _hasClock = false;
        }
    }

    private void Step(double dt)
    {
        var level = EffectiveMotionLevel;
        StepSimulation(dt);

        bool viewMoved = _viewEngine.Step(dt, level);
        bool statusMoved = _statusEngine.Step(dt, level);
        bool copyMoved = _copyEngine.Step(dt, level);

        if (viewMoved)
        {
            SyncCodeSurfaceHeight();
            SyncBarsImperative();
            InvalidateCodeSurface();
        }
        if (statusMoved)
        {
            InvalidateStatusSurface();
        }
        if (copyMoved)
        {
            InvalidateCopySurface();
            SyncCopyAria();
        }
    }

    // ---- Imperative DOM Updates (0 DOM rebuilds) ----

    private void UpdateCounts()
    {
        var (added, removed) = CodeSuggestionDiff.Count(_spans, s => GetDecision(s.Id) != CodeSuggestionDecision.Rejected);
        if (_countsEngine.Update(added, removed))
        {
            (_countsSurfaceRef.Current as DrawingSurfaceElement)?.InvalidateLayout();
            InvalidateCountsSurface();
        }
        if (_countsSurfaceRef.Current is { } el)
        {
            el.SetAttributeOverride("aria-label", EffectiveLabels.Counts(added, removed));
        }
    }

    private void UpdateStatusEngine(bool animate)
    {
        var status = EffectiveStatus;
        var labels = EffectiveLabels;
        int total = _spans.Count;
        int accepted = 0;
        for (int i = 0; i < total; i++)
        {
            if (GetDecision(_spans[i].Id) == CodeSuggestionDecision.Accepted) accepted++;
        }

        CodeSuggestionStatusState next = status switch
        {
            CodeSuggestionStatus.Thinking => new(CodeSuggestionStatusIconKind.Spinner, labels.Reading(EffectiveFileName), Shimmers: true, IsError: false),
            CodeSuggestionStatus.Streaming => new(CodeSuggestionStatusIconKind.Spinner, labels.Writing, Shimmers: true, IsError: false),
            CodeSuggestionStatus.Error => new(CodeSuggestionStatusIconKind.Alert, ErrorText, Shimmers: false, IsError: true),
            _ when _pendingCount > 0 => new(InlineReview ? CodeSuggestionStatusIconKind.Review : CodeSuggestionStatusIconKind.Dot, labels.ToReview(_pendingCount), Shimmers: false, IsError: false),
            _ when total == 0 => new(CodeSuggestionStatusIconKind.Check, labels.NoChanges, Shimmers: false, IsError: false),
            _ when accepted > 0 => new(CodeSuggestionStatusIconKind.Check, labels.Applied(accepted, total), Shimmers: false, IsError: false),
            _ => new(CodeSuggestionStatusIconKind.Cross, labels.RejectedAll(total), Shimmers: false, IsError: false),
        };

        if (_statusEngine.Update(next, EffectiveMotionLevel, animate))
        {
            InvalidateStatusSurface();
        }
        if (_statusSurfaceRef.Current is { } el)
        {
            el.SetAttributeOverride("aria-label", next.Text);
        }
    }

    private void SyncAllImperative()
    {
        SyncRootAttributes();
        SyncCodeSurfaceHeight();
        SyncBarsImperative();
        SyncFooterActionsImperative();
        SyncResponsiveImperative();
        SyncViewToggleImperative();
        SyncCopyAria();
        InvalidateAllSurfaces();
    }

    private void SyncRootAttributes()
    {
        if (_rootRef.Current is not { } root) return;
        var status = EffectiveStatus;
        root.SetAttributeOverride("data-status", StatusAttribute(status));
        root.SetAttributeOverride("data-view-mode", _diffViewMode == CodeSuggestionDiffViewMode.Split ? "split" : "unified");
        root.SetAttributeOverride("data-pending", _pendingCount.ToString(CultureInfo.InvariantCulture));
        root.SetAttributeOverride("data-error", status == CodeSuggestionStatus.Error ? "true" : "false");
        root.SetAttributeOverride("data-compact", _isCompact ? "true" : "false");
        root.SetAttributeOverride("data-narrow", _isNarrow ? "true" : "false");
        if (_codeAreaRef.Current is { } area)
        {
            area.SetAttributeOverride("aria-label", EffectiveLabels.CodeName(EffectiveFileName));
        }
    }

    private void SyncCodeSurfaceHeight()
    {
        if (_codeSurfaceRef.Current is { } cs)
        {
            int nextH = (int)MathF.Ceiling(_viewEngine.TotalHeight);
            if (nextH != _lastAppliedCodeHeight)
            {
                _lastAppliedCodeHeight = nextH;
                cs.SetStyleOverride("height", FormattableString.Invariant($"{nextH}px"));
            }
        }
    }

    private void SyncBarsImperative()
    {
        var hunks = _viewEngine.Hunks;
        var labels = EffectiveLabels;

        for (int i = 0; i < _barPool.Count; i++)
        {
            var slot = _barPool[i];
            if (i < hunks.Count)
            {
                var hv = hunks[i];
                slot.BoundHunkId = hv.Id;
                float open = Math.Clamp((float)hv.BarOpen.Value, 0f, 1f);
                bool visible = open > 0.004f;
                bool interactive = hv.BarTarget > 0.5 && visible;
                bool first = !slot.HasSynced;

                bool hunkChanged = first || !string.Equals(slot.LastHunkId, hv.Id, StringComparison.Ordinal);
                bool labelsChanged = first || !ReferenceEquals(slot.LastLabels, labels);
                string summary = hunkChanged || labelsChanged ? SummaryOf(hv.Span) : slot.LastSummary!;

                if (hunkChanged || labelsChanged || !string.Equals(slot.LastSummary, summary, StringComparison.Ordinal))
                {
                    if (slot.SummaryEngine.Update(summary))
                    {
                        (slot.SummarySurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
                    }
                }

                if (slot.ContainerRef.Current is { } barEl)
                {
                    if (first || slot.LastVisible != visible)
                    {
                        barEl.SetStyleOverride("display", visible ? "flex" : "none");
                        barEl.SetAttributeOverride("data-slot", visible ? "arc-code-suggestion-hunk" : string.Empty);
                    }
                    if (visible)
                    {
                        float roundedTop = MathF.Round(hv.BarY * 100f) * 0.01f;
                        if (first || float.IsNaN(slot.LastTop) || MathF.Abs(slot.LastTop - roundedTop) > 0.005f)
                        {
                            slot.LastTop = roundedTop;
                            barEl.SetStyleOverride("top", FormattableString.Invariant($"{roundedTop:0.##}px"));
                        }
                        float roundedH = MathF.Round(hv.BarVisibleHeight * 100f) * 0.01f;
                        if (first || float.IsNaN(slot.LastHeight) || MathF.Abs(slot.LastHeight - roundedH) > 0.005f)
                        {
                            slot.LastHeight = roundedH;
                            barEl.SetStyleOverride("height", FormattableString.Invariant($"{roundedH:0.##}px"));
                        }
                        float roundedOp = MathF.Round(open * 1000f) * 0.001f;
                        if (first || float.IsNaN(slot.LastOpacity) || MathF.Abs(slot.LastOpacity - roundedOp) > 0.0005f)
                        {
                            slot.LastOpacity = roundedOp;
                            barEl.SetStyleOverride("opacity", FormattableString.Invariant($"{roundedOp:0.###}"));
                        }
                    }
                    if (first || slot.LastInteractive != interactive)
                    {
                        barEl.SetStyleOverride("pointer-events", interactive ? "auto" : "none");
                    }
                    if (hunkChanged)
                    {
                        barEl.SetAttributeOverride("data-hunk-id", hv.Id);
                    }
                }

                if (slot.SummarySurfaceRef.Current is { } sumEl && (first || slot.LastIsNarrow != _isNarrow))
                {
                    sumEl.SetStyleOverride("display", _isNarrow ? "none" : "block");
                }

                if (slot.RejectBtnRef.Current is { } rejEl)
                {
                    if (first || slot.LastInteractive != interactive)
                    {
                        rejEl.SetAttributeOverride("data-slot", interactive ? "arc-code-suggestion-reject" : string.Empty);
                    }
                    if (hunkChanged || labelsChanged || !string.Equals(slot.LastSummary, summary, StringComparison.Ordinal))
                    {
                        rejEl.SetAttributeOverride("aria-label", labels.RejectHunk(summary));
                    }
                }

                if (slot.AcceptBtnRef.Current is { } accEl)
                {
                    if (first || slot.LastInteractive != interactive)
                    {
                        accEl.SetAttributeOverride("data-slot", interactive ? "arc-code-suggestion-accept" : string.Empty);
                    }
                    if (hunkChanged || labelsChanged || !string.Equals(slot.LastSummary, summary, StringComparison.Ordinal))
                    {
                        accEl.SetAttributeOverride("aria-label", labels.AcceptHunk(summary));
                    }
                }

                if (slot.ContainerRef.Current is not null)
                {
                    slot.HasSynced = true;
                    slot.LastVisible = visible;
                    slot.LastInteractive = interactive;
                    slot.LastIsNarrow = _isNarrow;
                    slot.LastHunkId = hv.Id;
                    slot.LastSummary = summary;
                    slot.LastLabels = labels;
                }
            }
            else
            {
                bool wasActive = !slot.HasSynced || slot.BoundHunkId is not null || slot.LastVisible || slot.LastInteractive;
                slot.BoundHunkId = null;
                if (wasActive)
                {
                    if (slot.ContainerRef.Current is { } barEl)
                    {
                        barEl.SetStyleOverride("display", "none");
                        barEl.SetStyleOverride("pointer-events", "none");
                        barEl.SetAttributeOverride("data-slot", string.Empty);
                    }
                    if (slot.RejectBtnRef.Current is { } rejEl)
                    {
                        rejEl.SetAttributeOverride("data-slot", string.Empty);
                    }
                    if (slot.AcceptBtnRef.Current is { } accEl)
                    {
                        accEl.SetAttributeOverride("data-slot", string.Empty);
                    }
                    slot.HasSynced = true;
                    slot.LastVisible = false;
                    slot.LastInteractive = false;
                    slot.LastHunkId = null;
                }
            }
        }
    }

    private void SyncFooterActionsImperative()
    {
        var status = EffectiveStatus;
        bool sample = UsesSample;
        bool showStop = status is CodeSuggestionStatus.Thinking or CodeSuggestionStatus.Streaming && (AllowsStop || sample);
        bool showReview = status == CodeSuggestionStatus.Ready && _pendingCount > 0;
        bool showRegen = status == CodeSuggestionStatus.Ready && _pendingCount == 0 && (AllowsRegenerate || sample);
        bool showRetry = status == CodeSuggestionStatus.Error && (AllowsRegenerate || sample);
        bool showUndo = !InlineReview && status == CodeSuggestionStatus.Ready && HasAnyDecidedHunk();

        SetButtonVisible(_stopBtnRef.Current, showStop);
        SetButtonVisible(_undoBtnRef.Current, showUndo);
        SetButtonVisible(_rejectAllBtnRef.Current, showReview);
        SetButtonVisible(_acceptAllBtnRef.Current, showReview);
        SetButtonVisible(_regenerateBtnRef.Current, showRegen);
        SetButtonVisible(_retryBtnRef.Current, showRetry);

        if (_acceptAllHintRef.Current is { } hintEl)
        {
            hintEl.SetStyleOverride("display", AreShortcutsEnabled ? "inline-flex" : "none");
        }
    }

    private bool HasAnyDecidedHunk()
    {
        for (int i = 0; i < _spans.Count; i++)
        {
            if (GetDecision(_spans[i].Id) != CodeSuggestionDecision.Pending) return true;
        }
        return false;
    }

    private static void SetButtonVisible(Element? el, bool visible)
    {
        if (el is null) return;
        el.SetStyleOverride("display", visible ? "inline-flex" : "none");
    }

    private void SyncResponsiveImperative()
    {
        if (_folderRef.Current is { } folder)
        {
            bool showFolder = !string.IsNullOrEmpty(EffectiveFilePath) && !_isCompact;
            folder.SetStyleOverride("display", showFolder ? "block" : "none");
        }
        if (_footerRef.Current is { } footer)
        {
            if (InlineReview)
            {
                footer.SetStyleOverride("height", _isNarrow ? "76px" : "54px");
                footer.SetStyleOverride("padding", _isNarrow ? "6px 6px 6px 18px" : "9px 6px 9px 18px");
            }
            footer.SetStyleOverride("flex-direction", _isNarrow ? "column" : "row");
            footer.SetStyleOverride("align-items", _isNarrow ? "stretch" : "center");
        }
        if (_actionsRowRef.Current is { } actions)
        {
            actions.SetStyleOverride("justify-content", "flex-end");
            if (InlineReview)
            {
                actions.SetStyleOverride("width", _isNarrow ? "100%" : "auto");
                actions.SetStyleOverride("gap", "6px");
                foreach (var button in actions.Children)
                    button.SetStyleOverride("flex", _isNarrow ? "1 1 0%" : "0 0 auto");
            }
        }
        if (_statusSurfaceRef.Current is { } status)
        {
            status.SetStyleOverride("flex", _isNarrow ? "0 0 auto" : "1 1 0%");
            status.SetStyleOverride("width", _isNarrow ? "100%" : "auto");
            if (InlineReview) status.SetStyleOverride("height", "20px");
        }
    }

    private void SyncViewToggleImperative()
    {
        if (_viewToggleBtnRef.Current is not { } el) return;
        bool split = _diffViewMode == CodeSuggestionDiffViewMode.Split;
        el.SetAttributeOverride("aria-pressed", split ? "true" : "false");
        el.SetAttributeOverride("data-mode", split ? "split" : "unified");
    }

    private void SyncCopyAria()
    {
        if (_copyBtnRef.Current is { } btn)
        {
            btn.SetAttributeOverride("aria-label", _copyEngine.IsCopied ? EffectiveLabels.CopiedCode : EffectiveLabels.CopyCode);
        }
    }

    private void AnnounceStatus()
    {
        var labels = EffectiveLabels;
        switch (EffectiveStatus)
        {
            case CodeSuggestionStatus.Thinking:
                Announce(labels.Reading(EffectiveFileName));
                break;
            case CodeSuggestionStatus.Streaming:
                Announce(labels.Writing);
                break;
            case CodeSuggestionStatus.Error:
                Announce(ErrorText);
                break;
            default:
                Announce(_pendingCount > 0 ? labels.ToReview(_pendingCount) : ResultText());
                break;
        }
    }

    private void Announce(string text)
    {
        if (Quiet || string.IsNullOrWhiteSpace(text)) return;
        _lastAnnouncement = text;
        if (_announcerRef.Current is { } el)
        {
            el.SetAttributeOverride("aria-label", text);
        }
    }

    // ---- Surface Painting & Width Measurement ----

    private ArcDesignTokens? _previewPalette;
    private ArcDesignTokens? _previewEditor;

    private ArcDesignTokens SurfaceTokens
    {
        get
        {
            if (!InlineReview) return ArcThemeManager.PeekTokens();
            var palette = ArcSpecialAiParts.ExampleTokens;
            if (palette.IsHighContrast) return palette;
            if (ReferenceEquals(palette, _previewPalette) && _previewEditor is not null) return _previewEditor;
            _previewPalette = palette;
            bool dark = palette.IsDark;
            return _previewEditor = palette with
            {
                Background = dark ? Color.FromRgb(14, 14, 15) : Color.FromRgb(252, 252, 252),
                TextSecondary = dark ? Color.FromRgb(180, 180, 180) : Color.FromRgb(82, 82, 82),
                SuccessSubtle = dark ? Color.FromRgb(23, 30, 25) : Color.FromRgb(228, 240, 231),
                DangerSubtle = dark ? Color.FromRgb(32, 23, 24) : Color.FromRgb(253, 234, 233),
            };
        }
    }

    private void ReflowCode()
    {
        if (InlineReview && Root?.TextEngine is { } engine)
        {
            // The probe spans the inside of the card border. The editor adds 6px
            // inset and 1px border on either side of the code viewport.
            _viewEngine.MeasureInlineRows(engine, SurfaceTokens, _cardWidth - 14f);
        }
        _viewEngine.RecomputeGeometry();
    }

    private void UpdateBreakpoints(float w)
    {
        if (w <= 1f || MathF.Abs(w - _cardWidth) < 1f) return;
        _cardWidth = w;
        float inner = InlineReview ? w - 12f : w;
        bool compact = InlineReview ? inner <= CodeSuggestionToken.CompactWidth : w < CodeSuggestionToken.CompactWidth;
        bool narrow = InlineReview ? inner <= CodeSuggestionToken.NarrowWidth : w < CodeSuggestionToken.NarrowWidth;
        bool changed = compact != _isCompact || narrow != _isNarrow;
        if (!changed && !InlineReview) return;

        _isCompact = compact;
        _isNarrow = narrow;
        _viewEngine.IsNarrow = narrow;
        ReflowCode();
        SyncRootAttributes();
        SyncResponsiveImperative();
        SyncCodeSurfaceHeight();
        SyncBarsImperative();
        InvalidateCodeSurface();
    }

    private Size MeasureCountsSurface(DrawingSurfaceMeasureContext ctx)
        => _countsEngine.Measure(ctx.TextEngine, SurfaceTokens);

    private void PaintCountsSurface(DrawingSurfacePaintContext ctx)
        => _countsEngine.Paint(ctx.DrawingContext, ctx.ContentBox, ctx.TextEngine, SurfaceTokens);

    private void PaintCopySurface(DrawingSurfacePaintContext ctx)
        => _copyEngine.Paint(ctx.DrawingContext, ctx.ContentBox, SurfaceTokens, _icons);

    private void PaintCodeSurface(DrawingSurfacePaintContext ctx)
        => _viewEngine.Paint(ctx.DrawingContext, ctx.ContentBox, ctx.TextEngine, SurfaceTokens);

    private void PaintStatusSurface(DrawingSurfacePaintContext ctx)
        => _statusEngine.Paint(ctx.DrawingContext, ctx.ContentBox, ctx.TextEngine, SurfaceTokens, _icons, EffectiveMotionLevel);

    private void InvalidateCodeSurface() => (_codeSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
    private void InvalidateStatusSurface() => (_statusSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
    private void InvalidateCopySurface() => (_copySurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
    private void InvalidateCountsSurface() => (_countsSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();

    private void InvalidateAllSurfaces()
    {
        InvalidateCodeSurface();
        InvalidateStatusSurface();
        InvalidateCopySurface();
        InvalidateCountsSurface();
        for (int i = 0; i < _barPool.Count; i++)
        {
            (_barPool[i].SummarySurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        }
    }

    // ---- Input Handlers ----

    private void HandleRootKeyDown(KeyEvent e)
    {
        HandOver();
        if (!AreShortcutsEnabled) return;

        bool cmd = (e.Modifiers & (KeyModifiers.Control | KeyModifiers.Meta)) != 0;
        bool altOrShift = (e.Modifiers & (KeyModifiers.Alt | KeyModifiers.Shift)) != 0;
        if (!cmd || altOrShift) return;

        if (e.PhysicalKey == PhysicalKey.Enter || string.Equals(e.Key, "Enter", StringComparison.Ordinal))
        {
            if (AcceptAll() > 0 || EffectiveStatus == CodeSuggestionStatus.Ready)
            {
                e.PreventDefault();
            }
        }
        else if (e.PhysicalKey == PhysicalKey.Backspace || string.Equals(e.Key, "Backspace", StringComparison.Ordinal))
        {
            if (RejectAll() > 0 || EffectiveStatus == CodeSuggestionStatus.Ready)
            {
                e.PreventDefault();
            }
        }
        else if (e.PhysicalKey == PhysicalKey.KeyZ || string.Equals(e.Key, "z", StringComparison.OrdinalIgnoreCase))
        {
            if (UndoLast())
            {
                e.PreventDefault();
            }
        }
    }

    private bool ScrollCodeBy(float delta)
    {
        float viewport = _codeAreaRef.Current?.GetBoundingClientRect().Width ?? 0;
        float limit = MathF.Max(0, _viewEngine.ContentWidth - viewport);
        float next = Math.Clamp(_viewEngine.ScrollX + delta, 0, limit);
        if (next == _viewEngine.ScrollX) return false;
        HandOver();
        _viewEngine.ScrollX = next;
        InvalidateCodeSurface();
        return true;
    }

    private void HandleCodeAreaKeyDown(KeyEvent e)
    {
        HandOver();
        if (e.Modifiers != KeyModifiers.None) return;
        const float step = 40f;
        if (e.PhysicalKey == PhysicalKey.ArrowLeft || string.Equals(e.Key, "ArrowLeft", StringComparison.Ordinal))
        {
            ScrollCodeBy(-step);
            e.PreventDefault();
        }
        else if (e.PhysicalKey == PhysicalKey.ArrowRight || string.Equals(e.Key, "ArrowRight", StringComparison.Ordinal))
        {
            ScrollCodeBy(step);
            e.PreventDefault();
        }
    }

    private void HandleBarAction(int poolIndex, CodeSuggestionDecision decision)
    {
        HandOver();
        if (poolIndex < 0 || poolIndex >= _barPool.Count) return;
        if (_barPool[poolIndex].BoundHunkId is { } id)
        {
            if (!DecideOne(id, decision) || !InlineReview) return;
            for (int offset = 1; offset < _spans.Count; offset++)
            {
                var next = _barPool[(poolIndex + offset) % _spans.Count];
                if (next.BoundHunkId is { } pending && GetDecision(pending) == CodeSuggestionDecision.Pending)
                {
                    next.AcceptBtnRef.Current?.Focus();
                    return;
                }
            }
            _codeAreaRef.Current?.Focus();
        }
    }

    private static string StatusAttribute(CodeSuggestionStatus status) => status switch
    {
        CodeSuggestionStatus.Thinking => "thinking",
        CodeSuggestionStatus.Streaming => "streaming",
        CodeSuggestionStatus.Error => "error",
        _ => "ready",
    };

    // ---- Build (runs ONCE on mount; 0 per-frame DOM rebuilds) ----

    protected override Node Build()
    {
        _buildCount++;
        _ = _labelsOverride is null ? CodeSuggestionLabels.ResolveCached(ArcLocalization.ResolveManager(this)) : null;
        var labels = EffectiveLabels;
        string fileName = EffectiveFileName;
        string? filePath = EffectiveFilePath;
        string instruction = EffectiveInstruction;
        string? modelName = EffectiveModelName;
        string monogram = CodeSuggestionDiff.MonogramOf(fileName);

        // Ensure bar pool is sized for initial hunks
        int neededPool = Math.Max(DefaultBarPoolSize, Math.Max(Hunks?.Count ?? 0, Simulation?.Hunks?.Count ?? 0));
        while (_barPool.Count < neededPool)
        {
            _barPool.Add(new PooledBarSlot());
        }

        // Hidden width probe for 520px / 440px responsive breakpoints
        // Styling during paint loses the layout invalidation. Read the width
        // after the frame so the editor and its controls resize together.
        var widthProbe = new DrawingSurface
        {
            Class = "pointer-events-none absolute top-0 left-0 h-px w-full block",
            OnContentBoxChanged = (box, _) =>
            {
                if (box.Width > 1f) UpdateBreakpoints(box.Width);
            },
        };
        widthProbe.Attributes["aria-hidden"] = "true";

        // ---- 1. Header ----
        var markDoc = (UsesSample ? Simulation?.ModelMark : null) ?? ModelMark ?? ArcIcons.Sparkles;
        var markColor = (UsesSample ? Simulation?.ModelMarkColor : null) ?? ModelMarkColor;
        var markGlyph = ArcSpecialAiParts.Glyph(markDoc, "size-4 shrink-0 pointer-events-none");
        if (markColor is { } mc)
        {
            markGlyph.Style = $"color:{ArcSpecialAiParts.CssColor(mc)};";
        }

        var markBox = new Div
        {
            Class = InlineReview ? "flex size-4 shrink-0 self-start mt-0.5" : "flex size-7 shrink-0 items-center justify-center rounded-[8px] border border-border-subtle bg-surface-muted text-foreground",
            Children = [markGlyph],
        };

        var titleStack = new NodeList(2);
        titleStack.Add(new UIText(instruction)
        {
            Class = InlineReview ? "truncate text-[13px] leading-[20px] font-medium text-foreground"
                : "truncate text-[14px] leading-[20px] font-medium text-foreground",
        });
        if (!string.IsNullOrEmpty(modelName))
        {
            titleStack.Add(new UIText(modelName)
            {
                Class = InlineReview ? "truncate text-[12px] leading-[18px] text-muted" : "truncate text-[12px] leading-[16px] text-muted",
            });
        }

        var headerControls = new NodeList(2);
        if (ShowViewModeToggle)
        {
            var viewToggle = new UIButton
            {
                Ref = _viewToggleBtnRef,
                Class = "inline-flex h-7 cursor-pointer items-center gap-1 rounded-control border border-border bg-surface px-2 text-[11px] font-medium text-secondary transition-colors hover:bg-surface-muted hover:text-foreground",
                OnClick = _ =>
                {
                    HandOver();
                    SetDiffViewMode(_diffViewMode == CodeSuggestionDiffViewMode.Unified
                        ? CodeSuggestionDiffViewMode.Split
                        : CodeSuggestionDiffViewMode.Unified);
                },
                Children =
                [
                    ArcSpecialAiParts.Glyph(ArcIcons.Columns2, "size-3.5 shrink-0 pointer-events-none"),
                    new Span(_diffViewMode == CodeSuggestionDiffViewMode.Split ? labels.SplitView : labels.UnifiedView),
                ],
            };
            viewToggle.Attributes["type"] = "button";
            viewToggle.Attributes["data-slot"] = "arc-code-suggestion-view-toggle";
            viewToggle.Attributes["aria-pressed"] = _diffViewMode == CodeSuggestionDiffViewMode.Split ? "true" : "false";
            headerControls.Add(viewToggle);
        }

        if (ShowCopyButton)
        {
            var copySurface = new DrawingSurface(_paintCopy)
            {
                Ref = _copySurfaceRef,
                Class = "size-4 block pointer-events-none",
                Role = Role.Image,
            };
            copySurface.Attributes["aria-hidden"] = "true";

            var copyBtn = new UIButton
            {
                Ref = _copyBtnRef,
                Class = "inline-flex size-7 cursor-pointer items-center justify-center rounded-control border border-border bg-surface text-secondary transition-colors hover:bg-surface-muted hover:text-foreground",
                OnClick = _ => { HandOver(); CopyCode(); },
                OnPointerEnter = _ => { _copyEngine.SetHovered(true); InvalidateCopySurface(); },
                OnPointerLeave = _ => { _copyEngine.SetHovered(false); InvalidateCopySurface(); },
                Children = [copySurface],
            };
            copyBtn.Attributes["type"] = "button";
            copyBtn.Attributes["data-slot"] = "arc-code-suggestion-copy";
            copyBtn.Attributes["aria-label"] = labels.CopyCode;
            headerControls.Add(copyBtn);
        }

        var header = new Div
        {
            Class = InlineReview ? "flex items-center justify-between gap-2.5 px-[18px] pt-4 pb-3" : "flex items-center justify-between gap-2.5 px-4 pt-3.5 pb-3",
            Children =
            [
                new Div
                {
                    Class = "flex min-w-0 flex-1 items-center gap-2.5",
                    Children =
                    [
                        markBox,
                        new Div { Class = "flex min-w-0 flex-1 flex-col", Children = titleStack },
                    ],
                },
                new Div { Class = "flex shrink-0 items-center gap-1.5", Children = headerControls },
            ],
        };

        // ---- 2. Editor Panel (File Tab + Retained Code Surface + Pooled Review Bars) ----
        var tabLeft = new NodeList(3);
        if (ShowsFileMark && monogram.Length > 0)
        {
            tabLeft.Add(new Div
            {
                Class = InlineReview && monogram == "TS" ? "flex size-3.5 shrink-0 items-end justify-end rounded-[2px] bg-[#3178c6] text-[9px] text-white font-bold" : "flex size-4 shrink-0 items-center justify-center rounded-[4px] bg-surface-muted text-[7.5px] font-bold tracking-tight text-secondary select-none",
                Children = [new Span(monogram)],
            });
        }
        tabLeft.Add(new UIText(fileName)
        {
            Class = InlineReview ? "shrink-0 text-[12px] text-foreground" : "shrink-0 font-mono text-[12px] font-medium text-foreground",
        });
        tabLeft.Add(new Div
        {
            Ref = _folderRef,
            Class = "min-w-0 flex-1",
            Style = !string.IsNullOrEmpty(filePath) && !_isCompact ? "display:block;" : "display:none;",
            Children = [new UIText(filePath ?? string.Empty) { Class = InlineReview ? "truncate text-[12px] text-muted" : "truncate font-mono text-[12px] text-muted" }],
        });

        var countsSurface = new DrawingSurface(_paintCounts)
        {
            Ref = _countsSurfaceRef,
            Class = "h-[18px] w-[58px] shrink-0 block",
            Role = Role.Image,
            Measure = _measureCounts,
        };
        countsSurface.Attributes["data-slot"] = "arc-code-suggestion-counts";

        var fileTab = new Div
        {
            Class = (InlineReview ? "h-[38px] " : "h-9 ") + "flex items-center justify-between gap-2 border-b border-border-subtle px-3",
            Children =
            [
                new Div { Class = "flex min-w-0 flex-1 items-center gap-2", Children = tabLeft },
                countsSurface,
            ],
        };

        var codeSurface = new DrawingSurface(_paintCode)
        {
            Ref = _codeSurfaceRef,
            Class = "w-full block",
            Style = FormattableString.Invariant($"height:{MathF.Ceiling(_viewEngine.TotalHeight):0}px;"),
            Role = Role.Image,
        };
        codeSurface.Attributes["data-slot"] = "arc-code-suggestion-canvas";

        // Pooled review bar overlays (updated imperatively with 0 DOM rebuilds)
        var codeAreaChildren = new NodeList(1 + _barPool.Count);
        codeAreaChildren.Add(codeSurface);

        for (int i = 0; i < _barPool.Count; i++)
        {
            int idx = i;
            var slot = _barPool[i];

            var sumSurface = new DrawingSurface(slot.PaintSummary)
            {
                Ref = slot.SummarySurfaceRef,
                Class = "h-6 min-w-0 flex-1 block pointer-events-none",
                Role = Role.Image,
            };
            sumSurface.Attributes["aria-hidden"] = "true";

            var rejectBtn = new UIButton(labels.Reject)
            {
                Ref = slot.RejectBtnRef,
                Class = InlineReview
                    ? "inline-flex h-8 shrink-0 cursor-pointer items-center justify-center rounded-[13px] border-0 bg-transparent px-3 text-[12px] font-medium text-secondary hover:bg-surface-muted hover:text-foreground"
                    : "inline-flex h-[26px] shrink-0 cursor-pointer items-center justify-center rounded-pill border-0 bg-transparent px-2.5 text-[12px] font-medium text-secondary transition-colors hover:bg-surface-muted hover:text-foreground",
                OnClick = _ => HandleBarAction(idx, CodeSuggestionDecision.Rejected),
            };
            rejectBtn.Attributes["type"] = "button";

            var acceptBtn = new UIButton(labels.Accept)
            {
                Ref = slot.AcceptBtnRef,
                Class = InlineReview
                    ? "inline-flex h-8 shrink-0 cursor-pointer items-center justify-center rounded-[13px] px-3 text-[12px] font-medium bg-accent text-accent-foreground hover:bg-accent-strong"
                    : "inline-flex h-[26px] shrink-0 cursor-pointer items-center justify-center rounded-pill border border-border bg-surface-muted px-2.5 text-[12px] font-medium text-foreground transition-colors hover:bg-accent hover:text-accent-foreground hover:border-transparent",
                OnClick = _ => HandleBarAction(idx, CodeSuggestionDecision.Accepted),
            };
            acceptBtn.Attributes["type"] = "button";

            var barEl = new Div
            {
                Key = "cs-bar-" + i.ToString(CultureInfo.InvariantCulture),
                Ref = slot.ContainerRef,
                Class = InlineReview
                    ? "absolute left-0 right-0 flex items-center justify-end gap-3 overflow-hidden pl-[58px] pr-2"
                    : "absolute left-0 right-0 flex items-center justify-between gap-2 overflow-hidden bg-surface border-t border-border-subtle px-3",
                Style = "display:none;top:0px;height:0px;opacity:0;pointer-events:none;",
                Children =
                [
                    sumSurface,
                    new Div
                    {
                        Class = InlineReview ? "flex shrink-0 items-center gap-1" : "flex shrink-0 items-center gap-1.5",
                        Children = [rejectBtn, acceptBtn],
                    },
                ],
            };
            codeAreaChildren.Add(barEl);
        }

        string codeAreaStyle = float.IsFinite(MaxCodeHeight)
            ? FormattableString.Invariant($"max-height:{MaxCodeHeight:0}px;overflow-y:auto;")
            : string.Empty;

        var codeArea = new Div
        {
            Ref = _codeAreaRef,
            Class = "relative w-full bg-background outline-none",
            Style = codeAreaStyle,
            Role = Role.Region,
            TabIndex = 0,
            OnKeyDown = HandleCodeAreaKeyDown,
            OnWheel = e =>
            {
                float delta = Math.Abs(e.DeltaX) > Math.Abs(e.DeltaY) ? (float)e.DeltaX
                    : (e.Modifiers & KeyModifiers.Shift) != 0 ? (float)e.DeltaY : 0;
                if (delta != 0 && ScrollCodeBy(delta)) e.PreventDefault();
            },
            Children = codeAreaChildren,
        };
        codeArea.Attributes["data-slot"] = "arc-code-suggestion-viewport";
        codeArea.Attributes["aria-label"] = labels.CodeName(fileName);

        var editorPanel = new Div
        {
            Style = InlineReview ? $"background-color:{ArcSpecialAiParts.CssColor(SurfaceTokens.Background)};" : null,
            Class = InlineReview ? "mx-1.5 flex flex-col overflow-hidden rounded-[14px] border border-border"
                : "mx-3 flex flex-col overflow-hidden rounded-[12px] border border-border bg-background",
            Children = [fileTab, codeArea],
        };

        // ---- 3. Footer (Retained Status Surface + Action Buttons) ----
        var statusSurface = new DrawingSurface(_paintStatus)
        {
            Ref = _statusSurfaceRef,
            Class = "h-7 min-w-0 flex-1 block",
            Role = Role.Image,
        };
        statusSurface.Attributes["data-slot"] = "arc-code-suggestion-status";

        var stopBtn = new UIButton(labels.Stop)
        {
            Ref = _stopBtnRef,
            Class = InlineReview ? "inline-flex min-w-0 h-9 cursor-pointer items-center justify-center gap-2 rounded-[14px] border border-border-subtle bg-surface px-3.5 text-[13px] font-medium text-foreground hover:bg-surface-muted"
                : "inline-flex h-[30px] cursor-pointer items-center justify-center rounded-control border border-border bg-surface-muted px-3 text-[12px] font-medium text-foreground transition-colors hover:bg-surface",
            Style = "display:none;",
            OnClick = _ => Stop(),
        };
        stopBtn.Attributes["type"] = "button";
        stopBtn.Attributes["data-slot"] = "arc-code-suggestion-stop";

        var undoBtn = new UIButton(labels.Undo)
        {
            Ref = _undoBtnRef,
            Class = "inline-flex h-[30px] cursor-pointer items-center justify-center rounded-control border-0 bg-transparent px-2.5 text-[12px] font-medium text-muted transition-colors hover:bg-surface-muted hover:text-foreground",
            Style = "display:none;",
            OnClick = _ => { HandOver(); UndoLast(); },
        };
        undoBtn.Attributes["type"] = "button";
        undoBtn.Attributes["data-slot"] = "arc-code-suggestion-undo";

        var rejectAllBtn = new UIButton(labels.RejectAll)
        {
            Ref = _rejectAllBtnRef,
            Class = InlineReview ? "inline-flex min-w-0 h-9 cursor-pointer items-center justify-center gap-2 rounded-[14px] border border-border-subtle bg-surface px-3.5 text-[13px] font-medium text-foreground hover:bg-surface-muted"
                : "inline-flex h-[30px] cursor-pointer items-center justify-center rounded-control border-0 bg-transparent px-3 text-[12px] font-medium text-secondary transition-colors hover:bg-surface-muted hover:text-foreground",
            Style = "display:none;",
            OnClick = _ => { HandOver(); RejectAll(); },
        };
        rejectAllBtn.Attributes["type"] = "button";
        rejectAllBtn.Attributes["data-slot"] = "arc-code-suggestion-reject-all";

        bool mac = OperatingSystem.IsMacOS();
        var acceptAllHint = new Div
        {
            Ref = _acceptAllHintRef,
            Class = "inline-flex items-center text-[11px] opacity-75",
            Style = AreShortcutsEnabled ? "display:inline-flex;" : "display:none;",
            AriaLabel = mac ? labels.AcceptAllHintMac : labels.AcceptAllHint,
            Children = mac && labels.AcceptAllHintMac == CodeSuggestionLabels.Default.AcceptAllHintMac
                ? [ArcSpecialAiParts.Glyph(ArcIcons.Command, "size-3"), ArcSpecialAiParts.Glyph(ArcIcons.CornerDownLeft, "size-3")]
                : [new Span(mac ? labels.AcceptAllHintMac : labels.AcceptAllHint)],
        };

        var acceptAllBtn = new UIButton
        {
            Ref = _acceptAllBtnRef,
            Class = InlineReview ? "inline-flex min-w-0 h-9 cursor-pointer items-center justify-center gap-2 rounded-[14px] border border-transparent bg-accent px-3.5 text-[13px] font-medium text-accent-foreground hover:bg-accent-strong"
                : "inline-flex h-[30px] cursor-pointer items-center justify-center gap-1.5 rounded-control border-0 bg-accent px-3 text-[12px] font-medium text-accent-foreground transition-colors hover:bg-accent-strong",
            Style = "display:none;",
            OnClick = _ => { HandOver(); AcceptAll(); },
            Children = [new Span(labels.AcceptAll), acceptAllHint],
        };
        acceptAllBtn.Attributes["type"] = "button";
        acceptAllBtn.Attributes["data-slot"] = "arc-code-suggestion-accept-all";

        var regenBtn = new UIButton
        {
            Ref = _regenerateBtnRef,
            Class = InlineReview ? "inline-flex min-w-0 h-9 cursor-pointer items-center justify-center gap-2 rounded-[14px] border border-border-subtle bg-surface px-3.5 text-[13px] font-medium text-foreground hover:bg-surface-muted"
                : "inline-flex h-[30px] cursor-pointer items-center justify-center gap-1.5 rounded-control border border-border bg-surface-muted px-3 text-[12px] font-medium text-foreground transition-colors hover:bg-surface",
            Style = "display:none;",
            OnClick = _ => { HandOver(); Regenerate(); },
            Children = [ArcSpecialAiParts.Glyph(ArcIcons.RotateCcw, "size-3.5 shrink-0 pointer-events-none"), new Span(labels.Regenerate)],
        };
        regenBtn.Attributes["type"] = "button";
        regenBtn.Attributes["data-slot"] = "arc-code-suggestion-regenerate";

        var retryBtn = new UIButton
        {
            Ref = _retryBtnRef,
            Children = InlineReview
                ? [ArcSpecialAiParts.Glyph(ArcIcons.RotateCcw, "size-3.5 shrink-0 pointer-events-none"), new Span(labels.Retry)]
                : [new Span(labels.Retry)],
            Class = InlineReview ? "inline-flex min-w-0 h-9 cursor-pointer items-center justify-center gap-2 rounded-[14px] border border-border-subtle bg-surface px-3.5 text-[13px] font-medium text-foreground hover:bg-surface-muted"
                : "inline-flex h-[30px] cursor-pointer items-center justify-center rounded-control border border-border bg-surface-muted px-3 text-[12px] font-medium text-foreground transition-colors hover:bg-surface",
            Style = "display:none;",
            OnClick = _ => { HandOver(); Regenerate(); },
        };
        retryBtn.Attributes["type"] = "button";
        retryBtn.Attributes["data-slot"] = "arc-code-suggestion-retry";

        var actionsRow = new Div
        {
            Ref = _actionsRowRef,
            Class = InlineReview ? "flex min-w-0 shrink-0 items-center justify-end gap-1.5" : "flex shrink-0 items-center justify-end gap-2",
            Children = [stopBtn, undoBtn, rejectAllBtn, acceptAllBtn, regenBtn, retryBtn],
        };

        var footer = new Div
        {
            Ref = _footerRef,
            Class = InlineReview
                ? "flex w-full items-center justify-between gap-2 pl-[18px] pr-1.5 py-[9px]"
                : "flex min-h-[56px] items-center justify-between gap-3 px-4 py-3",
            Children = [statusSurface, actionsRow],
        };

        footer.Attributes["data-slot"] = "arc-code-suggestion-footer";
        actionsRow.Attributes["data-slot"] = "arc-code-suggestion-actions";

        var announcer = new Div
        {
            Ref = _announcerRef,
            Class = "sr-only",
            Role = Role.Status,
        };
        announcer.Attributes["aria-live"] = "polite";

        var root = ArcSpecialAiParts.Style(
            new Div
            {
                Ref = _rootRef,
                TabIndex = -1,
                OnKeyDown = HandleRootKeyDown,
                OnPointerDown = _ => HandOver(),
                OnPointerEnter = _ => HandOver(),
                Children = [header, editorPanel, footer, announcer, widthProbe],
            },
            "arc-code-suggestion",
            "relative flex w-full max-w-[720px] flex-col overflow-hidden bg-surface text-foreground border "
                + (InlineReview ? "rounded-[20px] border-border-subtle" : "rounded-[16px] border-border shadow-resting"),
            Class,
            Rest);

        root.Attributes["aria-label"] = labels.CardName(instruction);
        root.Attributes["data-status"] = StatusAttribute(EffectiveStatus);
        root.Attributes["data-view-mode"] = _diffViewMode == CodeSuggestionDiffViewMode.Split ? "split" : "unified";
        root.Attributes["data-pending"] = _pendingCount.ToString(CultureInfo.InvariantCulture);

        return root;
    }
}
