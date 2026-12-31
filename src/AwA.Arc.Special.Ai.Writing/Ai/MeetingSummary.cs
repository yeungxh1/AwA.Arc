using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// 1:1 fidelity rebuild of official <c>TKCode.Arc.MeetingSummary</c> engineered for extreme performance
/// (0 per-frame DOM rebuilds, 0 idle timers when settled/unmounted, NativeAOT-safe):
/// <list type="bullet">
///   <item>Structured header with 36 px platform mark tile, title, platform/date/duration metadata, and attendee avatar stack.</item>
///   <item>Summarizing pass with retained shimmering label + 3 breathing skeleton bars, followed by word-chunk streaming (<see cref="MeetingSummaryStream"/>, 3–8 words / 34 ms tick, 140 ms per-chunk fade-in).</item>
///   <item>Summary, Decisions, and interactive Action items with 16 px stroke-drawn checkboxes (160 ms fill, 200 ms check draw-in, 240 ms left-to-right 1 px strikethrough sweep, 200 ms muted color ease, 120 ms reverse), rolling tabular completion counter, multi-target Send buttons (Idle → Sending spinner → Sent chip / Failed Retry), and clickable timestamped transcript quotes.</item>
///   <item>Footer crediting the model &amp; transcript word count with Copy → Check morph button and Regenerate control, plus Error (+ Try again) and Empty (no-transcript) states, polite live-region announcements, Light/Dark OKLCH palette, and Full/Reduced/Off motion compliance.</item>
/// </list>
/// </summary>
public sealed partial class MeetingSummary : Component
{
    private static readonly TimeSpan s_frameInterval = TimeSpan.FromMilliseconds(16);

    private sealed class LineRowController
    {
        public required string Id { get; set; }
        public required string Text { get; set; }
        public MeetingSummaryQuote? Quote { get; set; }
        public MeetingSummaryPoint? Point { get; set; }
        public MeetingActionItem? ActionItem { get; set; }
        public required MeetingSummaryLineEngine LineEngine { get; init; }
        public required Ref<Element> RowRef { get; init; }
        public required Ref<Element> LineSurfaceRef { get; init; }
        public Ref<Element>? QuoteBtnRef { get; set; }
        public Ref<Element>? QuoteCardRef { get; set; }
        public bool IsActionItem { get; init; }
        public MeetingSummaryCheckEngine? CheckEngine { get; init; }
        public Ref<Element>? CheckBtnRef { get; set; }
        public Ref<Element>? CheckSurfaceRef { get; set; }
        public Ref<Element>? MetaRef { get; set; }
        public Ref<Element>? FullNameRef { get; set; }
        public Ref<Element>? FirstNameRef { get; set; }
        public List<SendButtonController> Sends { get; } = [];
        public bool IsStreaming { get; set; }
    }

    private sealed class SendButtonController
    {
        public required MeetingActionItem Item { get; set; }
        public required MeetingSummarySendEngine Engine { get; init; }
        public required Ref<Element> ButtonRef { get; init; }
        public required Ref<Element> SurfaceRef { get; init; }
    }

    private sealed class Runtime
    {
        public readonly Ref<Element> RootRef = new();
        public readonly Ref<Element> AttendeesRef = new();
        public readonly Ref<Element> BodyClip = new();
        public ToolCallSpringScalar BodyHeight;
        public bool AnimateHeight;
        public float Width = 640;
        public readonly Ref<Element> LoadingPanelRef = new();
        public readonly Ref<Element> LoadingSurfaceRef = new();
        public readonly Ref<Element> NotesPanelRef = new();
        public readonly Ref<Element> SummarySectionRef = new();
        public readonly Ref<Element> DecisionsSectionRef = new();
        public readonly Ref<Element> ActionsSectionRef = new();
        public readonly Ref<Element> ErrorPanelRef = new();
        public readonly Ref<Element> ErrorMessageRef = new();
        public readonly Ref<Element> EmptyPanelRef = new();
        public readonly Ref<Element> CounterSurfaceRef = new();
        public readonly Ref<Element> CopyBtnRef = new();
        public readonly Ref<Element> CopySurfaceRef = new();
        public readonly Ref<Element> RegenBtnRef = new();
        public readonly Ref<Element> AnnouncerRef = new();

        public readonly MeetingSummaryIconCache IconCache = new();
        public readonly MeetingSummaryLoadingEngine LoadingEngine = new();
        public readonly MeetingSummaryCounterEngine CounterEngine = new();
        public readonly MeetingSummaryCopyEngine CopyEngine = new();
        public readonly MeetingSummaryStream Stream = new();

        public readonly List<LineRowController> Rows = [];
        public readonly List<LineRowController> ActionRows = [];
        public readonly HashSet<string> DoneIds = new(StringComparer.Ordinal);
        public readonly HashSet<string> SeededIds = new(StringComparer.Ordinal);
        public readonly Dictionary<(string ItemId, string TargetId), (MeetingSummarySendState State, MeetingSummarySendResult? Result)> SendStates = new();
        public readonly List<IDisposable> SendTimers = [];
        public readonly List<string> AnnouncementHistory = [];
        public readonly State<int> StructuralRevision = new(0);
        public CancellationTokenSource Lifetime = new();

        public readonly Action StepFrameAction;
        public readonly Action<ArcThemeState> OnThemeChanged;

        public Runtime(MeetingSummary owner)
        {
            StepFrameAction = owner.StepFrame;
            OnThemeChanged = owner.OnThemeChanged;
        }
    }

    private Runtime? _rt;
    private Runtime Rt => _rt ??= new Runtime(this);

    // ---- Refs (lazily allocated so discarded parent-rebuild carriers allocate zero engines/caches/refs) ----
    private Ref<Element> _rootRef => Rt.RootRef;
    private Ref<Element> _loadingPanelRef => Rt.LoadingPanelRef;
    private Ref<Element> _loadingSurfaceRef => Rt.LoadingSurfaceRef;
    private Ref<Element> _notesPanelRef => Rt.NotesPanelRef;
    private Ref<Element> _summarySectionRef => Rt.SummarySectionRef;
    private Ref<Element> _decisionsSectionRef => Rt.DecisionsSectionRef;
    private Ref<Element> _actionsSectionRef => Rt.ActionsSectionRef;
    private Ref<Element> _errorPanelRef => Rt.ErrorPanelRef;
    private Ref<Element> _errorMessageRef => Rt.ErrorMessageRef;
    private Ref<Element> _emptyPanelRef => Rt.EmptyPanelRef;
    private Ref<Element> _counterSurfaceRef => Rt.CounterSurfaceRef;
    private Ref<Element> _copyBtnRef => Rt.CopyBtnRef;
    private Ref<Element> _copySurfaceRef => Rt.CopySurfaceRef;
    private Ref<Element> _regenBtnRef => Rt.RegenBtnRef;
    private Ref<Element> _announcerRef => Rt.AnnouncerRef;

    // ---- Retained engines & caches ----
    private MeetingSummaryIconCache _iconCache => Rt.IconCache;
    private MeetingSummaryLoadingEngine _loadingEngine => Rt.LoadingEngine;
    private MeetingSummaryCounterEngine _counterEngine => Rt.CounterEngine;
    private MeetingSummaryCopyEngine _copyEngine => Rt.CopyEngine;
    private MeetingSummaryStream _stream => Rt.Stream;

    private List<LineRowController> _rows => Rt.Rows;
    private List<LineRowController> _actionRows => Rt.ActionRows;
    private HashSet<string> _doneIds => Rt.DoneIds;
    private HashSet<string> _seededIds => Rt.SeededIds;
    private Dictionary<(string ItemId, string TargetId), (MeetingSummarySendState State, MeetingSummarySendResult? Result)> _sendStates => Rt.SendStates;
    private List<IDisposable> _sendTimers => Rt.SendTimers;
    private List<string> _announcementHistory => Rt.AnnouncementHistory;

    // ---- Backing fields with explicit-set tracking ----
    private MeetingSummaryData? _meeting;
    private bool _meetingExplicit;
    private MeetingSummarySimulation? _simulation;
    private bool _simulationExplicit;
    private MeetingSummarySimulation? _cachedDefaultSim;
    private MeetingSummaryData? _snapshot;
    // ---- Runtime state (no per-frame State<T>!) ----
    private State<int> _structuralRevision => Rt.StructuralRevision;
    private MeetingSummaryStatus _ownStatus = MeetingSummaryStatus.Ready;
    private string? _ownError;
    private string? _expandedQuoteId;
    private bool _streamSession;
    private bool _summarizerRunning;
    private bool _interacted;
    private bool _sampleMovesPlayed;
    private int _simulatedSendCounter;
    private string? _lastCopiedText;

    // Panel fade-in animation state
    private double _panelFadeElapsed = MeetingSummaryTokens.PanelFadeSeconds;
    private bool _panelFading;
    private MeetingSummaryStatus _lastShownPanelStatus = MeetingSummaryStatus.Ready;
    private bool _lastShownEmpty;

    // Unified UIClock loop + one-shot timers
    private Action _stepFrameAction => Rt.StepFrameAction;
    private Action<ArcThemeState> _onThemeChanged => Rt.OnThemeChanged;
    private IDisposable? _animLoop;
    private DemoViewport? _viewport;
    private IDisposable? _passTimer;
    private IDisposable? _streamTimer;
    private IDisposable? _sampleTimer;
    private CancellationTokenSource _lifetime
    {
        get => Rt.Lifetime;
        set => Rt.Lifetime = value;
    }
    private TimeSpan _lastFrameTime;
    private bool _hasLastFrameTime;
    private bool _themeSubscribed;

    public MeetingSummary()
    {
    }

    // ---- Public API (100% backward compatible + 1:1 TKCode.Arc parity) ----

    /// <summary>Structured meeting notes; defaults to realistic sample notes when null (unless <see cref="Simulation"/> is explicitly set to null).</summary>
    public MeetingSummaryData? Meeting
    {
        get => _meeting;
        set
        {
            _meeting = value;
            _meetingExplicit = true;
        }
    }

    /// <summary>Use a compact meeting header, inline task metadata and unboxed task rows.</summary>
    public bool Compact { get; set; }

    /// <summary>Keep the checked state of matching action items across regeneration.</summary>
    public bool PreserveCheckedItems { get; set; }

    /// <summary>Explicit status override. Leave null to let AutoPlay / Regenerate / Summarizer drive the status.</summary>
    public MeetingSummaryStatus? Status { get; set; }

    /// <summary>Error message when status is <see cref="MeetingSummaryStatus.Error"/>.</summary>
    public string? ErrorText { get; set; }

    /// <summary>Model name credited in the footer.</summary>
    public string ModelName { get; set; } = "Claude Sonnet 4";

    /// <summary>Issue tracker target label shown on the primary Send button when <see cref="SendTargets"/> is null.</summary>
    public string SendTargetName { get; set; } = "Linear";

    /// <summary>Optional transcript word count override; falls back to <see cref="MeetingSummaryData.TranscriptWords"/>.</summary>
    public int TranscriptWords { get; set; }

    /// <summary>When true and <see cref="Status"/> is null, plays the summarizing pass + word stream automatically on mount.</summary>
    public bool AutoPlay { get; set; } = false;

    /// <summary>Stream notes in a few words at a time when transitioning from Summarizing to Ready (Full motion).</summary>
    public bool StreamIn { get; set; } = true;

    /// <summary>Destinations where action items can be sent. Defaults to primary tracker (<see cref="SendTargetName"/>) and <see cref="MeetingSummarySendTarget.Docs"/>.</summary>
    public IReadOnlyList<MeetingSummarySendTarget>? SendTargets { get; set; }

    /// <summary>Optional async streaming summarizer producing progressive <see cref="MeetingSummaryData"/> snapshots.</summary>
    public Func<CancellationToken, IAsyncEnumerable<MeetingSummaryData>>? Summarizer { get; set; }

    /// <summary>Optional async send handler for action items. When null, sends are simulated on <see cref="UIClock"/>.</summary>
    public Func<MeetingActionItem, MeetingSummarySendTarget, CancellationToken, Task<MeetingSummarySendResult?>>? SendHandler { get; set; }

    /// <summary>Simulation played when <see cref="Meeting"/> and <see cref="Summarizer"/> are null. Explicitly set to null to show the Empty (no-transcript) state.</summary>
    public MeetingSummarySimulation? Simulation
    {
        get => _simulation;
        set
        {
            _simulation = value;
            _simulationExplicit = true;
        }
    }

    /// <summary>Localizable labels and announcement formatters.</summary>
    private MeetingSummaryLabels? _labelsOverride;
    [System.Diagnostics.CodeAnalysis.AllowNull]
    public MeetingSummaryLabels Labels
    {
        get => _labelsOverride ?? MeetingSummaryLabels.FromLocalization(ArcLocalization.ResolveManager(this));
        set { _labelsOverride = value; }
    }

    private MeetingSummaryLabels EffectiveLabels =>
        _labelsOverride ?? MeetingSummaryLabels.ResolveCached(ArcLocalization.ResolveManager(this));

    /// <summary>Optional motion level override (defaults to current <see cref="ArcThemeManager.Current"/> motion level).</summary>
    public ArcMotionLevel? MotionLevelOverride { get; set; }

    /// <summary>Invoked when an action item is checked or unchecked.</summary>
    public Action<MeetingActionItem, bool>? OnActionItemChanged { get; set; }

    /// <summary>Invoked when an action item is exported to the tracker (legacy 2-arg callback).</summary>
    public Action<MeetingActionItem, string>? OnSendActionItem { get; set; }

    /// <summary>Invoked when an action item send completes (full TKCode.Arc signature).</summary>
    public Action<MeetingActionItem, MeetingSummarySendTarget, MeetingSummarySendResult?, bool>? OnActionItemSent { get; set; }

    /// <summary>Invoked when the user clicks Regenerate or Try again.</summary>
    public Action? OnRegenerate { get; set; }

    /// <summary>Invoked when the user copies the plain-text notes.</summary>
    public Action<string>? OnCopy { get; set; }

    /// <summary>Invoked when a transcript quote is opened.</summary>
    public Action<MeetingSummaryPoint, MeetingSummaryQuote>? OnQuoteOpened { get; set; }

    /// <summary>Invoked once the component is mounted.</summary>
    public Action<MeetingSummary>? OnReady { get; set; }

    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    // ---- Internal inspection surface for fidelity & performance tests ----
    internal int BuildCount { get; private set; }
    internal bool IsStreaming => _streamSession;
    internal MeetingSummaryStream Stream => _stream;
    internal Task SummarizerCompletion { get; private set; } = Task.CompletedTask;
    internal MeetingSummaryStatus EffectiveStatus => Status ?? _ownStatus;
    internal string? ExpandedQuoteId => _expandedQuoteId;
    internal string? LastAnnouncement => _announcementHistory.Count > 0 ? _announcementHistory[^1] : null;
    internal IReadOnlyList<string> AnnouncementHistory => _announcementHistory;
    internal string? LastCopiedText => _lastCopiedText;
    internal bool IsCopiedVisual => _copyEngine.IsCopied;
    internal int DoneCount => _counterEngine.DoneCount;
    internal int ActionItemCount => _actionRows.Count;
    internal bool HasActiveAnimationLoop => _animLoop is not null;
    internal bool HasActiveTimers => _passTimer is not null || _streamTimer is not null || _sampleTimer is not null || _sendTimers.Count > 0;
    internal bool IsDone(string actionItemId) => _doneIds.Contains(actionItemId);
    internal double GetActionStrikeProgress(string actionItemId) => FindActionRow(actionItemId)?.LineEngine.StrikeProgress ?? 0.0;
    internal double GetActionCheckFillProgress(string actionItemId) => FindActionRow(actionItemId)?.CheckEngine?.FillProgress ?? 0.0;
    internal double GetActionCheckDrawProgress(string actionItemId) => FindActionRow(actionItemId)?.CheckEngine?.DrawProgress ?? 0.0;
    internal string GetRowShownText(int rowIndex) => rowIndex >= 0 && rowIndex < _rows.Count ? _rows[rowIndex].LineEngine.ShownText : string.Empty;
    internal MeetingSummarySendState GetSendState(string itemId, string targetId)
        => _sendStates.TryGetValue((itemId, targetId), out var rec) ? rec.State : MeetingSummarySendState.Idle;
    internal string? GetSendReference(string itemId, string targetId)
        => _sendStates.TryGetValue((itemId, targetId), out var rec) ? rec.Result?.Reference : null;

    internal MeetingSummarySimulation? EffectiveSimulation
    {
        get
        {
            if (_meeting is not null || Summarizer is not null) return null;
            if (_simulationExplicit) return _simulation;
            if (_meetingExplicit) return null;
            return _cachedDefaultSim ??= MeetingSummaryFormat.CreateDefaultSimulation();
        }
    }

    internal MeetingSummaryData EffectiveMeeting
    {
        get
        {
            if (_snapshot is not null) return _snapshot;
            if (_meeting is not null) return _meeting;
            if (EffectiveSimulation is { Meeting: not null } sim) return sim.Meeting;
            if (!_meetingExplicit && !_simulationExplicit && Summarizer is null) return MeetingSummaryFormat.DefaultMeeting;
            return MeetingSummaryFormat.EmptyMeeting;
        }
    }

    internal string EffectiveModelName
    {
        get
        {
            if (!string.IsNullOrWhiteSpace(ModelName)) return ModelName;
            return EffectiveSimulation?.ModelName ?? string.Empty;
        }
    }

    internal IReadOnlyList<MeetingSummarySendTarget> EffectiveSendTargets
    {
        get
        {
            if (SendTargets is not null) return SendTargets;
            string primaryName = string.IsNullOrWhiteSpace(SendTargetName) ? "Linear" : SendTargetName;
            return
            [
                new MeetingSummarySendTarget("issues", primaryName, ArcIcons.CircleDot),
                MeetingSummarySendTarget.Docs,
            ];
        }
    }

    private ArcMotionLevel EffectiveMotionLevel => MotionLevelOverride ?? ArcThemeManager.Current.MotionLevel;

    // ---- Lifecycle ----

    protected override void OnMount()
    {
        if (!_themeSubscribed)
        {
            ArcThemeManager.Changed += _onThemeChanged;
            _themeSubscribed = true;
        }
        if (_lifetime.IsCancellationRequested)
        {
            _lifetime = new CancellationTokenSource();
        }

        if (Status is null && AutoPlay && (EffectiveMeeting is { IsEmpty: false } || Summarizer is not null))
        {
            StartPass();
        }
        else
        {
            _ownStatus = Status ?? MeetingSummaryStatus.Ready;
            ApplyStatusToDom(animate: false);
            if (EffectiveStatus == MeetingSummaryStatus.Summarizing)
            {
                EnsureAnimLoop();
            }
        }

        ApplyQuoteStylesToDom();
        OnReady?.Invoke(this);
    }

    protected override void OnUnmount()
    {
        if (_themeSubscribed)
        {
            ArcThemeManager.Changed -= _onThemeChanged;
            _themeSubscribed = false;
        }
        CancelQuoteIntent();
        StopListeningForDismissal();
        CancelAllWork();
        _iconCache.Clear();
    }

    private void OnThemeChanged(ArcThemeState _)
    {
        if (!IsMounted) return;
        InvalidateAllSurfaces();
        ApplyQuoteStylesToDom();
        if (EffectiveMotionLevel != ArcMotionLevel.Full)
        {
            SnapAllAnimations();
            if (!HasAnyActiveAnimation())
            {
                StopAnimLoop();
            }
        }
    }

    // ---- Public Commands ----

    /// <summary>Raises <see cref="OnRegenerate"/> and replays the summarizing + streaming pass when status is self-driven.</summary>
    public void Regenerate()
    {
        _interacted = true;
        CloseQuote();
        OnRegenerate?.Invoke();
        if (Status is not null)
        {
            return;
        }

        CancelAllWork();
        if (!PreserveCheckedItems)
        {
            _doneIds.Clear();
            _seededIds.Clear();
        }
        _sendStates.Clear();
        _simulatedSendCounter = 0;
        _snapshot = null;
        _ownError = null;

        // Reset row visual states in-place (0 DOM rebuilds!)
        var data = EffectiveMeeting;
        for (int i = 0; i < _actionRows.Count; i++)
        {
            var row = _actionRows[i];
            var item = row.ActionItem!;
            if (_seededIds.Add(item.Id) && item.IsDone)
            {
                _doneIds.Add(item.Id);
            }
            bool done = _doneIds.Contains(item.Id);
            row.CheckEngine?.SetChecked(done, animate: false, EffectiveMotionLevel);
            row.LineEngine.SetDone(done, animate: false, EffectiveMotionLevel);
            row.CheckBtnRef?.Current?.SetAttributeOverride("aria-checked", done ? "true" : "false");
            for (int s = 0; s < row.Sends.Count; s++)
            {
                row.Sends[s].Engine.SetState(MeetingSummarySendState.Idle, null, EffectiveLabels, EffectiveMotionLevel);
                UpdateSendButtonDom(row.Sends[s]);
            }
        }
        UpdateDoneCounter(animate: false);
        StartPass();
    }

    /// <summary>Copies the formatted plain-text notes, triggers the Copy → Check morph, and invokes <see cref="OnCopy"/>.</summary>
    public void CopyNotes()
    {
        var data = EffectiveMeeting;
        if (EffectiveStatus != MeetingSummaryStatus.Ready || data.IsEmpty)
        {
            return;
        }
        _interacted = true;
        string plain = MeetingSummaryFormat.PlainText(data, EffectiveLabels, item => _doneIds.Contains(item.Id));
        _lastCopiedText = plain;
        _copyEngine.Trigger(EffectiveMotionLevel);
        InvalidateSurface(_copySurfaceRef);
        EnsureAnimLoop();
        Announce(EffectiveLabels.AnnounceCopied);
        if (Root?.Input.Clipboard is { } clipboard) _ = clipboard.SetTextAsync(plain);
        OnCopy?.Invoke(plain);
    }

    /// <summary>Toggles an action item's checked state by id (0 DOM rebuilds).</summary>
    public void ToggleActionItem(string actionItemId)
    {
        var row = FindActionRow(actionItemId);
        if (row is null) return;
        _interacted = true;
        ToggleActionRow(row, raiseEvent: true);
    }

    /// <summary>Triggers sending an action item to a target by ids (0 DOM rebuilds).</summary>
    public void SendActionItem(string actionItemId, string targetId)
    {
        var row = FindActionRow(actionItemId);
        if (row is null) return;
        for (int i = 0; i < row.Sends.Count; i++)
        {
            if (string.Equals(row.Sends[i].Engine.Target.Id, targetId, StringComparison.Ordinal))
            {
                _interacted = true;
                TriggerSend(row.Sends[i]);
                return;
            }
        }
    }

    /// <summary>Opens or toggles a transcript quote by point/action id (0 DOM rebuilds).</summary>
    public void ToggleQuote(string pointId)
    {
        _interacted = true;
        CancelQuoteIntent();
        if ((!Compact || _quotePinned) && string.Equals(_expandedQuoteId, pointId, StringComparison.Ordinal))
        {
            CloseQuote();
            return;
        }
        _quotePinned = Compact;
        OpenQuote(pointId);
    }

    /// <summary>Closes any open transcript quote (0 DOM rebuilds).</summary>
    public void CloseQuote()
    {
        CancelQuoteIntent();
        StopListeningForDismissal();
        _quotePinned = false;
        if (_expandedQuoteId is null) return;
        _expandedQuoteId = null;
        ApplyQuoteStylesToDom();
    }

    // ---- Pass, Streaming & Summarizer ----

    private void StartPass()
    {
        var before = EffectiveStatus;
        _ownError = null;
        _ownStatus = MeetingSummaryStatus.Summarizing;
        _loadingEngine.Label = EffectiveLabels.Summarizing;
        _loadingEngine.Reset();
        ApplyStatusToDom(animate: before != MeetingSummaryStatus.Summarizing);
        Announce(EffectiveLabels.AnnounceSummarizing);
        EnsureAnimLoop();

        if (Summarizer is { } summarizer)
        {
            SummarizerCompletion = RunSummarizerAsync(summarizer, _lifetime.Token);
            return;
        }

        var clock = Root?.Clock;
        if (clock is null)
        {
            TransitionToReady(fromSummarizing: true);
            return;
        }

        _passTimer?.Dispose();
        var duration = EffectiveSimulation?.SummarizingDuration ?? MeetingSummaryTokens.PassDuration;
        _passTimer = AiVisibleTimer.Schedule(Root, _rootRef, duration < TimeSpan.Zero ? TimeSpan.Zero : duration, () =>
        {
            _passTimer = null;
            if (!IsMounted || Status is not null) return;
            TransitionToReady(fromSummarizing: true);
        });
    }

    private async Task RunSummarizerAsync(Func<CancellationToken, IAsyncEnumerable<MeetingSummaryData>> summarizer, CancellationToken token)
    {
        bool first = true;
        _summarizerRunning = true;
        try
        {
            await foreach (var snapshot in summarizer(token).WithCancellation(token))
            {
                if (token.IsCancellationRequested || !IsMounted) return;
                _snapshot = snapshot;
                int incomingRows = snapshot.Summary.Count + snapshot.Decisions.Count + snapshot.ActionItems.Count;
                if (incomingRows != _rows.Count)
                {
                    _structuralRevision.Value = _structuralRevision.Peek() + 1;
                }
                else
                {
                    RetargetRowsInPlace(snapshot);
                }

                if (first)
                {
                    first = false;
                    TransitionToReady(fromSummarizing: true);
                }
                else if (_streamSession)
                {
                    RetargetStream();
                }
            }
            _summarizerRunning = false;
            if (token.IsCancellationRequested || !IsMounted) return;
            if (first)
            {
                TransitionToReady(fromSummarizing: true);
            }
            else if (!_streamSession)
            {
                AnnounceReady();
            }
            else if (_stream.IsDone)
            {
                FinishStream();
            }
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested)
        {
            _summarizerRunning = false;
        }
        catch (Exception ex)
        {
            _summarizerRunning = false;
            if (token.IsCancellationRequested || !IsMounted) return;
            StopStream(finish: true);
            _ownError = ex.Message;
            _ownStatus = MeetingSummaryStatus.Error;
            ApplyStatusToDom(animate: true);
            Announce(EffectiveLabels.AnnounceError);
        }
    }

    private void RetargetRowsInPlace(MeetingSummaryData snapshot)
    {
        int idx = 0;
        for (int i = 0; i < snapshot.Summary.Count && idx < _rows.Count; i++, idx++)
        {
            var pt = snapshot.Summary[i];
            _rows[idx].Id = pt.Id;
            _rows[idx].Text = pt.Text;
            _rows[idx].Quote = pt.Quote;
            _rows[idx].Point = pt;
        }
        for (int i = 0; i < snapshot.Decisions.Count && idx < _rows.Count; i++, idx++)
        {
            var pt = snapshot.Decisions[i];
            _rows[idx].Id = pt.Id;
            _rows[idx].Text = pt.Text;
            _rows[idx].Quote = pt.Quote;
            _rows[idx].Point = pt;
        }
        for (int i = 0; i < snapshot.ActionItems.Count && idx < _rows.Count; i++, idx++)
        {
            var item = snapshot.ActionItems[i];
            _rows[idx].Id = item.Id;
            _rows[idx].Text = item.Text;
            _rows[idx].Quote = item.Quote;
            _rows[idx].ActionItem = item;
        }
    }

    private void TransitionToReady(bool fromSummarizing)
    {
        _ownStatus = MeetingSummaryStatus.Ready;
        ApplyStatusToDom(animate: fromSummarizing);

        var data = EffectiveMeeting;
        bool shouldStream = fromSummarizing && StreamIn && EffectiveMotionLevel == ArcMotionLevel.Full && !data.IsEmpty && _rows.Count > 0;
        if (!shouldStream)
        {
            for (int i = 0; i < _rows.Count; i++)
            {
                _rows[i].LineEngine.SetText(_rows[i].Text);
                _rows[i].IsStreaming = false;
                ApplyRowStreamingDom(_rows[i]);
                InvalidateSurface(_rows[i].LineSurfaceRef);
            }
            if (!_summarizerRunning)
            {
                AnnounceReady();
                ScheduleSampleMoves();
            }
            return;
        }

        _streamSession = true;
        var targets = new List<string>(_rows.Count);
        for (int i = 0; i < _rows.Count; i++)
        {
            targets.Add(_rows[i].Text);
        }
        _stream.Start(targets);
        for (int i = 0; i < _rows.Count; i++)
        {
            _rows[i].LineEngine.SetText(string.Empty);
            _rows[i].IsStreaming = !_stream.IsLineDone(i);
            ApplyRowStreamingDom(_rows[i]);
            InvalidateSurface(_rows[i].LineSurfaceRef);
        }
        RevealSections();
        ScheduleStreamTick();
        EnsureAnimLoop();
    }

    private void RetargetStream()
    {
        var targets = new List<string>(_rows.Count);
        for (int i = 0; i < _rows.Count; i++)
        {
            targets.Add(_rows[i].Text);
        }
        _stream.Retarget(targets);
        for (int i = 0; i < _rows.Count; i++)
        {
            string shown = _stream.ShownText(i);
            if (!string.Equals(_rows[i].LineEngine.ShownText, shown, StringComparison.Ordinal))
            {
                _rows[i].LineEngine.SetText(shown);
                InvalidateSurface(_rows[i].LineSurfaceRef);
            }
            bool streaming = !_stream.IsLineDone(i);
            if (_rows[i].IsStreaming != streaming)
            {
                _rows[i].IsStreaming = streaming;
                ApplyRowStreamingDom(_rows[i]);
            }
        }
        RevealSections();
        if (_streamTimer is null && !_stream.IsDone)
        {
            ScheduleStreamTick();
        }
    }

    private void ScheduleStreamTick()
    {
        _streamTimer?.Dispose();
        _streamTimer = null;
        var clock = Root?.Clock;
        if (clock is null)
        {
            FinishStream();
            return;
        }
        _streamTimer = AutoPlay && Summarizer is null
            ? AiVisibleTimer.Schedule(Root, _rootRef, MeetingSummaryStream.Interval, StreamTick)
            : clock.Schedule(MeetingSummaryStream.Interval, StreamTick);
    }

    internal void StreamTick()
    {
        _streamTimer = null;
        if (!_streamSession || !IsMounted) return;

        var level = EffectiveMotionLevel;
        var chunks = _stream.Tick();
        for (int i = 0; i < chunks.Count; i++)
        {
            var (lineIdx, text) = chunks[i];
            if (lineIdx < _rows.Count)
            {
                var row = _rows[lineIdx];
                row.LineEngine.Append(text, fade: true, level);
                if (row.LineSurfaceRef.Current is DrawingSurfaceElement dse)
                {
                    dse.InvalidateLayout();
                }
            }
        }

        for (int i = 0; i < _rows.Count; i++)
        {
            bool streaming = !_stream.IsLineDone(i);
            if (_rows[i].IsStreaming != streaming)
            {
                _rows[i].IsStreaming = streaming;
                ApplyRowStreamingDom(_rows[i]);
            }
        }

        RevealSections();
        EnsureAnimLoop();

        if (!_stream.IsDone)
        {
            ScheduleStreamTick();
        }
        else if (!_summarizerRunning)
        {
            FinishStream();
        }
    }

    private void FinishStream()
    {
        StopStream(finish: true);
        AnnounceReady();
        ScheduleSampleMoves();
    }

    private void StopStream(bool finish)
    {
        _streamTimer?.Dispose();
        _streamTimer = null;
        if (!_streamSession) return;
        _streamSession = false;
        if (finish)
        {
            _stream.Finish();
            RevealSections();
            for (int i = 0; i < _rows.Count; i++)
            {
                if (_rows[i].LineEngine.ShownText != _rows[i].Text) _rows[i].LineEngine.SetText(_rows[i].Text);
                _rows[i].IsStreaming = false;
                ApplyRowStreamingDom(_rows[i]);
                if (_rows[i].LineSurfaceRef.Current is DrawingSurfaceElement dse)
                {
                    dse.InvalidateLayout();
                }
            }
        }
    }

    private void ScheduleSampleMoves()
    {
        if (EffectiveSimulation is not { DemonstrateTasks: true } || Status is not null || !AutoPlay || _interacted || _sampleMovesPlayed || _actionRows.Count < 2)
        {
            return;
        }
        var clock = Root?.Clock;
        if (clock is null) return;

        _sampleMovesPlayed = true;
        _sampleTimer?.Dispose();
        _sampleTimer = AiVisibleTimer.Schedule(Root, _rootRef, MeetingSummaryTokens.SampleCheckDelay, () =>
        {
            _sampleTimer = null;
            if (!IsMounted || _interacted || _actionRows.Count < 2) return;
            var second = _actionRows[1];
            if (!_doneIds.Contains(second.ActionItem!.Id))
            {
                ToggleActionRow(second, raiseEvent: false);
            }
            _sampleTimer = AiVisibleTimer.Schedule(Root, _rootRef, MeetingSummaryTokens.SampleSendDelay, () =>
            {
                _sampleTimer = null;
                if (!IsMounted || _interacted || _actionRows.Count == 0 || _actionRows[0].Sends.Count == 0) return;
                TriggerSend(_actionRows[0].Sends[0]);
            });
        });
    }

    // ---- Interactions (all 0-DOM-rebuild) ----

    private void ToggleActionRow(LineRowController row, bool raiseEvent)
    {
        var item = row.ActionItem;
        if (item is null) return;

        bool next = !_doneIds.Contains(item.Id);
        if (next) _doneIds.Add(item.Id);
        else _doneIds.Remove(item.Id);

        var level = EffectiveMotionLevel;
        row.CheckEngine?.SetChecked(next, animate: true, level);
        row.LineEngine.SetDone(next, animate: true, level);
        row.CheckBtnRef?.Current?.SetAttributeOverride("aria-checked", next ? "true" : "false");

        InvalidateSurface(row.CheckSurfaceRef);
        InvalidateSurface(row.LineSurfaceRef);
        UpdateDoneCounter(animate: true);
        EnsureAnimLoop();

        if (raiseEvent)
        {
            OnActionItemChanged?.Invoke(item, next);
        }
        Announce(EffectiveLabels.AnnounceChecked(item.Text, next));
    }

    private void TriggerSend(SendButtonController ctrl)
    {
        if (ctrl.Engine.State is MeetingSummarySendState.Sending or MeetingSummarySendState.Sent)
        {
            return;
        }

        var item = ctrl.Item;
        var target = ctrl.Engine.Target;
        var key = (item.Id, target.Id);
        var level = EffectiveMotionLevel;

        if (SendHandler is { } handler)
        {
            SetSendState(ctrl, key, MeetingSummarySendState.Sending, null, level);
            RunCustomSendAsync(ctrl, key, handler, _lifetime.Token);
            return;
        }

        // Simulated send
        var clock = Root?.Clock;
        if (clock is null)
        {
            CompleteSimulatedSend(ctrl, key);
            return;
        }

        SetSendState(ctrl, key, MeetingSummarySendState.Sending, null, level);
        IDisposable? timer = null;
        timer = clock.Schedule(MeetingSummaryTokens.SimulatedSend, () =>
        {
            if (timer is not null) _sendTimers.Remove(timer);
            if (!IsMounted) return;
            CompleteSimulatedSend(ctrl, key);
        });
        _sendTimers.Add(timer);
    }

    private void CompleteSimulatedSend(SendButtonController ctrl, (string ItemId, string TargetId) key)
    {
        var target = ctrl.Engine.Target;
        string refKey;
        if (EffectiveSimulation is { } sim)
        {
            int num = sim.FirstReferenceNumber + _simulatedSendCounter++;
            refKey = sim.Reference(target, num) ?? FormattableString.Invariant($"ARC-{num}");
        }
        else
        {
            int num = 411 + _simulatedSendCounter++;
            refKey = string.Equals(target.Id, "docs", StringComparison.OrdinalIgnoreCase)
                ? FormattableString.Invariant($"DOC-{num}")
                : FormattableString.Invariant($"ARC-{num}");
        }

        var result = new MeetingSummarySendResult(refKey);
        SetSendState(ctrl, key, MeetingSummarySendState.Sent, result, EffectiveMotionLevel);
        OnSendActionItem?.Invoke(ctrl.Item, refKey);
        OnActionItemSent?.Invoke(ctrl.Item, target, result, true);
        Announce(EffectiveLabels.AnnounceSent(target.Name, refKey) + " " + EffectiveLabels.AnnounceSimulated);
    }

    private async void RunCustomSendAsync(
        SendButtonController ctrl,
        (string ItemId, string TargetId) key,
        Func<MeetingActionItem, MeetingSummarySendTarget, CancellationToken, Task<MeetingSummarySendResult?>> handler,
        CancellationToken token)
    {
        try
        {
            var result = await handler(ctrl.Item, ctrl.Engine.Target, token);
            if (token.IsCancellationRequested || !IsMounted) return;
            SetSendState(ctrl, key, MeetingSummarySendState.Sent, result, EffectiveMotionLevel);
            string refStr = result?.Reference ?? EffectiveLabels.Sent;
            OnSendActionItem?.Invoke(ctrl.Item, refStr);
            OnActionItemSent?.Invoke(ctrl.Item, ctrl.Engine.Target, result, false);
            Announce(EffectiveLabels.AnnounceSent(ctrl.Engine.Target.Name, result?.Reference));
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested)
        {
            _sendStates.Remove(key);
            if (IsMounted)
            {
                ctrl.Engine.SetState(MeetingSummarySendState.Idle, null, EffectiveLabels, EffectiveMotionLevel);
                UpdateSendButtonDom(ctrl);
            }
        }
        catch (Exception)
        {
            if (token.IsCancellationRequested || !IsMounted) return;
            SetSendState(ctrl, key, MeetingSummarySendState.Failed, null, EffectiveMotionLevel);
            Announce(EffectiveLabels.AnnounceFailed(ctrl.Engine.Target.Name));
        }
    }

    private void SetSendState(
        SendButtonController ctrl,
        (string ItemId, string TargetId) key,
        MeetingSummarySendState state,
        MeetingSummarySendResult? result,
        ArcMotionLevel level)
    {
        _sendStates[key] = (state, result);
        ctrl.Engine.SetState(state, result, EffectiveLabels, level);
        UpdateSendButtonDom(ctrl);
        EnsureAnimLoop();
    }

    private void UpdateSendButtonDom(SendButtonController ctrl)
    {
        var state = ctrl.Engine.State;
        if (ctrl.ButtonRef.Current is { } btn)
        {
            btn.SetAttributeOverride("data-state", state.ToString().ToLowerInvariant());
            btn.SetAttributeOverride("aria-busy", state == MeetingSummarySendState.Sending ? "true" : "false");
            var tokens = ArcThemeManager.PeekTokens();
            switch (state)
            {
                case MeetingSummarySendState.Sent:
                    btn.SetStyleOverride("background-color", Compact ? "transparent" : ArcSpecialAiParts.CssColor(tokens.SuccessSubtle));
                    btn.SetStyleOverride("border-color", Compact ? ArcSpecialAiParts.CssColor(tokens.Border) : "transparent");
                    break;
                case MeetingSummarySendState.Failed:
                    btn.SetStyleOverride("background-color", ArcSpecialAiParts.CssColor(tokens.DangerSubtle));
                    btn.SetStyleOverride("border-color", "transparent");
                    break;
                default:
                    btn.SetStyleOverride("background-color", ArcSpecialAiParts.CssColor(tokens.SurfaceMuted));
                    btn.SetStyleOverride("border-color", ArcSpecialAiParts.CssColor(tokens.BorderSubtle));
                    break;
            }
        }
        if (ctrl.SurfaceRef.Current is DrawingSurfaceElement dse)
        {
            dse.InvalidateLayout();
        }
    }

    private void OpenQuote(string pointId)
    {
        if (_expandedQuoteId == pointId) return;
        if (Compact)
        {
            _quoteEnter = _expandedQuoteId is null && EffectiveMotionLevel == ArcMotionLevel.Full ? 0 : QuoteEnterDuration;
            ListenForDismissal();
        }
        _expandedQuoteId = pointId;
        ApplyQuoteStylesToDom();
        EnsureAnimLoop();
        for (int i = 0; i < _rows.Count; i++)
        {
            if (string.Equals(_rows[i].Id, pointId, StringComparison.Ordinal) && _rows[i].Quote is { } q)
            {
                var pt = _rows[i].Point ?? new MeetingSummaryPoint(_rows[i].Id, _rows[i].Text, q);
                OnQuoteOpened?.Invoke(pt, q);
                break;
            }
        }
    }

    private void ApplyQuoteStylesToDom()
    {
        var tokens = ArcThemeManager.PeekTokens();
        string accentBg = ArcSpecialAiParts.CssColor(tokens.Accent);
        string accentFg = ArcSpecialAiParts.CssColor(tokens.AccentForeground);
        string mutedBg = ArcSpecialAiParts.CssColor(tokens.SurfaceMuted);
        string mutedFg = ArcSpecialAiParts.CssColor(tokens.TextMuted);
        string rowHighlight = ArcSpecialAiParts.CssColor(tokens.SurfaceMuted, 0.55f);

        for (int i = 0; i < _rows.Count; i++)
        {
            var row = _rows[i];
            bool open = row.Quote is not null && string.Equals(_expandedQuoteId, row.Id, StringComparison.Ordinal);
            row.QuoteCardRef?.Current?.SetStyleOverride("display", open ? "flex" : "none");
            if (row.QuoteBtnRef?.Current is { } btn)
            {
                btn.SetAttributeOverride("aria-expanded", open ? "true" : "false");
                btn.SetStyleOverride("background-color", Compact ? "transparent" : open ? accentBg : mutedBg);
                btn.SetStyleOverride("color", open && !Compact ? accentFg : mutedFg);
                if (Compact && row.QuoteCardRef?.Current is { } card)
                {
                    btn.SetAttributeOverride("aria-describedby", open ? card.Id : null);
                    if (open)
                    {
                        PlaceQuote(row, card.BoundingRect.Height > 1 ? card.BoundingRect.Height : 108);
                        ApplyQuoteFrame(card);
                    }
                }
            }
            if ((Compact || !row.IsActionItem) && row.RowRef.Current is { } rowEl)
            {
                if (Compact) rowEl.SetStyleOverride("z-index", open ? "30" : "auto");
                rowEl.SetStyleOverride("background-color", open ? rowHighlight : "transparent");
            }
        }
    }

    // Anchor the first line as soon as its section starts. Future sections and tasks
    // take no space until the stream reaches them. The row keeps its metadata slot.
    private void RevealSections()
    {
        if (!Compact || _stream.Count != _rows.Count) return;
        var data = EffectiveMeeting;
        int decisions = data.Summary.Count;
        int tasks = decisions + data.Decisions.Count;
        bool reached = true;
        for (int i = 0; i < _rows.Count; ++i)
        {
            string display = reached ? "flex" : "none";
            if (i == tasks) _actionsSectionRef.Current?.SetStyleOverride("display", display);
            else if (i == decisions) _decisionsSectionRef.Current?.SetStyleOverride("display", display);
            else if (i == 0) _summarySectionRef.Current?.SetStyleOverride("display", display);
            _rows[i].RowRef.Current?.SetStyleOverride("display", display);
            reached &= _stream.IsLineDone(i);
        }
        _counterSurfaceRef.Current?.SetStyleOverride("opacity", reached ? "1" : "0");
    }

    private static readonly SpringSpec s_bodySpring = SpringSpec.FromVisual(.24, 0);

    private Div ClipBody(Div body)
    {
        // Observe the natural content separately so our animated height never
        // feeds back into the next measurement (including when the text wraps).
        var inner = new Div
        {
            Class = "relative flex w-full shrink-0 flex-col",
            Children =
            [
                body,
                new DrawingSurface
                {
                    Class = "absolute inset-0 h-full w-full pointer-events-none",
                    OnContentBoxChanged = (box, _) =>
                    {
                        if (box.Height <= 0 || Math.Abs(box.Height - Rt.BodyHeight.Target) < .25) return;
                        var level = EffectiveMotionLevel;
                        Rt.BodyHeight.AnimateTo(box.Height, s_bodySpring, Rt.AnimateHeight && level == ArcMotionLevel.Full, .25);
                        ApplyBodyHeight(level);
                        EnsureAnimLoop();
                    },
                },
            ],
        };
        var clip = new Div
        {
            Ref = Rt.BodyClip,
            Class = "flex w-full flex-col",
            Children = [inner],
        };
        clip.Attributes["data-slot"] = "arc-meeting-summary-body";
        return clip;
    }

    private void ApplyBodyHeight(ArcMotionLevel level)
    {
        if (Rt.BodyClip.Current is not { } clip) return;
        if (level != ArcMotionLevel.Full) Rt.BodyHeight.Jump(Rt.BodyHeight.Target);
        bool moving = Rt.BodyHeight.IsAnimating;
        if (!moving && !_streamSession) Rt.AnimateHeight = false;
        clip.SetStyleOverride("height", moving ? FormattableString.Invariant($"{Math.Max(0, Rt.BodyHeight.Value):0.##}px") : "auto");
        clip.SetStyleOverride("overflow", moving ? "hidden" : "visible");
    }

    private void ApplyRowStreamingDom(LineRowController row)
    {
        string opacity = row.IsStreaming ? "0" : "1";
        string pe = row.IsStreaming ? "none" : "auto";
        if (row.QuoteBtnRef?.Current is { } qBtn)
        {
            qBtn.SetStyleOverride("opacity", opacity);
            qBtn.SetStyleOverride("pointer-events", pe);
        }
        if (row.MetaRef?.Current is { } meta)
        {
            meta.SetStyleOverride("opacity", opacity);
        }
        if (row.CheckBtnRef?.Current is { } cBtn)
        {
            cBtn.SetStyleOverride("opacity", opacity);
            cBtn.SetStyleOverride("pointer-events", pe);
        }
        for (int i = 0; i < row.Sends.Count; i++)
        {
            if (row.Sends[i].ButtonRef.Current is { } sBtn)
            {
                sBtn.SetStyleOverride("opacity", opacity);
                sBtn.SetStyleOverride("pointer-events", pe);
            }
        }
    }

    private void ApplyStatusToDom(bool animate)
    {
        var status = EffectiveStatus;
        var data = EffectiveMeeting;
        bool isEmpty = status == MeetingSummaryStatus.Ready && data.IsEmpty;

        bool panelChanged = status != _lastShownPanelStatus || isEmpty != _lastShownEmpty;
        if (Compact) Rt.AnimateHeight = panelChanged && animate && Rt.BodyHeight.Target > 0;
        _lastShownPanelStatus = status;
        _lastShownEmpty = isEmpty;

        _rootRef.Current?.SetAttributeOverride("data-status", isEmpty ? "empty" : status.ToString().ToLowerInvariant());

        _loadingPanelRef.Current?.SetStyleOverride("display", status == MeetingSummaryStatus.Summarizing ? "flex" : "none");
        _notesPanelRef.Current?.SetStyleOverride("display", status == MeetingSummaryStatus.Ready && !isEmpty ? "flex" : "none");
        _errorPanelRef.Current?.SetStyleOverride("display", status == MeetingSummaryStatus.Error ? "flex" : "none");
        _emptyPanelRef.Current?.SetStyleOverride("display", isEmpty ? "flex" : "none");

        if (_errorMessageRef.Current is { } errEl)
        {
            errEl.SetAttributeOverride("data-error", ErrorText ?? _ownError ?? EffectiveLabels.ErrorFallback);
        }

        if (_regenBtnRef.Current is { } regenEl)
        {
            regenEl.SetAttributeOverride("aria-disabled", status == MeetingSummaryStatus.Summarizing ? "true" : "false");
            regenEl.SetStyleOverride("opacity", status == MeetingSummaryStatus.Summarizing ? "0.45" : "1");
            regenEl.SetStyleOverride("pointer-events", status == MeetingSummaryStatus.Summarizing ? "none" : "auto");
        }

        bool copyEnabled = status == MeetingSummaryStatus.Ready && !isEmpty;
        if (_copyBtnRef.Current is { } copyEl)
        {
            copyEl.SetAttributeOverride("aria-disabled", copyEnabled ? "false" : "true");
            copyEl.SetStyleOverride("opacity", copyEnabled ? "1" : "0.4");
            copyEl.SetStyleOverride("pointer-events", copyEnabled ? "auto" : "none");
        }

        if (panelChanged && animate && EffectiveMotionLevel == ArcMotionLevel.Full)
        {
            _panelFadeElapsed = 0.0;
            _panelFading = true;
            ApplyActivePanelOpacity(0f);
            EnsureAnimLoop();
        }
        else
        {
            _panelFading = false;
            _panelFadeElapsed = MeetingSummaryTokens.PanelFadeSeconds;
            ApplyActivePanelOpacity(1f);
        }
    }

    private void ApplyActivePanelOpacity(float opacity)
    {
        string op = opacity.ToString("0.###", CultureInfo.InvariantCulture);
        var status = EffectiveStatus;
        bool isEmpty = status == MeetingSummaryStatus.Ready && EffectiveMeeting.IsEmpty;
        if (status == MeetingSummaryStatus.Summarizing) _loadingPanelRef.Current?.SetStyleOverride("opacity", op);
        else if (status == MeetingSummaryStatus.Error) _errorPanelRef.Current?.SetStyleOverride("opacity", op);
        else if (isEmpty) _emptyPanelRef.Current?.SetStyleOverride("opacity", op);
        else _notesPanelRef.Current?.SetStyleOverride("opacity", op);
    }

    private void UpdateDoneCounter(bool animate)
    {
        int done = 0;
        for (int i = 0; i < _actionRows.Count; i++)
        {
            if (_doneIds.Contains(_actionRows[i].ActionItem!.Id))
            {
                done++;
            }
        }
        _counterEngine.SetCounts(done, _actionRows.Count, animate, EffectiveMotionLevel);
        InvalidateSurface(_counterSurfaceRef);
    }

    private void AnnounceReady()
    {
        var data = EffectiveMeeting;
        Announce(data.IsEmpty
            ? EffectiveLabels.AnnounceEmpty
            : EffectiveLabels.AnnounceReady(data.Summary.Count, data.Decisions.Count, data.ActionItems.Count));
    }

    private void Announce(string message)
    {
        if (string.IsNullOrEmpty(message)) return;
        _announcementHistory.Add(message);
        if (_announcementHistory.Count > 64)
        {
            _announcementHistory.RemoveAt(0);
        }
        _announcerRef.Current?.SetAttributeOverride("aria-label", message);
    }

    // ---- Unified UIClock Animation Loop (0 idle timers when settled!) ----

    private bool HasAnyActiveAnimation()
    {
        var level = EffectiveMotionLevel;
        if (EffectiveStatus == MeetingSummaryStatus.Summarizing && level == ArcMotionLevel.Full) return true;
        if (Rt.BodyHeight.IsAnimating) return true;
        if (_panelFading && level == ArcMotionLevel.Full) return true;
        if (_expandedQuoteId is not null && _quoteEnter < QuoteEnterDuration) return true;
        if (_copyEngine.IsAnimating(level)) return true;
        if (_counterEngine.IsAnimating(level)) return true;
        for (int i = 0; i < _rows.Count; i++)
        {
            var row = _rows[i];
            if (row.LineEngine.IsAnimating(level)) return true;
            if (row.CheckEngine is { } chk && chk.IsAnimating(level)) return true;
            for (int s = 0; s < row.Sends.Count; s++)
            {
                if (row.Sends[s].Engine.IsAnimating(level)) return true;
            }
        }
        return false;
    }

    private void EnsureAnimLoop()
    {
        if (_animLoop is not null || !IsMounted) return;
        if (!HasAnyActiveAnimation()) return;
        var clock = Root?.Clock;
        if (clock is null) return;
        _hasLastFrameTime = false;
        _animLoop = clock.Schedule(s_frameInterval, _stepFrameAction);
    }

    private void StopAnimLoop()
    {
        _viewport?.Cancel();
        _animLoop?.Dispose();
        _animLoop = null;
        _hasLastFrameTime = false;
    }

    private void StepFrame()
    {
        _animLoop = null;
        if (!IsMounted)
        {
            _hasLastFrameTime = false;
            return;
        }
        if (DemoViewport.Enabled && (_viewport ??= new(_rootRef, EnsureAnimLoop)).WaitIfHidden(Root))
        {
            _hasLastFrameTime = false;
            return;
        }
        if (!DemoViewport.Enabled && AutoPlay && Summarizer is null && !_interacted && AiVisibleTimer.WaitIfHidden(_rootRef, _stepFrameAction, out _animLoop))
        {
            _hasLastFrameTime = false;
            return;
        }
        var clock = Root?.Clock;
        TimeSpan now = clock?.Now ?? TimeSpan.Zero;
        double dt = _hasLastFrameTime ? Math.Clamp((now - _lastFrameTime).TotalSeconds, 0.001, 0.05) : 0.016;
        _lastFrameTime = now;
        _hasLastFrameTime = true;

        var level = EffectiveMotionLevel;

        if (EffectiveStatus == MeetingSummaryStatus.Summarizing)
        {
            if (_loadingEngine.Step(dt, level))
            {
                InvalidateSurface(_loadingSurfaceRef);
            }
        }

        if (_panelFading)
        {
            if (level != ArcMotionLevel.Full)
            {
                _panelFading = false;
                _panelFadeElapsed = MeetingSummaryTokens.PanelFadeSeconds;
                ApplyActivePanelOpacity(1f);
            }
            else
            {
                _panelFadeElapsed += dt;
                double p = Math.Clamp(_panelFadeElapsed / MeetingSummaryTokens.PanelFadeSeconds, 0.0, 1.0);
                ApplyActivePanelOpacity((float)MeetingSummaryEasing.Standard(p));
                if (p >= 1.0)
                {
                    _panelFading = false;
                }
            }
        }

        if (Rt.BodyHeight.Step(dt, restDelta: .25, restVelocity: 5)) ApplyBodyHeight(level);
        AnimateQuote(dt, level);
        if (_copyEngine.Step(dt, level))
        {
            InvalidateSurface(_copySurfaceRef);
        }

        if (_counterEngine.Step(dt, level))
        {
            InvalidateSurface(_counterSurfaceRef);
        }

        for (int i = 0; i < _rows.Count; i++)
        {
            var row = _rows[i];
            if (row.LineEngine.Step(dt, level))
            {
                InvalidateSurface(row.LineSurfaceRef);
            }
            if (row.CheckEngine is { } chk && chk.Step(dt, level))
            {
                InvalidateSurface(row.CheckSurfaceRef);
            }
            for (int s = 0; s < row.Sends.Count; s++)
            {
                if (row.Sends[s].Engine.Step(dt, level))
                {
                    if (row.Sends[s].Engine.ShownLabel is not null && row.Sends[s].SurfaceRef.Current is DrawingSurfaceElement send)
                        send.InvalidateLayout();
                    else
                        InvalidateSurface(row.Sends[s].SurfaceRef);
                }
            }
        }

        if (HasAnyActiveAnimation() && clock is not null)
        {
            _animLoop = clock.Schedule(s_frameInterval, _stepFrameAction);
        }
        else
        {
            _hasLastFrameTime = false;
        }
    }

    private void SnapAllAnimations()
    {
        _panelFading = false;
        ApplyActivePanelOpacity(1f);
        ApplyBodyHeight(ArcMotionLevel.Off);
        AnimateQuote(0, ArcMotionLevel.Off);
        _counterEngine.Snap();
        InvalidateSurface(_counterSurfaceRef);
        for (int i = 0; i < _rows.Count; i++)
        {
            var row = _rows[i];
            row.LineEngine.Snap();
            InvalidateSurface(row.LineSurfaceRef);
            row.CheckEngine?.Snap();
            InvalidateSurface(row.CheckSurfaceRef);
            for (int s = 0; s < row.Sends.Count; s++)
            {
                row.Sends[s].Engine.Snap();
                InvalidateSurface(row.Sends[s].SurfaceRef);
            }
        }
    }

    private void CancelAllWork()
    {
        StopAnimLoop();
        _passTimer?.Dispose();
        _passTimer = null;
        _streamTimer?.Dispose();
        _streamTimer = null;
        _sampleTimer?.Dispose();
        _sampleTimer = null;
        for (int i = 0; i < _sendTimers.Count; i++)
        {
            _sendTimers[i].Dispose();
        }
        _sendTimers.Clear();
        _streamSession = false;
        _summarizerRunning = false;
        _lifetime.Cancel();
        _lifetime.Dispose();
        _lifetime = new CancellationTokenSource();
    }

    private void InvalidateAllSurfaces()
    {
        InvalidateSurface(_loadingSurfaceRef);
        InvalidateSurface(_counterSurfaceRef);
        InvalidateSurface(_copySurfaceRef);
        for (int i = 0; i < _rows.Count; i++)
        {
            InvalidateSurface(_rows[i].LineSurfaceRef);
            InvalidateSurface(_rows[i].CheckSurfaceRef);
            for (int s = 0; s < _rows[i].Sends.Count; s++)
            {
                InvalidateSurface(_rows[i].Sends[s].SurfaceRef);
            }
        }
    }

    private static void InvalidateSurface(Ref<Element>? r)
        => (r?.Current as DrawingSurfaceElement)?.InvalidatePaint();

    private LineRowController? FindActionRow(string id)
    {
        for (int i = 0; i < _actionRows.Count; i++)
        {
            if (string.Equals(_actionRows[i].ActionItem?.Id, id, StringComparison.Ordinal))
            {
                return _actionRows[i];
            }
        }
        return null;
    }

    // ---- Single-Pass Build (0 per-frame DOM rebuilds) ----

    protected override Node Build()
    {
        _ = _structuralRevision.Value;
        BuildCount++;
        _ = _labelsOverride is null ? MeetingSummaryLabels.ResolveCached(ArcLocalization.ResolveManager(this)) : null;

        var data = EffectiveMeeting;
        var labels = EffectiveLabels;
        var status = EffectiveStatus;
        bool isEmpty = status == MeetingSummaryStatus.Ready && data.IsEmpty;
        var targets = EffectiveSendTargets;

        _rows.Clear();
        _actionRows.Clear();
        _loadingEngine.Label = labels.Summarizing;
        _loadingEngine.Compact = Compact;
        _counterEngine.Compact = Compact;

        // ---- Header ----
        var platformGlyph = data.PlatformMark ?? MeetingSummaryTokens.VideoGlyph;
        var markTile = new Div
        {
            Class = Compact ? "inline-flex size-5 shrink-0 items-center justify-center self-start mt-0.5" : "inline-flex size-9 shrink-0 items-center justify-center rounded-[10px] bg-accent-subtle text-accent",
            Children = [ArcSpecialAiParts.Glyph(platformGlyph, "size-[18px] shrink-0 pointer-events-none")],
        };
        markTile.Attributes["data-slot"] = "arc-meeting-summary-mark";

        string metaText = MeetingSummaryFormat.HeaderMeta(Compact ? data with { Platform = string.Empty } : data, labels);
        var timeRow = new Div { Class = "flex flex-wrap items-center gap-x-2" };
        foreach (string value in metaText.Split('·', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
        {
            var part = new Div { Class = "inline-flex h-5 items-center gap-2" };
            if (timeRow.Children.Count > 0) part.Children.Add(new Span { Class = "block size-[3px] shrink-0 rounded-full bg-muted opacity-70" });
            part.Children.Add(new UIText(value) { Class = "text-xs text-secondary" });
            timeRow.Children.Add(part);
        }
        markTile.AriaLabel = data.Platform;
        var titleCol = new Div
        {
            Class = "flex min-w-0 flex-1 flex-col gap-0.5",
            Children =
            [
                new UIText(data.Title) { Class = Compact ? "truncate text-sm font-medium leading-[15px] text-foreground" : "truncate text-[15px] font-semibold leading-[22px] text-foreground" },
                Compact ? timeRow : new UIText(metaText) { Class = "truncate text-xs text-muted tabular-nums" },
            ],
        };

        var attendeeStack = BuildAttendeeStack(data.Attendees, labels);

        var header = new Div
        {
            Class = Compact
                ? "flex flex-wrap items-center gap-3 border-b border-border-subtle px-5 pt-[18px] pb-4"
                : "flex flex-wrap items-center gap-3 border-b border-border-subtle px-5 py-4 min-h-[72px]",
            Children = [markTile, titleCol, attendeeStack],
        };
        header.Attributes["data-slot"] = "arc-meeting-summary-header";

        // ---- Body: 1. Loading Panel (retained DrawingSurface shimmer + 3 skeletons) ----
        var loadingSurface = new DrawingSurface(ctx =>
        {
            _loadingEngine.Paint(ctx.DrawingContext, ctx.TextEngine, new Size(ctx.ContentBox.Width, ctx.ContentBox.Height), ArcThemeManager.PeekTokens(), EffectiveMotionLevel, _iconCache);
        })
        {
            Ref = _loadingSurfaceRef,
            Measure = ctx => new Size(float.IsFinite(ctx.AvailableWidth) && ctx.AvailableWidth > 1f ? ctx.AvailableWidth : 480f, Compact ? 32f : 100f),
            Role = Role.Image,
            Class = "block w-full select-none pointer-events-none",
        };
        loadingSurface.Attributes["aria-hidden"] = "true";

        var loadingPanel = new Div
        {
            Ref = _loadingPanelRef,
            Class = "flex flex-col gap-2",
            Children = [loadingSurface],
        };
        loadingPanel.Attributes["data-slot"] = "arc-meeting-summary-loading";
        loadingPanel.Style = status == MeetingSummaryStatus.Summarizing ? "display:flex;" : "display:none;";

        // ---- Body: 2. Notes Panel (Summary, Decisions, Action Items) ----
        var summaryNodes = new NodeList();
        for (int i = 0; i < data.Summary.Count; i++)
        {
            summaryNodes.Add(BuildPointRow(data, data.Summary[i], isDecision: false, labels));
        }

        var decisionNodes = new NodeList();
        for (int i = 0; i < data.Decisions.Count; i++)
        {
            decisionNodes.Add(BuildPointRow(data, data.Decisions[i], isDecision: true, labels));
        }

        var actionNodes = new NodeList();
        int initialDone = 0;
        for (int i = 0; i < data.ActionItems.Count; i++)
        {
            var item = data.ActionItems[i];
            if (_seededIds.Add(item.Id) && item.IsDone)
            {
                _doneIds.Add(item.Id);
            }
            bool done = _doneIds.Contains(item.Id);
            if (done) initialDone++;
            actionNodes.Add(BuildActionRow(data, item, done, targets, labels));
        }
        _counterEngine.SetCounts(initialDone, data.ActionItems.Count, animate: false, EffectiveMotionLevel);

        var counterSurface = new DrawingSurface(ctx =>
        {
            _counterEngine.Paint(ctx.DrawingContext, ctx.TextEngine, new Size(ctx.ContentBox.Width, ctx.ContentBox.Height), ArcThemeManager.PeekTokens());
        })
        {
            Ref = _counterSurfaceRef,
            Measure = ctx => _counterEngine.Measure(ctx.TextEngine),
            Role = Role.Image,
            Class = "block shrink-0 select-none pointer-events-none",
        };
        counterSurface.Attributes["data-slot"] = "arc-meeting-summary-counter";

        var summarySection = new Div
        {
            Ref = _summarySectionRef,
            Class = Compact ? "flex flex-col gap-px" : "flex flex-col gap-1.5",
            Children =
            [
                new UIText(labels.Summary) { Class = Compact ? "text-xs font-medium text-foreground" : "text-xs font-medium text-muted" },
                new Div { Class = "flex flex-col gap-1", Children = summaryNodes },
            ],
        };
        if (data.Summary.Count == 0) summarySection.Style = "display:none;";

        var decisionsSection = new Div
        {
            Ref = _decisionsSectionRef,
            Class = Compact ? "flex flex-col gap-px" : "flex flex-col gap-1.5",
            Children =
            [
                new UIText(labels.Decisions) { Class = Compact ? "text-xs font-medium text-foreground" : "text-xs font-medium text-muted" },
                new Div { Class = "flex flex-col gap-1", Children = decisionNodes },
            ],
        };
        if (data.Decisions.Count == 0) decisionsSection.Style = "display:none;";

        var actionsSection = new Div
        {
            Ref = _actionsSectionRef,
            Class = Compact ? "flex flex-col gap-1" : "flex flex-col gap-1.5",
            Children =
            [
                new Div
                {
                    Class = Compact ? "flex h-5 items-center justify-between gap-2" : "flex items-center justify-between gap-2",
                    Children =
                    [
                        new UIText(labels.ActionItems) { Class = Compact ? "text-xs font-medium text-foreground" : "text-xs font-medium text-muted" },
                        counterSurface,
                    ],
                },
                new Div { Class = Compact ? "flex flex-col" : "flex flex-col gap-1.5", Children = actionNodes },
            ],
        };
        if (data.ActionItems.Count == 0) actionsSection.Style = "display:none;";

        var notesPanel = new Div
        {
            Ref = _notesPanelRef,
            Class = Compact ? "flex flex-col gap-[19px]" : "flex flex-col gap-4",
            Children = [summarySection, decisionsSection, actionsSection],
        };
        notesPanel.Attributes["data-slot"] = "arc-meeting-summary-notes";
        notesPanel.Style = status == MeetingSummaryStatus.Ready && !isEmpty ? "display:flex;" : "display:none;";

        // ---- Body: 3. Error Panel ----
        var tryAgainBtn = new UIButton
        {
            Class = Compact
                ? "ml-7 mt-2.5 inline-flex h-8 w-fit items-center gap-2 rounded-[12px] border border-border bg-surface px-3 text-[13px] font-medium text-foreground hover:bg-surface-muted cursor-pointer"
                : "ml-6 mt-1 inline-flex h-7 w-fit items-center gap-1.5 rounded-control border border-border bg-surface-muted px-3 text-xs font-medium text-foreground hover:bg-surface cursor-pointer",
            OnClick = _ => Regenerate(),
            Children = Compact
                ? [ArcSpecialAiParts.Glyph(AiMarks.Regenerate, "size-3.5"), new UIText(labels.TryAgain)]
                : [new UIText(labels.TryAgain)],
        };
        tryAgainBtn.Attributes["data-slot"] = "arc-meeting-summary-try-again";

        var errorPanel = new Div
        {
            Ref = _errorPanelRef,
            Class = Compact ? "flex flex-col gap-0.5 pt-1 pb-[3px]" : "flex flex-col gap-1.5 py-2",
            Children =
            [
                new Div
                {
                    Class = Compact ? "flex h-5 items-center gap-3" : "flex items-center gap-2",
                    Children =
                    [
                        ArcSpecialAiParts.Glyph(ArcIcons.CircleAlert, "size-4 shrink-0 text-danger pointer-events-none"),
                        new UIText(labels.ErrorTitle) { Class = Compact ? "text-[13px] font-medium text-foreground" : "text-[13.5px] font-medium text-foreground" },
                    ],
                },
                new Div
                {
                    Ref = _errorMessageRef,
                    Class = Compact ? "ml-7 text-xs leading-5 text-secondary" : "ml-6 text-xs leading-relaxed text-secondary",
                    Children = [new UIText(ErrorText ?? _ownError ?? labels.ErrorFallback)],
                },
                tryAgainBtn,
            ],
        };
        errorPanel.Attributes["data-slot"] = "arc-meeting-summary-error";
        errorPanel.Style = status == MeetingSummaryStatus.Error ? "display:flex;" : "display:none;";

        // ---- Body: 4. Empty Panel ----
        var emptyPanel = new Div
        {
            Ref = _emptyPanelRef,
            Class = Compact ? "flex flex-col gap-0.5 pt-1 pb-[3px]" : "flex flex-col gap-1 py-2",
            Children =
            [
                new Div
                {
                    Class = Compact ? "flex h-5 items-center gap-3" : "flex items-center gap-2",
                    Children =
                    [
                        ArcSpecialAiParts.Glyph(Compact ? MeetingSummaryTokens.MutedMic : ArcIcons.FileText, "size-4 shrink-0 text-muted pointer-events-none"),
                        new UIText(labels.EmptyTitle) { Class = Compact ? "text-[13px] font-medium text-foreground" : "text-[13.5px] font-medium text-foreground" },
                    ],
                },
                new UIText(labels.EmptyText) { Class = Compact ? "ml-7 text-xs leading-5 text-secondary" : "ml-6 text-xs leading-relaxed text-secondary" },
            ],
        };
        emptyPanel.Attributes["data-slot"] = "arc-meeting-summary-empty";
        emptyPanel.Style = isEmpty ? "display:flex;" : "display:none;";

        var body = new Div
        {
            Class = Compact && !isEmpty && status == MeetingSummaryStatus.Ready ? "px-5 pt-4 pb-2.5" : "px-5 py-4",
            Children = [loadingPanel, notesPanel, errorPanel, emptyPanel],
        };

        // ---- Footer ----
        int words = TranscriptWords > 0 ? TranscriptWords : data.TranscriptWords;
        string creditText = MeetingSummaryFormat.FooterCredit(EffectiveModelName, words, labels);
        var creditRow = new Div
        {
            Class = "flex min-w-0 flex-1 items-center gap-1.5",
            Children =
            [
                ArcSpecialAiParts.Glyph(EffectiveModelName.StartsWith("Claude", StringComparison.Ordinal) ? AiMarks.Claude : ArcIcons.Sparkles,
                    "size-3.5 shrink-0 text-accent pointer-events-none"),
                new UIText(Compact ? labels.SummarizedBy(EffectiveModelName) : creditText)
                {
                    Class = "min-w-0 truncate text-xs text-secondary tabular-nums",
                },
            ],
        };
        if (Compact && words > 0)
        {
            creditRow.Children.Add(new Span { Class = "block size-[3px] shrink-0 rounded-full bg-muted opacity-70" });
            creditRow.Children.Add(new UIText(labels.Words(words)) { Class = "shrink-0 text-xs text-muted tabular-nums" });
        }

        var copySurface = new DrawingSurface(ctx =>
        {
            _copyEngine.Paint(ctx.DrawingContext, new Size(ctx.ContentBox.Width, ctx.ContentBox.Height), ArcThemeManager.PeekTokens(), _iconCache);
        })
        {
            Ref = _copySurfaceRef,
            Measure = _ => new Size(16f, 16f),
            Role = Role.Image,
            Class = "block size-4 shrink-0 pointer-events-none select-none",
        };
        copySurface.Attributes["aria-hidden"] = "true";

        var copyBtn = new UIButton
        {
            Ref = _copyBtnRef,
            Class = "inline-flex size-8 items-center justify-center rounded-control text-secondary hover:bg-surface-muted hover:text-foreground cursor-pointer",
            OnClick = _ => CopyNotes(),
            Children = [copySurface],
        };
        copyBtn.Attributes["data-slot"] = "arc-meeting-summary-copy";
        copyBtn.Attributes["aria-label"] = labels.Copy;
        copyBtn.Attributes["title"] = labels.Copy;

        var regenBtn = new UIButton
        {
            Ref = _regenBtnRef,
            Class = Compact ? "inline-flex size-7 items-center justify-center rounded-control text-secondary hover:bg-surface-muted hover:text-foreground cursor-pointer"
                : "inline-flex size-8 items-center justify-center rounded-control text-muted hover:bg-surface-muted hover:text-foreground cursor-pointer",
            OnClick = _ => Regenerate(),
            Children = [ArcSpecialAiParts.Glyph(Compact ? AiMarks.Regenerate : ArcIcons.RefreshCw, "size-[15px] shrink-0 pointer-events-none")],
        };
        regenBtn.Attributes["data-slot"] = "arc-meeting-summary-regenerate";
        regenBtn.Attributes["aria-label"] = labels.Regenerate;
        regenBtn.Attributes["title"] = labels.Regenerate;

        var footer = new Div
        {
            Class = Compact
                ? "flex h-[50px] items-center justify-between gap-2 border-t border-border-subtle px-5 py-2"
                : "flex items-center justify-between gap-2 border-t border-border-subtle px-5 py-2",
            Children =
            [
                creditRow,
                new Div
                {
                    Class = "flex items-center gap-0.5 shrink-0",
                    Children = [copyBtn, regenBtn],
                },
            ],
        };
        footer.Attributes["data-slot"] = "arc-meeting-summary-footer";

        // Polite live-region announcer
        var announcer = new Span
        {
            Ref = _announcerRef,
            Class = "sr-only",
        };
        announcer.Attributes["role"] = "status";
        announcer.Attributes["aria-live"] = "polite";

        var root = new Div
        {
            Ref = _rootRef,
            OnKeyDown = e =>
            {
                if (string.Equals(e.Key, "Escape", StringComparison.Ordinal) && _expandedQuoteId is not null)
                {
                    CloseQuote();
                }
            },
            Children = [header, Compact ? ClipBody(body) : body, footer, announcer],
        };
        if (Compact)
        {
            root.Children.Add(new DrawingSurface
            {
                Class = "absolute inset-x-0 top-0 h-px pointer-events-none",
                OnContentBoxChanged = (box, _) => ApplyCompactWidth(box.Width + 2),
            });
        }
        root.Attributes["role"] = "region";
        root.Attributes["aria-label"] = data.Title;
        root.Attributes["data-status"] = isEmpty ? "empty" : status.ToString().ToLowerInvariant();

        return ArcSpecialAiParts.Style(
            root,
            "arc-meeting-summary",
            Compact
                ? "relative flex w-full max-w-[640px] min-w-0 flex-col overflow-hidden rounded-[20px] border border-border bg-surface"
                : "flex w-full max-w-[640px] min-w-0 flex-col overflow-hidden rounded-surface border border-border bg-surface shadow-resting",
            Class,
            Rest);
    }

    private void ApplyCompactWidth(float width)
    {
        if (width <= 2 || !Compact) return;
        Rt.Width = width;
        bool wrapAttendees = width < 463;
        if (Rt.AttendeesRef.Current is { } stack)
        {
            stack.SetStyleOverride("flex-basis", wrapAttendees ? "100%" : "auto");
            stack.SetStyleOverride("padding-left", wrapAttendees ? "32px" : "0");
        }
        foreach (var row in _actionRows)
        {
            row.FirstNameRef?.Current?.SetStyleOverride("display", width < 523 ? "block" : "none");
            row.FullNameRef?.Current?.SetStyleOverride("display", width < 523 ? "none" : "block");
        }
    }

    private Div BuildAttendeeStack(IReadOnlyList<MeetingAttendee> attendees, MeetingSummaryLabels labels)
    {
        var chips = new NodeList();
        int maxVisible = 4;
        int count = Math.Min(attendees.Count, maxVisible);
        for (int i = 0; i < count; i++)
        {
            var att = attendees[i];
            var badge = new Span
            {
                Class = Compact
                    ? "inline-flex size-[26px] items-center justify-center rounded-pill border border-surface bg-accent-subtle text-[10px] font-semibold text-accent"
                    : "inline-flex size-6 items-center justify-center rounded-pill border-2 border-surface bg-accent-subtle text-[10px] font-semibold text-accent",
                Children = [new UIText(MeetingSummaryFormat.Initials(att.Name))],
            };
            badge.Attributes["title"] = att.Role is not null ? FormattableString.Invariant($"{att.Name} · {att.Role}") : att.Name;
            if (att.AvatarIndex is { } shade)
            {
                badge.Children = [AiAvatar.At(shade).Surface()];
            }
            if (i > 0) badge.Style += "margin-left:-6px;";
            chips.Add(badge);
        }
        if (attendees.Count > maxVisible)
        {
            var overflow = new Span
            {
                Class = Compact
                    ? "ml-2 inline-flex items-center justify-center text-xs text-muted tabular-nums"
                    : "inline-flex size-6 items-center justify-center rounded-pill border-2 border-surface bg-surface-muted text-[10px] font-medium text-muted tabular-nums",
                Children = [new UIText(FormattableString.Invariant($"+{attendees.Count - maxVisible}"))],
            };
            if (!Compact) overflow.Style = "margin-left:-6px;";
            chips.Add(overflow);
        }

        if (Compact && attendees.Count > 0)
        {
            var names = new List<string>(attendees.Count);
            foreach (var attendee in attendees) names.Add(attendee.Name);
            string list = string.Join(", ", names);
            var faces = new Div { Class = "flex shrink-0 items-center rounded-pill focus-visible:ring-2 focus-visible:ring-focus-ring", Children = chips };
            faces.TabIndex = 0;
            faces.Attributes["aria-label"] = $"{attendees.Count} {labels.Attendees.ToLowerInvariant()}: {list}";
            chips = [new Tooltip { Content = list, Children = [faces] }];
        }
        var stack = new Div
        {
            Ref = Rt.AttendeesRef,
            Class = "flex shrink-0 items-center",
            Style = Compact && Rt.Width < 463 ? "flex-basis:100%;padding-left:32px;" : null,
            Children = chips,
        };
        stack.Attributes["data-slot"] = "arc-meeting-summary-attendees";
        stack.Attributes["aria-label"] = labels.Attendees;
        if (attendees.Count == 0) stack.Style = "display:none;";
        return stack;
    }

    private Div BuildPointRow(MeetingSummaryData data, MeetingSummaryPoint pt, bool isDecision, MeetingSummaryLabels labels)
    {
        var lineEngine = new MeetingSummaryLineEngine(isActionItem: false) { Compact = Compact };
        lineEngine.SetText(pt.Text);

        var rowRef = new Ref<Element>();
        var lineSurfaceRef = new Ref<Element>();
        var ctrl = new LineRowController
        {
            Id = pt.Id,
            Text = pt.Text,
            Quote = pt.Quote,
            Point = pt,
            LineEngine = lineEngine,
            RowRef = rowRef,
            LineSurfaceRef = lineSurfaceRef,
            IsActionItem = false,
        };
        _rows.Add(ctrl);

        var lineSurface = new DrawingSurface(ctx =>
        {
            lineEngine.Paint(ctx.DrawingContext, ctx.TextEngine, new Size(ctx.ContentBox.Width, ctx.ContentBox.Height), ArcThemeManager.PeekTokens());
        })
        {
            Ref = lineSurfaceRef,
            Measure = ctx => lineEngine.Measure(ctx.TextEngine, ctx.AvailableWidth),
            Role = Role.Image,
            Class = "block min-w-0 flex-1 select-none pointer-events-none",
        };
        lineSurface.Attributes["aria-label"] = pt.Text;

        var topChildren = new NodeList
        {
            ArcSpecialAiParts.Glyph(isDecision ? ArcIcons.Check : ArcIcons.FileText,
                Compact ? "mt-1 size-4 shrink-0 text-muted pointer-events-none" : "mt-1 size-3.5 shrink-0 text-muted pointer-events-none"),
            lineSurface,
        };

        if (pt.Quote is { } quote)
        {
            var qBtnRef = new Ref<Element>();
            ctrl.QuoteBtnRef = qBtnRef;
            topChildren.Add(BuildQuoteButton(pt.Id, quote, qBtnRef, labels));
        }

        var rowChildren = new NodeList
        {
            new Div { Class = "flex items-start gap-2.5", Children = topChildren },
        };

        if (pt.Quote is { } q)
        {
            var qCardRef = new Ref<Element>();
            ctrl.QuoteCardRef = qCardRef;
            rowChildren.Add(BuildQuoteCard(ctrl, data, q, qCardRef, labels));
        }

        var row = new Div
        {
            Ref = rowRef,
            Class = Compact ? "relative flex flex-col gap-1.5 rounded-[12px] px-2 py-[5px] -mx-2" : "flex flex-col gap-1.5 rounded-control px-2 py-1 -mx-2",
            Children = rowChildren,
        };
        TrackQuote(row, ctrl);
        return row;
    }

    private Div BuildActionRow(
        MeetingSummaryData data,
        MeetingActionItem item,
        bool isDone,
        IReadOnlyList<MeetingSummarySendTarget> targets,
        MeetingSummaryLabels labels)
    {
        var level = EffectiveMotionLevel;
        var lineEngine = new MeetingSummaryLineEngine(isActionItem: true) { Compact = Compact };
        lineEngine.SetText(item.Text);
        lineEngine.SetDone(isDone, animate: false, level);

        var checkEngine = new MeetingSummaryCheckEngine();
        checkEngine.SetChecked(isDone, animate: false, level);

        var rowRef = new Ref<Element>();
        var lineSurfaceRef = new Ref<Element>();
        var checkBtnRef = new Ref<Element>();
        var checkSurfaceRef = new Ref<Element>();
        var metaRef = new Ref<Element>();

        var ctrl = new LineRowController
        {
            Id = item.Id,
            Text = item.Text,
            Quote = item.Quote,
            ActionItem = item,
            LineEngine = lineEngine,
            RowRef = rowRef,
            LineSurfaceRef = lineSurfaceRef,
            IsActionItem = true,
            CheckEngine = checkEngine,
            CheckBtnRef = checkBtnRef,
            CheckSurfaceRef = checkSurfaceRef,
            MetaRef = metaRef,
        };
        _rows.Add(ctrl);
        _actionRows.Add(ctrl);

        var checkSurface = new DrawingSurface(ctx =>
        {
            checkEngine.Paint(ctx.DrawingContext, new Size(ctx.ContentBox.Width, ctx.ContentBox.Height), ArcThemeManager.PeekTokens());
        })
        {
            Ref = checkSurfaceRef,
            Measure = _ => new Size(MeetingSummaryTokens.CheckSize, MeetingSummaryTokens.CheckSize),
            Role = Role.Image,
            Class = "block size-4 shrink-0 pointer-events-none select-none",
        };
        checkSurface.Attributes["aria-hidden"] = "true";

        void ScaleCheck(bool pressed)
        {
            bool shrink = pressed && EffectiveMotionLevel == ArcMotionLevel.Full;
            checkSurfaceRef.Current?.SetStyleOverride("transform", shrink ? "scale(0.9)" : "none");
        }

        var checkBtn = new UIButton
        {
            Ref = checkBtnRef,
            Class = Compact
                ? "mt-[-5px] -ml-2 -mr-0.5 inline-flex size-8 shrink-0 items-center justify-center rounded-control cursor-pointer focus-visible:ring-2 focus-visible:ring-focus-ring"
                : "mt-[-3px] -ml-1.5 inline-flex size-7 shrink-0 items-center justify-center rounded-control cursor-pointer",
            OnPointerDown = _ => ScaleCheck(true),
            OnPointerUp = _ => ScaleCheck(false),
            OnPointerLeave = _ => ScaleCheck(false),
            OnClick = _ =>
            {
                _interacted = true;
                ToggleActionRow(ctrl, raiseEvent: true);
            },
            Children = [checkSurface],
        };
        checkBtn.Attributes["data-slot"] = "arc-meeting-summary-action-toggle";
        checkBtn.Attributes["role"] = "checkbox";
        checkBtn.Attributes["aria-checked"] = isDone ? "true" : "false";
        checkBtn.Attributes["aria-label"] = labels.Check(item.Text);

        var lineSurface = new DrawingSurface(ctx =>
        {
            lineEngine.Paint(ctx.DrawingContext, ctx.TextEngine, new Size(ctx.ContentBox.Width, ctx.ContentBox.Height), ArcThemeManager.PeekTokens());
        })
        {
            Ref = lineSurfaceRef,
            Measure = ctx => lineEngine.Measure(ctx.TextEngine, ctx.AvailableWidth),
            Role = Role.Image,
            Class = "block w-full select-none pointer-events-none",
        };
        lineSurface.Attributes["aria-label"] = item.Text;

        // Meta row: owner avatar + name, due badge, timestamp
        var metaChildren = new NodeList();
        var owner = data.Attendee(item.OwnerId);
        if (owner is not null)
        {
            var ownerLabel = new Div
            {
                Class = "inline-flex items-center gap-1.5",
                Children =
                [
                    new Span
                    {
                        Class = "inline-flex size-[18px] items-center justify-center rounded-pill bg-accent-subtle text-[8px] font-semibold text-accent",
                        Children = owner.AvatarIndex is { } shade
                            ? [AiAvatar.At(shade).Surface()]
                            : [new UIText(MeetingSummaryFormat.Initials(owner.Name))],
                    },
                    new UIText(owner.Name)
                    {
                        Class = "text-xs text-secondary",
                        Ref = ctrl.FullNameRef = new Ref<Element>(),
                        Style = Compact && Rt.Width < 523 ? "display:none;" : null,
                    },
                ],
            };
            if (Compact)
            {
                ownerLabel.Children.Add(new UIText(MeetingSummaryFormat.FirstName(owner.Name))
                {
                    Class = "text-xs text-secondary",
                    Ref = ctrl.FirstNameRef = new Ref<Element>(),
                    Style = Rt.Width < 523 ? null : "display:none;",
                });
                ownerLabel.Style = "min-width:66px;";
                ownerLabel.Attributes["title"] = owner.Name;
            }
            metaChildren.Add(ownerLabel);
        }
        string? dueText = MeetingSummaryFormat.DueLabel(item, labels);
        if (!string.IsNullOrEmpty(dueText))
        {
            if (Compact)
            {
                metaChildren.Add(new Div
                {
                    Class = "flex shrink-0 items-center gap-1.5",
                    Style = "min-width:52px;",
                    Children = [ArcSpecialAiParts.Glyph(ArcIcons.Calendar, "size-3 shrink-0 text-muted"),
                        new UIText(item.Due ?? dueText) { Class = "text-xs text-secondary tabular-nums" }],
                });
            }
            else
            {
                if (owner is not null) metaChildren.Add(ArcSpecialAiParts.Glyph(ArcIcons.Calendar, "ml-1 size-3 shrink-0 text-muted"));
                metaChildren.Add(new UIText(dueText) { Class = "text-xs text-muted tabular-nums" });
            }
        }

        var sendNodes = new NodeList();
        if (item.Quote is { } quote)
        {
            var qBtnRef = new Ref<Element>();
            ctrl.QuoteBtnRef = qBtnRef;
            var quoteButton = BuildQuoteButton(item.Id, quote, qBtnRef, labels);
            if (Compact) quoteButton.Style = "height:32px;width:46px;margin-left:-6px;justify-content:center;";
            (Compact ? metaChildren : sendNodes).Add(quoteButton);
        }

        for (int t = 0; t < targets.Count; t++)
        {
            var target = targets[t];
            var sendEngine = new MeetingSummarySendEngine(target) { Compact = Compact };
            if (_sendStates.TryGetValue((item.Id, target.Id), out var existing))
            {
                sendEngine.SetState(existing.State, existing.Result, labels, level);
            }
            var sendBtnRef = new Ref<Element>();
            var sendSurfRef = new Ref<Element>();
            var sendCtrl = new SendButtonController
            {
                Item = item,
                Engine = sendEngine,
                ButtonRef = sendBtnRef,
                SurfaceRef = sendSurfRef,
            };
            ctrl.Sends.Add(sendCtrl);

            var sendSurface = new DrawingSurface(ctx =>
            {
                sendEngine.Paint(ctx.DrawingContext, ctx.TextEngine, new Size(ctx.ContentBox.Width, ctx.ContentBox.Height), ArcThemeManager.PeekTokens(), EffectiveMotionLevel, _iconCache);
            })
            {
                Ref = sendSurfRef,
                Measure = ctx => sendEngine.Measure(ctx.TextEngine),
                Role = Role.Image,
                Class = "block shrink-0 pointer-events-none select-none",
            };
            sendSurface.Attributes["aria-hidden"] = "true";

            var sendBtn = new UIButton
            {
                Ref = sendBtnRef,
                Class = Compact
                    ? "inline-flex h-7 shrink-0 items-center justify-center rounded-pill border border-transparent hover:bg-surface-muted cursor-pointer"
                    : "inline-flex h-[26px] shrink-0 items-center justify-center rounded-pill border border-border-subtle bg-surface-muted cursor-pointer",
                OnClick = _ =>
                {
                    _interacted = true;
                    TriggerSend(sendCtrl);
                },
                Children = [sendSurface],
            };
            sendBtn.Attributes["data-slot"] = "arc-meeting-summary-send";
            sendBtn.Attributes["data-target"] = target.Id;
            sendBtn.Attributes["data-state"] = sendEngine.State.ToString().ToLowerInvariant();
            sendBtn.Attributes["aria-label"] = labels.SendTo(item.Text, target.Name);
            sendBtn.Attributes["title"] = labels.SendToShort(target.Name);
            sendNodes.Add(sendBtn);
        }

        var sendGroup = new Div
        {
            Class = Compact ? "flex shrink-0 items-center ml-auto -mr-1 gap-0.5" : "flex shrink-0 items-center gap-1",
            Children = sendNodes,
        };
        if (Compact && sendNodes.Count > 0) metaChildren.Add(sendGroup);
        var contentCol = new Div
        {
            Class = Compact ? "flex min-w-0 flex-1 flex-col gap-0.5" : "flex min-w-0 flex-1 flex-col gap-1",
            Children =
            [
                lineSurface,
                new Div
                {
                    Ref = metaRef,
                    Class = Compact ? "flex flex-wrap items-center gap-x-2.5 gap-y-0.5" : "flex flex-wrap items-center gap-1.5",
                    Children = metaChildren,
                },
            ],
        };
        var task = new Div
        {
            Class = Compact ? "flex min-w-0 flex-1 items-start gap-1" : "flex min-w-0 flex-1 items-start gap-1.5",
            Children = [checkBtn, contentCol],
        };
        var rowChildren = new NodeList
        {
            new Div
            {
                Class = "flex items-start justify-between gap-2",
                Children = Compact ? [task] : [task, sendGroup],
            },
        };

        if (item.Quote is { } itemQuote)
        {
            var qCardRef = new Ref<Element>();
            ctrl.QuoteCardRef = qCardRef;
            rowChildren.Add(BuildQuoteCard(ctrl, data, itemQuote, qCardRef, labels));
        }

        var row = new Div
        {
            Ref = rowRef,
            Class = Compact
                ? "relative flex flex-col gap-1.5 rounded-[12px] py-1.5"
                : "flex flex-col gap-1.5 rounded-control border border-border-subtle bg-background/60 px-3 py-2.5",
            Children = rowChildren,
        };
        TrackQuote(row, ctrl);
        return row;
    }

    private UIButton BuildQuoteButton(string pointId, MeetingSummaryQuote quote, Ref<Element> btnRef, MeetingSummaryLabels labels)
    {
        string ts = quote.EffectiveTimestamp;
        var btn = new UIButton
        {
            Ref = btnRef,
            Class = Compact
                ? "inline-flex h-[22px] w-[42px] shrink-0 items-center justify-center rounded-[6px] px-1 text-xs text-muted tabular-nums hover:bg-surface-muted hover:text-foreground cursor-pointer"
                : "inline-flex h-[22px] shrink-0 items-center rounded-pill bg-surface-muted px-2 font-mono text-[11px] text-muted tabular-nums hover:text-foreground cursor-pointer",
            OnFocus = _ => FocusQuote(pointId),
            OnBlur = _ => BlurQuote(pointId),
            OnClick = _ => ToggleQuote(pointId),
            Children = [new UIText(ts)],
        };
        btn.Attributes["data-slot"] = "arc-meeting-summary-quote";
        btn.Attributes["aria-expanded"] = "false";
        btn.Attributes["aria-label"] = labels.ShowQuote(ts);
        return btn;
    }

    private Div BuildQuoteCard(LineRowController row, MeetingSummaryData data, MeetingSummaryQuote quote, Ref<Element> cardRef, MeetingSummaryLabels labels)
    {
        var speaker = data.Attendee(quote.SpeakerId);
        string speakerName = speaker?.Name ?? labels.UnknownSpeaker;
        if (Compact) return QuoteOverlay(row, speakerName, quote, cardRef);
        string ts = quote.EffectiveTimestamp;
        string byline = speaker?.Role is not null
            ? FormattableString.Invariant($"{speakerName} · {speaker.Role} · {ts}")
            : FormattableString.Invariant($"{speakerName} · {ts}");

        var card = new Div
        {
            Ref = cardRef,
            Class = "ml-4 flex flex-col gap-1 rounded-control border border-border-subtle border-l-2 border-l-accent bg-surface-muted/70 px-3 py-2",
            Children =
            [
                new Div
                {
                    Class = "flex items-center gap-1.5",
                    Children =
                    [
                        new Span
                        {
                            Class = "inline-flex size-5 items-center justify-center rounded-pill bg-accent-subtle text-[9px] font-semibold text-accent",
                            Children = [new UIText(MeetingSummaryFormat.Initials(speakerName))],
                        },
                        new UIText(byline) { Class = "text-[11px] font-medium text-muted tabular-nums" },
                    ],
                },
                new UIText("“" + quote.Text + "”") { Class = "text-[13px] leading-[20px] italic text-secondary" },
            ],
        };
        card.Attributes["data-slot"] = "arc-meeting-summary-quote-card";
        card.Style = "display:none;";
        return card;
    }
}
