using System;
using System.Diagnostics;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Text;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Platform;
using AwAUI.UI;

namespace AwA.Arc.Special;

/// <summary>
/// Simulation resolution preset for <see cref="InkFluid"/>. A field wider or taller than 2.5:1 uses fewer cells on
/// its short side so it costs no more than a 2.5:1 field.
/// </summary>
public enum InkFluidQuality
{
    /// <summary>96 velocity cells and 192 ink cells on the short side.</summary>
    Low,

    /// <summary>128 velocity cells and 256 ink cells on the short side.</summary>
    Medium,

    /// <summary>192 velocity cells and 384 ink cells on the short side.</summary>
    High,
}

/// <summary>
/// Real-time 2D Eulerian stable-fluids ink surface behind arbitrary foreground content (1:1 port of
/// <c>TKCode.Arc.InkFluid</c>). Pointer motion stirs soft ink tinted with the theme accent, which curls through
/// vorticity confinement, shifts toward neutral foreground ink as it spreads, and dissipates gently; after 1.2s of
/// pointer inactivity, a slow Lissajous ambient stir keeps the ink alive. Under reduced or off motion, a deterministic
/// 140-step still frame is composed and cached. Zero DOM rebuilds occur during animation.
/// </summary>
public sealed partial class InkFluid : Component
{
    /// <summary>The ambient stir starts this long (seconds) after the last pointer move.</summary>
    public const double AmbientDelaySeconds = 1.2;

    /// <summary>Minimum field height token (matching <c>InkFluidToken.FieldMinHeight</c>).</summary>
    public const float DefaultMinHeight = 240f;

    private static readonly TimeSpan s_frameInterval = TimeSpan.FromMilliseconds(16);
    private static readonly TimeSpan s_resizeDebounce = TimeSpan.FromMilliseconds(120);

    // Pointer strokes: blob radius (share of short side), max ink added per frame, speed cap, push factor.
    private const double StrokeRadius = 0.03;
    private const double StrokeInkMax = 0.35;
    private const double StrokeInkPerTravel = 4.0;
    private const double MaxStrokeSpeed = 420.0;
    private const double StrokePush = 0.4;

    // Ambient stir: slow Lissajous wandering plume.
    private const double AmbientRadius = 0.055;
    private const double AmbientInkRate = 2.4;
    private const double AmbientForce = 48.0;
    private const double AmbientPace = 0.18;

    // Still frame for reduced / off motion: 140 steps from a fixed phase.
    private const int StillSteps = 140;
    private const double StillPhase = 3.2;

    private readonly Ref<Element> _rootRef = new();
    private readonly Ref<Element> _surfaceRef = new();
    private readonly InkFluidSolver _solver = new();
    private readonly InkFluidPacer _pacer = new();
    private readonly double _ambientSeed = Random.Shared.NextDouble() * 100.0;
    private Action<DrawingSurfacePaintContext>? _paintFluid;
    private Action? _onFrameTick;

    private Bitmap? _front;
    private Bitmap? _back;
    private int[] _pixels = [];
    private Size _surfaceSize;
    private Size _builtFor;
    private InkFluidQuality _builtQuality = InkFluidQuality.Medium;

    private Color _inkColor;
    private Color _accentColor;
    private double _lastComposedIntensity = double.NaN;
    private Color _lastComposedInk;
    private Color _lastComposedAccent;
    private ArcMotionLevel _lastMotionLevel = ArcMotionLevel.Full;

    private double _clock;
    private double _lastMove = double.NegativeInfinity;
    private double _ambientTime;
    private Point _pointer;
    private bool _hasPointer;
    private double _strokeX;
    private double _strokeY;
    private bool _stroked;

    private bool _stillReady;
    private double _stillTint;
    private bool _stillAmbient;
    private int _stillBuilds;

    private IDisposable? _frameTimer;
    private DemoViewport? _viewport;
    private IDisposable? _resizeTimer;
    private TimeSpan _lastTickClock;
    private bool _hasLastTickClock;

    /// <summary>How dark the ink gets (0..1, default 0.5).</summary>
    public double Intensity { get; set; } = 0.5;

    /// <summary>Share of fresh ink that takes the accent color (0..1, default 0.8); shifts to neutral as it spreads.</summary>
    public double Tint { get; set; } = 0.8;

    /// <summary>How hard the pointer stirs the fluid (0..1, default 0.5).</summary>
    public double Force { get; set; } = 0.5;

    /// <summary>Whether a slow ambient stir keeps the ink moving after 1.2s without pointer motion (default true).</summary>
    public bool IsAmbient { get; set; } = true;

    /// <summary>Whether pointer motion stirs the fluid (default true).</summary>
    public bool IsInteractive { get; set; } = true;

    /// <summary>Simulation velocity &amp; ink grid resolution preset (default Medium).</summary>
    public InkFluidQuality Quality { get; set; } = InkFluidQuality.Medium;

    /// <summary>Neutral ink color; defaults to <see cref="ArcDesignTokens.Foreground"/>.</summary>
    public Color? InkColor { get; set; }

    /// <summary>Accent ink color; defaults to <see cref="ArcDesignTokens.Accent"/>.</summary>
    public Color? AccentInkColor { get; set; }

    /// <summary>Accessible label for the ink fluid group (default <c>"Ink fluid"</c>).</summary>
    public string Label { get; set; } = "Ink fluid";

    /// <summary>Optional fixed width in logical pixels. Leave null for responsive/container width.</summary>
    public float? Width { get; set; }

    /// <summary>Optional fixed height in logical pixels. Leave null to size via <see cref="MinHeight"/> and content.</summary>
    public float? Height { get; set; }

    /// <summary>Minimum height in logical pixels (default 240, matching <c>InkFluidToken.FieldMinHeight</c>).</summary>
    public float? MinHeight { get; set; } = DefaultMinHeight;

    /// <summary>Optional maximum width in logical pixels.</summary>
    public float? MaxWidth { get; set; }

    /// <summary>Optional foreground overlay children rendered above the ink fluid.</summary>
    public NodeList? Children { get; set; }

    /// <summary>Optional single foreground child rendered when <see cref="Children"/> is empty.</summary>
    public Node? Child { get; set; }

    /// <summary>Alias for <see cref="Child"/> matching Avalonia <c>ContentControl.Content</c>.</summary>
    public Node? Content { get; set; }

    /// <summary>Additional Tailwind classes merged onto the root container.</summary>
    public string? Class { get; set; }

    /// <summary>Optional inline CSS style appended to the root container.</summary>
    public string? Style { get; set; }

    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    /// <summary>Velocity and ink short-side cell counts for a <see cref="InkFluidQuality"/> preset.</summary>
    internal static (int Cells, int InkCells) CellsFor(InkFluidQuality quality) => quality switch
    {
        InkFluidQuality.Low => (96, 192),
        InkFluidQuality.High => (192, 384),
        _ => (128, 256),
    };

    /// <summary>Underlying 2D Eulerian fluid solver (for unit and fidelity verification).</summary>
    internal InkFluidSolver Solver => _solver;

    /// <summary>Most recently composed premultiplied BGRA8888 ink frame.</summary>
    internal Bitmap? Picture => _front;

    /// <summary>Number of times the reduced-motion still frame has been simulated.</summary>
    internal int StillBuilds => _stillBuilds;

    /// <summary>Current layout bounding rect of the fluid canvas element.</summary>
    internal Rect SurfaceBounds => _surfaceRef.Current?.GetBoundingClientRect() ?? default;

    protected override void OnUnmount()
    {
        StopFrameTimer();
        StopResizeTimer();
        DisposeBitmaps();
        _pixels = [];
        _builtFor = default;
        _surfaceSize = default;
        _hasPointer = false;
        _stroked = false;
        _stillReady = false;
        _pacer.Reset();
    }

    protected override Node Build()
    {
        var tokens = ArcThemeManager.Tokens;
        var motion = ArcThemeManager.MotionLevel;
        Color ink = InkColor ?? tokens.Foreground;
        Color accent = AccentInkColor ?? tokens.Accent;
        bool colorsChanged = ink != _inkColor || accent != _accentColor;
        bool motionChanged = motion != _lastMotionLevel;
        _inkColor = ink;
        _accentColor = accent;
        _lastMotionLevel = motion;

        if (_solver.Columns > 0)
        {
            if (Quality != _builtQuality)
            {
                RebuildGrid(_surfaceSize.Width > 0f && _surfaceSize.Height > 0f ? _surfaceSize : _builtFor);
            }
            else if (motion != ArcMotionLevel.Full)
            {
                StopFrameTimer();
                ComposeStill(invalidateSurface: true);
            }
            else
            {
                if (motionChanged || colorsChanged || Intensity != _lastComposedIntensity)
                {
                    Publish(invalidateSurface: true);
                }
                if (IsAmbient || _stroked || _solver.TotalInk() > 0.5)
                {
                    EnsureFrameTimer();
                }
            }
        }

        var surface = new DrawingSurface(_paintFluid ??= PaintFluid)
        {
            Ref = _surfaceRef,
            AlwaysRepaint = false,
            ClipToBounds = true,
            OnContentBoxChanged = OnSurfaceBoxChanged,
            Class = "pointer-events-none absolute block select-none",
            Style = "left: 0px; top: 0px; right: 0px; bottom: 0px;",
        };
        surface.Attributes["data-slot"] = "arc-ink-fluid-canvas";
        surface.Attributes["aria-hidden"] = "true";

        NodeList? contentNodes = ResolveContentNodes();
        var rootChildren = new NodeList { surface };
        if (contentNodes is { Count: > 0 })
        {
            var overlay = new Div
            {
                Class = "relative z-10 flex w-full flex-1 flex-col items-center justify-center",
                Children = contentNodes,
            };
            overlay.Attributes["data-slot"] = "arc-ink-fluid-content";
            rootChildren.Add(overlay);
        }

        string rootStyle = BuildRootStyle(contentNodes is { Count: > 0 });
        var root = new Div
        {
            Ref = _rootRef,
            Role = Role.Group,
            AriaLabel = string.IsNullOrWhiteSpace(Label) ? null : Label,
            Style = rootStyle.Length > 0 ? rootStyle : null,
            OnPointerMoveCapture = OnPointerActive,
            OnPointerDownCapture = OnPointerActive,
            OnPointerUpCapture = OnPointerUp,
            OnPointerLeave = _ => PointerGone(),
            OnPointerCancel = _ => PointerGone(),
            Children = rootChildren,
        };
        root.Attributes["data-quality"] = Quality.ToString().ToLowerInvariant();
        root.Attributes["data-ambient"] = IsAmbient ? "true" : "false";
        root.Attributes["data-interactive"] = IsInteractive ? "true" : "false";

        return ArcSpecialParts.Style(
            root,
            "arc-ink-fluid",
            "relative flex flex-col items-center justify-center overflow-hidden rounded-surface border border-border bg-surface text-foreground select-none",
            Class,
            Rest);
    }

    private NodeList? ResolveContentNodes()
    {
        if (Children is { Count: > 0 })
        {
            return Children;
        }
        Node? single = Child ?? Content;
        if (single is not null)
        {
            return [single];
        }
        return null;
    }

    private string BuildRootStyle(bool hasContent)
    {
        var sb = new StringBuilder();
        bool hasWidthClass = !string.IsNullOrEmpty(Class)
            && (Class.Contains("w-full", StringComparison.Ordinal)
                || Class.Contains("w-[", StringComparison.Ordinal)
                || Class.Contains("w-screen", StringComparison.Ordinal));

        if (Width is { } w && float.IsFinite(w) && w > 0f)
        {
            sb.Append(FormattableString.Invariant($"width: {w:0.##}px; "));
        }
        else if (!hasWidthClass && !hasContent && MaxWidth is null && (string.IsNullOrEmpty(Style) || !Style.Contains("width", StringComparison.OrdinalIgnoreCase)))
        {
            // Give a clean default card footprint when mounted standalone with no children or explicit width.
            sb.Append("width: 440px; ");
        }

        if (MaxWidth is { } mw && float.IsFinite(mw) && mw > 0f)
        {
            sb.Append(FormattableString.Invariant($"max-width: {mw:0.##}px; "));
        }

        if (Height is { } h && float.IsFinite(h) && h > 0f)
        {
            sb.Append(FormattableString.Invariant($"height: {h:0.##}px; "));
        }
        else if (MinHeight is { } mh && float.IsFinite(mh) && mh > 0f)
        {
            sb.Append(FormattableString.Invariant($"min-height: {mh:0.##}px; "));
        }

        if (!string.IsNullOrWhiteSpace(Style))
        {
            sb.Append(Style);
        }

        return sb.ToString().Trim();
    }

    private void OnSurfaceBoxChanged(Rect box, float _)
    {
        if (!float.IsFinite(box.Width) || !float.IsFinite(box.Height) || box.Width <= 0f || box.Height <= 0f)
        {
            return;
        }
        var next = new Size(box.Width, box.Height);
        _surfaceSize = next;
        if (_solver.Columns == 0)
        {
            RebuildGrid(next);
            return;
        }
        if (MathF.Abs(next.Width - _builtFor.Width) <= 0.5f && MathF.Abs(next.Height - _builtFor.Height) <= 0.5f)
        {
            return;
        }
        StopResizeTimer();
        if (Root?.Clock is { } clock)
        {
            _resizeTimer = clock.Schedule(s_resizeDebounce, () =>
            {
                _resizeTimer = null;
                RebuildGrid(_surfaceSize);
            });
        }
        else
        {
            RebuildGrid(next);
        }
    }

    private void RebuildGrid(Size size, bool invalidateSurface = true)
    {
        if (!float.IsFinite(size.Width) || !float.IsFinite(size.Height) || size.Width <= 0f || size.Height <= 0f)
        {
            return;
        }
        if (_solver.Columns != 0
            && MathF.Abs(size.Width - _builtFor.Width) <= 0.5f
            && MathF.Abs(size.Height - _builtFor.Height) <= 0.5f
            && Quality == _builtQuality)
        {
            return;
        }

        _builtFor = size;
        _builtQuality = Quality;
        var (cells, inkCells) = CellsFor(Quality);
        _solver.Resize(size.Width / (double)size.Height, cells, inkCells);
        _pixels = BitConverter.IsLittleEndian ? [] : new int[_solver.InkColumns * _solver.InkRows];
        DisposeBitmaps();
        _hasPointer = false;
        _stroked = false;
        _stillReady = false;
        _pacer.Reset();

        if (ArcThemeManager.Peek().MotionLevel == ArcMotionLevel.Full)
        {
            Publish(invalidateSurface);
            if (IsAmbient)
            {
                EnsureFrameTimer();
            }
        }
        else
        {
            StopFrameTimer();
            ComposeStill(invalidateSurface);
        }
    }

    private void ComposeStill(bool invalidateSurface)
    {
        if (_solver.Columns == 0)
        {
            return;
        }
        // Only resimulate when the ink shape inputs change; theme/intensity changes reuse the cached still field.
        if (!_stillReady || _stillTint != Tint || _stillAmbient != IsAmbient)
        {
            _solver.Clear();
            if (IsAmbient)
            {
                for (int i = 0; i < StillSteps; i++)
                {
                    StirAmbient(StillPhase + i * (1.0 / 60.0) * 2.4, 1.0 / 60.0);
                    _solver.Step(1.0 / 60.0);
                }
            }
            _stillReady = true;
            _stillTint = Tint;
            _stillAmbient = IsAmbient;
            _stillBuilds++;
        }
        Publish(invalidateSurface);
    }

    private void OnPointerActive(PointerEvent e)
    {
        if (!IsInteractive || ArcThemeManager.Peek().MotionLevel != ArcMotionLevel.Full)
        {
            return;
        }
        // A finger/touch stirs only while pressed; vertical swipes still scroll the page.
        if (e.PointerType != PointerType.Mouse && (e.Buttons & PointerButtons.Left) == 0)
        {
            return;
        }

        Point position = ToLocalPoint(e);
        if (_hasPointer)
        {
            _strokeX += position.X - _pointer.X;
            _strokeY += position.Y - _pointer.Y;
            _stroked = true;
        }
        _pointer = position;
        _hasPointer = true;
        _lastMove = _clock;
        EnsureFrameTimer();
    }

    private void OnPointerUp(PointerEvent e)
    {
        if (e.PointerType != PointerType.Mouse)
        {
            PointerGone();
        }
    }

    private void PointerGone() => _hasPointer = false;

    private void EnsureFrameTimer()
    {
        if (_frameTimer is not null || Root?.Clock is null)
        {
            return;
        }
        if (ArcThemeManager.Peek().MotionLevel != ArcMotionLevel.Full)
        {
            return;
        }
        _lastTickClock = Root.Clock.Now;
        _hasLastTickClock = true;
        _pacer.Reset();
        _frameTimer = Root.Clock.Schedule(s_frameInterval, _onFrameTick ??= OnFrameTick);
    }

    private void StopFrameTimer()
    {
        _viewport?.Cancel();
        _frameTimer?.Dispose();
        _frameTimer = null;
        _hasLastTickClock = false;
    }

    private void StopResizeTimer()
    {
        _resizeTimer?.Dispose();
        _resizeTimer = null;
    }

    private void OnFrameTick()
    {
        _frameTimer = null;
        if (ArcThemeManager.Peek().MotionLevel != ArcMotionLevel.Full)
        {
            ComposeStill(invalidateSurface: true);
            return;
        }

        if (DemoViewport.Enabled && (_viewport ??= new(_rootRef, EnsureFrameTimer)).WaitIfHidden(Root))
            return;

        var clock = Root?.Clock;
        double frameDt = s_frameInterval.TotalSeconds;
        if (clock is not null)
        {
            TimeSpan now = clock.Now;
            if (_hasLastTickClock)
            {
                double elapsed = (now - _lastTickClock).TotalSeconds;
                if (elapsed > 0.0 && double.IsFinite(elapsed))
                {
                    frameDt = Math.Min(elapsed, 0.25);
                }
            }
            _lastTickClock = now;
            _hasLastTickClock = true;
        }

        bool keepRunning = true;
        if (_solver.Columns > 0)
        {
            if (_pacer.TryStep(frameDt, out double dt))
            {
                long started = Stopwatch.GetTimestamp();
                keepRunning = Simulate(dt);
                // Repay wall-clock step cost on real UI clocks; keep ManualUIClock headless tests deterministic.
                double cost = clock is ManualUIClock ? 0.0 : Stopwatch.GetElapsedTime(started).TotalSeconds;
                _pacer.Stepped(cost);
            }
        }

        if (keepRunning && clock is not null)
        {
            _frameTimer = clock.Schedule(s_frameInterval, _onFrameTick ??= OnFrameTick);
        }
    }

    private bool Simulate(double dt)
    {
        _stillReady = false;
        _clock += dt;
        if (_stroked)
        {
            ApplyStroke(dt);
        }
        if (IsAmbient && _clock - _lastMove > AmbientDelaySeconds)
        {
            _ambientTime += dt;
            StirAmbient(_ambientSeed + _ambientTime, dt);
        }
        _solver.Step(dt);
        Publish(invalidateSurface: true);
        if (IsAmbient)
        {
            return true;
        }
        // Without ambient stir, stop the loop once the ink has faded away.
        return _solver.TotalInk() > 0.5;
    }

    private void ApplyStroke(double dt)
    {
        Size size = _surfaceSize.Width > 0f && _surfaceSize.Height > 0f ? _surfaceSize : _builtFor;
        if (size.Width <= 0f || size.Height <= 0f)
        {
            _strokeX = 0.0;
            _strokeY = 0.0;
            _stroked = false;
            return;
        }

        double shortSide = Math.Max(1.0, Math.Min(size.Width, size.Height));
        double travel = Math.Sqrt(_strokeX * _strokeX + _strokeY * _strokeY);
        double cellsPerPx = Math.Min(_solver.Columns, _solver.Rows) / shortSide;
        double gain = StrokePush * (0.5 + 1.5 * Math.Clamp(Force, 0.0, 1.0));
        double invDt = 1.0 / Math.Max(dt, 1e-3);
        double forceX = _strokeX * cellsPerPx * invDt * gain;
        double forceY = _strokeY * cellsPerPx * invDt * gain;
        double speed = Math.Sqrt(forceX * forceX + forceY * forceY);
        if (speed > MaxStrokeSpeed)
        {
            double scale = MaxStrokeSpeed / speed;
            forceX *= scale;
            forceY *= scale;
        }

        // Ink scales with travel: gentle moves leave soft trails, quick flicks bloom.
        double ink = Math.Min(StrokeInkMax, StrokeInkPerTravel * travel / shortSide);
        double tint = Math.Clamp(Tint, 0.0, 1.0);
        _solver.Splat(
            _pointer.X / size.Width,
            _pointer.Y / size.Height,
            forceX,
            forceY,
            ink * (1.0 - tint),
            ink * tint,
            StrokeRadius);
        _strokeX = 0.0;
        _strokeY = 0.0;
        _stroked = false;
    }

    private void StirAmbient(double time, double dt)
    {
        double t = time * AmbientPace;
        double x = 0.5 + 0.32 * Math.Sin(1.2 * t + 0.4) * Math.Cos(0.75 * t);
        double y = 0.5 + 0.26 * Math.Sin(0.95 * t + 1.4);
        double scale = Math.Min(_solver.Columns, _solver.Rows) / 128.0;
        double forceX = AmbientForce * scale * Math.Cos(1.3 * t);
        double forceY = AmbientForce * scale * Math.Sin(1.7 * t);
        double ink = AmbientInkRate * dt;
        double tint = Math.Clamp(Tint, 0.0, 1.0);
        _solver.Splat(x, y, forceX, forceY, ink * (1.0 - tint * 0.85), ink * tint * 0.85, AmbientRadius);
    }

    private void Publish(bool invalidateSurface)
    {
        if (_solver.Columns == 0)
        {
            return;
        }

        int w = _solver.InkColumns;
        int h = _solver.InkRows;
        Color ink = _inkColor;
        Color accent = _accentColor;
        double strength = Strength(ink);
        _lastComposedInk = ink;
        _lastComposedAccent = accent;
        _lastComposedIntensity = Intensity;

        if (_back is null || _back.IsDisposed || _back.Width != w || _back.Height != h)
        {
            _back?.Dispose();
            _back = new Bitmap(new PixelSize(w, h), PixelFormat.Bgra8888);
        }

        if (BitConverter.IsLittleEndian)
        {
            _solver.Compose(_back, ink, accent, strength);
        }
        else
        {
            if (_pixels.Length < w * h)
            {
                _pixels = new int[w * h];
            }
            _solver.Compose(_pixels, ink, accent, strength);
            CopyPixelsToBitmap(_pixels, w, h, _back);
        }
        _back.Invalidate();
        (_front, _back) = (_back, _front);

        if (invalidateSurface)
        {
            (_surfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        }
    }

    private static void CopyPixelsToBitmap(int[] pixels, int width, int height, Bitmap bitmap)
    {
        if (BitConverter.IsLittleEndian)
        {
            for (int y = 0; y < height; y++)
            {
                MemoryMarshal.AsBytes(pixels.AsSpan(y * width, width)).CopyTo(bitmap.GetRow(y));
            }
            return;
        }

        for (int y = 0; y < height; y++)
        {
            Span<byte> row = bitmap.GetRow(y);
            int rowStart = y * width;
            for (int x = 0; x < width; x++)
            {
                int px = pixels[rowStart + x];
                int o = x * 4;
                row[o] = (byte)px;
                row[o + 1] = (byte)(px >> 8);
                row[o + 2] = (byte)(px >> 16);
                row[o + 3] = (byte)(px >> 24);
            }
        }
    }

    private void PaintFluid(DrawingSurfacePaintContext ctx)
    {
        Rect rect = ctx.ContentBox;
        if (rect.Width <= 0f || rect.Height <= 0f)
        {
            return;
        }

        var tokens = ArcThemeManager.PeekTokens();
        Color ink = InkColor ?? tokens.Foreground;
        Color accent = AccentInkColor ?? tokens.Accent;
        _inkColor = ink;
        _accentColor = accent;

        if (_solver.Columns == 0)
        {
            _surfaceSize = new Size(rect.Width, rect.Height);
            RebuildGrid(_surfaceSize, invalidateSurface: false);
        }
        else if (ink != _lastComposedInk || accent != _lastComposedAccent || Intensity != _lastComposedIntensity)
        {
            if (ArcThemeManager.Peek().MotionLevel == ArcMotionLevel.Full)
            {
                Publish(invalidateSurface: false);
            }
            else
            {
                ComposeStill(invalidateSurface: false);
            }
        }

        if (_front is { IsDisposed: false } picture)
        {
            ctx.DrawingContext.DrawImage(
                picture,
                new Rect(0f, 0f, picture.Width, picture.Height),
                rect,
                ImageSampling.Linear,
                1f);
        }
    }

    /// <summary>Top ink opacity cap: kept gentle so foreground text retains contrast, slightly higher on dark themes.</summary>
    private double Strength(Color ink)
    {
        bool dark = Luminance(ink) > 0.5;
        return Math.Min(1.0, Math.Clamp(Intensity, 0.0, 1.0) * (dark ? 0.42 : 0.34));
    }

    private static double Luminance(Color color)
        => 0.2126 * Math.Clamp(color.R, 0f, 1f) + 0.7152 * Math.Clamp(color.G, 0f, 1f) + 0.0722 * Math.Clamp(color.B, 0f, 1f);

    private Point ToLocalPoint(PointerEvent e)
    {
        Element? el = _surfaceRef.Current ?? _rootRef.Current ?? e.CurrentTarget;
        if (el is null)
        {
            return e.Position;
        }
        Rect b = el.BoundingRect;
        if (!b.IsFinite || b.Width <= 0f || b.Height <= 0f)
        {
            b = el.GetBoundingClientRect();
        }
        return new Point(
            Math.Clamp(e.Position.X - b.Left, 0f, MathF.Max(0f, b.Width)),
            Math.Clamp(e.Position.Y - b.Top, 0f, MathF.Max(0f, b.Height)));
    }

    private void DisposeBitmaps()
    {
        _front?.Dispose();
        _back?.Dispose();
        _front = null;
        _back = null;
    }
}
