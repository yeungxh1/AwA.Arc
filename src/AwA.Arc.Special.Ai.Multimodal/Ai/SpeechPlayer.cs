using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Platform;
using AwAUI.Svg;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// Read-aloud speech player for an AI reply, ported 1:1 from official <c>TKCode.Arc.SpeechPlayer</c> onto retained
/// <see cref="DrawingSurface"/>s driven by a single <see cref="UIClock"/> loop with zero per-frame DOM rebuilds:
/// <list type="bullet">
/// <item>Multi-paragraph synchronized word-by-word transcript (<see cref="SpeechPlayerParagraph"/>,
/// <see cref="SpeechPlayerText"/>) with cached word <see cref="AwAUI.Text.TextLayout"/>s, 150 ms / rate same-line
/// gliding <c>AccentSubtle</c> highlight pill, dimmed upcoming words (58% opacity), hover feedback, and
/// click-any-word-to-seek.</item>
/// <item>32 px dock (36 px on touch) swapping between the Action Row (<c>Read aloud</c>, <c>Copy</c>,
/// <c>Good response</c>, <c>Bad response</c> or custom <see cref="Actions"/>) and the Compact Player
/// (<c>Play/Pause/Replay/Retry/Spinner</c>, skip ±5s, interactive waveform or minimal track scrubber with live
/// hover timestamp preview and elapsed/total/remaining readout, <c>0.75×/1×/1.25×/1.5×/2×</c> speed cycle,
/// popover voice picker with descriptions &amp; simulated note, and <c>Stop reading</c>).</item>
/// <item>Cancellable <see cref="Synthesize"/> requests with per-voice audio cache, <see cref="ISpeechAudio"/>
/// clock integration, and <see cref="SpeechSimulation"/> timed playback with alternating-voice auto-play loop.</item>
/// <item>Full keyboard support on scrubber (<c>ArrowLeft/Right/Up/Down</c> ±2 s, <c>PageUp/PageDown</c> ±10 s,
/// <c>Home/End</c>, <c>Space/K</c>), Light/Dark OKLCH palette, responsive narrow layout (&lt;440 px), and
/// <see cref="ArcMotionLevel.Full"/>/<see cref="ArcMotionLevel.Reduced"/>/<see cref="ArcMotionLevel.Off"/> compliance.</item>
/// </list>
/// </summary>
public sealed partial class SpeechPlayer : Component
{
    /// <summary>The most 1× time one frame of the simulated clock can add (a stalled frame loses time instead of jumping).</summary>
    internal const double MaxStep = 0.1;

    /// <summary>Silence after the last word of simulated speech, so the bar does not end on the word's last frame.</summary>
    internal const double Tail = 0.25;

    /// <summary>The pause between two passes of a self-playing simulation.</summary>
    internal static readonly TimeSpan SimulationLoopPause = TimeSpan.FromMilliseconds(1600);

    /// <summary>All 5 playback speed presets: 0.75×, 1×, 1.25×, 1.5×, 2×.</summary>
    public static IReadOnlyList<SpeechSpeed> AllSpeedPresets { get; } =
    [
        SpeechSpeed.ThreeQuarter,
        SpeechSpeed.Normal,
        SpeechSpeed.OneAndQuarter,
        SpeechSpeed.OneAndHalf,
        SpeechSpeed.Twice,
    ];

    /// <summary>Official 3-step TKCode.Arc speed presets: 1×, 1.5×, 2×.</summary>
    public static IReadOnlyList<SpeechSpeed> OfficialSpeedPresets { get; } =
    [
        SpeechSpeed.Normal,
        SpeechSpeed.OneAndHalf,
        SpeechSpeed.Twice,
    ];

    private const string DefaultAuthor = "Arc Assistant";
    private const string DefaultReplyText =
        "Streaming audio synthesis pairs word-level alignment timings with a lightweight waveform scrubber so readers can jump directly to any phrase.";

    private static readonly TimeSpan s_frameInterval = TimeSpan.FromMilliseconds(16);

    private sealed class Prepared(SpeechAudio source, IReadOnlyList<SpeechWordTiming> timings, double duration)
    {
        public SpeechAudio Source { get; } = source;
        public IReadOnlyList<SpeechWordTiming> Timings { get; } = timings;
        public double Duration { get; } = duration;
        public ISpeechAudio? Audio => Source.Audio;
    }

    private enum PendingFocus
    {
        None,
        Play,
        ReadAloud,
    }

    // Retained DrawingSurface engines (0 per-frame DOM rebuilds)
    private readonly SpeechPlayerTranscriptEngine _transcript = new();
    private readonly SpeechPlayerScrubberEngine _scrubber = new();
    private readonly SpeechPlayerPlayButtonEngine _playBtn = new();

    // Element refs
    private readonly Ref<Element> _rootRef = new();
    private readonly Ref<Element> _transcriptSurfaceRef = new();
    private readonly Ref<Element> _scrubberSurfaceRef = new();
    private readonly Ref<Element> _playSurfaceRef = new();
    private readonly Ref<Element> _playBtnRef = new();
    private readonly Ref<Element> _readAloudBtnRef = new();
    private readonly Ref<Element> _voiceBtnRef = new();
    private readonly Ref<Element> _selectedVoiceRef = new();
    private readonly Ref<Element> _voiceMenuRef = new();

    // Per-voice prepared cache & active synthesis request
    private readonly Dictionary<string, Prepared> _cache = new(StringComparer.Ordinal);
    private Prepared? _prepared;
    private CancellationTokenSource? _request;
    private SpeechVoice? _defaultVoice;

    // Backing props with explicit-set tracking for 100% backward compat + official Simulation semantics
    private string? _text;
    private bool _textExplicit;
    private string? _authorName;
    private bool _authorNameExplicit;
    private double _durationSeconds = 9.0;
    private bool _durationSecondsExplicit;
    private string? _selectedVoiceId;
    private SpeechSpeed _speed = SpeechSpeed.Normal;
    private SpeechSimulation? _simulation;
    private Func<SpeechRequest, Task<SpeechAudio>>? _synthesize;
    private bool _syncedProps;
    private string? _lastEffectiveText;
    private Func<SpeechRequest, Task<SpeechAudio>>? _lastSynthesize;
    private SpeechPlayerLabels? _lastLabels;

    // Live playback & interaction state (plain fields -> 0 DOM rebuilds per frame!)
    private SpeechPlayerState _state = SpeechPlayerState.Idle;
    private bool _isOpen;
    private int _currentWordIndex = -1;
    private double _time;
    private double _duration;
    private string? _error;
    private string? _announcement;
    private int? _feedback;
    private bool _copiedFeedback;
    private double _copiedRemaining;
    private bool _voiceMenuOpen;
    private bool _isNarrow;
    private bool _isTouch;
    private bool _interacted;
    private bool _autoPlayed;
    private int _resumeWord;
    private bool _playWhenReady;
    private bool _showRemaining;
    private PendingFocus _pendingFocus;

    // Deterministic UIClock-driven built-in simulation timers (0 background ThreadPool timers!)
    private bool _simPrepActive;
    private double _simPrepRemaining;
    private SpeechVoice? _simPrepVoice;
    private bool _simLoopPending;
    private double _simLoopRemaining;

    // Single unified UIClock loop
    private IDisposable? _timer;
    private DemoViewport? _viewport;
    private TimeSpan _lastClock;
    private bool _hasClock;
    private bool _inTick;
    private bool _unmounting;
    private int _buildCount;
    private int _transcriptLayoutVersion;
    private int _transcriptPaintVersion;
    private int _scrubberPaintVersion;
    private int _playPaintVersion;

    private static readonly ArcDesignTokens s_defaultTokens = ArcDesignTokens.Compute(ArcThemeState.Default);
    private static readonly SpeechPlayerTokens s_defaultSpeechTokens = SpeechPlayerTokens.Compute(s_defaultTokens);

    private ArcDesignTokens _tokens = s_defaultTokens;
    private SpeechPlayerTokens _sTokens = s_defaultSpeechTokens;

    protected override bool PropsEqual(Component other) => other is SpeechPlayer o
        && _textExplicit == o._textExplicit
        && string.Equals(_text, o._text, StringComparison.Ordinal)
        && _synthesize == o._synthesize
        && ReferenceEquals(Voices, o.Voices)
        && string.Equals(_selectedVoiceId, o._selectedVoiceId, StringComparison.Ordinal)
        && _speed == o._speed
        && ReferenceEquals(SpeedPresets, o.SpeedPresets)
        && _authorNameExplicit == o._authorNameExplicit
        && string.Equals(_authorName, o._authorName, StringComparison.Ordinal)
        && ReferenceEquals(AuthorMark, o.AuthorMark)
        && AuthorMarkColor == o.AuthorMarkColor
        && ReferenceEquals(Actions, o.Actions)
        && ShowsDefaultActions == o.ShowsDefaultActions
        && ShowsSkipControls == o.ShowsSkipControls
        && EqualityComparer<double>.Default.Equals(SkipStepSeconds, o.SkipStepSeconds)
        && _durationSecondsExplicit == o._durationSecondsExplicit
        && EqualityComparer<double>.Default.Equals(_durationSeconds, o._durationSeconds)
        && AutoPlay == o.AutoPlay
        && ReferenceEquals(_simulation, o._simulation)
        && IsSimulated == o.IsSimulated
        && Variant == o.Variant
        && ScrubberStyle == o.ScrubberStyle
        && _showRemaining == o._showRemaining
        && ReferenceEquals(_labelsOverride, o._labelsOverride)
        && IsPaused == o.IsPaused
        && MotionLevelOverride == o.MotionLevelOverride
        && EqualityComparer<double?>.Default.Equals(ContainerWidthOverride, o.ContainerWidthOverride)
        && OnStateChanged == o.OnStateChanged
        && OnVoiceChanged == o.OnVoiceChanged
        && OnSpeedChanged == o.OnSpeedChanged
        && OnWordChanged == o.OnWordChanged
        && OnCopy == o.OnCopy
        && OnReady == o.OnReady
        && string.Equals(Class, o.Class, StringComparison.Ordinal)
        && EqualityComparer<AttributeDictionary?>.Default.Equals(Rest, o.Rest);

    protected override void AdoptProps(Component other)
    {
        var o = (SpeechPlayer)other;
        if (o._textExplicit) Text = o._text;
        else if (_textExplicit) { _textExplicit = false; _text = null; if (IsMounted) { SyncDocumentFromProps(force: false); Invalidate(); } }
        Synthesize = o._synthesize;
        Voices = o.Voices;
        SelectedVoiceId = o._selectedVoiceId;
        Speed = o._speed;
        SpeedPresets = o.SpeedPresets;
        if (o._authorNameExplicit) AuthorName = o._authorName;
        else if (_authorNameExplicit) { _authorNameExplicit = false; _authorName = null; }
        AuthorMark = o.AuthorMark;
        AuthorMarkColor = o.AuthorMarkColor;
        Actions = o.Actions;
        ShowsDefaultActions = o.ShowsDefaultActions;
        ShowsSkipControls = o.ShowsSkipControls;
        SkipStepSeconds = o.SkipStepSeconds;
        if (o._durationSecondsExplicit) DurationSeconds = o._durationSeconds;
        AutoPlay = o.AutoPlay;
        Simulation = o._simulation;
        IsSimulated = o.IsSimulated;
        Variant = o.Variant;
        ScrubberStyle = o.ScrubberStyle;
        ShowRemainingTime = o._showRemaining;
        _labelsOverride = o._labelsOverride;
        IsPaused = o.IsPaused;
        MotionLevelOverride = o.MotionLevelOverride;
        ContainerWidthOverride = o.ContainerWidthOverride;
        OnStateChanged = o.OnStateChanged;
        OnVoiceChanged = o.OnVoiceChanged;
        OnSpeedChanged = o.OnSpeedChanged;
        OnWordChanged = o.OnWordChanged;
        OnCopy = o.OnCopy;
        OnReady = o.OnReady;
        Class = o.Class;
        Rest = o.Rest;
    }
    private ArcMotionLevel _effectiveMotionLevel = ArcMotionLevel.Full;

    // Cached DrawingSurface delegates (0 delegate allocations per Build)
    private Func<DrawingSurfaceMeasureContext, Size>? _transcriptMeasureDelegate;
    private Action<DrawingSurfacePaintContext>? _transcriptPaintDelegate;
    private Func<DrawingSurfaceMeasureContext, Size>? _scrubberMeasureDelegate;
    private Action<DrawingSurfacePaintContext>? _scrubberPaintDelegate;
    private Func<DrawingSurfaceMeasureContext, Size>? _playMeasureDelegate;
    private Action<DrawingSurfacePaintContext>? _playPaintDelegate;
    private Action? _tickDelegate;

    private SpeechPlayerText _document = SpeechPlayerText.Empty;

    // ---- Public API (100% backward compatible + official TKCode.Arc extensions) ----

    /// <summary>The reply to read. Blank lines start new paragraphs; each whitespace-separated word is one highlight step. Null reads <see cref="Simulation"/> if set.</summary>
    public string? Text
    {
        get => _textExplicit ? _text : (_simulation is not null ? null : DefaultReplyText);
        set
        {
            _textExplicit = true;
            if (!string.Equals(_text, value, StringComparison.Ordinal))
            {
                _text = value;
                if (IsMounted)
                {
                    SyncDocumentFromProps(force: false);
                    Invalidate();
                }
            }
        }
    }

    /// <summary>
    /// Fetches speech from your text-to-speech service. Return playback, word timings, and/or length;
    /// missing timings are estimated and fitted. Throw to display the failure state. Null uses built-in timed simulation.
    /// </summary>
    public Func<SpeechRequest, Task<SpeechAudio>>? Synthesize
    {
        get => _synthesize;
        set
        {
            if (!ReferenceEquals(_synthesize, value))
            {
                _synthesize = value;
                if (IsMounted)
                {
                    _lastSynthesize = value;
                    ResetForNewText();
                    Invalidate();
                }
            }
        }
    }

    /// <summary>Voices offered in the voice picker. Null or empty uses <see cref="Simulation"/>'s voices (or default voices in standalone mode).</summary>
    public IReadOnlyList<SpeechVoice>? Voices { get; set; }

    /// <summary>The selected voice ID. Null or unknown picks the first available voice. Changing while open switches voices and resumes from the current word.</summary>
    public string? SelectedVoiceId
    {
        get => _selectedVoiceId;
        set => ApplySelectedVoiceId(value);
    }

    /// <summary>Playback rate preset (<c>0.75×</c>, <c>1×</c>, <c>1.25×</c>, <c>1.5×</c>, <c>2×</c>).</summary>
    public SpeechSpeed Speed
    {
        get => _speed;
        set => ApplySpeed(value);
    }

    private void ApplySelectedVoiceId(string? value)
    {
        if (!string.Equals(_selectedVoiceId, value, StringComparison.Ordinal))
        {
            string? oldId = _selectedVoiceId;
            _selectedVoiceId = value;
            if (_syncedProps)
            {
                OnSelectedVoiceChanged(oldId);
            }
        }
    }

    private void ApplySpeed(SpeechSpeed value)
    {
        if (_speed != value)
        {
            _speed = value;
            if (_syncedProps)
            {
                OnSpeedPropertyChanged();
            }
        }
    }

    /// <summary>Speed presets cycled by the speed button (defaults to <see cref="AllSpeedPresets"/>: 0.75×, 1×, 1.25×, 1.5×, 2×).</summary>
    public IReadOnlyList<SpeechSpeed>? SpeedPresets { get; set; }

    /// <summary>Who wrote the reply, shown above it with a 16 px mark. Set null to hide the author line.</summary>
    public string? AuthorName
    {
        get => _authorNameExplicit ? _authorName : (_textExplicit || _simulation is not null ? null : DefaultAuthor);
        set
        {
            _authorNameExplicit = true;
            _authorName = value;
        }
    }

    /// <summary>Optional author mark SVG glyph (24×24 stroked, drawn at 16 px). Defaults to <see cref="ArcIcons.Sparkles"/>; set null to hide.</summary>
    public SvgDocument? AuthorMark { get; set; } = ArcIcons.Sparkles;

    /// <summary>Optional custom color for <see cref="AuthorMark"/>; defaults to theme <c>Accent</c>.</summary>
    public Color? AuthorMarkColor { get; set; }

    /// <summary>Optional custom action buttons after Read aloud in the action row, replacing default Copy/Good/Bad buttons.</summary>
    public Node? Actions { get; set; }

    /// <summary>Shows default Copy, Good response, and Bad response buttons when <see cref="Actions"/> is null (default true).</summary>
    public bool ShowsDefaultActions { get; set; } = true;

    /// <summary>Shows skip backward/forward (±<see cref="SkipStepSeconds"/> s) buttons in the player dock when wide enough (default true).</summary>
    public bool ShowsSkipControls { get; set; } = true;

    /// <summary>Skip step in seconds for the skip back/forward buttons (default 5 s).</summary>
    public double SkipStepSeconds { get; set; } = 5.0;

    /// <summary>Explicit simulated duration override in seconds (backward-compatible property). When explicitly set, estimated timings are fitted to this duration.</summary>
    public double DurationSeconds
    {
        get => _durationSeconds;
        set
        {
            _durationSeconds = Math.Max(0.5, value);
            _durationSecondsExplicit = true;
        }
    }

    /// <summary>Starts reading automatically on mount. Null: on while a <see cref="Simulation"/> plays, off when <see cref="Text"/> is set.</summary>
    public bool? AutoPlay { get; set; }

    /// <summary>Self-playing demo simulation shown while <see cref="Text"/> is not explicitly set (or explicitly null).</summary>
    public SpeechSimulation? Simulation
    {
        get => _simulation;
        set
        {
            if (!ReferenceEquals(_simulation, value))
            {
                _simulation = value;
                if (IsMounted && (!_textExplicit || _text is null))
                {
                    SyncDocumentFromProps(force: false);
                    Invalidate();
                }
            }
        }
    }

    /// <summary>Notes in the voice menu and announcements that no audio plays. Null: true when <see cref="Synthesize"/> is null.</summary>
    public bool? IsSimulated { get; set; }

    /// <summary>Card (bordered surface with padding) or Plain (borderless, zero padding, for chat columns).</summary>
    public SpeechPlayerVariant Variant { get; set; } = SpeechPlayerVariant.Card;

    /// <summary>Visual style of the timeline scrubber: <see cref="SpeechScrubberStyle.Waveform"/> or minimal <see cref="SpeechScrubberStyle.Track"/>.</summary>
    public SpeechScrubberStyle ScrubberStyle { get; set; } = SpeechScrubberStyle.Waveform;

    /// <summary>When true, displays remaining time (<c>-0:18</c>) instead of total duration (<c>0:22</c>); clicking the right time readout toggles it.</summary>
    public bool ShowRemainingTime
    {
        get => _showRemaining;
        set
        {
            if (_showRemaining != value)
            {
                _showRemaining = value;
                _scrubber.SetState(_state, ScrubberStyle, _isNarrow, _showRemaining, CurrentPreparingText(), CurrentErrorText());
                InvalidateScrubberPaint();
            }
        }
    }

    /// <summary>Every word the player shows or announces; resolves from the active localization catalogs when null.</summary>
    private SpeechPlayerLabels? _labelsOverride;
    [System.Diagnostics.CodeAnalysis.AllowNull]
    public SpeechPlayerLabels Labels
    {
        get => _labelsOverride ?? SpeechPlayerLabels.FromLocalization(ArcLocalization.ResolveManager(this));
        set { _labelsOverride = value; }
    }

    /// <summary>Freezes all playback timers and animations cleanly with zero active timers.</summary>
    public bool IsPaused { get; set; }

    /// <summary>Optional per-instance motion level override (defaults to active <see cref="ArcThemeManager.MotionLevel"/>).</summary>
    public ArcMotionLevel? MotionLevelOverride { get; set; }

    /// <summary>Optional container width override (px) for deterministic responsive narrow-breakpoint testing.</summary>
    public double? ContainerWidthOverride { get; set; }

    // Backward-compatible callbacks & rich events

    /// <summary>Invoked whenever <see cref="State"/> transitions.</summary>
    public Action<SpeechPlayerState>? OnStateChanged { get; set; }

    /// <summary>Invoked whenever the selected voice changes.</summary>
    public Action<SpeechVoice>? OnVoiceChanged { get; set; }

    /// <summary>Invoked whenever the playback speed changes.</summary>
    public Action<SpeechSpeed>? OnSpeedChanged { get; set; }

    /// <summary>Invoked whenever the active spoken word changes.</summary>
    public Action<SpeechWordEventArgs>? OnWordChanged { get; set; }

    /// <summary>Invoked when the user clicks Copy with the spoken reply text.</summary>
    public Action<string>? OnCopy { get; set; }

    /// <summary>Invoked on mount with this component instance.</summary>
    public Action<SpeechPlayer>? OnReady { get; set; }

    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    /// <summary>Playback started or resumed.</summary>
    public event EventHandler<SpeechPlaybackEventArgs>? Played;

    /// <summary>Playback paused.</summary>
    public event EventHandler<SpeechPlaybackEventArgs>? Paused;

    /// <summary>The last word finished.</summary>
    public event EventHandler<SpeechPlaybackEventArgs>? Ended;

    /// <summary>A scrub, skip, arrow key, or word click moved playback (raised once when a drag ends).</summary>
    public event EventHandler<SpeechPlaybackEventArgs>? Seeked;

    /// <summary>The spoken word changed.</summary>
    public event EventHandler<SpeechWordEventArgs>? WordChanged;

    /// <summary>A voice was selected.</summary>
    public event EventHandler<SpeechVoiceChangedEventArgs>? VoiceChanged;

    /// <summary>The playback speed changed.</summary>
    public event EventHandler<SpeechSpeedChangedEventArgs>? SpeedChanged;

    /// <summary>Stop reading was pressed and the action row returned.</summary>
    public event EventHandler? Closed;

    // ---- Read-only state properties (1:1 with TKCode.Arc) ----

    /// <summary>Current playback state.</summary>
    public SpeechPlayerState State => _state;

    /// <summary>Whether the compact player is shown in place of the action row.</summary>
    public bool IsOpen => _isOpen;

    /// <summary>The index of the word being spoken (−1 before the first).</summary>
    public int CurrentWordIndex => _currentWordIndex;

    /// <summary>The last sentence announced through the polite status region.</summary>
    public string? Announcement => _announcement;

    /// <summary>The playback position on the 1× timeline.</summary>
    public TimeSpan Position => TimeSpan.FromSeconds(_time);

    /// <summary>The length of the speech on the 1× timeline (zero until prepared).</summary>
    public TimeSpan Duration => TimeSpan.FromSeconds(_duration);

    /// <summary>The voice that reads: the selected one, or the first available (or default voice when none).</summary>
    public SpeechVoice EffectiveVoice
    {
        get
        {
            var voices = EffectiveVoices;
            string? id = _selectedVoiceId;
            if (!string.IsNullOrEmpty(id))
            {
                for (int i = 0; i < voices.Count; i++)
                {
                    if (string.Equals(voices[i].Id, id, StringComparison.Ordinal))
                    {
                        return voices[i];
                    }
                }
            }
            return voices.Count > 0 ? voices[0] : GetDefaultVoice();
        }
    }

    // ---- Internal inspection surface for 1:1 Fidelity Tests ----

    private bool FlightExample => PlaysSimulation && _simulation!.FlightExample;
    private float ButtonSize => _isTouch ? SpeechPlayerTokens.IconButtonTouchSize
        : FlightExample ? 32f : SpeechPlayerTokens.IconButtonSize;

    internal bool PlaysSimulation => (!_textExplicit || _text is null) && _simulation is not null;
    internal string EffectiveText => _textExplicit
        ? (_text ?? _simulation?.Text ?? string.Empty)
        : (_simulation is not null ? (_simulation.Text ?? string.Empty) : DefaultReplyText);

    internal IReadOnlyList<SpeechVoice> EffectiveVoices => Voices is { Count: > 0 } voices
        ? voices
        : PlaysSimulation && _simulation!.Voices is { Count: > 0 } simVoices
            ? simVoices
            : (!_textExplicit && _simulation is null ? SpeechSimulation.DefaultVoices : []);

    internal bool EffectiveSimulated => IsSimulated ?? _synthesize is null;
    internal bool EffectiveAutoPlay => AutoPlay ?? PlaysSimulation;
    internal string? EffectiveAuthor => _authorNameExplicit
        ? _authorName
        : (PlaysSimulation ? _simulation!.AuthorName : (_textExplicit ? null : DefaultAuthor));

    internal SpeechPlayerText Document => _document;
    internal IReadOnlyList<SpeechPlayerParagraph> ParagraphViews => _transcript.Paragraphs;
    internal SpeechPlayerTranscriptEngine TranscriptEngine => _transcript;
    internal SpeechPlayerScrubberEngine ScrubberEngine => _scrubber;
    internal SpeechPlayerPlayButtonEngine PlayButtonEngine => _playBtn;
    internal IReadOnlyList<SpeechWordTiming>? Timings => _prepared?.Timings;
    internal IReadOnlyCollection<string> CachedVoices => _cache.Keys;
    internal double ReadingAmount => _transcript.Reading;
    internal bool IsSimulationLoopPending => _simLoopPending;
    internal bool IsNarrow => _isNarrow;
    internal bool IsTouch => _isTouch;
    internal int? Feedback => _feedback;
    internal bool VoiceMenuOpen => _voiceMenuOpen;
    internal int BuildCount => _buildCount;
    internal bool HasActiveTimer => _timer is not null;

    /// <summary>The wait of the built-in simulation (tests may shorten it to Zero).</summary>
    internal TimeSpan SimulationDelay { get; set; } = TimeSpan.FromMilliseconds(640);

    /// <summary>Tests drive the playback clock manually with <see cref="Step"/> (disables automatic playback ticks).</summary>
    internal bool ManualClock { get; set; }

    internal static double RateOf(SpeechSpeed speed) => speed switch
    {
        SpeechSpeed.ThreeQuarter => 0.75,
        SpeechSpeed.OneAndQuarter => 1.25,
        SpeechSpeed.OneAndHalf => 1.5,
        SpeechSpeed.Twice => 2.0,
        _ => 1.0,
    };

    // ---- Public Playback Commands ----

    /// <summary>Opens the player in place of the action row and starts reading (what Read aloud does).</summary>
    public void Open()
    {
        EnsureSynced();
        if (_document.Words.Count == 0)
        {
            return;
        }
        if (_isOpen)
        {
            if (_state is SpeechPlayerState.Paused or SpeechPlayerState.Finished or SpeechPlayerState.Failed)
            {
                Play();
            }
            return;
        }
        _isOpen = true;
        _time = 0.0;
        _currentWordIndex = -1;
        Prepare(EffectiveVoice, 0, play: true);
        if (IsMounted)
        {
            Invalidate();
        }
    }

    /// <summary>Plays or resumes. From the action row it opens the player; after the end it starts over; after a failure it retries.</summary>
    public void Play()
    {
        EnsureSynced();
        switch (_state)
        {
            case SpeechPlayerState.Idle:
                Open();
                return;
            case SpeechPlayerState.Preparing:
                _playWhenReady = true;
                return;
            case SpeechPlayerState.Failed:
                Retry();
                return;
            case SpeechPlayerState.Playing:
                return;
            case SpeechPlayerState.Finished:
                _prepared?.Audio?.Seek(TimeSpan.Zero);
                SetTime(0.0, raiseWord: true, animate: false);
                break;
        }
        if (_prepared is null)
        {
            Prepare(EffectiveVoice, 0, play: true);
            return;
        }
        StartPlaying();
    }

    /// <summary>Pauses at the word being spoken.</summary>
    public void Pause()
    {
        if (_state == SpeechPlayerState.Preparing)
        {
            _playWhenReady = false;
            return;
        }
        if (_state != SpeechPlayerState.Playing)
        {
            return;
        }
        if (_prepared?.Audio is { } audio)
        {
            audio.Pause();
            SetTime(audio.Position.TotalSeconds, raiseWord: true, animate: false);
        }
        SetState(SpeechPlayerState.Paused);
        SyncEngines(animateWords: false);
        Announce(EffectiveLabels.PausedAt(SpeechPlayerText.Clock(_time)));
        Paused?.Invoke(this, MakeArgs());
        UpdateLoop();
        if (IsMounted)
        {
            Invalidate();
        }
    }

    /// <summary>Plays when paused/idle/finished/failed, pauses when playing (Play button, Space and K on the scrubber).</summary>
    public void TogglePlayback()
    {
        if (_state == SpeechPlayerState.Playing)
        {
            Pause();
        }
        else
        {
            Play();
        }
    }

    /// <summary>Moves playback to <paramref name="position"/> on the 1× timeline (raises <see cref="Seeked"/>).</summary>
    public void Seek(TimeSpan position) => SeekCore(position.TotalSeconds, dragging: false);

    /// <summary>Moves playback relative to the current position by <paramref name="deltaSeconds"/> (raises <see cref="Seeked"/>).</summary>
    public void SeekBy(double deltaSeconds) => SeekCore(_time + deltaSeconds, dragging: false);

    /// <summary>Moves playback to the start of a word (what clicking a word does).</summary>
    public void SeekToWord(int wordIndex)
    {
        if (_prepared is null)
        {
            if (_state == SpeechPlayerState.Preparing)
            {
                _resumeWord = Math.Clamp(wordIndex, 0, Math.Max(0, _document.Words.Count - 1));
            }
            return;
        }
        var timings = _prepared.Timings;
        if (timings.Count == 0)
        {
            return;
        }
        int index = Math.Clamp(wordIndex, 0, timings.Count - 1);
        SeekCore(timings[index].Start.TotalSeconds, dragging: false);
    }

    /// <summary>Stops reading and brings the action row back (Stop reading). Fetched speech stays cached.</summary>
    public void Close()
    {
        if (!_isOpen)
        {
            return;
        }
        CancelRequest();
        StopSimulationLoop();
        _prepared?.Audio?.Pause();
        _playWhenReady = false;
        _voiceMenuOpen = false;
        _isOpen = false;
        _error = null;
        _time = 0.0;
        _currentWordIndex = -1;
        SetState(SpeechPlayerState.Idle);
        SyncEngines(animateWords: false);
        Announce(EffectiveLabels.Stopped);
        Closed?.Invoke(this, EventArgs.Empty);
        UpdateLoop();
        if (IsMounted)
        {
            Invalidate();
        }
    }

    /// <summary>Retries speech synthesis after a failure.</summary>
    public void Retry()
    {
        if (_state != SpeechPlayerState.Failed)
        {
            return;
        }
        Prepare(EffectiveVoice, _resumeWord, play: true);
    }

    /// <summary>Cycles to the next speed preset in <see cref="SpeedPresets"/>.</summary>
    public void CycleSpeed()
    {
        var presets = SpeedPresets is { Count: > 0 } p ? p : AllSpeedPresets;
        int idx = -1;
        for (int i = 0; i < presets.Count; i++)
        {
            if (presets[i] == _speed)
            {
                idx = i;
                break;
            }
        }
        SpeechSpeed next = presets[(idx + 1) % presets.Count];
        ApplySpeed(next);
    }

    /// <summary>Runs one deterministic simulation/playback frame of <paramref name="seconds"/> (for tests &amp; manual clock).</summary>
    internal void Step(double seconds)
    {
        Advance(seconds, fromManualStep: true);
    }

    // ---- Component Lifecycle ----

    protected override void OnMount()
    {
        _unmounting = false;
        EnsureSynced();
        OnReady?.Invoke(this);
        TryAutoPlay();
        UpdateLoop();
    }

    protected override void OnUnmount()
    {
        _unmounting = true;
        StopLoop();
        CancelRequest();
        StopSimulationLoop();
        if (_state == SpeechPlayerState.Playing)
        {
            _prepared?.Audio?.Pause();
            _state = SpeechPlayerState.Paused;
        }
        DisposeCachedAudio();
    }

    // ---- Build (0 calls during playback frames!) ----

    protected override Node Build()
    {
        _buildCount++;
        _ = _labelsOverride is null ? SpeechPlayerLabels.ResolveCached(ArcLocalization.ResolveManager(this)) : null;
        _tokens = ArcThemeManager.Tokens;
        _sTokens = SpeechPlayerTokens.Compute(_tokens);
        _effectiveMotionLevel = ResolveMotionLevel();

        EnsureSynced();
        SyncBreakpoints();

        var labels = EffectiveLabels;
        if (!ReferenceEquals(_lastLabels, labels))
        {
            _lastLabels = labels;
            _defaultVoice = null;
        }

        if (!_unmounting)
        {
            TryAutoPlay();
            SyncEngines(animateWords: false);
            UpdateLoop();
        }

        UseEffect(() =>
        {
            ApplyPendingFocus();
            return null;
        }, _isOpen, _pendingFocus);

        UseEffect(() =>
        {
            if (!_voiceMenuOpen || Root is not { } root) return null;
            PlaceVoiceMenu(root);
            root.LayoutCompleted += PlaceVoiceMenu;
            _selectedVoiceRef.Current?.Focus();
            return () => root.LayoutCompleted -= PlaceVoiceMenu;
        }, _voiceMenuOpen);

        _transcriptMeasureDelegate ??= MeasureTranscriptSurface;
        _transcriptPaintDelegate ??= PaintTranscriptSurface;
        _scrubberMeasureDelegate ??= MeasureScrubberSurface;
        _scrubberPaintDelegate ??= PaintScrubberSurface;
        _playMeasureDelegate ??= MeasurePlaySurface;
        _playPaintDelegate ??= PaintPlaySurface;

        var children = new NodeList();

        // 1. Author header (hidden when EffectiveAuthor is null/empty)
        string? author = EffectiveAuthor;
        if (!string.IsNullOrEmpty(author))
        {
            var authorChildren = new NodeList();
            if (AuthorMark is { } mark)
            {
                var markSvg = ArcSpecialAiParts.Glyph(mark, "size-[16px] shrink-0 pointer-events-none");
                if (AuthorMarkColor is { } color)
                {
                    markSvg.Style = FormattableString.Invariant($"color: {ArcSpecialAiParts.CssColor(color)};");
                }
                else
                {
                    markSvg.Class = ArcSpecialAiParts.Cn(markSvg.Class.Text, "text-accent");
                }
                authorChildren.Add(markSvg);
            }
            authorChildren.Add(new UIText(author)
            {
                Style = FormattableString.Invariant($"font-size: {SpeechPlayerTokens.AuthorFontSize:0}px;"),
                Class = "font-medium text-secondary truncate",
            });

            var authorRow = new Div
            {
                Style = FormattableString.Invariant($"height: {SpeechPlayerTokens.AuthorHeight:0}px; margin-bottom: {SpeechPlayerTokens.AuthorMarginBottom:0}px;"),
                Class = "flex items-center gap-1.5",
                Children = authorChildren,
            };
            authorRow.Attributes["data-slot"] = "arc-speech-player-author";
            children.Add(authorRow);
        }

        // 2. Synchronized Word-by-Word Transcript on retained DrawingSurface
        bool wordsClickable = _isOpen && _prepared is not null && _state != SpeechPlayerState.Failed;
        var transcriptSurface = new DrawingSurface(_transcriptPaintDelegate)
        {
            Ref = _transcriptSurfaceRef,
            Measure = _transcriptMeasureDelegate,
            ClipToBounds = false,
            PaintVersion = _transcriptPaintVersion,
            LayoutVersion = _transcriptLayoutVersion,
            Role = Role.Region,
            AriaLabel = "Transcript",
            Class = ArcSpecialAiParts.Cn(
                "block w-full select-none",
                wordsClickable ? "cursor-pointer" : "cursor-default"),
            OnPointerMove = OnTranscriptPointerMove,
            OnPointerLeave = _ =>
            {
                if (_transcript.UpdateHover(null))
                {
                    InvalidateTranscriptPaint();
                }
            },
            OnPointerDown = OnTranscriptPointerDown,
        };
        transcriptSurface.Attributes["data-slot"] = "arc-speech-player-transcript";
        transcriptSurface.Attributes["data-clickable"] = wordsClickable ? "true" : "false";
        children.Add(transcriptSurface);

        // 3. 32px Dock (36px on touch): Action Row <-> Compact Player
        float dockH = _isTouch ? SpeechPlayerTokens.DockTouchHeight : SpeechPlayerTokens.DockHeight;
        var dockContent = _isOpen ? BuildPlayerControls(labels) : BuildActionRow(labels);
        var dock = new Div
        {
            Style = FlightExample ? FormattableString.Invariant($"min-height:{dockH:0}px; margin:12px -8px 0;")
                : FormattableString.Invariant($"min-height: {dockH:0}px; margin-left: {(Variant == SpeechPlayerVariant.Plain ? 0 : SpeechPlayerTokens.DockMarginLeft):0}px; margin-top: {SpeechPlayerTokens.DockMarginTop:0}px;"),
            Class = FlightExample ? "relative flex self-stretch items-center" : "relative flex w-full items-center",
            Children = [dockContent],
        };
        dock.Attributes["data-slot"] = "arc-speech-player-dock";
        children.Add(dock);

        // 4. Polite live status announcer
        var announcer = new Div
        {
            Role = Role.Status,
            Class = "sr-only",
            Children = string.IsNullOrEmpty(_announcement) ? [] : [new UIText(_announcement)],
        };
        announcer.Attributes["aria-live"] = "polite";
        announcer.Attributes["data-slot"] = "arc-speech-player-announcer";
        children.Add(announcer);

        bool plain = Variant == SpeechPlayerVariant.Plain;
        var root = new Div
        {
            Ref = _rootRef,
            Style = plain
                ? FormattableString.Invariant($"max-width: {SpeechPlayerTokens.MaxCardWidth:0}px;")
                : FormattableString.Invariant(
                    $"max-width: {SpeechPlayerTokens.MaxCardWidth:0}px; border-radius: {SpeechPlayerTokens.CardCornerRadius:0}px; padding: {SpeechPlayerTokens.CardPadTop:0}px {SpeechPlayerTokens.CardPadRight:0}px {SpeechPlayerTokens.CardPadBottom:0}px {SpeechPlayerTokens.CardPadLeft:0}px;"),
            OnPointerDownCapture = OnAnyPointerDownCapture,
            OnKeyDownCapture = _ =>
            {
                _interacted = true;
                StopSimulationLoop();
            },
            Children = children,
        };

        root.Attributes["data-state"] = StateAttribute(_state);
        root.Attributes["data-open"] = _isOpen ? "true" : "false";
        root.Attributes["data-variant"] = plain ? "plain" : "card";
        root.Attributes["data-narrow"] = _isNarrow ? "true" : "false";
        root.Attributes["data-touch"] = _isTouch ? "true" : "false";
        root.Attributes["data-scrubber"] = ScrubberStyle == SpeechScrubberStyle.Track ? "track" : "waveform";

        string baseClass = plain
            ? "relative flex w-full flex-col bg-transparent text-foreground"
            : "relative flex w-full flex-col border border-border bg-surface text-foreground shadow-resting";

        return ArcSpecialAiParts.Style(root, "arc-speech-player", baseClass, Class, Rest);
    }

    private Node BuildActionRow(SpeechPlayerLabels labels)
    {
        float btnSize = ButtonSize;
        bool hasWords = _document.Words.Count > 0;

        var readAloud = new UIButton
        {
            Key = "action-read-aloud",
            Ref = _readAloudBtnRef,
            Disabled = !hasWords,
            AriaLabel = labels.ReadAloud,
            Style = FormattableString.Invariant($"height: {btnSize:0}px; font-size: {SpeechPlayerTokens.DockFontSize:0}px;"),
            Class = "inline-flex items-center gap-1.5 rounded-control border-0 bg-transparent px-2 font-medium text-secondary hover:bg-surface-muted hover:text-foreground disabled:opacity-40 disabled:cursor-default transition-colors cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
            OnClick = _ =>
            {
                _interacted = true;
                StopSimulationLoop();
                Open();
                QueueFocus(PendingFocus.Play);
            },
            Children =
            [
                ArcSpecialAiParts.Glyph(ArcIcons.Volume2, "size-[16px] shrink-0 pointer-events-none"),
                new UIText(labels.ReadAloud),
            ],
        };
        readAloud.Attributes["type"] = "button";
        readAloud.Attributes["data-slot"] = "arc-speech-player-play";
        readAloud.Attributes["data-action"] = "read-aloud";
        readAloud.Attributes["aria-description"] = _document.Spoken;

        var rowChildren = new NodeList { readAloud };

        if (Actions is not null)
        {
            var customHost = new Div
            {
                Key = "action-custom",
                Class = "inline-flex items-center gap-1",
                Children = [Actions],
            };
            customHost.Attributes["data-slot"] = "arc-speech-player-custom-actions";
            rowChildren.Add(customHost);
        }
        else if (ShowsDefaultActions)
        {
            string iconBtnClass = "inline-flex shrink-0 items-center justify-center rounded-control border-0 bg-transparent text-secondary hover:bg-surface-muted hover:text-foreground transition-colors cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring";
            string activeBtnClass = "inline-flex shrink-0 items-center justify-center rounded-control border-0 bg-surface-muted text-foreground transition-colors cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring";
            string sizeStyle = FormattableString.Invariant($"width: {btnSize:0}px; height: {btnSize:0}px;");

            var copyBtn = new UIButton
            {
                Key = "action-copy",
                AriaLabel = labels.Copy,
                Style = sizeStyle,
                Class = _copiedFeedback ? activeBtnClass : iconBtnClass,
                OnClick = _ => TriggerCopy(),
                Children = [ArcSpecialAiParts.Glyph(_copiedFeedback ? ArcIcons.Check : ArcIcons.Copy, "size-[16px] shrink-0 pointer-events-none")],
            };
            copyBtn.Attributes["type"] = "button";
            copyBtn.Attributes["title"] = labels.Copy;
            copyBtn.Attributes["data-slot"] = "arc-speech-player-copy";

            var goodBtn = new UIButton
            {
                Key = "action-good",
                AriaLabel = labels.GoodResponse,
                Style = sizeStyle,
                Class = _feedback == 1 ? activeBtnClass : iconBtnClass,
                OnClick = _ => SetFeedback(1),
                Children = [ArcSpecialAiParts.Glyph(ArcIcons.ThumbsUp, "size-[16px] shrink-0 pointer-events-none")],
            };
            goodBtn.Attributes["type"] = "button";
            goodBtn.Attributes["title"] = labels.GoodResponse;
            goodBtn.Attributes["aria-pressed"] = _feedback == 1 ? "true" : "false";
            goodBtn.Attributes["data-slot"] = "arc-speech-player-good";

            var badBtn = new UIButton
            {
                Key = "action-bad",
                AriaLabel = labels.BadResponse,
                Style = sizeStyle,
                Class = _feedback == -1 ? activeBtnClass : iconBtnClass,
                OnClick = _ => SetFeedback(-1),
                Children = [ArcSpecialAiParts.Glyph(ArcIcons.ThumbsDown, "size-[16px] shrink-0 pointer-events-none")],
            };
            badBtn.Attributes["type"] = "button";
            badBtn.Attributes["title"] = labels.BadResponse;
            badBtn.Attributes["aria-pressed"] = _feedback == -1 ? "true" : "false";
            badBtn.Attributes["data-slot"] = "arc-speech-player-bad";

            var defaults = new Div
            {
                Key = "action-defaults",
                Class = "inline-flex items-center gap-1",
                Children = [copyBtn, goodBtn, badBtn],
            };
            defaults.Attributes["data-slot"] = "arc-speech-player-defaults";
            rowChildren.Add(defaults);
        }

        var row = new Div
        {
            Key = "dock-action-row",
            Class = "flex items-center gap-1",
            Children = rowChildren,
        };
        row.Attributes["data-slot"] = "arc-speech-player-action-row";
        return row;
    }

    private Node BuildPlayerControls(SpeechPlayerLabels labels)
    {
        float btnSize = ButtonSize;
        string sizeStyle = FormattableString.Invariant($"width: {btnSize:0}px; height: {btnSize:0}px;");

        // 1. Circular Play / Pause / Replay / Retry / Preparing button (retained DrawingSurface)
        string playName = _state switch
        {
            SpeechPlayerState.Playing => labels.Pause,
            SpeechPlayerState.Finished => labels.PlayAgain,
            SpeechPlayerState.Failed => labels.Retry,
            SpeechPlayerState.Preparing => labels.PreparingAudio,
            _ => labels.Play,
        };

        var playSurface = new DrawingSurface(_playPaintDelegate!)
        {
            Ref = _playSurfaceRef,
            Measure = _playMeasureDelegate,
            ClipToBounds = false,
            PaintVersion = _playPaintVersion,
            Role = Role.Image,
            Class = "block w-full h-full pointer-events-none",
        };
        playSurface.Attributes["aria-hidden"] = "true";

        var playBtn = new UIButton
        {
            Key = "ctrl-play",
            Ref = _playBtnRef,
            AriaLabel = playName,
            Style = FormattableString.Invariant($"width: {btnSize:0}px; height: {btnSize:0}px; margin-left: {(FlightExample ? 8 : 6)}px; margin-right: 4px;"),
            Class = "relative inline-flex shrink-0 items-center justify-center rounded-pill border-0 bg-transparent p-0 cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring focus-visible:ring-offset-2",
            OnClick = _ =>
            {
                if (_state == SpeechPlayerState.Preparing)
                {
                    return;
                }
                _interacted = true;
                StopSimulationLoop();
                TogglePlayback();
            },
            OnPointerEnter = _ => { _playBtn.Hovered = true; InvalidatePlayPaint(); },
            OnPointerLeave = _ => { _playBtn.Hovered = false; _playBtn.Pressed = false; InvalidatePlayPaint(); },
            OnPointerDown = _ => { _playBtn.Pressed = true; InvalidatePlayPaint(); },
            OnPointerUp = _ => { _playBtn.Pressed = false; InvalidatePlayPaint(); },
            Children = [playSurface],
        };
        playBtn.Attributes["type"] = "button";
        playBtn.Attributes["title"] = playName;
        playBtn.Attributes["aria-disabled"] = _state == SpeechPlayerState.Preparing ? "true" : "false";
        playBtn.Attributes["data-slot"] = "arc-speech-player-play";

        var controlsChildren = new NodeList { playBtn };

        // 2. Compact Skip Back / Skip Forward controls (hidden when narrow or preparing/failed)
        bool showSkip = ShowsSkipControls && !_isNarrow && _state is not (SpeechPlayerState.Preparing or SpeechPlayerState.Failed);
        if (showSkip)
        {
            string skipClass = "inline-flex shrink-0 items-center justify-center rounded-control border-0 bg-transparent text-secondary hover:bg-surface-muted hover:text-foreground transition-colors cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring";
            string skipStyle = "width: 24px; height: 24px;";

            var backBtn = new UIButton
            {
                Key = "ctrl-skip-back",
                AriaLabel = labels.SkipBack,
                Style = skipStyle,
                Class = skipClass,
                OnClick = _ =>
                {
                    _interacted = true;
                    StopSimulationLoop();
                    SeekBy(-Math.Abs(SkipStepSeconds));
                },
                Children = [ArcSpecialAiParts.Glyph(ArcIcons.RotateCcw, "size-[13px] shrink-0 pointer-events-none")],
            };
            backBtn.Attributes["type"] = "button";
            backBtn.Attributes["title"] = labels.SkipBack;
            backBtn.Attributes["data-slot"] = "arc-speech-player-skip-back";
            controlsChildren.Add(backBtn);

            var fwdBtn = new UIButton
            {
                Key = "ctrl-skip-forward",
                AriaLabel = labels.SkipForward,
                Style = skipStyle,
                Class = skipClass,
                OnClick = _ =>
                {
                    _interacted = true;
                    StopSimulationLoop();
                    SeekBy(Math.Abs(SkipStepSeconds));
                },
                Children = [ArcSpecialAiParts.Glyph(ArcIcons.RefreshCw, "size-[13px] shrink-0 pointer-events-none")],
            };
            fwdBtn.Attributes["type"] = "button";
            fwdBtn.Attributes["title"] = labels.SkipForward;
            fwdBtn.Attributes["data-slot"] = "arc-speech-player-skip-forward";
            controlsChildren.Add(fwdBtn);
        }

        // 3. Retained DrawingSurface for Timeline/Waveform Scrubber + Elapsed/Total + Hover Preview + Preparing Shimmer + Error
        var scrubberSurface = new DrawingSurface(_scrubberPaintDelegate!)
        {
            Ref = _scrubberSurfaceRef,
            Measure = _scrubberMeasureDelegate,
            ClipToBounds = false,
            PaintVersion = _scrubberPaintVersion,
            TabIndex = 0,
            Role = Role.Slider,
            AriaLabel = labels.Progress,
            Style = FormattableString.Invariant($"height: {SpeechPlayerTokens.ScrubberHeight:0}px;"),
            Class = "block min-w-0 flex-1 mx-1 cursor-pointer outline-none",
            OnPointerEnter = OnScrubberPointerEnter,
            OnPointerLeave = OnScrubberPointerLeave,
            OnPointerMove = OnScrubberPointerMove,
            OnPointerDown = OnScrubberPointerDown,
            OnPointerUp = OnScrubberPointerUp,
            OnFocus = _ =>
            {
                _scrubber.SetFocused(true);
                InvalidateScrubberPaint();
                UpdateLoop();
            },
            OnBlur = _ =>
            {
                _scrubber.SetFocused(false);
                if (_scrubber.IsDragging)
                {
                    EndScrub(_scrubber.Fraction);
                }
                InvalidateScrubberPaint();
                UpdateLoop();
            },
            OnKeyDown = OnScrubberKeyDown,
        };
        scrubberSurface.Attributes["data-slot"] = "arc-speech-player-waveform";
        scrubberSurface.Attributes["aria-valuemin"] = "0";
        scrubberSurface.Attributes["aria-valuemax"] = WholeSeconds(_duration).ToString(CultureInfo.InvariantCulture);
        scrubberSurface.Attributes["aria-valuenow"] = WholeSeconds(_time).ToString(CultureInfo.InvariantCulture);
        scrubberSurface.Attributes["aria-valuetext"] = labels.PositionOf(_scrubber.ElapsedText, _scrubber.TotalText);
        controlsChildren.Add(scrubberSurface);

        // 4. Speed Cycle Button (fixed min-width so width never jitters across 0.75× / 1× / 1.25× / 1.5× / 2×)
        string speedText = labels.SpeedText(_speed);
        string speedAria = labels.SpeedButton(speedText);
        var speedBtn = new UIButton
        {
            Key = "ctrl-speed",
            AriaLabel = speedAria,
            Style = FormattableString.Invariant($"height: {btnSize:0}px; width: {(FlightExample ? 48 : 56)}px; font-size: {SpeechPlayerTokens.DockFontSize:0}px;"),
            Class = "inline-flex shrink-0 items-center justify-center rounded-control border-0 bg-transparent px-1 font-medium tabular-nums text-secondary hover:bg-surface-muted hover:text-foreground transition-colors cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
            OnClick = _ =>
            {
                _interacted = true;
                StopSimulationLoop();
                CycleSpeed();
            },
            Children = [new UIText(speedText)],
        };
        speedBtn.Attributes["type"] = "button";
        speedBtn.Attributes["title"] = speedAria;
        speedBtn.Attributes["data-slot"] = "arc-speech-player-speed";
        controlsChildren.Add(speedBtn);

        // 5. Voice Selector Button + Floating Popover Menu (Side = Top, Alignment = End)
        var selectedVoice = EffectiveVoice;
        var voices = EffectiveVoices;
        string voiceAria = labels.VoiceButton(selectedVoice.Name);

        var voiceTrigger = new UIButton
        {
            Key = "ctrl-voice-btn",
            Ref = _voiceBtnRef,
            AriaLabel = voiceAria,
            Style = FormattableString.Invariant($"height: {btnSize:0}px; font-size: {SpeechPlayerTokens.DockFontSize:0}px;"),
            Class = ArcSpecialAiParts.Cn(
                "inline-flex shrink-0 items-center gap-1.5 rounded-control border-0 px-2 font-medium hover:bg-surface-muted hover:text-foreground transition-colors cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                _voiceMenuOpen ? "bg-surface-muted text-foreground" : "bg-transparent text-secondary"),
            OnClick = _ =>
            {
                _interacted = true;
                StopSimulationLoop();
                _voiceMenuOpen = !_voiceMenuOpen;
                Invalidate();
            },
            OnKeyDown = e =>
            {
                if (e.PhysicalKey == PhysicalKey.Escape && _voiceMenuOpen)
                {
                    e.PreventDefault();
                    e.StopPropagation();
                    _voiceMenuOpen = false;
                    Invalidate();
                }
            },
            Children =
            [
                new UIText(selectedVoice.Name),
                ArcSpecialAiParts.Glyph(_voiceMenuOpen ? ArcIcons.ChevronUp : ArcIcons.ChevronDown, "size-[14px] shrink-0 pointer-events-none"),
            ],
        };
        voiceTrigger.Attributes["type"] = "button";
        voiceTrigger.Attributes["title"] = voiceAria;
        voiceTrigger.Attributes["aria-haspopup"] = "menu";
        voiceTrigger.Attributes["aria-expanded"] = _voiceMenuOpen ? "true" : "false";
        voiceTrigger.Attributes["data-slot"] = "arc-speech-player-voice-trigger";

        var voiceWrapChildren = new NodeList { voiceTrigger };
        if (_voiceMenuOpen)
        {
            voiceWrapChildren.Add(BuildVoicePopover(voices, selectedVoice, labels));
        }

        var voiceWrap = new Div
        {
            Key = "ctrl-voice-wrap",
            Class = "relative inline-flex shrink-0 items-center",
            OnFocusOut = e =>
            {
                if (_voiceMenuOpen && e.CurrentTarget?.IsInclusiveAncestorOf(e.RelatedTarget) != true)
                {
                    _voiceMenuOpen = false;
                    Invalidate();
                }
            },
            Children = voiceWrapChildren,
        };
        voiceWrap.Attributes["data-slot"] = "arc-speech-player-voices";
        controlsChildren.Add(voiceWrap);

        // 6. Stop reading button
        var stopBtn = new UIButton
        {
            Key = "ctrl-stop",
            AriaLabel = labels.StopReading,
            Style = sizeStyle,
            Class = "inline-flex shrink-0 items-center justify-center rounded-control border-0 bg-transparent text-secondary hover:bg-surface-muted hover:text-foreground transition-colors cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
            OnClick = _ =>
            {
                _interacted = true;
                StopSimulationLoop();
                Close();
                QueueFocus(PendingFocus.ReadAloud);
            },
            Children = [ArcSpecialAiParts.Glyph(ArcIcons.X, "size-[16px] shrink-0 pointer-events-none")],
        };
        stopBtn.Attributes["type"] = "button";
        stopBtn.Attributes["title"] = labels.StopReading;
        stopBtn.Attributes["data-slot"] = "arc-speech-player-stop";
        controlsChildren.Add(stopBtn);

        var controls = new Div
        {
            Key = "dock-controls",
            Role = Role.Group,
            AriaLabel = labels.Player,
            Class = "flex w-full items-center gap-0.5",
            Children = controlsChildren,
        };
        controls.Attributes["data-slot"] = "arc-speech-player-controls";
        return controls;
    }

    private static readonly SvgDocument s_voiceGlyph = SvgDocument.Parse(
        """<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round"><rect x="2.5" y="2.5" width="19" height="19" rx="5"/><path d="M6 11v2 M9 10v4 M12 8v8 M15 10v4 M18 11v2"/></svg>""");

    private void PlaceVoiceMenu(UIRoot root)
    {
        if (_voiceMenuRef.Current is not { } menu || _voiceBtnRef.Current is not { } button) return;
        var anchor = button.GetBoundingClientRect();
        var viewport = root.ViewportSize;
        if (anchor.Width <= 0 || viewport.Width <= 0 || viewport.Height <= 0) return;

        // Reserve 8px for both the trigger gap and the window edge. Scroll long voice lists.
        float above = anchor.Top - 16;
        float below = viewport.Height - anchor.Bottom - 16;
        float height = 14 + (EffectiveSimulated ? 35 : 0);
        var voices = EffectiveVoices;
        if (voices.Count == 0) height += 34;
        for (int i = 0; i < voices.Count; i++)
            height += string.IsNullOrEmpty(voices[i].Description) ? 34 : 50;
        bool flip = above < height && below > above;
        float width = Math.Clamp(viewport.Width - 16, 1, 240);
        float right = Math.Clamp(anchor.Right, width + 8, Math.Max(width + 8, viewport.Width - 8));

        menu.SetAttributeOverride("data-side", flip ? "bottom" : "top");
        menu.SetStyleOverride("bottom", flip ? "auto" : "calc(100% + 8px)");
        menu.SetStyleOverride("top", flip ? "calc(100% + 8px)" : "auto");
        menu.SetStyleOverride("width", FormattableString.Invariant($"{width:0.##}px"));
        menu.SetStyleOverride("right", FormattableString.Invariant($"{anchor.Right - right:0.##}px"));
        menu.SetStyleOverride("max-height", FormattableString.Invariant($"{Math.Max(48, flip ? below : above):0.##}px"));
    }

    private Node BuildVoicePopover(IReadOnlyList<SpeechVoice> voices, SpeechVoice selected, SpeechPlayerLabels labels)
    {
        var items = new NodeList();
        var list = voices.Count > 0 ? voices : [selected];
        var stops = new Ref<Element>[list.Count];

        for (int i = 0; i < list.Count; i++)
        {
            int index = i;
            var voice = list[i];
            bool isSelected = string.Equals(voice.Id, selected.Id, StringComparison.Ordinal);
            var labelChildren = new NodeList
            {
                new UIText(voice.Name) { Class = "text-[13px] font-medium text-foreground leading-[20px]" },
            };
            if (!string.IsNullOrEmpty(voice.Description))
            {
                labelChildren.Add(new UIText(voice.Description) { Class = "text-[12px] text-muted leading-[16px]" });
            }

            var itemBtn = new UIButton
            {
                Key = "voice-item-" + (string.IsNullOrEmpty(voice.Id) ? i.ToString(CultureInfo.InvariantCulture) : voice.Id),
                Ref = stops[i] = isSelected ? _selectedVoiceRef : new Ref<Element>(),
                Role = Role.MenuItem,
                AriaLabel = string.IsNullOrEmpty(voice.Description) ? voice.Name : voice.Name + ", " + voice.Description,
                Class = "flex w-full shrink-0 items-center gap-3 rounded-[13px] border-0 bg-transparent px-2.5 py-[7px] text-left hover:bg-surface-muted transition-colors cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                OnKeyDown = e =>
                {
                    if (e.PhysicalKey is not (PhysicalKey.ArrowUp or PhysicalKey.ArrowDown)) return;
                    int target = AiTabStop.Move(e, index, stops.Length);
                    if (target >= 0) stops[target].Current?.Focus(new FocusOptions { Origin = FocusOrigin.Keyboard });
                },
                OnClick = _ =>
                {
                    _interacted = true;
                    _voiceMenuOpen = false;
                    _voiceBtnRef.Current?.Focus();
                    ApplySelectedVoiceId(voice.Id);
                    Invalidate();
                },
                Children =
                [
                    ArcSpecialAiParts.Glyph(s_voiceGlyph, "size-4 shrink-0 text-secondary pointer-events-none"),
                    new Div { Class = "flex flex-1 flex-col min-w-0", Children = labelChildren },
                    isSelected
                        ? ArcSpecialAiParts.Glyph(ArcIcons.Check, "size-4 shrink-0 text-foreground pointer-events-none")
                        : new Div { Class = "size-4 shrink-0" },
                ],
            };
            itemBtn.Attributes["type"] = "button";
            itemBtn.Attributes["role"] = "menuitemradio";
            itemBtn.Attributes["aria-checked"] = isSelected ? "true" : "false";
            itemBtn.Attributes["data-slot"] = "arc-speech-player-voice-option";
            itemBtn.Attributes["data-voice-id"] = voice.Id;
            items.Add(itemBtn);
        }

        if (EffectiveSimulated)
        {
            items.Add(new Div { Key = "voice-sep", Class = "mt-1.5 h-px w-full shrink-0 bg-border-subtle" });
            var note = new Div
            {
                Key = "voice-sim-note",
                Class = "shrink-0 px-2.5 py-1.5 text-[12px] leading-[16px] text-muted",
                Children = [new UIText(labels.SimulatedNote)],
            };
            note.Attributes["data-slot"] = "arc-speech-player-simulated-note";
            items.Add(note);
        }

        var menu = new Div
        {
            Key = "voice-menu",
            Ref = _voiceMenuRef,
            Role = Role.Menu,
            AriaLabel = labels.VoiceButton(selected.Name),
            Style = "bottom: calc(100% + 8px); right: 0px; width: 240px;",
            Class = "absolute z-50 flex flex-col overflow-y-auto rounded-[20px] border border-border bg-surface-raised p-1.5 shadow-floating",
            OnKeyDown = e =>
            {
                if (e.PhysicalKey == PhysicalKey.Escape)
                {
                    e.PreventDefault();
                    e.StopPropagation();
                    _voiceMenuOpen = false;
                    Invalidate();
                    _voiceBtnRef.Current?.Focus();
                }
            },
            Children = items,
        };
        menu.Attributes["data-slot"] = "arc-speech-player-voice-menu";
        return menu;
    }

    // ---- Synthesis, Playback & State Machine ----

    private void Prepare(SpeechVoice voice, int resumeWord, bool play)
    {
        CancelRequest();
        StopSimulationLoop();
        _resumeWord = Math.Max(0, resumeWord);
        _playWhenReady = play;
        _prepared?.Audio?.Pause();

        if (_cache.TryGetValue(voice.Id, out var cached))
        {
            ApplyPrepared(cached);
            return;
        }

        _prepared = null;
        _error = null;

        // Fast-path built-in simulation driven by UIClock (0 background ThreadPool timers!)
        if (_synthesize is null)
        {
            if (SimulationDelay <= TimeSpan.Zero)
            {
                CompleteSimulatedRequest(voice);
                return;
            }

            SetState(SpeechPlayerState.Preparing);
            _simPrepActive = true;
            _simPrepRemaining = SimulationDelay.TotalSeconds;
            _simPrepVoice = voice;
            SyncEngines(animateWords: false);
            UpdateLoop();
            if (IsMounted)
            {
                Invalidate();
            }
            return;
        }

        // Custom Synthesize delegate with CancellationToken
        SetState(SpeechPlayerState.Preparing);
        SyncEngines(animateWords: false);
        UpdateLoop();
        if (IsMounted)
        {
            Invalidate();
        }

        var cts = new CancellationTokenSource();
        _request = cts;
        var speechReq = new SpeechRequest(_document.Spoken, voice, cts.Token);
        Task<SpeechAudio> task;
        try
        {
            task = _synthesize(speechReq);
        }
        catch (Exception ex)
        {
            HandleSynthesizeError(cts, ex);
            return;
        }

        if (task.IsCompleted)
        {
            CompleteSynthesizeTask(cts, voice, task);
            return;
        }

        _ = AwaitSynthesizeAsync(cts, voice, task);
    }

    private async Task AwaitSynthesizeAsync(CancellationTokenSource cts, SpeechVoice voice, Task<SpeechAudio> task)
    {
        try
        {
            var audio = await task.ConfigureAwait(false);
            if (cts.IsCancellationRequested || !ReferenceEquals(_request, cts) || _unmounting)
            {
                return;
            }
            _request = null;
            var prepared = BuildPrepared(audio, voice);
            _cache[voice.Id] = prepared;
            ApplyPrepared(prepared);
        }
        catch (Exception ex)
        {
            HandleSynthesizeError(cts, ex);
        }
    }

    private void CompleteSynthesizeTask(CancellationTokenSource cts, SpeechVoice voice, Task<SpeechAudio> task)
    {
        if (task.IsFaulted)
        {
            HandleSynthesizeError(cts, task.Exception?.GetBaseException() ?? new InvalidOperationException());
            return;
        }
        if (task.IsCanceled)
        {
            HandleSynthesizeError(cts, new OperationCanceledException());
            return;
        }
        if (cts.IsCancellationRequested || !ReferenceEquals(_request, cts) || _unmounting)
        {
            return;
        }
        _request = null;
        var prepared = BuildPrepared(task.Result, voice);
        _cache[voice.Id] = prepared;
        ApplyPrepared(prepared);
    }

    private void CompleteSimulatedRequest(SpeechVoice voice)
    {
        if (PlaysSimulation && _simulation is { FailNextRequest: true } simulation)
        {
            simulation.FailNextRequest = false;
            ShowSynthesisFailure(EffectiveLabels.Timeout(voice.Name));
            return;
        }
        var prepared = BuildPrepared(new SpeechAudio(), voice);
        _cache[voice.Id] = prepared;
        ApplyPrepared(prepared);
    }

    private void HandleSynthesizeError(CancellationTokenSource cts, Exception ex)
    {
        if (cts.IsCancellationRequested || !ReferenceEquals(_request, cts) || _unmounting)
        {
            return;
        }
        _request = null;
        ShowSynthesisFailure(ex is OperationCanceledException ? null : ex.Message);
    }

    private void ShowSynthesisFailure(string? message)
    {
        _error = message;
        SetState(SpeechPlayerState.Failed);
        SyncEngines(animateWords: false);
        var labels = EffectiveLabels;
        Announce(string.IsNullOrEmpty(_error) ? labels.Failed : labels.Failed + ". " + _error);
        UpdateLoop();
        if (IsMounted)
        {
            Invalidate();
        }
    }

    private Prepared BuildPrepared(SpeechAudio audio, SpeechVoice voice)
    {
        int words = _document.Words.Count;
        double? length = audio.Audio is { Duration: var d } && d > TimeSpan.Zero
            ? d.TotalSeconds
            : audio.Duration?.TotalSeconds;

        if (!length.HasValue && _durationSecondsExplicit && _synthesize is null)
        {
            length = _durationSeconds;
        }

        IReadOnlyList<SpeechWordTiming> timings;
        if (audio.Timings is { } given && given.Count == words)
        {
            timings = given;
        }
        else
        {
            var estimate = SpeechSimulation.EstimateTimings(_document.Spoken, SpeechSimulation.PaceOf(voice));
            timings = length is { } l ? SpeechSimulation.FitTimings(estimate, TimeSpan.FromSeconds(l)) : estimate;
        }

        double last = timings.Count > 0 ? timings[^1].End.TotalSeconds : 0.0;
        double duration = Math.Max(length ?? (last + Tail), last);
        return new Prepared(audio, timings, duration);
    }

    private void ApplyPrepared(Prepared prepared)
    {
        _prepared = prepared;
        _duration = prepared.Duration;
        _error = null;
        var timings = prepared.Timings;
        double at = _resumeWord < timings.Count ? timings[_resumeWord].Start.TotalSeconds : 0.0;
        prepared.Audio?.Seek(TimeSpan.FromSeconds(at));
        SetTime(at, raiseWord: true, animate: false);
        if (_playWhenReady)
        {
            _playWhenReady = false;
            StartPlaying();
        }
        else
        {
            SetState(SpeechPlayerState.Paused);
            SyncEngines(animateWords: false);
            UpdateLoop();
            if (IsMounted)
            {
                Invalidate();
            }
        }
    }

    private void StartPlaying()
    {
        if (_prepared is null)
        {
            return;
        }
        if (_time >= _duration - 1e-6)
        {
            SetTime(0.0, raiseWord: true, animate: false);
        }
        if (_prepared.Audio is { } audio)
        {
            audio.Rate = RateOf(_speed);
            audio.Seek(Position);
            audio.Play();
        }
        SetState(SpeechPlayerState.Playing);
        SyncEngines(animateWords: false);
        var voice = EffectiveVoice;
        Announce(EffectiveLabels.Reading(voice.Name, EffectiveLabels.SpeedText(_speed), EffectiveSimulated));
        Played?.Invoke(this, MakeArgs());
        UpdateLoop();
        if (IsMounted)
        {
            Invalidate();
        }
    }

    private void Finish()
    {
        _prepared?.Audio?.Pause();
        SetState(SpeechPlayerState.Finished);
        SyncEngines(animateWords: true);
        Announce(EffectiveLabels.FinishedReading);
        Ended?.Invoke(this, MakeArgs());
        ScheduleSimulationLoop();
        UpdateLoop();
        if (IsMounted)
        {
            Invalidate();
        }
    }

    /// <summary>Updates playback position, word highlight, and scrubber time readout with ZERO DOM rebuilds.</summary>
    private void SetTime(double seconds, bool raiseWord, bool animate)
    {
        _time = Math.Clamp(double.IsFinite(seconds) ? seconds : 0.0, 0.0, Math.Max(0.0, _duration));
        int word = _prepared is null ? _currentWordIndex : SpeechPlayerText.WordAt(_prepared.Timings, _time);
        bool wordChanged = word != _currentWordIndex;
        if (wordChanged)
        {
            _currentWordIndex = word;
            SyncTranscriptWords(animate);
            InvalidateTranscriptPaint();
            if (raiseWord && word >= 0 && word < _document.Words.Count)
            {
                var args = new SpeechWordEventArgs(Position, Duration, word, EffectiveVoice, _speed, _document.Words[word]);
                WordChanged?.Invoke(this, args);
                OnWordChanged?.Invoke(args);
            }
        }
        _scrubber.SyncTimes(_time, _duration, force: false);
        InvalidateScrubberPaint();
    }

    private void SeekCore(double seconds, bool dragging)
    {
        _interacted = true;
        StopSimulationLoop();
        if (_prepared is null)
        {
            return;
        }
        double t = Math.Clamp(double.IsFinite(seconds) ? seconds : 0.0, 0.0, _duration);
        _prepared.Audio?.Seek(TimeSpan.FromSeconds(t));
        SetTime(t, raiseWord: true, animate: false);

        bool stateChanged = false;
        if (!dragging && t >= _duration - 1e-6 && _state is SpeechPlayerState.Playing or SpeechPlayerState.Paused)
        {
            _prepared.Audio?.Pause();
            SetState(SpeechPlayerState.Finished);
            stateChanged = true;
        }
        else if (_state == SpeechPlayerState.Finished && t < _duration - 1e-6)
        {
            SetState(SpeechPlayerState.Paused);
            stateChanged = true;
        }

        if (stateChanged)
        {
            SyncEngines(animateWords: false);
            UpdateLoop();
            if (IsMounted)
            {
                Invalidate();
            }
        }

        if (!dragging)
        {
            Seeked?.Invoke(this, MakeArgs());
        }
    }

    private void OnSelectedVoiceChanged(string? oldId)
    {
        var voice = EffectiveVoice;
        var voices = EffectiveVoices;
        SpeechVoice? previous = null;
        if (!string.IsNullOrEmpty(oldId))
        {
            for (int i = 0; i < voices.Count; i++)
            {
                if (string.Equals(voices[i].Id, oldId, StringComparison.Ordinal))
                {
                    previous = voices[i];
                    break;
                }
            }
        }
        previous ??= voices.Count > 0 ? voices[0] : voice;

        if (string.Equals(previous.Id, voice.Id, StringComparison.Ordinal) && string.Equals(previous.Name, voice.Name, StringComparison.Ordinal))
        {
            return;
        }

        VoiceChanged?.Invoke(this, new SpeechVoiceChangedEventArgs(voice));
        OnVoiceChanged?.Invoke(voice);

        if (!_isOpen)
        {
            if (IsMounted)
            {
                Invalidate();
            }
            return;
        }

        var prevState = _state;
        int resume = prevState == SpeechPlayerState.Finished ? 0 : Math.Max(0, _currentWordIndex);
        bool play = prevState is SpeechPlayerState.Playing or SpeechPlayerState.Finished or SpeechPlayerState.Failed
            || (prevState == SpeechPlayerState.Preparing && _playWhenReady);
        Announce(EffectiveLabels.SwitchingTo(voice.Name));
        Prepare(voice, resume, play);
        if (IsMounted)
        {
            Invalidate();
        }
    }

    private void OnSpeedPropertyChanged()
    {
        if (_prepared?.Audio is { } audio)
        {
            audio.Rate = RateOf(_speed);
        }
        Announce(EffectiveLabels.SpeedIs(EffectiveLabels.SpeedText(_speed)));
        SpeedChanged?.Invoke(this, new SpeechSpeedChangedEventArgs(_speed));
        OnSpeedChanged?.Invoke(_speed);
        if (IsMounted)
        {
            Invalidate();
        }
    }

    private void SetState(SpeechPlayerState next)
    {
        if (_state == next)
        {
            return;
        }
        _state = next;
        OnStateChanged?.Invoke(next);
    }

    private SpeechPlaybackEventArgs MakeArgs() =>
        new(Position, Duration, _currentWordIndex, EffectiveVoice, _speed);

    private void CancelRequest()
    {
        _simPrepActive = false;
        _simPrepVoice = null;
        if (_request is { } cts)
        {
            _request = null;
            cts.Cancel();
            cts.Dispose();
        }
    }

    private void DisposeCachedAudio()
    {
        foreach (var prepared in _cache.Values)
        {
            prepared.Audio?.Pause();
            if (prepared.Audio is IDisposable d)
            {
                d.Dispose();
            }
        }
        _cache.Clear();
    }

    private void ResetForNewText()
    {
        CancelRequest();
        StopSimulationLoop();
        DisposeCachedAudio();
        _prepared = null;
        _playWhenReady = false;
        _voiceMenuOpen = false;
        _time = 0.0;
        _duration = 0.0;
        _error = null;
        _currentWordIndex = -1;
        _isOpen = false;
        _autoPlayed = false;
        SetState(SpeechPlayerState.Idle);
        SyncEngines(animateWords: false);
        UpdateLoop();
    }

    // ---- Feedback, Copy & AutoPlay ----

    private void TriggerCopy()
    {
        _interacted = true;
        StopSimulationLoop();
        string spoken = _document.Spoken;
        if (Root?.Input.Clipboard is { } clipboard) _ = clipboard.SetTextAsync(spoken);
        OnCopy?.Invoke(spoken);
        _copiedFeedback = true;
        _copiedRemaining = 1.6;
        Announce(EffectiveLabels.Copied);
        UpdateLoop();
        if (IsMounted)
        {
            Invalidate();
        }
    }

    private void SetFeedback(int value)
    {
        _interacted = true;
        StopSimulationLoop();
        _feedback = _feedback == value ? null : value;
        Announce(_feedback is null ? EffectiveLabels.FeedbackCleared : EffectiveLabels.FeedbackGiven(value > 0));
        if (IsMounted)
        {
            Invalidate();
        }
    }

    private void TryAutoPlay()
    {
        if (!IsMounted || IsPaused || _unmounting)
        {
            return;
        }
        if (EffectiveAutoPlay && !_autoPlayed && _state == SpeechPlayerState.Idle && !_isOpen && _document.Words.Count > 0)
        {
            _autoPlayed = true;
            Open();
        }
    }

    private void ScheduleSimulationLoop()
    {
        if (!PlaysSimulation || !EffectiveAutoPlay || _interacted || !_isOpen || _effectiveMotionLevel != ArcMotionLevel.Full)
        {
            return;
        }
        _simLoopPending = true;
        _simLoopRemaining = SimulationLoopPause.TotalSeconds;
    }

    private void StopSimulationLoop()
    {
        _simLoopPending = false;
        _simLoopRemaining = 0.0;
    }

    private void TriggerSimulationLoopPass()
    {
        StopSimulationLoop();
        if (_interacted || _state != SpeechPlayerState.Finished || !_isOpen)
        {
            return;
        }
        var voices = EffectiveVoices;
        var current = EffectiveVoice;
        var next = voices.Count > 1 && string.Equals(current.Id, voices[0].Id, StringComparison.Ordinal)
            ? voices[1]
            : (voices.Count > 0 ? voices[0] : current);
        if (string.Equals(next.Id, current.Id, StringComparison.Ordinal))
        {
            Play();
            return;
        }
        ApplySelectedVoiceId(next.Id);
    }

    // ---- Pointer & Keyboard Handlers ----

    private void OnAnyPointerDownCapture(PointerEvent e)
    {
        bool touch = e.PointerType == PointerType.Touch;
        if (touch != _isTouch)
        {
            _isTouch = touch;
            if (IsMounted)
            {
                Invalidate();
            }
        }
        _interacted = true;
        StopSimulationLoop();

        // Dismiss open voice menu when clicking outside the voice button/menu
        if (_voiceMenuOpen && !IsInside(_voiceBtnRef.Current, e.Target) && !IsInsideSlot(e.Target, "arc-speech-player-voice-menu"))
        {
            _voiceMenuOpen = false;
            if (IsMounted)
            {
                Invalidate();
            }
        }
    }

    private void OnTranscriptPointerMove(PointerEvent e)
    {
        if (!_transcript.WordsClickable || _transcriptSurfaceRef.Current is not { } el)
        {
            return;
        }
        var local = ToLocal(el, e.Position);
        if (_transcript.UpdateHover(local))
        {
            InvalidateTranscriptPaint();
        }
    }

    private void OnTranscriptPointerDown(PointerEvent e)
    {
        if (!_transcript.WordsClickable || _transcriptSurfaceRef.Current is not { } el)
        {
            return;
        }
        var local = ToLocal(el, e.Position);
        int word = _transcript.WordAtPoint(local);
        if (word >= 0)
        {
            _interacted = true;
            StopSimulationLoop();
            SeekToWord(word);
        }
    }

    private void OnScrubberPointerEnter(PointerEvent e)
    {
        _scrubber.SetHovered(true);
        if (_scrubberSurfaceRef.Current is { } el)
        {
            _scrubber.SetHoverPoint(ToLocal(el, e.Position).X);
        }
        InvalidateScrubberPaint();
        UpdateLoop();
    }

    private void OnScrubberPointerLeave(PointerEvent _)
    {
        _scrubber.SetHovered(false);
        InvalidateScrubberPaint();
        UpdateLoop();
    }

    private void OnScrubberPointerMove(PointerEvent e)
    {
        if (_scrubberSurfaceRef.Current is not { } el)
        {
            return;
        }
        float localX = ToLocal(el, e.Position).X;
        _scrubber.SetHoverPoint(localX);
        if (_scrubber.IsDragging && _state is not (SpeechPlayerState.Preparing or SpeechPlayerState.Failed))
        {
            SeekCore(_scrubber.FractionAt(localX) * _duration, dragging: true);
        }
        InvalidateScrubberPaint();
        UpdateLoop();
    }

    private void OnScrubberPointerDown(PointerEvent e)
    {
        if (_state is SpeechPlayerState.Preparing or SpeechPlayerState.Failed || _scrubberSurfaceRef.Current is not { } el)
        {
            return;
        }
        _interacted = true;
        StopSimulationLoop();
        float localX = ToLocal(el, e.Position).X;

        // Clicking right total time toggles remaining vs total duration
        if (_scrubber.IsPointOnTotalTime(localX))
        {
            _showRemaining = _scrubber.ToggleRemaining();
            InvalidateScrubberPaint();
            return;
        }

        _scrubber.SetDragging(true);
        _scrubber.SetHoverPoint(localX);
        SeekCore(_scrubber.FractionAt(localX) * _duration, dragging: true);
        InvalidateScrubberPaint();
        UpdateLoop();
    }

    private void OnScrubberPointerUp(PointerEvent e)
    {
        if (!_scrubber.IsDragging)
        {
            return;
        }
        double frac = _scrubber.Fraction;
        if (_scrubberSurfaceRef.Current is { } el)
        {
            frac = _scrubber.FractionAt(ToLocal(el, e.Position).X);
        }
        EndScrub(frac);
    }

    private void EndScrub(double fraction)
    {
        _scrubber.SetDragging(false);
        SeekCore(fraction * _duration, dragging: false);
        InvalidateScrubberPaint();
        UpdateLoop();
    }

    private void OnScrubberKeyDown(KeyEvent e)
    {
        if (_state is SpeechPlayerState.Preparing or SpeechPlayerState.Failed)
        {
            return;
        }
        bool handled = true;
        switch (e.PhysicalKey)
        {
            case PhysicalKey.ArrowLeft:
            case PhysicalKey.ArrowDown:
                SeekCore(_time - 2.0, dragging: false);
                break;
            case PhysicalKey.ArrowRight:
            case PhysicalKey.ArrowUp:
                SeekCore(_time + 2.0, dragging: false);
                break;
            case PhysicalKey.PageDown:
                SeekCore(_time - 10.0, dragging: false);
                break;
            case PhysicalKey.PageUp:
                SeekCore(_time + 10.0, dragging: false);
                break;
            case PhysicalKey.Home:
                SeekCore(0.0, dragging: false);
                break;
            case PhysicalKey.End:
                SeekCore(_duration, dragging: false);
                break;
            case PhysicalKey.Space:
            case PhysicalKey.KeyK:
                TogglePlayback();
                break;
            default:
                handled = false;
                break;
        }
        if (handled)
        {
            e.PreventDefault();
            e.StopPropagation();
        }
    }

    // ---- Retained DrawingSurface Callbacks & Engine Sync ----

    private void SyncEngines(bool animateWords)
    {
        SyncTranscriptWords(animateWords);
        _scrubber.SetState(_state, ScrubberStyle, _isNarrow, _showRemaining, CurrentPreparingText(), CurrentErrorText());
        _scrubber.SyncTimes(_time, _duration, force: true);
        _playBtn.SyncState(_state, _effectiveMotionLevel);
        InvalidateTranscriptPaint();
        InvalidateScrubberPaint();
        InvalidatePlayPaint();
    }

    private void SyncTranscriptWords(bool animate)
    {
        bool clickable = _isOpen && _prepared is not null && _state != SpeechPlayerState.Failed;
        _transcript.SyncWordState(
            _currentWordIndex,
            _isOpen,
            _state == SpeechPlayerState.Playing,
            _state == SpeechPlayerState.Finished,
            _state == SpeechPlayerState.Idle,
            clickable,
            animate,
            RateOf(_speed),
            _effectiveMotionLevel);
    }

    private Size MeasureTranscriptSurface(DrawingSurfaceMeasureContext ctx)
    {
        return _transcript.Measure(ctx.TextEngine, ctx.AvailableWidth);
    }

    private void PaintTranscriptSurface(DrawingSurfacePaintContext ctx)
    {
        _transcript.Paint(ctx.DrawingContext, ctx.TextEngine, ctx.ContentBox, _tokens, _sTokens);
    }

    private Size MeasureScrubberSurface(DrawingSurfaceMeasureContext ctx)
    {
        return _scrubber.Measure(ctx);
    }

    private void PaintScrubberSurface(DrawingSurfacePaintContext ctx)
    {
        _scrubber.Paint(ctx.DrawingContext, ctx.TextEngine, ctx.ContentBox, _tokens, _sTokens, _effectiveMotionLevel);
    }

    private Size MeasurePlaySurface(DrawingSurfaceMeasureContext ctx)
    {
        float size = _isTouch ? SpeechPlayerTokens.IconButtonTouchSize : SpeechPlayerTokens.IconButtonSize;
        return new Size(size, size);
    }

    private void PaintPlaySurface(DrawingSurfacePaintContext ctx)
    {
        _playBtn.Paint(ctx.DrawingContext, ctx.ContentBox, _tokens, _sTokens, _effectiveMotionLevel, FlightExample);
    }

    private void InvalidateTranscriptPaint()
    {
        _transcriptPaintVersion++;
        (_transcriptSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
    }

    private static long WholeSeconds(double time) => Math.Max(0, (long)Math.Floor(time + 1e-6));

    private string? _announcedElapsed;
    private string? _announcedTotal;

    private void SyncScrubberValue()
    {
        // Match the displayed time. The engine caches both strings between
        // whole seconds, so normal animation frames need no formatting.
        var elapsed = _scrubber.ElapsedText;
        var total = _scrubber.TotalText;
        if ((_announcedElapsed == elapsed && _announcedTotal == total) ||
            _scrubberSurfaceRef.Current is not { } scrubber) return;
        _announcedElapsed = elapsed;
        _announcedTotal = total;
        scrubber.SetAttributeOverride("aria-valuemax", WholeSeconds(_duration).ToString(CultureInfo.InvariantCulture));
        scrubber.SetAttributeOverride("aria-valuenow", WholeSeconds(_time).ToString(CultureInfo.InvariantCulture));
        scrubber.SetAttributeOverride("aria-valuetext", EffectiveLabels.PositionOf(elapsed, total));
    }

    private void InvalidateScrubberPaint()
    {
        SyncScrubberValue();
        _scrubberPaintVersion++;
        (_scrubberSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
    }

    private void InvalidatePlayPaint()
    {
        _playPaintVersion++;
        (_playSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
    }

    // ---- Unified Single-Timer UIClock Loop (Zero Idle Timers, 0 Per-Frame DOM Rebuilds) ----

    private bool NeedsFrames()
    {
        if (IsPaused || !IsMounted || _unmounting)
        {
            return false;
        }
        if (!ManualClock && _state == SpeechPlayerState.Playing && _prepared is not null)
        {
            return true;
        }
        if (_simPrepActive || _simLoopPending || _copiedFeedback)
        {
            return true;
        }
        return _transcript.NeedsFrames(_effectiveMotionLevel)
            || _scrubber.NeedsFrames(_effectiveMotionLevel)
            || _playBtn.NeedsFrames(_effectiveMotionLevel);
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
        if (!IsMounted || _unmounting || Root?.Clock is not { } clock)
        {
            _hasClock = false;
            return;
        }

        if (DemoViewport.Enabled && EffectiveAutoPlay && EffectiveSimulated && _synthesize is null &&
            _prepared?.Audio is null && !ManualClock && !_interacted && !_scrubber.IsDragging && !_copiedFeedback &&
            (_viewport ??= new(_rootRef, UpdateLoop)).WaitIfHidden(Root))
            return;

        // Responsive narrow breakpoint check
        double measuredW = ContainerWidthOverride
            ?? (_rootRef.Current is { } rootEl ? rootEl.GetBoundingClientRect().Width : 0.0);
        if (measuredW > 0.0)
        {
            bool nextNarrow = measuredW < SpeechPlayerTokens.NarrowWidth;
            if (nextNarrow != _isNarrow)
            {
                _isNarrow = nextNarrow;
                _scrubber.SetState(_state, ScrubberStyle, _isNarrow, _showRemaining, CurrentPreparingText(), CurrentErrorText());
                Invalidate();
            }
        }

        TimeSpan now = clock.Now;
        double dt = _hasClock ? Math.Clamp((now - _lastClock).TotalSeconds, 0.0, 0.25) : 0.016;
        _lastClock = now;
        _hasClock = true;

        _inTick = true;
        try
        {
            Advance(dt, fromManualStep: false);
        }
        finally
        {
            _inTick = false;
        }

        UpdateLoop();
    }

    private void Advance(double dt, bool fromManualStep)
    {
        // 1. Built-in simulation preparation countdown
        if (_simPrepActive)
        {
            _simPrepRemaining -= dt;
            if (_simPrepRemaining <= 0.0)
            {
                _simPrepActive = false;
                var voice = _simPrepVoice ?? EffectiveVoice;
                _simPrepVoice = null;
                CompleteSimulatedRequest(voice);
            }
        }

        // 2. Copy checkmark feedback timeout
        if (_copiedFeedback)
        {
            _copiedRemaining -= dt;
            if (_copiedRemaining <= 0.0)
            {
                _copiedFeedback = false;
                if (IsMounted)
                {
                    Invalidate();
                }
            }
        }

        // 3. Playback clock advancement (0 DOM rebuilds while Playing!)
        if (_state == SpeechPlayerState.Playing && _prepared is not null && (fromManualStep || !ManualClock))
        {
            if (!_scrubber.IsDragging)
            {
                double t = _prepared.Audio is { } audio
                    ? audio.Position.TotalSeconds
                    : _time + Math.Min(Math.Max(0.0, dt), MaxStep) * RateOf(_speed);
                if (t >= _duration - 1e-6)
                {
                    SetTime(_duration, raiseWord: true, animate: true);
                    Finish();
                }
                else
                {
                    SetTime(t, raiseWord: true, animate: true);
                }
            }
        }

        // 4. Simulation alternating-voice auto-loop pause
        if (_simLoopPending)
        {
            _simLoopRemaining -= dt;
            if (_simLoopRemaining <= 0.0)
            {
                TriggerSimulationLoopPass();
            }
        }

        // 5. Retained surface animations (highlight glide, word fade, reading fade, wave pulse, shimmer, spinner)
        if (_transcript.Step(dt, _effectiveMotionLevel))
        {
            InvalidateTranscriptPaint();
        }
        if (_scrubber.Step(dt, _effectiveMotionLevel))
        {
            InvalidateScrubberPaint();
        }
        if (_playBtn.Step(dt, _effectiveMotionLevel))
        {
            InvalidatePlayPaint();
        }
    }

    // ---- Sync & Helpers ----

    private void EnsureSynced()
    {
        if (!_syncedProps)
        {
            _syncedProps = true;
            _lastSynthesize = _synthesize;
            _lastLabels = EffectiveLabels;
            SyncDocumentFromProps(force: true);
            return;
        }
        SyncDocumentFromProps(force: false);
        if (!ReferenceEquals(_lastSynthesize, _synthesize))
        {
            _lastSynthesize = _synthesize;
            ResetForNewText();
        }
    }

    private void SyncDocumentFromProps(bool force)
    {
        string effText = EffectiveText;
        if (!force && string.Equals(_lastEffectiveText, effText, StringComparison.Ordinal))
        {
            return;
        }
        _lastEffectiveText = effText;
        _document = SpeechPlayerText.Parse(effText);
        _transcript.SetDocument(_document, FlightExample ? 26f : SpeechPlayerTokens.ReplyLineHeight);
        _scrubber.SeedWaveform(_document.Spoken);
        _transcriptLayoutVersion++;
        (_transcriptSurfaceRef.Current as DrawingSurfaceElement)?.InvalidateLayout();
        if (!force)
        {
            ResetForNewText();
        }
    }

    private void SyncBreakpoints()
    {
        double width = ContainerWidthOverride
            ?? (_rootRef.Current is { } rootEl ? rootEl.GetBoundingClientRect().Width : 0.0);
        if (width > 0.0)
        {
            _isNarrow = width < SpeechPlayerTokens.NarrowWidth;
        }
    }

    private SpeechPlayerLabels EffectiveLabels =>
        _labelsOverride ?? SpeechPlayerLabels.ResolveCached(ArcLocalization.ResolveManager(this));

    private SpeechVoice GetDefaultVoice() => _defaultVoice ??= new SpeechVoice(string.Empty, EffectiveLabels.DefaultVoice);

    private string CurrentPreparingText() => EffectiveLabels.PreparingVoice(EffectiveVoice.Name);

    private string CurrentErrorText()
    {
        var labels = EffectiveLabels;
        return string.IsNullOrEmpty(_error) ? labels.Failed : labels.Failed + ". " + _error;
    }

    private void Announce(string message) => _announcement = message;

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
            PendingFocus.Play => _playBtnRef.Current,
            PendingFocus.ReadAloud => _readAloudBtnRef.Current,
            _ => null,
        };
        if (target is not null)
        {
            _pendingFocus = PendingFocus.None;
            target.Focus();
        }
    }

    private ArcMotionLevel ResolveMotionLevel() => MotionLevelOverride ?? ArcThemeManager.MotionLevel;

    private static Point ToLocal(Element el, Point global)
    {
        var rect = el.BoundingRect;
        if (!rect.IsFinite || rect.Width <= 0f)
        {
            rect = el.GetBoundingClientRect();
        }
        return new Point(global.X - rect.Left, global.Y - rect.Top);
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

    private static bool IsInsideSlot(Element? node, string slot)
    {
        for (Element? cur = node; cur is not null; cur = cur.Parent)
        {
            if (string.Equals(cur.GetAttribute("data-slot"), slot, StringComparison.Ordinal))
            {
                return true;
            }
        }
        return false;
    }

    private static string StateAttribute(SpeechPlayerState state) => state switch
    {
        SpeechPlayerState.Preparing => "preparing",
        SpeechPlayerState.Playing => "playing",
        SpeechPlayerState.Paused => "paused",
        SpeechPlayerState.Finished => "finished",
        SpeechPlayerState.Failed => "failed",
        _ => "idle",
    };
}
