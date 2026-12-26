using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Platform;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// Standalone morphing dictation mic and recording pill control ported 1:1 from official <c>TKCode.Arc.DictationControl</c>,
/// rendered on a retained <see cref="DrawingSurface"/> driven by <see cref="UIClock"/> with zero per-frame DOM rebuilds.
/// <para>
/// At rest, renders a 36 px ghost mic button. Starting springs it leftward into a 216 px recording pill containing
/// Cancel (28 px), a live traveling audio waveform, a tabular elapsed timer, and Insert (28 px accent, anchored where
/// the mic was). Processing crossfades Insert into a spinning transcribing arc; Denied/Error morphs into Try again.
/// </para>
/// </summary>
public sealed partial class DictationControl : Component
{
    private static readonly TimeSpan s_frameInterval = TimeSpan.FromMilliseconds(16);

    private readonly DictationController _controller = new();
    private readonly DictationPillEngine _pill = new();
    private readonly Ref<Element> _rootRef = new();
    private readonly Ref<Element> _surfaceRef = new();
    private readonly Ref<Element> _micRef = new();
    private readonly Ref<Element> _cancelRef = new();
    private readonly Ref<Element> _insertRef = new();
    private readonly Ref<Element> _retryRef = new();
    private readonly Ref<Element> _announcerRef = new();

    private IDisposable? _timer;
    private TimeSpan _lastClock;
    private bool _hasClock;
    private bool _inTick;
    private bool _unmounting;
    private int _buildCount;
    private int _paintVersion;
    private int _layoutVersion;
    private bool _focusInsertWhenShown;
    private bool _focusAtStop;
    private string _lastAnnouncement = string.Empty;
    private static readonly ArcDesignTokens s_defaultTokens = ArcDesignTokens.Compute(ArcThemeState.Default);
    private static readonly DictationTokens s_defaultDictationTokens = DictationTokens.Compute(s_defaultTokens);

    private ArcDesignTokens _tokens = s_defaultTokens;
    private DictationTokens _dTokens = s_defaultDictationTokens;
    private ArcMotionLevel _effectiveMotionLevel = ArcMotionLevel.Full;

    private Func<DrawingSurfaceMeasureContext, Size>? _measureDelegate;
    private Action<DrawingSurfacePaintContext>? _paintDelegate;
    private Action? _tickDelegate;

    private enum PendingFocus
    {
        None,
        Mic,
        Insert,
        Retry,
    }

    private PendingFocus _pendingFocus;

    public DictationControl()
    {
        _controller.UseExternalClock = true;
        _pill.Waveform.LevelSource = () => _controller.Level;
        _controller.StatusChanged += OnControllerStatusChanged;
        _controller.TranscriptChanged += OnControllerTranscriptChanged;
        _controller.Committed += OnControllerCommitted;
        _controller.Cancelled += OnControllerCancelled;
        _controller.SpeechEnded += OnControllerSpeechEnded;
    }

    protected override bool PropsEqual(Component other) => other is DictationControl o
        && ReferenceEquals(Recognizer, o.Recognizer)
        && ReferenceEquals(Simulation, o.Simulation)
        && EqualityComparer<double>.Default.Equals(MaxDuration, o.MaxDuration)
        && ReferenceEquals(_labelsOverride, o._labelsOverride)
        && Disabled == o.Disabled
        && IsPaused == o.IsPaused
        && MotionLevelOverride == o.MotionLevelOverride
        && OnTranscriptChanged == o.OnTranscriptChanged
        && OnCommitted == o.OnCommitted
        && OnCancelled == o.OnCancelled
        && OnSpeechEnded == o.OnSpeechEnded
        && OnStatusChanged == o.OnStatusChanged
        && OnReady == o.OnReady
        && string.Equals(Class, o.Class, StringComparison.Ordinal)
        && EqualityComparer<AttributeDictionary?>.Default.Equals(Rest, o.Rest);

    protected override void AdoptProps(Component other)
    {
        var o = (DictationControl)other;
        Recognizer = o.Recognizer;
        Simulation = o.Simulation;
        MaxDuration = o.MaxDuration;
        _labelsOverride = o._labelsOverride;
        Disabled = o.Disabled;
        IsPaused = o.IsPaused;
        MotionLevelOverride = o.MotionLevelOverride;
        OnTranscriptChanged = o.OnTranscriptChanged;
        OnCommitted = o.OnCommitted;
        OnCancelled = o.OnCancelled;
        OnSpeechEnded = o.OnSpeechEnded;
        OnStatusChanged = o.OnStatusChanged;
        OnReady = o.OnReady;
        Class = o.Class;
        Rest = o.Rest;
    }

    /// <summary>The speech source. Null falls back to <see cref="Simulation"/>; with neither, starting fails as unavailable.</summary>
    public IDictationRecognizer? Recognizer { get; set; }

    /// <summary>Optional simulated speech source used while <see cref="Recognizer"/> is null.</summary>
    public SimulatedDictationRecognizer? Simulation { get; set; }

    /// <summary>Seconds before listening stops and inserts automatically; 0 or less disables the limit.</summary>
    public double MaxDuration { get; set; } = 120.0;

    /// <summary>Customizable labels, error copy, time formatter, and screen-reader announcements.</summary>
    private DictationButtonLabels? _labelsOverride;
    [System.Diagnostics.CodeAnalysis.AllowNull]
    public DictationButtonLabels Labels
    {
        get => _labelsOverride ?? DictationButtonLabels.FromLocalization(ArcLocalization.ResolveManager(this));
        set { _labelsOverride = value; }
    }

    /// <summary>Disables interaction when true.</summary>
    public bool Disabled { get; set; }

    /// <summary>Freezes all animations and simulation ticks with zero active timers.</summary>
    public bool IsPaused { get; set; }

    /// <summary>Optional per-instance motion level override (defaults to active <see cref="ArcThemeManager.MotionLevel"/>).</summary>
    public ArcMotionLevel? MotionLevelOverride { get; set; }

    /// <summary>Invoked whenever the live transcript changes.</summary>
    public Action<DictationTranscriptEventArgs>? OnTranscriptChanged { get; set; }

    /// <summary>Invoked with finalized text when dictation commits.</summary>
    public Action<DictationCommittedEventArgs>? OnCommitted { get; set; }

    /// <summary>Invoked when dictation is cancelled.</summary>
    public Action? OnCancelled { get; set; }

    /// <summary>Invoked when the recognizer detects the end of an utterance.</summary>
    public Action? OnSpeechEnded { get; set; }

    /// <summary>Invoked on every status change (including denied/error codes).</summary>
    public Action<DictationStatusChangedEventArgs>? OnStatusChanged { get; set; }

    /// <summary>Invoked on mount with this component instance.</summary>
    public Action<DictationControl>? OnReady { get; set; }

    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    /// <summary>Current dictation lifecycle status.</summary>
    public DictationStatus Status => _controller.Status;

    /// <summary>Error code when in <see cref="DictationStatus.Denied"/> or <see cref="DictationStatus.Error"/>.</summary>
    public DictationErrorCode? Error => _controller.Error;

    /// <summary>Live cumulative transcript of the current session.</summary>
    public DictationTranscript Transcript => _controller.Transcript;

    /// <summary>Elapsed listening duration.</summary>
    public TimeSpan Elapsed => _controller.Elapsed;

    /// <summary>Latest input level (0..1).</summary>
    public double Level => _controller.Level;

    /// <summary>Formatted timer text currently painted inside the pill.</summary>
    public string TimerText => _pill.TimerText;

    /// <summary>Most recent screen-reader announcement.</summary>
    public string LastAnnouncement => _lastAnnouncement;

    /// <summary>True when the internal <see cref="UIClock"/> animation timer is scheduled.</summary>
    public bool IsLoopActive => _timer is not null;

    /// <summary>Number of times <see cref="Build"/> has executed (strictly constant across animation frames).</summary>
    public int BuildCount => _buildCount;

    /// <summary>Underlying headless state machine.</summary>
    public DictationController Controller => _controller;

    internal DictationPillEngine PillEngine => _pill;
    internal DictationWaveformEngine WaveformEngine => _pill.Waveform;
    internal bool HadFocusAtStop => _focusAtStop;

    private DictationButtonLabels EffectiveLabels =>
        _labelsOverride ?? DictationButtonLabels.ResolveCached(ArcLocalization.ResolveManager(this));

    /// <summary>Starts dictating (from idle, denied, or error).</summary>
    public void Start()
    {
        if (Disabled)
        {
            return;
        }
        SyncRecognizerAndOptions();
        _ = _controller.StartAsync();
        UpdateLoop();
    }

    /// <summary>Stops listening and inserts the transcript.</summary>
    public void Confirm()
    {
        _ = _controller.ConfirmAsync();
        UpdateLoop();
    }

    /// <summary>Cancels the active dictation and discards its words.</summary>
    public void Cancel()
    {
        _controller.Cancel();
        UpdateLoop();
    }

    /// <summary>Dismisses a denied or failed state back to idle.</summary>
    public void Dismiss()
    {
        _controller.Dismiss();
        UpdateLoop();
    }

    /// <summary>Deterministically advances simulation, waveform, pill spring, timer, and spinner without DOM rebuilds.</summary>
    public bool Advance(double seconds)
    {
        if (IsPaused)
        {
            return false;
        }
        double dt = Math.Max(0.0, seconds);
        _controller.Tick(dt);
        bool timerChanged = _pill.UpdateTimer(_controller.Elapsed, EffectiveLabels);
        bool pillActive = _pill.Step(dt, _effectiveMotionLevel);
        if (pillActive || timerChanged)
        {
            InvalidateSurfacePaint();
        }
        return !IsPaused && NeedsFrames();
    }

    protected override void OnMount()
    {
        _unmounting = false;
        _tokens = ArcThemeManager.PeekTokens();
        _dTokens = DictationTokens.Compute(_tokens);
        _effectiveMotionLevel = ResolveMotionLevel();
        SyncRecognizerAndOptions();
        _pill.Disabled = Disabled;
        _pill.SyncState(_controller.Status, _controller.Error, EffectiveLabels, _controller.Elapsed, _effectiveMotionLevel, instant: true);
        UpdateLoop();
        InvalidateSurfacePaint();
        OnReady?.Invoke(this);
    }

    protected override void OnUnmount()
    {
        _unmounting = true;
        _controller.Cancel();
        StopLoop();
        _pill.Waveform.Reset();
    }

    protected override Node Build()
    {
        _buildCount++;
        _ = _labelsOverride is null ? DictationButtonLabels.ResolveCached(ArcLocalization.ResolveManager(this)) : null;
        _tokens = ArcThemeManager.Tokens;
        _dTokens = DictationTokens.Compute(_tokens);
        _effectiveMotionLevel = ResolveMotionLevel();

        SyncRecognizerAndOptions();
        var labels = EffectiveLabels;
        var status = _controller.Status;
        _pill.Disabled = Disabled;
        _pill.SyncState(status, _controller.Error, labels, _controller.Elapsed, _effectiveMotionLevel, instant: !IsMounted);
        _paintVersion++;

        if (IsMounted)
        {
            UpdateLoop();
        }

        UseEffect(() =>
        {
            ApplyPendingFocus();
            return null;
        }, status, _pendingFocus);

        _measureDelegate ??= MeasureSurface;
        _paintDelegate ??= PaintSurface;

        var surface = new DrawingSurface(_paintDelegate)
        {
            Ref = _surfaceRef,
            Measure = _measureDelegate,
            ClipToBounds = false,
            PaintVersion = _paintVersion,
            LayoutVersion = _layoutVersion,
            Role = Role.Image,
            Class = "block shrink-0 pointer-events-none",
        };
        surface.Attributes["aria-hidden"] = "true";
        surface.Attributes["data-slot"] = "arc-dictation-control-waveform";

        bool active = status is DictationStatus.Starting or DictationStatus.Listening or DictationStatus.Processing;
        bool failed = status is DictationStatus.Denied or DictationStatus.Error;
        bool processing = status == DictationStatus.Processing;

        var children = new NodeList { surface };

        if (!active && !failed)
        {
            var micBtn = new UIButton
            {
                Key = "face-mic",
                Ref = _micRef,
                Disabled = Disabled,
                AriaLabel = labels.Dictate,
                Class = "absolute right-0 top-0 size-[36px] rounded-pill bg-transparent border-0 p-0 cursor-pointer disabled:cursor-default outline-none focus-visible:ring-2 focus-visible:ring-focus-ring focus-visible:ring-offset-2",
                OnClick = _ =>
                {
                    _focusInsertWhenShown = HasFocusWithin();
                    Start();
                },
                OnPointerEnter = _ => { _pill.MicHovered = true; InvalidateSurfacePaint(); },
                OnPointerLeave = _ => { _pill.MicHovered = false; _pill.MicPressed = false; InvalidateSurfacePaint(); },
                OnPointerDown = _ => { _pill.MicPressed = true; InvalidateSurfacePaint(); },
                OnPointerUp = _ => { _pill.MicPressed = false; InvalidateSurfacePaint(); },
                OnKeyDown = e =>
                {
                    if (e.Modifiers == KeyModifiers.None && e.PhysicalKey is PhysicalKey.Enter or PhysicalKey.Space)
                    {
                        e.PreventDefault();
                        e.StopPropagation();
                        _focusInsertWhenShown = true;
                        Start();
                    }
                },
            };
            micBtn.Attributes["title"] = labels.Dictate;
            micBtn.Attributes["data-slot"] = "arc-dictation-control-mic";
            children.Add(micBtn);
        }
        else if (active)
        {
            var cancelBtn = new UIButton
            {
                Key = "face-cancel",
                Ref = _cancelRef,
                Disabled = Disabled,
                AriaLabel = labels.Cancel,
                Style = "right: 184px; top: 4px;",
                Class = "absolute size-[28px] rounded-pill bg-transparent border-0 p-0 cursor-pointer disabled:cursor-default outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                OnClick = _ =>
                {
                    bool hadFocus = HasFocusWithin();
                    Cancel();
                    if (hadFocus)
                    {
                        QueueFocus(PendingFocus.Mic);
                    }
                },
                OnPointerEnter = _ => { _pill.CancelHovered = true; InvalidateSurfacePaint(); },
                OnPointerLeave = _ => { _pill.CancelHovered = false; _pill.CancelPressed = false; InvalidateSurfacePaint(); },
                OnPointerDown = _ => { _pill.CancelPressed = true; InvalidateSurfacePaint(); },
                OnPointerUp = _ => { _pill.CancelPressed = false; InvalidateSurfacePaint(); },
                OnKeyDown = e =>
                {
                    if (e.Modifiers == KeyModifiers.None && e.PhysicalKey is PhysicalKey.Enter or PhysicalKey.Space)
                    {
                        e.PreventDefault();
                        e.StopPropagation();
                        Cancel();
                        QueueFocus(PendingFocus.Mic);
                    }
                },
            };
            cancelBtn.Attributes["title"] = labels.Cancel;
            cancelBtn.Attributes["data-slot"] = "arc-dictation-control-cancel";
            children.Add(cancelBtn);

            string insertName = processing ? labels.Transcribing : labels.Insert;
            var insertBtn = new UIButton
            {
                Key = "face-insert",
                Ref = _insertRef,
                Disabled = Disabled || processing,
                AriaLabel = insertName,
                Style = "right: 4px; top: 4px;",
                Class = "absolute size-[28px] rounded-pill bg-transparent border-0 p-0 cursor-pointer disabled:cursor-default outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                OnClick = _ => Confirm(),
                OnPointerEnter = _ => { _pill.InsertHovered = true; InvalidateSurfacePaint(); },
                OnPointerLeave = _ => { _pill.InsertHovered = false; _pill.InsertPressed = false; InvalidateSurfacePaint(); },
                OnPointerDown = _ => { _pill.InsertPressed = true; InvalidateSurfacePaint(); },
                OnPointerUp = _ => { _pill.InsertPressed = false; InvalidateSurfacePaint(); },
                OnKeyDown = e =>
                {
                    if (e.Modifiers == KeyModifiers.None && e.PhysicalKey is PhysicalKey.Enter or PhysicalKey.Space && !processing)
                    {
                        e.PreventDefault();
                        e.StopPropagation();
                        Confirm();
                    }
                },
            };
            insertBtn.Attributes["title"] = insertName;
            insertBtn.Attributes["data-slot"] = "arc-dictation-control-insert";
            insertBtn.Attributes["data-busy"] = processing ? "true" : "false";
            children.Add(insertBtn);
        }
        else
        {
            var retryBtn = new UIButton
            {
                Key = "face-retry",
                Ref = _retryRef,
                Disabled = Disabled,
                AriaLabel = labels.TryAgain,
                Style = FormattableString.Invariant($"width: {_pill.RetryWidth:0.#}px;"),
                Class = "absolute right-0 top-0 h-[36px] rounded-pill bg-transparent border-0 p-0 cursor-pointer disabled:cursor-default outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                OnClick = _ =>
                {
                    _focusInsertWhenShown = HasFocusWithin();
                    Start();
                },
                OnPointerEnter = _ => { _pill.RetryHovered = true; InvalidateSurfacePaint(); },
                OnPointerLeave = _ => { _pill.RetryHovered = false; _pill.RetryPressed = false; InvalidateSurfacePaint(); },
                OnPointerDown = _ => { _pill.RetryPressed = true; InvalidateSurfacePaint(); },
                OnPointerUp = _ => { _pill.RetryPressed = false; InvalidateSurfacePaint(); },
                OnKeyDown = e =>
                {
                    if (e.Modifiers == KeyModifiers.None && e.PhysicalKey is PhysicalKey.Enter or PhysicalKey.Space)
                    {
                        e.PreventDefault();
                        e.StopPropagation();
                        _focusInsertWhenShown = true;
                        Start();
                    }
                },
            };
            retryBtn.Attributes["title"] = _controller.Error is { } err ? labels.Error(err) : labels.TryAgain;
            retryBtn.Attributes["data-slot"] = "arc-dictation-control-retry";
            children.Add(retryBtn);
        }

        var announcer = new Div
        {
            Ref = _announcerRef,
            Role = Role.Status,
            Class = "sr-only",
            Children = string.IsNullOrEmpty(_lastAnnouncement) ? [] : [new AwAUI.UI.Text(_lastAnnouncement)],
        };
        announcer.Attributes["aria-live"] = "polite";
        announcer.Attributes["data-slot"] = "arc-dictation-control-announcer";
        children.Add(announcer);

        var root = new Div
        {
            Ref = _rootRef,
            OnKeyDown = OnRootKeyDown,
            Children = children,
        };
        root.Attributes["data-status"] = StatusAttribute(status);
        root.Attributes["data-active"] = active ? "true" : "false";
        root.Attributes["data-processing"] = processing ? "true" : "false";
        root.Attributes["data-failed"] = failed ? "true" : "false";

        return ArcSpecialAiParts.Style(
            root,
            "arc-dictation-control",
            "relative inline-flex h-[36px] shrink-0 items-center justify-end select-none",
            Class,
            Rest);
    }

    internal bool HandleKey(PhysicalKey key, KeyModifiers modifiers)
    {
        if (modifiers != KeyModifiers.None)
        {
            return false;
        }
        var status = _controller.Status;
        if (key == PhysicalKey.Escape)
        {
            if (_controller.IsActive)
            {
                bool hadFocus = HasFocusWithin();
                Cancel();
                if (hadFocus)
                {
                    QueueFocus(PendingFocus.Mic);
                }
                return true;
            }
            if (status is DictationStatus.Denied or DictationStatus.Error)
            {
                bool hadFocus = HasFocusWithin();
                Dismiss();
                if (hadFocus)
                {
                    QueueFocus(PendingFocus.Mic);
                }
                return true;
            }
            return false;
        }
        if (key == PhysicalKey.Enter && status == DictationStatus.Listening)
        {
            Confirm();
            return true;
        }
        return false;
    }

    private void OnRootKeyDown(KeyEvent e)
    {
        if (HandleKey(e.PhysicalKey, e.Modifiers))
        {
            e.PreventDefault();
            e.StopPropagation();
        }
    }

    private void SyncRecognizerAndOptions()
    {
        IDictationRecognizer? source = Recognizer ?? Simulation;
        if (!ReferenceEquals(source, _controller.Recognizer))
        {
            if (_controller.IsActive)
            {
                _controller.Cancel();
            }
            _controller.Recognizer = source;
        }
        _controller.MaxDuration = MaxDuration > 0.0 ? TimeSpan.FromSeconds(MaxDuration) : TimeSpan.Zero;
    }

    private void OnControllerStatusChanged(object? sender, DictationStatusChangedEventArgs e)
    {
        var labels = EffectiveLabels;
        bool hadFocus = HasFocusWithin();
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
        else if (e.Status is DictationStatus.Denied or DictationStatus.Error && e.Error is { } code)
        {
            Announce(labels.ErrorAnnouncement(code));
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
        _layoutVersion++;
        UpdateLoop();
        if (IsMounted)
        {
            Invalidate();
        }
        OnStatusChanged?.Invoke(e);
    }

    private void OnControllerTranscriptChanged(object? sender, DictationTranscriptEventArgs e)
    {
        OnTranscriptChanged?.Invoke(e);
    }

    private void OnControllerCommitted(object? sender, DictationCommittedEventArgs e)
    {
        Announce(EffectiveLabels.InsertedAnnouncement(e.WordCount));
        OnCommitted?.Invoke(e);
        if (_focusAtStop)
        {
            QueueFocus(PendingFocus.Mic);
        }
    }

    private void OnControllerCancelled(object? sender, EventArgs e)
    {
        Announce(EffectiveLabels.CancelledAnnouncement);
        OnCancelled?.Invoke();
    }

    private void OnControllerSpeechEnded(object? sender, EventArgs e)
    {
        OnSpeechEnded?.Invoke();
    }

    private void Announce(string message)
    {
        _lastAnnouncement = message;
    }

    private bool HasFocusWithin()
    {
        Element? focused = Root?.FocusManager.FocusedElement;
        Element? root = _rootRef.Current;
        if (focused is null || root is null)
        {
            return false;
        }
        for (Element? cur = focused; cur is not null; cur = cur.Parent)
        {
            if (ReferenceEquals(cur, root))
            {
                return true;
            }
        }
        return false;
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
            PendingFocus.Mic => _micRef.Current,
            PendingFocus.Insert => _insertRef.Current,
            PendingFocus.Retry => _retryRef.Current,
            _ => null,
        };
        if (target is not null)
        {
            _pendingFocus = PendingFocus.None;
            target.Focus();
        }
    }

    private Size MeasureSurface(DrawingSurfaceMeasureContext ctx)
    {
        float w = _pill.ActiveFace switch
        {
            DictationPillFace.Recording => DictationTokens.PillWidth,
            DictationPillFace.Retry => _pill.RetryWidth,
            _ => _pill.IsMoving ? DictationTokens.PillWidth : DictationTokens.ButtonSize,
        };
        return new Size(MathF.Max(DictationTokens.ButtonSize, w), DictationTokens.ButtonSize);
    }

    private void PaintSurface(DrawingSurfacePaintContext ctx)
    {
        _pill.Paint(ctx.DrawingContext, ctx.TextEngine, ctx.ContentBox, _tokens, _dTokens, _effectiveMotionLevel);
    }

    private bool NeedsFrames()
    {
        if (IsPaused || !IsMounted || _unmounting)
        {
            return false;
        }
        return _controller.HasActiveSimulationStep
            || _controller.IsActive
            || _pill.NeedsFrames(_effectiveMotionLevel);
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
            InvalidateSurfaceLayout();
        }
        UpdateLoop();
    }

    private void InvalidateSurfacePaint()
    {
        (_surfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
    }

    private void InvalidateSurfaceLayout()
    {
        (_surfaceRef.Current as DrawingSurfaceElement)?.InvalidateLayout();
    }

    private ArcMotionLevel ResolveMotionLevel() => MotionLevelOverride ?? ArcThemeManager.MotionLevel;

    internal static string StatusAttribute(DictationStatus status) => status switch
    {
        DictationStatus.Starting => "starting",
        DictationStatus.Listening => "listening",
        DictationStatus.Processing => "processing",
        DictationStatus.Denied => "denied",
        DictationStatus.Error => "error",
        _ => "idle",
    };
}
