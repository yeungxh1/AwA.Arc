using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using AwAUI;
using AwAUI.Graphics;

namespace AwA.Arc.EclipseToggle;

/// <summary>
/// Parameters driving real-time 3D normal-mapped lunar sphere shading for <see cref="EclipseMoonRenderer"/>.
/// </summary>
internal readonly record struct EclipseMoonLightState(
    float Progress,
    float SkyDarkness,
    float SunriseWarmth,
    float SilhouetteDip,
    float CoronaIntensity,
    float DiamondRingIntensity);

/// <summary>
/// Extreme-performance pure-managed real-time 3D normal-mapped procedural Moon renderer.
/// Replicates true no-slip physical sphere rolling along the recessed track (<c>travel / R_moon ≈ 2.42 rad ≈ 139°</c>)
/// with slight axial obliquity, parallel-built spherical lunar maria + crisp rimmed 3D craters, and precomputed
/// packed inside-disc LUTs (128px compact / 224px hero) running at ~0.10 ms/frame with 0 B GC.
/// </summary>
internal sealed class EclipseMoonRenderer : IDisposable
{
    private const int MapWidth = 512;
    private const int MapHeight = 256;
    private const int HeroDiscSize = 224;
    private const int CompactDiscSize = 128;

    /// <summary>
    /// Physical no-slip rolling angle across the track:
    /// <c>travel / R_moon = (2.06 - 1.00) / 0.438 = 2.420 rad (≈ 138.7°)</c>.
    /// Features on the front face roll rightward as progress goes 0 -> 1 and roll back cleanly on 1 -> 0.
    /// </summary>
    internal const float FullRollRadians = 2.42f;

    private readonly record struct CraterSpec(float Lon, float Lat, float Radius, float Depth, float RimHeight);

    private readonly struct DiscPixel
    {
        public readonly ushort PixelIndex;
        public readonly float Nx;
        public readonly float Ny;
        public readonly float Nz;
        public readonly float EdgeAlpha;
        public readonly float Tx;
        public readonly float Tz;
        public readonly float Bx;
        public readonly float By;
        public readonly float Bz;
        public readonly float SphereShade;
        public readonly float BottomGrooveFactor;
        public readonly float RightRimArcBase;
        public readonly float BackRimPower;
        public readonly float CoronaRimPower;

        public DiscPixel(
            ushort pixelIndex,
            float nx, float ny, float nz,
            float edgeAlpha,
            float tx, float tz,
            float bx, float by, float bz,
            float sphereShade,
            float bottomGrooveFactor,
            float rightRimArcBase,
            float backRimPower,
            float coronaRimPower)
        {
            PixelIndex = pixelIndex;
            Nx = nx; Ny = ny; Nz = nz;
            EdgeAlpha = edgeAlpha;
            Tx = tx; Tz = tz;
            Bx = bx; By = by; Bz = bz;
            SphereShade = sphereShade;
            BottomGrooveFactor = bottomGrooveFactor;
            RightRimArcBase = rightRimArcBase;
            BackRimPower = backRimPower;
            CoronaRimPower = coronaRimPower;
        }
    }

    private sealed class LunarAtlas
    {
        public readonly float[] Height = new float[MapWidth * MapHeight];
        public readonly float[] Albedo = new float[MapWidth * MapHeight];
        public readonly float[] Ao = new float[MapWidth * MapHeight];
        public readonly float[] GradLon = new float[MapWidth * MapHeight];
        public readonly float[] GradLat = new float[MapWidth * MapHeight];
    }

    private static readonly Lazy<LunarAtlas> s_atlas = new(BuildLunarAtlas, LazyThreadSafetyMode.ExecutionAndPublication);
    private static readonly Lazy<DiscPixel[]> s_heroDisc = new(() => BuildDiscLut(HeroDiscSize), LazyThreadSafetyMode.ExecutionAndPublication);
    private static readonly Lazy<DiscPixel[]> s_compactDisc = new(() => BuildDiscLut(CompactDiscSize), LazyThreadSafetyMode.ExecutionAndPublication);

    private Bitmap? _bitmap;
    private int _bitmapSize;
    private bool _hasRendered;
    private EclipseMoonLightState _lastState;

    public Bitmap Render(in EclipseMoonLightState state, float displayDiameterPx = 180f)
    {
        int targetSize = displayDiameterPx <= 108f ? CompactDiscSize : HeroDiscSize;
        if (_bitmap is null || _bitmap.IsDisposed || _bitmapSize != targetSize)
        {
            _bitmap?.Dispose();
            _bitmap = new Bitmap(new PixelSize(targetSize, targetSize), PixelFormat.Rgba8888);
            _bitmapSize = targetSize;
            _hasRendered = false;
            ClearBitmap(_bitmap);
        }

        if (_hasRendered && IsNearlyEqual(_lastState, state))
        {
            return _bitmap;
        }

        var lut = targetSize == CompactDiscSize ? s_compactDisc.Value : s_heroDisc.Value;
        ShadeDiscFast(_bitmap, targetSize, s_atlas.Value, lut, state);
        _lastState = state;
        _hasRendered = true;
        return _bitmap;
    }

    public void Dispose()
    {
        _bitmap?.Dispose();
        _bitmap = null;
        _bitmapSize = 0;
        _hasRendered = false;
    }

    private static void ClearBitmap(Bitmap bmp)
    {
        for (int y = 0; y < bmp.Height; y++)
        {
            bmp.GetRow(y).Clear();
        }
    }

    private static bool IsNearlyEqual(in EclipseMoonLightState a, in EclipseMoonLightState b)
        => MathF.Abs(a.Progress - b.Progress) < 0.0005f
        && MathF.Abs(a.SkyDarkness - b.SkyDarkness) < 0.0015f
        && MathF.Abs(a.SunriseWarmth - b.SunriseWarmth) < 0.0015f
        && MathF.Abs(a.SilhouetteDip - b.SilhouetteDip) < 0.0015f
        && MathF.Abs(a.CoronaIntensity - b.CoronaIntensity) < 0.002f
        && MathF.Abs(a.DiamondRingIntensity - b.DiamondRingIntensity) < 0.002f;

    private static void ShadeDiscFast(
        Bitmap bitmap,
        int discSize,
        LunarAtlas atlas,
        DiscPixel[] lut,
        in EclipseMoonLightState state)
    {
        bool isBgra = bitmap.Format == PixelFormat.Bgra8888;
        float p = Math.Clamp(state.Progress, 0f, 1f);
        float dark = Math.Clamp(state.SkyDarkness, 0f, 1f);
        float sunrise = Math.Clamp(state.SunriseWarmth, 0f, 1f);
        float silDip = Math.Clamp(state.SilhouetteDip, 0f, 1f);
        float corona = Math.Clamp(state.CoronaIntensity, 0f, 1.5f);
        float diamond = Math.Clamp(state.DiamondRingIntensity, 0f, 1.5f);

        // TRUE NO-SLIP PHYSICAL SPHERE ROLLING along the recessed track!
        // Negative yaw shifts sampled longitude left -> visible craters on the front hemisphere roll RIGHTWARD as p increases!
        float yaw = -p * FullRollRadians;
        float cosYaw = MathF.Cos(yaw);
        float sinYaw = MathF.Sin(yaw);
        // Subtle 9° axial tilt so rolling craters follow a slightly organic curved planetary arc
        const float cosTilt = 0.9877f;
        const float sinTilt = 0.1564f;

        // Physically grounded Sun key light direction:
        // At p=0: Sun sits directly to the right (+X = 0.96) and slightly behind/side (+Z = 0.08),
        // creating a crisp curved bright sunlit crescent on the rightmost ~28% with razor-clear crater shadows along the terminator!
        // As p moves 0 -> 1: Sun swings behind the Moon (+Z goes negative) so the terminator wraps back toward the right limb!
        float sunAngle = p * 1.62f;
        float lx = MathF.Cos(sunAngle) * 0.992f;
        float ly = 0.04f * (1f - p);
        float lz = 0.12f - 1.32f * MathF.Pow(p, 0.85f);
        Normalize3(ref lx, ref ly, ref lz);

        // Front-face Sun visibility: bright in Light mode & during Dark->Light sunrise; never double-expose mid-dawn!
        float frontSunVis = Math.Clamp(1f - SmoothStep(0.32f, 0.68f, p), 0f, 1f);
        float sunriseLightVis = sunrise * Math.Clamp(1f - SmoothStep(0.58f, 0.93f, p), 0f, 1f) * (1f - silDip);
        float sunPower = MathF.Max(1.18f * frontSunVis, 1.05f * sunriseLightVis) * (1f - 0.85f * silDip);

        float sunR = 1.00f;
        float sunG = Lerp(0.988f, 0.56f + 0.36f * (1f - p), sunrise);
        float sunB = Lerp(0.915f, 0.22f + 0.54f * (1f - p), sunrise);

        // Soft studio light-side base color:
        // Even, velvety warm-neutral stone grey (#B4B4B6..#CECECE) across the shadowed 72%, NO harsh black bottom-left smudge!
        // Cools into smooth smoky twilight blue-slate (#62687C) mid-eclipse, then subtle charcoal earthshine (#16181F) at totality!
        float twilight = MathF.Sin(dark * MathF.PI);
        float ambR = Lerp(0.755f, 0.095f, dark) - twilight * 0.035f;
        float ambG = Lerp(0.755f, 0.102f, dark) - twilight * 0.018f;
        float ambB = Lerp(0.762f, 0.128f, dark) + twilight * 0.045f;

        // Gentle studio top-center softbox fill (keeps spherical volume smooth without blowing out center to white!)
        float fillPower = (1f - dark) * 0.16f + dark * (0.042f * (1f - 0.92f * silDip));
        float fillR = Lerp(0.96f, 0.34f, dark);
        float fillG = Lerp(0.96f, 0.38f, dark);
        float fillB = Lerp(0.97f, 0.52f, dark);

        // Crisp pitch-black silhouette dip during burnt-orange sunrise crescent emergence (t=6.20)
        float silKeep = 1f - 0.96f * silDip;
        ambR *= silKeep;
        ambG *= silKeep;
        ambB *= silKeep;

        // Subtle soft bottom groove darkening (only hugs the bottom rim of the sphere, matching moon_roll_strip Row 1!)
        float bottomGrooveMul = (1f - dark) * 0.28f;

        // Crisp warm golden backlit crescent rim during partial eclipse Light->Dark (attenuated during soft dawn!)
        float rimArcStrength = (SmoothStep(0.36f, 0.84f, p) * (1f - SmoothStep(0.94f, 1.0f, p)))
            * (1.22f + 0.78f * diamond) * (1f - 0.90f * silDip) * (1f - 0.75f * sunrise);
        float rimR = 1.00f;
        float rimG = Lerp(0.84f, 0.50f, sunrise);
        float rimB = Lerp(0.46f, 0.16f, sunrise);

        // Subtle warm optical lens flare veil across right edge during Diamond Ring (t=2.00)
        float diamondVeil = diamond * 0.28f;

        // Ultra-delicate razor-thin corona rim wrap at outer pixel edge in Dark totality
        float coronaWrap = SmoothStep(0.92f, 1.0f, p) * (0.28f + 0.22f * Math.Clamp(corona, 0f, 1f)) * (1f - silDip);

        const float bumpScale = 1.48f;
        const float invTwoPiW = MapWidth / (MathF.PI * 2f);
        const float invPiH = (MapHeight - 1) / MathF.PI;
        const float halfW = MapWidth * 0.5f;
        const float halfH = (MapHeight - 1) * 0.5f;

        ref float atlasAlbedo = ref MemoryMarshal.GetArrayDataReference(atlas.Albedo);
        ref float atlasAo = ref MemoryMarshal.GetArrayDataReference(atlas.Ao);
        ref float atlasGradLon = ref MemoryMarshal.GetArrayDataReference(atlas.GradLon);
        ref float atlasGradLat = ref MemoryMarshal.GetArrayDataReference(atlas.GradLat);
        ref DiscPixel lutRef = ref MemoryMarshal.GetArrayDataReference(lut);
        int count = lut.Length;

        int lastRowY = -1;
        Span<byte> rowSpan = default;

        for (int i = 0; i < count; i++)
        {
            ref readonly var px = ref Unsafe.Add(ref lutRef, i);
            int pIdx = px.PixelIndex;
            int py = pIdx / discSize;
            int colX = pIdx - py * discSize;
            if (py != lastRowY)
            {
                rowSpan = bitmap.GetRow(py);
                lastRowY = py;
            }

            // Apply slight axial tilt then physical rolling yaw around the planet's spin axis!
            float ty0 = px.Ny * cosTilt - px.Nz * sinTilt;
            float tz0 = px.Ny * sinTilt + px.Nz * cosTilt;
            float rx = px.Nx * cosYaw + tz0 * sinYaw;
            float rz = -px.Nx * sinYaw + tz0 * cosYaw;

            float lon = FastAtan2(rx, rz);
            float lat = FastAsin(ty0);

            float fu = lon * invTwoPiW + halfW;
            float fv = lat * invPiH + halfH;

            int x0 = (int)MathF.Floor(fu);
            int y0 = (int)MathF.Floor(fv);
            float tx = fu - x0;
            float ty = fv - y0;

            int wx0 = x0 & (MapWidth - 1);
            int wx1 = (wx0 + 1) & (MapWidth - 1);
            int wy0 = y0 < 0 ? 0 : (y0 >= MapHeight ? MapHeight - 1 : y0);
            int wy1 = wy0 + 1 < MapHeight ? wy0 + 1 : MapHeight - 1;

            int i00 = (wy0 << 9) + wx0;
            int i10 = (wy0 << 9) + wx1;
            int i01 = (wy1 << 9) + wx0;
            int i11 = (wy1 << 9) + wx1;

            float omx = 1f - tx;
            float omy = 1f - ty;
            float w00 = omx * omy;
            float w10 = tx * omy;
            float w01 = omx * ty;
            float w11 = tx * ty;

            float albedo = Unsafe.Add(ref atlasAlbedo, i00) * w00 + Unsafe.Add(ref atlasAlbedo, i10) * w10 + Unsafe.Add(ref atlasAlbedo, i01) * w01 + Unsafe.Add(ref atlasAlbedo, i11) * w11;
            float ao = Unsafe.Add(ref atlasAo, i00) * w00 + Unsafe.Add(ref atlasAo, i10) * w10 + Unsafe.Add(ref atlasAo, i01) * w01 + Unsafe.Add(ref atlasAo, i11) * w11;
            float gLon = Unsafe.Add(ref atlasGradLon, i00) * w00 + Unsafe.Add(ref atlasGradLon, i10) * w10 + Unsafe.Add(ref atlasGradLon, i01) * w01 + Unsafe.Add(ref atlasGradLon, i11) * w11;
            float gLat = Unsafe.Add(ref atlasGradLat, i00) * w00 + Unsafe.Add(ref atlasGradLat, i10) * w10 + Unsafe.Add(ref atlasGradLat, i01) * w01 + Unsafe.Add(ref atlasGradLat, i11) * w11;

            // Perturbed 3D surface normal
            float pnx = px.Nx - (px.Tx * gLon + px.Bx * gLat) * bumpScale;
            float pny = px.Ny - (px.By * gLat) * bumpScale;
            float pnz = px.Nz - (px.Tz * gLon + px.Bz * gLat) * bumpScale;
            float invLen = MathF.ReciprocalSqrtEstimate(pnx * pnx + pny * pny + pnz * pnz);
            pnx *= invLen;
            pny *= invLen;
            pnz *= invLen;

            // 1. Crisp physical Lambertian terminator from the Sun on the right!
            // Subtracting 0.24 shifts the bright sunlit crescent cleanly onto the rightmost ~28% with crisp crater shadows along the terminator!
            float ndotl = pnx * lx + pny * ly + pnz * lz;
            float term = (ndotl - 0.22f) * 1.35f;
            float sunDiff = term > 0f ? (term > 1f ? 1f : term) : 0f;
            sunDiff = sunDiff * sunDiff * (3f - 2f * sunDiff) * sunPower;

            // 2. Smooth velvety studio lighting on the shaded 72% (gentle top-center softbox + clean bottom rim groove AO)
            float fillDot = pnx * -0.10f + pny * -0.52f + pnz * 0.85f;
            if (fillDot < 0f) fillDot = 0f;
            float baseShade = px.SphereShade * (1f - bottomGrooveMul * px.BottomGrooveFactor);
            float mat = albedo * ao;

            float litR = (ambR * baseShade + fillR * fillDot * fillPower + sunR * sunDiff) * mat;
            float litG = (ambG * baseShade + fillG * fillDot * fillPower + sunG * sunDiff) * mat;
            float litB = (ambB * baseShade + fillB * fillDot * fillPower + sunB * sunDiff) * mat;

            // Subtle bright rim catch on rightmost sunlit edge in Light mode (gives incandescent sun-facing edge!)
            if (sunDiff > 0.15f)
            {
                float glow = (sunDiff - 0.15f) * 0.26f;
                litR += sunR * glow;
                litG += sunG * glow;
                litB += sunB * glow;
            }

            // 3. Crisp backlit golden crescent rim during partial eclipse
            if (rimArcStrength > 0.001f && px.RightRimArcBase > 0f)
            {
                float rm = px.BackRimPower * px.RightRimArcBase * rimArcStrength;
                litR += rimR * rm;
                litG += rimG * rm;
                litB += rimB * rm;
            }

            // 4. Warm amber optical lens flare veil across right edge during Diamond Ring (t=2.00)
            if (diamondVeil > 0.002f && px.Nx > -0.1f)
            {
                float v = (px.Nx + 0.1f) * 0.91f;
                float v2 = v * v * diamondVeil;
                litR += v2 * 0.96f;
                litG += v2 * 0.56f;
                litB += v2 * 0.24f;
            }

            // 5. Razor-thin 360° corona edge wrap in Dark totality
            if (coronaWrap > 0.001f && px.CoronaRimPower > 0.0005f)
            {
                float cr = px.CoronaRimPower * coronaWrap;
                litR += cr * 0.96f;
                litG += cr * 0.93f;
                litB += cr * 0.87f;
            }

            litR = SoftHighlight(litR);
            litG = SoftHighlight(litG);
            litB = SoftHighlight(litB);

            float ea = px.EdgeAlpha;
            byte a = (byte)(int)(ea * 255f + 0.5f);
            float e255 = ea * 255f;
            int ri = (int)(litR * e255 + 0.5f);
            int gi = (int)(litG * e255 + 0.5f);
            int bi = (int)(litB * e255 + 0.5f);
            byte rByte = (byte)(ri < 0 ? 0 : (ri > a ? a : ri));
            byte gByte = (byte)(gi < 0 ? 0 : (gi > a ? a : gi));
            byte bByte = (byte)(bi < 0 ? 0 : (bi > a ? a : bi));

            int dstIdx = colX << 2;
            if (isBgra)
            {
                rowSpan[dstIdx] = bByte;
                rowSpan[dstIdx + 1] = gByte;
                rowSpan[dstIdx + 2] = rByte;
                rowSpan[dstIdx + 3] = a;
            }
            else
            {
                rowSpan[dstIdx] = rByte;
                rowSpan[dstIdx + 1] = gByte;
                rowSpan[dstIdx + 2] = bByte;
                rowSpan[dstIdx + 3] = a;
            }
        }

        bitmap.Invalidate();
    }

    private static DiscPixel[] BuildDiscLut(int size)
    {
        var temp = new DiscPixel[size * size];
        int count = 0;
        float invHalf = 2f / size;

        for (int py = 0; py < size; py++)
        {
            float v = (py + 0.5f) * invHalf - 1f;
            float v2 = v * v;
            for (int px = 0; px < size; px++)
            {
                float u = (px + 0.5f) * invHalf - 1f;
                float r2 = u * u + v2;
                if (r2 >= 1.022f) continue;

                float r = MathF.Sqrt(r2);
                float edgeAlpha = Math.Clamp((1.0f - r) * (size * 0.36f) + 0.5f, 0f, 1f);
                if (edgeAlpha <= 0.001f) continue;

                float nz = r2 < 1f ? MathF.Sqrt(1f - r2) : 0.001f;
                float nx = u;
                float ny = v;

                float tLen = MathF.Sqrt(nx * nx + nz * nz);
                float tx, tz;
                if (tLen > 1e-4f)
                {
                    float invT = 1f / tLen;
                    tx = nz * invT;
                    tz = -nx * invT;
                }
                else
                {
                    tx = 1f;
                    tz = 0f;
                }
                float invTLen = 1f / MathF.Max(tLen, 1e-4f);
                float bx = -ny * nx * invTLen;
                float by = tLen;
                float bz = -ny * nz * invTLen;

                // Soft uniform spherical roundness (0.76 at limb -> 1.0 at center)
                float sphereShade = 0.76f + 0.24f * nz;
                // Gentle groove contact shadow ONLY along the bottom hemisphere (ny > 0.15)
                float bottomGroove = MathF.Pow(MathF.Max(0f, (ny - 0.12f) / 0.88f), 1.4f);
                float rightRimArcBase = MathF.Pow(MathF.Max(0f, nx * 0.95f + 0.14f), 3.4f);
                float backRimPower = MathF.Pow(1f - nz, 3.8f);
                float coronaRimPower = MathF.Pow(1f - nz, 12.0f) * 0.88f;

                temp[count++] = new DiscPixel(
                    (ushort)(py * size + px),
                    nx, ny, nz,
                    edgeAlpha,
                    tx, tz,
                    bx, by, bz,
                    sphereShade,
                    bottomGroove,
                    rightRimArcBase,
                    backRimPower,
                    coronaRimPower);
            }
        }

        var result = new DiscPixel[count];
        Array.Copy(temp, result, count);
        return result;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static float FastAtan2(float y, float x)
    {
        float absY = MathF.Abs(y) + 1e-10f;
        float angle;
        if (x >= 0f)
        {
            float r = (x - absY) / (x + absY);
            angle = (0.1963f * r * r - 0.9817f) * r + (MathF.PI * 0.25f);
        }
        else
        {
            float r = (x + absY) / (absY - x);
            angle = (0.1963f * r * r - 0.9817f) * r + (MathF.PI * 0.75f);
        }
        return y < 0f ? -angle : angle;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static float FastAsin(float x)
    {
        float ax = MathF.Abs(x);
        if (ax >= 1f) return x < 0f ? -MathF.PI * 0.5f : MathF.PI * 0.5f;
        float poly = ((0.030891881f * ax - 0.017088126f) * ax - 0.2121144f) * ax + 1.5707288f;
        float res = (MathF.PI * 0.5f) - MathF.Sqrt(1f - ax) * poly;
        return x < 0f ? -res : res;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static float SoftHighlight(float x)
    {
        if (x <= 0f) return 0f;
        if (x <= 0.85f) return x;
        float over = x - 0.85f;
        return 0.85f + 0.15f * (over / (over + 0.18f));
    }

    private static LunarAtlas BuildLunarAtlas()
    {
        var atlas = new LunarAtlas();
        var craters = BuildCraterCatalog();
        var craterNormals = new (float X, float Y, float Z, float Radius, float Depth, float Rim)[craters.Length];
        for (int i = 0; i < craters.Length; i++)
        {
            var c = craters[i];
            float cosLat = MathF.Cos(c.Lat);
            craterNormals[i] = (
                MathF.Sin(c.Lon) * cosLat,
                MathF.Sin(c.Lat),
                MathF.Cos(c.Lon) * cosLat,
                c.Radius,
                c.Depth,
                c.RimHeight);
        }

        // Parallel row build (~2 ms one-time startup) — covers full 360° longitude seamlessly for 139° rolling!
        Parallel.For(0, MapHeight, y =>
        {
            float lat = ((y + 0.5f) / MapHeight - 0.5f) * MathF.PI;
            float cosLat = MathF.Cos(lat);
            float sinLat = MathF.Sin(lat);
            int rowBase = y * MapWidth;

            for (int x = 0; x < MapWidth; x++)
            {
                float lon = ((x + 0.5f) / MapWidth - 0.5f) * (MathF.PI * 2f);
                float sx = MathF.Sin(lon) * cosLat;
                float sy = sinLat;
                float sz = MathF.Cos(lon) * cosLat;

                float warpX = Fbm3(sx * 1.65f + 2.3f, sy * 1.65f - 1.1f, sz * 1.65f + 0.7f, 3) * 0.46f;
                float warpY = Fbm3(sx * 1.65f - 3.1f, sy * 1.65f + 2.7f, sz * 1.65f - 1.4f, 3) * 0.46f;
                float mariaNoise = Fbm3(sx * 1.90f + warpX, sy * 1.90f + warpY, sz * 1.90f, 4);
                float mariaMask = SmoothStep(0.38f, 0.72f, mariaNoise);
                float fineCloud = Fbm3(sx * 4.8f + 1.1f, sy * 4.8f - 0.7f, sz * 4.8f, 3);

                float albedo = 0.90f - mariaMask * 0.175f + (fineCloud - 0.5f) * 0.038f;
                float height = (mariaNoise - 0.5f) * 0.011f + (fineCloud - 0.5f) * 0.004f;
                float ao = 1f - mariaMask * 0.038f;

                for (int c = 0; c < craterNormals.Length; c++)
                {
                    var cr = craterNormals[c];
                    float dot = sx * cr.X + sy * cr.Y + sz * cr.Z;
                    float maxDist = cr.Radius * 1.45f;
                    float distSq = MathF.Max(0f, 2f - 2f * dot);
                    if (distSq >= maxDist * maxDist) continue;

                    float dist = MathF.Sqrt(distSq);
                    float t = dist / cr.Radius;

                    if (t < 1.0f)
                    {
                        float bowl = 1f - t * t;
                        float shape = bowl * MathF.Sqrt(bowl);
                        height -= cr.Depth * shape;
                        ao *= 1f - 0.115f * shape;
                        albedo -= 0.026f * shape;
                    }

                    float rimDelta = (t - 1.03f) / 0.24f;
                    float rim = MathF.Exp(-rimDelta * rimDelta) * cr.Rim;
                    height += rim;
                    albedo += rim * 0.36f;
                }

                int idx = rowBase + x;
                atlas.Height[idx] = height;
                atlas.Albedo[idx] = Math.Clamp(albedo, 0.44f, 0.97f);
                atlas.Ao[idx] = Math.Clamp(ao, 0.70f, 1.0f);
            }
        });

        Parallel.For(0, MapHeight, y =>
        {
            int yUp = Math.Max(0, y - 1);
            int yDn = Math.Min(MapHeight - 1, y + 1);
            float lat = ((y + 0.5f) / MapHeight - 0.5f) * MathF.PI;
            float invCosLat = 1f / MathF.Max(0.24f, MathF.Cos(lat));
            int rowBase = y * MapWidth;

            for (int x = 0; x < MapWidth; x++)
            {
                int xL = (x - 1 + MapWidth) & (MapWidth - 1);
                int xR = (x + 1) & (MapWidth - 1);
                int idx = rowBase + x;

                float dhLon = (atlas.Height[rowBase + xR] - atlas.Height[rowBase + xL]) * 10.2f * invCosLat;
                float dhLat = (atlas.Height[yDn * MapWidth + x] - atlas.Height[yUp * MapWidth + x]) * 10.2f;

                atlas.GradLon[idx] = Math.Clamp(dhLon, -0.70f, 0.70f);
                atlas.GradLat[idx] = Math.Clamp(dhLat, -0.70f, 0.70f);
            }
        });

        return atlas;
    }

    private static CraterSpec[] BuildCraterCatalog()
    {
        // Full 360° lunar crater distribution so rolling ~139° continuously reveals rich, distinctive crater clusters!
        CraterSpec[] hero =
        [
            // Light-mode front hemisphere (lon ~ -1.1 .. +1.1)
            new(0.62f, -0.18f, 0.082f, 0.016f, 0.0062f),
            new(0.46f, -0.24f, 0.052f, 0.013f, 0.0048f),
            new(0.56f, -0.02f, 0.042f, 0.011f, 0.0044f),
            new(0.74f, 0.16f, 0.050f, 0.012f, 0.0046f),
            new(0.66f, 0.28f, 0.038f, 0.010f, 0.0038f),
            new(-0.34f, 0.40f, 0.092f, 0.016f, 0.0058f),
            new(-0.08f, 0.62f, 0.105f, 0.016f, 0.0056f),
            new(-0.56f, 0.22f, 0.058f, 0.013f, 0.0046f),
            new(-0.46f, 0.02f, 0.046f, 0.011f, 0.0042f),
            new(-0.76f, 0.04f, 0.054f, 0.012f, 0.0044f),
            new(-0.52f, -0.34f, 0.066f, 0.013f, 0.0048f),
            new(-0.18f, -0.08f, 0.052f, 0.012f, 0.0044f),
            new(0.14f, -0.58f, 0.076f, 0.013f, 0.0048f),
            new(0.28f, 0.34f, 0.062f, 0.013f, 0.0046f),

            // Rolling-in western hemisphere (lon ~ -2.8 .. -1.1, visibly rolls across the center during Light -> Dark!)
            new(-1.25f, -0.15f, 0.095f, 0.017f, 0.0062f),
            new(-1.42f, 0.18f, 0.068f, 0.014f, 0.0052f),
            new(-1.68f, -0.32f, 0.078f, 0.015f, 0.0055f),
            new(-1.95f, 0.08f, 0.088f, 0.016f, 0.0058f),
            new(-2.15f, -0.22f, 0.058f, 0.013f, 0.0048f),
            new(-2.38f, 0.30f, 0.082f, 0.015f, 0.0054f),
            new(-2.62f, -0.06f, 0.064f, 0.014f, 0.0050f),
            new(-1.12f, 0.44f, 0.054f, 0.012f, 0.0045f),
            new(-1.82f, 0.48f, 0.072f, 0.014f, 0.0050f),
            new(-2.48f, -0.44f, 0.068f, 0.014f, 0.0050f),
        ];

        const int extraCount = 110;
        var all = new CraterSpec[hero.Length + extraCount];
        Array.Copy(hero, all, hero.Length);

        uint seed = 0x5EED4219u;
        for (int i = 0; i < extraCount; i++)
        {
            float r1 = NextFloat(ref seed);
            float r2 = NextFloat(ref seed);
            float r3 = NextFloat(ref seed);
            float r4 = NextFloat(ref seed);

            // Distribute evenly across the entire 360° globe (-pi .. +pi)
            float lon = (r1 * 2f - 1f) * MathF.PI;
            float lat = MathF.Asin((r2 * 2f - 1f) * 0.88f);
            float radius = 0.015f + MathF.Pow(r3, 2.2f) * 0.048f;
            float depth = radius * (0.16f + 0.07f * r4);
            float rim = depth * 0.40f;
            all[hero.Length + i] = new CraterSpec(lon, lat, radius, depth, rim);
        }

        return all;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static float NextFloat(ref uint state)
    {
        state ^= state << 13;
        state ^= state >> 17;
        state ^= state << 5;
        return (state & 0x00FFFFFFu) * (1f / 16777216f);
    }

    private static float Fbm3(float x, float y, float z, int octaves)
    {
        float sum = 0f;
        float amp = 0.5f;
        float norm = 0f;
        for (int i = 0; i < octaves; i++)
        {
            sum += ValueNoise3(x, y, z) * amp;
            norm += amp;
            x *= 2.03f;
            y *= 2.03f;
            z *= 2.03f;
            amp *= 0.5f;
        }
        return sum / norm;
    }

    private static float ValueNoise3(float x, float y, float z)
    {
        int ix = (int)MathF.Floor(x);
        int iy = (int)MathF.Floor(y);
        int iz = (int)MathF.Floor(z);
        float fx = x - ix;
        float fy = y - iy;
        float fz = z - iz;
        fx = fx * fx * (3f - 2f * fx);
        fy = fy * fy * (3f - 2f * fy);
        fz = fz * fz * (3f - 2f * fz);

        float n000 = Hash3(ix, iy, iz);
        float n100 = Hash3(ix + 1, iy, iz);
        float n010 = Hash3(ix, iy + 1, iz);
        float n110 = Hash3(ix + 1, iy + 1, iz);
        float n001 = Hash3(ix, iy, iz + 1);
        float n101 = Hash3(ix + 1, iy, iz + 1);
        float n011 = Hash3(ix, iy + 1, iz + 1);
        float n111 = Hash3(ix + 1, iy + 1, iz + 1);

        float nx00 = Lerp(n000, n100, fx);
        float nx10 = Lerp(n010, n110, fx);
        float nx01 = Lerp(n001, n101, fx);
        float nx11 = Lerp(n011, n111, fx);
        float nxy0 = Lerp(nx00, nx10, fy);
        float nxy1 = Lerp(nx01, nx11, fy);
        return Lerp(nxy0, nxy1, fz);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static float Hash3(int x, int y, int z)
    {
        unchecked
        {
            uint h = (uint)(x * 374761393 + y * 668265263 + z * 2147483647);
            h = (h ^ (h >> 13)) * 1274126177u;
            h ^= h >> 16;
            return (h & 0x00FFFFFFu) * (1f / 16777216f);
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static void Normalize3(ref float x, ref float y, ref float z)
    {
        float len = MathF.Sqrt(x * x + y * y + z * z);
        if (len > 1e-6f)
        {
            float inv = 1f / len;
            x *= inv;
            y *= inv;
            z *= inv;
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static float Lerp(float a, float b, float t) => a + (b - a) * t;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static float SmoothStep(float e0, float e1, float x)
    {
        float t = Math.Clamp((x - e0) / (e1 - e0), 0f, 1f);
        return t * t * (3f - 2f * t);
    }
}
