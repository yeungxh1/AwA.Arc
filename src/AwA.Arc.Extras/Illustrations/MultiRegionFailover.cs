using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using AwAUI.Localization;
using AwAUI.Platform;
using AwAUI.Text;
using AwAUI.UI;

namespace AwA.Arc;

/// <summary>Health state of a region in <see cref="MultiRegionFailover"/>.</summary>
public enum RegionHealth
{
    Healthy,
    Degraded,
    Down,
    Recovering,
}

/// <summary>Every visible word of a <see cref="MultiRegionFailover"/> (override for another language or domain).</summary>
public sealed class MultiRegionFailoverLabels
{
    /// <summary>Creates labels whose defaults are resolved from the active localization catalogs.</summary>
    public static MultiRegionFailoverLabels FromLocalization(LocalizationManager localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        return ArcLocalization.GetLabels(localization, static l => CreateLocalized(l));
    }

    internal static MultiRegionFailoverLabels ResolveCached(LocalizationManager localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        return ArcLocalization.GetLabels(localization, static l => CreateLocalized(l));
    }

    private static MultiRegionFailoverLabels CreateLocalized(LocalizationManager localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        _ = localization.Culture;
        _ = localization.Version.Value;
        var d = new MultiRegionFailoverLabels();
        return new MultiRegionFailoverLabels
        {
            Users = ArcLocalization.Text(localization, "arc.MultiRegionFailover.Users", d.Users),
            UsersDetail = ArcLocalization.Text(localization, "arc.MultiRegionFailover.UsersDetail", d.UsersDetail),
            UsersHover = ArcLocalization.Text(localization, "arc.MultiRegionFailover.UsersHover", d.UsersHover),
            Balancer = ArcLocalization.Text(localization, "arc.MultiRegionFailover.Balancer", d.Balancer),
            BalancerDetail = ArcLocalization.Text(localization, "arc.MultiRegionFailover.BalancerDetail", d.BalancerDetail),
            BalancerHover = ArcLocalization.Text(localization, "arc.MultiRegionFailover.BalancerHover", d.BalancerHover),
            PrimaryHover = ArcLocalization.Text(localization, "arc.MultiRegionFailover.PrimaryHover", d.PrimaryHover),
            SecondaryHover = ArcLocalization.Text(localization, "arc.MultiRegionFailover.SecondaryHover", d.SecondaryHover),
            Healthy = ArcLocalization.Text(localization, "arc.MultiRegionFailover.Healthy", d.Healthy),
            NoErrors = ArcLocalization.Text(localization, "arc.MultiRegionFailover.NoErrors", d.NoErrors),
            OutOfRotation = ArcLocalization.Text(localization, "arc.MultiRegionFailover.OutOfRotation", d.OutOfRotation),
            Recovering = ArcLocalization.Text(localization, "arc.MultiRegionFailover.Recovering", d.Recovering),
            StepBalanced = ArcLocalization.Text(localization, "arc.MultiRegionFailover.StepBalanced", d.StepBalanced),
            StepDegrade = ArcLocalization.Text(localization, "arc.MultiRegionFailover.StepDegrade", d.StepDegrade),
            StepFailOver = ArcLocalization.Text(localization, "arc.MultiRegionFailover.StepFailOver", d.StepFailOver),
            StepOneRegion = ArcLocalization.Text(localization, "arc.MultiRegionFailover.StepOneRegion", d.StepOneRegion),
            StepRecover = ArcLocalization.Text(localization, "arc.MultiRegionFailover.StepRecover", d.StepRecover),
            StepRebalance = ArcLocalization.Text(localization, "arc.MultiRegionFailover.StepRebalance", d.StepRebalance),
            BalancedCaption = (p, s) => ArcLocalization.Text(
                localization, "arc.MultiRegionFailover.BalancedCaption",
                "The load balancer splits traffic evenly between {0} and {1}, and both regions pass their health checks.", p, s),
            DegradeCaption = p => ArcLocalization.Text(
                localization, "arc.MultiRegionFailover.DegradeCaption",
                "Instances in {0} fail one by one, errors spike, and three consecutive health checks fail.", p),
            FailOverCaption = (p, s) => ArcLocalization.Text(
                localization, "arc.MultiRegionFailover.FailOverCaption",
                "The balancer takes {0} out of rotation and shifts traffic smoothly to {1}.", p, s),
            OneRegionCaption = s => ArcLocalization.Text(
                localization, "arc.MultiRegionFailover.OneRegionCaption",
                "{0} carries 100% of traffic with zero errors while probes keep checking the downed region.", s),
            RecoverCaption = p => ArcLocalization.Text(
                localization, "arc.MultiRegionFailover.RecoverCaption",
                "{0} recovers and passes three consecutive 200 OK health checks.", p),
            RebalanceCaption = (p, s) => ArcLocalization.Text(
                localization, "arc.MultiRegionFailover.RebalanceCaption",
                "Slow-start warms {0} back up until traffic is split evenly between {0} and {1} again.", p, s),
            Summary = ArcLocalization.Text(localization, "arc.MultiRegionFailover.Summary", d.Summary),
        };
    }

    public string Users { get; init; } = "Users";
    public string UsersDetail { get; init; } = "Worldwide";
    public string UsersHover { get; init; } = "Every request goes to one hostname";
    public string Balancer { get; init; } = "Load balancer";
    public string BalancerDetail { get; init; } = "api.acme.dev";
    public string BalancerHover { get; init; } = "Checks each region and sets its share of traffic";
    public string PrimaryHover { get; init; } = "Six instances in Virginia";
    public string SecondaryHover { get; init; } = "Six instances in Ireland, ready to take it all";
    public string Healthy { get; init; } = "Healthy";
    public string NoErrors { get; init; } = "No errors";
    public string OutOfRotation { get; init; } = "Out of rotation";
    public string Recovering { get; init; } = "Recovering";
    public string StepBalanced { get; init; } = "Balanced";
    public string StepDegrade { get; init; } = "Degrade";
    public string StepFailOver { get; init; } = "Fail over";
    public string StepOneRegion { get; init; } = "One region";
    public string StepRecover { get; init; } = "Recover";
    public string StepRebalance { get; init; } = "Rebalance";
    public Func<string, string, string> BalancedCaption { get; init; } = static (p, s) => $"The load balancer splits traffic evenly between {p} and {s}, and both regions pass their health checks.";
    public Func<string, string> DegradeCaption { get; init; } = static p => $"Instances in {p} fail one by one, errors spike, and three consecutive health checks fail.";
    public Func<string, string, string> FailOverCaption { get; init; } = static (p, s) => $"The balancer takes {p} out of rotation and shifts traffic smoothly to {s}.";
    public Func<string, string> OneRegionCaption { get; init; } = static s => $"{s} carries 100% of traffic with zero errors while probes keep checking the downed region.";
    public Func<string, string> RecoverCaption { get; init; } = static p => $"{p} recovers and passes three consecutive 200 OK health checks.";
    public Func<string, string, string> RebalanceCaption { get; init; } = static (p, s) => $"Slow-start warms {p} back up until traffic is split evenly between {p} and {s} again.";
    public string Summary { get; init; } = "A global load balancer detects three failed health checks, shifts traffic smoothly to the healthy region, and rebalances once it recovers.";
}

/// <summary>
/// Official Arc animated Multi-Region Failover illustration on a layered 2.5D isometric stage:
/// worldwide users stream requests along parabolic 3D arcs with floor shadows through a global
/// load balancer (circular weight dial + split bar) to two six-instance isometric region platforms.
/// The primary degrades, fails three <c>GET /healthz</c> checks, traffic shifts smoothly to the
/// healthy region, then recovers with <c>200 OK</c> checks and ramps back to an even 50/50 split.
/// Includes an interactive 6-step scrubber bar and full manual <see cref="FailRegion"/> / <see cref="RecoverRegion"/> drill API.
/// </summary>
public sealed partial class MultiRegionFailover : Illustration
{
    /// <summary>Default region codes shown when <see cref="Regions"/> is not set.</summary>
    public static readonly IReadOnlyList<string> DefaultRegions = ["us-east-1", "eu-west-1"];

    private const float LogicalW = 960f;
    private const float LogicalH = 616f;
    private const double CycleDuration = 21.0;
    private const double StageDuration = 3.5; // 6 * 3.5 = 21.0s
    private const int RequestPoolSize = 15;

    // 2.5D Isometric anchor points
    private static readonly Point UsersCenter = new(146f, 256f);
    private static readonly Point BalancerCenter = new(412f, 260f);
    private static readonly Point PrimaryCenter = new(746f, 180f);
    private static readonly Point SecondaryCenter = new(746f, 352f);

    private static readonly Point s_arcUsersStart = new(UsersCenter.X + 26f, UsersCenter.Y - 12f);
    private static readonly Point s_arcLbIn = new(BalancerCenter.X - 24f, BalancerCenter.Y - 22f);
    private static readonly Point s_arcLbOut = new(BalancerCenter.X + 26f, BalancerCenter.Y - 20f);
    private static readonly Point s_arcPriEnd = new(PrimaryCenter.X - 58f, PrimaryCenter.Y - 6f);
    private static readonly Point s_arcSecEnd = new(SecondaryCenter.X - 52f, SecondaryCenter.Y - 14f);

    private static readonly VectorPath s_arcUsersToLb = BuildQuadArc(s_arcUsersStart, new Point(282f, 178f), s_arcLbIn);
    private static readonly VectorPath s_arcLbToPri = BuildQuadArc(s_arcLbOut, new Point(564f, 166f), s_arcPriEnd);
    private static readonly VectorPath s_arcLbToSec = BuildQuadArc(s_arcLbOut, new Point(580f, 268f), s_arcSecEnd);
    private static readonly Stroke s_floorStroke = new(1f, StrokeCap.Round, StrokeJoin.Round, 4f, [3.5f, 4.5f]);
    private static readonly string[] s_pctStrings = BuildIndexedStrings(101, static i => string.Create(CultureInfo.InvariantCulture, $"{i}%"));
    private static readonly string[] s_warmingStrings = BuildIndexedStrings(101, static i => string.Create(CultureInfo.InvariantCulture, $"Warming up {i}%"));
    private static readonly string[] s_servingStrings = BuildIndexedStrings(101, static i => string.Create(CultureInfo.InvariantCulture, $"Serving {i}%"));
    private static readonly string[] s_failedCheckStrings = ["Failed checks 0/3", "Failed checks 1/3", "Failed checks 2/3", "Failed checks 3/3"];

    private static VectorPath BuildQuadArc(Point p0, Point p1, Point p2)
    {
        var pb = new PathBuilder();
        pb.MoveTo(p0);
        pb.QuadTo(p1, p2);
        return pb.ToPath();
    }

    private static string[] BuildIndexedStrings(int count, Func<int, string> fmt)
    {
        var arr = new string[count];
        for (int i = 0; i < count; i++) arr[i] = fmt(i);
        return arr;
    }

    // Per-instance cached formatted strings (zero per-frame allocations when values unchanged)
    private int _lastCaptionStep = -1;
    private string? _lastCaptionPName;
    private string? _lastCaptionSName;
    private MultiRegionFailoverLabels? _lastCaptionLabels;
    private int _cachedTotalRpsKey = int.MinValue;
    private string _cachedTotalRpsStr = "";
    private int _cachedErrTenths = int.MinValue;
    private string _cachedErrStr = "";
    private int _cachedPriTelMode = int.MinValue;
    private int _cachedPriRpsKey = int.MinValue;
    private int _cachedPriLat = int.MinValue;
    private string _cachedPriTelStr = "";
    private int _cachedSecRpsKey = int.MinValue;
    private int _cachedSecLat = int.MinValue;
    private string _cachedSecTelStr = "";
    private string? _cachedPNameSrc;
    private string _cachedPNameSpace = "";
    private string? _cachedSNameSrc;
    private string _cachedSNameSpace = "";

    private MultiRegionFailoverLabels? _labels;
    private string _hostname = "api.acme.dev";
    private double _requestsPerSecond = 12_000.0;
    private double _latencyMs = 38.0;
    private bool _controls = true;

    // Clock & state
    private double _cycleTime;
    private double _rateScale = 1.0;
    private double _rateVel;
    private int _activeStep;
    private int _primary = 0;
    private int _traffic = 0;
    private int _manualTargetStep = -1;
    private double _manualElapsed;
    private readonly RegionHealth[] _regionHealth = [RegionHealth.Healthy, RegionHealth.Healthy, RegionHealth.Healthy];

    // Interactive scrubber & hover state
    private Rect _playBtnRect;
    private readonly Rect[] _stepRects = new Rect[6];
    private int _hoveredPlatform = -1; // 0=users, 1=balancer, 2=primary, 3=secondary
    private int _hoveredScrubberStep = -1;
    private bool _playBtnHovered;

    // Derived stage metrics updated every frame (zero allocation)
    private double _primaryWeight = 0.5;
    private int _downCubeCount;
    private int _failedChecks;
    private int _passedChecks;
    private double _errorFraction;
    private double _warmupFraction;

    /// <summary>Hostname served by the global load balancer (default <c>"api.acme.dev"</c>).</summary>
    public string Hostname
    {
        get => _hostname;
        set => _hostname = string.IsNullOrWhiteSpace(value) ? "api.acme.dev" : value;
    }

    /// <summary>Total requests per second emitted by worldwide users (default 12,000).</summary>
    public double RequestsPerSecond
    {
        get => _requestsPerSecond;
        set => _requestsPerSecond = double.IsFinite(value) ? Math.Clamp(value, 500.0, 500_000.0) : 12_000.0;
    }

    /// <summary>Baseline p50 latency in ms of the primary region at 50/50 split (default 38 ms).</summary>
    public double LatencyMs
    {
        get => _latencyMs;
        set => _latencyMs = double.IsFinite(value) ? Math.Clamp(value, 5.0, 500.0) : 38.0;
    }

    /// <summary>Region codes (2 or 3 items; defaults to <c>us-east-1</c>, <c>eu-west-1</c>).</summary>
    public IReadOnlyList<string>? Regions { get; set; }

    /// <summary>Optional display name for the primary region (defaults to friendly name derived from region code, e.g. <c>"US East"</c>).</summary>
    public string? PrimaryRegionLabel { get; set; }

    /// <summary>Optional display name for the secondary region (defaults to friendly name derived from region code, e.g. <c>"EU West"</c>).</summary>
    public string? SecondaryRegionLabel { get; set; }

    /// <summary>When true (default), loops automatically through all 6 failover stages; when false, stays balanced until <see cref="FailRegion"/> or step click.</summary>
    public bool IsAutomatic { get; set; } = true;

    /// <summary>Shows the 6-step scrubber bar and Pause button below the stage (default true).</summary>
    public bool Controls
    {
        get => _controls;
        set => _controls = value;
    }

    /// <summary>All visible strings (override for localization).</summary>
    [System.Diagnostics.CodeAnalysis.AllowNull]
    public MultiRegionFailoverLabels Labels
    {
        get => _labels ?? MultiRegionFailoverLabels.FromLocalization(ArcLocalization.ResolveManager(this));
        set => _labels = value;
    }

    private MultiRegionFailoverLabels EffectiveLabels => _labels ?? MultiRegionFailoverLabels.ResolveCached(ArcLocalization.ResolveManager(this));

    /// <summary>Index of the current primary region serving majority traffic (0-based).</summary>
    public int PrimaryRegion => _primary;

    /// <summary>Index of the region receiving active traffic (0-based).</summary>
    public int TrafficRegion => _traffic;

    /// <summary>Current primary region code.</summary>
    public string ActivePrimaryName => GetRegionCode(_primary);

    /// <summary>Raised when a standby region takes over primary traffic.</summary>
    public event EventHandler<int>? PrimaryRegionIndexChanged;

    /// <summary>Callback invoked with the promoted region code.</summary>
    public Action<string>? PrimaryRegionChanged { get; set; }

    /// <summary>Number of steps in the failover story (6: Balanced, Degrade, Fail over, One region, Recover, Rebalance).</summary>
    public override int StepCount => 6;

    protected override string SlotName => "arc-illustration-multi-region";
    protected override string DefaultAccessibleLabel => "Animated 2.5D multi-region failover illustration showing health checks, failover, recovery, and rebalance";
    protected override string EffectiveTitle => Title ?? "Multi-region failover";
    internal override bool UseOfficialArcMode => true;
    internal override double SceneWidth => LogicalW;
    internal override double SceneHeight => LogicalH;
    internal override int OfficialPacketCount => IsPoster ? 6 : RequestPoolSize;
    internal override string? OfficialHoveredId => _hoveredPlatform switch
    {
        0 => "users",
        1 => "balancer",
        2 => "primary",
        3 => "secondary",
        _ => null,
    };

    private IReadOnlyList<string> EffectiveRegions => Regions is { Count: >= 2 } r ? r : DefaultRegions;

    private string GetRegionCode(int index)
    {
        var list = EffectiveRegions;
        return (uint)index < (uint)list.Count ? list[index] : DefaultRegions[0];
    }

    private string GetRegionDisplayName(int index)
    {
        if (index == 0 && !string.IsNullOrEmpty(PrimaryRegionLabel)) return PrimaryRegionLabel!;
        if (index == 1 && !string.IsNullOrEmpty(SecondaryRegionLabel)) return SecondaryRegionLabel!;
        string code = GetRegionCode(index);
        if (code.StartsWith("us-east", StringComparison.OrdinalIgnoreCase)) return "US East";
        if (code.StartsWith("us-west", StringComparison.OrdinalIgnoreCase)) return "US West";
        if (code.StartsWith("eu-west", StringComparison.OrdinalIgnoreCase)) return "EU West";
        if (code.StartsWith("eu-central", StringComparison.OrdinalIgnoreCase)) return "EU Central";
        if (code.StartsWith("ap-southeast", StringComparison.OrdinalIgnoreCase)) return "AP Southeast";
        if (code.StartsWith("ap-northeast", StringComparison.OrdinalIgnoreCase)) return "AP Northeast";
        return code;
    }

    /// <summary>Returns the current health of region <paramref name="regionIndex"/>.</summary>
    public RegionHealth GetRegionHealth(int regionIndex)
        => (uint)regionIndex < (uint)_regionHealth.Length ? _regionHealth[regionIndex] : RegionHealth.Healthy;

    /// <summary>Jumps the stage directly to step <paramref name="stepIndex"/> (0–5).</summary>
    public void GoToStep(int stepIndex)
    {
        int clamped = Math.Clamp(stepIndex, 0, 5);
        _cycleTime = clamped * StageDuration + (IsPoster ? StageDuration * 0.65 : 0.05);
        _manualTargetStep = -1;
        EvaluateStateFromClock(_cycleTime, notifyPromotion: true);
        MarkStageDirty();
        SyncExternalAttributes();
    }

    /// <summary>Triggers a regional outage drill for <paramref name="regionIndex"/>.</summary>
    public void FailRegion(int regionIndex)
    {
        if (regionIndex < 0 || regionIndex >= EffectiveRegions.Count) return;
        if (GetRegionHealth(regionIndex) is RegionHealth.Down or RegionHealth.Degraded) return;

        if (regionIndex == 0)
        {
            _regionHealth[0] = RegionHealth.Degraded;
            _cycleTime = StageDuration + 0.1; // Enter Degrade
            _manualTargetStep = 3; // Progress through Degrade -> Fail over -> One region
            _manualElapsed = 0.0;
            SetStepWithCaption(1);
            EvaluateStateFromClock(_cycleTime, notifyPromotion: false);
            MarkStageDirty();
            SyncExternalAttributes();
        }
        else if (regionIndex < _regionHealth.Length)
        {
            // Failing a standby/replica marks it down without shifting primary away if another healthy region exists
            _regionHealth[regionIndex] = RegionHealth.Down;
            if (regionIndex == _primary)
            {
                int healthy = FindOtherHealthyRegion(regionIndex);
                if (healthy >= 0)
                {
                    PromotePrimary(healthy);
                }
            }
            MarkStageDirty();
        }
    }

    /// <summary>Triggers recovery and slow-start rebalance for <paramref name="regionIndex"/>.</summary>
    public void RecoverRegion(int regionIndex)
    {
        if (regionIndex < 0 || regionIndex >= EffectiveRegions.Count) return;
        if (GetRegionHealth(regionIndex) == RegionHealth.Healthy) return;

        if (regionIndex == 0)
        {
            _regionHealth[0] = RegionHealth.Recovering;
            _cycleTime = StageDuration * 4.0 + 0.1; // Enter Recover
            _manualTargetStep = 5; // Recover -> Rebalance -> Healthy
            _manualElapsed = 0.0;
            SetStepWithCaption(4);
            EvaluateStateFromClock(_cycleTime, notifyPromotion: false);
            MarkStageDirty();
            SyncExternalAttributes();
        }
        else if (regionIndex < _regionHealth.Length)
        {
            _regionHealth[regionIndex] = RegionHealth.Healthy;
            MarkStageDirty();
        }
    }

    private int FindOtherHealthyRegion(int exclude)
    {
        int count = Math.Min(EffectiveRegions.Count, _regionHealth.Length);
        for (int i = 0; i < count; i++)
        {
            if (i != exclude && _regionHealth[i] == RegionHealth.Healthy) return i;
        }
        return -1;
    }

    protected override void SyncSubclassProps()
    {
        _ = _labels is null ? MultiRegionFailoverLabels.ResolveCached(ArcLocalization.ResolveManager(this)) : null;
    }

    internal override void OnOfficialRestart()
    {
        _rateScale = 1.0;
        _rateVel = 0.0;
        _primary = 0;
        _traffic = 0;
        _manualTargetStep = -1;
        _manualElapsed = 0.0;
        Array.Fill(_regionHealth, RegionHealth.Healthy);

        if (IsPoster)
        {
            // Reduced motion shows settled failover frame (One region / shifting moment)
            _cycleTime = StageDuration * 2.55;
            EvaluateStateFromClock(_cycleTime, notifyPromotion: false);
            SetOfficialStep(2, EffectiveLabels.Summary);
        }
        else
        {
            _cycleTime = 0.0;
            EvaluateStateFromClock(0.0, notifyPromotion: false);
        }
    }

    internal override void OnOfficialTick(double dt)
    {
        double targetRate = _hoveredPlatform >= 0 ? 0.35 : 1.0;
        IllustrationArcDrawing.StepCriticallyDampedSpring(ref _rateScale, ref _rateVel, targetRate, omega: 9.0, dt: dt);
        double scaledDt = dt * _rateScale;

        if (!IsAutomatic)
        {
            if (_manualTargetStep == 3)
            {
                // Advance Degrade -> Fail over -> One region within ~2.4s so interactive drills feel snappy
                _manualElapsed += dt;
                double targetClock = StageDuration * 3.2;
                _cycleTime = Math.Min(targetClock, _cycleTime + dt * 3.1);
                EvaluateStateFromClock(_cycleTime, notifyPromotion: true);
                if (_cycleTime >= targetClock - 0.01)
                {
                    _manualTargetStep = -1;
                }
            }
            else if (_manualTargetStep == 5)
            {
                _manualElapsed += dt;
                double targetClock = StageDuration * 5.95;
                _cycleTime = Math.Min(targetClock, _cycleTime + dt * 3.5);
                if (_cycleTime >= targetClock - 0.01)
                {
                    _cycleTime = 0.0;
                    _manualTargetStep = -1;
                    _regionHealth[0] = RegionHealth.Healthy;
                }
                EvaluateStateFromClock(_cycleTime, notifyPromotion: false);
            }
            else
            {
                // Keep request stream alive while holding current stage weight/health
                double baseStage = Math.Floor(_cycleTime / StageDuration) * StageDuration;
                double within = ((_cycleTime - baseStage) + scaledDt) % StageDuration;
                _cycleTime = baseStage + within;
                EvaluateStateFromClock(_cycleTime, notifyPromotion: false);
            }
            SetOfficialPhase((float)((_cycleTime % CycleDuration) / CycleDuration));
            return;
        }

        _cycleTime = (_cycleTime + scaledDt) % CycleDuration;
        EvaluateStateFromClock(_cycleTime, notifyPromotion: true);
        SetOfficialPhase((float)(_cycleTime / CycleDuration));
    }

    private void EvaluateStateFromClock(double t, bool notifyPromotion)
    {
        double wrapped = ((t % CycleDuration) + CycleDuration) % CycleDuration;
        int stage = Math.Clamp((int)(wrapped / StageDuration), 0, 5);
        double p = (wrapped - stage * StageDuration) / StageDuration; // [0..1) inside current stage

        _activeStep = stage;
        switch (stage)
        {
            case 0: // Balanced
                _primaryWeight = 0.5;
                _downCubeCount = 0;
                _failedChecks = 0;
                _passedChecks = 0;
                _errorFraction = 0.0;
                _warmupFraction = 0.0;
                _regionHealth[0] = RegionHealth.Healthy;
                _regionHealth[1] = RegionHealth.Healthy;
                if (notifyPromotion && _primary != 0 && IsAutomatic)
                {
                    PromotePrimary(0);
                }
                break;

            case 1: // Degrade: instances fail 1..6, health checks fail 1/3 -> 2/3 -> 3/3
                _primaryWeight = 0.5;
                _downCubeCount = Math.Clamp((int)Math.Floor(p * 6.8) + 1, 1, 6);
                _failedChecks = Math.Clamp((int)Math.Floor(p * 3.2) + 1, 1, 3);
                _passedChecks = 0;
                _errorFraction = (_downCubeCount / 6.0) * 0.5;
                _warmupFraction = 0.0;
                _regionHealth[0] = RegionHealth.Degraded;
                break;

            case 2: // Fail over: weight shifts smoothly 50% -> 0%
            {
                float ease = IllustrationArcDrawing.EaseInOutCubic((float)p);
                _primaryWeight = 0.5 * (1.0 - ease);
                _downCubeCount = 6;
                _failedChecks = 3;
                _passedChecks = 0;
                _errorFraction = _primaryWeight;
                _warmupFraction = 0.0;
                _regionHealth[0] = RegionHealth.Down;
                if (notifyPromotion && p > 0.35 && _primary != 1)
                {
                    PromotePrimary(1);
                }
                break;
            }

            case 3: // One region: US East out of rotation, EU West serves 100%
                _primaryWeight = 0.0;
                _downCubeCount = 6;
                _failedChecks = 3;
                _passedChecks = 0;
                _errorFraction = 0.0;
                _warmupFraction = 0.0;
                _regionHealth[0] = RegionHealth.Down;
                if (notifyPromotion && _primary != 1)
                {
                    PromotePrimary(1);
                }
                break;

            case 4: // Recover: cubes turn healthy again, 3 consecutive 200 OK probes pass
                _primaryWeight = 0.0;
                _downCubeCount = Math.Clamp(6 - (int)Math.Floor(p * 8.0), 0, 6);
                _failedChecks = 0;
                _passedChecks = Math.Clamp((int)Math.Floor(p * 3.2) + 1, 1, 3);
                _errorFraction = 0.0;
                _warmupFraction = 0.0;
                _regionHealth[0] = RegionHealth.Recovering;
                break;

            case 5: // Rebalance: slow-start warmup 0% -> 100%, weight ramps 0% -> 50%
            {
                float ease = IllustrationArcDrawing.EaseInOutCubic((float)p);
                _warmupFraction = ease;
                _primaryWeight = 0.5 * ease;
                _downCubeCount = 0;
                _failedChecks = 0;
                _passedChecks = 3;
                _errorFraction = 0.0;
                _regionHealth[0] = p > 0.85 ? RegionHealth.Healthy : RegionHealth.Recovering;
                if (notifyPromotion && IsAutomatic && p > 0.7 && _primary != 0)
                {
                    PromotePrimary(0);
                }
                break;
            }
        }

        if (!IsPoster)
        {
            SetStepWithCaption(stage);
        }
    }

    private void PromotePrimary(int newPrimary)
    {
        if (newPrimary == _primary) return;
        _primary = newPrimary;
        _traffic = newPrimary;
        string code = GetRegionCode(newPrimary);
        PrimaryRegionIndexChanged?.Invoke(this, newPrimary);
        PrimaryRegionChanged?.Invoke(code);
    }

    private void SetStepWithCaption(int stage)
    {
        string pName = GetRegionDisplayName(0);
        string sName = GetRegionDisplayName(1);
        var labels = EffectiveLabels;
        if (stage == _lastCaptionStep
            && stage == Step
            && ReferenceEquals(labels, _lastCaptionLabels)
            && string.Equals(pName, _lastCaptionPName, StringComparison.Ordinal)
            && string.Equals(sName, _lastCaptionSName, StringComparison.Ordinal))
        {
            return;
        }
        _lastCaptionStep = stage;
        _lastCaptionLabels = labels;
        _lastCaptionPName = pName;
        _lastCaptionSName = sName;
        string cap = stage switch
        {
            0 => labels.BalancedCaption(pName, sName),
            1 => labels.DegradeCaption(pName),
            2 => labels.FailOverCaption(pName, sName),
            3 => labels.OneRegionCaption(sName),
            4 => labels.RecoverCaption(pName),
            _ => labels.RebalanceCaption(pName, sName),
        };
        SetOfficialStep(stage, cap);
    }

    internal override void OnOfficialHover(Point? scenePoint)
    {
        _hoveredPlatform = -1;
        _hoveredScrubberStep = -1;
        _playBtnHovered = false;
        if (scenePoint is not { } pt) return;

        if (_controls)
        {
            if (_playBtnRect.Width > 0 && _playBtnRect.Inflate(4f).Contains(pt))
            {
                _playBtnHovered = true;
                return;
            }
            for (int i = 0; i < _stepRects.Length; i++)
            {
                if (_stepRects[i].Width > 0 && _stepRects[i].Inflate(2f).Contains(pt))
                {
                    _hoveredScrubberStep = i;
                    return;
                }
            }
        }

        if (PointInDiamond(pt, UsersCenter, 68f, 40f)) _hoveredPlatform = 0;
        else if (PointInDiamond(pt, BalancerCenter, 74f, 46f)) _hoveredPlatform = 1;
        else if (PointInDiamond(pt, PrimaryCenter, 112f, 66f)) _hoveredPlatform = 2;
        else if (PointInDiamond(pt, SecondaryCenter, 112f, 66f)) _hoveredPlatform = 3;
    }

    internal override bool IsOfficialPointInteractive(Point scenePoint)
    {
        if (_controls)
        {
            if (_playBtnRect.Width > 0 && _playBtnRect.Inflate(4f).Contains(scenePoint)) return true;
            for (int i = 0; i < _stepRects.Length; i++)
                if (_stepRects[i].Width > 0 && _stepRects[i].Inflate(2f).Contains(scenePoint)) return true;
        }
        return PointInDiamond(scenePoint, PrimaryCenter, 112f, 66f)
            || PointInDiamond(scenePoint, SecondaryCenter, 112f, 66f)
            || PointInDiamond(scenePoint, UsersCenter, 68f, 40f)
            || PointInDiamond(scenePoint, BalancerCenter, 74f, 46f);
    }

    internal override void OnOfficialClick(Point scenePoint)
    {
        if (_controls)
        {
            if (_playBtnRect.Width > 0 && _playBtnRect.Inflate(4f).Contains(scenePoint))
            {
                TogglePlay();
                return;
            }
            for (int i = 0; i < _stepRects.Length; i++)
            {
                if (_stepRects[i].Width > 0 && _stepRects[i].Inflate(2f).Contains(scenePoint))
                {
                    GoToStep(i);
                    return;
                }
            }
        }

        // Clicking Primary platform toggles manual outage/recovery drill
        if (PointInDiamond(scenePoint, PrimaryCenter, 112f, 66f))
        {
            if (GetRegionHealth(0) is RegionHealth.Down or RegionHealth.Degraded)
                RecoverRegion(0);
            else
                FailRegion(0);
        }
    }

    internal override bool OnOfficialKeyDown(KeyEvent e)
    {
        if (e.PhysicalKey == PhysicalKey.ArrowRight || e.Key == "ArrowRight")
        {
            GoToStep((_activeStep + 1) % 6);
            e.PreventDefault();
            return true;
        }
        if (e.PhysicalKey == PhysicalKey.ArrowLeft || e.Key == "ArrowLeft")
        {
            GoToStep((_activeStep + 5) % 6);
            e.PreventDefault();
            return true;
        }
        if (e.PhysicalKey == PhysicalKey.Home || e.Key == "Home")
        {
            GoToStep(0);
            e.PreventDefault();
            return true;
        }
        if (e.PhysicalKey == PhysicalKey.End || e.Key == "End")
        {
            GoToStep(5);
            e.PreventDefault();
            return true;
        }
        return false;
    }

    private static bool PointInDiamond(Point p, Point center, float rx, float ry)
        => MathF.Abs(p.X - center.X) / rx + MathF.Abs(p.Y - center.Y) / ry <= 1.05f;

    internal override bool RenderOfficialArcStage(DrawingContext dc, TextEngine? textEngine, Rect box, double scale)
    {
        var pal = RendererPalette;
        var tokens = ArcThemeManager.PeekTokens();
        Color accent = ResolveAccent(tokens);
        Color fg = pal.ColorOf(IllustrationInk.Foreground);
        Color secondary = pal.ColorOf(IllustrationInk.Secondary);
        Color muted = pal.ColorOf(IllustrationInk.Muted);
        Color line = pal.ColorOf(IllustrationInk.Line);
        Color strongLine = pal.ColorOf(IllustrationInk.StrongLine);
        Color surface = pal.ColorOf(IllustrationInk.Surface);
        Color surfaceMuted = pal.ColorOf(IllustrationInk.SurfaceMuted);
        Color success = pal.ColorOf(IllustrationInk.Success);
        Color warning = pal.ColorOf(IllustrationInk.Warning);
        Color danger = pal.ColorOf(IllustrationInk.Danger);

        Color slabTop = pal.IsDark ? IllustrationArcDrawing.BlendColor(surface, fg, 0.04f) : surface;
        Color slabLeft = pal.IsDark ? IllustrationArcDrawing.BlendColor(surface, fg, 0.08f) : surfaceMuted;
        Color slabRight = pal.IsDark ? IllustrationArcDrawing.BlendColor(surface, fg, 0.06f) : IllustrationArcDrawing.BlendColor(surfaceMuted, line, 0.45f);
        Color slabStroke = strongLine;

        // ---- 1. Dashed ground floor guide lines ----
        Color floorColor = IllustrationArcDrawing.ScaleAlpha(line, 0.85f);
        Point usersFloor = new(UsersCenter.X + 44f, UsersCenter.Y + 12f);
        Point lbFloorLeft = new(BalancerCenter.X - 58f, BalancerCenter.Y + 12f);
        Point lbFloorRight = new(BalancerCenter.X + 58f, BalancerCenter.Y + 6f);
        Point priFloor = new(PrimaryCenter.X - 88f, PrimaryCenter.Y + 30f);
        Point secFloor = new(SecondaryCenter.X - 88f, SecondaryCenter.Y - 12f);
        dc.DrawLine(usersFloor, lbFloorLeft, floorColor, s_floorStroke);
        dc.DrawLine(lbFloorRight, priFloor, floorColor, s_floorStroke);
        dc.DrawLine(lbFloorRight, secFloor, floorColor, s_floorStroke);

        // ---- 2. Compute cube impact flashes from deterministic request stream ----
        Span<float> priFlash = stackalloc float[6];
        Span<float> secFlash = stackalloc float[6];
        double streamT = IsPoster ? 1.25 : _cycleTime;
        const double reqPeriod = 1.9;
        const double leg1End = 0.48;

        for (int i = 0; i < RequestPoolSize; i++)
        {
            double phase = ((streamT / reqPeriod) + (i / (double)RequestPoolSize)) % 1.0;
            if (phase > 0.90)
            {
                float flash = 1f - (float)((phase - 0.90) / 0.10);
                bool toPrimary = RouteRequestToPrimary(i, streamT);
                int cube = (i * 5 + 1) % 6;
                if (toPrimary)
                {
                    if (flash > priFlash[cube]) priFlash[cube] = flash;
                }
                else
                {
                    if (flash > secFlash[cube]) secFlash[cube] = flash;
                }
            }
        }

        // ---- 3. Draw 2.5D Isometric Platforms ----
        // 3a. Users platform (left)
        DrawUsersPlatform(dc, UsersCenter, slabTop, slabLeft, slabRight, slabStroke, fg, line, streamT);

        // 3b. Load Balancer two-tier pedestal + circular weight dial (center)
        DrawBalancerPlatform(dc, BalancerCenter, slabTop, slabLeft, slabRight, slabStroke, accent, fg, line, streamT);

        // 3c. Primary Region platform (top right, 6 isometric cubes)
        DrawRegionPlatform(
            dc, PrimaryCenter, slabTop, slabLeft, slabRight, slabStroke,
            fg, line, strongLine, danger,
            downCount: _downCubeCount, flashes: priFlash, isHovered: _hoveredPlatform == 2);

        // 3d. Secondary Region platform (bottom right, 6 isometric cubes)
        DrawRegionPlatform(
            dc, SecondaryCenter, slabTop, slabLeft, slabRight, slabStroke,
            fg, line, strongLine, danger,
            downCount: 0, flashes: secFlash, isHovered: _hoveredPlatform == 3);

        // ---- 4. Parabolic 3D Route Arcs ----
        Point arcUsersStart = s_arcUsersStart;
        Point arcLbIn = s_arcLbIn;
        Point arcLbOut = s_arcLbOut;
        Point arcPriEnd = s_arcPriEnd;
        Point arcSecEnd = s_arcSecEnd;

        Color routeActive = IllustrationArcDrawing.ScaleAlpha(fg, 0.72f);
        Color routeFailing = IllustrationArcDrawing.ScaleAlpha(danger, 0.82f);
        Color routeIdle = IllustrationArcDrawing.ScaleAlpha(strongLine, 0.48f);

        // Users -> LB arc
        dc.StrokePath(s_arcUsersToLb, routeActive, IllustrationArcDrawing.GetRoundStroke(1.3f));

        // LB -> Primary arc (red during Degrade, faded when weight == 0, active when healthy/warming)
        Color priRouteColor = _activeStep == 1 || (_activeStep == 2 && _primaryWeight > 0.1)
            ? routeFailing
            : _primaryWeight <= 0.01
                ? routeIdle
                : IllustrationArcDrawing.BlendColor(routeIdle, routeActive, (float)Math.Min(1.0, _primaryWeight * 2.0));
        dc.StrokePath(s_arcLbToPri, priRouteColor, IllustrationArcDrawing.GetRoundStroke(_primaryWeight > 0.02 || _activeStep == 1 ? 1.35f : 1.0f));

        // LB -> Secondary arc
        dc.StrokePath(s_arcLbToSec, routeActive, IllustrationArcDrawing.GetRoundStroke(1.35f));

        // ---- 5. Request Dots + Sliding Floor Shadows ----
        if (!IsPoster)
        {
            for (int i = 0; i < RequestPoolSize; i++)
            {
                double phase = ((streamT / reqPeriod) + (i / (double)RequestPoolSize)) % 1.0;
                if (phase < leg1End)
                {
                    float u = IllustrationArcDrawing.EaseInOutQuad((float)(phase / leg1End));
                    Point pt = EvalQuad(arcUsersStart, new Point(282f, 178f), arcLbIn, u);
                    Point shadow = new(
                        IllustrationArcDrawing.Lerp(usersFloor.X, lbFloorLeft.X, u),
                        IllustrationArcDrawing.Lerp(usersFloor.Y, lbFloorLeft.Y, u));
                    float lift = MathF.Sin(u * MathF.PI);
                    dc.FillCircle(shadow, 2.6f - lift * 0.9f, IllustrationArcDrawing.ScaleAlpha(fg, 0.14f * (1f - lift * 0.4f)));
                    dc.FillCircle(pt, 3.6f, surface);
                    dc.FillCircle(pt, 2.7f, fg);
                }
                else
                {
                    float u = IllustrationArcDrawing.EaseInOutQuad((float)((phase - leg1End) / (1.0 - leg1End)));
                    bool toPrimary = RouteRequestToPrimary(i, streamT);
                    int cube = (i * 5 + 1) % 6;
                    bool hitsDown = toPrimary && cube < _downCubeCount;

                    Point ctrl = toPrimary ? new Point(564f, 166f) : new Point(580f, 268f);
                    Point endPt = toPrimary ? arcPriEnd : arcSecEnd;
                    Point floorEnd = toPrimary ? priFloor : secFloor;

                    Point pt = EvalQuad(arcLbOut, ctrl, endPt, u);
                    Point shadow = new(
                        IllustrationArcDrawing.Lerp(lbFloorRight.X, floorEnd.X, u),
                        IllustrationArcDrawing.Lerp(lbFloorRight.Y, floorEnd.Y, u));

                    float alpha = u > 0.88f ? (1f - u) / 0.12f : 1f;
                    Color dotColor = hitsDown && u > 0.55f ? danger : fg;
                    float lift = MathF.Sin(u * MathF.PI);
                    dc.FillCircle(shadow, 2.5f - lift * 0.8f, IllustrationArcDrawing.ScaleAlpha(fg, 0.12f * alpha));
                    dc.FillCircle(pt, 3.6f, IllustrationArcDrawing.ScaleAlpha(surface, alpha));
                    dc.FillCircle(pt, 2.7f, IllustrationArcDrawing.ScaleAlpha(dotColor, alpha));
                }
            }
        }
        else
        {
            // Poster static dots along active routes
            Point p1 = EvalQuad(arcUsersStart, new Point(282f, 178f), arcLbIn, 0.45f);
            Point p2 = EvalQuad(arcLbOut, new Point(580f, 268f), arcSecEnd, 0.42f);
            Point p3 = EvalQuad(arcLbOut, new Point(580f, 268f), arcSecEnd, 0.74f);
            dc.FillCircle(p1, 3.2f, fg);
            dc.FillCircle(p2, 3.2f, fg);
            dc.FillCircle(p3, 3.2f, fg);
        }

        // ---- 6. Moving Health Check Probe (GET /healthz or 200 OK) ----
        if (_activeStep is 1 or 2 or 3 or 4)
        {
            double probeT = ((streamT * 0.65) % 1.0);
            float pu = IsPoster ? 0.82f : (float)Math.Clamp(0.25 + probeT * 0.72, 0.25, 0.96);
            Point probePt = EvalQuad(arcLbOut, new Point(564f, 166f), arcPriEnd, pu);
            bool ok = _activeStep == 4;
            string probeText = ok ? "200 OK" : "GET /healthz";
            Color ringColor = ok ? success : fg;

            dc.FillCircle(probePt, 4.4f, surface);
            dc.StrokeCircle(probePt, 4.4f, ringColor, IllustrationArcDrawing.GetPlainStroke(1.6f));
            IllustrationArcDrawing.DrawStatusPill(
                dc, pal, textEngine,
                new Point(probePt.X - 6f, probePt.Y - 22f),
                probeText,
                ringColor,
                hollowDot: false,
                fillColor: surface,
                borderColor: ok ? IllustrationArcDrawing.ScaleAlpha(success, 0.55f) : line,
                textColor: fg,
                fontSize: 11.5f,
                mono: true,
                showDot: false);
        }

        // ---- 7. Labels, Live Telemetry, Status Pills & Weight Split Bar ----
        DrawLabelsAndTelemetry(dc, pal, textEngine, accent, fg, secondary, muted, line, surface, success, warning, danger, streamT);

        // ---- 8. Bottom 6-Step Interactive Scrubber & Narration Caption ----
        if (_controls)
        {
            var stepLabelsSource = EffectiveLabels;
            ReadOnlySpan<string> stepLabels =
            [
                stepLabelsSource.StepBalanced,
                stepLabelsSource.StepDegrade,
                stepLabelsSource.StepFailOver,
                stepLabelsSource.StepOneRegion,
                stepLabelsSource.StepRecover,
                stepLabelsSource.StepRebalance,
            ];

            double wrapped = ((_cycleTime % CycleDuration) + CycleDuration) % CycleDuration;
            float stageProg = IsPoster ? 1f : (float)((wrapped - _activeStep * StageDuration) / StageDuration);

            var barRect = new Rect(148f, 528f, 664f, 40f);
            IllustrationArcDrawing.DrawStepScrubber(
                dc, pal, textEngine, barRect, stepLabels,
                activeStep: _activeStep,
                activeStepProgress: stageProg,
                isPlaying: CurrentlyPlaying,
                accentColor: fg,
                labelAboveBar: false,
                hidePlayButton: false,
                hoveredIndex: _hoveredScrubberStep,
                playBtnHovered: _playBtnHovered,
                playBtnOut: out _playBtnRect,
                stepRectsOut: _stepRects);

            if (IsCaptionVisible && !string.IsNullOrEmpty(CurrentCaption))
            {
                var capLayout = pal.GetTextSized(textEngine, CurrentCaption, 12f, FontWeight.Normal, maxWidth: 760.0);
                if (capLayout is not null)
                {
                    IllustrationRendererPalette.DrawTextColor(
                        dc, capLayout,
                        new Point(LogicalW * 0.5f - capLayout.Width * 0.5f, 582f),
                        muted);
                }
            }
        }

        // ---- 9. Hover Detail Tag ----
        if (_hoveredPlatform >= 0)
        {
            var hoverLabels = EffectiveLabels;
            (Point anchor, string tag, bool above) = _hoveredPlatform switch
            {
                0 => (new Point(UsersCenter.X, UsersCenter.Y - 38f), hoverLabels.UsersHover, true),
                1 => (new Point(BalancerCenter.X, BalancerCenter.Y - 46f), hoverLabels.BalancerHover, true),
                2 => (new Point(PrimaryCenter.X, PrimaryCenter.Y + 72f), hoverLabels.PrimaryHover, false),
                _ => (new Point(SecondaryCenter.X, SecondaryCenter.Y - 64f), hoverLabels.SecondaryHover, true),
            };
            IllustrationArcDrawing.DrawHoverTag(dc, pal, textEngine, anchor, tag, LogicalW, above: above);
        }

        return true;
    }

    private bool RouteRequestToPrimary(int requestIndex, double streamT)
    {
        if (_primaryWeight <= 0.001) return false;
        if (_primaryWeight >= 0.999) return true;
        // Deterministic stratified routing proportional to _primaryWeight
        double slot = ((requestIndex * 0.61803398875) + Math.Floor(streamT / 1.9) * 0.27) % 1.0;
        return slot < _primaryWeight;
    }

    private static void DrawUsersPlatform(
        DrawingContext dc,
        Point c,
        Color topFill,
        Color leftFill,
        Color rightFill,
        Color stroke,
        Color fg,
        Color line,
        double t)
    {
        const float rx = 56f;
        const float ry = 31f;
        IllustrationArcDrawing.DrawIsoSlab(
            dc,
            new Point(c.X, c.Y - ry),
            new Point(c.X + rx, c.Y),
            new Point(c.X, c.Y + ry),
            new Point(c.X - rx, c.Y),
            thickness: 11f,
            topFill, leftFill, rightFill, stroke, 1f);

        // 4 subtle isometric client dots on top face
        ReadOnlySpan<Point> offsets =
        [
            new(0f, -12f),
            new(-21f, 0f),
            new(21f, 0f),
            new(0f, 12f),
        ];
        for (int i = 0; i < offsets.Length; i++)
        {
            var pt = new Point(c.X + offsets[i].X, c.Y + offsets[i].Y);
            IllustrationArcDrawing.DrawEllipseOutline(dc, pt, 5.5f, 3.2f, line, 1f);
            float pulse = 0.5f + 0.5f * MathF.Sin((float)(t * 3.2 + i * 1.6));
            if (pulse > 0.62f)
            {
                float alpha = (pulse - 0.62f) / 0.38f;
                dc.FillCircle(pt, 2.8f, IllustrationArcDrawing.ScaleAlpha(fg, alpha * 0.85f));
            }
        }
    }

    private void DrawBalancerPlatform(
        DrawingContext dc,
        Point c,
        Color topFill,
        Color leftFill,
        Color rightFill,
        Color stroke,
        Color accent,
        Color fg,
        Color line,
        double t)
    {
        // Outer base slab
        IllustrationArcDrawing.DrawIsoSlab(
            dc,
            new Point(c.X, c.Y - 37f),
            new Point(c.X + 66f, c.Y),
            new Point(c.X, c.Y + 37f),
            new Point(c.X - 66f, c.Y),
            thickness: 12f,
            topFill, leftFill, rightFill, stroke, 1f);

        // Upper pedestal block
        var topC = new Point(c.X, c.Y - 12f);
        IllustrationArcDrawing.DrawIsoSlab(
            dc,
            new Point(topC.X, topC.Y - 23f),
            new Point(topC.X + 41f, topC.Y),
            new Point(topC.X, topC.Y + 23f),
            new Point(topC.X - 41f, topC.Y),
            thickness: 8f,
            topFill, leftFill, rightFill, stroke, 1f);

        // Circular weight dial on top (isometric ellipse)
        float dialRx = 24f;
        float dialRy = 13.5f;
        IllustrationArcDrawing.DrawEllipseOutline(dc, topC, dialRx, dialRy, line, 2.5f);

        float sweep = (float)(_primaryWeight * MathF.Tau);
        if (sweep > 0.04f)
        {
            IllustrationArcDrawing.DrawEllipticalArc(dc, topC, dialRx, dialRy, -MathF.PI * 0.5f, sweep, fg, 2.6f);
        }

        // Tiny orbiting indicator inside dial
        float angle = (float)(t * 1.4);
        var orb = new Point(topC.X + MathF.Cos(angle) * 6.5f, topC.Y + MathF.Sin(angle) * 3.6f);
        dc.FillCircle(orb, 2.6f, fg);
    }

    private static void DrawRegionPlatform(
        DrawingContext dc,
        Point c,
        Color topFill,
        Color leftFill,
        Color rightFill,
        Color stroke,
        Color fg,
        Color line,
        Color strongLine,
        Color danger,
        int downCount,
        ReadOnlySpan<float> flashes,
        bool isHovered)
    {
        const float rx = 104f;
        const float ry = 58f;
        IllustrationArcDrawing.DrawIsoSlab(
            dc,
            new Point(c.X, c.Y - ry),
            new Point(c.X + rx, c.Y),
            new Point(c.X, c.Y + ry),
            new Point(c.X - rx, c.Y),
            thickness: 11f,
            topFill, leftFill, rightFill,
            isHovered ? fg : stroke,
            isHovered ? 1.3f : 1f);

        // 2x3 isometric grid of 6 server cubes (back-to-front painter's order!)
        // u in {0, 1, 2} along top-left -> bottom-right; v in {0, 1} along top-right -> bottom-left
        int idx = 0;
        for (int row = 0; row < 2; row++)
        {
            for (int col = 0; col < 3; col++)
            {
                float du = (col - 1f) * 0.50f;
                float dv = (row - 0.5f) * 0.62f;
                float cx = c.X + (du - dv) * 56f;
                float cy = c.Y + (du + dv) * 31f - 10f;

                bool isDown = idx < downCount;
                float flash = flashes[idx];

                Color cTop, cLeft, cRight, cStroke;
                if (isDown)
                {
                    cTop = IllustrationArcDrawing.BlendColor(topFill, danger, 0.14f);
                    cLeft = IllustrationArcDrawing.BlendColor(leftFill, danger, 0.18f);
                    cRight = IllustrationArcDrawing.BlendColor(rightFill, danger, 0.22f);
                    cStroke = IllustrationArcDrawing.ScaleAlpha(danger, 0.85f);
                }
                else
                {
                    cTop = flash > 0.05f ? IllustrationArcDrawing.BlendColor(topFill, fg, flash * 0.34f) : topFill;
                    cLeft = leftFill;
                    cRight = rightFill;
                    cStroke = flash > 0.05f ? IllustrationArcDrawing.BlendColor(strongLine, fg, flash * 0.6f) : strongLine;
                }

                IllustrationArcDrawing.DrawIsoCube(
                    dc,
                    new Point(cx, cy),
                    halfW: 14.5f,
                    halfH: 8.2f,
                    height: 12f,
                    cTop, cLeft, cRight, cStroke,
                    strokeWidth: isDown ? 1.15f : 1f);
                idx++;
            }
        }
    }

    private void DrawLabelsAndTelemetry(
        DrawingContext dc,
        IllustrationRendererPalette pal,
        TextEngine? textEngine,
        Color accent,
        Color fg,
        Color secondary,
        Color muted,
        Color line,
        Color surface,
        Color success,
        Color warning,
        Color danger,
        double streamT)
    {
        // Slight realistic jitter in total req/s (e.g. 11.8k – 12.2k)
        var labels = EffectiveLabels;
        double jitter = 1.0 + 0.015 * Math.Sin(streamT * 2.1);
        double totalRps = _requestsPerSecond * jitter;
        double priRps = totalRps * _primaryWeight;
        double secRps = totalRps * (1.0 - _primaryWeight);
        int priPct = (int)Math.Round(_primaryWeight * 100.0);
        int secPct = 100 - priPct;

        // ---- Users labels (below left slab) ----
        DrawCenteredText(dc, pal, textEngine, labels.Users, UsersCenter.X, UsersCenter.Y + 52f, 14f, FontWeight.SemiBold, fg);
        DrawCenteredText(dc, pal, textEngine, labels.UsersDetail, UsersCenter.X, UsersCenter.Y + 72f, 12.5f, FontWeight.Normal, muted);
        int totalRpsKey = RpsKey(totalRps);
        if (totalRpsKey != _cachedTotalRpsKey)
        {
            _cachedTotalRpsKey = totalRpsKey;
            _cachedTotalRpsStr = FormatRps(totalRps);
        }
        IllustrationArcDrawing.DrawStatusPill(
            dc, pal, textEngine,
            new Point(UsersCenter.X, UsersCenter.Y + 104f),
            _cachedTotalRpsStr,
            fg, hollowDot: true, surface, line, secondary, fontSize: 11.5f);

        // ---- Load Balancer labels + error pill + weight split bar (below center pedestal) ----
        var lbTitle = pal.GetTextSized(textEngine, labels.Balancer, 14f, FontWeight.SemiBold);
        float lbTitleW = lbTitle?.Width ?? 92f;
        float lbRowX = BalancerCenter.X - (lbTitleW + 20f) * 0.5f;
        IllustrationArcDrawing.DrawBrandMark(
            dc, pal, IllustrationBrandMark.Cloudflare,
            new Rect(lbRowX, BalancerCenter.Y + 54f, 16f, 16f), fg);
        if (lbTitle is not null)
        {
            IllustrationRendererPalette.DrawTextColor(dc, lbTitle, new Point(lbRowX + 20f, BalancerCenter.Y + 53f), fg);
        }
        DrawCenteredText(dc, pal, textEngine, _hostname, BalancerCenter.X, BalancerCenter.Y + 75f, 12.5f, FontWeight.Normal, muted, mono: true);

        bool hasErrors = _errorFraction > 0.005;
        string errText;
        if (hasErrors)
        {
            int errTenths = (int)Math.Round(_errorFraction * 1000.0);
            if (errTenths != _cachedErrTenths)
            {
                _cachedErrTenths = errTenths;
                _cachedErrStr = string.Create(CultureInfo.InvariantCulture, $"Errors {_errorFraction * 100.0:0.0}%");
            }
            errText = _cachedErrStr;
        }
        else
        {
            errText = labels.NoErrors;
        }
        IllustrationArcDrawing.DrawStatusPill(
            dc, pal, textEngine,
            new Point(BalancerCenter.X, BalancerCenter.Y + 107f),
            errText,
            hasErrors ? danger : success,
            hollowDot: false,
            fillColor: hasErrors ? IllustrationArcDrawing.BlendColor(surface, danger, 0.06f) : surface,
            borderColor: hasErrors ? IllustrationArcDrawing.ScaleAlpha(danger, 0.45f) : line,
            textColor: fg,
            fontSize: 11.5f);

        // Weight split bar
        float barW = 218f;
        float barX = BalancerCenter.X - barW * 0.5f;
        float barY = BalancerCenter.Y + 131f;
        dc.FillRoundRect(new RoundRect(new Rect(barX, barY, barW, 4f), 2f), IllustrationArcDrawing.ScaleAlpha(muted, 0.45f));
        if (_primaryWeight > 0.005)
        {
            dc.FillRoundRect(new RoundRect(new Rect(barX, barY, (float)(barW * _primaryWeight), 4f), 2f), fg);
        }

        string pName = GetRegionDisplayName(0);
        string sName = GetRegionDisplayName(1);
        if (!ReferenceEquals(pName, _cachedPNameSrc))
        {
            _cachedPNameSrc = pName;
            _cachedPNameSpace = pName + " ";
        }
        if (!ReferenceEquals(sName, _cachedSNameSrc))
        {
            _cachedSNameSrc = sName;
            _cachedSNameSpace = sName + " ";
        }
        var leftNameL = pal.GetTextSized(textEngine, _cachedPNameSpace, 12f, FontWeight.Normal);
        var leftPctL = pal.GetTextSized(textEngine, s_pctStrings[Math.Clamp(priPct, 0, 100)], 12f, FontWeight.SemiBold, tabular: true);
        if (leftNameL is not null)
        {
            IllustrationRendererPalette.DrawTextColor(dc, leftNameL, new Point(barX, barY + 9f), muted);
            if (leftPctL is not null)
                IllustrationRendererPalette.DrawTextColor(dc, leftPctL, new Point(barX + leftNameL.Width, barY + 9f), fg);
        }
        var rightNameL = pal.GetTextSized(textEngine, _cachedSNameSpace, 12f, FontWeight.Normal);
        var rightPctL = pal.GetTextSized(textEngine, s_pctStrings[Math.Clamp(secPct, 0, 100)], 12f, FontWeight.SemiBold, tabular: true);
        float rightTotalW = (rightNameL?.Width ?? 48f) + (rightPctL?.Width ?? 28f);
        float rightX = barX + barW - rightTotalW;
        if (rightNameL is not null)
        {
            IllustrationRendererPalette.DrawTextColor(dc, rightNameL, new Point(rightX, barY + 9f), muted);
            if (rightPctL is not null)
                IllustrationRendererPalette.DrawTextColor(dc, rightPctL, new Point(rightX + rightNameL.Width, barY + 9f), fg);
        }

        // ---- Primary Region labels (ABOVE top-right slab) ----
        DrawCenteredText(dc, pal, textEngine, pName, PrimaryCenter.X, 34f, 14f, FontWeight.SemiBold, fg);
        DrawCenteredText(dc, pal, textEngine, GetRegionCode(0), PrimaryCenter.X, 54f, 12.5f, FontWeight.Normal, muted, mono: true);

        int warmupPct = Math.Clamp((int)Math.Round(_warmupFraction * 100.0), 0, 100);
        (string priPill, Color priDot, bool priHollow, Color priBorder, Color priFill) = _activeStep switch
        {
            0 => (labels.Healthy, success, false, line, surface),
            1 => (s_failedCheckStrings[Math.Clamp(_failedChecks, 0, 3)], warning, true, line, surface),
            2 or 3 => (labels.OutOfRotation, danger, false, IllustrationArcDrawing.ScaleAlpha(danger, 0.45f), IllustrationArcDrawing.BlendColor(surface, danger, 0.05f)),
            4 => (labels.Recovering, fg, true, line, surface),
            _ => (s_warmingStrings[warmupPct], fg, true, line, surface),
        };
        IllustrationArcDrawing.DrawStatusPill(
            dc, pal, textEngine,
            new Point(PrimaryCenter.X, 86f),
            priPill, priDot, priHollow, priFill, priBorder, fg, fontSize: 11.5f);

        int priTelMode = _activeStep == 1 ? 1 : (_activeStep is 2 or 3 or 4 && _primaryWeight < 0.01 ? 2 : 0);
        string priTelemetry;
        if (priTelMode == 2)
        {
            priTelemetry = "0 req/s, no traffic";
        }
        else
        {
            int priRpsKey = RpsKey(priRps);
            int priLat = (int)Math.Round(_latencyMs);
            if (priTelMode != _cachedPriTelMode || priRpsKey != _cachedPriRpsKey || priLat != _cachedPriLat)
            {
                _cachedPriTelMode = priTelMode;
                _cachedPriRpsKey = priRpsKey;
                _cachedPriLat = priLat;
                _cachedPriTelStr = priTelMode == 1
                    ? $"{FormatRps(priRps)} · 100% errors"
                    : $"{FormatRps(priRps)} · p50 {priLat} ms";
            }
            priTelemetry = _cachedPriTelStr;
        }
        DrawCenteredText(dc, pal, textEngine, priTelemetry, PrimaryCenter.X, 108f, 12f, FontWeight.Normal, secondary, tabular: true);

        // ---- Secondary Region labels (BELOW bottom-right slab) ----
        float secBaseY = SecondaryCenter.Y + 68f;
        DrawCenteredText(dc, pal, textEngine, sName, SecondaryCenter.X, secBaseY, 14f, FontWeight.SemiBold, fg);
        DrawCenteredText(dc, pal, textEngine, GetRegionCode(1), SecondaryCenter.X, secBaseY + 20f, 12.5f, FontWeight.Normal, muted, mono: true);

        string secPill = secPct > 55 ? s_servingStrings[Math.Clamp(secPct, 0, 100)] : labels.Healthy;
        IllustrationArcDrawing.DrawStatusPill(
            dc, pal, textEngine,
            new Point(SecondaryCenter.X, secBaseY + 51f),
            secPill, success, hollowDot: false, surface, line, fg, fontSize: 11.5f);

        double secLatency = _latencyMs + 4.0 + Math.Max(0.0, (1.0 - _primaryWeight) - 0.5) * 22.0;
        int secRpsKey = RpsKey(secRps);
        int secLatInt = (int)Math.Round(secLatency);
        if (secRpsKey != _cachedSecRpsKey || secLatInt != _cachedSecLat)
        {
            _cachedSecRpsKey = secRpsKey;
            _cachedSecLat = secLatInt;
            _cachedSecTelStr = $"{FormatRps(secRps)} · p50 {secLatInt} ms";
        }
        DrawCenteredText(dc, pal, textEngine, _cachedSecTelStr, SecondaryCenter.X, secBaseY + 72f, 12f, FontWeight.Normal, secondary, tabular: true);
    }

    private static int RpsKey(double rps)
        => rps >= 1000.0 ? 1_000_000 + (int)Math.Round(rps / 100.0) : (int)Math.Round(rps);

    private static string FormatRps(double rps)
        => rps >= 1000.0
            ? string.Create(CultureInfo.InvariantCulture, $"{rps / 1000.0:0.0}k req/s")
            : string.Create(CultureInfo.InvariantCulture, $"{rps:0} req/s");

    private static void DrawCenteredText(
        DrawingContext dc,
        IllustrationRendererPalette pal,
        TextEngine? engine,
        string text,
        float cx,
        float y,
        float size,
        FontWeight weight,
        Color color,
        bool mono = false,
        bool tabular = false)
    {
        var layout = pal.GetTextSized(engine, text, size, weight, mono: mono, tabular: tabular);
        if (layout is not null)
        {
            IllustrationRendererPalette.DrawTextColor(dc, layout, new Point(cx - layout.Width * 0.5f, y), color);
        }
    }

    private static Point EvalQuad(Point p0, Point p1, Point p2, float t)
    {
        float u = 1f - t;
        return new Point(
            u * u * p0.X + 2f * u * t * p1.X + t * t * p2.X,
            u * u * p0.Y + 2f * u * t * p1.Y + t * t * p2.Y);
    }
}
