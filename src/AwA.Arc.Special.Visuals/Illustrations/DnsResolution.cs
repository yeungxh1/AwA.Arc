using System;
using System.Globalization;
using System.Linq;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Localization;
using AwAUI.Svg;
using AwAUI.UI;
using ArcSegmentedControl = AwA.Arc.SegmentedControl;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special;

/// <summary>
/// An animated explainer of how a domain name is resolved: the browser asks its recursive resolver, the resolver finds
/// nothing in its cache and walks the name servers from the top (a root server refers it to the top-level domain's
/// servers, those refer it to the domain's own name servers, which answer with the address), stores the answer for its
/// time to live and hands it back; asked again, it answers from the cache. Packets travel between the parts, a message
/// log names each exchange, and two readouts count the round trips and the lookup time. Play, pause, step, restart and
/// a 0.5× / 1× / 2× speed control drive it; under reduced motion it opens on its end and steps apply in place. Timings
/// and addresses are illustrative.
/// </summary>
public sealed partial class DnsResolution : Component
{
    /// <summary>Seconds a packet takes between two parts at speed 1.</summary>
    internal const double Travel = 0.9;

    /// <summary>Illustrative round-trip times in ms: browser to resolver, root, top-level domain, authoritative.</summary>
    internal static readonly int[] RoundTripMs = [4, 24, 31, 38];

    /// <summary>Seconds after the end before a looping story starts again (matches <c>Explainer.LoopDelay</c>).</summary>
    private const double LoopDelay = 4.0;

    private static readonly TimeSpan s_frameInterval = TimeSpan.FromMilliseconds(16);
    private static readonly Stroke s_spinnerStroke = new(1.8f, StrokeCap.Round);

    private static readonly SegmentedOption[] s_speedOptions =
    [
        new("0.5", "0.5×"),
        new("1", "1×"),
        new("2", "2×"),
    ];

    private readonly DnsResolutionScript _script = new();
    private readonly DnsResolutionScene _scene = new();
    private readonly DnsResolutionStagePainter _painter = new();
    private readonly Ref<Element> _stageRef = new();
    private readonly Ref<Element> _spinnerRef = new();

    // Only bumped on discrete chapter / status / layout / playback changes (never per frame!).
    private readonly State<int> _chromeRevision = new(0);

    private IDisposable? _timer;
    private DemoViewport? _viewport;
    private TimeSpan _lastTickAt;
    private bool _hasLastTick;

    private double _now;
    private double _wall;
    private double _framesUntil;
    private double? _stepTarget;
    private double _loopWait = -1.0;

    private bool _built;
    private bool _started;
    private bool _isPlaying;
    private bool _isStepping;
    private bool _isFinished;
    private bool _canStep = true;
    private double _activeSpeed = 1.0;
    private bool _speedUserSet;
    private double _lastPropSpeed = 1.0;

    private DnsResolutionStep _step = DnsResolutionStep.Ready;
    private string _captionText = string.Empty;
    private string _statusText = string.Empty;
    private string _stageSummary = string.Empty;
    private int _hoveredNode = -1;
    private double _cardWidth = 760.0;

    private string? _builtDomain;
    private string? _builtAddress;
    private int _builtTtl;
    private bool _builtRepeat;
    private DnsResolutionLabels? _lastLabels;
    private bool _lastThemeDark;

    private DnsResolutionLabels? _labels;

    internal DnsResolutionLabels EffectiveLabels =>
        _labels ?? DnsResolutionLabels.ResolveCached(ArcLocalization.ResolveManager(this));

    private void RefreshLabels()
    {
        if (_labels is null)
        {
            _ = DnsResolutionLabels.ResolveCached(ArcLocalization.ResolveManager(this));
        }
    }

    /// <summary>The card's title, also its accessible name.</summary>
    public string Title { get; set; } = "DNS resolution";

    /// <summary>The name being looked up (default an invented "docs.lumen-garden.dev"). Use a name with at least two labels.</summary>
    public string Domain { get; set; } = "docs.lumen-garden.dev";

    /// <summary>The address the authoritative server answers with (default 203.0.113.42, a documentation address).</summary>
    public string Address { get; set; } = "203.0.113.42";

    /// <summary>How long, in seconds, the resolver may keep the answer (default 300, clamped to 0..604800).</summary>
    public int TimeToLive { get; set; } = 300;

    /// <summary>Ends the story with a second lookup answered from the cache (default true).</summary>
    public bool IsRepeatLookupShown { get; set; } = true;

    /// <summary>Starts the story automatically on mount under full motion (default true).</summary>
    public bool AutoPlay { get; set; } = true;

    /// <summary>Plays the story again 4 seconds after it ends (default false).</summary>
    public bool IsLooping { get; set; }

    /// <summary>Multiplies the pace of the story (0 to 4; default 1.0).</summary>
    public double Speed { get; set; } = 1.0;

    /// <summary>Shows the playback and speed controls in the footer (default true).</summary>
    public bool AreControlsVisible { get; set; } = true;

    /// <summary>Every word the card shows or announces. Null resolves defaults from the active localization catalogs.</summary>
    [System.Diagnostics.CodeAnalysis.AllowNull]
    public DnsResolutionLabels Labels
    {
        get => _labels ?? DnsResolutionLabels.FromLocalization(ArcLocalization.ResolveManager(this));
        set => _labels = value;
    }

    /// <summary>The names of the playback buttons.</summary>
    private DnsResolutionPlaybackLabels? _playbacklabelsOverride;
    [System.Diagnostics.CodeAnalysis.AllowNull]
    public DnsResolutionPlaybackLabels PlaybackLabels
    {
        get => _playbacklabelsOverride ?? DnsResolutionPlaybackLabels.FromLocalization(ArcLocalization.ResolveManager(this));
        set { _playbacklabelsOverride = value; }
    }

    /// <summary>Optional motion level override for isolated demos/tests (e.g. <see cref="ArcMotionLevel.Reduced"/>).</summary>
    public ArcMotionLevel? MotionLevelOverride { get; set; }

    /// <summary>Raised when the story enters a chapter (also at the end, with <see cref="DnsResolutionStep.Done"/>).</summary>
    public Action<DnsResolutionStep>? OnStepChanged { get; set; }

    /// <summary>Official-style event raised when the story enters a chapter.</summary>
    public event EventHandler<DnsResolutionStepChangedEventArgs>? StepChanged;

    /// <summary>Raised each time the story reaches its end.</summary>
    public Action? OnFinished { get; set; }

    /// <summary>Raised when the user selects a new speed from the footer segmented control.</summary>
    public Action<double>? OnSpeedChanged { get; set; }

    /// <summary>Optional callback receiving this component instance on mount for programmatic control.</summary>
    public Action<DnsResolution>? OnReady { get; set; }

    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    /// <summary>The chapter the story is in.</summary>
    public DnsResolutionStep Step => _step;

    /// <summary>True while the story plays on its own.</summary>
    public bool IsPlaying => _isPlaying;

    /// <summary>True while a step plays to the next beat.</summary>
    public bool IsStepping => _isStepping;

    /// <summary>True once the story has reached its end.</summary>
    public bool IsFinished => _isFinished;

    /// <summary>True while there is a beat left to step to.</summary>
    public bool CanStep => _canStep;

    /// <summary>The current effective speed multiplier.</summary>
    public double EffectiveSpeed => _activeSpeed;

    /// <summary>Clamped time-to-live (0..604800 seconds).</summary>
    internal int EffectiveTimeToLive => Math.Clamp(TimeToLive, 0, 604800);

    /// <summary>What the story has shown so far (stage and tests).</summary>
    internal DnsResolutionScene Scene => _scene;

    /// <summary>The stage painter (tests).</summary>
    internal DnsResolutionStagePainter StagePainter => _painter;

    /// <summary>The story time in seconds.</summary>
    internal double StoryTime => _now;

    /// <summary>Effective motion level respecting <see cref="MotionLevelOverride"/>.</summary>
    internal ArcMotionLevel EffectiveMotionLevel => MotionLevelOverride ?? ArcThemeManager.Peek().MotionLevel;

    /// <summary>True when changes travel and fade (full motion); otherwise they apply in place.</summary>
    internal bool Animates => EffectiveMotionLevel == ArcMotionLevel.Full;

    /// <summary>The caption shown (tests).</summary>
    internal string CaptionText => _captionText;

    /// <summary>The status words shown (tests).</summary>
    internal string StatusText => _statusText;

    /// <summary>The stage's accessible summary (tests).</summary>
    internal string StageSummary => _stageSummary;

    private string? _cachedDomainSrc;
    private string _cachedTld = ".dev";
    private string _cachedZone = "example";
    private string _cachedNameServer = "ns1.example";
    private Action? _onFrameTickAction;

    private void EnsureDomainParts()
    {
        string raw = Domain ?? string.Empty;
        if (ReferenceEquals(_cachedDomainSrc, raw)) return;
        _cachedDomainSrc = raw;
        string[] parts = raw.Trim().TrimEnd('.').Split('.', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length == 0)
        {
            _cachedTld = ".example";
            _cachedZone = "example";
        }
        else
        {
            _cachedTld = "." + parts[^1];
            _cachedZone = parts.Length >= 2 ? parts[^2] + "." + parts[^1] : parts[^1];
        }
        _cachedNameServer = "ns1." + _cachedZone;
    }

    /// <summary>The top-level domain with its dot (".dev").</summary>
    internal string TldText
    {
        get
        {
            EnsureDomainParts();
            return _cachedTld;
        }
    }

    /// <summary>The domain's zone: its last two labels ("lumen-garden.dev").</summary>
    internal string ZoneText
    {
        get
        {
            EnsureDomainParts();
            return _cachedZone;
        }
    }

    /// <summary>The zone's first name server, as the referral names it ("ns1.lumen-garden.dev").</summary>
    internal string NameServerText
    {
        get
        {
            EnsureDomainParts();
            return _cachedNameServer;
        }
    }

    /// <summary>The first lookup's time in ms (all four round trips = 97 ms).</summary>
    internal static int FirstLookupMs => RoundTripMs.Sum();

    private double StepSpeed => 2.0 * Math.Max(1.0, _activeSpeed);

    private static double CoerceSpeed(double value)
        => double.IsFinite(value) ? Math.Clamp(value, 0.0, 4.0) : 1.0;

    protected override void OnMount()
    {
        _activeSpeed = CoerceSpeed(Speed);
        _lastPropSpeed = Speed;
        EnsureBuilt();

        if (!_started)
        {
            _started = true;
            if (!Animates)
            {
                // Under reduced/off motion, open on the finished state (official Explainer behavior).
                JumpToEnd();
            }
            else if (AutoPlay)
            {
                _isPlaying = true;
                UpdateChromeText(notify: true);
                UpdateLoop();
            }
            else
            {
                UpdateChromeText(notify: true);
            }
        }

        OnReady?.Invoke(this);
    }

    protected override void OnUnmount()
    {
        StopLoop();
    }

    /// <summary>Plays the story from where it is (from the start once it has finished).</summary>
    public void Play()
    {
        EnsureBuilt();
        _started = true;
        if (_isFinished)
        {
            RestartCore(play: true);
            return;
        }
        _stepTarget = null;
        _isStepping = false;
        _isPlaying = true;
        UpdateChromeText(notify: true);
        UpdateLoop();
    }

    /// <summary>Freezes the story where it is.</summary>
    public void Pause()
    {
        _isPlaying = false;
        _stepTarget = null;
        _isStepping = false;
        UpdateChromeText(notify: true);
        UpdateLoop();
    }

    /// <summary>Plays the story to its next beat and stops there; at the end it does nothing.</summary>
    public void StepForward()
    {
        EnsureBuilt();
        _started = true;
        if (_isFinished) return;

        double target = _script.NextStopTime() ?? _script.Length;
        _isPlaying = false;
        if (!Animates)
        {
            AdvanceTo(target);
            AfterStep();
            return;
        }

        _stepTarget = target;
        _isStepping = true;
        UpdateChromeText(notify: true);
        UpdateLoop();
    }

    /// <summary>Starts the story over from its first beat and plays.</summary>
    public void Restart()
    {
        RestartCore(play: true);
    }

    /// <summary>Updates the playback speed multiplier (0..4).</summary>
    public void SetSpeed(double speed)
    {
        double coerced = CoerceSpeed(speed);
        if (Math.Abs(coerced - _activeSpeed) < 0.0001) return;
        _speedUserSet = true;
        _activeSpeed = coerced;
        OnSpeedChanged?.Invoke(coerced);
        BumpChrome();
        UpdateLoop();
    }

    /// <summary>Moves the story to its end at once (reduced motion's opening state; tests).</summary>
    internal void JumpToEnd()
    {
        EnsureBuilt();
        _started = true;
        _isPlaying = false;
        _stepTarget = null;
        _isStepping = false;
        AdvanceTo(_script.Length);
        CheckFinished();
        UpdateChromeText(notify: true);
        InvalidateSurfaces();
    }

    /// <summary>Moves the story on by <paramref name="seconds"/> of story time at once (tests).</summary>
    internal void Advance(double seconds)
    {
        EnsureBuilt();
        _started = true;
        if (seconds > 0.0)
        {
            AdvanceTo(_now + seconds);
            CheckFinished();
            UpdateChromeText(notify: true);
            InvalidateSurfaces();
        }
    }

    private void EnsureBuilt(bool inBuild = false)
    {
        string dom = Domain ?? string.Empty;
        string addr = Address ?? string.Empty;
        int ttl = EffectiveTimeToLive;
        bool repeat = IsRepeatLookupShown;

        if (_built
            && string.Equals(_builtDomain, dom, StringComparison.Ordinal)
            && string.Equals(_builtAddress, addr, StringComparison.Ordinal)
            && _builtTtl == ttl
            && _builtRepeat == repeat)
        {
            return;
        }

        bool wasBuilt = _built;
        bool wasPlaying = _isPlaying;
        _built = true;
        _builtDomain = dom;
        _builtAddress = addr;
        _builtTtl = ttl;
        _builtRepeat = repeat;

        if (!wasBuilt || !_started)
        {
            _script.Clear();
            BuildStory(_script);
            ResetScene();
            _now = 0.0;
            UpdateCanStep();
            UpdateChromeText(notify: false);
        }
        else
        {
            RestartCore(play: wasPlaying, notify: !inBuild);
        }
    }

    private void RestartCore(bool play, bool notify = true)
    {
        _script.Clear();
        BuildStory(_script);
        ResetScene();
        _now = 0.0;
        _stepTarget = null;
        _loopWait = -1.0;
        _isStepping = false;
        _isFinished = false;
        UpdateCanStep();
        _started = true;
        _isPlaying = play;
        UpdateChromeText(notify: notify);
        InvalidateSurfaces();
        UpdateLoop();
    }

    private void BuildStory(DnsResolutionScript script)
    {
        double t = 0.4;
        // 1. The browser asks; the resolver's cache has nothing.
        script.At(t, () => EnterStep(DnsResolutionStep.Query));
        Send(script, t, DnsResolutionNode.Client, DnsResolutionNode.Resolver, DnsResolutionPacketKind.Query, () => EffectiveLabels.Ask(Domain));
        t += Travel;
        script.At(t + 0.2, () => CacheCheck(hit: false));
        script.At(t + 0.7, NoOp, isStop: true);
        t += 0.8;

        // 2-4. The resolver walks the servers from the top.
        t = Visit(script, t, DnsResolutionStep.Root, DnsResolutionNode.Root, DnsResolutionPacketKind.Referral,
            () => EffectiveLabels.ReferToTld(TldText), 1);
        t = Visit(script, t, DnsResolutionStep.Tld, DnsResolutionNode.Tld, DnsResolutionPacketKind.Referral,
            () => EffectiveLabels.ReferToZone(NameServerText), 2);
        t = Visit(script, t, DnsResolutionStep.Authoritative, DnsResolutionNode.Authoritative, DnsResolutionPacketKind.Answer,
            () => EffectiveLabels.Answer(Address, EffectiveTimeToLive), 3);

        // 5. The resolver caches the answer and hands it back.
        script.At(t, () =>
        {
            EnterStep(DnsResolutionStep.Answer);
            _scene.CachedAt = _now;
            _scene.HasCacheEntry = true;
            OnSceneChanged();
        });
        Send(script, t + 0.2, DnsResolutionNode.Resolver, DnsResolutionNode.Client, DnsResolutionPacketKind.Answer, () => Address);
        t += 0.2 + Travel;
        script.At(t, () =>
        {
            _scene.ClientAddressAt = _now;
            _scene.HasClientAddress = true;
            AddTrip(0);
        });
        script.At(t + 0.5, NoOp, isStop: true);
        t += 0.6;

        if (IsRepeatLookupShown)
        {
            // 6. The same question again, answered from the cache.
            t += 0.6;
            script.At(t, () =>
            {
                EnterStep(DnsResolutionStep.Cached);
                _scene.HasClientAddress = false;
                _scene.Lookups = 2;
                _scene.RoundTrips = 0;
                _scene.ElapsedMs.Jump(0.0);
                _scene.ElapsedTarget = 0.0;
                OnSceneChanged();
            });
            Send(script, t, DnsResolutionNode.Client, DnsResolutionNode.Resolver, DnsResolutionPacketKind.Query, () => EffectiveLabels.Ask(Domain));
            t += Travel;
            script.At(t + 0.15, () => CacheCheck(hit: true));
            Send(script, t + 0.35, DnsResolutionNode.Resolver, DnsResolutionNode.Client, DnsResolutionPacketKind.Answer, () => Address);
            t += 0.35 + Travel;
            script.At(t, () =>
            {
                _scene.ClientAddressAt = _now;
                _scene.HasClientAddress = true;
                AddTrip(0);
            });
            script.At(t + 0.4, NoOp, isStop: true);
            t += 0.5;
        }

        script.At(t + 0.3, FinishStory, isStop: true);
        script.Length = t + 0.3;
    }

    private static void NoOp() { }

    private double Visit(
        DnsResolutionScript script,
        double t,
        DnsResolutionStep step,
        DnsResolutionNode server,
        DnsResolutionPacketKind reply,
        Func<string> replyText,
        int trip)
    {
        script.At(t, () => EnterStep(step));
        Send(script, t, DnsResolutionNode.Resolver, server, DnsResolutionPacketKind.Query, () => EffectiveLabels.Ask(Domain));
        t += Travel + 0.35;
        Send(script, t, server, DnsResolutionNode.Resolver, reply, replyText);
        t += Travel;
        script.At(t, () => AddTrip(trip));
        script.At(t + 0.25, NoOp, isStop: true);
        return t + 0.35;
    }

    private void Send(
        DnsResolutionScript script,
        double at,
        DnsResolutionNode from,
        DnsResolutionNode to,
        DnsResolutionPacketKind kind,
        Func<string> text)
    {
        script.At(at, () =>
        {
            string message = text();
            _scene.Packet = new DnsResolutionPacket(from, to, kind, _now, Travel);
            _scene.Light(from, _now);
            _scene.AddLine(from, to, kind, message, _now);
            OnSceneChanged();
            Beat();
        });
        script.At(at + Travel, () =>
        {
            _scene.Light(to, _now);
            OnSceneChanged();
            Beat();
        });
    }

    private void CacheCheck(bool hit)
    {
        _scene.CacheFlash = hit ? DnsResolutionCacheFlash.Hit : DnsResolutionCacheFlash.Miss;
        _scene.CacheFlashAt = _now;
        _scene.AddLine(
            DnsResolutionNode.Resolver,
            DnsResolutionNode.Resolver,
            hit ? DnsResolutionPacketKind.Answer : DnsResolutionPacketKind.Query,
            hit ? EffectiveLabels.FoundInCache : EffectiveLabels.NotCached,
            _now);
        OnSceneChanged();
        Beat();
    }

    private void AddTrip(int index)
    {
        _scene.RoundTrips++;
        _scene.ElapsedTarget += RoundTripMs[index];
        if (Animates)
        {
            _scene.ElapsedMs.Tween(_scene.ElapsedTarget, _now, 0.5, DnsResolutionEasings.Standard);
        }
        else
        {
            _scene.ElapsedMs.Jump(_scene.ElapsedTarget);
        }
        OnSceneChanged();
        Beat();
    }

    private void EnterStep(DnsResolutionStep step)
    {
        _step = step;
        UpdateChromeText(notify: true);
        OnStepChanged?.Invoke(step);
        StepChanged?.Invoke(this, new DnsResolutionStepChangedEventArgs(step));
    }

    private void FinishStory()
    {
        _scene.Packet = null;
        _scene.Finished = true;
        EnterStep(DnsResolutionStep.Done);
        OnSceneChanged();
    }

    private void ResetScene()
    {
        bool hadContent = _scene.HasStarted;
        _scene.Reset();
        _step = DnsResolutionStep.Ready;
        OnSceneChanged();
        if (hadContent && Animates)
        {
            RequestFrames(0.6);
        }
    }

    private void OnSceneChanged()
    {
        _painter.InvalidateDynamicStrings();
        _stageSummary = _painter.BuildSummary(this);
        InvalidateSurfaces();
    }

    private void Beat()
    {
        if (Animates)
        {
            RequestFrames(1.0);
        }
    }

    private void RequestFrames(double seconds)
    {
        _framesUntil = Math.Max(_framesUntil, _wall + seconds);
        UpdateLoop();
    }

    private void AdvanceTo(double time)
    {
        if (time < _now) return;
        _script.RunTo(time, at => _now = at);
        _now = time;
        UpdateCanStep();
    }

    private void AfterStep()
    {
        _stepTarget = null;
        _isStepping = false;
        CheckFinished();
        UpdateChromeText(notify: true);
        InvalidateSurfaces();
        UpdateLoop();
    }

    private void CheckFinished()
    {
        if (_isFinished || !_script.IsFinished || _now < _script.Length)
        {
            return;
        }

        _isFinished = true;
        _stepTarget = null;
        _isStepping = false;
        bool loop = IsLooping && _isPlaying;
        if (loop)
        {
            _loopWait = LoopDelay;
        }
        else
        {
            _isPlaying = false;
        }
        UpdateChromeText(notify: true);
        OnFinished?.Invoke();
        UpdateLoop();
    }

    private void UpdateCanStep()
    {
        _canStep = !_script.IsFinished || _now < _script.Length;
    }

    private bool WantsFrames()
        => _loopWait >= 0.0
            || _stepTarget is not null
            || _wall < _framesUntil
            || (_isPlaying && _activeSpeed > 0.0 && !_isFinished);

    private void UpdateLoop()
    {
        if (!IsMounted) return;
        if (WantsFrames())
        {
            if (_timer is null && Root?.Clock is { } clock)
            {
                if (!_hasLastTick)
                {
                    _lastTickAt = clock.Now;
                    _hasLastTick = true;
                }
                _onFrameTickAction ??= OnFrameTick;
                _timer = clock.Schedule(s_frameInterval, _onFrameTickAction);
            }
        }
        else
        {
            StopLoop();
        }
    }

    private void StopLoop()
    {
        _viewport?.Cancel();
        _timer?.Dispose();
        _timer = null;
        _hasLastTick = false;
    }

    private void OnFrameTick()
    {
        _timer = null;
        if (!IsMounted) return;

        if (DemoViewport.Enabled && _stepTarget is null &&
            (_viewport ??= new(_stageRef, UpdateLoop)).WaitIfHidden(Root))
        {
            _hasLastTick = false;
            return;
        }

        var clock = Root?.Clock;
        double dt = s_frameInterval.TotalSeconds;
        if (clock is not null)
        {
            TimeSpan nowTs = clock.Now;
            if (_hasLastTick)
            {
                double raw = (nowTs - _lastTickAt).TotalSeconds;
                if (raw > 0.0 && raw < 0.25)
                {
                    dt = raw;
                }
                else if (raw >= 0.25)
                {
                    dt = 0.05;
                }
            }
            _lastTickAt = nowTs;
            _hasLastTick = true;
        }

        _wall += dt;

        if (_loopWait >= 0.0)
        {
            _loopWait -= dt * Math.Max(_activeSpeed, 0.25);
            if (_loopWait < 0.0)
            {
                RestartCore(play: true);
                return;
            }
        }
        else if (_isPlaying || _stepTarget is not null)
        {
            double rate = _stepTarget is not null ? StepSpeed : _activeSpeed;
            double target = _now + dt * rate;
            if (_stepTarget is { } step && target >= step)
            {
                target = step;
            }
            AdvanceTo(target);
            if (_stepTarget is { } reached && _now >= reached)
            {
                AfterStep();
            }
            CheckFinished();
        }

        // ZERO DOM rebuilds per frame: only invalidate DrawingSurfaces!
        InvalidateSurfaces();
        UpdateLoop();
    }

    private void InvalidateSurfaces()
    {
        (_stageRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        (_spinnerRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
    }

    private DnsResolutionPhase CurrentPhase()
    {
        if (_isFinished) return DnsResolutionPhase.Done;
        if (_isPlaying || _isStepping) return DnsResolutionPhase.Playing;
        return _scene.HasStarted ? DnsResolutionPhase.Paused : DnsResolutionPhase.Ready;
    }

    internal string CaptionFor(DnsResolutionStep step)
    {
        DnsResolutionLabels labels = EffectiveLabels;
        return step switch
        {
            DnsResolutionStep.Query => labels.QueryCaption(Domain),
            DnsResolutionStep.Root => labels.RootCaption(TldText),
            DnsResolutionStep.Tld => labels.TldCaption(TldText, ZoneText),
            DnsResolutionStep.Authoritative => labels.AuthoritativeCaption(Domain, Address),
            DnsResolutionStep.Answer => labels.AnswerCaption(Address, EffectiveTimeToLive),
            DnsResolutionStep.Cached => labels.CachedCaption,
            DnsResolutionStep.Done => labels.DoneCaption(FirstLookupMs, IsRepeatLookupShown ? RoundTripMs[0] : 0),
            _ => labels.ReadyCaption(Domain),
        };
    }

    private string StatusFor(DnsResolutionPhase phase)
    {
        DnsResolutionLabels labels = EffectiveLabels;
        return phase switch
        {
            DnsResolutionPhase.Playing => labels.Resolving,
            DnsResolutionPhase.Paused => labels.Paused,
            DnsResolutionPhase.Done => labels.Resolved,
            _ => labels.Ready,
        };
    }

    private void UpdateChromeText(bool notify)
    {
        _captionText = CaptionFor(_step);
        _statusText = StatusFor(CurrentPhase());
        _stageSummary = _painter.BuildSummary(this);
        if (notify && IsMounted)
        {
            BumpChrome();
        }
    }

    private void BumpChrome()
    {
        if (IsMounted)
        {
            _chromeRevision.Update(static v => v + 1);
        }
    }

    private static double CardPaddingFor(double width)
        => width < 420.0 ? 16.0 : width < 560.0 ? 20.0 : 24.0;

    private string SpeedValueKey()
    {
        if (Math.Abs(_activeSpeed - 0.5) < 0.001) return "0.5";
        if (Math.Abs(_activeSpeed - 1.0) < 0.001) return "1";
        if (Math.Abs(_activeSpeed - 2.0) < 0.001) return "2";
        return "";
    }

    private void OnPlayButtonClick()
    {
        if (_isPlaying && !_isFinished)
        {
            Pause();
        }
        else
        {
            Play();
        }
    }

    private Size MeasureStage(DrawingSurfaceMeasureContext ctx)
    {
        return DnsResolutionStagePainter.Measure(ctx.AvailableWidth);
    }

    private void PaintStage(DrawingSurfacePaintContext ctx)
    {
        ArcDesignTokens tokens = ArcThemeManager.PeekTokens();
        _painter.Paint(ctx.DrawingContext, ctx.ContentBox, ctx.TextEngine, tokens, this, _hoveredNode);
    }

    private void PaintStatusSpinner(DrawingSurfacePaintContext ctx)
    {
        ArcDesignTokens tokens = ArcThemeManager.PeekTokens();
        DrawingContext dc = ctx.DrawingContext;
        Rect box = ctx.ContentBox;
        float cx = box.X + box.Width * 0.5f;
        float cy = box.Y + box.Height * 0.5f;
        float r = MathF.Min(box.Width, box.Height) * 0.5f - 1.6f;
        if (r <= 1f) return;

        // Subtle track + rotating 270deg accent arc matching ArcSpinner (16px).
        Color track = ArcSpecialParts.WithAlpha(tokens.Series1, 0.22f);
        ArcSpecialParts.StrokeCircle(dc, cx, cy, r, track, s_spinnerStroke);

        double angle = Animates ? (_wall * Math.PI * 2.2) : -Math.PI * 0.5;
        // Exact match for ArcSpecialParts.BuildArcPath(cx, cy, r, angle, Math.PI * 1.45, segments: 24) -> 18 steps
        const int steps = 18;
        Span<Point> pts = stackalloc Point[steps + 1];
        for (int i = 0; i <= steps; i++)
        {
            double a = angle + Math.PI * 1.45 * (i / (double)steps);
            pts[i] = new Point(cx + (float)Math.Cos(a) * r, cy + (float)Math.Sin(a) * r);
        }
        dc.DrawPolyline(pts, new Paint(tokens.Series1), s_spinnerStroke);
    }

    private void OnStagePointerMove(PointerEvent e)
    {
        if (_stageRef.Current is not { IsAttached: true } el) return;
        Rect rect = el.GetBoundingClientRect();
        var local = new Point(e.Position.X - rect.X, e.Position.Y - rect.Y);
        int hit = _painter.HitTestNode(local);
        if (hit != _hoveredNode)
        {
            _hoveredNode = hit;
            InvalidateSurfaces();
        }
    }

    private void OnStagePointerLeave(PointerEvent _)
    {
        if (_hoveredNode != -1)
        {
            _hoveredNode = -1;
            InvalidateSurfaces();
        }
    }

    protected override Node Build()
    {
        _ = _chromeRevision.Value;
        ArcDesignTokens tokens = ArcThemeManager.Tokens;
        if (tokens.IsDark != _lastThemeDark)
        {
            _lastThemeDark = tokens.IsDark;
            _painter.ClearTextCache();
        }

        RefreshLabels();
        DnsResolutionLabels labels = EffectiveLabels;
        if (!ReferenceEquals(_lastLabels, labels))
        {
            _lastLabels = labels;
            _painter.OnLabelsChanged();
        }

        if (!_speedUserSet && Math.Abs(Speed - _lastPropSpeed) > 0.0001)
        {
            _lastPropSpeed = Speed;
            _activeSpeed = CoerceSpeed(Speed);
        }

        EnsureBuilt(inBuild: true);

        DnsResolutionPhase phase = CurrentPhase();
        string statusText = StatusFor(phase);
        string captionText = CaptionFor(_step);
        _statusText = statusText;
        _captionText = captionText;
        _stageSummary = _painter.BuildSummary(this);

        double pad = CardPaddingFor(_cardWidth);
        bool showSpeedLabel = _cardWidth >= 420.0;
        bool animates = Animates;

        // 1. Header: Title + Status (16px icon / spinner + 14px secondary text, NEVER a pill) + 2-line Caption
        Node statusIconNode = phase switch
        {
            DnsResolutionPhase.Playing => new DrawingSurface
            {
                Key = "dns-status-spinner",
                Ref = _spinnerRef,
                Width = 16f,
                Height = 16f,
                Style = "width: 16px; height: 16px;",
                Class = "block shrink-0 pointer-events-none",
                Draw = PaintStatusSpinner,
                ClipToBounds = false,
            },
            DnsResolutionPhase.Done => ArcSpecialParts.Glyph(ArcIcons.CircleCheck, "size-4 shrink-0 text-success pointer-events-none"),
            DnsResolutionPhase.Paused => ArcSpecialParts.Glyph(ArcIcons.Pause, "size-4 shrink-0 text-muted pointer-events-none"),
            _ => ArcSpecialParts.Glyph(DnsResolutionIcons.CircleDashed, "size-4 shrink-0 text-muted pointer-events-none"),
        };

        var statusRow = new Div
        {
            Class = "inline-flex items-center shrink-0 select-none",
            Style = "gap: 6px; margin-left: 12px;",
            Children =
            [
                statusIconNode,
                new UIText(statusText)
                {
                    Class = "text-sm text-secondary whitespace-nowrap",
                    Style = "font-size: 14px; line-height: 20px;",
                },
            ],
        };
        statusRow.Attributes["data-slot"] = "arc-dns-resolution-status";
        statusRow.Attributes["aria-label"] = statusText;

        var titleEl = new UIText(Title)
        {
            Class = "min-w-0 flex-1 truncate font-medium text-foreground",
            Style = "font-size: 16px; line-height: 17.6px; min-height: 22.4px; padding: 2px 0;",
        };

        var headerTop = new Div
        {
            Class = "flex items-center justify-between",
            Style = "min-height: 22.4px;",
            Children = [titleEl, statusRow],
        };

        var captionEl = new Div
        {
            Key = "dns-caption",
            Class = "text-secondary",
            Style = "margin-top: 4px; min-height: 39.2px; font-size: 14px; line-height: 19.6px;",
            Children = [new UIText(captionText)],
        };
        captionEl.Attributes["data-slot"] = "arc-dns-resolution-caption";

        // 2. Drawn Stage (single DrawingSurface, zero per-frame DOM rebuilds)
        var stageSurface = new DrawingSurface
        {
            Key = "dns-stage-surface",
            Ref = _stageRef,
            Class = "block w-full select-none",
            Style = "margin-top: 20px; width: 100%;",
            Measure = MeasureStage,
            Draw = PaintStage,
            ClipToBounds = false,
            OnPointerMove = OnStagePointerMove,
            OnPointerLeave = OnStagePointerLeave,
            OnContentBoxChanged = (rect, _) =>
            {
                if (rect.Width <= 1f) return;
                // Infer card width = stage width + 2 * horizontal padding.
                double estimatedCardW = rect.Width + 2.0 * CardPaddingFor(_cardWidth);
                bool prevSpeedVis = _cardWidth >= 420.0;
                double prevPad = CardPaddingFor(_cardWidth);
                _cardWidth = estimatedCardW;
                if (prevSpeedVis != (_cardWidth >= 420.0) || Math.Abs(prevPad - CardPaddingFor(_cardWidth)) > 0.5)
                {
                    BumpChrome();
                }
            },
        };
        stageSurface.Attributes["data-slot"] = "arc-dns-resolution-stage";
        stageSurface.Attributes["role"] = "img";
        stageSurface.Attributes["aria-label"] = _stageSummary;

        double bodyBottomPad = AreControlsVisible ? 0.0 : pad;
        var body = new Div
        {
            Class = "flex flex-col",
            Style = FormattableString.Invariant($"padding: {pad:0}px {pad:0}px {bodyBottomPad:0}px {pad:0}px;"),
            Children = [headerTop, captionEl, stageSurface],
        };

        var cardChildren = new NodeList(AreControlsVisible ? 2 : 1);
        cardChildren.Add(body);

        // 3. Footer: 36px round icon buttons (Play/Pause, Step, Restart) + Speed label + 0.5× / 1× / 2× SegmentedControl
        if (AreControlsVisible)
        {
            DnsResolutionPlaybackLabels pbLabels = _playbacklabelsOverride ?? DnsResolutionPlaybackLabels.ResolveCached(ArcLocalization.ResolveManager(this));
            bool playingNow = _isPlaying && !_isFinished;
            SvgDocument playGlyph = playingNow ? ArcIcons.Pause : ArcIcons.Play;
            string playName = playingNow ? pbLabels.Pause : _isFinished ? pbLabels.Replay : pbLabels.Play;

            var playBtn = MakeIconButton(playGlyph, playName, "arc-dns-resolution-play", enabled: true, OnPlayButtonClick);
            var stepBtn = MakeIconButton(DnsResolutionIcons.StepForward, pbLabels.Step, "arc-dns-resolution-step", enabled: _canStep, StepForward);
            var restartBtn = MakeIconButton(ArcIcons.RotateCcw, pbLabels.Restart, "arc-dns-resolution-restart", enabled: true, Restart);

            var buttonGroup = new Div
            {
                Class = "flex items-center",
                Style = "gap: 6px;",
                Children = [playBtn, stepBtn, restartBtn],
            };

            var speedChildren = new NodeList(showSpeedLabel ? 2 : 1);
            if (showSpeedLabel)
            {
                speedChildren.Add(new UIText(labels.Speed)
                {
                    Class = "text-sm text-secondary select-none whitespace-nowrap",
                    Style = "font-size: 14px;",
                });
            }
            var speedControl = new ArcSegmentedControl
            {
                Options = s_speedOptions,
                Value = SpeedValueKey(),
                Size = ControlSize.Small,
                ValueChanged = val =>
                {
                    if (double.TryParse(val, NumberStyles.Float, CultureInfo.InvariantCulture, out double parsed))
                    {
                        SetSpeed(parsed);
                    }
                },
                Rest = new AttributeDictionary
                {
                    ["aria-label"] = labels.Speed,
                    ["data-slot"] = "arc-dns-resolution-speed",
                },
            };
            speedChildren.Add(speedControl);

            var speedGroup = new Div
            {
                Class = "flex items-center",
                Style = "gap: 12px;",
                Children = speedChildren,
            };

            var footer = new Div
            {
                Class = "flex flex-wrap items-center justify-between border-t border-border",
                Style = FormattableString.Invariant($"margin-top: 20px; padding: 16px {pad:0}px {pad:0}px {pad:0}px; gap: 12px;"),
                Children = [buttonGroup, speedGroup],
            };
            footer.Attributes["data-slot"] = "arc-dns-resolution-footer";
            cardChildren.Add(footer);
        }

        var root = new Div
        {
            Children = cardChildren,
        };
        root.Attributes["role"] = "group";
        root.Attributes["aria-label"] = Title;

        return ArcSpecialParts.Style(
            root,
            "arc-dns-resolution",
            "w-full max-w-[760px] rounded-surface border border-border bg-surface text-foreground",
            Class,
            Rest);
    }

    private static UIButton MakeIconButton(SvgDocument glyph, string label, string slot, bool enabled, Action onClick)
    {
        var btn = new UIButton
        {
            Disabled = !enabled,
            AriaLabel = label,
            Class = ArcSpecialParts.Cn(
                "inline-flex items-center justify-center rounded-[18px] border border-border bg-surface text-foreground transition-colors outline-none select-none",
                "focus-visible:ring-2 focus-visible:ring-focus-ring",
                enabled ? "hover:bg-surface-muted hover:shadow-resting cursor-pointer" : "opacity-45 pointer-events-none"),
            Style = "width: 36px; height: 36px; min-width: 36px; padding: 0;",
            OnClick = _ =>
            {
                if (enabled) onClick();
            },
            Children = [ArcSpecialParts.Glyph(glyph, "size-4 shrink-0 pointer-events-none")],
        };
        btn.Attributes["type"] = "button";
        btn.Attributes["title"] = label;
        btn.Attributes["data-slot"] = slot;
        return btn;
    }
}
