using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Localization;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special;

/// <summary>
/// Animated explainer of a sparse Mixture-of-Experts layer ported 1:1 from official <c>TKCode.Arc</c>.
/// Tokens enter one at a time; a router scores every expert with animated bars and percentages; packets with
/// two-part arc-length trails travel to the Top-K experts (stopping 5 px short of full experts); active tiles
/// light in first/second choice colors and roll their counters; outputs curve along cubic Béziers to a merge
/// joint and slide into the output chip. Hovering or pinning any token or expert holds the story on its route
/// or load. Rendered natively via <see cref="DrawingSurface"/> + <see cref="DrawingSurfaceElement.InvalidatePaint"/>
/// with zero per-frame DOM rebuilds.
/// </summary>
public sealed partial class MixtureOfExperts : Component
{
    public const double WideMinCardWidth = 568.0;
    public const double CompactMaxCardWidth = 480.0;
    internal const double HoverGrace = 0.06;

    private static readonly TimeSpan s_frameStep = TimeSpan.FromMilliseconds(16);

    private readonly Ref<Element> _stageRef = new();
    private readonly Ref<Element> _sequenceRef = new();
    private readonly Ref<Element> _footerRef = new();
    private readonly Ref<Element> _paramsRef = new();

    private readonly MixtureOfExpertsVisualEngine _engine = new();

    // Discrete UI chrome state (never mutated during Build() or per-frame ticks!)
    private readonly State<int?> _topKOverride = new((int?)null);
    private readonly State<int> _playButtonMode = new(1); // 0 = Play, 1 = Pause, 2 = Replay
    private readonly State<bool?> _narrowOverride = new((bool?)null);
    private readonly State<bool?> _compactOverride = new((bool?)null);
    private readonly State<float?> _sequenceHeightOverride = new((float?)null);
    private readonly State<float?> _footerHeightOverride = new((float?)null);
    private bool _buildInitialized;

    // Core data & routing plan
    private IReadOnlyList<MixtureOfExpertsExpert> _effectiveExperts = MixtureOfExpertsSamples.CreateExperts();
    private IReadOnlyList<MixtureOfExpertsToken> _effectiveTokens = MixtureOfExpertsSamples.CreateTokens();
    private MixtureOfExpertsPlan _plan = MixtureOfExpertsPlanner.Plan(MixtureOfExpertsSamples.CreateTokens(), 8, 2, 1.0);
    private int _planVersion;
    private int _dataSignature;
    private int _appliedTopKProp = -1;
    private double _appliedCapacityProp = double.NaN;
    private MixtureOfExpertsParameters? _appliedParamsProp;
    private double _appliedTotalBProp = double.NaN;
    private ArcMotionLevel _appliedMotionLevel = ArcMotionLevel.Full;

    // Story & wall clocks (seconds)
    private double _wallTime;
    private double _storyTime;
    private double _storyLength;
    private double _loopWait = -1.0;
    private bool _reducedRun;
    private bool _isPlaying;
    private bool _isFinished;
    private bool _sceneApplied;
    private int _nextRouted;
    private int _runs;

    // Inspection state
    private MixtureOfExpertsInspectKind _hoverKind;
    private int _hoverIndex = -1;
    private double _hoverReleaseAt = -1.0;
    private MixtureOfExpertsInspectKind _pinKind;
    private int _pinIndex = -1;
    private bool _resumeOnUnpin;
    private MixtureOfExpertsInspectKind _inspectKind;
    private int _inspectIndex = -1;

    private (int Token, MixtureOfExpertsPhase Phase, MixtureOfExpertsInspectKind Kind, int Index, int Plan) _sceneKey =
        (-2, default, default, -1, -1);

    private IDisposable? _timer;
    private DemoViewport? _viewport;
    private TimeSpan _lastClockNow;
    private bool _hasClockNow;
    private bool _readyFired;
    private bool _sizeSyncQueued;

    // ------------------------------------------------------------------ Public Properties (Backwards-Compatible + Official 1:1)

    /// <summary>Accessible title of the illustration card.</summary>
    public string Title { get; set; } = "Mixture of experts routing";

    /// <summary>Experts (2..12); null or fewer than 2 falls back to the 8 official default experts.</summary>
    public IReadOnlyList<MixtureOfExpertsExpert>? Experts { get; set; }

    /// <summary>Tokens to route in order; null or empty falls back to the 15 official default tokens.</summary>
    public IReadOnlyList<MixtureOfExpertsToken>? Tokens { get; set; }

    /// <summary>Number of experts activated per token: 1 or 2 (default 2).</summary>
    public int TopK { get; set; } = 2;

    /// <summary>
    /// Capacity factor scaling <c>ceil(factor * tokens * k / experts)</c> (default 1.0).
    /// Pass <see cref="double.PositiveInfinity"/> to never drop tokens.
    /// </summary>
    public double CapacityFactor { get; set; } = 1.0;

    /// <summary>Legacy total parameter count in billions (used only when <see cref="Parameters"/> is null).</summary>
    public double TotalParametersB { get; set; } = 480.0;

    /// <summary>Full model parameter breakdown (Total, Shared, PerExpert in billions); defaults to (480, 6, 12).</summary>
    public MixtureOfExpertsParameters? Parameters { get; set; }

    /// <summary>Starts the story automatically in full motion (default true).</summary>
    public bool AutoPlay { get; set; } = true;

    /// <summary>Restarts automatically after the summary hold in full motion (default true).</summary>
    public bool IsLooping { get; set; } = true;

    /// <summary>Story playback speed multiplier (0..4, default 1.0).</summary>
    public double Speed { get; set; } = 1.0;

    /// <summary>Shows the Play / Pause / Route again control button in the header (default true).</summary>
    public bool AreControlsVisible { get; set; } = true;

    /// <summary>Optional override color for the first-choice expert (defaults to <c>Series1</c>).</summary>
    public Color? FirstChoiceColor { get; set; }

    /// <summary>Optional override color for the second-choice expert (defaults to <c>Series2</c>).</summary>
    public Color? SecondChoiceColor { get; set; }

    /// <summary>Optional localized or customized labels.</summary>
    private MixtureOfExpertsLabels? _labelsOverride;
    [System.Diagnostics.CodeAnalysis.AllowNull]
    public MixtureOfExpertsLabels Labels
    {
        get => _labelsOverride ?? MixtureOfExpertsLabels.FromLocalization(ArcLocalization.ResolveManager(this));
        set { _labelsOverride = value; }
    }

    /// <summary>Optional motion level override (used by the Reduced motion showcase tab).</summary>
    public ArcMotionLevel? MotionLevelOverride { get; set; }

    /// <summary>Optional initial card width hint (e.g. 360 for narrow previews) to avoid initial-frame breakpoint jump.</summary>
    public float? CardWidthHint { get; set; }

    /// <summary>Backwards-compatible callback fired when a token leaves the router with its edge records.</summary>
    public Action<int, IReadOnlyList<MixtureOfExpertsRoute>>? OnTokenRouted { get; set; }

    /// <summary>Official callback fired when a token leaves the router with its full <see cref="MixtureOfExpertsTokenRoute"/>.</summary>
    public Action<MixtureOfExpertsTokenRoute>? OnRouted { get; set; }

    /// <summary>Callback fired when the user switches between Top 1 and Top 2.</summary>
    public Action<int>? OnTopKChanged { get; set; }

    /// <summary>Callback fired once mounted so host demos can call <see cref="Restart"/> or inspect readouts.</summary>
    public Action<MixtureOfExperts>? OnReady { get; set; }

    public string? Class { get; set; }

    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    // ------------------------------------------------------------------ Public Read-Only State & Commands

    public IReadOnlyList<MixtureOfExpertsTokenRoute> PlannedRoutes => _plan.Routes;
    public int? Capacity => _plan.IsUnlimited ? null : _plan.Capacity;
    public double ActiveParameters => EffectiveParameters.Active(_plan.K);
    public int CurrentTokenIndex => CurrentMoment.IsSummary ? -1 : CurrentMoment.Token;
    public double? LoadBalance => _plan.BalanceAfter(CurrentCountedTokens());
    public int InspectedTokenIndex => _inspectKind == MixtureOfExpertsInspectKind.Token ? _inspectIndex : -1;
    public int InspectedExpertIndex => _inspectKind == MixtureOfExpertsInspectKind.Expert ? _inspectIndex : -1;
    public bool IsPlaying => _isPlaying;
    public bool IsFinished => _isFinished;
    public bool IsReducedRun => _reducedRun;
    public string FooterLineText => _engine.FooterLineText;
    public string FooterNoteText => _engine.FooterNoteText;
    public string LastAnnouncement { get; private set; } = "";

    internal bool IsHeld => _inspectKind != MixtureOfExpertsInspectKind.None;
    internal MixtureOfExpertsMoment CurrentMoment => MixtureOfExpertsTimeline.At(_storyTime, _plan.Routes.Length, _reducedRun);
    private MixtureOfExpertsLabels? _appliedLabels;
    internal MixtureOfExpertsLabels EffectiveLabels =>
        _labelsOverride ?? MixtureOfExpertsLabels.ResolveCached(ArcLocalization.ResolveManager(this));

    private void RefreshLabels()
    {
        if (_labelsOverride is null)
        {
            _ = MixtureOfExpertsLabels.ResolveCached(ArcLocalization.ResolveManager(this));
        }
    }
    internal ArcMotionLevel EffectiveMotionLevel => MotionLevelOverride ?? ArcThemeManager.Peek().MotionLevel;
    internal bool IsTravelEnabled => EffectiveMotionLevel == ArcMotionLevel.Full;
    internal bool IsTravelShown => !_reducedRun && IsTravelEnabled;

    internal MixtureOfExpertsParameters EffectiveParameters
    {
        get
        {
            if (Parameters.HasValue) return Parameters.Value;
            if (Math.Abs(TotalParametersB - 480.0) > 1e-6)
            {
                double shared = Math.Round(TotalParametersB * 0.14, 1);
                double perExpert = Math.Round((TotalParametersB - shared) / Math.Max(1, _effectiveExperts.Count), 1);
                return new MixtureOfExpertsParameters(TotalParametersB, shared, perExpert);
            }
            return MixtureOfExpertsParameters.Default;
        }
    }

    /// <summary>Starts or resumes playback (restarts from token 0 if already finished).</summary>
    public void Play()
    {
        ReleasePin(announce: false, allowResume: false);
        if (_isFinished)
        {
            Restart();
            return;
        }
        _isPlaying = true;
        _loopWait = -1.0;
        SyncPlayButtonState();
        LastAnnouncement = EffectiveLabels.Resumed;
        EnsureTickScheduled();
        InvalidateAllSurfaces();
    }

    /// <summary>Pauses playback at the current story time.</summary>
    public void Pause()
    {
        _isPlaying = false;
        _loopWait = -1.0;
        SyncPlayButtonState();
        LastAnnouncement = EffectiveLabels.Paused;
        InvalidateAllSurfaces();
    }

    /// <summary>Restarts routing from token 0 and plays through the sequence.</summary>
    public void Restart()
    {
        ReleasePin(announce: false, allowResume: false);
        _runs++;
        _reducedRun = !IsTravelEnabled;
        _storyLength = MixtureOfExpertsTimeline.Length(_plan.Routes.Length, _reducedRun);
        _storyTime = 0.0;
        _nextRouted = 0;
        _isFinished = false;
        _loopWait = -1.0;
        _isPlaying = true;
        SyncPlayButtonState();
        LastAnnouncement = EffectiveLabels.Restarted;
        RefreshScene(force: true);
        EnsureTickScheduled();
    }

    /// <summary>Switches Top-K (1 or 2), re-planning every route in place without restarting the story.</summary>
    public void SetTopK(int k)
    {
        int clamped = Math.Clamp(k, 1, 2);
        if (CurrentTopK() == clamped && _plan.K == clamped)
        {
            return;
        }
        _topKOverride.Value = clamped;
        Replan();
        var p = EffectiveParameters;
        _engine.SetActiveParameters(p.Active(clamped), p.Total, _wallTime, animate: IsTravelEnabled);
        LastAnnouncement = EffectiveLabels.TopKChanged(
            clamped,
            MixtureOfExpertsParameters.FormatBillions(p.Active(clamped)),
            MixtureOfExpertsParameters.FormatBillions(p.Total));
        OnTopKChanged?.Invoke(clamped);
        RefreshScene(force: true);
        EnsureTickScheduled();
    }

    private int CurrentTopK() => _topKOverride.Peek() ?? Math.Clamp(TopK, 1, 2);
    private bool CurrentNarrow() => _narrowOverride.Peek() ?? (CardWidthHint is { } h && h < WideMinCardWidth);
    private bool CurrentCompact() => _compactOverride.Peek() ?? (CardWidthHint is { } h && h < CompactMaxCardWidth);
    private float CurrentSequenceHeight() => _sequenceHeightOverride.Peek() ?? (CurrentNarrow() ? 92f : 28f);
    private float CurrentFooterHeight() => _footerHeightOverride.Peek() ?? (CardWidthHint is { } h && h < 640f ? 136f : 76f);

    /// <summary>Pins a token by index, pausing the story on its complete route until unpinned.</summary>
    public void PinToken(int index)
    {
        if (index >= 0 && index < _effectiveTokens.Count)
        {
            Pin(MixtureOfExpertsInspectKind.Token, index);
        }
    }

    /// <summary>Pins an expert by index, pausing the story on its load and routed tokens until unpinned.</summary>
    public void PinExpert(int index)
    {
        if (index >= 0 && index < _effectiveExperts.Count)
        {
            Pin(MixtureOfExpertsInspectKind.Expert, index);
        }
    }

    /// <summary>Releases any pinned token or expert and resumes playback if pinning paused it.</summary>
    public void Unpin() => ReleasePin(announce: true, allowResume: true);

    /// <summary>Seeks directly to <paramref name="seconds"/> in story time (snaps fades by default for deterministic inspection/tests).</summary>
    public void SeekStoryTime(double seconds, bool snapFades = true)
    {
        _storyTime = Math.Clamp(seconds, 0.0, _storyLength + 0.01);
        _isFinished = _storyTime >= _storyLength - 1e-9;
        var moment = CurrentMoment;
        _engine.SetPacketTime(moment.IsSummary ? -1 : moment.Token, moment.Local);
        RefreshScene(force: true, animateOverride: snapFades ? false : null);
        SyncPlayButtonState();
    }

    // ------------------------------------------------------------------ Lifecycle

    protected override void OnMount()
    {
        RefreshLabels();
        _appliedTopKProp = Math.Clamp(TopK, 1, 2);
        _appliedCapacityProp = CapacityFactor;
        _appliedParamsProp = Parameters;
        _appliedTotalBProp = TotalParametersB;
        _appliedMotionLevel = EffectiveMotionLevel;

        SyncDataAndPlan(resetStory: true);
        _runs = 1;

        var p = EffectiveParameters;
        _engine.SetActiveParameters(p.Active(_plan.K), p.Total, _wallTime, animate: false);

        if (!IsTravelEnabled)
        {
            // Reduced / Off motion opens on the finished summary; clicking Route again steps cleanly with no travel.
            _reducedRun = true;
            _storyLength = MixtureOfExpertsTimeline.Length(_plan.Routes.Length, reduced: true);
            _storyTime = _storyLength;
            _nextRouted = _plan.Routes.Length;
            _isFinished = true;
            _isPlaying = false;
        }
        else
        {
            _reducedRun = false;
            _storyLength = MixtureOfExpertsTimeline.Length(_plan.Routes.Length, reduced: false);
            _storyTime = 0.0;
            _nextRouted = 0;
            _isFinished = _plan.Routes.Length == 0;
            _isPlaying = AutoPlay && !_isFinished;
        }

        SyncPlayButtonState();
        RefreshScene(force: true);
        _sceneApplied = true;
        _hasClockNow = false;

        if (!_readyFired)
        {
            _readyFired = true;
            OnReady?.Invoke(this);
        }

        EnsureTickScheduled();
    }

    protected override void OnUnmount()
    {
        _viewport?.Cancel();
        _timer?.Dispose();
        _timer = null;
    }

    // ------------------------------------------------------------------ Clock & Frame Loop (Zero DOM Rebuilds)

    private void EnsureTickScheduled()
    {
        if (!IsMounted || _timer is not null || Root?.Clock is null)
        {
            return;
        }
        bool needClock = _isPlaying
            || _loopWait >= 0.0
            || _hoverReleaseAt >= 0.0
            || _engine.IsAnimating(_wallTime);
        if (!needClock)
        {
            return;
        }
        if (!_hasClockNow)
        {
            _lastClockNow = Root.Clock.Now;
            _hasClockNow = true;
        }
        _onTickAction ??= OnTick;
        _timer = Root.Clock.Schedule(s_frameStep, _onTickAction);
    }

    private Action? _onTickAction;
    private bool _seqWasAnim;
    private bool _footerWasAnim;
    private bool _paramsWasAnim;

    private void OnTick()
    {
        _timer = null;
        if (!IsMounted || Root?.Clock is null)
        {
            return;
        }

        if (DemoViewport.Enabled && (_viewport ??= new(_stageRef, EnsureTickScheduled)).WaitIfHidden(Root))
        {
            _hasClockNow = false;
            return;
        }

        TimeSpan now = Root.Clock.Now;
        double dt = _hasClockNow ? Math.Clamp((now - _lastClockNow).TotalSeconds, 0.0, 0.1) : 0.016;
        _lastClockNow = now;
        _hasClockNow = true;
        _wallTime += dt;

        // Release expired hover grace
        if (_hoverReleaseAt >= 0.0 && _wallTime >= _hoverReleaseAt)
        {
            _hoverReleaseAt = -1.0;
            _hoverKind = MixtureOfExpertsInspectKind.None;
            _hoverIndex = -1;
            UpdateInspect();
        }

        double speed = Math.Clamp(double.IsFinite(Speed) ? Speed : 1.0, 0.0, 4.0);
        if (_isPlaying && !IsHeld && speed > 0.0)
        {
            if (_isFinished)
            {
                if (_loopWait >= 0.0)
                {
                    _loopWait -= dt * speed;
                    if (_loopWait <= 0.0)
                    {
                        _loopWait = -1.0;
                        _runs++;
                        _storyTime = 0.0;
                        _nextRouted = 0;
                        _isFinished = false;
                        SyncPlayButtonState();
                        RefreshScene(force: true);
                    }
                }
            }
            else
            {
                _storyTime += dt * speed;
                RaiseRoutes();
                if (_storyTime >= _storyLength - 1e-9)
                {
                    _storyTime = _storyLength;
                    _isFinished = true;
                    if (IsLooping && !_reducedRun)
                    {
                        _loopWait = MixtureOfExpertsTimeline.SummaryHold;
                    }
                    else
                    {
                        _isPlaying = false;
                        _loopWait = -1.0;
                    }
                    SyncPlayButtonState();
                }
            }
        }

        RefreshScene(force: false);
        var moment = CurrentMoment;
        _engine.SetPacketTime(moment.IsSummary ? -1 : moment.Token, moment.Local);

        InvalidateTickSurfaces();
        EnsureTickScheduled();
    }

    private void InvalidateTickSurfaces()
    {
        (_stageRef.Current as DrawingSurfaceElement)?.InvalidatePaint();

        bool seqAnim = _engine.IsSequenceAnimating(_wallTime);
        if (seqAnim || _seqWasAnim)
        {
            (_sequenceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        }
        _seqWasAnim = seqAnim;

        bool footerAnim = _engine.IsFooterAnimating(_wallTime);
        if (footerAnim || _footerWasAnim)
        {
            (_footerRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        }
        _footerWasAnim = footerAnim;

        bool paramsAnim = _engine.IsParamsAnimating(_wallTime);
        if (paramsAnim || _paramsWasAnim)
        {
            (_paramsRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        }
        _paramsWasAnim = paramsAnim;
    }

    private void RaiseRoutes()
    {
        var routes = _plan.Routes;
        double period = MixtureOfExpertsTimeline.PeriodOf(_reducedRun);
        double send = MixtureOfExpertsTimeline.SendTime(_reducedRun);
        while (_nextRouted < routes.Length && _storyTime >= _nextRouted * period + send - 1e-9)
        {
            var route = routes[_nextRouted++];
            if (_isPlaying)
            {
                OnRouted?.Invoke(route);
                OnTokenRouted?.Invoke(route.Index, route.ToLegacyEdges());
            }
        }
    }

    private void RefreshScene(bool force, bool? animateOverride = null)
    {
        var moment = CurrentMoment;
        var key = (moment.Token, moment.Phase, _inspectKind, _inspectIndex, _planVersion);
        if (!force && key == _sceneKey)
        {
            return;
        }
        _sceneKey = key;

        var scene = MixtureOfExpertsScene.Compute(_plan, moment, _reducedRun, _inspectKind, _inspectIndex);
        bool animate = animateOverride ?? (_sceneApplied && IsTravelEnabled);
        _engine.ApplyScene(
            _plan,
            scene,
            _effectiveExperts,
            EffectiveParameters,
            EffectiveLabels,
            _planVersion,
            CurrentCompact(),
            _wallTime,
            animate);
        _engine.SetPacketTime(moment.IsSummary ? -1 : moment.Token, moment.Local);
        InvalidateAllSurfaces();
    }

    private void InvalidateAllSurfaces()
    {
        (_stageRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        (_sequenceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        (_footerRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        (_paramsRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
    }

    private void SyncPlayButtonState()
    {
        int mode = _isPlaying ? 1 : (_isFinished ? 2 : 0);
        if (_playButtonMode.Peek() != mode)
        {
            _playButtonMode.Value = mode;
        }
    }

    private int CurrentCountedTokens()
    {
        if (_inspectKind == MixtureOfExpertsInspectKind.Token && _inspectIndex >= 0 && _inspectIndex < _plan.Routes.Length)
        {
            return _inspectIndex + 1;
        }
        return MixtureOfExpertsTimeline.CountedTokens(CurrentMoment);
    }

    // ------------------------------------------------------------------ Data & Plan Synchronization

    private void SyncPropsIfChanged()
    {
        int sig = ComputeDataSignature();
        bool dataChanged = sig != _dataSignature;
        int clampedTopK = Math.Clamp(TopK, 1, 2);
        bool topKPropChanged = clampedTopK != _appliedTopKProp;
        bool capChanged = !SameDouble(CapacityFactor, _appliedCapacityProp);
        bool paramsChanged = Parameters != _appliedParamsProp || !SameDouble(TotalParametersB, _appliedTotalBProp);
        var motion = EffectiveMotionLevel;
        bool motionChanged = motion != _appliedMotionLevel;

        if (!dataChanged && !topKPropChanged && !capChanged && !paramsChanged && !motionChanged)
        {
            return;
        }

        if (topKPropChanged)
        {
            _appliedTopKProp = clampedTopK;
            _topKOverride.Value = null;
        }
        _appliedCapacityProp = CapacityFactor;
        _appliedParamsProp = Parameters;
        _appliedTotalBProp = TotalParametersB;
        _appliedMotionLevel = motion;

        if (dataChanged)
        {
            SyncDataAndPlan(resetStory: true);
        }
        else if (topKPropChanged || capChanged)
        {
            Replan();
        }

        if (paramsChanged || topKPropChanged || dataChanged)
        {
            var p = EffectiveParameters;
            _engine.SetActiveParameters(p.Active(_plan.K), p.Total, _wallTime, animate: _sceneApplied && IsTravelEnabled);
        }

        if (motionChanged)
        {
            _reducedRun = !IsTravelEnabled;
            _storyLength = MixtureOfExpertsTimeline.Length(_plan.Routes.Length, _reducedRun);
            if (_reducedRun)
            {
                _storyTime = _storyLength;
                _isFinished = true;
                _isPlaying = false;
                _loopWait = -1.0;
            }
            SyncPlayButtonState();
        }

        RefreshScene(force: true);
    }

    private void SyncDataAndPlan(bool resetStory)
    {
        _effectiveExperts = Experts is { Count: >= MixtureOfExpertsPlanner.MinExperts } ex
            ? (ex.Count > MixtureOfExpertsPlanner.MaxExperts ? SliceExperts(ex, MixtureOfExpertsPlanner.MaxExperts) : ex)
            : MixtureOfExpertsSamples.CreateExperts();
        _effectiveTokens = Tokens is { Count: > 0 } tk
            ? tk
            : MixtureOfExpertsSamples.CreateTokens();
        _dataSignature = ComputeDataSignature();
        Replan();
        if (resetStory)
        {
            _storyLength = MixtureOfExpertsTimeline.Length(_plan.Routes.Length, _reducedRun);
            _storyTime = _reducedRun ? _storyLength : 0.0;
            _nextRouted = _reducedRun ? _plan.Routes.Length : 0;
        }
    }

    private void Replan()
    {
        int k = CurrentTopK();
        _plan = MixtureOfExpertsPlanner.Plan(_effectiveTokens, _effectiveExperts.Count, k, CapacityFactor);
        _planVersion++;
        _engine.EnsureCapacity(_plan.ExpertCount, _plan.Routes.Length);
    }

    private int ComputeDataSignature()
    {
        var hc = new HashCode();
        hc.Add(Experts?.Count ?? -1);
        if (Experts is not null)
        {
            int n = Math.Min(Experts.Count, MixtureOfExpertsPlanner.MaxExperts);
            for (int i = 0; i < n; i++) hc.Add(Experts[i].Name);
        }
        hc.Add(Tokens?.Count ?? -1);
        if (Tokens is not null)
        {
            for (int i = 0; i < Tokens.Count; i++)
            {
                hc.Add(Tokens[i].Text);
                hc.Add(Tokens[i].Scores?.Count ?? -1);
            }
        }
        return hc.ToHashCode();
    }

    private static IReadOnlyList<MixtureOfExpertsExpert> SliceExperts(IReadOnlyList<MixtureOfExpertsExpert> source, int count)
    {
        var arr = new MixtureOfExpertsExpert[count];
        for (int i = 0; i < count; i++) arr[i] = source[i];
        return arr;
    }

    private static bool SameDouble(double a, double b)
        => (double.IsNaN(a) && double.IsNaN(b))
            || (double.IsPositiveInfinity(a) && double.IsPositiveInfinity(b))
            || Math.Abs(a - b) < 1e-9;

    // ------------------------------------------------------------------ Inspection & Pointer Interaction

    private void OnStagePointerMove(PointerEvent e)
    {
        if (_stageRef.Current is not { } el) return;
        var rect = el.GetBoundingClientRect();
        Point local = new(e.Position.X - rect.X, e.Position.Y - rect.Y);
        int tile = _engine.HitTestTile(local);
        if (tile >= 0)
        {
            SetHover(MixtureOfExpertsInspectKind.Expert, tile);
        }
        else if (_hoverKind == MixtureOfExpertsInspectKind.Expert)
        {
            ScheduleHoverRelease();
        }
    }

    private void OnStagePointerLeave()
    {
        if (_hoverKind == MixtureOfExpertsInspectKind.Expert)
        {
            ScheduleHoverRelease();
        }
    }

    private void OnStagePointerDown(PointerEvent e)
    {
        if (_stageRef.Current is not { } el) return;
        var rect = el.GetBoundingClientRect();
        Point local = new(e.Position.X - rect.X, e.Position.Y - rect.Y);
        int tile = _engine.HitTestTile(local);
        if (tile >= 0)
        {
            TogglePin(MixtureOfExpertsInspectKind.Expert, tile);
        }
    }

    private void OnSequencePointerMove(PointerEvent e)
    {
        if (_sequenceRef.Current is not { } el) return;
        var rect = el.GetBoundingClientRect();
        Point local = new(e.Position.X - rect.X, e.Position.Y - rect.Y);
        int token = _engine.HitTestSequenceToken(local);
        if (token >= 0)
        {
            SetHover(MixtureOfExpertsInspectKind.Token, token);
        }
        else if (_hoverKind == MixtureOfExpertsInspectKind.Token)
        {
            ScheduleHoverRelease();
        }
    }

    private void OnSequencePointerLeave()
    {
        if (_hoverKind == MixtureOfExpertsInspectKind.Token)
        {
            ScheduleHoverRelease();
        }
    }

    private void OnSequencePointerDown(PointerEvent e)
    {
        if (_sequenceRef.Current is not { } el) return;
        var rect = el.GetBoundingClientRect();
        Point local = new(e.Position.X - rect.X, e.Position.Y - rect.Y);
        int token = _engine.HitTestSequenceToken(local);
        if (token >= 0)
        {
            TogglePin(MixtureOfExpertsInspectKind.Token, token);
        }
    }

    private void OnCardKeyDown(KeyEvent e)
    {
        if (string.Equals(e.Key, "Escape", StringComparison.Ordinal) && _pinKind != MixtureOfExpertsInspectKind.None)
        {
            ReleasePin(announce: true, allowResume: true);
        }
    }

    private void SetHover(MixtureOfExpertsInspectKind kind, int index)
    {
        _hoverKind = kind;
        _hoverIndex = index;
        _hoverReleaseAt = -1.0;
        UpdateInspect();
    }

    private void ScheduleHoverRelease()
    {
        if (_hoverReleaseAt < 0.0)
        {
            _hoverReleaseAt = _wallTime + HoverGrace;
            EnsureTickScheduled();
        }
    }

    private void TogglePin(MixtureOfExpertsInspectKind kind, int index)
    {
        if (_pinKind == kind && _pinIndex == index)
        {
            ReleasePin(announce: true, allowResume: true);
        }
        else
        {
            Pin(kind, index);
        }
    }

    private void Pin(MixtureOfExpertsInspectKind kind, int index)
    {
        bool wasPinned = _pinKind != MixtureOfExpertsInspectKind.None;
        _pinKind = kind;
        _pinIndex = index;
        if (!wasPinned && _isPlaying && !_isFinished)
        {
            _resumeOnUnpin = true;
            _isPlaying = false;
            SyncPlayButtonState();
        }
        UpdateInspect();
        string name = kind == MixtureOfExpertsInspectKind.Token
            ? SpokenToken(index)
            : _effectiveExperts[index].Name;
        LastAnnouncement = EffectiveLabels.Pinned(name);
    }

    private void ReleasePin(bool announce, bool allowResume)
    {
        if (_pinKind == MixtureOfExpertsInspectKind.None)
        {
            return;
        }
        _pinKind = MixtureOfExpertsInspectKind.None;
        _pinIndex = -1;
        bool resume = allowResume && _resumeOnUnpin;
        _resumeOnUnpin = false;
        UpdateInspect();
        if (resume && !_isPlaying)
        {
            _isPlaying = true;
            SyncPlayButtonState();
            EnsureTickScheduled();
        }
        if (announce)
        {
            LastAnnouncement = resume ? EffectiveLabels.UnpinnedResumed : EffectiveLabels.Unpinned;
        }
    }

    private void UpdateInspect()
    {
        var (kind, index) = _pinKind != MixtureOfExpertsInspectKind.None
            ? (_pinKind, _pinIndex)
            : (_hoverKind, _hoverIndex);

        if (kind == _inspectKind && index == _inspectIndex)
        {
            InvalidateAllSurfaces();
            return;
        }
        _inspectKind = kind;
        _inspectIndex = index;
        RefreshScene(force: true);
        EnsureTickScheduled();
    }

    private string SpokenToken(int index)
    {
        string text = index >= 0 && index < _effectiveTokens.Count ? (_effectiveTokens[index].Text ?? "") : "";
        string trimmed = text.Trim();
        return trimmed.Length > 0 ? trimmed : text;
    }

    private void OnPlayButtonClick()
    {
        if (_isPlaying)
        {
            Pause();
        }
        else if (_isFinished)
        {
            Restart();
        }
        else
        {
            Play();
        }
    }

    private void SyncLayoutSizes()
    {
        if (!IsMounted) return;
        float stageWidth = _stageRef.Current is { IsAttached: true } stEl && stEl.BoundingRect.IsFinite
            ? stEl.BoundingRect.Width
            : 0f;

        if (stageWidth > 4f)
        {
            bool nextNarrow = stageWidth < MixtureOfExpertsLayout.WideMinWidth;
            bool nextCompact = stageWidth < (CompactMaxCardWidth - 50.0);
            if (nextNarrow != CurrentNarrow())
            {
                _narrowOverride.Value = nextNarrow;
            }
            if (nextCompact != CurrentCompact())
            {
                _compactOverride.Value = nextCompact;
                RefreshScene(force: true, animateOverride: false);
            }
        }

        float nextSeqH = MathF.Max(28f, MathF.Ceiling(_engine.SequenceMeasuredHeight));
        float nextFootH = MathF.Max(68f, MathF.Ceiling(_engine.FooterMeasuredHeight));
        if (MathF.Abs(nextSeqH - CurrentSequenceHeight()) > 2f)
        {
            _sequenceHeightOverride.Value = nextSeqH;
        }
        if (MathF.Abs(nextFootH - CurrentFooterHeight()) > 2f)
        {
            _footerHeightOverride.Value = nextFootH;
        }
    }

    private void QueueSizeSync(float stageWidth)
    {
        if (_sizeSyncQueued || Root is not { } root) return;
        bool nextNarrow = stageWidth > 4f && stageWidth < MixtureOfExpertsLayout.WideMinWidth;
        bool nextCompact = stageWidth > 4f && stageWidth < (CompactMaxCardWidth - 50.0);
        float nextSeqH = MathF.Max(28f, MathF.Ceiling(_engine.SequenceMeasuredHeight));
        float nextFootH = MathF.Max(68f, MathF.Ceiling(_engine.FooterMeasuredHeight));

        bool changed = (stageWidth > 4f && (nextNarrow != CurrentNarrow() || nextCompact != CurrentCompact()))
            || MathF.Abs(nextSeqH - CurrentSequenceHeight()) > 2f
            || MathF.Abs(nextFootH - CurrentFooterHeight()) > 2f;
        if (!changed) return;

        _sizeSyncQueued = true;
        root.RequestAfterLayout(() =>
        {
            _sizeSyncQueued = false;
            SyncLayoutSizes();
        });
    }

    // ------------------------------------------------------------------ Build (Static Chrome + 4 DrawingSurfaces)

    protected override Node Build()
    {
        // Subscribe to theme changes so Light/Dark switches repaint surfaces cleanly
        _ = ArcThemeManager.Tokens;
        RefreshLabels();
        MixtureOfExpertsLabels currentLabels = EffectiveLabels;
        bool labelsChanged = !ReferenceEquals(_appliedLabels, currentLabels);
        _appliedLabels = currentLabels;

        if (!_buildInitialized)
        {
            _buildInitialized = true;
            SyncDataAndPlan(resetStory: false);
        }

        if (labelsChanged && _sceneApplied)
        {
            RefreshScene(force: true, animateOverride: false);
        }

        UseEffect(() =>
        {
            if (_sceneApplied)
            {
                SyncPropsIfChanged();
            }
            return null;
        }, TopK, CapacityFactor, TotalParametersB, Parameters, Experts?.Count ?? -1, Tokens?.Count ?? -1, MotionLevelOverride);

        UseEffect(() =>
        {
            if (Root is { } root)
            {
                Action<UIRoot> onLayout = _ => SyncLayoutSizes();
                root.LayoutCompleted += onLayout;
                root.RequestAfterLayout(SyncLayoutSizes);
                SyncLayoutSizes();
                return () => root.LayoutCompleted -= onLayout;
            }
            return null;
        }, _effectiveExperts.Count, _effectiveTokens.Count, CardWidthHint);

        int k = _topKOverride.Value ?? Math.Clamp(TopK, 1, 2);
        int playMode = _playButtonMode.Value;
        bool isNarrow = _narrowOverride.Value ?? (CardWidthHint is { } h && h < WideMinCardWidth);
        bool isCompact = _compactOverride.Value ?? (CardWidthHint is { } hc && hc < CompactMaxCardWidth);
        float seqHeight = _sequenceHeightOverride.Value ?? (isNarrow ? 92f : 28f);
        float footHeight = _footerHeightOverride.Value ?? (CardWidthHint is { } hf && hf < 640f ? 136f : 76f);

        var labels = EffectiveLabels;
        var parameters = EffectiveParameters;
        float stageHeight = MixtureOfExpertsLayout.HeightFor(!isNarrow, _effectiveExperts.Count);

        // 1. Top-K segmented switch (matching official Arc SegmentedControl look)
        var topKSwitch = new Div
        {
            Class = "inline-flex items-center rounded-[12px] bg-surface-muted p-[3px] gap-[2px] border border-border-subtle shrink-0",
            AriaLabel = labels.TopKGroup,
        };
        topKSwitch.Attributes["role"] = "radiogroup";
        for (int opt = 1; opt <= 2; opt++)
        {
            int val = opt;
            bool selected = k == val;
            var btn = new UIButton
            {
                Class = ArcSpecialParts.Cn(
                    "inline-flex items-center justify-center rounded-[9px] px-3 h-[28px] text-[13px] font-medium transition-colors cursor-pointer select-none outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                    selected
                        ? "bg-surface text-foreground border border-border shadow-resting"
                        : "bg-transparent text-secondary border border-transparent hover:text-foreground"),
                OnClick = _ => SetTopK(val),
                Children = [new UIText(val == 1 ? labels.TopOne : labels.TopTwo)],
            };
            btn.Attributes["type"] = "button";
            btn.Attributes["role"] = "radio";
            btn.Attributes["aria-checked"] = selected ? "true" : "false";
            btn.Attributes["data-slot"] = FormattableString.Invariant($"arc-mixture-of-experts-top-{val}");
            topKSwitch.Children.Add(btn);
        }

        // 2. Active parameters readout rendered cleanly with exact 6px gaps and rolling digits
        var paramsSurface = new DrawingSurface(ctx =>
            _engine.RenderActiveParametersReadout(
                ctx.DrawingContext,
                ctx.ContentBox,
                ctx.TextEngine,
                ArcThemeManager.PeekTokens(),
                FirstChoiceColor,
                SecondChoiceColor,
                EffectiveLabels,
                EffectiveParameters,
                _wallTime))
        {
            Ref = _paramsRef,
            Width = 240f,
            Height = 20f,
            Style = "width:100%;height:20px;",
            Class = "block",
        };
        paramsSurface.Attributes["data-slot"] = "arc-mixture-of-experts-params";

        var paramsReadout = new Div
        {
            Class = isCompact
                ? "flex items-center w-full mt-3"
                : "flex items-center flex-1 min-w-0 ml-4 mr-3",
            AriaLabel = labels.ParametersSpoken(
                MixtureOfExpertsParameters.FormatBillions(parameters.Active(k)),
                MixtureOfExpertsParameters.FormatBillions(parameters.Total)),
            Children = [paramsSurface],
        };

        // 3. Play / Pause / Route again icon button (matching ExplainerIconButton)
        var playIcon = playMode switch
        {
            1 => ArcIcons.Pause,
            2 => ArcIcons.RotateCcw,
            _ => ArcIcons.Play,
        };
        string playAria = playMode switch
        {
            1 => labels.Pause,
            2 => labels.Replay,
            _ => labels.Play,
        };

        var headerChildren = new NodeList();
        headerChildren.Add(topKSwitch);
        if (!isCompact)
        {
            headerChildren.Add(paramsReadout);
        }
        if (AreControlsVisible)
        {
            var playBtn = new UIButton
            {
                AriaLabel = playAria,
                Class = "inline-flex items-center justify-center size-8 rounded-full border border-border bg-surface text-foreground hover:bg-surface-muted transition-colors cursor-pointer shrink-0 outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                OnClick = _ => OnPlayButtonClick(),
                Children = [ArcSpecialParts.Glyph(playIcon, "size-3.5 pointer-events-none")],
            };
            playBtn.Attributes["type"] = "button";
            playBtn.Attributes["data-slot"] = "arc-mixture-of-experts-play";
            if (isCompact)
            {
                playBtn.Class = ArcSpecialParts.Cn(playBtn.Class.Text, "ml-auto");
            }
            headerChildren.Add(playBtn);
        }
        if (isCompact)
        {
            headerChildren.Add(paramsReadout);
        }

        var header = new Div
        {
            Class = isCompact
                ? "flex flex-wrap items-center justify-between w-full"
                : "flex items-center w-full",
            Children = headerChildren,
        };

        // 4. Stage DrawingSurface (labels, lines, router, chips, expert tiles, packets)
        var stageSurface = new DrawingSurface(ctx =>
        {
            _engine.RenderStage(
                ctx.DrawingContext,
                ctx.ContentBox,
                ctx.TextEngine,
                ArcThemeManager.PeekTokens(),
                FirstChoiceColor,
                SecondChoiceColor,
                _plan,
                _effectiveExperts,
                EffectiveLabels,
                _wallTime,
                IsTravelShown,
                _pinKind == MixtureOfExpertsInspectKind.Expert ? _pinIndex : -1);
            QueueSizeSync(ctx.ContentBox.Width);
        })
        {
            Ref = _stageRef,
            ClipToBounds = false,
            Width = isNarrow ? 326f : 694f,
            Height = stageHeight,
            Style = FormattableString.Invariant($"width:100%;height:{stageHeight:0.#}px;"),
            Class = "block cursor-pointer",
            OnPointerMove = OnStagePointerMove,
            OnPointerLeave = _ => OnStagePointerLeave(),
            OnPointerDown = OnStagePointerDown,
        };
        stageSurface.Attributes["data-slot"] = "arc-mixture-of-experts-stage";

        // 5. Sequence DrawingSurface (under 1px top border with 16px top padding)
        var sequenceSurface = new DrawingSurface(ctx =>
        {
            _engine.RenderSequence(
                ctx.DrawingContext,
                ctx.ContentBox,
                ctx.TextEngine,
                ArcThemeManager.PeekTokens(),
                FirstChoiceColor,
                SecondChoiceColor,
                _effectiveTokens,
                _wallTime,
                _pinKind == MixtureOfExpertsInspectKind.Token ? _pinIndex : -1);
            if (_stageRef.Current is { } stEl)
            {
                QueueSizeSync(stEl.GetBoundingClientRect().Width);
            }
        })
        {
            Ref = _sequenceRef,
            ClipToBounds = false,
            Width = isNarrow ? 326f : 694f,
            Height = seqHeight,
            Style = FormattableString.Invariant($"width:100%;height:{seqHeight:0.#}px;"),
            Class = "block cursor-pointer",
            OnPointerMove = OnSequencePointerMove,
            OnPointerLeave = _ => OnSequencePointerLeave(),
            OnPointerDown = OnSequencePointerDown,
        };
        sequenceSurface.Attributes["data-slot"] = "arc-mixture-of-experts-sequence";

        var sequenceFrame = new Div
        {
            Class = "w-full border-t border-border pt-4",
            Children = [sequenceSurface],
        };

        // 6. Footer DrawingSurface (Inspector route line & note + Load balance readout & bar)
        var footerSurface = new DrawingSurface(ctx =>
        {
            _engine.RenderFooter(
                ctx.DrawingContext,
                ctx.ContentBox,
                ctx.TextEngine,
                ArcThemeManager.PeekTokens(),
                FirstChoiceColor,
                SecondChoiceColor,
                _effectiveExperts,
                EffectiveLabels,
                CurrentCompact(),
                _wallTime);
            if (_stageRef.Current is { } stEl)
            {
                QueueSizeSync(stEl.GetBoundingClientRect().Width);
            }
        })
        {
            Ref = _footerRef,
            ClipToBounds = false,
            Width = isNarrow ? 326f : 694f,
            Height = footHeight,
            Style = FormattableString.Invariant($"width:100%;height:{footHeight:0.#}px;"),
            Class = "block",
        };
        footerSurface.Attributes["data-slot"] = "arc-mixture-of-experts-footer";

        var root = new Div
        {
            AriaLabel = Title,
            OnKeyDown = OnCardKeyDown,
            Children =
            [
                header,
                stageSurface,
                sequenceFrame,
                footerSurface,
            ],
        };
        root.Attributes["role"] = "group";

        string cardClasses = isCompact
            ? "flex flex-col gap-4 rounded-surface border border-border bg-surface p-4 text-foreground w-full"
            : "flex flex-col gap-5 rounded-surface border border-border bg-surface p-6 text-foreground w-full";

        return ArcSpecialParts.Style(
            root,
            "arc-mixture-of-experts",
            cardClasses,
            Class,
            Rest);
    }
}
