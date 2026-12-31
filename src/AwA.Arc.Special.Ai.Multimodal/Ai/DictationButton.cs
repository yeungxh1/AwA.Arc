using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading.Tasks;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Platform;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;
using UITextArea = AwAUI.UI.TextArea;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// Voice-to-text chat composer card ported 1:1 from official <c>TKCode.Arc.DictationButton</c> onto retained
/// <see cref="DrawingSurface"/>s driven by <see cref="UIClock"/> with zero per-frame DOM rebuilds:
/// <list type="bullet">
/// <item>Integrated chrome-less multiline <c>DictationButtonField</c> (16/24 px, 1–6 lines, then scrolls) with seamless
/// live-word streaming (settled words in <c>Foreground</c>, interim guesses in OKLab-mixed <c>InterimForeground</c>,
/// 140 ms per-word fade-in, and selective refade of only corrected words).</item>
/// <item>Morphing right-anchored recording pill (36 px ghost mic → 216 px <c>SurfaceMuted</c> pill via 240 ms critically
/// damped spring) with pulsing recording ring, 60 ms traveling audio waveform ring buffer, tabular elapsed timer,
/// Cancel, and Accent Insert/Transcribing spinner.</item>
/// <item>Responsive toolbar label with <c>Narrow</c> (&lt;460 px), <c>Compact</c> (&lt;400 px), and <c>Tiny</c> (≤360 px)
/// breakpoints showing model mark, keyboard hints (<c>Enter to insert</c>, <c>Esc to cancel</c>), or error status.</item>
/// <item>Full keyboard workflow (Space/Enter on mic, Enter anywhere while listening to insert, Esc to cancel/dismiss,
/// Enter in field to send, Shift+Enter for newline), optional looping <see cref="AutoPlay"/> interrupted on first user
/// interaction, Light/Dark OKLCH palette, and <see cref="ArcMotionLevel.Full"/>/<see cref="ArcMotionLevel.Reduced"/>/<see cref="ArcMotionLevel.Off"/> compliance.</item>
/// </list>
/// </summary>
public sealed partial class DictationButton : Component
{
    /// <summary>Simulated send duration when no send handler sets a completion task (900 ms).</summary>
    public static readonly TimeSpan SimulatedSendDuration = TimeSpan.FromMilliseconds(900);

    /// <summary>AutoPlay pause before starting a scripted pass (1.4 s).</summary>
    internal static readonly TimeSpan AutoPlayIdleDelay = TimeSpan.FromMilliseconds(1400);

    /// <summary>AutoPlay pause between speech end and confirm/insert (700 ms).</summary>
    internal static readonly TimeSpan AutoPlayBeforeInsertDelay = TimeSpan.FromMilliseconds(700);

    /// <summary>AutoPlay pause between insert and simulated send (1.1 s).</summary>
    internal static readonly TimeSpan AutoPlayBeforeSendDelay = TimeSpan.FromMilliseconds(1100);

    /// <summary>Maximum listening duration during an AutoPlay pass (14 s).</summary>
    internal static readonly TimeSpan AutoPlayListenLimit = TimeSpan.FromSeconds(14);

    private static readonly TimeSpan s_frameInterval = TimeSpan.FromMilliseconds(16);

    private readonly DictationController _controller = new();
    private readonly DictationPillEngine _pill = new();
    private readonly DictationFieldEngine _field = new();
    private readonly DictationSendEngine _sendEngine = new();

    private readonly Ref<Element> _rootRef = new();
    private readonly Ref<Element> _fieldRef = new();
    private readonly Ref<Element> _fieldSurfaceRef = new();
    private readonly Ref<Element> _pillSurfaceRef = new();
    private readonly Ref<Element> _sendSurfaceRef = new();
    private readonly Ref<Element> _micRef = new();
    private readonly Ref<Element> _cancelRef = new();
    private readonly Ref<Element> _insertRef = new();
    private readonly Ref<Element> _retryRef = new();
    private readonly Ref<Element> _sendBtnRef = new();
    private readonly Ref<Element> _announcerRef = new();

    private SimulatedDictationRecognizer? _simulation;
    private bool _simulationExplicit;
    private SimulatedDictationRecognizer? _defaultSimulation;
    private IReadOnlyList<DictationPhrase>? _lastPhrases;

    private string _text = string.Empty;
    private string? _lastPropText;
    private bool _syncedInitial;
    private bool _isSending;
    private double _simulatedSendRemaining;
    private bool _sendAfterCommit;
    private bool _focusInsertWhenShown;
    private bool _focusAtStop;
    private bool _isNarrow;
    private bool _isCompact;
    private bool _isTiny;
    private string _lastAnnouncement = string.Empty;

    // AutoPlay deterministic state machine (zero background timers!)
    private enum AutoPlayPhase
    {
        Stopped,
        IdleWait,
        Starting,
        Listening,
        BeforeInsert,
        Processing,
        BeforeSend,
        Sending,
    }

    private AutoPlayPhase _autoPhase = AutoPlayPhase.Stopped;
    private double _autoTimer;
    private double _autoListenElapsed;
    private bool _autoInterrupted;
    private bool _autoSpeechEnded;
    private string? _autoText;

    private enum PendingFocus
    {
        None,
        Field,
        Mic,
        Insert,
        Retry,
    }

    private PendingFocus _pendingFocus;

    private IDisposable? _timer;
    private DemoViewport? _viewport;
    private TimeSpan _lastClock;
    private bool _hasClock;
    private bool _inTick;
    private bool _unmounting;
    private int _buildCount;
    private int _pillPaintVersion;
    private int _fieldPaintVersion;
    private int _fieldLayoutVersion;
    private int _sendPaintVersion;
    private double _sentRemaining;

    private static readonly ArcDesignTokens s_defaultTokens = ArcDesignTokens.Compute(ArcThemeState.Default);
    private static readonly DictationTokens s_defaultDictationTokens = DictationTokens.Compute(s_defaultTokens);

    private ArcDesignTokens _tokens = s_defaultTokens;
    private DictationTokens _dTokens = s_defaultDictationTokens;
    private ArcMotionLevel _effectiveMotionLevel = ArcMotionLevel.Full;

    private Func<DrawingSurfaceMeasureContext, Size>? _pillMeasureDelegate;
    private Action<DrawingSurfacePaintContext>? _pillPaintDelegate;
    private Func<DrawingSurfaceMeasureContext, Size>? _fieldMeasureDelegate;
    private Action<DrawingSurfacePaintContext>? _fieldPaintDelegate;
    private Func<DrawingSurfaceMeasureContext, Size>? _sendMeasureDelegate;
    private Action<DrawingSurfacePaintContext>? _sendPaintDelegate;
    private Action? _tickDelegate;

    public DictationButton()
    {
        _controller.UseExternalClock = true;
        _pill.Waveform.LevelSource = () => _controller.Level;
        _controller.StatusChanged += OnControllerStatusChanged;
        _controller.TranscriptChanged += OnControllerTranscriptChanged;
        _controller.Committed += OnControllerCommitted;
        _controller.Cancelled += OnControllerCancelled;
        _controller.SpeechEnded += OnControllerSpeechEnded;
    }

    protected override bool PropsEqual(Component other) => other is DictationButton o
        && string.Equals(Text, o.Text, StringComparison.Ordinal)
        && string.Equals(Placeholder, o.Placeholder, StringComparison.Ordinal)
        && string.Equals(ModelName, o.ModelName, StringComparison.Ordinal)
        && Equals(Model, o.Model)
        && EqualityComparer<double>.Default.Equals(_maxDurationSeconds, o._maxDurationSeconds)
        && ReferenceEquals(Phrases, o.Phrases)
        && ReferenceEquals(Recognizer, o.Recognizer)
        && _simulationExplicit == o._simulationExplicit
        && ReferenceEquals(_simulation, o._simulation)
        && ReferenceEquals(_labelsOverride, o._labelsOverride)
        && AutoPlay == o.AutoPlay
        && AccentPreset == o.AccentPreset
        && MinRows == o.MinRows
        && LoopAutoPlay == o.LoopAutoPlay
        && Disabled == o.Disabled
        && IsPaused == o.IsPaused
        && MotionLevelOverride == o.MotionLevelOverride
        && EqualityComparer<double?>.Default.Equals(ContainerWidthOverride, o.ContainerWidthOverride)
        && OnTranscriptChanged == o.OnTranscriptChanged
        && OnLiveTranscriptChanged == o.OnLiveTranscriptChanged
        && OnCommitted == o.OnCommitted
        && OnDictationCommitted == o.OnDictationCommitted
        && OnStatusChanged == o.OnStatusChanged
        && OnDictationStatusChanged == o.OnDictationStatusChanged
        && OnSend == o.OnSend
        && OnSendRequested == o.OnSendRequested
        && OnCancelled == o.OnCancelled
        && OnSpeechEnded == o.OnSpeechEnded
        && OnReady == o.OnReady
        && string.Equals(Class, o.Class, StringComparison.Ordinal)
        && EqualityComparer<AttributeDictionary?>.Default.Equals(Rest, o.Rest);

    protected override void AdoptProps(Component other)
    {
        var o = (DictationButton)other;
        Text = o.Text;
        Placeholder = o.Placeholder;
        ModelName = o.ModelName;
        Model = o.Model;
        _maxDurationSeconds = o._maxDurationSeconds;
        Phrases = o.Phrases;
        Recognizer = o.Recognizer;
        _simulationExplicit = o._simulationExplicit;
        _simulation = o._simulation;
        _labelsOverride = o._labelsOverride;
        AutoPlay = o.AutoPlay;
        AccentPreset = o.AccentPreset;
        MinRows = o.MinRows;
        LoopAutoPlay = o.LoopAutoPlay;
        Disabled = o.Disabled;
        IsPaused = o.IsPaused;
        MotionLevelOverride = o.MotionLevelOverride;
        ContainerWidthOverride = o.ContainerWidthOverride;
        OnTranscriptChanged = o.OnTranscriptChanged;
        OnLiveTranscriptChanged = o.OnLiveTranscriptChanged;
        OnCommitted = o.OnCommitted;
        OnDictationCommitted = o.OnDictationCommitted;
        OnStatusChanged = o.OnStatusChanged;
        OnDictationStatusChanged = o.OnDictationStatusChanged;
        OnSend = o.OnSend;
        OnSendRequested = o.OnSendRequested;
        OnCancelled = o.OnCancelled;
        OnSpeechEnded = o.OnSpeechEnded;
        OnReady = o.OnReady;
        Class = o.Class;
        Rest = o.Rest;
    }

    // ---- Public API (100% backward-compatible + official TKCode.Arc extensions) ----

    /// <summary>Initial or controlled text in the composer field.</summary>
    public string? Text { get; set; }

    /// <summary>Placeholder shown when empty (set null to show none).</summary>
    public string? Placeholder { get; set; } = "Speak or type a message...";

    /// <summary>
    /// Recognizer/assistant model name shown in the toolbar when <see cref="Model"/> is not explicitly set.
    /// Set both <see cref="Model"/> and <see cref="ModelName"/> to null/empty to hide the toolbar model label.
    /// </summary>
    public string? ModelName { get; set; } = "Whisper v3";

    /// <summary>Rich model label (name + optional 24×24 SVG mark) at the start of the toolbar; overrides <see cref="ModelName"/>.</summary>
    public DictationModel? Model { get; set; }

    private double _maxDurationSeconds = 120.0;

    /// <summary>Maximum recording duration in seconds before auto-finalizing (0 or less disables the limit).</summary>
    public double MaxDurationSeconds
    {
        get => _maxDurationSeconds;
        set => _maxDurationSeconds = value;
    }

    /// <summary>Alias for <see cref="MaxDurationSeconds"/> matching official <c>TKCode.Arc.DictationButton.MaxDuration</c>.</summary>
    public double MaxDuration
    {
        get => _maxDurationSeconds;
        set => _maxDurationSeconds = value;
    }

    /// <summary>Optional scripted phrases used by the built-in simulated recognizer.</summary>
    public IReadOnlyList<DictationPhrase>? Phrases { get; set; }

    /// <summary>Custom speech recognizer. Takes precedence over <see cref="Simulation"/> when set.</summary>
    public IDictationRecognizer? Recognizer { get; set; }

    /// <summary>
    /// Built-in simulated speech source used while <see cref="Recognizer"/> is null. Defaults to a built-in
    /// <see cref="SimulatedDictationRecognizer"/> with scripted phrases; set explicitly to <see langword="null"/>
    /// to disable simulation (making the mic report <see cref="DictationErrorCode.Unsupported"/> unless <see cref="Recognizer"/> is supplied).
    /// </summary>
    public SimulatedDictationRecognizer? Simulation
    {
        get => _simulationExplicit ? _simulation : GetOrCreateDefaultSimulation();
        set
        {
            _simulationExplicit = true;
            _simulation = value;
        }
    }

    /// <summary>Localization and copy table; defaults to <see cref="DictationButtonLabels.Default"/>.</summary>
    private DictationButtonLabels? _labelsOverride;
    [System.Diagnostics.CodeAnalysis.AllowNull]
    public DictationButtonLabels Labels
    {
        get => _labelsOverride ?? DictationButtonLabels.FromLocalization(ArcLocalization.ResolveManager(this));
        set { _labelsOverride = value; }
    }

    /// <summary>Automatically starts a scripted dictation demo pass on mount (loops until first user interaction when <see cref="LoopAutoPlay"/> is true).</summary>
    public bool AutoPlay { get; set; }

    /// <summary>When <see cref="AutoPlay"/> is true, loops listen → insert → send until pointer, key, or focus touches the card (default true).</summary>
    public bool LoopAutoPlay { get; set; } = true;

    /// <summary>Disables the field, mic, and send controls.</summary>
    public bool Disabled { get; set; }

    /// <summary>Freezes all animations and simulation timers cleanly with zero active timers.</summary>
    public bool IsPaused { get; set; }

    /// <summary>Optional per-instance motion level override (defaults to active <see cref="ArcThemeManager.MotionLevel"/>).</summary>
    public ArcMotionLevel? MotionLevelOverride { get; set; }

    /// <summary>Optional explicit card width override (px) for deterministic responsive breakpoint verification.</summary>
    public double? ContainerWidthOverride { get; set; }

    /// <summary>Invoked whenever the composer text value changes (typing, commit, or clear after send).</summary>
    public Action<string>? OnTranscriptChanged { get; set; }

    /// <summary>Invoked when live dictation interim/final transcript words update.</summary>
    public Action<DictationTranscriptEventArgs>? OnLiveTranscriptChanged { get; set; }

    /// <summary>Invoked when a dictation pass commits finalized text.</summary>
    public Action<string>? OnCommitted { get; set; }

    /// <summary>Invoked with rich <see cref="DictationCommittedEventArgs"/> when a dictation pass commits finalized text.</summary>
    public Action<DictationCommittedEventArgs>? OnDictationCommitted { get; set; }

    /// <summary>Invoked when dictation status transitions.</summary>
    public Action<DictationStatus>? OnStatusChanged { get; set; }

    /// <summary>Invoked with rich <see cref="DictationStatusChangedEventArgs"/> (including error code) on status transitions.</summary>
    public Action<DictationStatusChangedEventArgs>? OnDictationStatusChanged { get; set; }

    /// <summary>Invoked when the user sends the composed message.</summary>
    public Action<string>? OnSend { get; set; }

    /// <summary>Rich send handler supporting async <see cref="DictationSendEventArgs.Completion"/> tasks with spinner state.</summary>
    public Action<DictationSendEventArgs>? OnSendRequested { get; set; }

    /// <summary>Invoked when an active dictation is cancelled.</summary>
    public Action? OnCancelled { get; set; }

    /// <summary>Invoked when the recognizer detects end of speech.</summary>
    public Action? OnSpeechEnded { get; set; }

    /// <summary>Invoked on mount with this component instance.</summary>
    public Action<DictationButton>? OnReady { get; set; }

    /// <summary>Optional local accent for the retained waveform and buttons.</summary>
    public ArcAccentPreset? AccentPreset { get; set; }

    private bool IsComposer => Recognizer is null && _simulation?.IsComposer == true;
    // Reserve the horizontal padding, send button, toolbar gaps and the empty label slot.
    private float RecordingWidth(double width) => IsComposer && width > 0
        ? Math.Clamp((float)width - 90f, 150f, DictationTokens.PillWidth)
        : DictationTokens.PillWidth;

    private ArcDesignTokens ResolveTokens(ArcDesignTokens theme) =>
        AccentPreset is { } preset
            ? ArcDesignTokens.Compute(ArcThemeManager.Peek() with { AccentPreset = preset, AccentSeed = null })
            : IsComposer ? ArcSpecialAiParts.ExampleTokens : theme;

    /// <summary>Minimum visible lines of editable or live speech, from one to six.</summary>
    public int MinRows { get; set; } = 1;

    private float MinimumFieldHeight => Math.Clamp(MinRows, 1, DictationTokens.FieldMaxLines) * DictationTokens.FieldLineHeight
        + DictationTokens.FieldPadY * 2;

    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    // ---- Read-only state & telemetry ----

    /// <summary>Current dictation lifecycle status.</summary>
    public DictationStatus Status => _controller.Status;

    /// <summary>Error code when in <see cref="DictationStatus.Denied"/> or <see cref="DictationStatus.Error"/>.</summary>
    public DictationErrorCode? Error => _controller.Error;

    /// <summary>Live cumulative transcript during an active dictation.</summary>
    public DictationTranscript Transcript => _controller.Transcript;

    /// <summary>Current committed text in the composer field.</summary>
    public string CurrentText => _text;

    /// <summary>True while a send operation (or simulated send) is in progress.</summary>
    public bool IsSending => _isSending;

    /// <summary>True while AutoPlay is currently running.</summary>
    public bool IsAutoPlaying => _autoPhase != AutoPlayPhase.Stopped;

    /// <summary>True while AutoPlay is eligible to run (not interrupted, speech source available, AutoPlay enabled).</summary>
    public bool AutoPlays => AutoPlay && !_autoInterrupted && EffectiveRecognizer is not null && Recognizer is null;

    /// <summary>True when the internal <see cref="UIClock"/> animation timer is scheduled.</summary>
    public bool IsLoopActive => _timer is not null;

    /// <summary>Number of times <see cref="Build"/> has executed (strictly constant across 120+ listening frames).</summary>
    public int BuildCount => _buildCount;

    /// <summary>What the toolbar label currently displays: <c>"model"</c>, <c>"hints"</c>, <c>"error"</c>, or <c>"none"</c>.</summary>
    public string LabelKind => ResolveLabelKind();

    /// <summary>Formatted elapsed timer text currently painted inside the recording pill.</summary>
    public string TimerText => _pill.TimerText;

    /// <summary>Elapsed listening time.</summary>
    public TimeSpan Elapsed => _controller.Elapsed;

    /// <summary>Latest input audio level (0..1).</summary>
    public double Level => _controller.Level;

    /// <summary>Most recent screen-reader announcement.</summary>
    public string LastAnnouncement => _lastAnnouncement;

    /// <summary>Underlying headless state machine.</summary>
    public DictationController Controller => _controller;

    internal DictationPillEngine PillEngine => _pill;
    internal DictationWaveformEngine WaveformEngine => _pill.Waveform;
    internal DictationFieldEngine FieldEngine => _field;
    internal DictationSendEngine SendEngine => _sendEngine;
    internal bool IsNarrow => _isNarrow;
    internal bool IsCompact => _isCompact;
    internal bool IsTiny => _isTiny;

    private DictationButtonLabels EffectiveLabels =>
        _labelsOverride ?? DictationButtonLabels.ResolveCached(ArcLocalization.ResolveManager(this));
    private IDictationRecognizer? EffectiveRecognizer => Recognizer ?? Simulation;

    private DictationModel? EffectiveModel
    {
        get
        {
            if (Model is not null)
            {
                return string.IsNullOrWhiteSpace(Model.Name) ? null : Model;
            }
            return string.IsNullOrWhiteSpace(ModelName) ? null : new DictationModel(ModelName);
        }
    }

    // ---- Public Imperative Controls ----

    /// <summary>Starts dictating (from idle, denied, or error).</summary>
    public void StartDictation()
    {
        if (Disabled)
        {
            return;
        }
        SyncRecognizerAndOptions();
        _ = _controller.StartAsync();
        UpdateLoop();
    }

    /// <summary>Stops listening and inserts the transcript into the composer field.</summary>
    public void ConfirmDictation()
    {
        _ = _controller.ConfirmAsync();
        UpdateLoop();
    }

    /// <summary>Cancels the active dictation and discards live words.</summary>
    public void CancelDictation()
    {
        _sendAfterCommit = false;
        _controller.Cancel();
        UpdateLoop();
    }

    /// <summary>Dismisses a denied or failed error state back to idle.</summary>
    public void DismissError()
    {
        _controller.Dismiss();
        UpdateLoop();
    }

    /// <summary>Interrupts AutoPlay permanently and clears any auto-played draft text.</summary>
    public void InterruptAutoPlay()
    {
        if (_autoInterrupted && _autoPhase == AutoPlayPhase.Stopped)
        {
            return;
        }
        bool wasPlaying = _autoPhase != AutoPlayPhase.Stopped;
        _autoInterrupted = true;
        _autoPhase = AutoPlayPhase.Stopped;
        _autoTimer = 0.0;
        if (!wasPlaying)
        {
            return;
        }
        if (_controller.IsActive)
        {
            _controller.Cancel();
        }
        if (_autoText is not null && string.Equals(_text, _autoText, StringComparison.Ordinal))
        {
            _text = string.Empty;
            OnTranscriptChanged?.Invoke(string.Empty);
            if (IsMounted)
            {
                Invalidate();
            }
        }
        _autoText = null;
        UpdateLoop();
    }

    /// <summary>
    /// Sends the composed message (as Enter in the field does). While listening, confirms dictation first and then
    /// sends the committed result.
    /// </summary>
    public void Send() => _ = SendAsync();

    /// <summary>Async send pipeline with completion task support and simulated send fallback.</summary>
    public async Task SendAsync()
    {
        if (Disabled || _isSending)
        {
            return;
        }
        var status = _controller.Status;
        if (status == DictationStatus.Listening)
        {
            _sendAfterCommit = true;
            ConfirmDictation();
            return;
        }
        if (status is DictationStatus.Starting or DictationStatus.Processing)
        {
            return;
        }

        string msg = _text.Trim();
        if (msg.Length == 0)
        {
            return;
        }

        if (OnSendRequested is { } requested)
        {
            var args = new DictationSendEventArgs(msg);
            requested(args);
            if (args.Completion is { } task)
            {
                SetSending(true);
                bool sent = false;
                try
                {
                    await task;
                    sent = true;
                }
                catch (Exception)
                {
                    // Keep text in the field so the user can retry sending.
                }
                SetSending(false);
                if (sent)
                {
                    CompleteSendClear(msg, invokeLegacySend: false);
                }
                return;
            }
            if (args.Handled)
            {
                CompleteSendClear(msg, invokeLegacySend: false);
                return;
            }
        }

        if (OnSend is not null)
        {
            // Immediate backward-compatible synchronous send callback
            CompleteSendClear(msg, invokeLegacySend: true);
            return;
        }

        // No send handler: simulate a 900 ms send driven deterministically by the component clock
        _simulatedSendRemaining = IsComposer ? .60 : SimulatedSendDuration.TotalSeconds;
        SetSending(true);
        UpdateLoop();
    }

    /// <summary>
    /// Deterministically advances simulation, waveform ring buffer, pill width spring, pulsing ring, elapsed timer,
    /// transcribing spinner, live word fades, simulated send, and AutoPlay by <paramref name="seconds"/> without
    /// rebuilding the DOM during continuous animation frames.
    /// </summary>
    public bool Advance(double seconds)
    {
        if (IsPaused)
        {
            return false;
        }
        double dt = Math.Max(0.0, seconds);

        // 1. Advance controller (simulation word streaming, audio levels, elapsed clock, max duration)
        _controller.Tick(dt);

        // 2. Advance pill visual physics (spring, crossfades, waveform, pulse halo, timer, transcribing spinner)
        bool timerChanged = _pill.UpdateTimer(_controller.Elapsed, EffectiveLabels);
        bool pillActive = _pill.Step(dt, _effectiveMotionLevel);
        if (pillActive || timerChanged)
        {
            InvalidatePillPaint();
        }

        // 3. Advance live field word opacity fades (0 DOM rebuilds)
        if (_field.Step(dt, _effectiveMotionLevel))
        {
            InvalidateFieldPaint();
        }

        // 4. Advance send button spinner & simulated send timer
        if (_sendEngine.Step(dt, _effectiveMotionLevel))
        {
            InvalidateSendPaint();
        }
        if (_isSending && _simulatedSendRemaining > 0.0)
        {
            _simulatedSendRemaining -= dt;
            if (_simulatedSendRemaining <= 0.0)
            {
                _simulatedSendRemaining = 0.0;
                _sentRemaining = IsComposer ? 1.4 : 1.35;
                SetSending(false);
                CompleteSendClear(_text.Trim(), invokeLegacySend: false);
            }
        }

        if (_sentRemaining > 0 && (_sentRemaining -= dt) <= 0 && IsMounted) Invalidate();

        // 5. Advance AutoPlay state machine
        StepAutoPlay(dt);

        return !IsPaused && NeedsFrames();
    }

    // ---- Lifecycle ----

    protected override void OnMount()
    {
        _unmounting = false;
        _tokens = ResolveTokens(ArcThemeManager.PeekTokens());
        _dTokens = DictationTokens.Compute(_tokens);
        _effectiveMotionLevel = ResolveMotionLevel();
        SyncExternalText();
        SyncRecognizerAndOptions();
        SyncBreakpoints();

        _pill.Composer = IsComposer;
        _pill.Disabled = Disabled;
        _pill.SyncState(_controller.Status, _controller.Error, EffectiveLabels, _controller.Elapsed, _effectiveMotionLevel, instant: true);
        _sendEngine.SyncState(_isSending, _effectiveMotionLevel);

        if (AutoPlay && !_autoInterrupted && EffectiveRecognizer is not null)
        {
            StartAutoPlay();
        }

        UpdateLoop();
        InvalidatePillPaint();
        InvalidateFieldPaint();
        InvalidateSendPaint();
        OnReady?.Invoke(this);
    }

    protected override void OnUnmount()
    {
        _unmounting = true;
        _autoPhase = AutoPlayPhase.Stopped;
        _controller.Cancel();
        StopLoop();
        _pill.Waveform.Reset();
        _field.ClearLive();
    }

    // ---- Build ----

    protected override Node Build()
    {
        _buildCount++;
        _ = _labelsOverride is null ? DictationButtonLabels.ResolveCached(ArcLocalization.ResolveManager(this)) : null;
        _tokens = ResolveTokens(ArcThemeManager.Tokens);
        _dTokens = DictationTokens.Compute(_tokens);
        _effectiveMotionLevel = ResolveMotionLevel();

        SyncExternalText();
        SyncRecognizerAndOptions();
        SyncBreakpoints();

        var labels = EffectiveLabels;
        var status = _controller.Status;
        bool active = status is DictationStatus.Starting or DictationStatus.Listening or DictationStatus.Processing;
        bool processing = status == DictationStatus.Processing;
        bool failed = status is DictationStatus.Denied or DictationStatus.Error;

        _pill.Composer = IsComposer;
        _pill.Disabled = Disabled;
        _pill.SyncState(status, _controller.Error, labels, _controller.Elapsed, _effectiveMotionLevel, instant: !IsMounted);
        _sendEngine.SyncState(_isSending, _effectiveMotionLevel);

        bool sendDisabled = Disabled || (IsComposer && active)
            || (!_isSending && (status is DictationStatus.Starting or DictationStatus.Processing
                || (string.IsNullOrWhiteSpace(_text) && status != DictationStatus.Listening)));
        _sendEngine.DisabledOpacity = IsComposer ? .52f : .45f;
        _sendEngine.Disabled = sendDisabled;

        _pillPaintVersion++;
        _fieldPaintVersion++;
        _sendPaintVersion++;

        if (IsMounted)
        {
            UpdateAutoPlayFromProps();
            UpdateLoop();
        }

        UseEffect(() =>
        {
            ApplyPendingFocus();
            return null;
        }, status, _pendingFocus);

        _pillMeasureDelegate ??= MeasurePillSurface;
        _pillPaintDelegate ??= PaintPillSurface;
        _fieldMeasureDelegate ??= MeasureFieldSurface;
        _fieldPaintDelegate ??= PaintFieldSurface;
        _sendMeasureDelegate ??= MeasureSendSurface;
        _sendPaintDelegate ??= PaintSendSurface;

        // 1. Composer Field: editable UITextArea at rest; read-only + retained live-word DrawingSurface overlay while active
        var fieldInput = new UITextArea
        {
            Ref = _fieldRef,
            Value = _text,
            Placeholder = active ? string.Empty : (Placeholder ?? string.Empty),
            ReadOnly = active || Disabled,
            TabIndex = IsComposer && active ? -1 : null,
            Disabled = Disabled,
            Role = Role.TextBox,
            AriaLabel = labels.Field,
            Style = FormattableString.Invariant(
                $"min-height: {MinimumFieldHeight:0}px; max-height: {DictationTokens.FieldMaxHeight:0}px; font-size: {_field.FontSize:0}px; letter-spacing: {_field.LetterSpacing:0.##}px; line-height: {DictationTokens.FieldLineHeight:0}px; padding: {DictationTokens.FieldPadY:0}px {DictationTokens.FieldPadX:0}px; resize: none;"),
            Class = ArcSpecialAiParts.Cn(
                "absolute inset-0 h-full w-full border-0 bg-transparent outline-none",
                active
                    ? "text-transparent placeholder:text-transparent select-none"
                    : "text-foreground placeholder:text-muted"),
            OnInput = e =>
            {
                if (active || Disabled)
                {
                    return;
                }
                InterruptAutoPlay();
                if (!string.Equals(_text, e.Value, StringComparison.Ordinal))
                {
                    _text = e.Value;
                    _fieldLayoutVersion++;
                    _sentRemaining = 0;
                    OnTranscriptChanged?.Invoke(_text);
                    Invalidate();
                }
            },
            OnFocus = _ => InterruptAutoPlay(),
        };
        fieldInput.Attributes["data-slot"] = "arc-dictation-button-input";

        // The measured paragraph owns the field height. The native textarea covers exactly that area
        // and handles selection, editing and input methods when the mic is idle.
        var liveSurface = new DrawingSurface(_fieldPaintDelegate)
        {
            Ref = _fieldSurfaceRef,
            Measure = _fieldMeasureDelegate,
            OnContentBoxChanged = (box, _) =>
            {
                if (IsComposer && ContainerWidthOverride is null && box.Width > 0 &&
                    ApplySize(box.Width + 2f * (DictationTokens.CardPadding + 1f)))
                    Invalidate();
            },
            ClipToBounds = true,
            PaintVersion = _fieldPaintVersion,
            LayoutVersion = _fieldLayoutVersion,
            Class = "block w-full pointer-events-none",
        };
        liveSurface.Attributes["aria-hidden"] = "true";
        liveSurface.Attributes["data-slot"] = active ? "arc-dictation-button-interim" : "arc-dictation-button-measure";
        var fieldChildren = new NodeList { liveSurface, fieldInput };

        var fieldContainer = new Div
        {
            Style = FormattableString.Invariant($"min-height: {MinimumFieldHeight:0}px; max-height: {DictationTokens.FieldMaxHeight:0}px;"),
            Class = "relative w-full overflow-hidden",
            Children = fieldChildren,
        };
        fieldContainer.Attributes["data-slot"] = "arc-dictation-button-field";

        // 2. Toolbar Left: responsive label (Error | Keyboard Hints | Model | None)
        var labelNode = BuildToolbarLabel(labels, status);
        var labelSlot = new Div
        {
            Style = FormattableString.Invariant($"margin-left: {(IsComposer ? 8f : DictationTokens.LabelMarginLeft):0}px;"),
            Class = "min-w-0 flex-1 overflow-hidden flex items-center",
            Children = labelNode is not null ? [labelNode] : [],
        };
        labelSlot.Attributes["data-slot"] = "arc-dictation-button-label";
        labelSlot.Attributes["data-label-kind"] = LabelKind;

        // 3. Toolbar Center-Right: Retained morphing dictation pill + active hit/focus targets
        var pillSurface = new DrawingSurface(_pillPaintDelegate)
        {
            Ref = _pillSurfaceRef,
            Measure = _pillMeasureDelegate,
            ClipToBounds = false,
            PaintVersion = _pillPaintVersion,
            Style = IsComposer && !failed ? FormattableString.Invariant($"width:{(active ? _pill.RecordingWidth : _pill.RestWidth):0.##}px") : null,
            Role = Role.Image,
            Class = "block shrink-0 pointer-events-none",
        };
        pillSurface.Attributes["aria-hidden"] = "true";
        pillSurface.Attributes["data-slot"] = "arc-dictation-button-waveform";

        var pillChildren = new NodeList { pillSurface };
        if (!active && !failed)
        {
            var micBtn = new UIButton
            {
                Key = "btn-mic",
                Ref = _micRef,
                Disabled = Disabled,
                AriaLabel = labels.Dictate,
                Class = "absolute right-0 top-0 size-[36px] rounded-pill bg-transparent border-0 p-0 cursor-pointer disabled:cursor-default outline-none focus-visible:ring-2 focus-visible:ring-focus-ring focus-visible:ring-offset-2",
                OnClick = _ =>
                {
                    InterruptAutoPlay();
                    _focusInsertWhenShown = HasFocusWithinDictation();
                    StartDictation();
                },
                OnPointerEnter = _ => { _pill.MicHovered = true; InvalidatePillPaint(); },
                OnPointerLeave = _ => { _pill.MicHovered = false; _pill.MicPressed = false; InvalidatePillPaint(); },
                OnPointerDown = _ => { _pill.MicPressed = true; InvalidatePillPaint(); },
                OnPointerUp = _ => { _pill.MicPressed = false; InvalidatePillPaint(); },
                OnKeyDown = e =>
                {
                    if (e.Modifiers == KeyModifiers.None && e.PhysicalKey is PhysicalKey.Enter or PhysicalKey.Space)
                    {
                        e.PreventDefault();
                        e.StopPropagation();
                        InterruptAutoPlay();
                        _focusInsertWhenShown = true;
                        StartDictation();
                    }
                },
            };
            micBtn.Attributes["title"] = labels.Dictate;
            micBtn.Attributes["data-slot"] = "arc-dictation-button-mic";
            pillChildren.Add(micBtn);
        }
        else if (active)
        {
            var cancelBtn = new UIButton
            {
                Key = "btn-cancel",
                Ref = _cancelRef,
                Disabled = Disabled,
                AriaLabel = labels.Cancel,
                Style = FormattableString.Invariant($"right:{_pill.RecordingWidth - DictationTokens.PillPadding - DictationTokens.PillButtonSize:0.##}px;top:4px;"),
                Class = "absolute size-[28px] rounded-pill bg-transparent border-0 p-0 cursor-pointer disabled:cursor-default outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                OnClick = _ =>
                {
                    InterruptAutoPlay();
                    bool hadFocus = HasFocusWithinDictation();
                    CancelDictation();
                    if (hadFocus)
                    {
                        QueueFocus(PendingFocus.Mic);
                    }
                },
                OnPointerEnter = _ => { _pill.CancelHovered = true; InvalidatePillPaint(); },
                OnPointerLeave = _ => { _pill.CancelHovered = false; _pill.CancelPressed = false; InvalidatePillPaint(); },
                OnPointerDown = _ => { _pill.CancelPressed = true; InvalidatePillPaint(); },
                OnPointerUp = _ => { _pill.CancelPressed = false; InvalidatePillPaint(); },
                OnKeyDown = e =>
                {
                    if (e.Modifiers == KeyModifiers.None && e.PhysicalKey is PhysicalKey.Enter or PhysicalKey.Space)
                    {
                        e.PreventDefault();
                        e.StopPropagation();
                        InterruptAutoPlay();
                        CancelDictation();
                        QueueFocus(PendingFocus.Mic);
                    }
                },
            };
            cancelBtn.Attributes["title"] = labels.Cancel;
            cancelBtn.Attributes["data-slot"] = "arc-dictation-button-cancel";
            pillChildren.Add(cancelBtn);

            string insertName = processing ? labels.Transcribing : labels.Insert;
            var insertBtn = new UIButton
            {
                Key = "btn-insert",
                Ref = _insertRef,
                Disabled = Disabled || processing,
                AriaLabel = insertName,
                Style = "right: 4px; top: 4px;",
                Class = "absolute size-[28px] rounded-pill bg-transparent border-0 p-0 cursor-pointer disabled:cursor-default outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                OnClick = _ =>
                {
                    InterruptAutoPlay();
                    ConfirmDictation();
                },
                OnPointerEnter = _ => { _pill.InsertHovered = true; InvalidatePillPaint(); },
                OnPointerLeave = _ => { _pill.InsertHovered = false; _pill.InsertPressed = false; InvalidatePillPaint(); },
                OnPointerDown = _ => { _pill.InsertPressed = true; InvalidatePillPaint(); },
                OnPointerUp = _ => { _pill.InsertPressed = false; InvalidatePillPaint(); },
                OnKeyDown = e =>
                {
                    if (e.Modifiers == KeyModifiers.None && e.PhysicalKey is PhysicalKey.Enter or PhysicalKey.Space && !processing)
                    {
                        e.PreventDefault();
                        e.StopPropagation();
                        InterruptAutoPlay();
                        ConfirmDictation();
                    }
                },
            };
            insertBtn.Attributes["title"] = insertName;
            insertBtn.Attributes["data-slot"] = "arc-dictation-button-insert";
            insertBtn.Attributes["data-busy"] = processing ? "true" : "false";
            pillChildren.Add(insertBtn);
        }
        else
        {
            var retryBtn = new UIButton
            {
                Key = "btn-retry",
                Ref = _retryRef,
                Disabled = Disabled,
                AriaLabel = labels.TryAgain,
                Style = FormattableString.Invariant($"width: {_pill.RetryWidth:0.#}px;"),
                Class = "absolute right-0 top-0 h-[36px] rounded-pill bg-transparent border-0 p-0 cursor-pointer disabled:cursor-default outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                OnClick = _ =>
                {
                    InterruptAutoPlay();
                    _focusInsertWhenShown = HasFocusWithinDictation();
                    StartDictation();
                },
                OnPointerEnter = _ => { _pill.RetryHovered = true; InvalidatePillPaint(); },
                OnPointerLeave = _ => { _pill.RetryHovered = false; _pill.RetryPressed = false; InvalidatePillPaint(); },
                OnPointerDown = _ => { _pill.RetryPressed = true; InvalidatePillPaint(); },
                OnPointerUp = _ => { _pill.RetryPressed = false; InvalidatePillPaint(); },
                OnKeyDown = e =>
                {
                    if (e.Modifiers == KeyModifiers.None && e.PhysicalKey is PhysicalKey.Enter or PhysicalKey.Space)
                    {
                        e.PreventDefault();
                        e.StopPropagation();
                        InterruptAutoPlay();
                        _focusInsertWhenShown = true;
                        StartDictation();
                    }
                },
            };
            retryBtn.Attributes["title"] = _controller.Error is { } err ? labels.Error(err) : labels.TryAgain;
            retryBtn.Attributes["data-slot"] = "arc-dictation-button-retry";
            pillChildren.Add(retryBtn);
        }

        var pillContainer = new Div
        {
            Style = FormattableString.Invariant($"margin-left: {DictationTokens.DictationMarginX:0}px; margin-right: {DictationTokens.DictationMarginX:0}px;"),
            Class = "relative inline-flex h-[36px] shrink-0 items-center justify-end",
            Children = pillChildren,
        };
        pillContainer.Attributes["data-slot"] = "arc-dictation-button-pill";

        // 4. Toolbar Far-Right: 36×36 Accent Send button with retained DrawingSurface spinner
        var sendSurface = new DrawingSurface(_sendPaintDelegate)
        {
            Ref = _sendSurfaceRef,
            Measure = _sendMeasureDelegate,
            ClipToBounds = false,
            PaintVersion = _sendPaintVersion,
            Class = "block size-[36px] pointer-events-none",
        };
        sendSurface.Attributes["aria-hidden"] = "true";

        var sendBtn = new UIButton
        {
            Ref = _sendBtnRef,
            Disabled = sendDisabled,
            AriaLabel = labels.Send,
            Class = "relative inline-flex size-[36px] shrink-0 items-center justify-center rounded-pill border-0 bg-transparent p-0 cursor-pointer disabled:cursor-default outline-none focus-visible:ring-2 focus-visible:ring-focus-ring focus-visible:ring-offset-2",
            OnClick = _ =>
            {
                InterruptAutoPlay();
                Send();
            },
            OnPointerEnter = _ => { _sendEngine.Hovered = true; InvalidateSendPaint(); },
            OnPointerLeave = _ => { _sendEngine.Hovered = false; _sendEngine.Pressed = false; InvalidateSendPaint(); },
            OnPointerDown = _ => { _sendEngine.Pressed = true; InvalidateSendPaint(); },
            OnPointerUp = _ => { _sendEngine.Pressed = false; InvalidateSendPaint(); },
            OnKeyDown = e =>
            {
                if (e.Modifiers == KeyModifiers.None && e.PhysicalKey is PhysicalKey.Enter or PhysicalKey.Space && !sendDisabled)
                {
                    e.PreventDefault();
                    e.StopPropagation();
                    InterruptAutoPlay();
                    Send();
                }
            },
            Children = [sendSurface],
        };
        sendBtn.Attributes["title"] = labels.Send;
        sendBtn.Attributes["data-slot"] = "arc-dictation-button-send";
        sendBtn.Attributes["data-busy"] = _isSending ? "true" : "false";

        var toolbar = new Div
        {
            Style = FormattableString.Invariant($"height: {DictationTokens.ToolbarHeight:0}px; margin-top: {DictationTokens.ToolbarMarginTop:0}px;"),
            Class = "flex w-full items-center",
            Children = [labelSlot, pillContainer, sendBtn],
        };
        toolbar.Attributes["data-slot"] = "arc-dictation-button-toolbar";

        var announcer = new Div
        {
            Ref = _announcerRef,
            Role = Role.Status,
            Class = "sr-only",
            Children = string.IsNullOrEmpty(_lastAnnouncement) ? [] : [new UIText(_lastAnnouncement)],
        };
        announcer.Attributes["aria-live"] = "polite";
        announcer.Attributes["data-slot"] = "arc-dictation-button-announcer";

        var root = new Div
        {
            Ref = _rootRef,
            Style = FormattableString.Invariant($"padding: {DictationTokens.CardPadding:0}px;") +
                (active ? $"border-color:{ArcSpecialAiParts.CssColor(_tokens.Accent, .35f)};" : ""),
            OnKeyDownCapture = OnRootKeyDownCapture,
            OnPointerDownCapture = _ => InterruptAutoPlay(),
            Children = [fieldContainer, toolbar, announcer],
        };

        root.Attributes["data-status"] = DictationControl.StatusAttribute(status);
        root.Attributes["data-dictating"] = active ? "true" : "false";
        root.Attributes["data-sending"] = _isSending ? "true" : "false";
        root.Attributes["data-narrow"] = _isNarrow ? "true" : "false";
        root.Attributes["data-compact"] = _isCompact ? "true" : "false";
        root.Attributes["data-tiny"] = _isTiny ? "true" : "false";
        root.Attributes["data-label-kind"] = LabelKind;

        return ArcSpecialAiParts.Style(
            root,
            "arc-dictation-button",
            ArcSpecialAiParts.Cn(
                "flex w-full max-w-xl flex-col rounded-[20px] border border-border bg-surface text-foreground transition-colors hover:border-border-strong focus-within:border-border-strong",
                Disabled ? "opacity-60" : null),
            Class,
            Rest);
    }

    private Node? BuildToolbarLabel(DictationButtonLabels labels, DictationStatus status)
    {
        string kind = ResolveLabelKind();
        if (kind == "error" && _controller.Error is { } code)
        {
            string errText = _isCompact ? labels.ErrorShort(code) : labels.Error(code);
            var glyph = ArcSpecialAiParts.Glyph(
                code == DictationErrorCode.NotAllowed ? DictationIcons.MicOff : ArcIcons.CircleAlert,
                "size-4 shrink-0 text-danger pointer-events-none");
            var txt = new UIText(errText) { Class = "truncate text-[13px] text-secondary" };
            var panel = new Div
            {
                Class = "flex min-w-0 items-center gap-1.5",
                Children = [glyph, txt],
            };
            panel.Attributes["data-slot"] = "arc-dictation-button-error";
            return panel;
        }

        if (kind == "processing") return new UIText(labels.Transcribing) { Class = "truncate text-[13px] text-secondary" };
        if (kind == "hints")
        {
            var panel = new Div
            {
                Class = "flex min-w-0 items-center gap-[5px] overflow-hidden",
                Children =
                [
                    BuildKeyCap(labels.InsertKey),
                    new UIText(labels.InsertHint) { Class = "mr-[7px] shrink-0 text-[12px] text-muted" },
                    BuildKeyCap(labels.CancelKey),
                    new UIText(labels.CancelHint) { Class = "shrink-0 text-[12px] text-muted" },
                ],
            };
            panel.Attributes["data-slot"] = "arc-dictation-button-hints";
            return panel;
        }

        if (_sentRemaining > 0 && status == DictationStatus.Idle)
        {
            return new Div
            {
                Class = "flex min-w-0 items-center gap-2 text-[13px] text-secondary",
                Children = [ArcSpecialAiParts.Glyph(ArcIcons.Check, "size-3.5 text-success"), new UIText(labels.SimulatedSent)],
            };
        }

        if (kind == "model" && EffectiveModel is { } model)
        {
            var glyph = ArcSpecialAiParts.Glyph(
                model.Mark ?? ArcIcons.Sparkles,
                "size-4 shrink-0 text-accent pointer-events-none");
            var name = new UIText(model.Name) { Class = "truncate text-[13px] text-secondary" };
            var panel = new Div
            {
                Class = "flex min-w-0 items-center gap-1.5",
                Children = [glyph, name],
            };
            panel.Attributes["data-slot"] = "arc-dictation-button-model";
            return panel;
        }

        return null;
    }

    private static Node BuildKeyCap(string text)
    {
        return new Span
        {
            Style = FormattableString.Invariant(
                $"font-size: {DictationTokens.KeyFontSize:0}px; padding: {DictationTokens.KeyPadY:0}px {DictationTokens.KeyPadX:0}px; border-radius: {DictationTokens.KeyCornerRadius:0}px;"),
            Class = "inline-flex shrink-0 items-center border border-border bg-surface font-medium text-secondary leading-tight",
            Children = [new UIText(text)],
        };
    }

    private string ResolveLabelKind()
    {
        var status = _controller.Status;
        bool active = status is DictationStatus.Starting or DictationStatus.Listening or DictationStatus.Processing;
        if (status is DictationStatus.Denied or DictationStatus.Error && _controller.Error is not null)
        {
            return "error";
        }
        if (IsComposer && active && _isNarrow) return "none";
        if (IsComposer && status == DictationStatus.Processing) return "processing";
        if (active && _isTiny)
        {
            return "none";
        }
        if (active && !_isNarrow && status != DictationStatus.Processing)
        {
            return "hints";
        }
        if (EffectiveModel is not null)
        {
            return "model";
        }
        return "none";
    }

    // ---- Keyboard Tunneling (1:1 with DictationButton.OnKeyDownTunnel) ----

    private void OnRootKeyDownCapture(KeyEvent e)
    {
        InterruptAutoPlay();
        if (Disabled)
        {
            return;
        }

        var status = _controller.Status;
        bool active = status is DictationStatus.Starting or DictationStatus.Listening or DictationStatus.Processing;

        if (e.PhysicalKey == PhysicalKey.Escape && e.Modifiers == KeyModifiers.None)
        {
            if (active)
            {
                bool hadDictFocus = HasFocusWithinDictation();
                CancelDictation();
                if (hadDictFocus)
                {
                    QueueFocus(PendingFocus.Mic);
                }
                e.PreventDefault();
                e.StopPropagation();
                return;
            }
            if (status is DictationStatus.Denied or DictationStatus.Error)
            {
                bool hadDictFocus = HasFocusWithinDictation();
                DismissError();
                if (hadDictFocus)
                {
                    QueueFocus(PendingFocus.Mic);
                }
                e.PreventDefault();
                e.StopPropagation();
                return;
            }
        }

        if (e.PhysicalKey == PhysicalKey.Enter && e.Modifiers == KeyModifiers.None)
        {
            Element? target = e.Target;
            // Keep Mic, Cancel, Retry, Send buttons' own actions intact
            if (IsButtonTarget(target) && !ReferenceEquals(target, _insertRef.Current))
            {
                return;
            }

            if (status == DictationStatus.Listening)
            {
                // Enter inserts from anywhere inside the card while listening
                ConfirmDictation();
                e.PreventDefault();
                e.StopPropagation();
                return;
            }
            if (active)
            {
                e.PreventDefault();
                e.StopPropagation();
                return;
            }
            if (IsInside(_fieldRef.Current, target))
            {
                // Enter in field sends; Shift+Enter adds a newline
                e.PreventDefault();
                e.StopPropagation();
                Send();
            }
        }
    }

    private bool IsButtonTarget(Element? target)
    {
        return IsInside(_micRef.Current, target)
            || IsInside(_cancelRef.Current, target)
            || IsInside(_insertRef.Current, target)
            || IsInside(_retryRef.Current, target)
            || IsInside(_sendBtnRef.Current, target);
    }

    private static bool IsInside(Element? ancestor, Element? node)
    {
        if (ancestor is null || node is null)
        {
            return false;
        }
        for (Element? cur = node; cur is not null; cur = cur.Parent)
        {
            if (ReferenceEquals(cur, ancestor))
            {
                return true;
            }
        }
        return false;
    }

    // ---- Controller Event Handlers ----

    private void OnControllerStatusChanged(object? sender, DictationStatusChangedEventArgs e)
    {
        var labels = EffectiveLabels;
        bool hadFocus = HasFocusWithinDictation();
        _focusAtStop = hadFocus;

        if (e.Status == DictationStatus.Listening)
        {
            _pill.UpdateTimer(_controller.Elapsed, labels);
            Announce(_controller.IsSimulated ? labels.SimulatedAnnouncement : labels.ListeningAnnouncement);
        }
        else if (e.Status == DictationStatus.Processing)
        {
            Announce(labels.TranscribingAnnouncement);
        }
        else if (e.Status is DictationStatus.Denied or DictationStatus.Error)
        {
            _sendAfterCommit = false;
            if (e.Error is { } code)
            {
                Announce(labels.ErrorAnnouncement(code));
            }
            if (hadFocus || _focusInsertWhenShown)
            {
                _pendingFocus = PendingFocus.Retry;
            }
        }

        if (e.Status == DictationStatus.Starting && _focusInsertWhenShown)
        {
            _pendingFocus = PendingFocus.Insert;
        }

        if (e.Status == DictationStatus.Idle)
        {
            _focusInsertWhenShown = false;
        }

        _pill.MicHovered = false;
        _pill.MicPressed = false;
        _pill.CancelHovered = false;
        _pill.CancelPressed = false;
        _pill.InsertHovered = false;
        _pill.InsertPressed = false;
        _pill.RetryHovered = false;
        _pill.RetryPressed = false;

        _pill.SyncState(e.Status, e.Error, labels, _controller.Elapsed, _effectiveMotionLevel, instant: false);
        UpdateLoop();
        if (IsMounted)
        {
            Invalidate();
        }
        OnStatusChanged?.Invoke(e.Status);
        OnDictationStatusChanged?.Invoke(e);
    }

    private void OnControllerTranscriptChanged(object? sender, DictationTranscriptEventArgs e)
    {
        // Zero DOM rebuilds! Live words paint straight onto the retained DictationFieldEngine DrawingSurface.
        if (e.Transcript.IsEmpty)
        {
            _field.ClearLive();
        }
        else
        {
            _field.SetLive(e.Transcript, _effectiveMotionLevel, IsMounted);
        }
        _fieldLayoutVersion++;
        (_fieldSurfaceRef.Current as DrawingSurfaceElement)?.InvalidateLayout();
        InvalidateFieldPaint();
        UpdateLoop();
        OnLiveTranscriptChanged?.Invoke(e);
    }

    private void OnControllerCommitted(object? sender, DictationCommittedEventArgs e)
    {
        _field.ClearLive();
        _fieldLayoutVersion++;
        _text = DictationText.Join(_text, e.Text);
        Announce(EffectiveLabels.InsertedAnnouncement(e.WordCount));
        if (_focusAtStop)
        {
            _pendingFocus = PendingFocus.Field;
        }

        if (IsMounted)
        {
            Invalidate();
        }

        OnTranscriptChanged?.Invoke(_text);
        OnCommitted?.Invoke(e.Text);
        OnDictationCommitted?.Invoke(e);

        if (_sendAfterCommit)
        {
            _sendAfterCommit = false;
            Send();
        }
    }

    private void OnControllerCancelled(object? sender, EventArgs e)
    {
        _sendAfterCommit = false;
        _field.ClearLive();
        Announce(EffectiveLabels.CancelledAnnouncement);
        InvalidateFieldPaint();
        OnCancelled?.Invoke();
    }

    private void OnControllerSpeechEnded(object? sender, EventArgs e)
    {
        _autoSpeechEnded = true;
        OnSpeechEnded?.Invoke();
    }

    // ---- AutoPlay State Machine (zero background timers) ----

    private void StartAutoPlay()
    {
        if (_autoPhase != AutoPlayPhase.Stopped || _autoInterrupted)
        {
            return;
        }
        _autoPhase = AutoPlayPhase.IdleWait;
        _autoTimer = AutoPlayIdleDelay.TotalSeconds;
        _autoListenElapsed = 0.0;
        _autoSpeechEnded = false;
    }

    private void UpdateAutoPlayFromProps()
    {
        if (AutoPlay && !_autoInterrupted && EffectiveRecognizer is not null && Recognizer is null)
        {
            if (_autoPhase == AutoPlayPhase.Stopped)
            {
                StartAutoPlay();
            }
        }
        else if (_autoPhase != AutoPlayPhase.Stopped)
        {
            _autoPhase = AutoPlayPhase.Stopped;
            if (_controller.IsActive)
            {
                _controller.Cancel();
            }
            if (_autoText is not null && string.Equals(_text, _autoText, StringComparison.Ordinal))
            {
                _text = string.Empty;
                OnTranscriptChanged?.Invoke(string.Empty);
            }
            _autoText = null;
        }
    }

    private void StepAutoPlay(double dt)
    {
        if (_autoPhase == AutoPlayPhase.Stopped || _autoInterrupted)
        {
            return;
        }

        switch (_autoPhase)
        {
            case AutoPlayPhase.IdleWait:
                _autoTimer -= dt;
                if (_autoTimer <= 0.0)
                {
                    if (_controller.IsActive || (!string.IsNullOrEmpty(_text) && _text != _autoText))
                    {
                        _autoTimer = AutoPlayIdleDelay.TotalSeconds;
                        return;
                    }
                    _autoSpeechEnded = false;
                    _autoListenElapsed = 0.0;
                    _autoPhase = AutoPlayPhase.Starting;
                    StartDictation();
                }
                break;

            case AutoPlayPhase.Starting:
                if (_controller.Status == DictationStatus.Listening)
                {
                    _autoPhase = AutoPlayPhase.Listening;
                    _autoListenElapsed = 0.0;
                }
                else if (_controller.Status is DictationStatus.Idle or DictationStatus.Denied or DictationStatus.Error)
                {
                    _autoPhase = AutoPlayPhase.IdleWait;
                    _autoTimer = AutoPlayIdleDelay.TotalSeconds;
                }
                break;

            case AutoPlayPhase.Listening:
                _autoListenElapsed += dt;
                if (_controller.Status != DictationStatus.Listening)
                {
                    _autoPhase = AutoPlayPhase.Processing;
                }
                else if (_autoSpeechEnded || _autoListenElapsed >= AutoPlayListenLimit.TotalSeconds)
                {
                    _autoPhase = AutoPlayPhase.BeforeInsert;
                    _autoTimer = AutoPlayBeforeInsertDelay.TotalSeconds;
                }
                break;

            case AutoPlayPhase.BeforeInsert:
                _autoTimer -= dt;
                if (_autoTimer <= 0.0)
                {
                    if (_controller.Status == DictationStatus.Listening)
                    {
                        ConfirmDictation();
                    }
                    _autoPhase = AutoPlayPhase.Processing;
                }
                break;

            case AutoPlayPhase.Processing:
                if (!_controller.IsActive)
                {
                    _autoText = _text;
                    if (!LoopAutoPlay)
                    {
                        _autoPhase = AutoPlayPhase.Stopped;
                        return;
                    }
                    _autoPhase = AutoPlayPhase.BeforeSend;
                    _autoTimer = IsComposer ? .90 : AutoPlayBeforeSendDelay.TotalSeconds;
                }
                break;

            case AutoPlayPhase.BeforeSend:
                _autoTimer -= dt;
                if (_autoTimer <= 0.0)
                {
                    if (!string.IsNullOrEmpty(_text) && string.Equals(_text, _autoText, StringComparison.Ordinal))
                    {
                        _autoPhase = AutoPlayPhase.Sending;
                        Send();
                    }
                    else
                    {
                        _autoText = null;
                        _autoPhase = AutoPlayPhase.IdleWait;
                        _autoTimer = AutoPlayIdleDelay.TotalSeconds;
                    }
                }
                break;

            case AutoPlayPhase.Sending:
                if (!_isSending)
                {
                    _autoText = null;
                    _autoPhase = AutoPlayPhase.IdleWait;
                    _autoTimer = IsComposer ? 2.3 : AutoPlayIdleDelay.TotalSeconds;
                }
                break;
        }
    }

    // ---- Helpers ----

    private void SetSending(bool sending)
    {
        if (_isSending == sending)
        {
            return;
        }
        _isSending = sending;
        _sendEngine.SyncState(_isSending, _effectiveMotionLevel);
        InvalidateSendPaint();
        if (IsMounted)
        {
            Invalidate();
        }
    }

    private void CompleteSendClear(string sentMessage, bool invokeLegacySend)
    {
        _text = string.Empty;
        _fieldLayoutVersion++;
        Announce(_sentRemaining > 0 ? EffectiveLabels.SimulatedSent : EffectiveLabels.SentAnnouncement);
        if (IsMounted)
        {
            Invalidate();
        }
        if (invokeLegacySend)
        {
            OnSend?.Invoke(sentMessage);
        }
        OnTranscriptChanged?.Invoke(string.Empty);
    }

    private void SyncExternalText()
    {
        if (!_syncedInitial)
        {
            _syncedInitial = true;
            _lastPropText = Text;
            if (Text is not null)
            {
                _text = Text;
            }
            return;
        }
        if (!string.Equals(Text, _lastPropText, StringComparison.Ordinal))
        {
            _lastPropText = Text;
            _text = Text ?? string.Empty;
        }
    }

    private SimulatedDictationRecognizer GetOrCreateDefaultSimulation()
    {
        if (_defaultSimulation is null || !ReferenceEquals(_lastPhrases, Phrases))
        {
            _lastPhrases = Phrases;
            _defaultSimulation = new SimulatedDictationRecognizer
            {
                Scripts = Phrases is { Count: > 0 } ? [Phrases] : SimulatedDictationRecognizer.DefaultScripts,
            };
        }
        return _defaultSimulation;
    }

    private void SyncRecognizerAndOptions()
    {
        IDictationRecognizer? source = EffectiveRecognizer;
        if (!ReferenceEquals(source, _controller.Recognizer))
        {
            if (_controller.IsActive)
            {
                _controller.Cancel();
            }
            _controller.Recognizer = source;
        }
        _controller.MaxDuration = MaxDurationSeconds > 0.0 ? TimeSpan.FromSeconds(MaxDurationSeconds) : TimeSpan.Zero;
    }

    private void SyncBreakpoints()
    {
        double width = ContainerWidthOverride
            ?? (_rootRef.Current is { } rootEl ? rootEl.GetBoundingClientRect().Width : 0.0);
        if (width <= 0.0)
        {
            return;
        }
        ApplySize(width);
    }

    private bool ApplySize(double width)
    {
        float recording = RecordingWidth(width);
        float fontSize = IsComposer && width <= 522 ? 16 : DictationTokens.FieldFontSize;
        bool narrow = IsComposer ? width <= DictationTokens.NarrowWidth : width < DictationTokens.NarrowWidth;
        bool compact = width < DictationTokens.CompactWidth;
        bool tiny = width <= DictationTokens.TinyWidth;
        bool resized = Math.Abs(_pill.RecordingWidth - recording) > .5f || fontSize != _field.FontSize;
        if (!resized && narrow == _isNarrow && compact == _isCompact && tiny == _isTiny) return false;
        if (resized)
        {
            _field.FontSize = fontSize;
            _fieldLayoutVersion++;
            _pill.RecordingWidth = recording;
        }
        _isNarrow = narrow;
        _isCompact = compact;
        _isTiny = tiny;
        return true;
    }

    private void Announce(string message)
    {
        _lastAnnouncement = message;
    }

    private bool HasFocusWithinDictation()
    {
        Element? focused = Root?.FocusManager.FocusedElement;
        if (focused is null)
        {
            return false;
        }
        return IsInside(_micRef.Current, focused)
            || IsInside(_cancelRef.Current, focused)
            || IsInside(_insertRef.Current, focused)
            || IsInside(_retryRef.Current, focused);
    }

    private void QueueFocus(PendingFocus target)
    {
        _pendingFocus = target;
        ApplyPendingFocus();
    }

    private void ApplyPendingFocus()
    {
        if (_pendingFocus == PendingFocus.None)
        {
            return;
        }
        Element? target = _pendingFocus switch
        {
            PendingFocus.Field => _fieldRef.Current,
            PendingFocus.Mic => _micRef.Current,
            PendingFocus.Insert => _insertRef.Current,
            PendingFocus.Retry => _retryRef.Current,
            _ => null,
        };
        if (target is not null)
        {
            var kind = _pendingFocus;
            _pendingFocus = PendingFocus.None;
            target.Focus();
            if (kind == PendingFocus.Field && target is InputElement input)
            {
                int len = input.Value.Length;
                input.SetSelectionRange(len, len);
            }
        }
    }

    // ---- Retained DrawingSurface Callbacks ----

    private Size MeasurePillSurface(DrawingSurfaceMeasureContext ctx)
    {
        float w = _pill.ActiveFace switch
        {
            DictationPillFace.Recording => _pill.RecordingWidth,
            DictationPillFace.Retry => _pill.RetryWidth,
            _ => _pill.IsMoving ? _pill.RecordingWidth : _pill.RestWidth,
        };
        return new Size(MathF.Max(DictationTokens.ButtonSize, w), DictationTokens.ButtonSize);
    }

    private void PaintPillSurface(DrawingSurfacePaintContext ctx)
    {
        _pill.Paint(ctx.DrawingContext, ctx.TextEngine, ctx.ContentBox, _tokens, _dTokens, _effectiveMotionLevel);
    }

    private Size MeasureFieldSurface(DrawingSurfaceMeasureContext ctx)
    {
        float w = float.IsFinite(ctx.AvailableWidth) && ctx.AvailableWidth > 0f ? ctx.AvailableWidth : 320f;
        float h = _field.MeasureHeight(ctx.TextEngine, _text, w);
        return new Size(w, Math.Clamp(h, MinimumFieldHeight, DictationTokens.FieldMaxHeight));
    }

    private void PaintFieldSurface(DrawingSurfacePaintContext ctx)
    {
        if (!_controller.IsActive) return;
        string? hint = IsComposer && !_field.HasLive ? EffectiveLabels.SpeakNow : Placeholder;
        _field.Paint(ctx.DrawingContext, ctx.TextEngine, ctx.ContentBox, _text, hint, _tokens, _dTokens);
    }

    private Size MeasureSendSurface(DrawingSurfaceMeasureContext ctx)
    {
        return new Size(DictationTokens.ButtonSize, DictationTokens.ButtonSize);
    }

    private void PaintSendSurface(DrawingSurfacePaintContext ctx)
    {
        _sendEngine.Paint(ctx.DrawingContext, ctx.ContentBox, _tokens, _effectiveMotionLevel);
    }

    // ---- Unified Single-Timer UIClock Loop (Zero Idle Timers) ----

    private bool NeedsFrames()
    {
        if (IsPaused || !IsMounted || _unmounting)
        {
            return false;
        }
        return _controller.HasActiveSimulationStep
            || _controller.IsActive
            || _pill.NeedsFrames(_effectiveMotionLevel)
            || _field.NeedsFrames(_effectiveMotionLevel)
            || _sendEngine.NeedsFrames(_effectiveMotionLevel)
            || _sentRemaining > 0
            || (_isSending && _simulatedSendRemaining > 0.0)
            || _autoPhase != AutoPlayPhase.Stopped;
    }

    private void UpdateLoop()
    {
        if (_inTick)
        {
            return;
        }
        if (!NeedsFrames())
        {
            StopLoop();
            return;
        }
        if (_timer is not null)
        {
            return;
        }
        if (Root?.Clock is not { } clock)
        {
            return;
        }
        _lastClock = clock.Now;
        _hasClock = true;
        _tickDelegate ??= OnClockTick;
        _timer = clock.Schedule(s_frameInterval, _tickDelegate);
    }

    private void StopLoop()
    {
        _viewport?.Cancel();
        _timer?.Dispose();
        _timer = null;
        _hasClock = false;
    }

    private void OnClockTick()
    {
        _timer = null;
        if (!IsMounted || Root?.Clock is not { } clock)
        {
            _hasClock = false;
            return;
        }
        if (!DemoViewport.Enabled && IsAutoPlaying && AiVisibleTimer.WaitIfHidden(_rootRef, _tickDelegate ??= OnClockTick, out _timer))
        {
            _hasClock = false;
            return;
        }

        if (DemoViewport.Enabled && Recognizer is null && !_isSending &&
            _autoPhase != AutoPlayPhase.Stopped &&
            (_viewport ??= new(_rootRef, UpdateLoop)).WaitIfHidden(Root))
            return;

        // Keep responsive breakpoints synchronized if container resized
        double measuredW = ContainerWidthOverride
            ?? (_rootRef.Current is { } rootEl ? rootEl.GetBoundingClientRect().Width : 0.0);
        if (measuredW > 0.0 && ApplySize(measuredW)) Invalidate();

        TimeSpan now = clock.Now;
        double dt = _hasClock ? Math.Clamp((now - _lastClock).TotalSeconds, 0.0, 0.1) : 0.016;
        _lastClock = now;
        _hasClock = true;

        bool wasMoving = _pill.IsMoving;
        _inTick = true;
        try
        {
            Advance(dt);
        }
        finally
        {
            _inTick = false;
        }

        if (wasMoving && !_pill.IsMoving && _pill.ActiveFace == DictationPillFace.Mic)
        {
            (_pillSurfaceRef.Current as DrawingSurfaceElement)?.InvalidateLayout();
        }
        UpdateLoop();
    }

    private void InvalidatePillPaint()
    {
        (_pillSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
    }

    private void InvalidateFieldPaint() =>
        (_fieldSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();

    private void InvalidateSendPaint()
    {
        (_sendSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
    }

    private ArcMotionLevel ResolveMotionLevel() => MotionLevelOverride ?? ArcThemeManager.MotionLevel;
}
