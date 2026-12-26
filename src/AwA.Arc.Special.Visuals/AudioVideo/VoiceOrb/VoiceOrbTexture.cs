using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.Intrinsics;
using AwAUI;
using AwAUI.Graphics;

namespace AwA.Arc.Special;

/// <summary>
/// The orb's body as pixels: a square texture (about one texel per 2 px, bilinearly smoothed when drawn) of a two-tint
/// domain-warped fluid marble with sphere limb shading, Fresnel inner rim, soft upper-left specular spot, thinking band,
/// and centre swirl. Computed on the CPU into a reused buffer (zero per-frame allocations) and drawn clipped to the
/// 96-point Catmull-Rom outline geometry so the silhouette stays crisp.
/// </summary>
internal sealed class VoiceOrbTexture
{
    /// <summary>The texture covers ±<see cref="Extent"/> mean radii around the centre (the swell never passes it).</summary>
    public const double Extent = 1.16;

    private static readonly byte[] s_perm = BuildPermutation();

    private int[] _pixels = [];
    private float[] _ux = [];
    private float[] _uy = [];
    private float[] _falloff = [];
    private float[] _angle = [];
    private float[] _limb = [];
    private float[] _fresnel = [];
    private float[] _specular = [];
    private float[] _bandRadial = [];
    private bool[] _inside = [];
    private int[] _spanFirst = [];
    private int[] _spanLast = [];

    // exp(-(δ/0.63)²) for the band's angular profile, δ in [-π, π].
    private const int BandTableSize = 1024;
    private static readonly float[] s_bandAngular = BuildBandTable();

    /// <summary>The texture's side in texels.</summary>
    public int Side { get; private set; }

    /// <summary>The last frame's pixels (premultiplied BGRA8888 little-endian, row-major; texels outside reach stay 0).</summary>
    public int[] Pixels => _pixels;

    /// <summary>The texture side for an orb of <paramref name="size"/> DIP: one texel per ~2.8 DIP, 32 to 112.</summary>
    public static int SideFor(double size) => Math.Clamp((int)Math.Ceiling(size * 0.36), 32, 112);

    /// <summary>Resizes buffers when <paramref name="side"/> changed and precomputes per-texel radial geometry.</summary>
    public void Ensure(int side)
    {
        if (side == Side)
        {
            return;
        }
        Side = side;
        int n = side * side;
        _pixels = new int[n];
        _ux = new float[n];
        _uy = new float[n];
        _falloff = new float[n];
        _angle = new float[n];
        _limb = new float[n];
        _fresnel = new float[n];
        _specular = new float[n];
        _bandRadial = new float[n];
        _inside = new bool[n];
        _spanFirst = new int[side];
        _spanLast = new int[side];
        double step = 2.0 * Extent / side;
        for (int y = 0; y < side; y++)
        {
            double uy = -Extent + (y + 0.5) * step;
            int first = side;
            int last = -1;
            for (int x = 0; x < side; x++)
            {
                double ux = -Extent + (x + 0.5) * step;
                int i = y * side + x;
                double r = Math.Sqrt(ux * ux + uy * uy);
                double rc = Math.Min(r, 1.0);
                _ux[i] = (float)ux;
                _uy[i] = (float)uy;
                _falloff[i] = (float)((1.0 - rc) * (1.0 - rc));
                _angle[i] = (float)Math.Atan2(uy, ux);
                _limb[i] = (float)(rc * rc);
                double fd = (rc - 0.93) / 0.06;
                _fresnel[i] = (float)Math.Exp(-fd * fd);
                double sx = ux + 0.38;
                double sy = uy + 0.42;
                _specular[i] = (float)Math.Exp(-(sx * sx + sy * sy) / 0.16);
                double rd = (rc - 0.86) / 0.17;
                _bandRadial[i] = r > 0.35 ? (float)Math.Exp(-rd * rd) : 0f;
                // Keep one texel margin beyond Extent so bilinear filtering at the outline stays clean.
                bool inside = r <= Extent + step;
                _inside[i] = inside;
                if (inside)
                {
                    if (first == side) first = x;
                    last = x;
                }
            }
            _spanFirst[y] = first;
            _spanLast[y] = last;
        }
    }

    /// <summary>Colors and finish for one theme and tint (rebuilt only when they change).</summary>
    public readonly record struct Palette(
        Color Dark,
        Color Light,
        Color Band,
        Color Highlight,
        double Limb,
        double Fresnel,
        double Specular);

    /// <summary>Renders the marble body into <see cref="Pixels"/> for the current <paramref name="model"/>.</summary>
    public void Render(VoiceOrbModel model, in Palette palette)
    {
        int side = Side;
        if (side == 0)
        {
            return;
        }
        if (Vector128.IsHardwareAccelerated)
        {
            RenderSimd(model, in palette);
            return;
        }
        RenderScalar(model, in palette);
    }

    private void RenderSimd(VoiceOrbModel model, in Palette palette)
    {
        int side = Side;
        double flow = model.Flow;
        double twist = model.Twist;
        double band = model.BandStrength;
        double bandAngle = model.BandAngle;
        double saturation = model.SaturationFactor;

        double spin = 0.07 * flow;
        double spinMod = Math.IEEERemainder(spin, 2.0 * Math.PI);
        var (ssD, csD) = Math.SinCos(spinMod);
        bool swirl = Math.Abs(twist) > 0.002;
        bool drawBand = band > 0.002;
        bool muted = saturation < 0.999;

        Vector128<float> vCs = Vector128.Create((float)csD);
        Vector128<float> vSs = Vector128.Create((float)ssD);
        Vector128<float> vTwist = Vector128.Create((float)twist);
        Vector128<float> vSpin = Vector128.Create((float)spinMod);
        Vector128<float> vDriftX = Vector128.Create((float)(0.11 * flow));
        Vector128<float> vDriftY = Vector128.Create((float)(-0.07 * flow));
        Vector128<float> vW1y = Vector128.Create((float)(9.2 + 0.13 * flow));
        Vector128<float> vW2x = Vector128.Create((float)(8.3 - 0.1 * flow));

        Vector128<float> vDr = Vector128.Create(palette.Dark.R);
        Vector128<float> vDg = Vector128.Create(palette.Dark.G);
        Vector128<float> vDb = Vector128.Create(palette.Dark.B);
        Vector128<float> vLr = Vector128.Create(palette.Light.R);
        Vector128<float> vLg = Vector128.Create(palette.Light.G);
        Vector128<float> vLb = Vector128.Create(palette.Light.B);
        Vector128<float> vBr = Vector128.Create(palette.Band.R);
        Vector128<float> vBg = Vector128.Create(palette.Band.G);
        Vector128<float> vBb = Vector128.Create(palette.Band.B);
        Vector128<float> vHr = Vector128.Create(palette.Highlight.R);
        Vector128<float> vHg = Vector128.Create(palette.Highlight.G);
        Vector128<float> vHb = Vector128.Create(palette.Highlight.B);

        Vector128<float> vGlow = Vector128.Create((float)(0.12 * band));
        Vector128<float> vLimbK = Vector128.Create((float)palette.Limb);
        Vector128<float> vFresnelK = Vector128.Create((float)palette.Fresnel);
        Vector128<float> vSpecularK = Vector128.Create((float)palette.Specular);
        Vector128<float> vBandWeight = Vector128.Create((float)(0.9 * band));
        Vector128<float> vBandAngle = Vector128.Create((float)bandAngle);
        Vector128<float> vTableScale = Vector128.Create((float)(BandTableSize / (2.0 * Math.PI)));
        Vector128<float> vSat = Vector128.Create((float)saturation);
        Vector128<float> vDim = Vector128.Create((float)(0.9 + 0.1 * saturation));

        Vector128<float> vZero = Vector128<float>.Zero;
        Vector128<float> vOne = Vector128.Create(1f);
        Vector128<float> vHalf = Vector128.Create(0.5f);
        Vector128<float> v255 = Vector128.Create(255f);
        Vector128<float> vTau = Vector128.Create(MathF.Tau);
        Vector128<float> vPi = Vector128.Create(MathF.PI);
        Vector128<float> vInvTau = Vector128.Create(1f / MathF.Tau);
        Vector128<float> vInvRange = Vector128.Create(1f / 1.05f);
        Vector128<float> v13 = Vector128.Create(1.3f);
        Vector128<float> v17 = Vector128.Create(1.7f);
        Vector128<float> v28 = Vector128.Create(2.8f);
        Vector128<int> vAlphaMask = Vector128.Create(unchecked((int)0xFF000000));
        Vector128<int> vMaxSlot = Vector128.Create(BandTableSize - 1);

        ref byte perm = ref MemoryMarshal.GetArrayDataReference(s_perm);
        ref float ux = ref MemoryMarshal.GetArrayDataReference(_ux);
        ref float uy = ref MemoryMarshal.GetArrayDataReference(_uy);
        ref float falloff = ref MemoryMarshal.GetArrayDataReference(_falloff);
        ref float limb = ref MemoryMarshal.GetArrayDataReference(_limb);
        ref float fresnel = ref MemoryMarshal.GetArrayDataReference(_fresnel);
        ref float specular = ref MemoryMarshal.GetArrayDataReference(_specular);
        ref float angle = ref MemoryMarshal.GetArrayDataReference(_angle);
        ref float bandRadial = ref MemoryMarshal.GetArrayDataReference(_bandRadial);
        ref int pixels = ref MemoryMarshal.GetArrayDataReference(_pixels);
        ref float bandTable = ref MemoryMarshal.GetArrayDataReference(s_bandAngular);

        // Scalar constants for the 0..3 trailing texels per row.
        double glow = 0.12 * band;
        double dr = palette.Dark.R, dg = palette.Dark.G, db = palette.Dark.B;
        double lr = palette.Light.R, lg = palette.Light.G, lb = palette.Light.B;
        double br = palette.Band.R, bg = palette.Band.G, bb = palette.Band.B;
        double hr = palette.Highlight.R, hg = palette.Highlight.G, hb = palette.Highlight.B;
        double limbK = palette.Limb, fresnelK = palette.Fresnel, specularK = palette.Specular;
        double driftX = 0.11 * flow, driftY = -0.07 * flow, w1y = 9.2 + 0.13 * flow, w2x = 8.3 - 0.1 * flow;
        double bandWeight = 0.9 * band, tableScale = BandTableSize / (2.0 * Math.PI), dim = 0.9 + 0.1 * saturation;

        for (int row = 0; row < side; row++)
        {
            int from = _spanFirst[row];
            int to = _spanLast[row];
            if (from > to)
            {
                continue;
            }
            int rowBase = row * side;
            int x0 = from;
            for (; x0 + 4 <= to + 1; x0 += 4)
            {
                nuint idx = (nuint)(rowBase + x0);
                Vector128<float> vx = Vector128.LoadUnsafe(ref ux, idx);
                Vector128<float> vy = Vector128.LoadUnsafe(ref uy, idx);
                Vector128<float> ct, st;
                if (swirl)
                {
                    Vector128<float> turn = vTwist * Vector128.LoadUnsafe(ref falloff, idx) + vSpin;
                    SinCos4(turn, out st, out ct);
                }
                else
                {
                    ct = vCs;
                    st = vSs;
                }

                Vector128<float> qx = vx * ct - vy * st + vDriftX;
                Vector128<float> qy = vx * st + vy * ct + vDriftY;

                Vector128<float> w1 = Noise4(qx + v17, qy + vW1y, ref perm);
                Vector128<float> w2 = Noise4(qx + vW2x, qy + v28, ref perm);
                Vector128<float> mm = Noise4(qx * v13 + v13 * w1, qy * v13 + v13 * w2, ref perm);

                Vector128<float> s = Vector128.Min(Vector128.Max((mm + vHalf) * vInvRange, vZero), vOne);
                s = s * s * (Vector128.Create(3f) - Vector128.Create(2f) * s);
                Vector128<float> t = Vector128.Create(0.1f) + Vector128.Create(0.9f) * s * s * (Vector128.Create(0.6f) + Vector128.Create(0.4f) * s);

                Vector128<float> cr = Mix4(vDr, vLr, t);
                Vector128<float> cg = Mix4(vDg, vLg, t);
                Vector128<float> cb = Mix4(vDb, vLb, t);

                cr = Mix4(cr, vLr, vGlow);
                cg = Mix4(cg, vLg, vGlow);
                cb = Mix4(cb, vLb, vGlow);

                Vector128<float> shade = vOne - vLimbK * Vector128.LoadUnsafe(ref limb, idx);
                cr *= shade;
                cg *= shade;
                cb *= shade;

                Vector128<float> fv = vFresnelK * Vector128.LoadUnsafe(ref fresnel, idx);
                cr = Mix4(cr, vLr, fv);
                cg = Mix4(cg, vLg, fv);
                cb = Mix4(cb, vLb, fv);

                Vector128<float> sp = vSpecularK * Vector128.LoadUnsafe(ref specular, idx);
                cr = Mix4(cr, vHr, sp);
                cg = Mix4(cg, vHg, sp);
                cb = Mix4(cb, vHb, sp);

                if (drawBand)
                {
                    Vector128<float> radial = Vector128.LoadUnsafe(ref bandRadial, idx);
                    if (Vector128.GreaterThanAny(radial, vZero))
                    {
                        Vector128<float> delta = Vector128.LoadUnsafe(ref angle, idx) - vBandAngle;
                        delta -= vTau * Vector128.Floor((delta + vPi) * vInvTau);
                        Vector128<int> slot = Vector128.Min(
                            Vector128.Max(Vector128.ConvertToInt32((delta + vPi) * vTableScale), Vector128<int>.Zero),
                            vMaxSlot);
                        Vector128<float> ang = Vector128.Create(
                            Unsafe.Add(ref bandTable, slot.GetElement(0)),
                            Unsafe.Add(ref bandTable, slot.GetElement(1)),
                            Unsafe.Add(ref bandTable, slot.GetElement(2)),
                            Unsafe.Add(ref bandTable, slot.GetElement(3)));
                        Vector128<float> w = vBandWeight * radial * ang;
                        cr = Mix4(cr, vBr, w);
                        cg = Mix4(cg, vBg, w);
                        cb = Mix4(cb, vBb, w);
                    }
                }

                if (muted)
                {
                    Vector128<float> luma = Vector128.Create(0.2126f) * cr + Vector128.Create(0.7152f) * cg + Vector128.Create(0.0722f) * cb;
                    cr = Mix4(luma, cr, vSat) * vDim;
                    cg = Mix4(luma, cg, vSat) * vDim;
                    cb = Mix4(luma, cb, vSat) * vDim;
                }

                Vector128<int> ri = Vector128.ConvertToInt32(Vector128.Min(Vector128.Max(cr, vZero), vOne) * v255 + vHalf);
                Vector128<int> gi = Vector128.ConvertToInt32(Vector128.Min(Vector128.Max(cg, vZero), vOne) * v255 + vHalf);
                Vector128<int> bi = Vector128.ConvertToInt32(Vector128.Min(Vector128.Max(cb, vZero), vOne) * v255 + vHalf);
                Vector128<int> packed = vAlphaMask | Vector128.ShiftLeft(ri, 16) | Vector128.ShiftLeft(gi, 8) | bi;
                packed.StoreUnsafe(ref pixels, idx);
            }

            for (; x0 <= to; x0++)
            {
                int i = rowBase + x0;
                double x = _ux[i];
                double y = _uy[i];
                double ct = csD;
                double st = ssD;
                if (swirl)
                {
                    double turn = twist * _falloff[i] + spinMod;
                    (st, ct) = Math.SinCos(turn);
                }
                double qx = x * ct - y * st + driftX;
                double qy = x * st + y * ct + driftY;

                double w1 = Noise(qx + 1.7, qy + w1y);
                double w2 = Noise(qx + w2x, qy + 2.8);
                double m = Noise(qx * 1.3 + 1.3 * w1, qy * 1.3 + 1.3 * w2);

                double stripe = SmoothStep(-0.5, 0.55, m);
                double t = 0.1 + 0.9 * stripe * stripe * (0.6 + 0.4 * stripe);
                double cr = dr + (lr - dr) * t;
                double cg = dg + (lg - dg) * t;
                double cb = db + (lb - db) * t;

                cr += (lr - cr) * glow;
                cg += (lg - cg) * glow;
                cb += (lb - cb) * glow;

                double shade = 1.0 - limbK * _limb[i];
                cr *= shade;
                cg *= shade;
                cb *= shade;

                double fv = fresnelK * _fresnel[i];
                cr += (lr - cr) * fv;
                cg += (lg - cg) * fv;
                cb += (lb - cb) * fv;

                double sp = specularK * _specular[i];
                cr += (hr - cr) * sp;
                cg += (hg - cg) * sp;
                cb += (hb - cb) * sp;

                if (drawBand && _bandRadial[i] > 0f)
                {
                    double delta = _angle[i] - bandAngle;
                    delta -= 2.0 * Math.PI * Math.Floor((delta + Math.PI) / (2.0 * Math.PI));
                    int slot = (int)((delta + Math.PI) * tableScale);
                    double weight = bandWeight * s_bandAngular[Math.Clamp(slot, 0, BandTableSize - 1)] * _bandRadial[i];
                    cr += (br - cr) * weight;
                    cg += (bg - cg) * weight;
                    cb += (bb - cb) * weight;
                }

                if (muted)
                {
                    double luma = 0.2126 * cr + 0.7152 * cg + 0.0722 * cb;
                    cr = (luma + (cr - luma) * saturation) * dim;
                    cg = (luma + (cg - luma) * saturation) * dim;
                    cb = (luma + (cb - luma) * saturation) * dim;
                }

                _pixels[i] = PackBgra(cr, cg, cb);
            }
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static Vector128<float> Mix4(Vector128<float> a, Vector128<float> b, Vector128<float> t)
        => a + (b - a) * t;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static void SinCos4(Vector128<float> x, out Vector128<float> sin, out Vector128<float> cos)
    {
        Vector128<float> kf = Vector128.Floor(x * Vector128.Create(2f / MathF.PI) + Vector128.Create(0.5f));
        Vector128<int> ki = Vector128.ConvertToInt32(kf);
        Vector128<float> r = x - kf * Vector128.Create(MathF.PI * 0.5f);
        Vector128<float> r2 = r * r;

        Vector128<float> sinR = r * (Vector128.Create(1f) + r2 * (Vector128.Create(-1f / 6f) + r2 * (Vector128.Create(1f / 120f) + r2 * Vector128.Create(-1f / 5040f))));
        Vector128<float> cosR = Vector128.Create(1f) + r2 * (Vector128.Create(-0.5f) + r2 * (Vector128.Create(1f / 24f) + r2 * (Vector128.Create(-1f / 720f) + r2 * Vector128.Create(1f / 40320f))));

        Vector128<int> swap = Vector128.Equals(ki & Vector128.Create(1), Vector128.Create(1));
        Vector128<float> s0 = Vector128.ConditionalSelect(swap.AsSingle(), cosR, sinR);
        Vector128<float> c0 = Vector128.ConditionalSelect(swap.AsSingle(), sinR, cosR);

        Vector128<int> signS = Vector128.ShiftLeft(ki & Vector128.Create(2), 30);
        Vector128<int> signC = Vector128.ShiftLeft((ki + Vector128.Create(1)) & Vector128.Create(2), 30);
        sin = (s0.AsInt32() ^ signS).AsSingle();
        cos = (c0.AsInt32() ^ signC).AsSingle();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static Vector128<float> Noise4(Vector128<float> x, Vector128<float> y, ref byte p)
    {
        Vector128<float> xf = Vector128.Floor(x);
        Vector128<float> yf = Vector128.Floor(y);
        Vector128<int> xi = Vector128.ConvertToInt32(xf) & Vector128.Create(255);
        Vector128<int> yi = Vector128.ConvertToInt32(yf) & Vector128.Create(255);
        x -= xf;
        y -= yf;

        Vector128<float> c6 = Vector128.Create(6f);
        Vector128<float> c15 = Vector128.Create(15f);
        Vector128<float> c10 = Vector128.Create(10f);
        Vector128<float> u = x * x * x * (x * (x * c6 - c15) + c10);
        Vector128<float> v = y * y * y * (y * (y * c6 - c15) + c10);

        int x0 = xi.GetElement(0), y0 = yi.GetElement(0);
        int x1 = xi.GetElement(1), y1 = yi.GetElement(1);
        int x2 = xi.GetElement(2), y2 = yi.GetElement(2);
        int x3 = xi.GetElement(3), y3 = yi.GetElement(3);

        int h00 = Unsafe.Add(ref p, x0) + y0, h10 = Unsafe.Add(ref p, x0 + 1) + y0;
        int h01 = Unsafe.Add(ref p, x1) + y1, h11 = Unsafe.Add(ref p, x1 + 1) + y1;
        int h02 = Unsafe.Add(ref p, x2) + y2, h12 = Unsafe.Add(ref p, x2 + 1) + y2;
        int h03 = Unsafe.Add(ref p, x3) + y3, h13 = Unsafe.Add(ref p, x3 + 1) + y3;

        Vector128<int> aa = Vector128.Create((int)Unsafe.Add(ref p, h00), Unsafe.Add(ref p, h01), Unsafe.Add(ref p, h02), Unsafe.Add(ref p, h03));
        Vector128<int> ab = Vector128.Create((int)Unsafe.Add(ref p, h00 + 1), Unsafe.Add(ref p, h01 + 1), Unsafe.Add(ref p, h02 + 1), Unsafe.Add(ref p, h03 + 1));
        Vector128<int> ba = Vector128.Create((int)Unsafe.Add(ref p, h10), Unsafe.Add(ref p, h11), Unsafe.Add(ref p, h12), Unsafe.Add(ref p, h13));
        Vector128<int> bb = Vector128.Create((int)Unsafe.Add(ref p, h10 + 1), Unsafe.Add(ref p, h11 + 1), Unsafe.Add(ref p, h12 + 1), Unsafe.Add(ref p, h13 + 1));

        Vector128<float> one = Vector128.Create(1f);
        Vector128<float> xm1 = x - one;
        Vector128<float> ym1 = y - one;
        Vector128<float> lx1 = Mix4(Grad4(aa, x, y), Grad4(ba, xm1, y), u);
        Vector128<float> lx2 = Mix4(Grad4(ab, x, ym1), Grad4(bb, xm1, ym1), u);
        return Mix4(lx1, lx2, v);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static Vector128<float> Grad4(Vector128<int> h, Vector128<float> x, Vector128<float> y)
    {
        h &= Vector128.Create(7);
        Vector128<int> four = Vector128.LessThan(h, Vector128.Create(4));
        Vector128<int> six = Vector128.LessThan(h, Vector128.Create(6));
        Vector128<int> bit0 = Vector128.ShiftLeft(h, 31);
        Vector128<int> bit1 = Vector128.ShiftLeft(Vector128.ShiftRightArithmetic(h, 1), 31);
        Vector128<int> sx = (x.AsInt32() ^ bit0) & six;
        Vector128<int> sy = Vector128.ConditionalSelect(four, y.AsInt32() ^ bit1, Vector128.AndNot(y.AsInt32() ^ bit0, six));
        return sx.AsSingle() + sy.AsSingle();
    }

    private void RenderScalar(VoiceOrbModel model, in Palette palette)
    {
        int side = Side;
        double flow = model.Flow;
        double twist = model.Twist;
        double band = model.BandStrength;
        double bandAngle = model.BandAngle;
        double saturation = model.SaturationFactor;
        double glow = 0.12 * band;
        double dr = palette.Dark.R;
        double dg = palette.Dark.G;
        double db = palette.Dark.B;
        double lr = palette.Light.R;
        double lg = palette.Light.G;
        double lb = palette.Light.B;
        double br = palette.Band.R;
        double bg = palette.Band.G;
        double bb = palette.Band.B;
        double hr = palette.Highlight.R;
        double hg = palette.Highlight.G;
        double hb = palette.Highlight.B;
        double limbK = palette.Limb;
        double fresnelK = palette.Fresnel;
        double specularK = palette.Specular;

        double spin = 0.07 * flow;
        double driftX = 0.11 * flow;
        double driftY = -0.07 * flow;
        double w1y = 9.2 + 0.13 * flow;
        double w2x = 8.3 - 0.1 * flow;
        bool swirl = Math.Abs(twist) > 0.002;
        double cs = Math.Cos(spin);
        double ss = Math.Sin(spin);
        bool drawBand = band > 0.002;
        double bandWeight = 0.9 * band;
        double tableScale = BandTableSize / (2.0 * Math.PI);
        bool muted = saturation < 0.999;
        double dim = 0.9 + 0.1 * saturation;
        int n = side * side;
        int[] pixels = _pixels;

        for (int i = 0; i < n; i++)
        {
            if (!_inside[i])
            {
                continue;
            }
            double ux = _ux[i];
            double uy = _uy[i];
            double ct = cs;
            double st = ss;
            if (swirl)
            {
                double turn = twist * _falloff[i] + spin;
                ct = Math.Cos(turn);
                st = Math.Sin(turn);
            }
            double qx = ux * ct - uy * st + driftX;
            double qy = ux * st + uy * ct + driftY;

            // Domain warp: two noise fields displace the third to produce folded marble veins.
            double w1 = Noise(qx + 1.7, qy + w1y);
            double w2 = Noise(qx + w2x, qy + 2.8);
            double m = Noise(qx * 1.3 + 1.3 * w1, qy * 1.3 + 1.3 * w2);

            double stripe = SmoothStep(-0.5, 0.55, m);
            double t = 0.1 + 0.9 * stripe * stripe * (0.6 + 0.4 * stripe);
            double cr = dr + (lr - dr) * t;
            double cg = dg + (lg - dg) * t;
            double cb = db + (lb - db) * t;

            // Thinking lifts the whole body toward the light tint.
            cr += (lr - cr) * glow;
            cg += (lg - cg) * glow;
            cb += (lb - cb) * glow;

            // Sphere limb shading and Fresnel inner rim.
            double shade = 1.0 - limbK * _limb[i];
            cr *= shade;
            cg *= shade;
            cb *= shade;

            double fresnel = fresnelK * _fresnel[i];
            cr += (lr - cr) * fresnel;
            cg += (lg - cg) * fresnel;
            cb += (lb - cb) * fresnel;

            // Upper-left soft optical specular spot.
            double spec = specularK * _specular[i];
            cr += (hr - cr) * spec;
            cg += (hg - cg) * spec;
            cb += (hb - cb) * spec;

            // Thinking band: bright arc just inside the rim (half width ≈ 60°).
            if (drawBand && _bandRadial[i] > 0f)
            {
                double delta = _angle[i] - bandAngle;
                delta -= 2.0 * Math.PI * Math.Floor((delta + Math.PI) / (2.0 * Math.PI));
                int slot = (int)((delta + Math.PI) * tableScale);
                double weight = bandWeight * s_bandAngular[Math.Clamp(slot, 0, BandTableSize - 1)] * _bandRadial[i];
                cr += (br - cr) * weight;
                cg += (bg - cg) * weight;
                cb += (bb - cb) * weight;
            }

            // Muted: color drains toward gray and dims slightly.
            if (muted)
            {
                double luma = 0.2126 * cr + 0.7152 * cg + 0.0722 * cb;
                cr = (luma + (cr - luma) * saturation) * dim;
                cg = (luma + (cg - luma) * saturation) * dim;
                cb = (luma + (cb - luma) * saturation) * dim;
            }

            pixels[i] = PackBgra(cr, cg, cb);
        }
    }

    /// <summary>Copies <see cref="Pixels"/> into a <see cref="PixelFormat.Bgra8888"/> AwAUI <see cref="Bitmap"/>.</summary>
    public void CopyToBitmap(Bitmap bitmap)
    {
        int side = Side;
        if (side == 0 || bitmap.Width != side || bitmap.Height != side)
        {
            return;
        }
        int rowBytes = side * 4;
        for (int y = 0; y < side; y++)
        {
            var src = MemoryMarshal.AsBytes(_pixels.AsSpan(y * side, side)).Slice(0, rowBytes);
            src.CopyTo(bitmap.GetRow(y));
        }
        bitmap.Invalidate();
    }

    private static float[] BuildBandTable()
    {
        var table = new float[BandTableSize];
        for (int i = 0; i < BandTableSize; i++)
        {
            double delta = (i + 0.5) / BandTableSize * 2.0 * Math.PI - Math.PI;
            double ad = delta / 0.63;
            table[i] = (float)Math.Exp(-ad * ad);
        }
        return table;
    }

    private static int PackBgra(double r, double g, double b)
    {
        int ri = (int)(Math.Clamp(r, 0.0, 1.0) * 255.0 + 0.5);
        int gi = (int)(Math.Clamp(g, 0.0, 1.0) * 255.0 + 0.5);
        int bi = (int)(Math.Clamp(b, 0.0, 1.0) * 255.0 + 0.5);
        return unchecked((int)(0xFF000000u | ((uint)ri << 16) | ((uint)gi << 8) | (uint)bi));
    }

    private static double SmoothStep(double a, double b, double x)
    {
        double t = Math.Clamp((x - a) / (b - a), 0.0, 1.0);
        return t * t * (3.0 - 2.0 * t);
    }

    /// <summary>2D gradient noise (Perlin), roughly −0.7 to 0.7.</summary>
    internal static double Noise(double x, double y)
    {
        double xf = Math.Floor(x);
        double yf = Math.Floor(y);
        int xi = (int)xf & 255;
        int yi = (int)yf & 255;
        x -= xf;
        y -= yf;
        double u = x * x * x * (x * (x * 6.0 - 15.0) + 10.0);
        double v = y * y * y * (y * (y * 6.0 - 15.0) + 10.0);
        byte[] p = s_perm;
        int aa = p[p[xi] + yi];
        int ab = p[p[xi] + yi + 1];
        int ba = p[p[xi + 1] + yi];
        int bb = p[p[xi + 1] + yi + 1];
        double x1 = Lerp(Grad(aa, x, y), Grad(ba, x - 1.0, y), u);
        double x2 = Lerp(Grad(ab, x, y - 1.0), Grad(bb, x - 1.0, y - 1.0), u);
        return Lerp(x1, x2, v);
    }

    private static double Lerp(double a, double b, double t) => a + (b - a) * t;

    private static double Grad(int hash, double x, double y) => (hash & 7) switch
    {
        0 => x + y,
        1 => -x + y,
        2 => x - y,
        3 => -x - y,
        4 => x,
        5 => -x,
        6 => y,
        _ => -y,
    };

    private static byte[] BuildPermutation()
    {
        var source = new byte[256];
        for (int i = 0; i < 256; i++)
        {
            source[i] = (byte)i;
        }
        uint state = 0x2545F491u;
        for (int i = 255; i > 0; i--)
        {
            state ^= state << 13;
            state ^= state >> 17;
            state ^= state << 5;
            int j = (int)(state % (uint)(i + 1));
            (source[i], source[j]) = (source[j], source[i]);
        }
        var perm = new byte[512 + 2];
        for (int i = 0; i < perm.Length; i++)
        {
            perm[i] = source[i & 255];
        }
        return perm;
    }
}
