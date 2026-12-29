using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using AwAUI;
using AwAUI.Graphics;

namespace AwA.Arc.EclipseToggle;

/// <summary>Direction of an active vortex streak particle.</summary>
internal enum EclipseParticleKind : byte
{
    Inactive = 0,
    /// <summary>Blazing molten-gold flares erupting from the sun crescent right before totality.</summary>
    PreSpark = 1,
    /// <summary>Outward CCW spiral galaxy vortex bursting at totality (Light -> Dark).</summary>
    OutwardSpiral = 2,
    /// <summary>Inward CW reverse spiral vortex collapsing into the sun (Dark -> Light).</summary>
    InwardSpiral = 3,
}

/// <summary>Zero-allocation flat struct for one luminous curved motion streak particle.</summary>
internal struct EclipseVortexParticle
{
    public EclipseParticleKind Kind;
    /// <summary>Normalized radial distance from sun center in multiples of Moon radius (1.0 = Moon rim).</summary>
    public float Radius;
    /// <summary>Polar angle in radians (screen space: 0 = right, +pi/2 = down, -pi/2 = up).</summary>
    public float Angle;
    /// <summary>Radial velocity in Moon-radii per second.</summary>
    public float VelR;
    /// <summary>Angular velocity in radians per second (negative = CCW in screen Y-down, positive = CW).</summary>
    public float VelAngle;
    /// <summary>Seconds remaining before this staggered particle launches.</summary>
    public float Delay;
    /// <summary>Elapsed active time in seconds.</summary>
    public float Age;
    /// <summary>Total active lifetime in seconds.</summary>
    public float MaxLife;
    /// <summary>Starting normalized radius.</summary>
    public float StartRadius;
    /// <summary>Per-particle color spectrum offset (-0.10 .. +0.10).</summary>
    public float HueJitter;
    /// <summary>Visual width multiplier (0.65 .. 1.45).</summary>
    public float Thickness;
    /// <summary>Visual brightness multiplier (0.60 .. 1.25).</summary>
    public float Brightness;
    /// <summary>Streak trail length multiplier (0.75 .. 1.55).</summary>
    public float TailScale;
}

/// <summary>
/// Zero-allocation physics and choreography engine for <see cref="EclipseToggle"/>:
/// critically-damped toggle spring, interactive drag/scrub tracking, asymmetric Light->Dark vs Dark->Light
/// atmospheric &amp; sunrise curves, diamond-ring starburst, corona shimmer, a 2,640-slot particle pool (solar mane →
/// post-totality swirl, dawn in-fall), the 266-star field, and automatic 30fps idle Dark-mode pacing.
/// </summary>
internal sealed class EclipseVortexEngine
{
    public const int MaxParticles = 2640;
    public const int StarCount = EclipseStarfield.Count;
    private const int PreSparkSlots = 1600;
    private const int FreshSwirlSparks = 680;
    private const int InwardSwirlSparks = 1440;
    private const float SwirlFadeInSeconds = 0.05f;
    private const double IdleStarInterval = 1.0 / 30.0;

    private readonly EclipseVortexParticle[] _particles = new EclipseVortexParticle[MaxParticles];
    private readonly EclipseStarfield _starfield = new();

    private double _progress;
    private double _velProgress;
    private double _targetProgress;
    private bool _isDark;
    private bool _isDragging;

    // Asymmetric transition memory: +1 = Light->Dark trajectory, -1 = Dark->Light trajectory
    private int _transitionDir;
    private bool _outwardFired;
    private bool _inwardFired;
    private double _timeSinceTotality = 10.0;
    private double _timeSinceDawnBreak = 10.0;

    // Post-totality swirl field (measured from the reference with optical flow):
    // the whole spark cloud rotates rigidly counter-clockwise while expanding homologously away from the rim.
    private double _dragSpeed;
    // Dawn (Dark -> Light) timeline measured from the reference: slow crescent emergence, then the Moon slides away.
    private bool _scriptedDawn;
    private double _dawnStartP;
    private double _dawnGlideT;
    private double _dawnPhase = 1.0;
    public const double DawnGlideSeconds = 1.42;
    private float _swirlTime = 10f;
    private float _swirlOmega;
    private float _swirlLambda;
    private float _inwardTime = 10f;
    private float _inwardOmega;
    private float _inwardLambda;
    private float _inwardPull;

    // Smoothed atmospheric visual channels
    private double _skyDarkness;
    private double _sunriseWarmth;
    private double _silhouetteDip;
    private double _starFieldOpacity;
    private double _coronaIntensity;
    private double _diamondRingIntensity;
    private double _ambientTime;
    private double _idleStarAccum;
    private double _preSparkAccum;
    private int _preSparkCursor;
    private int _activeParticleCount;
    private int _preSparkCount;
    private int _outwardCount;
    private int _inwardCount;
    private uint _rng = 0xA93C1E7Du;

    public double Progress => _progress;
    public bool IsDark => _isDark;
    public bool IsDragging => _isDragging;
    public double SkyDarkness => _skyDarkness;
    public double SunriseWarmth => _sunriseWarmth;
    public double SilhouetteDip => _silhouetteDip;
    public double StarFieldOpacity => _starFieldOpacity;
    public double CoronaIntensity => _coronaIntensity;
    public double DiamondRingIntensity => _diamondRingIntensity;
    public double AmbientTime => _ambientTime;
    /// <summary>Seconds since the post-totality swirl began.</summary>
    public float SwirlTime => _swirlTime;
    /// <summary>Dawn progress in [0, 1] while night breaks (0 = ember crescent just emerging, 1 = full daylight).</summary>
    public double DawnPhase => _dawnPhase;
    /// <summary>Current rigid angular velocity of the swirl (rad/s, negative = counter-clockwise on screen).</summary>
    public float SwirlOmega => _swirlOmega;
    /// <summary>Current homologous radial expansion rate of the swirl (1/s, applied to distance from the rim).</summary>
    public float SwirlLambda => _swirlLambda;
    /// <summary>Seconds since the dawn inward swirl began.</summary>
    public float InwardTime => _inwardTime;
    /// <summary>Current rigid CW angular velocity of the dawn inward swirl (rad/s, positive = clockwise on screen).</summary>
    public float InwardOmega => _inwardOmega;
    /// <summary>Current homologous inward contraction rate of the dawn swirl (1/s).</summary>
    public float InwardLambda => _inwardLambda;
    /// <summary>Extra inward radial plunge velocity (Moon-radii/s) as dawn streaks dive into the Sun.</summary>
    public float InwardPull => _inwardPull;
    public int TransitionDirection => _transitionDir;
    public int ActiveParticleCount => _activeParticleCount;
    public int PreSparkCount => _preSparkCount;
    public int OutwardCount => _outwardCount;
    public int InwardCount => _inwardCount;
    /// <summary>
    /// Outer radius (Moon radii) where mane streaks fade out. A quick click lets the mane plume out to ~2.75 R as in
    /// the reference; a slow hand-drag keeps it compact so streaks never look stretched.
    /// </summary>
    public float ManeReach => _isDragging && _dragSpeed < 1.2 ? 2.25f : 2.85f;

    public ReadOnlySpan<EclipseVortexParticle> Particles => _particles;
    public ReadOnlySpan<EclipseStar> Stars => _starfield.Stars;

    public EclipseToggleState CaptureState() => new(
        _isDark,
        _progress,
        _skyDarkness,
        _sunriseWarmth,
        _coronaIntensity,
        _activeParticleCount);

    public void Initialize(bool isDark)
    {
        _isDark = isDark;
        _progress = isDark ? 1.0 : 0.0;
        _targetProgress = _progress;
        _velProgress = 0.0;
        _transitionDir = isDark ? 1 : -1;
        _outwardFired = isDark;
        _inwardFired = !isDark;
        _timeSinceTotality = isDark ? 10.0 : 0.0;
        _timeSinceDawnBreak = !isDark ? 10.0 : 0.0;
        _skyDarkness = isDark ? 1.0 : 0.0;
        _sunriseWarmth = 0.0;
        _silhouetteDip = 0.0;
        _starFieldOpacity = isDark ? 1.0 : 0.0;
        _coronaIntensity = isDark ? 0.68 : 0.0;
        _diamondRingIntensity = 0.0;
        _idleStarAccum = 0.0;
        _swirlTime = 10f;
        _scriptedDawn = false;
        _dawnPhase = isDark ? 0.0 : 1.0;
        _swirlOmega = 0f;
        _swirlLambda = 0f;
        _inwardTime = 10f;
        _inwardOmega = 0f;
        _inwardLambda = 0f;
        _inwardPull = 0f;
        _starfield.Reset(isDark);
        ClearParticles();
    }

    public void SetDark(bool isDark, bool fullMotion)
    {
        if (!fullMotion)
        {
            Initialize(isDark);
            return;
        }

        bool changed = _isDark != isDark || Math.Abs(_targetProgress - (isDark ? 1.0 : 0.0)) > 0.01;
        _isDark = isDark;
        _targetProgress = isDark ? 1.0 : 0.0;
        _idleStarAccum = 0.0;

        if (!changed) return;

        if (isDark)
        {
            _transitionDir = 1;
            _outwardFired = false;
            _inwardFired = false;
            _timeSinceTotality = 0.0;
        }
        else
        {
            _transitionDir = -1;
            _inwardFired = false;
            _outwardFired = false;
            _timeSinceDawnBreak = 0.0;
            _scriptedDawn = true;
            _dawnStartP = _progress;
            _dawnGlideT = 0.0;
            _velProgress = 0.0;
            if (_progress > 0.55)
            {
                SpawnInwardVortex();
            }
        }
    }

    public void BeginDrag()
    {
        _isDragging = true;
        _scriptedDawn = false;
        _velProgress = 0.0;
        _idleStarAccum = 0.0;
        if (_isDark)
        {
            _transitionDir = -1;
            _inwardFired = false;
        }
        else
        {
            _transitionDir = 1;
            _outwardFired = false;
        }
    }

    public void UpdateDrag(double normalizedProgress)
    {
        double clamped = Math.Clamp(normalizedProgress, 0.0, 1.0);
        double delta = clamped - _progress;
        _dragSpeed = Math.Max(_dragSpeed, Math.Abs(delta) * 60.0);
        _progress = clamped;
        _targetProgress = clamped;

        if (delta > 0.002) _transitionDir = 1;
        else if (delta < -0.002) _transitionDir = -1;

        if (_isDark && !_inwardFired && _progress < 0.90)
        {
            _timeSinceDawnBreak = 0.0;
            SpawnInwardVortex();
        }
        if (!_isDark && !_outwardFired && _progress >= 0.955)
        {
            _timeSinceTotality = 0.0;
            SpawnOutwardVortex();
        }
    }

    public bool EndDrag(bool commitDark, bool fullMotion)
    {
        _isDragging = false;
        _idleStarAccum = 0.0;
        bool changed = _isDark != commitDark;
        _isDark = commitDark;
        _targetProgress = commitDark ? 1.0 : 0.0;

        if (!fullMotion)
        {
            Initialize(commitDark);
            return changed;
        }

        if (commitDark)
        {
            _transitionDir = 1;
            if (!_outwardFired && _progress >= 0.95)
            {
                _timeSinceTotality = 0.0;
                SpawnOutwardVortex();
            }
        }
        else
        {
            _transitionDir = -1;
            if (changed && !_inwardFired)
            {
                _timeSinceDawnBreak = 0.0;
                SpawnInwardVortex();
            }
        }
        return changed;
    }

    public bool HasActiveTransition()
    {
        if (_isDragging) return true;
        if (Math.Abs(_progress - _targetProgress) > 0.0005 || Math.Abs(_velProgress) > 0.001) return true;
        if (_activeParticleCount > 0) return true;
        if (Math.Abs(_skyDarkness - (_isDark ? 1.0 : 0.0)) > 0.002) return true;
        if (_sunriseWarmth > 0.002 || _silhouetteDip > 0.002 || _diamondRingIntensity > 0.002) return true;
        if (_isDark && _timeSinceTotality < 3.6) return true;
        if (_starfield.HasMoving) return true;
        return false;
    }

    public bool NeedsAnimation(bool fullMotion)
    {
        if (!fullMotion) return false;
        if (HasActiveTransition()) return true;
        // Idle Dark mode has gentle twinkling stars & breathing corona (paced at 30fps!)
        return _isDark && _starFieldOpacity > 0.01;
    }

    public void SnapAll()
    {
        Initialize(_isDark);
    }

    /// <summary>Advances the simulation by <paramref name="dt"/> seconds. Returns false when idle 30fps pacing skips a frame.</summary>
    public bool Step(double dt, bool fullMotion)
    {
        if (!fullMotion)
        {
            SnapAll();
            return true;
        }
        if (dt <= 0.0) return false;

        // Pace idle Dark-mode twinkling stars to 30fps while keeping active drags/transitions/vortex at full 60fps!
        if (!HasActiveTransition())
        {
            _idleStarAccum += dt;
            if (_idleStarAccum < IdleStarInterval * 0.9)
            {
                return false;
            }
            dt = _idleStarAccum;
            _idleStarAccum = 0.0;
        }
        else
        {
            _idleStarAccum = 0.0;
        }

        dt = Math.Min(dt, 0.05);
        _ambientTime += dt;

        // 1. Critically-damped toggle spring (~0.52s silky glide on click)
        double prevProgress = _progress;
        if (_scriptedDawn && !_isDragging)
        {
            // Reference timeline: the Moon eases back ~32% (the ember crescent opens), lingers while the crescent warms
            // to amber, then slides smoothly all the way left as daylight returns.
            _dawnGlideT += dt;
            double t = _dawnGlideT;
            double shape;
            if (t < 0.55)
            {
                double a = 1.0 - t / 0.55;
                shape = 1.0 - 0.32 * (1.0 - a * a);
            }
            else if (t < 1.05)
            {
                shape = 0.68 - 0.06 * SmoothStep(0.55, 1.05, t);
            }
            else
            {
                shape = 0.62 * (1.0 - SmoothStep(1.05, DawnGlideSeconds, t));
            }
            _progress = _dawnStartP * shape;
            if (_dawnGlideT >= DawnGlideSeconds)
            {
                _progress = 0.0;
                _velProgress = 0.0;
                _scriptedDawn = false;
            }
        }
        else if (!_isDragging)
        {
            double omega = _targetProgress > 0.5 ? 10.2 : 9.4;
            CriticallyDampedStep(ref _progress, ref _velProgress, _targetProgress, omega, dt);
            if (Math.Abs(_progress - _targetProgress) < 0.0006 && Math.Abs(_velProgress) < 0.001)
            {
                _progress = _targetProgress;
                _velProgress = 0.0;
            }
        }

        double p = Math.Clamp(_progress, 0.0, 1.0);
        double velocity = (p - prevProgress) / Math.Max(dt, 0.001);
        _dragSpeed *= Math.Exp(-10.0 * dt);

        // 2. Trigger totality outward galaxy burst right as Moon locks over Sun (p >= 0.945)!
        if (_transitionDir > 0 && !_outwardFired && p >= 0.945)
        {
            _timeSinceTotality = 0.0;
            SpawnOutwardVortex();
        }
        if (_outwardFired && p >= 0.90)
        {
            _timeSinceTotality += dt;
        }
        if (_transitionDir < 0)
        {
            _timeSinceDawnBreak += dt;
        }

        // 3. Intense pre-totality molten-gold spark eruption around the right crescent (0.48 -> 0.96, matches t=1.85!)
        if (_transitionDir > 0 && !_outwardFired && p > 0.48 && p < 0.965 && (velocity > 0.04 || _dragSpeed > 0.04))
        {
            // Sparse sparks first (t≈1.70 s), swelling into a dense mane of hundreds of streaks right before totality.
            double intensity = SmoothStep(0.50, 0.93, p);
            double rate = 240.0 + 10500.0 * Math.Pow(intensity, 1.5);
            _preSparkAccum += dt * rate;
            while (_preSparkAccum >= 1.0)
            {
                _preSparkAccum -= 1.0;
                SpawnPreSpark((float)p);
            }
        }
        else
        {
            _preSparkAccum = 0.0;
        }

        // 3b. Dawn phase: time-driven (≈1.9 s to full daylight) but never ahead of how far the Moon has uncovered the Sun.
        if (_transitionDir < 0)
        {
            double byTime = _timeSinceDawnBreak / 1.9;
            double byExposure = 1.25 * (1.0 - p) + 0.15;
            _dawnPhase = Math.Clamp(Math.Min(byTime, byExposure), 0.0, 1.0);
        }
        else
        {
            _dawnPhase = 0.0;
        }

        // 4. Atmospheric sky darkness curve
        double targetSkyDark;
        if (_transitionDir >= 0)
        {
            // Reference: dusk deepens only to ~0.78 while the Moon closes in; night falls at the instant of totality.
            targetSkyDark = _outwardFired ? 1.0 : 0.80 * Math.Pow(Math.Clamp((p - 0.15) / 0.80, 0.0, 1.0), 1.1);
        }
        else
        {
            // During Dark->Light, sky lags gracefully with twilight lavender/peach before lifting to crisp white!
            targetSkyDark = 1.0 - SmoothStep(0.42, 0.98, _dawnPhase);
        }
        double skyRate = _transitionDir < 0 ? 9.0 : _outwardFired ? 45.0 : 19.0;
        _skyDarkness += (targetSkyDark - _skyDarkness) * (1.0 - Math.Exp(-skyRate * dt));
        if (Math.Abs(_skyDarkness - targetSkyDark) < 0.001) _skyDarkness = targetSkyDark;

        // 5. Sunrise warmth & near-black silhouette contrast during Dark -> Light
        double targetSunrise = 0.0;
        double targetSilhouette = 0.0;
        if (_transitionDir < 0)
        {
            double emerged = SmoothStep(0.998, 0.94, p);
            targetSunrise = emerged * (1.0 - SmoothStep(0.64, 1.0, _dawnPhase));
            targetSilhouette = emerged * (1.0 - SmoothStep(0.30, 0.62, _dawnPhase));
        }
        _sunriseWarmth += (targetSunrise - _sunriseWarmth) * (1.0 - Math.Exp(-12.0 * dt));
        _silhouetteDip += (targetSilhouette - _silhouetteDip) * (1.0 - Math.Exp(-24.0 * dt));
        if (_sunriseWarmth < 0.001 && targetSunrise == 0.0) _sunriseWarmth = 0.0;
        if (_silhouetteDip < 0.001 && targetSilhouette == 0.0) _silhouetteDip = 0.0;

        // 6. Subtle hot crescent rim bloom right before totality (no long lingering cross flare on the dark Moon)
        double targetDiamond = 0.0;
        if (_transitionDir > 0)
        {
            if (p > 0.78 && !_outwardFired)
            {
                targetDiamond = SmoothStep(0.78, 0.945, p) * 0.72;
            }
            else if (_outwardFired && _timeSinceTotality < 0.14)
            {
                targetDiamond = 0.75 * Math.Exp(-_timeSinceTotality * 26.0);
            }
        }
        _diamondRingIntensity += (targetDiamond - _diamondRingIntensity) * (1.0 - Math.Exp(-32.0 * dt));
        if (_diamondRingIntensity < 0.002 && targetDiamond == 0.0) _diamondRingIntensity = 0.0;

        // 7. Total eclipse corona: luminous at totality, calm delicate ring at rest, vanishes immediately on Dark->Light break
        double targetCorona = 0.0;
        if (_transitionDir >= 0 && p > 0.91)
        {
            double lockMask = SmoothStep(0.91, 0.992, p);
            double burstBoost = _outwardFired ? Math.Exp(-_timeSinceTotality * 1.05) * 0.48 : 0.0;
            double breath = Math.Sin(_ambientTime * 1.35) * 0.028;
            targetCorona = lockMask * (0.68 + burstBoost + breath);
        }
        double coronaRate = _transitionDir < 0 ? 38.0 : 14.0;
        _coronaIntensity += (targetCorona - _coronaIntensity) * (1.0 - Math.Exp(-coronaRate * dt));
        if (_coronaIntensity < 0.002 && targetCorona == 0.0) _coronaIntensity = 0.0;

        // 8. Step unified living starfield (CCW spiral landing -> living twinkle -> radial wave CW peel-off!)
        _starfield.Step((float)dt);
        _starFieldOpacity = _starfield.VisibleFraction;

        // 9. Advance all swirling vortex particles (zero-alloc tight span loop)
        _swirlTime += (float)dt;
        EvaluateSwirlField(_swirlTime, out _swirlOmega, out _swirlLambda);
        _inwardTime += (float)dt;
        EvaluateInwardField(_inwardTime, out _inwardOmega, out _inwardLambda, out _inwardPull);

        if (_activeParticleCount > 0)
        {
            StepParticles((float)dt);
        }

        return true;
    }

    /// <summary>
    /// Swirl field measured from the reference: rigid CCW rotation ω ≈ −1.48 rad/s for ~0.85 s, then slowing
    /// (−1.0 at 1.1 s, −0.7 at 1.45 s); homologous expansion λ ≈ 1.85/s decaying to ≈ 0.12/s.
    /// </summary>
    public static void EvaluateSwirlField(float t, out float omega, out float lambda)
    {
        float ramp = Math.Clamp(t / 0.05f, 0f, 1f);
        ramp = ramp * ramp * (3f - 2f * ramp);
        float slow = t < 0.85f ? 1f : MathF.Exp(-(t - 0.85f) * 1.25f);
        omega = -1.48f * ramp * slow;
        lambda = 0.12f + 1.68f * MathF.Exp(-MathF.Max(0f, t - 0.20f) * 2.5f);
    }

    /// <summary>
    /// Dawn (Dark → Light) inward vortex field measured with optical flow on reference frames t = 6.30..8.30 s:
    /// rigid CW rotation ω ramps +1.05 → +2.10 → +3.05 rad/s while homologous inward contraction λ ramps
    /// 0.45 → 1.45 → 2.25/s with a steep final radial plunge into the Sun so late streaks become short radial needles.
    /// </summary>
    public static void EvaluateInwardField(float t, out float omega, out float lambda, out float pull)
    {
        float x = MathF.Max(0f, t);
        float ramp = SmoothStep(0.10f, 0.65f, x);
        float late = SmoothStep(1.55f, 2.25f, x);
        omega = 0.90f + 1.15f * ramp + 0.80f * late;
        lambda = 0.24f + 0.72f * SmoothStep(0.50f, 1.65f, x) + 0.75f * late;
        pull = 0.14f + 0.42f * SmoothStep(0.75f, 1.65f, x) + 1.85f * late;
    }

    /// <summary>
    /// At totality the solar mane does not disappear: every live mane streak keeps its position and joins the
    /// swirl, and fresh sparks keep erupting from the rim (denser on the right and lower-left lobes, with a
    /// power-law speed distribution so slow inner sparks keep orbiting near the corona instead of leaving a hollow ring).
    /// </summary>
    public void SpawnOutwardVortex()
    {
        _outwardFired = true;
        _swirlTime = 0f;
        _starfield.BeginLanding();
        ref EclipseVortexParticle pRef = ref MemoryMarshal.GetArrayDataReference(_particles);

        // 1. Convert the live mane into swirl particles *without a visible seam*: every streak keeps its position,
        //    its current outward speed and its opacity from the mane pass.
        float maneReach = ManeReach;
        for (int i = MaxParticles - PreSparkSlots; i < MaxParticles; i++)
        {
            ref var pt = ref Unsafe.Add(ref pRef, i);
            if (pt.Kind != EclipseParticleKind.PreSpark) continue;
            float maneAlpha = ManeAlpha(pt, maneReach);
            if (maneAlpha < 0.06f)
            {
                pt.Kind = EclipseParticleKind.Inactive;
                continue;
            }
            pt.Kind = EclipseParticleKind.OutwardSpiral;
            pt.Age = SwirlFadeInSeconds;                    // already fully faded in
            pt.Delay = 0f;
            pt.MaxLife = pt.Age + 0.75f + NextRand() * 1.25f;
            pt.Brightness = Math.Clamp(pt.Brightness * maneAlpha * 1.08f, 0.15f, 1.15f);
            // Keep slow inner streaks close to the rim so r = 1.1..1.6 R stays populated like the reference!
            pt.VelR = pt.VelR * (0.28f + 0.52f * NextRand());
            pt.VelAngle = 0.84f + NextRand() * 0.34f;       // per-particle multiplier on the rigid ω
            pt.HueJitter = (NextRand() - 0.5f) * 0.32f;
            pt.TailScale = 0.75f + NextRand() * 0.70f;
        }

        // 2. Fresh sparks erupting from the rim: ~75% burst within 0.24 s (two-armed pinwheel matching the reference),
        //    plus ~25% slower rim-hugging sparks delayed up to 0.58 s so the inner ring around the corona never hollows out.
        for (int i = 0; i < FreshSwirlSparks; i++)
        {
            ref var pt = ref Unsafe.Add(ref pRef, i);
            bool innerKeeper = i >= (FreshSwirlSparks * 3) / 4;
            float lobe = NextRand();
            float angle;
            if (innerKeeper)
            {
                angle = NextRand() * MathF.PI * 2f;
            }
            else if (lobe < 0.68f) angle = -0.46f + Gaussian() * 0.44f;     // concentrated upper-right blazing plume (1-2 o'clock)
            else if (lobe < 0.90f) angle = 2.52f + Gaussian() * 0.40f;      // lower-left arm
            else angle = NextRand() * MathF.PI * 2f;                        // sparse everywhere

            pt.Kind = EclipseParticleKind.OutwardSpiral;
            pt.StartRadius = 0.98f + 0.07f * NextRand();
            pt.Radius = innerKeeper
                ? pt.StartRadius + MathF.Pow(NextRand(), 2.2f) * 0.28f
                : pt.StartRadius + MathF.Pow(NextRand(), 2.0f) * 0.52f;
            pt.Angle = angle;
            pt.VelR = innerKeeper
                ? 0.04f + 0.55f * MathF.Pow(NextRand(), 2.2f)
                : 0.18f + 3.10f * MathF.Pow(NextRand(), 2.1f);
            pt.VelAngle = 0.84f + NextRand() * 0.34f;
            pt.Delay = innerKeeper
                ? 0.14f + NextRand() * 0.52f
                : MathF.Pow(NextRand(), 1.6f) * 0.24f;
            pt.Age = 0f;
            pt.MaxLife = innerKeeper
                ? 1.05f + NextRand() * 0.85f
                : 0.75f + NextRand() * 1.25f;
            pt.HueJitter = (NextRand() - 0.5f) * 0.32f;
            pt.Thickness = 0.62f + NextRand() * 0.78f;
            pt.Brightness = RandomSparkBrightness();
            pt.TailScale = innerKeeper ? (0.65f + NextRand() * 0.55f) : (0.75f + NextRand() * 0.70f);
        }
        // Clear any lingering InwardSpiral slots left over from a rapid reverse click so CW/CCW streams never collide!
        for (int i = FreshSwirlSparks; i < MaxParticles - PreSparkSlots; i++)
        {
            Unsafe.Add(ref pRef, i).Kind = EclipseParticleKind.Inactive;
        }
        RecountActiveParticles();
    }

    /// <summary>Spawns the optical-flow-matched CW inward reverse swirl and initiates the inner-to-outer star peel-off wave.</summary>
    public void SpawnInwardVortex()
    {
        _inwardFired = true;
        _inwardTime = 0f;
        _starfield.BeginDeparture();
        // Clear any lingering PreSpark / OutwardSpiral particles on rapid Dark -> Light click!
        ClearParticles();
        ref EclipseVortexParticle pRef = ref MemoryMarshal.GetArrayDataReference(_particles);

        for (int i = 0; i < InwardSwirlSparks; i++)
        {
            ref var pt = ref Unsafe.Add(ref pRef, i);
            float u1 = NextRand();
            float u2 = NextRand();
            float u3 = NextRand();
            float u4 = NextRand();

            float baseAngle = (i / (float)InwardSwirlSparks) * (MathF.PI * 2f) + (u1 - 0.5f) * 0.38f;
            // Stratified radii from 1.25 R out to 5.4 R so the field stays full through lavender (+1.3s) and shrinks
            // cleanly to tight rim-hugging coral needles at +2.1..2.3 s (measured from reference frames 6.30..8.30 s).
            float startR = 1.25f + MathF.Pow(u2, 0.80f) * 4.25f;

            pt.Kind = EclipseParticleKind.InwardSpiral;
            pt.StartRadius = startR;
            pt.Radius = startR;
            pt.Angle = baseAngle;
            pt.VelR = 0.76f + 0.46f * u3;          // per-particle multiplier on inward radial speed
            pt.VelAngle = 0.84f + 0.34f * u4;      // per-particle multiplier on rigid CW ω
            // Staggered spawn: appears around +0.35 s, peaks +0.6..1.4 s, final coral needles plunge at +2.1..2.3 s.
            pt.Delay = 0.18f + MathF.Pow(NextRand(), 1.25f) * 1.05f + MathF.Max(0f, (startR - 1.3f) * 0.045f);
            pt.Age = 0f;
            pt.MaxLife = 2.45f + NextRand() * 0.65f;
            pt.HueJitter = (NextRand() - 0.5f) * 0.22f;
            pt.Thickness = 0.58f + NextRand() * 0.68f;
            pt.Brightness = 0.38f + 0.64f * MathF.Pow(NextRand(), 0.78f);
            pt.TailScale = 0.70f + NextRand() * 0.62f;
        }
        RecountActiveParticles();
    }

    /// <summary>
    /// One straight radial streak of the pre-totality solar mane: emitted from the Sun's rim, fanning out from the
    /// Sun centre. The fan starts on the exposed right crescent and wraps around the top and bottom limbs (and
    /// behind the Moon) as the Moon closes in, exactly like the reference at t ≈ 1.77–1.93 s.
    /// </summary>
    private void SpawnPreSpark(float progress)
    {
        int slot = MaxParticles - PreSparkSlots + (_preSparkCursor++ % PreSparkSlots);
        ref var pt = ref _particles[slot];

        // Never recycle a streak that is still clearly visible: at peak emission the ring buffer is full, and
        // overwriting live streaks made them blink out mid-flight. Dropping the spawn keeps the mane density capped.
        if (_particles[slot].Kind != EclipseParticleKind.Inactive && ManeAlpha(_particles[slot], ManeReach) > 0.06f)
        {
            return;
        }

        float grow = Math.Clamp((progress - 0.50f) / 0.44f, 0f, 1f);
        // Reference (t ≈ 1.70–1.88 s): ≥ 85 % of the mane energy sits on the exposed right half, peaking up-right;
        // the left only gets the thin lower-left fan. So the fan opens to ±100°, not all the way round.
        float spread = 0.95f + 0.80f * grow;                 // half-angle: ±54° -> ±100°
        float r = NextRand();
        float side = NextRand() < 0.5f ? -1f : 1f;
        float angle = side * spread * MathF.Pow(r, 1.25f) - 0.28f * grow;   // denser toward the exposed right limb, leaning upward
        // Fuller plumes above and below the crescent (like the reference): resample once if we landed near 3 o'clock.
        if (MathF.Abs(MathF.Sin(angle)) < 0.45f && NextRand() < 0.45f)
        {
            angle = side * spread * MathF.Pow(NextRand(), 1.1f);
        }
        // As the Moon closes in, a share of the mane wraps all the way round and fans out past the Moon's left limb.
        if (grow > 0.35f && NextRand() < 0.16f * grow)
        {
            angle = 2.15f + 0.85f * NextRand();   // lower-left arm only (seed of the two-armed swirl)
        }
        angle += (NextRand() - 0.5f) * 0.10f;

        pt.Kind = EclipseParticleKind.PreSpark;
        pt.StartRadius = 0.93f + NextRand() * 0.06f;
        pt.Radius = pt.StartRadius;
        pt.Angle = angle;
        // Fast launch with strong drag: most streaks travel ~0.4–1.0 Moon radii, the fastest ~2, so the mane's
        // energy falls off like the reference (≈ 52 % within 1.75 R, 31 % to 2.25 R, 15 % to 2.75 R).
        pt.VelR = (1.6f + 6.4f * MathF.Pow(NextRand(), 2.0f)) * (0.85f + 0.30f * grow);
        // Streaks wrapping behind the Moon must travel farther to emerge past its left limb.
        float behind = Math.Clamp((MathF.Abs(angle) - 1.9f) / 1.1f, 0f, 1f);
        pt.VelR *= 1f + 0.55f * behind;
        pt.VelAngle = 0.40f + 0.35f * NextRand();             // clockwise lean: top streaks tilt right, bottom ones left
        pt.Delay = 0f;
        pt.Age = 0f;
        pt.MaxLife = 0.30f + NextRand() * 0.32f;
        pt.HueJitter = NextRand();
        pt.Thickness = 0.70f + NextRand() * 0.75f;
        pt.Brightness = 0.70f + NextRand() * 0.30f;
        pt.TailScale = 0.45f + NextRand() * 1.10f;
        _preSparkCount++;
        _activeParticleCount++;   // exact counts are re-established by the next StepParticles pass
    }

    /// <summary>Wide, bottom-heavy brightness spread: a few blazing sparks over many dim ones (as in the reference).</summary>
    private float RandomSparkBrightness() => 0.32f + 0.72f * MathF.Pow(NextRand(), 0.78f);

    /// <summary>Approximate standard normal sample (Irwin–Hall, 4 terms), allocation-free.</summary>
    private float Gaussian() => (NextRand() + NextRand() + NextRand() + NextRand() - 2f) * 1.7320508f;

    /// <summary>Opacity of a mane streak, shared by the renderer and the totality hand-off so the two never disagree.</summary>
    internal static float ManeAlpha(in EclipseVortexParticle pt, float reach)
    {
        float lifeT = Math.Clamp(pt.Age / MathF.Max(0.01f, pt.MaxLife), 0f, 1f);
        float fade = 1f - SmoothStep(0.62f, 1.0f, lifeT);
        float fadeIn = SmoothStep(0f, 0.08f, lifeT);
        float reachFade = 1f - SmoothStep(reach - 0.55f, reach, pt.Radius);
        return fade * fadeIn * reachFade * pt.Brightness;
    }

    /// <summary>Opacity of a post-totality swirl spark: keeps surviving sparks luminous as count thins out over time.</summary>
    internal static float SwirlAlpha(in EclipseVortexParticle pt)
    {
        float lifeT = Math.Clamp(pt.Age / MathF.Max(0.01f, pt.MaxLife), 0f, 1f);
        return SmoothStep(0f, SwirlFadeInSeconds, pt.Age)
            * MathF.Exp(-pt.Age * 0.58f)
            * (1f - SmoothStep(0.58f, 1f, lifeT))
            * pt.Brightness;
    }

    private void StepParticles(float dt)
    {
        int pre = 0, outward = 0, inward = 0;
        float preDrag = MathF.Exp(-4.2f * dt);
        float swirlKickDrag = MathF.Exp(-2.6f * dt);

        ref EclipseVortexParticle pRef = ref MemoryMarshal.GetArrayDataReference(_particles);
        for (int i = 0; i < MaxParticles; i++)
        {
            ref var pt = ref Unsafe.Add(ref pRef, i);
            var kind = pt.Kind;
            if (kind == EclipseParticleKind.Inactive) continue;

            if (pt.Delay > 0f)
            {
                pt.Delay -= dt;
                if (kind == EclipseParticleKind.PreSpark) pre++;
                else if (kind == EclipseParticleKind.OutwardSpiral) outward++;
                else inward++;
                continue;
            }

            pt.Age += dt;
            if (pt.Age >= pt.MaxLife)
            {
                pt.Kind = EclipseParticleKind.Inactive;
                continue;
            }

            if (kind == EclipseParticleKind.PreSpark)
            {
                pt.Radius += pt.VelR * dt;
                pt.VelR *= preDrag;
                pre++;
            }
            else if (kind == EclipseParticleKind.OutwardSpiral)
            {
                // Rigid CCW rotation + homologous outward drift + a decaying launch kick.
                pt.Radius += (_swirlLambda * MathF.Max(0f, pt.Radius - 0.95f) + pt.VelR) * dt;
                pt.Angle += _swirlOmega * pt.VelAngle * dt;
                pt.VelR *= swirlKickDrag;
                outward++;
            }
            else // InwardSpiral
            {
                // Optical-flow-matched rigid CW rotation + homologous inward contraction + late radial plunge into Sun.
                float vr = -(_inwardLambda * MathF.Max(0f, pt.Radius - 0.88f) + _inwardPull) * pt.VelR;
                pt.Radius += vr * dt;
                pt.Angle += _inwardOmega * pt.VelAngle * dt;

                if (pt.Radius <= 0.88f)
                {
                    pt.Kind = EclipseParticleKind.Inactive;
                }
                else
                {
                    inward++;
                }
            }
        }

        _preSparkCount = pre;
        _outwardCount = outward;
        _inwardCount = inward;
        _activeParticleCount = pre + outward + inward;
    }

    private void ClearParticles()
    {
        Array.Clear(_particles);
        _preSparkCount = 0;
        _outwardCount = 0;
        _inwardCount = 0;
        _activeParticleCount = 0;
    }

    private void RecountActiveParticles()
    {
        int pre = 0, outward = 0, inward = 0;
        for (int i = 0; i < MaxParticles; i++)
        {
            switch (_particles[i].Kind)
            {
                case EclipseParticleKind.PreSpark: pre++; break;
                case EclipseParticleKind.OutwardSpiral: outward++; break;
                case EclipseParticleKind.InwardSpiral: inward++; break;
            }
        }
        _preSparkCount = pre;
        _outwardCount = outward;
        _inwardCount = inward;
        _activeParticleCount = pre + outward + inward;
    }

    /// <summary>
    /// Swirl colour over time since totality (measured mean colour of the spark cloud in the reference):
    /// blazing gold → fiery orange → coral → hot rose-magenta → electric purple → vivid violet over ~1.5 s.
    /// </summary>
    public static Color EvaluateSwirlColor(float u)
    {
        float x = Math.Clamp(u, 0f, 1f);
        if (x < 0.16f) return LerpColor(new Color(1.00f, 0.84f, 0.46f), new Color(1.00f, 0.50f, 0.15f), x / 0.16f);
        if (x < 0.34f) return LerpColor(new Color(1.00f, 0.50f, 0.15f), new Color(0.98f, 0.38f, 0.30f), (x - 0.16f) / 0.18f);
        if (x < 0.54f) return LerpColor(new Color(0.98f, 0.38f, 0.30f), new Color(0.95f, 0.28f, 0.48f), (x - 0.34f) / 0.20f);
        if (x < 0.72f) return LerpColor(new Color(0.95f, 0.28f, 0.48f), new Color(0.80f, 0.30f, 0.78f), (x - 0.54f) / 0.18f);
        if (x < 0.88f) return LerpColor(new Color(0.80f, 0.30f, 0.78f), new Color(0.60f, 0.36f, 0.98f), (x - 0.72f) / 0.16f);
        return LerpColor(new Color(0.60f, 0.36f, 0.98f), new Color(0.54f, 0.52f, 1.00f), (x - 0.88f) / 0.12f);
    }

    /// <summary>
    /// Evaluates the reverse CW inward vortex color over both dark dusk sky (indigo->magenta->gold)
    /// and brightening white sky (vivid coral-rose / vermilion / tangerine / outer violet ink streaks).
    /// </summary>
    public static Color EvaluateInwardColor(float radialFactor, float skyLightness)
    {
        float r = Math.Clamp(radialFactor, 0f, 1f);
        Color darkPalette;
        if (r < 0.26f) darkPalette = LerpColor(new Color(1.00f, 0.84f, 0.42f), new Color(0.98f, 0.54f, 0.30f), r / 0.26f);
        else if (r < 0.54f) darkPalette = LerpColor(new Color(0.98f, 0.54f, 0.30f), new Color(0.92f, 0.30f, 0.56f), (r - 0.26f) / 0.28f);
        else if (r < 0.80f) darkPalette = LerpColor(new Color(0.92f, 0.30f, 0.56f), new Color(0.60f, 0.38f, 0.96f), (r - 0.54f) / 0.26f);
        else darkPalette = LerpColor(new Color(0.60f, 0.38f, 0.96f), new Color(0.52f, 0.60f, 1.00f), (r - 0.80f) / 0.20f);

        Color lightPalette;
        if (r < 0.30f) lightPalette = LerpColor(new Color(0.96f, 0.58f, 0.18f), new Color(0.95f, 0.38f, 0.22f), r / 0.30f);
        else if (r < 0.68f) lightPalette = LerpColor(new Color(0.95f, 0.38f, 0.22f), new Color(0.92f, 0.26f, 0.38f), (r - 0.30f) / 0.38f);
        else lightPalette = LerpColor(new Color(0.92f, 0.26f, 0.38f), new Color(0.58f, 0.36f, 0.90f), (r - 0.68f) / 0.32f);

        float blend = SmoothStep(0.35f, 0.76f, skyLightness);
        return LerpColor(darkPalette, lightPalette, blend);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private float NextRand() => NextRand(ref _rng);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static float NextRand(ref uint state)
    {
        state ^= state << 13;
        state ^= state >> 17;
        state ^= state << 5;
        return (state & 0x00FFFFFFu) * (1f / 16777216f);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static void CriticallyDampedStep(ref double value, ref double velocity, double target, double omega, double dt)
    {
        double e = Math.Exp(-omega * dt);
        double dx = value - target;
        double b = velocity + omega * dx;
        double nextDx = (dx + b * dt) * e;
        double nextV = (b - omega * (dx + b * dt)) * e;
        value = target + nextDx;
        velocity = nextV;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static double SmoothStep(double e0, double e1, double x)
    {
        double t = Math.Clamp((x - e0) / (e1 - e0), 0.0, 1.0);
        return t * t * (3.0 - 2.0 * t);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static float SmoothStep(float e0, float e1, float x)
    {
        float t = Math.Clamp((x - e0) / (e1 - e0), 0f, 1f);
        return t * t * (3f - 2f * t);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Color LerpColor(Color a, Color b, float t)
    {
        float k = Math.Clamp(t, 0f, 1f);
        return new Color(
            a.R + (b.R - a.R) * k,
            a.G + (b.G - a.G) * k,
            a.B + (b.B - a.B) * k,
            a.A + (b.A - a.A) * k);
    }
}
