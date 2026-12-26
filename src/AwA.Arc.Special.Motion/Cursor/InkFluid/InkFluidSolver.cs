using System;
using System.Numerics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.Intrinsics;
using System.Runtime.Intrinsics.Arm;
using System.Runtime.Intrinsics.X86;
using AwAUI;
using AwAUI.Graphics;

namespace AwA.Arc.Special;

/// <summary>
/// The fluid engine of <see cref="InkFluid"/>: Stam's stable fluids on a velocity grid (semi-Lagrangian advection,
/// vorticity confinement, 20-step Jacobi pressure projection) carrying two shares of ink on a 2x finer grid — a neutral
/// share and an accent share that smoothly shifts into neutral ink as it spreads. Runs on the CPU with SIMD
/// <see cref="Vector128{T}"/> acceleration and row-span culling; <see cref="Compose"/> turns the ink field into
/// premultiplied BGRA8888 pixels with slope lighting and anti-banding dither.
/// </summary>
/// <remarks>
/// Grid coordinates are cell centres with y down; velocities are in velocity cells per second. Positions handed in from
/// outside are fractions of the field (0 to 1 on both axes).
/// </remarks>
internal sealed class InkFluidSolver
{
    /// <summary>The pressure solve runs 20 Jacobi iterations per step.</summary>
    public const int PressureIterations = 20;

    // How fast velocity and ink fade, per second (divided by 1 + rate * dt each step).
    private const float VelocityDissipation = 0.3f;
    private const float InkDissipation = 1.0f;

    // How fast accent ink turns neutral, per second.
    private const float TintFade = 0.25f;

    // Vorticity confinement: puts back the small swirls the coarse grid smears out.
    private const float CurlStrength = 16f;

    // The pressure of the last step is kept at this share as the next solve's starting guess.
    private const float PressureCarry = 0.8f;

    // Below this density a cell paints nothing.
    private const float EmptyDensity = 0.0004f;

    // Accent ink covers this much more than neutral ink at the same density.
    private const float AccentBoost = 1.7f;

    // Ink below this is invisible (the picture ignores density under 0.0004) and is dropped. Without it, exponential
    // fading never reaches zero: every cell stays live, and values sink into subnormals.
    private const float InkFloor = 1e-4f;

    // The same for velocity (cells per second) and pressure.
    private const float VelocityFloor = 1e-4f;
    private const float PressureFloor = 1e-6f;

    // Cost grows with cell count, so a wide banner would cost several times a card at the same quality. Past this
    // aspect the grids shrink to keep the cell count of this aspect; the cells stay square.
    private const double MaxCostAspect = 2.5;

    private static readonly float[] s_absorb = BuildAbsorb();

    private float[] _u = [];
    private float[] _v = [];
    private float[] _uNext = [];
    private float[] _vNext = [];
    private float[] _pressure = [];
    private float[] _pressureNext = [];
    private float[] _divergence = [];
    private float[] _curl = [];
    // Interleaved [neutral0, accent0, neutral1, accent1, ...] so AdvectInk fetches both shares in one 128-bit load.
    private float[] _ink = [];
    private float[] _inkNext = [];
    private float[] _density = [];
    private float[] _dither = [];
    private bool _densityValid;

    // Per ink row, the first and last cell that may hold ink (first > last when none does); every cell outside is zero.
    private int[] _inkFirst = [];
    private int[] _inkLast = [];
    private int[] _nextFirst = [];
    private int[] _nextLast = [];

    // Advection's lookups: where each ink column falls on the velocity grid, and one velocity row at an ink row's height.
    private int[] _columnCell = [];
    private float[] _columnWeight = [];
    private float[] _rowU = [];
    private float[] _rowV = [];
    private float[] _inkRowU = [];
    private float[] _inkRowV = [];

    /// <summary>Velocity grid columns.</summary>
    public int Columns { get; private set; }

    /// <summary>Velocity grid rows.</summary>
    public int Rows { get; private set; }

    /// <summary>Ink grid columns (width of the composed pixel buffer).</summary>
    public int InkColumns { get; private set; }

    /// <summary>Ink grid rows (height of the composed pixel buffer).</summary>
    public int InkRows { get; private set; }

    /// <summary>
    /// Sizes the grids for a field of <paramref name="aspect"/> (width over height): the velocity grid has
    /// <paramref name="cells"/> on its short side, the ink grid <paramref name="inkCells"/>, both fewer on a field
    /// wider than <see cref="MaxCostAspect"/>. Clears the fluid.
    /// </summary>
    public void Resize(double aspect, int cells, int inkCells)
    {
        aspect = double.IsFinite(aspect) && aspect > 0.0 ? Math.Clamp(aspect, 0.1, 10.0) : 1.0;
        double stretch = aspect >= 1.0 ? aspect : 1.0 / aspect;
        double shrink = stretch > MaxCostAspect ? Math.Sqrt(MaxCostAspect / stretch) : 1.0;
        (Columns, Rows) = Fit(aspect, Math.Max(8, (int)Math.Round(cells * shrink)));
        (InkColumns, InkRows) = Fit(aspect, Math.Max(8, (int)Math.Round(inkCells * shrink)));

        int count = Columns * Rows;
        _u = new float[count];
        _v = new float[count];
        _uNext = new float[count];
        _vNext = new float[count];
        _pressure = new float[count];
        _pressureNext = new float[count];
        _divergence = new float[count];
        _curl = new float[count];

        int inkCount = InkColumns * InkRows;
        _ink = new float[inkCount * 2];
        _inkNext = new float[inkCount * 2];
        _density = new float[inkCount];
        _densityValid = false;
        _dither = new float[inkCount];
        for (int j = 0; j < InkRows; j++)
        {
            for (int i = 0; i < InkColumns; i++)
            {
                // A touch of noise in the coverage keeps faint gradients from banding.
                _dither[j * InkColumns + i] = (Hash(i, j) - 0.5f) / 255f;
            }
        }

        _inkFirst = new int[InkRows];
        _inkLast = new int[InkRows];
        _nextFirst = new int[InkRows];
        _nextLast = new int[InkRows];
        ResetInkSpans();

        _columnCell = new int[InkColumns];
        _columnWeight = new float[InkColumns];
        float toVelocity = (float)Columns / InkColumns;
        for (int i = 0; i < InkColumns; i++)
        {
            float x = Math.Clamp((i + 0.5f) * toVelocity - 0.5f, 0f, Columns - 1.001f);
            _columnCell[i] = (int)x;
            _columnWeight[i] = x - (int)x;
        }
        _rowU = new float[Columns];
        _rowV = new float[Columns];
        _inkRowU = new float[InkColumns];
        _inkRowV = new float[InkColumns];
    }

    /// <summary>The total ink on the field (both shares), for knowing when it has faded.</summary>
    public double TotalInk()
    {
        double sum = 0.0;
        for (int i = 0; i < _ink.Length; i++)
        {
            sum += _ink[i];
        }
        return sum;
    }

    /// <summary>The accent share of the ink, summed over the field.</summary>
    public double TotalAccent()
    {
        double sum = 0.0;
        for (int i = 1; i < _ink.Length; i += 2)
        {
            sum += _ink[i];
        }
        return sum;
    }

    /// <summary>The fastest speed on the velocity grid, in cells per second.</summary>
    public double MaxSpeed()
    {
        double max = 0.0;
        for (int i = 0; i < _u.Length; i++)
        {
            max = Math.Max(max, Math.Abs(_u[i]) + Math.Abs(_v[i]));
        }
        return max;
    }

    /// <summary>Clears velocity, pressure and ink.</summary>
    public void Clear()
    {
        Array.Clear(_u);
        Array.Clear(_v);
        Array.Clear(_pressure);
        Array.Clear(_ink);
        Array.Clear(_density);
        _densityValid = true;
        ResetInkSpans();
    }

    /// <summary>
    /// Adds a soft blob of force and ink at (<paramref name="x"/>, <paramref name="y"/>) (fractions of the field):
    /// the velocity (<paramref name="forceX"/>, <paramref name="forceY"/>) in cells per second, and the two shares of
    /// ink, all falling off as a Gaussian of <paramref name="radius"/> (a fraction of the short side).
    /// </summary>
    public void Splat(double x, double y, double forceX, double forceY, double neutral, double accent, double radius)
    {
        if (Columns == 0)
        {
            return;
        }
        int shortCells = Math.Min(Columns, Rows);
        AddGaussian(_u, _v, Columns, Rows, x, y, radius * shortCells, (float)forceX, (float)forceY);
        int inkShort = Math.Min(InkColumns, InkRows);
        var (left, right, top, bottom) = AddGaussianInterleaved(_ink, InkColumns, InkRows, x, y, radius * inkShort, (float)neutral, (float)accent);
        for (int j = top; j <= bottom; j++)
        {
            _inkFirst[j] = Math.Min(_inkFirst[j], left);
            _inkLast[j] = Math.Max(_inkLast[j], right);
        }
        _densityValid = false;
    }

    /// <summary>Advances the fluid by <paramref name="dt"/> seconds.</summary>
    public void Step(double dt)
    {
        if (Columns == 0)
        {
            return;
        }
        float step = (float)Math.Clamp(dt, 0.0, 1.0 / 30.0);
        ConfineVorticity(step);
        Project();
        AdvectVelocity(step);
        AdvectInk(step);
    }

    private static (int Columns, int Rows) Fit(double aspect, int cells) =>
        aspect >= 1.0
            ? ((int)Math.Round(cells * aspect, MidpointRounding.AwayFromZero), cells)
            : (cells, (int)Math.Round(cells / aspect, MidpointRounding.AwayFromZero));

    private void ResetInkSpans()
    {
        Array.Fill(_inkFirst, InkColumns);
        Array.Fill(_inkLast, -1);
    }

    /// <summary>Adds the Gaussian blob; returns the cell rectangle it may have touched.</summary>
    private static (int Left, int Right, int Top, int Bottom) AddGaussian(
        float[] first,
        float[] second,
        int columns,
        int rows,
        double x,
        double y,
        double sigma,
        float a,
        float b)
    {
        sigma = Math.Max(0.5, sigma);
        double cx = x * columns - 0.5;
        double cy = y * rows - 0.5;
        int reach = (int)Math.Ceiling(sigma * 3.0);
        int left = Math.Max(0, (int)Math.Floor(cx) - reach);
        int right = Math.Min(columns - 1, (int)Math.Ceiling(cx) + reach);
        int top = Math.Max(0, (int)Math.Floor(cy) - reach);
        int bottom = Math.Min(rows - 1, (int)Math.Ceiling(cy) + reach);
        int span = right - left + 1;
        if (span <= 0 || top > bottom)
        {
            return (left, right, top, bottom);
        }

        double inverse = 1.0 / (2.0 * sigma * sigma);
        Span<float> wx = span <= 256 ? stackalloc float[span] : new float[span];
        for (int k = 0; k < span; k++)
        {
            double dx = (left + k) - cx;
            wx[k] = (float)Math.Exp(-(dx * dx) * inverse);
        }

        ref float firstRef = ref MemoryMarshal.GetArrayDataReference(first);
        ref float secondRef = ref MemoryMarshal.GetArrayDataReference(second);
        ref float wxRef = ref MemoryMarshal.GetReference(wx);

        for (int j = top; j <= bottom; j++)
        {
            double dy = j - cy;
            float wy = (float)Math.Exp(-(dy * dy) * inverse);
            if (wy < 0.001f)
            {
                continue;
            }

            // wx is unimodal around cx, so trimming from both ends skips the exact cells where wy * wx < 0.001f.
            float minWx = 0.001f / wy;
            int kStart = 0;
            while (kStart < span && Unsafe.Add(ref wxRef, kStart) < minWx)
            {
                kStart++;
            }
            if (kStart >= span)
            {
                continue;
            }
            int kEnd = span - 1;
            while (kEnd > kStart && Unsafe.Add(ref wxRef, kEnd) < minWx)
            {
                kEnd--;
            }

            float aw = a * wy;
            float bw = b * wy;
            int rowBase = j * columns + left;
            int k = kStart;
            if (Vector128.IsHardwareAccelerated)
            {
                Vector128<float> vaw = Vector128.Create(aw);
                Vector128<float> vbw = Vector128.Create(bw);
                for (; k + 4 <= kEnd + 1; k += 4)
                {
                    int idx = rowBase + k;
                    Vector128<float> wv = Load(ref wxRef, k);
                    Store(Load(ref firstRef, idx) + vaw * wv, ref firstRef, idx);
                    Store(Load(ref secondRef, idx) + vbw * wv, ref secondRef, idx);
                }
            }
            for (; k <= kEnd; k++)
            {
                int idx = rowBase + k;
                float wv = Unsafe.Add(ref wxRef, k);
                Unsafe.Add(ref firstRef, idx) += aw * wv;
                Unsafe.Add(ref secondRef, idx) += bw * wv;
            }
        }
        return (left, right, top, bottom);
    }

    private static (int Left, int Right, int Top, int Bottom) AddGaussianInterleaved(
        float[] interleaved,
        int columns,
        int rows,
        double x,
        double y,
        double sigma,
        float a,
        float b)
    {
        sigma = Math.Max(0.5, sigma);
        double cx = x * columns - 0.5;
        double cy = y * rows - 0.5;
        int reach = (int)Math.Ceiling(sigma * 3.0);
        int left = Math.Max(0, (int)Math.Floor(cx) - reach);
        int right = Math.Min(columns - 1, (int)Math.Ceiling(cx) + reach);
        int top = Math.Max(0, (int)Math.Floor(cy) - reach);
        int bottom = Math.Min(rows - 1, (int)Math.Ceiling(cy) + reach);
        int span = right - left + 1;
        if (span <= 0 || top > bottom)
        {
            return (left, right, top, bottom);
        }

        double inverse = 1.0 / (2.0 * sigma * sigma);
        Span<float> wx = span <= 256 ? stackalloc float[span] : new float[span];
        for (int k = 0; k < span; k++)
        {
            double dx = (left + k) - cx;
            wx[k] = (float)Math.Exp(-(dx * dx) * inverse);
        }

        ref float dstRef = ref MemoryMarshal.GetArrayDataReference(interleaved);
        ref float wxRef = ref MemoryMarshal.GetReference(wx);

        for (int j = top; j <= bottom; j++)
        {
            double dy = j - cy;
            float wy = (float)Math.Exp(-(dy * dy) * inverse);
            if (wy < 0.001f)
            {
                continue;
            }

            float minWx = 0.001f / wy;
            int kStart = 0;
            while (kStart < span && Unsafe.Add(ref wxRef, kStart) < minWx) kStart++;
            if (kStart >= span) continue;
            int kEnd = span - 1;
            while (kEnd > kStart && Unsafe.Add(ref wxRef, kEnd) < minWx) kEnd--;

            float aw = a * wy;
            float bw = b * wy;
            int rowBase = (j * columns + left) * 2;
            int k = kStart;
            if (Vector128.IsHardwareAccelerated)
            {
                Vector128<float> vab = Vector128.Create(aw, bw, aw, bw);
                for (; k + 2 <= kEnd + 1; k += 2)
                {
                    int idx = rowBase + k * 2;
                    float w0 = Unsafe.Add(ref wxRef, k);
                    float w1 = Unsafe.Add(ref wxRef, k + 1);
                    Vector128<float> vw = Vector128.Create(w0, w0, w1, w1);
                    Store(Load(ref dstRef, idx) + vab * vw, ref dstRef, idx);
                }
            }
            for (; k <= kEnd; k++)
            {
                int idx = rowBase + k * 2;
                float wv = Unsafe.Add(ref wxRef, k);
                Unsafe.Add(ref dstRef, idx) += aw * wv;
                Unsafe.Add(ref dstRef, idx + 1) += bw * wv;
            }
        }
        return (left, right, top, bottom);
    }

    private void ConfineVorticity(float dt)
    {
        int w = Columns, h = Rows;
        ref float u = ref MemoryMarshal.GetArrayDataReference(_u);
        ref float v = ref MemoryMarshal.GetArrayDataReference(_v);
        ref float curl = ref MemoryMarshal.GetArrayDataReference(_curl);

        if (Vector128.IsHardwareAccelerated && w > 2)
        {
            Vector128<float> half = Vector128.Create(0.5f);
            for (int j = 0; j < h; j++)
            {
                int up = Math.Max(0, j - 1) * w;
                int down = Math.Min(h - 1, j + 1) * w;
                int row = j * w;
                Unsafe.Add(ref curl, row) = 0.5f * (Unsafe.Add(ref v, row + 1) - Unsafe.Add(ref v, row) - (Unsafe.Add(ref u, down) - Unsafe.Add(ref u, up)));
                int i = 1;
                for (; i + 4 <= w - 1; i += 4)
                {
                    Vector128<float> dv = Load(ref v, row + i + 1) - Load(ref v, row + i - 1);
                    Vector128<float> du = Load(ref u, down + i) - Load(ref u, up + i);
                    Store(half * (dv - du), ref curl, row + i);
                }
                for (; i < w; i++)
                {
                    int r = Math.Min(w - 1, i + 1);
                    Unsafe.Add(ref curl, row + i) = 0.5f * (Unsafe.Add(ref v, row + r) - Unsafe.Add(ref v, row + i - 1) - (Unsafe.Add(ref u, down + i) - Unsafe.Add(ref u, up + i)));
                }
            }

            Vector128<float> eps = Vector128.Create(1e-5f);
            Vector128<float> scale = Vector128.Create(CurlStrength * dt);
            for (int j = 1; j < h - 1; j++)
            {
                int row = j * w;
                int i = 1;
                for (; i + 4 <= w - 1; i += 4)
                {
                    int q = row + i;
                    Vector128<float> gx = half * (Vector128.Abs(Load(ref curl, q + 1)) - Vector128.Abs(Load(ref curl, q - 1)));
                    Vector128<float> gy = half * (Vector128.Abs(Load(ref curl, q + w)) - Vector128.Abs(Load(ref curl, q - w)));
                    Vector128<float> c = Load(ref curl, q) * scale / (Vector128.Sqrt(gx * gx + gy * gy) + eps);
                    Store(Load(ref u, q) + gy * c, ref u, q);
                    Store(Load(ref v, q) - gx * c, ref v, q);
                }
                for (; i < w - 1; i++)
                {
                    int q = row + i;
                    float gx = 0.5f * (MathF.Abs(Unsafe.Add(ref curl, q + 1)) - MathF.Abs(Unsafe.Add(ref curl, q - 1)));
                    float gy = 0.5f * (MathF.Abs(Unsafe.Add(ref curl, q + w)) - MathF.Abs(Unsafe.Add(ref curl, q - w)));
                    float c = Unsafe.Add(ref curl, q) * CurlStrength * dt / (MathF.Sqrt(gx * gx + gy * gy) + 1e-5f);
                    Unsafe.Add(ref u, q) += gy * c;
                    Unsafe.Add(ref v, q) -= gx * c;
                }
            }
            return;
        }

        for (int j = 0; j < h; j++)
        {
            int up = Math.Max(0, j - 1) * w;
            int down = Math.Min(h - 1, j + 1) * w;
            int row = j * w;
            for (int i = 0; i < w; i++)
            {
                int l = Math.Max(0, i - 1);
                int r = Math.Min(w - 1, i + 1);
                Unsafe.Add(ref curl, row + i) = 0.5f * (Unsafe.Add(ref v, row + r) - Unsafe.Add(ref v, row + l) - (Unsafe.Add(ref u, down + i) - Unsafe.Add(ref u, up + i)));
            }
        }
        for (int j = 1; j < h - 1; j++)
        {
            int row = j * w;
            for (int i = 1; i < w - 1; i++)
            {
                int q = row + i;
                float gx = 0.5f * (MathF.Abs(Unsafe.Add(ref curl, q + 1)) - MathF.Abs(Unsafe.Add(ref curl, q - 1)));
                float gy = 0.5f * (MathF.Abs(Unsafe.Add(ref curl, q + w)) - MathF.Abs(Unsafe.Add(ref curl, q - w)));
                float length = MathF.Sqrt(gx * gx + gy * gy) + 1e-5f;
                float c = Unsafe.Add(ref curl, q) * CurlStrength * dt / length;
                Unsafe.Add(ref u, q) += gy * c;
                Unsafe.Add(ref v, q) -= gx * c;
            }
        }
    }

    private void Project()
    {
        int w = Columns, h = Rows;
        ComputeDivergence();

        float[] pressure = _pressure;
        float[] next = _pressureNext;
        ref float pRef = ref MemoryMarshal.GetArrayDataReference(pressure);
        ref float nRef = ref MemoryMarshal.GetArrayDataReference(next);
        ref float dRef = ref MemoryMarshal.GetArrayDataReference(_divergence);

        int count = pressure.Length;
        int k = 0;
        if (Vector128.IsHardwareAccelerated)
        {
            Vector128<float> carry = Vector128.Create(PressureCarry);
            Vector128<float> floor = Vector128.Create(PressureFloor);
            for (; k + 4 <= count; k += 4)
            {
                Vector128<float> carried = Load(ref pRef, k) * carry;
                Store(Vector128.AndNot(carried, Vector128.LessThan(Vector128.Abs(carried), floor)), ref pRef, k);
            }
        }
        for (; k < count; k++)
        {
            float carried = Unsafe.Add(ref pRef, k) * PressureCarry;
            Unsafe.Add(ref pRef, k) = MathF.Abs(carried) < PressureFloor ? 0f : carried;
        }

        // Fuse pairs of Jacobi sweeps: once next[j] is written, pressure[j-1] is dead and next[j-2..j] + div[j-1]
        // are hot in L1, so iteration t+2 of row j-1 runs immediately — bit-for-bit identical with half the L2 traffic.
        if (h >= 2 && (PressureIterations & 1) == 0)
        {
            for (int pair = 0; pair < PressureIterations; pair += 2)
            {
                JacobiRow(ref pRef, ref nRef, ref dRef, 0, w, 0, w);
                for (int j = 1; j < h; j++)
                {
                    JacobiRow(ref pRef, ref nRef, ref dRef, j * w, w, -w, j < h - 1 ? w : 0);
                    int prev = j - 1;
                    JacobiRow(ref nRef, ref pRef, ref dRef, prev * w, w, prev > 0 ? -w : 0, w);
                }
                JacobiRow(ref nRef, ref pRef, ref dRef, (h - 1) * w, w, -w, 0);
            }
        }
        else
        {
            for (int iteration = 0; iteration < PressureIterations; iteration++)
            {
                for (int j = 0; j < h; j++)
                {
                    JacobiRow(ref pRef, ref nRef, ref dRef, j * w, w, j > 0 ? -w : 0, j < h - 1 ? w : 0);
                }
                (pressure, next) = (next, pressure);
                pRef = ref MemoryMarshal.GetArrayDataReference(pressure);
                nRef = ref MemoryMarshal.GetArrayDataReference(next);
            }
            _pressure = pressure;
            _pressureNext = next;
        }

        ref float uRef = ref MemoryMarshal.GetArrayDataReference(_u);
        ref float vRef = ref MemoryMarshal.GetArrayDataReference(_v);
        for (int j = 0; j < h; j++)
        {
            SubtractGradientRow(ref pRef, ref uRef, ref vRef, j * w, w, j > 0 ? -w : 0, j < h - 1 ? w : 0);
        }
    }

    private void ComputeDivergence()
    {
        int w = Columns, h = Rows;
        Vector128<float> half = Vector128.Create(0.5f);
        ref float u = ref MemoryMarshal.GetArrayDataReference(_u);
        ref float v = ref MemoryMarshal.GetArrayDataReference(_v);
        ref float divergence = ref MemoryMarshal.GetArrayDataReference(_divergence);
        for (int j = 0; j < h; j++)
        {
            int row = j * w;
            bool inner = j > 0 && j < h - 1;
            int i = 0;
            if (inner && w > 1)
            {
                Unsafe.Add(ref divergence, row) = DivergenceAt(ref u, ref v, row, 0, j, w, h);
                i = 1;
                if (Vector128.IsHardwareAccelerated)
                {
                    for (; i + 4 <= w - 1; i += 4)
                    {
                        int center = row + i;
                        Vector128<float> du = Load(ref u, center + 1) - Load(ref u, center - 1);
                        Vector128<float> dv = Load(ref v, center + w) - Load(ref v, center - w);
                        Store(half * (du + dv), ref divergence, center);
                    }
                }
            }
            for (; i < w; i++)
            {
                Unsafe.Add(ref divergence, row + i) = DivergenceAt(ref u, ref v, row, i, j, w, h);
            }
        }
    }

    private static float DivergenceAt(ref float u, ref float v, int row, int i, int j, int w, int h)
    {
        int center = row + i;
        float here = Unsafe.Add(ref u, center);
        float hereV = Unsafe.Add(ref v, center);
        // Walls: the velocity just outside mirrors the velocity at the edge, so nothing flows through.
        float left = i > 0 ? Unsafe.Add(ref u, center - 1) : -here;
        float right = i < w - 1 ? Unsafe.Add(ref u, center + 1) : -here;
        float top = j > 0 ? Unsafe.Add(ref v, center - w) : -hereV;
        float bottom = j < h - 1 ? Unsafe.Add(ref v, center + w) : -hereV;
        return 0.5f * (right - left + bottom - top);
    }

    /// <summary>One Jacobi sweep of a row; the walls repeat the pressure at the edge (up and down are 0 on the outer rows).</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static void JacobiRow(ref float pressure, ref float next, ref float divergence, int row, int w, int up, int down)
    {
        Unsafe.Add(ref next, row) = JacobiAt(ref pressure, ref divergence, row, 0, w, up, down);
        int i = 1;
        if (Vector128.IsHardwareAccelerated)
        {
            Vector128<float> quarter = Vector128.Create(0.25f);
            for (; i + 8 <= w - 1; i += 8)
            {
                int c0 = row + i;
                int c1 = c0 + 4;
                Vector128<float> s0 =
                    Load(ref pressure, c0 - 1) + Load(ref pressure, c0 + 1) +
                    Load(ref pressure, c0 + up) + Load(ref pressure, c0 + down) -
                    Load(ref divergence, c0);
                Vector128<float> s1 =
                    Load(ref pressure, c1 - 1) + Load(ref pressure, c1 + 1) +
                    Load(ref pressure, c1 + up) + Load(ref pressure, c1 + down) -
                    Load(ref divergence, c1);
                Store(quarter * s0, ref next, c0);
                Store(quarter * s1, ref next, c1);
            }
            for (; i + 4 <= w - 1; i += 4)
            {
                int center = row + i;
                Vector128<float> sum =
                    Load(ref pressure, center - 1) + Load(ref pressure, center + 1) +
                    Load(ref pressure, center + up) + Load(ref pressure, center + down) -
                    Load(ref divergence, center);
                Store(quarter * sum, ref next, center);
            }
        }
        for (; i < w; i++)
        {
            Unsafe.Add(ref next, row + i) = JacobiAt(ref pressure, ref divergence, row, i, w, up, down);
        }
    }

    private static float JacobiAt(ref float pressure, ref float divergence, int row, int i, int w, int up, int down)
    {
        int center = row + i;
        float here = Unsafe.Add(ref pressure, center);
        float left = i > 0 ? Unsafe.Add(ref pressure, center - 1) : here;
        float right = i < w - 1 ? Unsafe.Add(ref pressure, center + 1) : here;
        return 0.25f * (left + right + Unsafe.Add(ref pressure, center + up) + Unsafe.Add(ref pressure, center + down) - Unsafe.Add(ref divergence, center));
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static void SubtractGradientRow(ref float pressure, ref float u, ref float v, int row, int w, int up, int down)
    {
        SubtractGradientAt(ref pressure, ref u, ref v, row, 0, w, up, down);
        int i = 1;
        if (Vector128.IsHardwareAccelerated)
        {
            Vector128<float> half = Vector128.Create(0.5f);
            for (; i + 4 <= w - 1; i += 4)
            {
                int center = row + i;
                Store(Load(ref u, center) - half * (Load(ref pressure, center + 1) - Load(ref pressure, center - 1)), ref u, center);
                Store(Load(ref v, center) - half * (Load(ref pressure, center + down) - Load(ref pressure, center + up)), ref v, center);
            }
        }
        for (; i < w; i++)
        {
            SubtractGradientAt(ref pressure, ref u, ref v, row, i, w, up, down);
        }
    }

    private static void SubtractGradientAt(ref float pressure, ref float u, ref float v, int row, int i, int w, int up, int down)
    {
        int center = row + i;
        float here = Unsafe.Add(ref pressure, center);
        float left = i > 0 ? Unsafe.Add(ref pressure, center - 1) : here;
        float right = i < w - 1 ? Unsafe.Add(ref pressure, center + 1) : here;
        Unsafe.Add(ref u, center) -= 0.5f * (right - left);
        Unsafe.Add(ref v, center) -= 0.5f * (Unsafe.Add(ref pressure, center + down) - Unsafe.Add(ref pressure, center + up));
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static Vector128<float> Load(ref float start, int index) => Vector128.LoadUnsafe(ref Unsafe.Add(ref start, index));

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static void Store(Vector128<float> value, ref float start, int index) => value.StoreUnsafe(ref Unsafe.Add(ref start, index));

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static long LoadPair(ref float start, int index)
        => Unsafe.ReadUnaligned<long>(ref Unsafe.As<float, byte>(ref Unsafe.Add(ref start, index)));

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static void Unzip4(Vector128<float> p, Vector128<float> q, out Vector128<float> even, out Vector128<float> odd)
    {
#if NET11_0_OR_GREATER
        even = Vector128.UnzipEven(p, q);
        odd = Vector128.UnzipOdd(p, q);
#else
        if (AdvSimd.Arm64.IsSupported)
        {
            even = AdvSimd.Arm64.UnzipEven(p, q);
            odd = AdvSimd.Arm64.UnzipOdd(p, q);
        }
        else if (Sse.IsSupported)
        {
            even = Sse.Shuffle(p, q, 0x88);
            odd = Sse.Shuffle(p, q, 0xDD);
        }
        else
        {
            even = Vector128.Create(p.GetElement(0), p.GetElement(2), q.GetElement(0), q.GetElement(2));
            odd = Vector128.Create(p.GetElement(1), p.GetElement(3), q.GetElement(1), q.GetElement(3));
        }
#endif
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static void Zip4(Vector128<float> a, Vector128<float> b, out Vector128<float> low, out Vector128<float> high)
    {
        if (AdvSimd.Arm64.IsSupported)
        {
            low = AdvSimd.Arm64.ZipLow(a, b);
            high = AdvSimd.Arm64.ZipHigh(a, b);
        }
        else if (Sse.IsSupported)
        {
            low = Sse.UnpackLow(a, b);
            high = Sse.UnpackHigh(a, b);
        }
        else
        {
            low = Vector128.Create(a.GetElement(0), b.GetElement(0), a.GetElement(1), b.GetElement(1));
            high = Vector128.Create(a.GetElement(2), b.GetElement(2), a.GetElement(3), b.GetElement(3));
        }
    }

    /// <summary>Loads pairs [i, i+1] at four arbitrary indices and unzips into left/right column vectors (little-endian).</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static void LoadQuad(ref float field, int b0, int b1, int b2, int b3, out Vector128<float> left, out Vector128<float> right)
    {
        Vector128<float> p = Vector128.Create(LoadPair(ref field, b0), LoadPair(ref field, b1)).AsSingle();
        Vector128<float> q = Vector128.Create(LoadPair(ref field, b2), LoadPair(ref field, b3)).AsSingle();
        Unzip4(p, q, out left, out right);
    }

    private void AdvectVelocity(float dt)
    {
        int w = Columns, h = Rows;
        float keep = 1f / (1f + VelocityDissipation * dt);
        if (Vector128.IsHardwareAccelerated && BitConverter.IsLittleEndian)
        {
            ref float u = ref MemoryMarshal.GetArrayDataReference(_u);
            ref float v = ref MemoryMarshal.GetArrayDataReference(_v);
            ref float uNext = ref MemoryMarshal.GetArrayDataReference(_uNext);
            ref float vNext = ref MemoryMarshal.GetArrayDataReference(_vNext);
            Vector128<float> vdt = Vector128.Create(dt);
            Vector128<float> maxX = Vector128.Create(w - 1.001f);
            Vector128<float> maxY = Vector128.Create(h - 1.001f);
            Vector128<float> zero = Vector128<float>.Zero;
            Vector128<float> one = Vector128.Create(1f);
            Vector128<float> vKeep = Vector128.Create(keep);
            Vector128<float> floor = Vector128.Create(VelocityFloor);
            Vector128<int> vw = Vector128.Create(w);
            Vector128<float> ramp = Vector128.Create(0f, 1f, 2f, 3f);

            for (int j = 0; j < h; j++)
            {
                int row = j * w;
                Vector128<float> vj = Vector128.Create((float)j);
                int i = 0;
                for (; i + 4 <= w; i += 4)
                {
                    int q = row + i;
                    Vector128<float> x = Vector128.Min(Vector128.Max(Vector128.Create((float)i) + ramp - vdt * Load(ref u, q), zero), maxX);
                    Vector128<float> y = Vector128.Min(Vector128.Max(vj - vdt * Load(ref v, q), zero), maxY);
                    Vector128<int> xi = Vector128.ConvertToInt32(x);
                    Vector128<int> yi = Vector128.ConvertToInt32(y);
                    Vector128<float> fx = x - Vector128.ConvertToSingle(xi);
                    Vector128<float> fy = y - Vector128.ConvertToSingle(yi);
                    Vector128<int> b = yi * vw + xi;
                    int b0 = b.GetElement(0), b1 = b.GetElement(1), b2 = b.GetElement(2), b3 = b.GetElement(3);

                    Vector128<float> gx = one - fx;
                    Vector128<float> gy = one - fy;
                    Vector128<float> w00 = gx * gy;
                    Vector128<float> w10 = fx * gy;
                    Vector128<float> w01 = gx * fy;
                    Vector128<float> w11 = fx * fy;

                    LoadQuad(ref u, b0, b1, b2, b3, out Vector128<float> a0, out Vector128<float> a1);
                    LoadQuad(ref u, b0 + w, b1 + w, b2 + w, b3 + w, out Vector128<float> a2, out Vector128<float> a3);
                    Vector128<float> ru = (a0 * w00 + a1 * w10 + a2 * w01 + a3 * w11) * vKeep;

                    LoadQuad(ref v, b0, b1, b2, b3, out a0, out a1);
                    LoadQuad(ref v, b0 + w, b1 + w, b2 + w, b3 + w, out a2, out a3);
                    Vector128<float> rv = (a0 * w00 + a1 * w10 + a2 * w01 + a3 * w11) * vKeep;

                    Store(Vector128.AndNot(ru, Vector128.LessThan(Vector128.Abs(ru), floor)), ref uNext, q);
                    Store(Vector128.AndNot(rv, Vector128.LessThan(Vector128.Abs(rv), floor)), ref vNext, q);
                }
                for (; i < w; i++)
                {
                    int center = row + i;
                    Sample2(_u, _v, w, h, i - dt * _u[center], j - dt * _v[center], out float su, out float sv);
                    su *= keep;
                    sv *= keep;
                    _uNext[center] = MathF.Abs(su) < VelocityFloor ? 0f : su;
                    _vNext[center] = MathF.Abs(sv) < VelocityFloor ? 0f : sv;
                }
            }
        }
        else
        {
            for (int j = 0; j < h; j++)
            {
                int row = j * w;
                for (int i = 0; i < w; i++)
                {
                    int center = row + i;
                    Sample2(_u, _v, w, h, i - dt * _u[center], j - dt * _v[center], out float u, out float v);
                    u *= keep;
                    v *= keep;
                    _uNext[center] = MathF.Abs(u) < VelocityFloor ? 0f : u;
                    _vNext[center] = MathF.Abs(v) < VelocityFloor ? 0f : v;
                }
            }
        }
        (_u, _uNext) = (_uNext, _u);
        (_v, _vNext) = (_vNext, _v);
    }

    private void AdvectInk(float dt)
    {
        int w = InkColumns, h = InkRows;
        int w2 = w * 2;
        float toVelocityX = (float)Columns / w;
        float toVelocityY = (float)Rows / h;
        float keep = 1f / (1f + InkDissipation * dt);
        float fade = MathF.Min(1f, TintFade * dt);
        // The velocity is in velocity cells per second; one velocity cell spans 1 / toVelocity ink cells.
        float scaleX = dt / toVelocityX;
        float scaleY = dt / toVelocityY;
        int reach = InkReach(scaleX, scaleY);
        float maxX = w - 1.001f;
        float maxY = h - 1.001f;
        bool useSimd = Vector128.IsHardwareAccelerated && BitConverter.IsLittleEndian;

        Vector128<float> vScaleX = Vector128.Create(scaleX);
        Vector128<float> vScaleY = Vector128.Create(scaleY);
        Vector128<float> vMaxX = Vector128.Create(maxX);
        Vector128<float> vMaxY = Vector128.Create(maxY);
        Vector128<float> vKeep = Vector128.Create(keep);
        Vector128<float> vFade = Vector128.Create(fade);
        Vector128<float> vFloor = Vector128.Create(InkFloor);
        Vector128<float> vZero = Vector128<float>.Zero;
        Vector128<float> vOne = Vector128.Create(1f);
        Vector128<float> vRamp = Vector128.Create(0f, 1f, 2f, 3f);
        Vector128<int> vw = Vector128.Create(w);

        ref float ink = ref MemoryMarshal.GetArrayDataReference(_ink);
        ref float inkRowU = ref MemoryMarshal.GetArrayDataReference(_inkRowU);
        ref float inkRowV = ref MemoryMarshal.GetArrayDataReference(_inkRowV);
        ref float densityAll = ref MemoryMarshal.GetArrayDataReference(_density);
        for (int j = 0; j < h; j++)
        {
            int row = j * w;
            int row2 = row * 2;
            Span<float> inkRow = _inkNext.AsSpan(row2, w2);
            Span<float> densityRow = _density.AsSpan(row, w);

            // A cell can only receive ink from within the reach of where it is, so only those cells are computed.
            int from = w;
            int to = -1;
            int sourceEnd = Math.Min(h - 1, j + reach);
            for (int source = Math.Max(0, j - reach); source <= sourceEnd; source++)
            {
                from = Math.Min(from, _inkFirst[source]);
                to = Math.Max(to, _inkLast[source]);
            }
            if (from > to)
            {
                inkRow.Clear();
                densityRow.Clear();
                _nextFirst[j] = w;
                _nextLast[j] = -1;
                continue;
            }
            from = Math.Max(0, from - reach);
            to = Math.Min(w - 1, to + reach);
            inkRow[..(from * 2)].Clear();
            inkRow[((to + 1) * 2)..].Clear();
            densityRow[..from].Clear();
            densityRow[(to + 1)..].Clear();

            LoadVelocityRow((j + 0.5f) * toVelocityY - 0.5f);
            ref float inkNext = ref MemoryMarshal.GetReference(inkRow);
            ref float densityNext = ref Unsafe.Add(ref densityAll, row);
            int first = w;
            int last = -1;
            int i = from;

            if (useSimd)
            {
                Vector128<float> vj = Vector128.Create((float)j);
                for (; i + 4 <= to + 1; i += 4)
                {
                    Vector128<float> u = Load(ref inkRowU, i);
                    Vector128<float> v = Load(ref inkRowV, i);

                    Vector128<float> x = Vector128.Min(Vector128.Max(Vector128.Create((float)i) + vRamp - vScaleX * u, vZero), vMaxX);
                    Vector128<float> y = Vector128.Min(Vector128.Max(vj - vScaleY * v, vZero), vMaxY);
                    Vector128<int> xi = Vector128.ConvertToInt32(x);
                    Vector128<int> yi = Vector128.ConvertToInt32(y);
                    Vector128<float> fx = x - Vector128.ConvertToSingle(xi);
                    Vector128<float> fy = y - Vector128.ConvertToSingle(yi);
                    Vector128<int> b = yi * vw + xi;

                    Vector128<float> gx = vOne - fx;
                    Vector128<float> gy = vOne - fy;

                    // Each cell [b, b+1] stores [n0, a0, n1, a1] contiguously: 8 128-bit loads for all 4 pixels x 2 shares.
                    int idx0 = b.GetElement(0) * 2;
                    int idx1 = b.GetElement(1) * 2;
                    int idx2 = b.GetElement(2) * 2;
                    int idx3 = b.GetElement(3) * 2;

                    Vector128<float> r0 = Load(ref ink, idx0) * Vector128.Create(gy.GetElement(0)) + Load(ref ink, idx0 + w2) * Vector128.Create(fy.GetElement(0));
                    Vector128<float> r1 = Load(ref ink, idx1) * Vector128.Create(gy.GetElement(1)) + Load(ref ink, idx1 + w2) * Vector128.Create(fy.GetElement(1));
                    Vector128<float> r2 = Load(ref ink, idx2) * Vector128.Create(gy.GetElement(2)) + Load(ref ink, idx2 + w2) * Vector128.Create(fy.GetElement(2));
                    Vector128<float> r3 = Load(ref ink, idx3) * Vector128.Create(gy.GetElement(3)) + Load(ref ink, idx3 + w2) * Vector128.Create(fy.GetElement(3));

                    float gx0 = gx.GetElement(0), gx1 = gx.GetElement(1), gx2 = gx.GetElement(2), gx3 = gx.GetElement(3);
                    float fx0 = fx.GetElement(0), fx1 = fx.GetElement(1), fx2 = fx.GetElement(2), fx3 = fx.GetElement(3);

                    Vector128<float> l01 = Vector128.Create(r0.GetLower(), r1.GetLower());
                    Vector128<float> h01 = Vector128.Create(r0.GetUpper(), r1.GetUpper());
                    Vector128<float> res01 = (l01 * Vector128.Create(gx0, gx0, gx1, gx1) + h01 * Vector128.Create(fx0, fx0, fx1, fx1)) * vKeep;

                    Vector128<float> l23 = Vector128.Create(r2.GetLower(), r3.GetLower());
                    Vector128<float> h23 = Vector128.Create(r2.GetUpper(), r3.GetUpper());
                    Vector128<float> res23 = (l23 * Vector128.Create(gx2, gx2, gx3, gx3) + h23 * Vector128.Create(fx2, fx2, fx3, fx3)) * vKeep;

                    Unzip4(res01, res23, out Vector128<float> nv, out Vector128<float> av);
                    Vector128<float> moved = av * vFade;
                    nv += moved;
                    av -= moved;
                    nv = Vector128.AndNot(nv, Vector128.LessThan(nv, vFloor));
                    av = Vector128.AndNot(av, Vector128.LessThan(av, vFloor));

                    Vector128<float> dens = nv + av;
                    Store(dens, ref densityNext, i);
                    Zip4(nv, av, out Vector128<float> out01, out Vector128<float> out23);
                    Store(out01, ref inkNext, i * 2);
                    Store(out23, ref inkNext, i * 2 + 4);

                    uint mask = Vector128.ExtractMostSignificantBits(Vector128.GreaterThan(dens, vZero));
                    if (mask != 0)
                    {
                        if (first == w)
                        {
                            first = i + BitOperations.TrailingZeroCount(mask);
                        }
                        last = i + 31 - BitOperations.LeadingZeroCount(mask);
                    }
                }
            }

            for (; i <= to; i++)
            {
                float u = Unsafe.Add(ref inkRowU, i);
                float v = Unsafe.Add(ref inkRowV, i);

                float x = i - scaleX * u;
                float y = j - scaleY * v;
                x = x < 0f ? 0f : x > maxX ? maxX : x;
                y = y < 0f ? 0f : y > maxY ? maxY : y;
                int x0 = (int)x;
                int y0 = (int)y;
                float fx = x - x0;
                float fy = y - y0;
                int i00 = (y0 * w + x0) * 2;
                int i01 = i00 + w2;
                float top = 1f - fy;
                float w00 = (1f - fx) * top;
                float w10 = fx * top;
                float w01 = (1f - fx) * fy;
                float w11 = fx * fy;
                float n = (Unsafe.Add(ref ink, i00) * w00 + Unsafe.Add(ref ink, i00 + 2) * w10 +
                           Unsafe.Add(ref ink, i01) * w01 + Unsafe.Add(ref ink, i01 + 2) * w11) * keep;
                float a = (Unsafe.Add(ref ink, i00 + 1) * w00 + Unsafe.Add(ref ink, i00 + 3) * w10 +
                           Unsafe.Add(ref ink, i01 + 1) * w01 + Unsafe.Add(ref ink, i01 + 3) * w11) * keep;
                float moved = a * fade;
                n += moved;
                a -= moved;
                if (n < InkFloor) n = 0f;
                if (a < InkFloor) a = 0f;
                Unsafe.Add(ref inkNext, i * 2) = n;
                Unsafe.Add(ref inkNext, i * 2 + 1) = a;
                float d = n + a;
                Unsafe.Add(ref densityNext, i) = d;
                if (d > 0f)
                {
                    first = Math.Min(first, i);
                    last = i;
                }
            }
            _nextFirst[j] = first;
            _nextLast[j] = last;
        }
        (_ink, _inkNext) = (_inkNext, _ink);
        (_inkFirst, _nextFirst) = (_nextFirst, _inkFirst);
        (_inkLast, _nextLast) = (_nextLast, _inkLast);
        _densityValid = true;
    }

    /// <summary>The most ink cells any ink can travel this step, plus the sampling footprint.</summary>
    private int InkReach(float scaleX, float scaleY)
    {
        int count = _u.Length;
        float maxU = 0f, maxV = 0f;
        int k = 0;
        if (Vector128.IsHardwareAccelerated)
        {
            ref float u = ref MemoryMarshal.GetArrayDataReference(_u);
            ref float v = ref MemoryMarshal.GetArrayDataReference(_v);
            Vector128<float> vu = Vector128<float>.Zero;
            Vector128<float> vv = Vector128<float>.Zero;
            for (; k + 4 <= count; k += 4)
            {
                vu = Vector128.Max(vu, Vector128.Abs(Load(ref u, k)));
                vv = Vector128.Max(vv, Vector128.Abs(Load(ref v, k)));
            }
            maxU = MathF.Max(MathF.Max(vu.GetElement(0), vu.GetElement(1)), MathF.Max(vu.GetElement(2), vu.GetElement(3)));
            maxV = MathF.Max(MathF.Max(vv.GetElement(0), vv.GetElement(1)), MathF.Max(vv.GetElement(2), vv.GetElement(3)));
        }
        for (; k < count; k++)
        {
            maxU = MathF.Max(maxU, MathF.Abs(_u[k]));
            maxV = MathF.Max(maxV, MathF.Abs(_v[k]));
        }
        return (int)MathF.Ceiling(MathF.Max(maxU * scaleX, maxV * scaleY)) + 2;
    }

    /// <summary>Interpolates the velocity field to one ink row at <paramref name="y"/> (velocity cells).</summary>
    private void LoadVelocityRow(float y)
    {
        int w = Columns, h = Rows;
        y = Math.Clamp(y, 0f, h - 1.001f);
        int row = (int)y * w;
        float blend = y - (int)y;
        LerpRow(_u, _rowU, row, w, blend);
        LerpRow(_v, _rowV, row, w, blend);
        UpsampleRowToInk(_rowU, _inkRowU, w, InkColumns);
        UpsampleRowToInk(_rowV, _inkRowV, w, InkColumns);
    }

    private void UpsampleRowToInk(float[] src, float[] dst, int velW, int inkW)
    {
        ref float s = ref MemoryMarshal.GetArrayDataReference(src);
        ref float d = ref MemoryMarshal.GetArrayDataReference(dst);
        if (inkW == velW * 2 && velW >= 2)
        {
            d = s;
            int c = 0;
            if (Vector128.IsHardwareAccelerated)
            {
                Vector128<float> q75 = Vector128.Create(0.75f);
                Vector128<float> q25 = Vector128.Create(0.25f);
                for (; c + 4 <= velW - 1; c += 4)
                {
                    Vector128<float> a = Load(ref s, c);
                    Vector128<float> b = Load(ref s, c + 1);
                    Vector128<float> odd = a * q75 + b * q25;
                    Vector128<float> even = a * q25 + b * q75;
                    Zip4(odd, even, out Vector128<float> lo, out Vector128<float> hi);
                    Store(lo, ref d, c * 2 + 1);
                    Store(hi, ref d, c * 2 + 5);
                }
            }
            for (; c < velW - 1; c++)
            {
                float a = Unsafe.Add(ref s, c);
                float b = Unsafe.Add(ref s, c + 1);
                Unsafe.Add(ref d, c * 2 + 1) = a * 0.75f + b * 0.25f;
                Unsafe.Add(ref d, c * 2 + 2) = a * 0.25f + b * 0.75f;
            }
            Unsafe.Add(ref d, inkW - 1) = Unsafe.Add(ref s, velW - 1);
            return;
        }

        ref int cellRef = ref MemoryMarshal.GetArrayDataReference(_columnCell);
        ref float weightRef = ref MemoryMarshal.GetArrayDataReference(_columnWeight);
        for (int i = 0; i < inkW; i++)
        {
            int cell = Unsafe.Add(ref cellRef, i);
            float wgt = Unsafe.Add(ref weightRef, i);
            float a = Unsafe.Add(ref s, cell);
            Unsafe.Add(ref d, i) = a + (Unsafe.Add(ref s, cell + 1) - a) * wgt;
        }
    }

    private static void LerpRow(float[] field, float[] output, int row, int w, float blend)
    {
        ref float above = ref Unsafe.Add(ref MemoryMarshal.GetArrayDataReference(field), row);
        ref float below = ref Unsafe.Add(ref above, w);
        ref float target = ref MemoryMarshal.GetArrayDataReference(output);
        int i = 0;
        if (Vector128.IsHardwareAccelerated)
        {
            Vector128<float> amount = Vector128.Create(blend);
            for (; i + 4 <= w; i += 4)
            {
                Vector128<float> start = Load(ref above, i);
                Store(start + (Load(ref below, i) - start) * amount, ref target, i);
            }
        }
        for (; i < w; i++)
        {
            float start = Unsafe.Add(ref above, i);
            Unsafe.Add(ref target, i) = start + (Unsafe.Add(ref below, i) - start) * blend;
        }
    }

    /// <summary>
    /// Bilinear samples of two fields of the same size at cell coordinates (x, y), clamped to the edges;
    /// the two share the index and weight arithmetic.
    /// </summary>
    private static void Sample2(float[] first, float[] second, int w, int h, float x, float y, out float a, out float b)
    {
        x = Math.Clamp(x, 0f, w - 1.001f);
        y = Math.Clamp(y, 0f, h - 1.001f);
        int x0 = (int)x;
        int y0 = (int)y;
        float fx = x - x0;
        float fy = y - y0;
        int i00 = y0 * w + x0;
        int i10 = i00 + (x0 < w - 1 ? 1 : 0);
        int i01 = i00 + (y0 < h - 1 ? w : 0);
        int i11 = i01 + (i10 - i00);
        float w00 = (1f - fx) * (1f - fy);
        float w10 = fx * (1f - fy);
        float w01 = (1f - fx) * fy;
        float w11 = fx * fy;
        a = first[i00] * w00 + first[i10] * w10 + first[i01] * w01 + first[i11] * w11;
        b = second[i00] * w00 + second[i10] * w10 + second[i01] * w01 + second[i11] * w11;
    }

    /// <summary>
    /// Writes the ink as premultiplied BGRA8888 pixels (<see cref="InkColumns"/> x <see cref="InkRows"/>, row by row):
    /// neutral ink in <paramref name="ink"/>, accent ink in <paramref name="accent"/>, each covering more the denser
    /// it is up to <paramref name="strength"/>, with soft upper-left slope lighting so wisps look rounded.
    /// </summary>
    public void Compose(int[] pixels, Color ink, Color accent, double strength)
    {
        int w = InkColumns, h = InkRows;
        if (pixels.Length < w * h)
        {
            return;
        }
        var look = new ComposeLook(ink, accent, (float)Math.Clamp(strength, 0.0, 1.0));
        ComputeDensity();
        for (int j = 0; j < h; j++)
        {
            int row = j * w;
            int from = _inkFirst[j];
            int to = _inkLast[j];
            Span<int> line = pixels.AsSpan(row, w);
            if (from > to)
            {
                line.Clear();
                continue;
            }
            line[..from].Clear();
            line[(to + 1)..].Clear();
            ComposeRow(line, look, row, j, from, to);
        }
    }

    /// <summary>
    /// Composes premultiplied BGRA8888 ink directly into <paramref name="bitmap"/> rows on little-endian hosts,
    /// avoiding an intermediate full-frame pixel array and copy.
    /// </summary>
    public void Compose(Bitmap bitmap, Color ink, Color accent, double strength)
    {
        int w = InkColumns, h = InkRows;
        if (bitmap.Width != w || bitmap.Height != h)
        {
            return;
        }
        var look = new ComposeLook(ink, accent, (float)Math.Clamp(strength, 0.0, 1.0));
        ComputeDensity();
        for (int j = 0; j < h; j++)
        {
            int row = j * w;
            int from = _inkFirst[j];
            int to = _inkLast[j];
            Span<int> line = MemoryMarshal.Cast<byte, int>(bitmap.GetRow(j));
            if (from > to)
            {
                line.Clear();
                continue;
            }
            line[..from].Clear();
            line[(to + 1)..].Clear();
            ComposeRow(line, look, row, j, from, to);
        }
    }

    private void ComputeDensity()
    {
        if (_densityValid)
        {
            return;
        }
        int count = _density.Length;
        ref float ink = ref MemoryMarshal.GetArrayDataReference(_ink);
        ref float density = ref MemoryMarshal.GetArrayDataReference(_density);
        int k = 0;
        if (Vector128.IsHardwareAccelerated)
        {
            for (; k + 4 <= count; k += 4)
            {
                int idx = k * 2;
                Unzip4(Load(ref ink, idx), Load(ref ink, idx + 4), out Vector128<float> n, out Vector128<float> a);
                Store(n + a, ref density, k);
            }
        }
        for (; k < count; k++)
        {
            Unsafe.Add(ref density, k) = Unsafe.Add(ref ink, k * 2) + Unsafe.Add(ref ink, k * 2 + 1);
        }
        _densityValid = true;
    }

    /// <summary>Composes the cells <paramref name="from"/> to <paramref name="to"/> of one ink row into <paramref name="line"/>.</summary>
    private void ComposeRow(Span<int> line, in ComposeLook look, int row, int j, int from, int to)
    {
        int w = InkColumns;
        int up = j > 0 ? -w : 0;
        int down = j < InkRows - 1 ? w : 0;
        int i = from;
        if (i == 0)
        {
            line[0] = ComposeCell(look, row, 0, up, down);
            i = 1;
        }
        if (Vector128.IsHardwareAccelerated)
        {
            ref float density = ref MemoryMarshal.GetArrayDataReference(_density);
            ref float ink = ref MemoryMarshal.GetArrayDataReference(_ink);
            ref float dither = ref MemoryMarshal.GetArrayDataReference(_dither);
            ref int output = ref MemoryMarshal.GetReference(line);
            int last = Math.Min(to, w - 2);
            Vector128<float> empty = Vector128.Create(EmptyDensity);
            Vector128<int> zeroInt = Vector128<int>.Zero;
            for (; i + 3 <= last; i += 4)
            {
                int center = row + i;
                Vector128<float> here = Load(ref density, center);
                Vector128<float> skip = Vector128.LessThan(here, empty);
                if (Vector128.EqualsAll(skip.AsInt32(), Vector128<int>.AllBitsSet))
                {
                    zeroInt.StoreUnsafe(ref Unsafe.Add(ref output, i));
                    continue;
                }

                int inkIdx = center * 2;
                Unzip4(Load(ref ink, inkIdx), Load(ref ink, inkIdx + 4), out Vector128<float> neutralV, out Vector128<float> accentV);
                Vector128<float> neutralCover = Cover4(neutralV) * look.Cap;
                Vector128<float> accentCover = Vector128.Min(look.One, Cover4(accentV) * look.AccentCap);
                Vector128<float> alpha = neutralCover + accentCover * (look.One - neutralCover);
                Vector128<float> share = accentCover / Vector128.Max(neutralCover + accentCover, look.MinCover);

                Vector128<float> slopeX = Load(ref density, center + 1) - Load(ref density, center - 1);
                Vector128<float> slopeY = Load(ref density, center + down) - Load(ref density, center + up);
                Vector128<float> light = (look.LightX * slopeX + look.LightY * slopeY) * look.LightGain + look.LightBase;
                light = Vector128.Min(look.One, Vector128.Max(Vector128<float>.Zero, light));
                Vector128<float> shade = look.ShadeBase + look.ShadeGain * light;

                alpha = Vector128.Min(look.One, Vector128.Max(Vector128<float>.Zero, alpha + Load(ref dither, center)));
                Vector128<int> a8 = Vector128.ConvertToInt32(alpha * look.Scale + look.Half);
                Vector128<float> colorScale = shade * alpha;
                Vector128<int> r8 = Vector128.Max(zeroInt, Vector128.Min(a8, Vector128.ConvertToInt32((look.InkR + look.DeltaR * share) * colorScale + look.Half)));
                Vector128<int> g8 = Vector128.Max(zeroInt, Vector128.Min(a8, Vector128.ConvertToInt32((look.InkG + look.DeltaG * share) * colorScale + look.Half)));
                Vector128<int> b8 = Vector128.Max(zeroInt, Vector128.Min(a8, Vector128.ConvertToInt32((look.InkB + look.DeltaB * share) * colorScale + look.Half)));
                Vector128<int> packed = Vector128.ShiftLeft(a8, 24) | Vector128.ShiftLeft(r8, 16) | Vector128.ShiftLeft(g8, 8) | b8;
                Vector128.AndNot(packed, skip.AsInt32()).StoreUnsafe(ref Unsafe.Add(ref output, i));
            }
        }
        for (; i <= to; i++)
        {
            line[i] = ComposeCell(look, row, i, up, down);
        }
    }

    /// <summary>Vectorized 1 - exp(-1.4 * d) for 4 densities (clamped to [0, 8], max error &lt; 2e-6).</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static Vector128<float> Cover4(Vector128<float> density)
    {
        Vector128<float> d = Vector128.Min(Vector128.Max(density, Vector128<float>.Zero), Vector128.Create(8f));
        // exp(-1.4 * d) = 2^(-1.4 / ln(2) * d) = 2^k * 2^f with f in [-0.5, 0.5).
        Vector128<float> t = d * Vector128.Create(-2.01977308f);
        Vector128<float> kf = Vector128.Floor(t + Vector128.Create(0.5f));
        Vector128<int> ki = Vector128.ConvertToInt32(kf);
        Vector128<float> f = t - kf;

        // Degree-4 minimax polynomial for 2^f on [-0.5, 0.5] (error < 1.5e-6, exact 1 at f = 0).
        Vector128<float> p = Vector128.Create(0.009618129f);
        p = p * f + Vector128.Create(0.055504109f);
        p = p * f + Vector128.Create(0.240226507f);
        p = p * f + Vector128.Create(0.693147181f);
        p = p * f + Vector128.Create(1f);

        Vector128<float> pow2k = Vector128.ShiftLeft(ki + Vector128.Create(127), 23).AsSingle();
        return Vector128.Create(1f) - pow2k * p;
    }

    private int ComposeCell(in ComposeLook look, int row, int i, int up, int down)
    {
        int center = row + i;
        float here = _density[center];
        if (here < EmptyDensity)
        {
            return 0;
        }
        float neutralCover = Cover(_ink[center * 2]) * look.CapValue;
        // Accent ink reads a little stronger than neutral ink, so fresh strokes carry colour before they settle.
        float accentCover = MathF.Min(1f, Cover(_ink[center * 2 + 1]) * look.CapValue * AccentBoost);
        float alpha = neutralCover + accentCover * (1f - neutralCover);
        float share = accentCover / MathF.Max(neutralCover + accentCover, 1e-4f);

        // Light from the upper left on the ink's slope: dense ridges catch it, their far sides fall into shade.
        float left = i > 0 ? _density[center - 1] : here;
        float right = i < InkColumns - 1 ? _density[center + 1] : here;
        float slopeX = right - left;
        float slopeY = _density[center + down] - _density[center + up];
        float light = (-0.45f * slopeX - 0.55f * slopeY) * 2.2f + 0.6f;
        float shade = 0.84f + 0.28f * Math.Clamp(light, 0f, 1f);

        alpha = Math.Clamp(alpha + _dither[center], 0f, 1f);
        float colorScale = shade * alpha;
        int a8 = (int)(alpha * 255f + 0.5f);
        int r8 = Math.Clamp((int)((look.InkRValue + look.DeltaRValue * share) * colorScale + 0.5f), 0, a8);
        int g8 = Math.Clamp((int)((look.InkGValue + look.DeltaGValue * share) * colorScale + 0.5f), 0, a8);
        int b8 = Math.Clamp((int)((look.InkBValue + look.DeltaBValue * share) * colorScale + 0.5f), 0, a8);
        return (a8 << 24) | (r8 << 16) | (g8 << 8) | b8;
    }

    /// <summary>The picture's constants, scalar and broadcast to all SIMD lanes.</summary>
    private readonly struct ComposeLook
    {
        public readonly float CapValue, InkRValue, InkGValue, InkBValue, DeltaRValue, DeltaGValue, DeltaBValue;
        public readonly Vector128<float> Cap, AccentCap, InkR, InkG, InkB, DeltaR, DeltaG, DeltaB;
        public readonly Vector128<float> One = Vector128.Create(1f);
        public readonly Vector128<float> Half = Vector128.Create(0.5f);
        public readonly Vector128<float> Scale = Vector128.Create(255f);
        public readonly Vector128<float> MinCover = Vector128.Create(1e-4f);
        public readonly Vector128<float> LightX = Vector128.Create(-0.45f);
        public readonly Vector128<float> LightY = Vector128.Create(-0.55f);
        public readonly Vector128<float> LightGain = Vector128.Create(2.2f);
        public readonly Vector128<float> LightBase = Vector128.Create(0.6f);
        public readonly Vector128<float> ShadeBase = Vector128.Create(0.84f);
        public readonly Vector128<float> ShadeGain = Vector128.Create(0.28f);

        public ComposeLook(Color ink, Color accent, float cap)
        {
            CapValue = cap;
            InkRValue = Math.Clamp(ink.R, 0f, 1f) * 255f;
            InkGValue = Math.Clamp(ink.G, 0f, 1f) * 255f;
            InkBValue = Math.Clamp(ink.B, 0f, 1f) * 255f;
            DeltaRValue = Math.Clamp(accent.R, 0f, 1f) * 255f - InkRValue;
            DeltaGValue = Math.Clamp(accent.G, 0f, 1f) * 255f - InkGValue;
            DeltaBValue = Math.Clamp(accent.B, 0f, 1f) * 255f - InkBValue;
            Cap = Vector128.Create(cap);
            AccentCap = Vector128.Create(cap * AccentBoost);
            InkR = Vector128.Create(InkRValue);
            InkG = Vector128.Create(InkGValue);
            InkB = Vector128.Create(InkBValue);
            DeltaR = Vector128.Create(DeltaRValue);
            DeltaG = Vector128.Create(DeltaGValue);
            DeltaB = Vector128.Create(DeltaBValue);
        }
    }

    /// <summary>How much of the background a density covers: 1 - e^(-1.4 * density), from a lookup table.</summary>
    private static float Cover(float density)
    {
        if (density <= 0f)
        {
            return 0f;
        }
        float position = density * 128f;
        if (position >= s_absorb.Length - 1)
        {
            return s_absorb[^1];
        }
        int index = (int)position;
        return s_absorb[index] + (s_absorb[index + 1] - s_absorb[index]) * (position - index);
    }

    private static float[] BuildAbsorb()
    {
        float[] table = new float[1025];
        for (int i = 0; i < table.Length; i++)
        {
            table[i] = (float)(1.0 - Math.Exp(-1.4 * i / 128.0));
        }
        return table;
    }

    private static float Hash(int x, int y)
    {
        uint n = (uint)(x * 374761393 + y * 668265263);
        n = (n ^ (n >> 13)) * 1274126177u;
        return (n ^ (n >> 16)) / (float)uint.MaxValue;
    }
}
