using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Text;
using AwAUI.UI;
using ArcSlider = AwA.Arc.Slider;
using ArcSwitch = AwA.Arc.Switch;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special;

/// <summary>
/// Animated explainer of speculative decoding ported 1:1 from official <c>TKCode.Arc</c>.
/// A small draft model proposes ghost tokens rapidly under a shimmer wave; the large target model checks them in one
/// parallel verification sweep. Accepted guesses earn a check and fly along a critically damped spring into the
/// pre-laid-out answer, the first rejected guess is struck through and replaced by the target's own token, guesses
/// after it fade, and a full-accept round earns a target bonus token. A toggle races a target-only line on the same
/// clock while Speedup, Drafts accepted, and Tokens per pass roll up below. All continuous animation paints natively
/// via <see cref="DrawingSurface"/> + <see cref="DrawingSurfaceElement.InvalidatePaint"/> with zero per-frame DOM rebuilds.
/// </summary>
public sealed partial class SpeculativeDecoding : Component
{
    /// <summary>Below this card width (px) the lane labels become a legend and output labels sit above their text.</summary>
    public const double NarrowWidth = 560.0;

    /// <summary>Default probability that the draft guesses a token without an explicit <see cref="DecodeToken.Ease"/>.</summary>
    public const double DefaultEase = 0.9;

    /// <summary>Minimum draft length.</summary>
    public const int MinDraftLength = 2;

    /// <summary>Maximum draft length.</summary>
    public const int MaxDraftLength = 8;

    private const double EndTail = 0.8;
    private static readonly TimeSpan s_frameStep = TimeSpan.FromMilliseconds(16);

    private enum StatusKind : byte
    {
        None,
        Ready,
        Drafting,
        Verifying,
        LastToken,
        Kept,
        FirstMissed,
        AllKept,
        Done,
        SpeculationDone,
        CompareDone,
        Loading,
        Error,
    }

    private readonly Ref<Element> _rootRef = new();
    private readonly Ref<Element> _statusSurfaceRef = new();
    private readonly Ref<Element> _stageSurfaceRef = new();

    private readonly SpeculativeDecodingStatusRenderer _statusRenderer = new();
    private readonly SpeculativeDecodingStageRenderer _stageRenderer = new();

    // Discrete UI chrome states (never mutated in per-frame ticks!)
    private readonly State<int?> _draftLengthState = new((int?)null);
    private readonly State<bool?> _comparingState = new((bool?)null);
    private readonly State<bool> _playingButtonState = new(false);
    private readonly State<bool?> _narrowState = new((bool?)null);
    private readonly State<float?> _stageHeightState = new((float?)null);
    private readonly State<int> _chromeRevision = new(0);

    // Tracked prop snapshots for seamless controlled + uncontrolled interop
    private int _lastPropDraftLength = int.MinValue;
    private bool? _lastPropComparing;
    private SpeculativeDecodingStatus? _lastPropStatus;
    private string? _lastPropErrorText;
    private ArcMotionLevel _lastMotionLevel = ArcMotionLevel.Full;

    // Plan & timeline
    private DecodePlan _plan = DecodePlan.Empty;
    private DecodeTimeline _timeline = new(DecodePlan.Empty, 0.1, 0.64);
    private string? _planSignature;
    private bool _isReplay;
    private DecodeStats? _stats;
    private DecodeStats? _plannedStats;

    // Story & wall clocks (seconds)
    private double _wallTime;
    private double _storyTime;
    private double _finishedWall = double.NaN;
    private bool _isPlaying;
    private bool _isFinished;
    private bool _mainDoneFired;
    private bool _autoPlayPending;
    private bool _compareAnnounced;
    private bool _mountedInitialized;
    private bool _readyFired;
    private bool _sizeSyncQueued;

    // Smooth springs for compare reveal & Loading/Error stage opacity
    private double _compareOpen;
    private double _compareVelocity;
    private double _compareTarget;
    private double _stageOpacity = 1.0;
    private double _stageOpacityTarget = 1.0;

    // Cached discrete trackers
    private StatusKind _statusKind = StatusKind.None;
    private int _statusA = -1;
    private int _statusB = -1;
    private int _statsShown = -2;
    private TextEngine? _lastTextEngine;
    private float _lastMeasuredSurfaceWidth = -1f;

    // Clock timer
    private IDisposable? _timer;
    private DemoViewport? _viewport;
    private TimeSpan _lastClockNow;
    private bool _hasClockNow;

    // ------------------------------------------------------------------ Public Properties (Backwards-Compatible + Official 1:1)

    /// <summary>Card heading (default <c>"Speculative decoding"</c>).</summary>
    public string Title { get; set; } = "Speculative decoding";

    /// <summary>Name of the draft lane (default <c>"Draft model"</c>).</summary>
    public string? DraftLabel { get; set; } = "Draft model";

    /// <summary>Detail under the draft lane's name (default <c>"Small, fast"</c>).</summary>
    public string? DraftDetail { get; set; } = "Small, fast";

    /// <summary>Name of the target lane (default <c>"Target model"</c>).</summary>
    public string? TargetLabel { get; set; } = "Target model";

    /// <summary>Detail under the target lane's name (default <c>"Large"</c>).</summary>
    public string? TargetDetail { get; set; } = "Large";

    /// <summary>Answer tokens for a simulated run; null/empty uses <see cref="SpeculativeDecodingSamples.Tokens"/>.</summary>
    public IReadOnlyList<DecodeToken>? Tokens { get; set; }

    /// <summary>Recorded rounds to replay instead of simulating; non-empty hides the draft length slider.</summary>
    public IReadOnlyList<DecodeRound>? Rounds { get; set; }

    /// <summary>Tokens proposed by the draft model per round, 2 to 8 (default 4).</summary>
    public int DraftLength { get; set; } = 4;

    /// <summary>Shows the target-only line and races it on the same clock (default false).</summary>
    public bool IsComparing { get; set; }

    /// <summary>Deterministic seed for simulated guesses (default <see cref="SpeculativeDecodingSamples.Seed"/> = 25).</summary>
    public int Seed { get; set; } = SpeculativeDecodingSamples.Seed;

    /// <summary>Cost of one draft token as a share of one target pass, 0..1 (default 0.1).</summary>
    public double DraftCost { get; set; } = 0.1;

    /// <summary>Wall duration of one target pass (default 640 ms, clamped 50 ms..10 s).</summary>
    public TimeSpan PassDuration { get; set; } = TimeSpan.FromMilliseconds(640);

    /// <summary>Card status: Ready (default), Loading (dimmed lanes + shimmer), or Error (error status + optional Retry).</summary>
    public SpeculativeDecodingStatus Status { get; set; } = SpeculativeDecodingStatus.Ready;

    /// <summary>Error message when <see cref="Status"/> is <see cref="SpeculativeDecodingStatus.Error"/>.</summary>
    public string? ErrorText { get; set; }

    /// <summary>Localized/custom labels (defaults to the active localization catalogs).</summary>
    private SpeculativeDecodingLabels? _labelsOverride;
    [System.Diagnostics.CodeAnalysis.AllowNull]
    public SpeculativeDecodingLabels Labels
    {
        get => _labelsOverride ?? SpeculativeDecodingLabels.FromLocalization(ArcLocalization.ResolveManager(this));
        set { _labelsOverride = value; }
    }

    /// <summary>Plays automatically on mount under Full motion (default true). Under Reduced/Off motion waits for Play.</summary>
    public bool AutoPlay { get; set; } = true;

    /// <summary>Playback speed multiplier (default 1.0).</summary>
    public double Speed { get; set; } = 1.0;

    /// <summary>Shows the playback icon buttons in the header (default true).</summary>
    public bool AreControlsVisible { get; set; } = true;

    /// <summary>Optional motion level override (e.g. for Reduced motion showcases and tests).</summary>
    public ArcMotionLevel? MotionLevelOverride { get; set; }

    /// <summary>Optional initial width hint (e.g. 380 for narrow previews) to avoid initial breakpoint jump.</summary>
    public float? CardWidthHint { get; set; }

    /// <summary>Backwards-compatible completion callback: <c>(tokens, passes, speedup)</c>.</summary>
    public Action<int, int, double>? OnCompleted { get; set; }

    /// <summary>Official completion callback delivering full <see cref="DecodeStats"/> when the speculative run finishes.</summary>
    public Action<DecodeStats>? OnRunCompleted { get; set; }

    /// <summary>Callback invoked when the draft length changes via slider or <see cref="SetDraftLength"/>.</summary>
    public Action<int>? OnDraftLengthChanged { get; set; }

    /// <summary>Callback invoked when the compare switch changes via UI or <see cref="SetComparing"/>.</summary>
    public Action<bool>? OnComparingChanged { get; set; }

    /// <summary>Callback invoked when the Retry button is clicked in Error state; setting it makes Retry visible.</summary>
    public Action? OnRetryRequested { get; set; }

    /// <summary>Callback invoked once mounted so host demos/tests can drive playback or inspect stats.</summary>
    public Action<SpeculativeDecoding>? OnReady { get; set; }

    public string? Class { get; set; }

    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    // ------------------------------------------------------------------ Public Read-Only State & Commands

    /// <summary>Totals of the rounds settled so far (<see langword="null"/> before round 1 settles).</summary>
    public DecodeStats? Stats => _stats;

    /// <summary>Totals of the entire planned run (<see langword="null"/> if empty).</summary>
    public DecodeStats? PlannedStats
    {
        get
        {
            EnsurePlan();
            return _plannedStats;
        }
    }

    /// <summary>True while playback is running.</summary>
    public bool IsPlaying => _isPlaying;

    /// <summary>True once the active story clock has reached its end.</summary>
    public bool IsFinished => _isFinished;

    /// <summary>True when replaying recorded <see cref="Rounds"/> (hides the draft length slider).</summary>
    public bool IsReplay
    {
        get
        {
            EnsurePlan();
            return _isReplay;
        }
    }

    /// <summary>True when the card is currently in narrow layout (&lt; 560 px).</summary>
    public bool IsNarrow => CurrentNarrow();

    /// <summary>Effective draft length (2..8).</summary>
    public int EffectiveDraftLength => CurrentDraftLength();

    /// <summary>Effective target-only comparison toggle state.</summary>
    public bool EffectiveIsComparing => CurrentComparing();

    /// <summary>Current story time in seconds.</summary>
    public double StoryTime => _storyTime;

    /// <summary>Current status line text.</summary>
    public string StatusText => _statusRenderer.CurrentText;

    /// <summary>Last accessibility announcement text.</summary>
    public string LastAnnouncement { get; private set; } = string.Empty;

    internal DecodePlan Plan
    {
        get
        {
            EnsurePlan();
            return _plan;
        }
    }

    internal DecodeTimeline Timeline
    {
        get
        {
            EnsurePlan();
            return _timeline;
        }
    }

    internal SpeculativeDecodingStageRenderer StageRenderer => _stageRenderer;

    private SpeculativeDecodingLabels EffectiveLabels =>
        _labelsOverride ?? SpeculativeDecodingLabels.ResolveCached(ArcLocalization.ResolveManager(this));
    private ArcMotionLevel EffectiveMotionLevel => MotionLevelOverride ?? ArcThemeManager.Peek().MotionLevel;
    private bool IsTravelEnabled => EffectiveMotionLevel == ArcMotionLevel.Full;
    private double EffectiveDraftCost => double.IsFinite(DraftCost) ? Math.Clamp(DraftCost, 0.0, 1.0) : 0.1;
    private double EffectivePassSeconds => Math.Clamp(PassDuration.TotalSeconds, 0.05, 10.0);
    private double EffectiveSpeed => double.IsFinite(Speed) ? Math.Clamp(Speed, 0.05, 4.0) : 1.0;
    private SpeculativeDecodingStatus NormalizedStatus => Status is SpeculativeDecodingStatus.Loading or SpeculativeDecodingStatus.Error ? Status : SpeculativeDecodingStatus.Ready;
    private bool IsReady => NormalizedStatus == SpeculativeDecodingStatus.Ready;
    private bool ShowsSlots => !IsReady || (_storyTime <= 0.0 && !_isPlaying && !_isFinished);

    private int CurrentDraftLength() => Math.Clamp(_draftLengthState.Peek() ?? DraftLength, MinDraftLength, MaxDraftLength);
    private bool CurrentComparing() => _comparingState.Peek() ?? IsComparing;
    private bool CurrentNarrow() => _narrowState.Peek() ?? (CardWidthHint is { } h && h < NarrowWidth);

    /// <summary>Starts or resumes playback (restarts from 0 if already finished).</summary>
    public void Play()
    {
        EnsurePlan();
        if (!IsReady)
        {
            _autoPlayPending = true;
            return;
        }
        if (_plan.Rounds.Count == 0)
        {
            return;
        }
        if (_isFinished)
        {
            RestartInternal(fromPlay: true);
            return;
        }
        _isPlaying = true;
        SyncPlayButton();
        LastAnnouncement = EffectiveLabels.Playing;
        UpdateScene(animate: true);
        EnsureTickScheduled();
    }

    /// <summary>Pauses playback at the current story time.</summary>
    public void Pause()
    {
        _isPlaying = false;
        SyncPlayButton();
        LastAnnouncement = EffectiveLabels.Paused;
        UpdateScene(animate: true);
        InvalidateSurfaces();
    }

    /// <summary>Toggles between Play and Pause.</summary>
    public void TogglePlay()
    {
        if (_isPlaying) Pause();
        else Play();
    }

    /// <summary>
    /// Steps cleanly forward through the speculative rounds (draft/verify verdicts -> round settle -> next round -> summary)
    /// while pausing playback, ideal for close inspection of rejections, replacements, and bonus tokens.
    /// </summary>
    public void Step()
    {
        EnsurePlan();
        if (!IsReady || _plan.Rounds.Count == 0)
        {
            return;
        }
        _isPlaying = false;
        SyncPlayButton();

        double length = StoryLength();
        if (_isFinished || _storyTime >= length - 1e-6)
        {
            _storyTime = 0.0;
            _isFinished = false;
            _finishedWall = double.NaN;
            _mainDoneFired = false;
            _compareAnnounced = false;
        }

        // Advance to the next meaningful checkpoint: round verdict reveal, round settle, MainEnd, or CompareEnd.
        double next = length;
        for (int r = 0; r < _timeline.Count; r++)
        {
            double verdictReady = Math.Min(_timeline.Settle(r) - 0.04, _timeline.LastVerdict(r) + 0.14);
            if (verdictReady > _storyTime + 0.02)
            {
                next = verdictReady;
                break;
            }
            double settle = _timeline.Settle(r) + 0.02;
            if (settle > _storyTime + 0.02)
            {
                next = settle;
                break;
            }
        }
        if (_timeline.MainEnd > _storyTime + 0.02 && _timeline.MainEnd < next)
        {
            next = _timeline.MainEnd;
        }

        AdvanceTo(next, fireCompletion: true, snapMotion: false);
        EnsureTickScheduled();
    }

    /// <summary>Restarts the run from story time 0 and begins playing.</summary>
    public void Restart()
    {
        EnsurePlan();
        if (!IsReady || _plan.Rounds.Count == 0)
        {
            return;
        }
        RestartInternal(fromPlay: false);
    }

    /// <summary>Sets the draft length (2..8), replans, and optionally restarts playback from 0.</summary>
    public void SetDraftLength(int length, bool playFromStart = true)
    {
        int clamped = Math.Clamp(length, MinDraftLength, MaxDraftLength);
        if (CurrentDraftLength() == clamped)
        {
            return;
        }
        _draftLengthState.Value = clamped;
        OnDataChanged(play: playFromStart && IsReady ? true : null);
        if (_plannedStats is { } stats)
        {
            LastAnnouncement = EffectiveLabels.DraftLengthChanged(
                clamped,
                (int)Math.Round(stats.Acceptance * 100.0, MidpointRounding.AwayFromZero),
                Math.Round(stats.Speedup, 1, MidpointRounding.AwayFromZero));
        }
        OnDraftLengthChanged?.Invoke(clamped);
    }

    /// <summary>Turns the target-only comparison line on or off without restarting the run.</summary>
    public void SetComparing(bool comparing)
    {
        if (CurrentComparing() == comparing)
        {
            return;
        }
        _comparingState.Value = comparing;
        ApplyComparingChange(comparing, announce: true);
        OnComparingChanged?.Invoke(comparing);
    }

    /// <summary>Seeks directly to <paramref name="seconds"/> in story time (used by deterministic tests and visual captures).</summary>
    public void SeekStoryTime(double seconds, bool snapMotion = true)
    {
        EnsurePlan();
        double length = StoryLength();
        double clamped = Math.Clamp(seconds, 0.0, length + EndTail);
        _storyTime = Math.Min(clamped, length);
        _isFinished = _storyTime >= length - 1e-9 && length > 0.0;
        if (_isFinished)
        {
            _finishedWall = _wallTime - Math.Max(0.0, clamped - length);
        }
        else
        {
            _finishedWall = double.NaN;
        }
        if (snapMotion)
        {
            _compareOpen = _compareTarget;
            _compareVelocity = 0.0;
            _stageOpacity = _stageOpacityTarget;
        }
        _statusKind = StatusKind.None;
        _statsShown = -2;
        UpdateScene(animate: !snapMotion);
        SyncPlayButton();
        SyncMeasuredDimensions();
        InvalidateSurfaces();
    }

    // ------------------------------------------------------------------ Lifecycle

    protected override void OnMount()
    {
        _lastMotionLevel = EffectiveMotionLevel;
        _lastPropDraftLength = DraftLength;
        _lastPropComparing = IsComparing;
        _lastPropStatus = Status;
        _lastPropErrorText = ErrorText;

        _compareTarget = CurrentComparing() ? 1.0 : 0.0;
        _compareOpen = _compareTarget;
        _compareVelocity = 0.0;
        _stageOpacityTarget = IsReady ? 1.0 : 0.5;
        _stageOpacity = _stageOpacityTarget;

        EnsurePlan();
        SyncStageStatic(animateLabel: false);
        _statusKind = StatusKind.None;
        _statsShown = -2;

        // Official OpensFinishedWhenReduced => false: under Reduced/Off motion wait in Ready state for Play.
        if (AutoPlay && IsTravelEnabled)
        {
            if (IsReady && _plan.Rounds.Count > 0)
            {
                _isPlaying = true;
            }
            else if (!IsReady)
            {
                _autoPlayPending = true;
                _isPlaying = false;
            }
        }
        else
        {
            _isPlaying = false;
        }

        _mountedInitialized = true;
        SyncPlayButton();
        UpdateScene(animate: false);
        EnsureTickScheduled();
        QueueSizeSync();

        if (!_readyFired)
        {
            _readyFired = true;
            OnReady?.Invoke(this);
        }
    }

    protected override void OnUnmount()
    {
        StopTimer();
        _hasClockNow = false;
    }

    private void SyncExternalProps()
    {
        if (!_mountedInitialized)
        {
            return;
        }

        bool needScene = false;

        if (DraftLength != _lastPropDraftLength)
        {
            _lastPropDraftLength = DraftLength;
            int clamped = Math.Clamp(DraftLength, MinDraftLength, MaxDraftLength);
            if (CurrentDraftLength() != clamped)
            {
                _draftLengthState.Value = clamped;
                OnDataChanged(play: null);
                needScene = true;
            }
        }

        if (_lastPropComparing != IsComparing)
        {
            _lastPropComparing = IsComparing;
            if (CurrentComparing() != IsComparing)
            {
                _comparingState.Value = IsComparing;
                ApplyComparingChange(IsComparing, announce: false);
                needScene = true;
            }
        }

        if (_lastPropStatus != Status || _lastPropErrorText != ErrorText)
        {
            _lastPropStatus = Status;
            _lastPropErrorText = ErrorText;
            OnStatusChanged();
            needScene = true;
        }

        var motion = EffectiveMotionLevel;
        if (motion != _lastMotionLevel)
        {
            _lastMotionLevel = motion;
            needScene = true;
        }

        if (EnsurePlan())
        {
            OnPlanRebuilt(play: _isPlaying);
            needScene = true;
        }

        SyncStageStatic(animateLabel: true);

        if (needScene)
        {
            UpdateScene(animate: true);
            EnsureTickScheduled();
            InvalidateSurfaces();
        }
    }

    // ------------------------------------------------------------------ Plan & Story Engine

    private bool EnsurePlan()
    {
        var rounds = EffectiveRounds();
        var tokens = rounds.Count > 0 ? Array.Empty<DecodeToken>() : EffectiveTokens();
        int draftLen = CurrentDraftLength();
        string sig = BuildSignature(tokens, rounds, draftLen);
        if (sig == _planSignature && _timeline is not null)
        {
            return false;
        }

        _planSignature = sig;
        _plan = rounds.Count > 0
            ? DecodePlanner.Replay(rounds)
            : DecodePlanner.Simulate(tokens, draftLen, Seed, DefaultEase);
        _timeline = new DecodeTimeline(_plan, EffectiveDraftCost, EffectivePassSeconds);
        _plannedStats = _plan.Total(EffectiveDraftCost);
        _isReplay = rounds.Count > 0;
        _statsShown = -2;
        _statusKind = StatusKind.None;

        SyncStageStatic(animateLabel: false);
        QueueSizeSync();
        return true;
    }

    private IReadOnlyList<DecodeRound> EffectiveRounds()
        => Rounds is { Count: > 0 } r ? r : Array.Empty<DecodeRound>();

    private IReadOnlyList<DecodeToken> EffectiveTokens()
        => Tokens is { Count: > 0 } t ? t : SpeculativeDecodingSamples.Tokens;

    private string BuildSignature(IReadOnlyList<DecodeToken> tokens, IReadOnlyList<DecodeRound> rounds, int draftLen)
    {
        var sb = new StringBuilder(128);
        sb.Append(EffectiveDraftCost.ToString("R", CultureInfo.InvariantCulture))
            .Append('|')
            .Append(EffectivePassSeconds.ToString("R", CultureInfo.InvariantCulture))
            .Append('|');
        if (rounds.Count > 0)
        {
            sb.Append("R|");
            foreach (var round in rounds)
            {
                sb.Append('\u0002').Append(round.Accepted).Append('\u0001').Append(round.TargetToken);
                foreach (string d in round.Drafts)
                {
                    sb.Append('\u0001').Append(d);
                }
            }
            return sb.ToString();
        }
        sb.Append("S|").Append(draftLen).Append('|').Append(Seed);
        foreach (var token in tokens)
        {
            sb.Append('\u0002')
                .Append(token.Text)
                .Append('\u0001')
                .Append(token.Ease?.ToString("R", CultureInfo.InvariantCulture))
                .Append('\u0001')
                .Append(token.Miss);
        }
        return sb.ToString();
    }

    private void OnDataChanged(bool? play)
    {
        if (!EnsurePlan())
        {
            return;
        }
        OnPlanRebuilt(play ?? _isPlaying);
    }

    private void OnPlanRebuilt(bool play)
    {
        _storyTime = 0.0;
        _isFinished = false;
        _finishedWall = double.NaN;
        _mainDoneFired = false;
        _compareAnnounced = false;
        _isPlaying = play && IsReady && _plan.Rounds.Count > 0;
        SyncPlayButton();
        UpdateScene(animate: true);
        EnsureTickScheduled();
        InvalidateSurfaces();
    }

    private void RestartInternal(bool fromPlay)
    {
        if (_storyTime > 0.0)
        {
            _stageRenderer.BeginRestartFade(_storyTime, _wallTime);
        }
        _storyTime = 0.0;
        _isFinished = false;
        _finishedWall = double.NaN;
        _mainDoneFired = false;
        _compareAnnounced = false;
        _isPlaying = true;
        _statsShown = -2;
        _statusKind = StatusKind.None;
        SyncPlayButton();
        LastAnnouncement = fromPlay ? EffectiveLabels.PlayingFromStart : EffectiveLabels.Restarted;
        UpdateScene(animate: true);
        EnsureTickScheduled();
        InvalidateSurfaces();
    }

    private void ApplyComparingChange(bool comparing, bool announce)
    {
        _compareTarget = comparing ? 1.0 : 0.0;
        if (!IsTravelEnabled)
        {
            _compareOpen = _compareTarget;
            _compareVelocity = 0.0;
        }
        _stageRenderer.Wall = _wallTime;
        _stageRenderer.SetCompareLabel(comparing, animate: IsTravelEnabled);
        _compareAnnounced = false;

        double length = StoryLength();
        if (_isFinished && comparing && DrawnTime() < length)
        {
            // Speculative line finished, but target-only has not: resume seamlessly from the current moment on screen.
            _storyTime = DrawnTime();
            _isFinished = false;
            _finishedWall = double.NaN;
            _isPlaying = IsReady;
            SyncPlayButton();
        }
        else if (!_isFinished && _storyTime >= length && length > 0.0)
        {
            _storyTime = length;
            FinishStory();
        }

        if (announce)
        {
            LastAnnouncement = comparing ? EffectiveLabels.CompareOn : EffectiveLabels.CompareOff;
        }

        _statusKind = StatusKind.None;
        UpdateScene(animate: true);
        QueueSizeSync();
        EnsureTickScheduled();
        InvalidateSurfaces();
    }

    private void OnStatusChanged()
    {
        _stageOpacityTarget = IsReady ? 1.0 : 0.5;
        if (!IsTravelEnabled)
        {
            _stageOpacity = _stageOpacityTarget;
        }
        if (!IsReady && _isPlaying)
        {
            _autoPlayPending = true;
            _isPlaying = false;
            SyncPlayButton();
        }
        else if (IsReady && _autoPlayPending)
        {
            _autoPlayPending = false;
            if (AutoPlay && IsTravelEnabled && _plan.Rounds.Count > 0)
            {
                _isPlaying = true;
                SyncPlayButton();
            }
        }
        _statusKind = StatusKind.None;
        _statsShown = -2;
        UpdateScene(animate: true);
        EnsureTickScheduled();
        InvalidateSurfaces();
    }

    private double StoryLength()
        => CurrentComparing()
            ? Math.Max(_timeline.MainEnd, _timeline.CompareEnd)
            : _timeline.MainEnd;

    private double DrawnTime()
    {
        if (!_isFinished || double.IsNaN(_finishedWall))
        {
            return _storyTime;
        }
        return _storyTime + Math.Clamp(_wallTime - _finishedWall, 0.0, EndTail) * EffectiveSpeed;
    }

    private void AdvanceTo(double nextStoryTime, bool fireCompletion, bool snapMotion)
    {
        double length = StoryLength();
        double prev = _storyTime;
        _storyTime = Math.Clamp(nextStoryTime, 0.0, length);

        if (fireCompletion && !_mainDoneFired && _timeline.Count > 0 && prev < _timeline.MainEnd && _storyTime >= _timeline.MainEnd)
        {
            _mainDoneFired = true;
            if (_plan.Total(EffectiveDraftCost) is { } stats)
            {
                LastAnnouncement = EffectiveLabels.Finished(stats.Tokens, stats.Passes, Math.Round(stats.Speedup, 1));
                OnRunCompleted?.Invoke(stats);
                OnCompleted?.Invoke(stats.Tokens, stats.Passes, stats.Speedup);
            }
        }

        if (_storyTime >= length - 1e-9 && length > 0.0 && !_isFinished)
        {
            FinishStory();
        }

        UpdateScene(animate: !snapMotion);
        InvalidateSurfaces();
    }

    private void FinishStory()
    {
        _isFinished = true;
        _isPlaying = false;
        _finishedWall = _wallTime;
        SyncPlayButton();
    }

    private void SyncPlayButton()
    {
        if (_playingButtonState.Peek() != _isPlaying)
        {
            _playingButtonState.Value = _isPlaying;
        }
    }

    private void SyncStageStatic(bool animateLabel)
    {
        _stageRenderer.SetLanes(DraftLabel, DraftDetail, TargetLabel, TargetDetail);
        _stageRenderer.Labels = EffectiveLabels;
        _stageRenderer.Timeline = _timeline;
        _stageRenderer.SlotCount = _isReplay ? _plan.Width : CurrentDraftLength();
        _stageRenderer.IsNarrow = CurrentNarrow();
        _stageRenderer.SetCompareLabel(CurrentComparing(), animate: animateLabel && IsTravelEnabled);
    }

    private void UpdateScene(bool animate)
    {
        bool slots = ShowsSlots;
        double t = _storyTime;
        bool travel = IsTravelEnabled;

        _stageRenderer.ShowsSlots = slots;
        _stageRenderer.IsTravel = travel;
        _stageRenderer.Wall = _wallTime;
        _stageRenderer.Time = DrawnTime();
        _stageRenderer.CompareOpen = _compareOpen;
        _stageRenderer.StageOpacity = _stageOpacity;

        UpdateStatusLine(t, slots, animate && travel);
        UpdateStats(t, slots, animate && travel);

        int count = _plan.Tokens.Count;
        if (CurrentComparing() && !slots && !_compareAnnounced && count > 0 && t >= _timeline.CompareEnd)
        {
            _compareAnnounced = true;
            LastAnnouncement = EffectiveLabels.TargetOnlyFinished(count);
        }
    }

    private void UpdateStatusLine(double t, bool slots, bool animate)
    {
        StatusKind kind;
        int a = 0;
        int b = 0;
        var status = NormalizedStatus;

        if (status == SpeculativeDecodingStatus.Loading)
        {
            kind = StatusKind.Loading;
        }
        else if (status == SpeculativeDecodingStatus.Error)
        {
            kind = StatusKind.Error;
        }
        else if (slots || _timeline.Count == 0)
        {
            kind = StatusKind.Ready;
            a = _isReplay ? _plan.Width : CurrentDraftLength();
        }
        else if (t >= _timeline.MainEnd)
        {
            a = _plan.Passes;
            b = _plan.Tokens.Count;
            kind = !CurrentComparing()
                ? StatusKind.Done
                : t >= _timeline.CompareEnd
                    ? StatusKind.CompareDone
                    : StatusKind.SpeculationDone;
        }
        else
        {
            int r = Math.Max(0, _timeline.RoundAt(t));
            var round = _plan.Rounds[r];
            a = round.Accepted;
            b = round.Count;
            if (round.Count == 0)
            {
                kind = StatusKind.LastToken;
            }
            else if (t < _timeline.VerifyStart(r))
            {
                kind = StatusKind.Drafting;
            }
            else if (t < _timeline.Settle(r))
            {
                kind = StatusKind.Verifying;
            }
            else
            {
                kind = round.IsBonus
                    ? StatusKind.AllKept
                    : round.Accepted == 0
                        ? StatusKind.FirstMissed
                        : StatusKind.Kept;
            }
        }

        if (kind == _statusKind && a == _statusA && b == _statusB)
        {
            return;
        }

        _statusKind = kind;
        _statusA = a;
        _statusB = b;

        var labels = EffectiveLabels;
        var (text, icon, tone, busy) = kind switch
        {
            StatusKind.Loading => (labels.Loading, SpeculativeDecodingStatusIcon.Spinner, SpeculativeDecodingStatusTone.Neutral, true),
            StatusKind.Error => (string.IsNullOrEmpty(ErrorText) ? labels.Error : ErrorText!, SpeculativeDecodingStatusIcon.Alert, SpeculativeDecodingStatusTone.Danger, false),
            StatusKind.Ready => (labels.Ready(a), SpeculativeDecodingStatusIcon.None, SpeculativeDecodingStatusTone.Neutral, false),
            StatusKind.Drafting => (labels.Drafting(b), SpeculativeDecodingStatusIcon.None, SpeculativeDecodingStatusTone.Neutral, false),
            StatusKind.Verifying => (labels.Verifying(b), SpeculativeDecodingStatusIcon.None, SpeculativeDecodingStatusTone.Neutral, false),
            StatusKind.LastToken => (labels.LastToken, SpeculativeDecodingStatusIcon.None, SpeculativeDecodingStatusTone.Neutral, false),
            StatusKind.Kept => (labels.Kept(a, b), SpeculativeDecodingStatusIcon.None, SpeculativeDecodingStatusTone.Neutral, false),
            StatusKind.FirstMissed => (labels.FirstMissed, SpeculativeDecodingStatusIcon.None, SpeculativeDecodingStatusTone.Neutral, false),
            StatusKind.AllKept => (labels.AllKept(b), SpeculativeDecodingStatusIcon.None, SpeculativeDecodingStatusTone.Neutral, false),
            StatusKind.Done => (labels.Done(a), SpeculativeDecodingStatusIcon.Check, SpeculativeDecodingStatusTone.Success, false),
            StatusKind.SpeculationDone => (labels.SpeculationDone(a), SpeculativeDecodingStatusIcon.Check, SpeculativeDecodingStatusTone.Success, false),
            _ => (labels.CompareDone(a, b), SpeculativeDecodingStatusIcon.Check, SpeculativeDecodingStatusTone.Success, false),
        };

        _statusRenderer.Show(text, icon, tone, busy, _wallTime, animate);
    }

    private void UpdateStats(double t, bool slots, bool animate)
    {
        int settled = slots ? 0 : _timeline.SettledAt(t);
        if (settled == _statsShown)
        {
            return;
        }
        _statsShown = settled;
        _stats = _plan.StatsAfter(settled, EffectiveDraftCost);
        _stageRenderer.SetStats(_stats, _wallTime, animate);
    }

    // ------------------------------------------------------------------ Frame Clock (Zero Per-Frame DOM Rebuilds)

    private bool NeedsTick()
    {
        if (_isPlaying && !_isFinished) return true;
        if (_isFinished && !double.IsNaN(_finishedWall) && _wallTime - _finishedWall < EndTail) return true;
        if (Math.Abs(_compareOpen - _compareTarget) > 0.002 || Math.Abs(_compareVelocity) > 0.01) return true;
        if (Math.Abs(_stageOpacity - _stageOpacityTarget) > 0.002) return true;
        if (_statusRenderer.IsAnimating(_wallTime, IsTravelEnabled)) return true;
        if (_stageRenderer.HasActiveWallAnimations(_wallTime)) return true;
        return false;
    }

    private Action? _onTickAction;
    private Action? _onSizeSyncAction;

    private void EnsureTickScheduled()
    {
        if (_timer is not null || !IsMounted || Root?.Clock is null || !NeedsTick())
        {
            return;
        }
        _lastClockNow = Root.Clock.Now;
        _hasClockNow = true;
        _onTickAction ??= OnTick;
        _timer = Root.Clock.Schedule(s_frameStep, _onTickAction);
    }

    private void StopTimer()
    {
        _viewport?.Cancel();
        _timer?.Dispose();
        _timer = null;
    }

    private void OnTick()
    {
        _timer = null;
        if (!IsMounted) return;

        if (DemoViewport.Enabled && (_viewport ??= new(_rootRef, EnsureTickScheduled)).WaitIfHidden(Root))
            return;

        double dt = s_frameStep.TotalSeconds;
        if (Root?.Clock is { } clock)
        {
            var now = clock.Now;
            if (_hasClockNow)
            {
                double delta = (now - _lastClockNow).TotalSeconds;
                if (delta > 0.0 && delta < 0.25)
                {
                    dt = delta;
                }
            }
            _lastClockNow = now;
            _hasClockNow = true;
        }

        _wallTime += dt;

        // Step compare spring (ArcMotionPresets.Smooth)
        if (IsTravelEnabled)
        {
            ArcSpecialParts.StepSpring(ref _compareOpen, ref _compareVelocity, _compareTarget, dt, in ArcMotionPresets.Smooth);
        }
        else
        {
            _compareOpen = _compareTarget;
            _compareVelocity = 0.0;
        }

        // Step stage opacity transition (240ms Standard full, 120ms reduced)
        if (Math.Abs(_stageOpacity - _stageOpacityTarget) > 0.002)
        {
            double dur = IsTravelEnabled ? 0.24 : 0.12;
            double step = dt / dur;
            _stageOpacity = _stageOpacity < _stageOpacityTarget
                ? Math.Min(_stageOpacityTarget, _stageOpacity + step)
                : Math.Max(_stageOpacityTarget, _stageOpacity - step);
        }
        else
        {
            _stageOpacity = _stageOpacityTarget;
        }

        if (_isPlaying && !_isFinished)
        {
            AdvanceTo(_storyTime + dt * EffectiveSpeed, fireCompletion: true, snapMotion: false);
        }
        else
        {
            UpdateScene(animate: true);
            InvalidateSurfaces();
        }

        if (NeedsTick())
        {
            _timer = Root?.Clock?.Schedule(s_frameStep, OnTick);
        }
    }

    private void InvalidateSurfaces()
    {
        (_stageSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        (_statusSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
    }

    // ------------------------------------------------------------------ Responsive Narrow & Height Sync (Discrete Only)

    private void QueueSizeSync()
    {
        if (_sizeSyncQueued || !IsMounted || Root?.Clock is null)
        {
            return;
        }
        _sizeSyncQueued = true;
        _onSizeSyncAction ??= OnSizeSyncTimer;
        Root.Clock.Schedule(TimeSpan.FromMilliseconds(1), _onSizeSyncAction);
    }

    private void OnSizeSyncTimer()
    {
        _sizeSyncQueued = false;
        if (!IsMounted) return;
        SyncMeasuredDimensions();
    }

    private void SyncMeasuredDimensions()
    {
        bool changed = false;
        if (_rootRef.Current is { } rootEl)
        {
            float cardW = rootEl.GetBoundingClientRect().Width;
            if (cardW > 20f)
            {
                bool narrow = cardW < NarrowWidth;
                if (CurrentNarrow() != narrow)
                {
                    _narrowState.Value = narrow;
                    _stageRenderer.IsNarrow = narrow;
                    changed = true;
                }
            }
        }

        float surfaceW = _lastMeasuredSurfaceWidth;
        if (_stageSurfaceRef.Current is { } stageEl)
        {
            float sw = stageEl.GetBoundingClientRect().Width;
            if (sw > 20f) surfaceW = sw;
        }
        if (surfaceW <= 20f)
        {
            float hintCard = CardWidthHint ?? 720f;
            float inset = CurrentNarrow() ? 32f : 48f;
            surfaceW = MathF.Max(180f, hintCard - inset);
        }

        float desiredH = _lastTextEngine is not null
            ? _stageRenderer.ComputeReservedHeight(_lastTextEngine, surfaceW, CurrentComparing())
            : _stageRenderer.EstimateHeight(surfaceW, CurrentComparing());

        float prevH = _stageHeightState.Peek() ?? 0f;
        if (MathF.Abs(desiredH - prevH) > 1.5f)
        {
            _stageHeightState.Value = desiredH;
            changed = true;
        }

        if (changed)
        {
            InvalidateSurfaces();
        }
    }

    // ------------------------------------------------------------------ Build (Static Chrome + 2 DrawingSurfaces)

    protected override Node Build()
    {
        _ = _chromeRevision.Value;
        _ = _labelsOverride is null ? SpeculativeDecodingLabels.ResolveCached(ArcLocalization.ResolveManager(this)) : null;
        SyncExternalProps();
        EnsurePlan();
        _stageRenderer.Labels = EffectiveLabels;

        int draftLen = _draftLengthState.Value ?? Math.Clamp(DraftLength, MinDraftLength, MaxDraftLength);
        bool comparing = _comparingState.Value ?? IsComparing;
        bool isPlaying = _playingButtonState.Value;
        bool isNarrow = _narrowState.Value ?? (CardWidthHint is { } h && h < NarrowWidth);

        var labels = EffectiveLabels;
        bool isReady = IsReady;
        bool playable = isReady && _plan.Rounds.Count > 0;
        bool showRetry = NormalizedStatus == SpeculativeDecodingStatus.Error && OnRetryRequested is not null;

        float surfaceHintW = MathF.Max(180f, (CardWidthHint ?? 720f) - (isNarrow ? 32f : 48f));
        float stageHeight = _stageHeightState.Value ?? (
            _lastTextEngine is not null
                ? _stageRenderer.ComputeReservedHeight(_lastTextEngine, surfaceHintW, comparing)
                : _stageRenderer.EstimateHeight(surfaceHintW, comparing));

        float statusHeight = isNarrow ? 39.2f : 20f;

        var statusSurface = new DrawingSurface(ctx =>
        {
            _lastTextEngine = ctx.TextEngine;
            _statusRenderer.Render(
                ctx.DrawingContext,
                ctx.TextEngine,
                ctx.ContentBox,
                ArcThemeManager.Tokens,
                _wallTime,
                IsTravelEnabled,
                CurrentNarrow());
        })
        {
            Ref = _statusSurfaceRef,
            Width = surfaceHintW,
            Height = statusHeight,
            Style = FormattableString.Invariant($"width:100%;height:{statusHeight:0.#}px;"),
            Class = "block",
            ClipToBounds = false,
        };
        statusSurface.Attributes["data-slot"] = "arc-speculative-decoding-status";

        var actions = new NodeList(4);
        if (showRetry)
        {
            var retryBtn = new UIButton
            {
                Class = "inline-flex items-center justify-center rounded-control border border-border bg-surface px-3 text-[13px] font-medium text-foreground " +
                        "hover:bg-surface-muted transition-colors cursor-pointer select-none outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                Style = "height:32px;",
                OnClick = _ => OnRetryRequested?.Invoke(),
                Children = [new UIText(labels.Retry)],
            };
            retryBtn.Attributes["type"] = "button";
            retryBtn.Attributes["data-slot"] = "arc-speculative-decoding-retry";
            actions.Add(retryBtn);
        }

        if (AreControlsVisible)
        {
            actions.Add(MakeIconButton(
                isPlaying ? ArcIcons.Pause : ArcIcons.Play,
                isPlaying ? "Pause" : "Play",
                "arc-speculative-decoding-play",
                disabled: !playable,
                TogglePlay));
            actions.Add(MakeIconButton(
                ArcIcons.ChevronRight,
                "Step",
                "arc-speculative-decoding-step",
                disabled: !playable,
                Step));
            actions.Add(MakeIconButton(
                ArcIcons.RotateCcw,
                "Restart",
                "arc-speculative-decoding-restart",
                disabled: !playable,
                Restart));
        }

        var header = new Div
        {
            Class = "flex items-start justify-between",
            Style = "gap:16px;",
            Children =
            [
                new Div
                {
                    Class = "flex min-w-0 flex-1 flex-col",
                    Style = "gap:2px;",
                    Children =
                    [
                        new UIText(Title)
                        {
                            Class = "truncate font-medium text-foreground",
                            Style = "font-size:16px;line-height:21.6px;",
                        },
                        statusSurface,
                    ],
                },
                new Div
                {
                    Class = "flex shrink-0 items-center",
                    Style = "gap:8px;",
                    Children = actions,
                },
            ],
        };

        var stageSurface = new DrawingSurface(ctx =>
        {
            _lastTextEngine = ctx.TextEngine;
            bool widthChanged = MathF.Abs(ctx.ContentBox.Width - _lastMeasuredSurfaceWidth) > 1.5f;
            if (widthChanged && ctx.ContentBox.Width > 20f)
            {
                _lastMeasuredSurfaceWidth = ctx.ContentBox.Width;
                QueueSizeSync();
            }
            _stageRenderer.Render(ctx.DrawingContext, ctx.TextEngine, ctx.ContentBox, ArcThemeManager.Tokens);
        })
        {
            Ref = _stageSurfaceRef,
            Width = surfaceHintW,
            Height = stageHeight,
            Style = FormattableString.Invariant($"width:100%;height:{stageHeight:0.#}px;"),
            Class = "block",
            ClipToBounds = false,
        };
        stageSurface.Attributes["data-slot"] = "arc-speculative-decoding-stage";

        // Bottom controls row: Draft length slider (hidden when replaying recorded rounds) + Compare switch
        var controlsChildren = new NodeList(2);
        if (!_isReplay)
        {
            var slider = new ArcSlider
            {
                Min = MinDraftLength,
                Max = MaxDraftLength,
                Step = 1,
                Value = draftLen,
                Disabled = !isReady,
                ValueChanged = v => SetDraftLength((int)Math.Round(v), playFromStart: true),
            };

            var sliderBlock = new Div
            {
                Class = isNarrow ? "flex w-full flex-col gap-1.5" : "flex flex-1 flex-col gap-1.5",
                Style = isNarrow ? "min-width:0;" : "max-width:320px;min-width:160px;",
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center justify-between gap-2",
                        Children =
                        [
                            new UIText(labels.DraftLength)
                            {
                                Class = isReady ? "text-sm font-medium text-foreground" : "text-sm font-medium text-muted",
                            },
                            new UIText(labels.DraftLengthValue(draftLen))
                            {
                                Class = "text-xs text-muted tabular-nums",
                            },
                        ],
                    },
                    slider,
                ],
            };
            sliderBlock.Attributes["data-slot"] = "arc-speculative-decoding-draft-slider";
            controlsChildren.Add(sliderBlock);
        }

        var compareSwitch = new ArcSwitch
        {
            Label = labels.Compare,
            Checked = comparing,
            Disabled = !isReady,
            CheckedChanged = SetComparing,
            Class = isNarrow ? "self-start" : "shrink-0",
        };
        var compareWrap = new Div
        {
            Class = isNarrow ? "flex items-center self-start" : "flex shrink-0 items-center",
            Children = [compareSwitch],
        };
        compareWrap.Attributes["data-slot"] = "arc-speculative-decoding-compare";
        controlsChildren.Add(compareWrap);

        var controlsRow = new Div
        {
            Class = isNarrow
                ? "flex flex-col items-stretch"
                : _isReplay
                    ? "flex items-center justify-end"
                    : "flex items-end justify-between",
            Style = isNarrow ? "gap:12px;" : "gap:24px;",
            Children = controlsChildren,
        };

        var root = new Div
        {
            Ref = _rootRef,
            Style = isNarrow ? "padding:16px;gap:16px;" : "padding:24px;gap:20px;",
            Children =
            [
                header,
                new Div
                {
                    Class = "flex flex-col",
                    Style = "gap:16px;",
                    Children =
                    [
                        stageSurface,
                        controlsRow,
                    ],
                },
            ],
        };

        return ArcSpecialParts.Style(
            root,
            "arc-speculative-decoding",
            "flex flex-col rounded-surface border border-border bg-surface text-foreground",
            Class,
            Rest);
    }

    private static UIButton MakeIconButton(
        AwAUI.Svg.SvgDocument icon,
        string ariaLabel,
        string slot,
        bool disabled,
        Action onClick)
    {
        var btn = new UIButton
        {
            AriaLabel = ariaLabel,
            Disabled = disabled,
            Class = "inline-flex items-center justify-center rounded-pill border border-border bg-surface text-foreground " +
                    "hover:bg-surface-muted transition-colors cursor-pointer select-none outline-none " +
                    "focus-visible:ring-2 focus-visible:ring-focus-ring disabled:pointer-events-none disabled:opacity-50",
            Style = "width:36px;height:36px;min-width:36px;padding:0;",
            OnClick = _ => onClick(),
            Children = [ArcSpecialParts.Glyph(icon, "size-4 shrink-0 pointer-events-none")],
        };
        btn.Attributes["type"] = "button";
        btn.Attributes["data-slot"] = slot;
        btn.Attributes["title"] = ariaLabel;
        return btn;
    }
}
