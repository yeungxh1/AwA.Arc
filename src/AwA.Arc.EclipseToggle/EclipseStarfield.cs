using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Threading;
using AwAUI;
using AwAUI.Graphics;

namespace AwA.Arc.EclipseToggle;

/// <summary>Visual class of a background star.</summary>
internal enum EclipseStarTier : byte
{
    /// <summary>Faint coloured pinpoint dust (the bulk of the field).</summary>
    Dust = 0,
    /// <summary>Brighter pinpoint with a small soft glow.</summary>
    Medium = 1,
    /// <summary>Brightest stars with a glow and long hairline 4-point diffraction spikes.</summary>
    Hero = 2,
}

/// <summary>Lifecycle phase of a background star, synchronized with the eclipse vortex.</summary>
internal enum EclipseStarPhase : byte
{
    Hidden = 0,
    /// <summary>Arriving as a decelerating CCW vortex needle whose tail shrinks into a pinpoint.</summary>
    Landing = 1,
    /// <summary>Resting in Dark mode with a gentle twinkle (heroes scintillate their spikes).</summary>
    Resting = 2,
    /// <summary>Stretching back into a CW needle accelerating inward until it is swallowed by the Sun.</summary>
    Departing = 3,
}

/// <summary>One background star: immutable look + rest position, and a tiny mutable lifecycle state.</summary>
internal struct EclipseStar
{
    /// <summary>Normalized stage rest position in [0, 1].</summary>
    public float RestU;
    public float RestV;
    /// <summary>Approximate distance from the Sun in Moon radii on the reference 4:3 stage (drives wave timing).</summary>
    public float RefR;
    /// <summary>Core radius in logical px on a 640 px wide stage.</summary>
    public float Size;
    public float Brightness;
    public float Phase;
    public float TwinkleSpeed;
    public float ScintSpeed;
    /// <summary>Angular sweep (rad) of the CCW landing arc.</summary>
    public float Sweep;
    public float Jitter;
    /// <summary>0 white, 1 pale blue, 2 warm, 3 lavender.</summary>
    public byte Tint;
    public EclipseStarTier Tier;

    public EclipseStarPhase State;
    public float Delay;
    public float T;
}

/// <summary>
/// Zero-allocation starfield simulation. Stars are born from the outward vortex (decelerating needles that freeze
/// into pinpoints, inner stars first) and are consumed by the inward vortex (pinpoints that stretch into CW needles
/// and accelerate into the Sun, inner stars first, outer heroes last). Motion is analytic so the renderer can
/// evaluate head and tail positions at any time without per-frame state.
/// </summary>
internal sealed class EclipseStarfield
{
    public const int HeroCount = 4;
    public const int MediumCount = 12;
    public const int DustCount = 250;
    public const int Count = HeroCount + MediumCount + DustCount;

    /// <summary>Duration of one landing glide.</summary>
    public const float LandDuration = 0.82f;

    // Reference stage geometry (fractions of stage height; stage is 4:3).
    internal const float StageAspect = 4f / 3f;
    internal const float RefSunX = 0.8787f;   // in stage-height units
    internal const float RefSunY = 0.5f;
    internal const float RefMoonR = 0.1752f;
    private const float RefPillLeftCx = 0.4547f;
    private const float RefPillRightCx = 0.8787f;
    private const float RefPillRadius = 0.2f;

    private readonly EclipseStar[] _stars = BuildStars();

    public ReadOnlySpan<EclipseStar> Stars => _stars;

    /// <summary>Fraction of the field currently visible (0..1).</summary>
    public float VisibleFraction { get; private set; }

    /// <summary>True while any star is landing or departing.</summary>
    public bool HasMoving { get; private set; }

    public void Reset(bool visible)
    {
        ref EclipseStar r = ref MemoryMarshal.GetArrayDataReference(_stars);
        for (int i = 0; i < Count; i++)
        {
            ref var s = ref Unsafe.Add(ref r, i);
            s.State = visible ? EclipseStarPhase.Resting : EclipseStarPhase.Hidden;
            s.Delay = 0f;
            s.T = 0f;
        }
        VisibleFraction = visible ? 1f : 0f;
        HasMoving = false;
    }

    /// <summary>Called at totality: stars arrive as decelerating needles from the inside out (~1.0 s .. 1.7 s later).</summary>
    public void BeginLanding()
    {
        ref EclipseStar r = ref MemoryMarshal.GetArrayDataReference(_stars);
        for (int i = 0; i < Count; i++)
        {
            ref var s = ref Unsafe.Add(ref r, i);
            if (s.State == EclipseStarPhase.Resting) continue;
            s.State = EclipseStarPhase.Landing;
            s.T = 0f;
            float heroLag = s.Tier == EclipseStarTier.Hero ? 0.10f : 0f;
            s.Delay = MathF.Max(0.55f, 0.92f + 0.105f * s.RefR + s.Jitter + heroLag);
        }
        HasMoving = true;
    }

    /// <summary>Called when night breaks: stars peel off from the inside out (~0.2 s .. 0.75 s later).</summary>
    public void BeginDeparture()
    {
        ref EclipseStar r = ref MemoryMarshal.GetArrayDataReference(_stars);
        for (int i = 0; i < Count; i++)
        {
            ref var s = ref Unsafe.Add(ref r, i);
            if (s.State == EclipseStarPhase.Hidden) continue;
            if (s.State == EclipseStarPhase.Landing && s.Delay > 0f)
            {
                s.State = EclipseStarPhase.Hidden;
                continue;
            }
            s.State = EclipseStarPhase.Departing;
            s.T = 0f;
            float heroLag = s.Tier == EclipseStarTier.Hero ? 0.14f : 0f;
            s.Delay = MathF.Max(0.10f, 0.20f + 0.078f * (s.RefR - 1.4f) + s.Jitter * 0.5f + heroLag);
        }
        HasMoving = true;
    }

    public void Step(float dt)
    {
        ref EclipseStar r = ref MemoryMarshal.GetArrayDataReference(_stars);
        int visible = 0;
        bool moving = false;
        for (int i = 0; i < Count; i++)
        {
            ref var s = ref Unsafe.Add(ref r, i);
            switch (s.State)
            {
                case EclipseStarPhase.Resting:
                    visible++;
                    break;

                case EclipseStarPhase.Landing:
                    moving = true;
                    if (s.Delay > 0f)
                    {
                        s.Delay -= dt;
                        break;
                    }
                    s.T += dt;
                    visible++;
                    if (s.T >= LandDuration)
                    {
                        s.State = EclipseStarPhase.Resting;
                        s.T = 0f;
                    }
                    break;

                case EclipseStarPhase.Departing:
                    moving = true;
                    visible++;
                    if (s.Delay > 0f)
                    {
                        s.Delay -= dt;
                        break;
                    }
                    s.T += dt;
                    EvaluateDeparture(s.T, s.RefR, out _, out _, out _, out bool done);
                    if (done)
                    {
                        s.State = EclipseStarPhase.Hidden;
                        visible--;
                    }
                    break;
            }
        }
        VisibleFraction = visible / (float)Count;
        HasMoving = moving;
    }

    /// <summary>
    /// Landing glide at normalized time <paramref name="u"/> in [0, 1]: cubic ease-out along a CCW spiral arc
    /// (coming from a larger polar angle and a smaller radius) ending exactly at the rest position.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static void EvaluateLanding(float u, float sweep, out float rScale, out float dAngle, out float vis)
    {
        float c = Math.Clamp(u, 0f, 1f);
        float inv = 1f - c;
        float e = 1f - inv * inv * inv;
        rScale = 0.68f + 0.32f * e;
        dAngle = sweep * (1f - e);
        vis = c >= 0.18f ? 1f : SmoothStep01(c / 0.18f);
    }

    /// <summary>
    /// Departure at time <paramref name="t"/> seconds: accelerates CW and inward. <paramref name="done"/> once the
    /// star reaches the Moon/Sun rim.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static void EvaluateDeparture(float t, float refR, out float rScale, out float dAngle, out float vis, out bool done)
    {
        float tt = MathF.Max(0f, t);
        float pull = (0.50f * tt + 2.55f * tt * tt) * (0.62f + 0.11f * refR);
        float rr = refR - pull;
        done = rr <= 1.0f;
        rScale = MathF.Max(rr, 0f) / MathF.Max(refR, 0.001f);
        dAngle = 0.70f * tt + 2.25f * tt * tt;
        float v = (rr - 1.0f) / 0.38f;
        vis = v >= 1f ? 1f : (v <= 0f ? 0f : SmoothStep01(v));
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static float SmoothStep01(float x) => x * x * (3f - 2f * x);

    private static bool InsideRefPill(float u, float v, float margin)
    {
        float x = u * StageAspect;
        float cx = Math.Clamp(x, RefPillLeftCx, RefPillRightCx);
        float dx = x - cx;
        float dy = v - RefSunY;
        float rr = RefPillRadius + margin;
        return dx * dx + dy * dy < rr * rr;
    }

    private static float RefDistance(float u, float v)
    {
        float dx = (u * StageAspect - RefSunX) / RefMoonR;
        float dy = (v - RefSunY) / RefMoonR;
        return MathF.Sqrt(dx * dx + dy * dy);
    }

    private static EclipseStar[] BuildStars()
    {
        var stars = new EclipseStar[Count];
        uint seed = 0x51A7F00Du;
        int n = 0;

        // Hero stars measured from the reference frame (2304x1728): bottom-left, top-right, lower-left, upper-right.
        (float u, float v, byte tint)[] heroes =
        [
            (255f / 2304f, 1498f / 1728f, 1),
            (1638f / 2304f, 178f / 1728f, 1),
            (516f / 2304f, 1379f / 1728f, 0),
            (1713f / 2304f, 422f / 1728f, 1),
        ];
        for (int h = 0; h < heroes.Length; h++)
        {
            // The lower-left star at (516, 1379) shows only a glow in the reference, no diffraction spikes.
            var tier = h == 2 ? EclipseStarTier.Medium : EclipseStarTier.Hero;
            stars[n++] = Make(ref seed, heroes[h].u, heroes[h].v, tier, heroes[h].tint, size: h == 2 ? 0.95f : 1.05f, brightness: 1f);
        }

        // Medium stars: brighter pinpoints with a small glow, also measured from the reference.
        (float u, float v, byte tint)[] mediums =
        [
            (620f / 2304f, 178f / 1728f, 2),
            (530f / 2304f, 366f / 1728f, 1),
            (723f / 2304f, 326f / 1728f, 1),
            (550f / 2304f, 540f / 1728f, 2),
            (307f / 2304f, 613f / 1728f, 1),
            (877f / 2304f, 175f / 1728f, 0),
            (120f / 2304f, 1290f / 1728f, 2),
            (1960f / 2304f, 640f / 1728f, 0),
            (2180f / 2304f, 1180f / 1728f, 1),
            (1240f / 2304f, 1560f / 1728f, 2),
            (1890f / 2304f, 1490f / 1728f, 1),
            (2090f / 2304f, 230f / 1728f, 0),
        ];
        foreach (var m in mediums)
        {
            stars[n++] = Make(ref seed, m.u, m.v, EclipseStarTier.Medium, m.tint, size: 0.82f, brightness: 0.92f);
        }

        // Dense faint dust field, rejecting anything hidden under the recessed track.
        int guard = 0;
        while (n < Count && guard++ < 20000)
        {
            float u = 0.008f + NextRand(ref seed) * 0.984f;
            float v = 0.008f + NextRand(ref seed) * 0.984f;
            if (InsideRefPill(u, v, 0.012f)) continue;
            float roll = NextRand(ref seed);
            byte tint = roll < 0.46f ? (byte)0 : roll < 0.72f ? (byte)1 : roll < 0.89f ? (byte)2 : (byte)3;
            float b = 0.20f + 0.66f * MathF.Pow(NextRand(ref seed), 2.6f);
            float size = 0.30f + 0.26f * MathF.Pow(NextRand(ref seed), 1.9f) + 0.10f * b;
            stars[n++] = Make(ref seed, u, v, EclipseStarTier.Dust, tint, size, b);
        }

        return stars;
    }

    private static EclipseStar Make(ref uint seed, float u, float v, EclipseStarTier tier, byte tint, float size, float brightness)
    {
        float refR = MathF.Max(1.3f, RefDistance(u, v));
        return new EclipseStar
        {
            RestU = u,
            RestV = v,
            RefR = refR,
            Size = size,
            Brightness = brightness,
            Phase = NextRand(ref seed) * MathF.PI * 2f,
            TwinkleSpeed = 1.1f + NextRand(ref seed) * 2.3f,
            ScintSpeed = 1.6f + NextRand(ref seed) * 1.9f,
            Sweep = 0.34f + 0.95f / MathF.Max(1.6f, refR) + NextRand(ref seed) * 0.12f,
            Jitter = (NextRand(ref seed) - 0.5f) * 0.22f,
            Tint = tint,
            Tier = tier,
            State = EclipseStarPhase.Hidden,
        };
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static float NextRand(ref uint state)
    {
        state ^= state << 13;
        state ^= state >> 17;
        state ^= state << 5;
        return (state & 0x00FFFFFFu) * (1f / 16777216f);
    }
}

/// <summary>
/// Renders the starfield exactly like the reference: razor-sharp pinpoints (batched into 12 colour × brightness
/// buckets), small soft glows, hero hairline 4-point diffraction spikes with independent H/V scintillation, and
/// tapered lavender (dusk) / coral (dawn) needles for landing and departing stars.
/// </summary>
internal sealed class EclipseStarfieldRenderer
{
    private const int TintCount = 4;
    private const int TierCount = 3;
    private const float RefWidth = 640f;

    private static readonly float[] s_tierAlpha = [0.26f, 0.48f, 0.86f];

    private static readonly Color[] s_tintColors =
    [
        new(0.91f, 0.93f, 0.99f),
        new(0.72f, 0.83f, 1.00f),
        new(1.00f, 0.87f, 0.64f),
        new(0.82f, 0.76f, 1.00f),
    ];

    private static readonly Lazy<Bitmap> s_glowSprite = new(BuildGlowSprite, LazyThreadSafetyMode.ExecutionAndPublication);
    private static readonly Lazy<Bitmap> s_spikeH = new(() => BuildSpikeSprite(horizontal: true), LazyThreadSafetyMode.ExecutionAndPublication);
    private static readonly Lazy<Bitmap> s_spikeV = new(() => BuildSpikeSprite(horizontal: false), LazyThreadSafetyMode.ExecutionAndPublication);

    private readonly PathBuilder[] _dots = CreateBuilders(TintCount * TierCount);
    private readonly int[] _dotCounts = new int[TintCount * TierCount];
    private readonly PathBuilder _needleHead = new();
    private readonly PathBuilder _needleTail = new();
    private int _needleCount;

    /// <summary>
    /// Draws one pass of the starfield. <paramref name="movingPass"/> = false draws resting stars (call before the
    /// track); true draws landing/departing needles on top of the track and Moon (call with the vortex).
    /// </summary>
    public void Draw(
        DrawingContext dc,
        EclipseParticlePaths paths,
        in EclipseToggleLayout layout,
        ReadOnlySpan<EclipseStar> stars,
        float skyDark,
        float time,
        float moonCx,
        bool movingPass)
    {
        var vp = layout.Viewport;
        float s = MathF.Max(0.4f, vp.Width / RefWidth);
        float sunX = layout.SunCenterX;
        float sunY = layout.CenterY;
        float moonR = layout.MoonRadius;
        float moonR2 = moonR * moonR;
        float skyLight = 1f - Math.Clamp(skyDark, 0f, 1f);
        bool lightInk = skyLight > 0.52f;
        float restFade = Math.Clamp((skyDark - 0.30f) / 0.40f, 0f, 1f);
        if (!movingPass && restFade <= 0.001f) return;

        for (int i = 0; i < _dots.Length; i++)
        {
            _dots[i].Clear();
            _dotCounts[i] = 0;
        }
        _needleHead.Clear();
        _needleTail.Clear();
        _needleCount = 0;

        var glow = s_glowSprite.Value;
        var spikeH = s_spikeH.Value;
        var spikeV = s_spikeV.Value;

        for (int i = 0; i < stars.Length; i++)
        {
            ref readonly var st = ref stars[i];
            var state = st.State;
            if (state == EclipseStarPhase.Hidden) continue;

            bool moving = (state == EclipseStarPhase.Landing && st.Delay <= 0f)
                || (state == EclipseStarPhase.Departing && st.Delay <= 0f);
            if (state == EclipseStarPhase.Landing && st.Delay > 0f) continue;
            if (moving != movingPass) continue;

            float restX, restY;
            if (st.Tier != EclipseStarTier.Dust)
            {
                // Anchor hero & medium stars isotropically around the Sun so non-4:3 aspect ratios never stretch them!
                float iso = moonR / EclipseStarfield.RefMoonR;
                restX = sunX + (st.RestU * EclipseStarfield.StageAspect - EclipseStarfield.RefSunX) * iso;
                restY = sunY + (st.RestV - EclipseStarfield.RefSunY) * iso;
            }
            else
            {
                restX = vp.X + st.RestU * vp.Width;
                restY = vp.Y + st.RestV * vp.Height;
            }

            float hx = restX, hy = restY;
            float vis = 1f;
            float bloom = 1f;
            float tx = 0f, ty = 0f;
            bool hasTail = false;

            if (moving)
            {
                float rvx = restX - sunX;
                float rvy = restY - sunY;
                float rScale, dAngle, tScale, tAngle;
                if (state == EclipseStarPhase.Landing)
                {
                    float u = st.T / EclipseStarfield.LandDuration;
                    EclipseStarfield.EvaluateLanding(u, st.Sweep, out rScale, out dAngle, out vis);
                    EclipseStarfield.EvaluateLanding(u - 0.10f, st.Sweep, out tScale, out tAngle, out _);
                    bloom = u * u;
                }
                else
                {
                    EclipseStarfield.EvaluateDeparture(st.T, st.RefR, out rScale, out dAngle, out vis, out _);
                    EclipseStarfield.EvaluateDeparture(st.T - 0.075f, st.RefR, out tScale, out tAngle, out _, out _);
                    float k = Math.Clamp(st.T / 0.28f, 0f, 1f);
                    bloom = 1f - k * k * (3f - 2f * k);
                }
                Rotate(rvx * rScale, rvy * rScale, dAngle, out float ox, out float oy);
                hx = sunX + ox;
                hy = sunY + oy;
                Rotate(rvx * tScale, rvy * tScale, tAngle, out float qx, out float qy);
                tx = sunX + qx;
                ty = sunY + qy;
                float ddx = hx - tx, ddy = hy - ty;
                hasTail = ddx * ddx + ddy * ddy > 0.36f * s * s;

                float mdx = hx - moonCx, mdy = hy - sunY;
                if (mdx * mdx + mdy * mdy < moonR2) continue;
            }
            else
            {
                // On non-4:3 viewports, never draw resting stars inside the recessed pill track.
                float pillClampedX = Math.Clamp(hx, layout.LeftCx, layout.RightCx);
                float pdx = hx - pillClampedX, pdy = hy - sunY;
                float pr = layout.TrackRadius + 2f * s;
                if (pdx * pdx + pdy * pdy < pr * pr) continue;
                vis = restFade;
            }

            if (vis <= 0.01f) continue;
            if (hx < vp.X - 30f || hx > vp.X + vp.Width + 30f || hy < vp.Y - 30f || hy > vp.Y + vp.Height + 30f) continue;

            float tw = 0.80f + 0.20f * MathF.Sin(time * st.TwinkleSpeed + st.Phase);
            var tint = s_tintColors[st.Tint];

            // Needle (tapered comet) for moving stars.
            if (hasTail)
            {
                float headW = (st.Tier == EclipseStarTier.Dust ? 0.55f + 0.35f * st.Size : 0.95f) * s;
                AppendNeedle(hx, hy, tx, ty, headW * vis);
            }

            if (st.Tier == EclipseStarTier.Dust)
            {
                float b = st.Brightness * tw * vis;
                int tier = b < 0.40f ? 0 : b < 0.64f ? 1 : 2;
                if (b < 0.10f) continue;
                int bucket = st.Tint * TierCount + tier;
                _dots[bucket].AddCircle(new Point(hx, hy), MathF.Max(0.38f, st.Size * s));
                _dotCounts[bucket]++;
                continue;
            }

            // Medium & hero: glow + crisp core (+ spikes for heroes), blooming in as the needle collapses.
            float a = Math.Clamp(st.Brightness * (0.86f + 0.14f * tw) * vis, 0f, 1f);
            if (bloom > 0.04f && !lightInk)
            {
                float gR = (st.Tier == EclipseStarTier.Hero ? 6.0f : 3.6f) * s;
                dc.DrawImage(glow, new Rect(hx - gR, hy - gR, gR * 2f, gR * 2f), ImageSampling.Linear,
                    a * bloom * (st.Tier == EclipseStarTier.Hero ? 0.70f : 0.50f));

                if (st.Tier == EclipseStarTier.Hero)
                {
                    float wideR = 11f * s;
                    dc.DrawImage(glow, new Rect(hx - wideR, hy - wideR, wideR * 2f, wideR * 2f), ImageSampling.Linear, a * bloom * 0.10f);

                    float hS = 0.80f + 0.22f * MathF.Sin(time * st.ScintSpeed + st.Phase);
                    float vS = 0.80f + 0.22f * MathF.Cos(time * st.ScintSpeed * 0.83f + st.Phase * 1.3f);
                    float hHalf = 13.5f * s * hS * bloom;
                    float vHalf = 15.0f * s * vS * bloom;
                    float thick = 0.85f * s;
                    float sa = a * bloom * 0.95f;
                    dc.DrawImage(spikeH, new Rect(hx - hHalf, hy - thick, hHalf * 2f, thick * 2f), ImageSampling.Linear, sa);
                    dc.DrawImage(spikeV, new Rect(hx - thick, hy - vHalf, thick * 2f, vHalf * 2f), ImageSampling.Linear, sa);
                }
            }

            var core = Mix(tint, Color.White, st.Tier == EclipseStarTier.Hero ? 0.7f : 0.45f);
            float coreR = (st.Tier == EclipseStarTier.Hero ? 1.05f : 0.82f) * s;
            dc.FillCircle(new Point(hx, hy), coreR, new Color(core.R, core.G, core.B, a));
        }

        // Draw the needles before the dust, preserving tint and brightness order.
        if (_needleCount > 0)
        {
            Color tailCol = lightInk ? new Color(0.95f, 0.52f, 0.42f, 0.34f) : new Color(0.55f, 0.48f, 0.98f, 0.38f);
            Color headCol = lightInk ? new Color(0.96f, 0.42f, 0.34f, 0.88f) : new Color(0.76f, 0.70f, 1.00f, 0.90f);
            paths.Fill(dc, _needleTail.ToPathShared(), tailCol);
            paths.Fill(dc, _needleHead.ToPathShared(), headCol);
        }

        for (int t = 0; t < TintCount; t++)
        {
            var c = s_tintColors[t];
            for (int k = 0; k < TierCount; k++)
            {
                int bucket = t * TierCount + k;
                if (_dotCounts[bucket] == 0) continue;
                var col = k == TierCount - 1 ? Mix(c, Color.White, 0.35f) : c;
                paths.Fill(dc, _dots[bucket].ToPathShared(), new Color(col.R, col.G, col.B, s_tierAlpha[k]), _dotCounts[bucket]);
            }
        }
    }

    /// <summary>Appends a tapered needle: a bright quad near the head and a faint triangle tapering to the tail.</summary>
    private void AppendNeedle(float hx, float hy, float tx, float ty, float headW)
    {
        float dx = hx - tx, dy = hy - ty;
        float len = MathF.Sqrt(dx * dx + dy * dy);
        if (len < 0.01f) return;
        float ux = dx / len, uy = dy / len;
        float nx = -uy, ny = ux;
        float mx = tx + dx * 0.55f, my = ty + dy * 0.55f;
        float midW = headW * 0.42f;

        // Rounded-ish head: nudge a tip point forward.
        _needleHead.MoveTo(hx + nx * headW, hy + ny * headW);
        _needleHead.LineTo(hx + ux * headW * 0.9f, hy + uy * headW * 0.9f);
        _needleHead.LineTo(hx - nx * headW, hy - ny * headW);
        _needleHead.LineTo(mx - nx * midW, my - ny * midW);
        _needleHead.LineTo(mx + nx * midW, my + ny * midW);
        _needleHead.Close();

        _needleTail.MoveTo(mx + nx * midW, my + ny * midW);
        _needleTail.LineTo(mx - nx * midW, my - ny * midW);
        _needleTail.LineTo(tx, ty);
        _needleTail.Close();
        _needleCount++;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static void Rotate(float x, float y, float a, out float ox, out float oy)
    {
        (float sn, float cs) = MathF.SinCos(a);
        ox = x * cs - y * sn;
        oy = x * sn + y * cs;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static Color Mix(Color a, Color b, float t)
        => new(a.R + (b.R - a.R) * t, a.G + (b.G - a.G) * t, a.B + (b.B - a.B) * t, 1f);

    private static PathBuilder[] CreateBuilders(int n)
    {
        var arr = new PathBuilder[n];
        for (int i = 0; i < n; i++) arr[i] = new PathBuilder();
        return arr;
    }

    private static Bitmap BuildGlowSprite()
    {
        const int size = 48;
        var bmp = new Bitmap(new PixelSize(size, size), PixelFormat.Rgba8888);
        bool bgra = bmp.Format == PixelFormat.Bgra8888;
        float inv = 2f / size;
        for (int y = 0; y < size; y++)
        {
            float vy = (y + 0.5f) * inv - 1f;
            var row = bmp.GetRow(y);
            for (int x = 0; x < size; x++)
            {
                float vx = (x + 0.5f) * inv - 1f;
                float r = MathF.Sqrt(vx * vx + vy * vy);
                float a = r >= 1f ? 0f : (MathF.Exp(-r * r * 9f) * 0.85f + MathF.Exp(-r * 4.2f) * 0.22f) * (1f - r);
                float m = Math.Clamp(r * 1.6f, 0f, 1f);
                WritePremul(row, x << 2, bgra, 1f - 0.30f * m, 1f - 0.16f * m, 1f, a);
            }
        }
        bmp.Invalidate();
        return bmp;
    }

    private static Bitmap BuildSpikeSprite(bool horizontal)
    {
        int w = horizontal ? 128 : 12;
        int h = horizontal ? 12 : 128;
        var bmp = new Bitmap(new PixelSize(w, h), PixelFormat.Rgba8888);
        bool bgra = bmp.Format == PixelFormat.Bgra8888;
        for (int y = 0; y < h; y++)
        {
            float ny = (y + 0.5f) / h * 2f - 1f;
            var row = bmp.GetRow(y);
            for (int x = 0; x < w; x++)
            {
                float nx = (x + 0.5f) / w * 2f - 1f;
                float along = MathF.Abs(horizontal ? nx : ny);
                float across = MathF.Abs(horizontal ? ny : nx);
                float a = 0f;
                if (along < 1f && across < 1f)
                {
                    float taper = MathF.Pow(1f - along, 2.6f);
                    float core = MathF.Exp(-along * along * 120f) * 0.5f;
                    a = Math.Clamp((taper + core) * MathF.Exp(-across * across * 6.5f), 0f, 1f);
                }
                WritePremul(row, x << 2, bgra, 0.92f, 0.96f, 1f, a);
            }
        }
        bmp.Invalidate();
        return bmp;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static void WritePremul(Span<byte> row, int idx, bool bgra, float r, float g, float b, float a)
    {
        float ca = Math.Clamp(a, 0f, 1f);
        byte ab = (byte)(int)(ca * 255f + 0.5f);
        byte rb = (byte)Math.Min((int)(r * ca * 255f + 0.5f), ab);
        byte gb = (byte)Math.Min((int)(g * ca * 255f + 0.5f), ab);
        byte bb = (byte)Math.Min((int)(b * ca * 255f + 0.5f), ab);
        if (bgra)
        {
            row[idx] = bb; row[idx + 1] = gb; row[idx + 2] = rb; row[idx + 3] = ab;
        }
        else
        {
            row[idx] = rb; row[idx + 1] = gb; row[idx + 2] = bb; row[idx + 3] = ab;
        }
    }
}
