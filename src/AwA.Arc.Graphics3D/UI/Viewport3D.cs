using System;
using System.Diagnostics;
using System.Globalization;
using System.Numerics;
using AwA.Arc.Graphics3D.Rhi.OpenGL;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Graphics.Interop;
using AwAUI.Platform;
using AwAUI.Tailwind;
using AwAUI.UI;

namespace AwA.Arc.Graphics3D;

/// <summary>When a <see cref="Viewport3D"/> draws frames.</summary>
public enum Viewport3DRenderMode
{
    /// <summary>Draw only when the scene, camera, size, or animations request a frame.</summary>
    OnDemand,

    /// <summary>Draw on every display frame while mounted.</summary>
    Continuous,
}

/// <summary>How a <see cref="Viewport3D"/> delivers rendered frames to AwAUI.</summary>
public enum Viewport3DPresentation
{
    None,

    /// <summary>Zero-copy GPU texture sharing (macOS CGL OpenGL 4.1 Core -> IOSurface -> Metal).</summary>
    SharedSurface,

    /// <summary>Off-screen OpenGL GPU rendering with CPU bitmap readback.</summary>
    GpuBitmap,

    /// <summary>Pure-managed CPU <see cref="SoftwareRenderer3D"/> fallback (headless CI / no OpenGL driver).</summary>
    Software,
}

/// <summary>Event arguments for <see cref="Viewport3D.FrameRendering"/>.</summary>
public sealed class Viewport3DFrameEventArgs : EventArgs
{
    public Viewport3DFrameEventArgs(TimeSpan elapsed, Renderer? gpuRenderer)
    {
        Elapsed = elapsed;
        GpuRenderer = gpuRenderer;
    }

    /// <summary>Time elapsed since the previous frame (zero on the first frame after an idle pause).</summary>
    public TimeSpan Elapsed { get; }

    /// <summary>The active GPU <see cref="Renderer"/>, or null when falling back to <see cref="SoftwareRenderer3D"/>.</summary>
    public Renderer? GpuRenderer { get; }

    /// <summary>Set to true to schedule another frame immediately after this one (e.g. while an animation runs).</summary>
    public bool RequestNextFrame { get; set; }
}

/// <summary>
/// Interactive 3D scene viewport control for AwAUI backed by <see cref="GpuViewport"/>.
/// Automatically prefers zero-copy GPU OpenGL rendering (<see cref="MacSurfacePresenter"/> on macOS Metal),
/// falls back to off-screen GPU OpenGL readback, and gracefully degrades to <see cref="SoftwareRenderer3D"/>
/// in headless or driver-less environments.
/// </summary>
public sealed partial class Viewport3D : Component
{
    private readonly Ref<Element> _viewportRef = new();
    private SoftwareRenderer3D? _softwareRenderer;
    private Raycaster? _raycaster;
    private PostProcessing? _postProcessing;

    private GpuViewportElement? _viewportElement;
    private GpuSurface? _surface;
    private GpuInteropFeature? _interop;
    private PixelSize _layoutPixelSize;
    private double _renderScale = 1.0;

    private OffscreenGlContext? _glContext;
    private GlDevice? _glDevice;
    private Renderer? _gpuRenderer;
    private MacSurfacePresenter? _macPresenter;
    private OffscreenGlFramebuffer? _offscreenFbo;
    private Bitmap? _fallbackBitmap;
    private bool _presenterInitialized;

    private long _lastFrameTicks;
    private DemoViewport? _visibility;
    private bool _hasActivePointer;
    private long _primaryPointerId = -1;
    private PointerButtons _downButton;
    private float _downX;
    private float _downY;
    private bool _needsRender = true;

    private bool _prevWireframe;
    private ToneMapping _prevToneMapping = ToneMapping.Neutral;
    private float _prevExposure = 1.0f;
    private bool _prevShadows = true;
    private int _prevSamples = 4;
    private ColorF? _prevBackground;
    private float _prevClearAlpha = 1.0f;
    private Scene? _prevScene;
    private Camera? _prevCamera;
    private int _prevRenderVersion = -1;

    public Scene? Scene { get; set; }
    public Camera? Camera { get; set; }
    public OrbitControls? Orbit { get; set; }
    public bool Wireframe { get; set; }
    public ToneMapping ToneMapping { get; set; } = ToneMapping.Neutral;
    public float Exposure { get; set; } = 1.0f;
    public bool Shadows { get; set; } = true;
    public int Samples { get; set; } = 4;
    public ColorF? Background { get; set; }
    public float ClearAlpha { get; set; } = 1.0f;
    public float Width { get; set; } = 560f;
    public float Height { get; set; } = 360f;

    /// <summary>Resolution multiplier for software CPU fallback (default 0.75; GPU presenters use native DPI).</summary>
    public float RenderScale { get; set; } = 0.75f;

    /// <summary>Maximum pixel scale factor for GPU render targets (default 2.0).</summary>
    public float MaxRenderScale { get; set; } = 2.0f;

    /// <summary>When true, forces the pure-managed <see cref="SoftwareRenderer3D"/> even if OpenGL is available.</summary>
    public bool ForceSoftwareRenderer { get; set; }

    public Viewport3DRenderMode RenderMode { get; set; } = Viewport3DRenderMode.OnDemand;
    public int RenderVersion { get; set; }
    public Action<RayHit?>? OnPick { get; set; }
    public Action<SoftwareRenderStats>? OnRendered { get; set; }
    public Action<Viewport3DFrameEventArgs>? OnFrameRendering { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    public event EventHandler<Viewport3DFrameEventArgs>? FrameRendering;

    public PostProcessing PostProcessing => _postProcessing ??= new PostProcessing();
    public Viewport3DPresentation Presentation { get; private set; }
    public SoftwareRenderStats LastStats { get; private set; }
    public RenderStatistics LastGpuStats { get; private set; }
    public string? RendererError { get; private set; }

    protected override void OnUnmount()
    {
        _visibility?.Cancel();
        DisposePresenter();
        _viewportElement = null;
        _surface = null;
        _interop = null;
        _hasActivePointer = false;
        _primaryPointerId = -1;
    }

    /// <summary>Schedules a new frame to be rendered on demand.</summary>
    public void RequestRender()
    {
        _needsRender = true;
        if (_viewportElement is { } el)
        {
            if (el.Root?.Host is not null)
            {
                el.RequestRender();
            }
            else if (_surface is { IsDisposed: false } surface)
            {
                // Headless host without UIHost frame clock: render synchronously.
                RenderFrameCore(surface, GetTargetPixelSize(), TimeSpan.Zero);
            }
        }
    }

    /// <summary>Casts a ray at viewport-local logical coordinates and returns the nearest hit, if any.</summary>
    public RayHit? Pick(float localX, float localY)
    {
        if (Scene is null || Camera is null) return null;
        var (w, h) = GetLogicalSize();
        var raycaster = _raycaster ??= new Raycaster();
        raycaster.SetFromCamera(localX, localY, w, h, Camera);
        return raycaster.IntersectFirst(Scene, out var hit) ? hit : null;
    }

    /// <summary>Renders the current scene immediately into an RGBA8888 <see cref="Bitmap"/> (useful for tests/snapshots).</summary>
    public Bitmap CaptureBitmap(int? pixelWidth = null, int? pixelHeight = null)
    {
        int w = Math.Clamp(pixelWidth ?? (int)MathF.Round(Math.Clamp(Width, 120f, 2048f)), 32, 2048);
        int h = Math.Clamp(pixelHeight ?? (int)MathF.Round(Math.Clamp(Height, 90f, 1536f)), 32, 2048);
        var bmp = new Bitmap(new PixelSize(w, h), PixelFormat.Rgba8888);

        if (!_presenterInitialized)
        {
            InitializePresenter(interop: null);
        }

        if (Scene is null || Camera is null)
        {
            return bmp;
        }

        if (Camera is PerspectiveCamera persp)
        {
            persp.Aspect = w / MathF.Max(1f, (float)h);
        }

        if (_glContext is not null && _gpuRenderer is not null && !ForceSoftwareRenderer)
        {
            _glContext.MakeCurrent();
            try
            {
                _offscreenFbo ??= new OffscreenGlFramebuffer(_glContext.GetProcAddress);
                _offscreenFbo.Resize(w, h);
                ConfigureGpuRenderer();
                _gpuRenderer.SetSurface((nint)_offscreenFbo.FboId, w, h);
                if (Wireframe && !_gpuRenderer.PostProcessing.IsActive) _offscreenFbo.SetWireframe(true);
                try
                {
                    _gpuRenderer.Render(Scene, Camera);
                }
                finally
                {
                    if (Wireframe) _offscreenFbo.SetWireframe(false);
                }
                _offscreenFbo.ReadInto(bmp);
                LastGpuStats = _gpuRenderer.Statistics;
                LastStats = new SoftwareRenderStats(w, h, LastGpuStats.Visible, (int)Math.Min(LastGpuStats.Triangles, int.MaxValue), w * h);
            }
            finally
            {
                _glContext.Release();
            }
            return bmp;
        }

        ConfigureSoftwareRenderer();
        LastStats = (_softwareRenderer ??= new SoftwareRenderer3D()).Render(Scene, Camera, bmp);
        return bmp;
    }

    protected override Node Build()
    {
        float width = Math.Clamp(Width, 120f, 2048f);
        float height = Math.Clamp(Height, 90f, 1536f);

        bool propsChanged =
            _prevWireframe != Wireframe
            || _prevToneMapping != ToneMapping
            || MathF.Abs(_prevExposure - Exposure) > 1e-5f
            || _prevShadows != Shadows
            || _prevSamples != Samples
            || _prevBackground != Background
            || MathF.Abs(_prevClearAlpha - ClearAlpha) > 1e-5f
            || !ReferenceEquals(_prevScene, Scene)
            || !ReferenceEquals(_prevCamera, Camera)
            || _prevRenderVersion != RenderVersion;

        if (propsChanged)
        {
            _prevWireframe = Wireframe;
            _prevToneMapping = ToneMapping;
            _prevExposure = Exposure;
            _prevShadows = Shadows;
            _prevSamples = Samples;
            _prevBackground = Background;
            _prevClearAlpha = ClearAlpha;
            _prevScene = Scene;
            _prevCamera = Camera;
            _prevRenderVersion = RenderVersion;
            _needsRender = true;
        }

        if (Orbit is not null)
        {
            Orbit.ViewportWidth = width;
            Orbit.ViewportHeight = height;
        }

        // Keep headless/non-UIHost renders up to date when Build() runs after state changes.
        if (_needsRender && _viewportElement is { } existingEl && _surface is { IsDisposed: false } existingSurface)
        {
            if (existingEl.Root?.Host is not null)
            {
                existingEl.RequestRender();
            }
            else
            {
                RenderFrameCore(existingSurface, GetTargetPixelSize(), TimeSpan.Zero);
            }
        }

        var gpuViewport = new GpuViewport
        {
            Ref = _viewportRef,
            Width = width,
            Height = height,
            Sampling = ImageSampling.Linear,
            ContinuousRendering = RenderMode == Viewport3DRenderMode.Continuous,
            OnInteropReady = OnViewportInteropReady,
            OnViewportResize = OnViewportResized,
            OnRenderTick = OnViewportRenderTick,
            OnContextLost = OnViewportContextLost,
            Style = string.Format(CultureInfo.InvariantCulture, "width: {0:0.##}px; height: {1:0.##}px;", width, height),
            Class = "block h-full w-full cursor-grab active:cursor-grabbing select-none outline-none",
            TabIndex = 0,
            OnPointerDown = OnSurfaceDown,
            OnPointerMove = OnSurfaceMove,
            OnPointerUp = OnSurfaceUp,
            OnPointerCancel = OnSurfaceCancel,
            OnWheel = OnSurfaceWheel,
            OnKeyDown = OnSurfaceKeyDown,
        };

        var root = new Div
        {
            Style = string.Format(CultureInfo.InvariantCulture, "width: {0:0.##}px; height: {1:0.##}px;", width, height),
            Children = [gpuViewport],
        };
        root.Attributes["data-slot"] = "arc-viewport-3d";
        root.Attributes["data-presentation"] = Presentation.ToString().ToLowerInvariant();
        root.Attributes["data-triangles"] = LastStats.TrianglesDrawn.ToString(CultureInfo.InvariantCulture);
        if (Rest is { Count: > 0 }) root.MergeAttributes(Rest);
        root.Class = TailwindMerge.Cn("relative overflow-hidden rounded-control bg-surface-muted", root.Class.Text, Class);
        return root;
    }

    private void OnViewportInteropReady(GpuViewportReadyEventArgs e)
    {
        _viewportElement = e.Element;
        _surface = e.Surface;
        _interop = e.Interop;
        _layoutPixelSize = e.PixelSize;
        _renderScale = ResolveRenderScale(e.Element);

        if (!_presenterInitialized || !ReferenceEquals(_interop, e.Interop))
        {
            DisposePresenter();
            InitializePresenter(e.Interop);
        }

        _lastFrameTicks = Stopwatch.GetTimestamp();
        RenderFrameCore(e.Surface, GetTargetPixelSize(), TimeSpan.Zero);

        if (RenderMode == Viewport3DRenderMode.Continuous || (Orbit is { AutoRotate: true }))
        {
            e.Element.RequestRender();
        }
    }

    private void OnViewportResized(PixelSize size)
    {
        _layoutPixelSize = size;
        if (_viewportElement is { } el)
        {
            _renderScale = ResolveRenderScale(el);
        }
        RequestRender();
    }

    private void OnViewportContextLost()
    {
        _visibility?.Cancel();
        DisposePresenter();
        _needsRender = true;
    }

    private void OnViewportRenderTick(GpuViewportFrameEventArgs e)
    {
        _surface = e.Surface;
        if (e.PixelSize.Width > 0 && e.PixelSize.Height > 0)
        {
            _layoutPixelSize = e.PixelSize;
        }
        if (e.Scale > 0 && double.IsFinite(e.Scale))
        {
            _renderScale = e.Scale;
        }

        long now = Stopwatch.GetTimestamp();
        double dtSec = _lastFrameTicks != 0
            ? Math.Clamp((now - _lastFrameTicks) / (double)Stopwatch.Frequency, 0.0, 0.1)
            : 0.0;
        _lastFrameTicks = now;

        RenderFrameCore(e.Surface, GetTargetPixelSize(), TimeSpan.FromSeconds(dtSec));
    }

    private void InitializePresenter(GpuInteropFeature? interop)
    {
        _presenterInitialized = true;
        RendererError = null;
        Presentation = Viewport3DPresentation.None;

        if (!ForceSoftwareRenderer)
        {
            var glCtx = OffscreenGlContext.TryCreate(out var glError);
            if (glCtx is not null)
            {
                try
                {
                    glCtx.MakeCurrent();
                    try
                    {
                        var glDevice = new GlDevice(glCtx.GetProcAddress);
                        var renderer = new Renderer(glDevice)
                        {
                            PostProcessing = _postProcessing ??= new PostProcessing(),
                        };

                        MacSurfacePresenter? macPresenter = null;
                        if (glCtx is CglOffscreenContext cgl && interop is not null)
                        {
                            macPresenter = MacSurfacePresenter.TryCreate(cgl, interop);
                        }

                        if (macPresenter is not null)
                        {
                            _glContext = glCtx;
                            _glDevice = glDevice;
                            _gpuRenderer = renderer;
                            _macPresenter = macPresenter;
                            Presentation = Viewport3DPresentation.SharedSurface;
                            return;
                        }

                        var fbo = new OffscreenGlFramebuffer(glCtx.GetProcAddress);
                        _glContext = glCtx;
                        _glDevice = glDevice;
                        _gpuRenderer = renderer;
                        _offscreenFbo = fbo;
                        Presentation = Viewport3DPresentation.GpuBitmap;
                        return;
                    }
                    finally
                    {
                        glCtx.Release();
                    }
                }
                catch (Exception ex)
                {
                    RendererError = ex.Message;
                    glCtx.Dispose();
                }
            }
            else
            {
                RendererError = glError;
            }
        }

        Presentation = Viewport3DPresentation.Software;
    }

    private void DisposePresenter()
    {
        _presenterInitialized = false;
        Presentation = Viewport3DPresentation.None;

        if (_glContext is not null)
        {
            try
            {
                _glContext.MakeCurrent();
                try
                {
                    _gpuRenderer?.Dispose();
                    _macPresenter?.Dispose();
                    _offscreenFbo?.Dispose();
                    _glDevice?.Dispose();
                }
                finally
                {
                    _glContext.Release();
                }
            }
            catch
            {
                // Best-effort cleanup during unmount or context loss.
            }

            _glContext.Dispose();
        }

        _gpuRenderer = null;
        _macPresenter = null;
        _offscreenFbo = null;
        _glDevice = null;
        _glContext = null;

        _fallbackBitmap?.Dispose();
        _fallbackBitmap = null;
    }

    private void RenderFrameCore(GpuSurface surface, PixelSize pixelSize, TimeSpan elapsed)
    {
        if (surface.IsDisposed) return;

        if (!_presenterInitialized)
        {
            InitializePresenter(_interop);
        }

        var (logicalW, logicalH) = GetLogicalSize();
        if (Orbit is not null)
        {
            Orbit.ViewportWidth = logicalW;
            Orbit.ViewportHeight = logicalH;
        }

        if (Camera is PerspectiveCamera persp)
        {
            persp.Aspect = logicalW / MathF.Max(1f, logicalH);
        }

        bool orbitMoved = Orbit is not null && Orbit.Update((float)elapsed.TotalSeconds);
        bool keepAnimating = orbitMoved || (Orbit is { AutoRotate: true } && !_hasActivePointer);

        if (FrameRendering is not null || OnFrameRendering is not null)
        {
            var args = new Viewport3DFrameEventArgs(elapsed, _gpuRenderer);
            OnFrameRendering?.Invoke(args);
            FrameRendering?.Invoke(this, args);
            if (args.RequestNextFrame)
            {
                keepAnimating = true;
            }
        }

        // An animated software viewport can be completely outside a scroll port.
        // Keep its clock and controls advancing, but reuse the last bitmap until
        // it is visible again. Always draw the first, explicitly requested and
        // final frames. Snapshot rendering is independent of the host viewport.
        if (keepAnimating && !_needsRender && _fallbackBitmap is not null
            && Presentation == Viewport3DPresentation.Software
            && _viewportElement is { Root.Host: not null } element)
        {
            var bounds = element.GetBoundingClientRect();
            if (bounds.IsFinite && !bounds.IsEmpty && bounds.Intersect(element.GetClippingRect()).IsEmpty)
            {
                ScheduleNextIfNeeded(true);
                return;
            }
        }

        _needsRender = false;

        if (Scene is null || Camera is null)
        {
            return;
        }

        int fbW = Math.Clamp(pixelSize.Width, 32, 2048);
        int fbH = Math.Clamp(pixelSize.Height, 32, 2048);

        if (Presentation == Viewport3DPresentation.SharedSurface && _glContext is not null && _gpuRenderer is not null && _macPresenter is not null)
        {
            try
            {
                _glContext.MakeCurrent();
                try
                {
                    uint fbo = _macPresenter.BeginSlot(fbW, fbH, out var importedTexture);
                    ConfigureGpuRenderer();
                    _gpuRenderer.SetSurface((nint)fbo, fbW, fbH);
                    if (Wireframe && !_gpuRenderer.PostProcessing.IsActive) _macPresenter.SetWireframe(true);
                    try
                    {
                        _gpuRenderer.Render(Scene, Camera);
                    }
                    finally
                    {
                        if (Wireframe) _macPresenter.SetWireframe(false);
                    }
                    _macPresenter.FinishSlot();

                    LastGpuStats = _gpuRenderer.Statistics;
                    LastStats = new SoftwareRenderStats(fbW, fbH, LastGpuStats.Visible, (int)Math.Min(LastGpuStats.Triangles, int.MaxValue), fbW * fbH);
                    surface.Present(importedTexture);
                }
                finally
                {
                    _glContext.Release();
                }

                OnRendered?.Invoke(LastStats);
                ScheduleNextIfNeeded(keepAnimating);
                return;
            }
            catch (Exception ex)
            {
                // Degrade smoothly to GPU bitmap readback if IOSurface interop fails.
                RendererError = ex.Message;
                FallbackToGpuBitmapOrSoftware();
            }
        }

        if (Presentation == Viewport3DPresentation.GpuBitmap && _glContext is not null && _gpuRenderer is not null && _offscreenFbo is not null)
        {
            try
            {
                EnsureFallbackBitmap(fbW, fbH);
                _glContext.MakeCurrent();
                try
                {
                    _offscreenFbo.Resize(fbW, fbH);
                    ConfigureGpuRenderer();
                    _gpuRenderer.SetSurface((nint)_offscreenFbo.FboId, fbW, fbH);
                    if (Wireframe && !_gpuRenderer.PostProcessing.IsActive) _offscreenFbo.SetWireframe(true);
                    try
                    {
                        _gpuRenderer.Render(Scene, Camera);
                    }
                    finally
                    {
                        if (Wireframe) _offscreenFbo.SetWireframe(false);
                    }
                    _offscreenFbo.ReadInto(_fallbackBitmap!);

                    LastGpuStats = _gpuRenderer.Statistics;
                    LastStats = new SoftwareRenderStats(fbW, fbH, LastGpuStats.Visible, (int)Math.Min(LastGpuStats.Triangles, int.MaxValue), fbW * fbH);
                }
                finally
                {
                    _glContext.Release();
                }

                surface.PresentSoftwareFallback(_fallbackBitmap!);
                OnRendered?.Invoke(LastStats);
                ScheduleNextIfNeeded(keepAnimating);
                return;
            }
            catch (Exception ex)
            {
                RendererError = ex.Message;
                DisposePresenter();
                Presentation = Viewport3DPresentation.Software;
                _presenterInitialized = true;
            }
        }

        // Pure CPU SoftwareRenderer3D fallback.
        float swScale = Math.Clamp(RenderScale, 0.25f, 1.0f);
        int swW = Math.Clamp((int)MathF.Round(logicalW * swScale), 64, 1024);
        int swH = Math.Clamp((int)MathF.Round(logicalH * swScale), 48, 768);
        EnsureFallbackBitmap(swW, swH);
        ConfigureSoftwareRenderer();
        LastStats = (_softwareRenderer ??= new SoftwareRenderer3D()).Render(Scene, Camera, _fallbackBitmap!);
        surface.PresentSoftwareFallback(_fallbackBitmap!);
        OnRendered?.Invoke(LastStats);
        ScheduleNextIfNeeded(keepAnimating);
    }

    private void FallbackToGpuBitmapOrSoftware()
    {
        if (_glContext is not null && _gpuRenderer is not null)
        {
            try
            {
                _glContext.MakeCurrent();
                try
                {
                    _macPresenter?.Dispose();
                    _macPresenter = null;
                    _offscreenFbo ??= new OffscreenGlFramebuffer(_glContext.GetProcAddress);
                    Presentation = Viewport3DPresentation.GpuBitmap;
                    return;
                }
                finally
                {
                    _glContext.Release();
                }
            }
            catch
            {
                // Fall through to software fallback.
            }
        }

        DisposePresenter();
        Presentation = Viewport3DPresentation.Software;
        _presenterInitialized = true;
    }

    private void ScheduleNextIfNeeded(bool keepAnimating)
    {
        if (keepAnimating && _viewportElement is { Root.Host: not null } el)
        {
            // Only the opt-in Gallery may suspend automatic follow-up frames.
            // Explicit invalidation, continuous renderers and dragging keep their semantics.
            if (DemoViewport.Enabled && RenderMode == Viewport3DRenderMode.OnDemand && !_hasActivePointer &&
                (_visibility ??= new(_viewportRef, RequestRender)).WaitIfHidden(Root))
            {
                _lastFrameTicks = 0;
                return;
            }
            el.RequestRender();
        }
        else if (!keepAnimating)
        {
            _visibility?.Cancel();
            // Reset clock anchor when idle so the next animation start doesn't receive a stale delta.
            _lastFrameTicks = 0;
        }
    }

    private void ConfigureGpuRenderer()
    {
        if (_gpuRenderer is null) return;
        _gpuRenderer.ToneMapping = ToneMapping;
        _gpuRenderer.Exposure = Exposure;
        _gpuRenderer.ShadowsEnabled = Shadows;
        _gpuRenderer.Samples = Math.Clamp(Samples, 1, 8);
        _gpuRenderer.ClearAlpha = Math.Clamp(ClearAlpha, 0f, 1f);
        if (Background.HasValue)
        {
            _gpuRenderer.ClearColor = Background.Value;
        }
    }

    private void ConfigureSoftwareRenderer()
    {
        var sw = _softwareRenderer ??= new SoftwareRenderer3D();
        sw.Wireframe = Wireframe;
        sw.Exposure = Exposure;
        sw.ToneMapping = ToneMapping;
        sw.ClearAlpha = Math.Clamp(ClearAlpha, 0f, 1f);
        if (Background.HasValue)
        {
            sw.ClearColor = Background.Value;
        }
    }

    private void EnsureFallbackBitmap(int w, int h)
    {
        if (_fallbackBitmap is null || _fallbackBitmap.IsDisposed || _fallbackBitmap.Width != w || _fallbackBitmap.Height != h)
        {
            _fallbackBitmap?.Dispose();
            _fallbackBitmap = new Bitmap(new PixelSize(w, h), PixelFormat.Rgba8888);
        }
    }

    private static double ResolveRenderScale(GpuViewportElement el)
    {
        if (el.Root?.Host is { } host) return host.Window.RenderScale;
        if (el.Root?.Pipeline is RenderPipeline rp) return rp.Scale;
        return 1.0;
    }

    private (float Width, float Height) GetLogicalSize()
    {
        if (_viewportRef.Current is { } el)
        {
            var rect = el.BoundingRect;
            if (!rect.IsFinite || rect.Width <= 0f || rect.Height <= 0f) rect = el.GetBoundingClientRect();
            if (rect.IsFinite && rect.Width > 1f && rect.Height > 1f)
            {
                return (rect.Width, rect.Height);
            }
        }

        return (Math.Clamp(Width, 120f, 2048f), Math.Clamp(Height, 90f, 1536f));
    }

    private PixelSize GetTargetPixelSize()
    {
        var (lw, lh) = GetLogicalSize();
        float maxScale = Math.Clamp(MaxRenderScale, 0.5f, 3.0f);
        double scale = Math.Clamp(_renderScale, 1.0, maxScale);

        int pw = _layoutPixelSize.Width > 0
            ? Math.Min(_layoutPixelSize.Width, (int)Math.Ceiling(lw * maxScale))
            : (int)Math.Round(lw * scale, MidpointRounding.AwayFromZero);
        int ph = _layoutPixelSize.Height > 0
            ? Math.Min(_layoutPixelSize.Height, (int)Math.Ceiling(lh * maxScale))
            : (int)Math.Round(lh * scale, MidpointRounding.AwayFromZero);

        return new PixelSize(Math.Clamp(pw, 64, 2048), Math.Clamp(ph, 48, 1536));
    }

    private (float X, float Y) ToLocal(Point clientPos)
    {
        float lx = clientPos.X;
        float ly = clientPos.Y;
        if (_viewportRef.Current is { } el)
        {
            var rect = el.BoundingRect;
            if (!rect.IsFinite || rect.Width <= 0f) rect = el.GetBoundingClientRect();
            lx -= rect.Left;
            ly -= rect.Top;
        }
        return (lx, ly);
    }

    private static PointerButton MapPointerButton(PointerEvent e)
    {
        if (e.PointerType == PointerType.Touch) return PointerButton.Touch;
        if ((e.Button & PointerButtons.Right) != 0) return PointerButton.Right;
        if ((e.Button & PointerButtons.Middle) != 0) return PointerButton.Middle;
        return PointerButton.Left;
    }

    private static ControlModifiers MapModifiers(KeyModifiers mods)
    {
        var result = ControlModifiers.None;
        if ((mods & KeyModifiers.Shift) != 0) result |= ControlModifiers.Shift;
        if ((mods & KeyModifiers.Control) != 0) result |= ControlModifiers.Control;
        if ((mods & KeyModifiers.Alt) != 0) result |= ControlModifiers.Alt;
        if ((mods & KeyModifiers.Meta) != 0) result |= ControlModifiers.Meta;
        return result;
    }

    private void OnSurfaceDown(PointerEvent e)
    {
        var (lx, ly) = ToLocal(e.Position);
        var (lw, lh) = GetLogicalSize();
        if (Orbit is not null)
        {
            Orbit.ViewportWidth = lw;
            Orbit.ViewportHeight = lh;
        }

        _viewportRef.Current?.SetPointerCapture(e.PointerId);
        if ((e.Button & PointerButtons.Right) != 0)
        {
            e.PreventDefault();
        }

        _hasActivePointer = true;
        if (_primaryPointerId < 0)
        {
            _primaryPointerId = e.PointerId;
            _downButton = e.Button;
            _downX = lx;
            _downY = ly;
        }

        if (Orbit is { Enabled: true })
        {
            Orbit.PointerDown((int)e.PointerId, lx, ly, MapPointerButton(e), MapModifiers(e.Modifiers));
            RequestRender();
        }
    }

    private void OnSurfaceMove(PointerEvent e)
    {
        if (!_hasActivePointer || Orbit is not { Enabled: true }) return;
        var (lx, ly) = ToLocal(e.Position);
        Orbit.PointerMove((int)e.PointerId, lx, ly);
        RequestRender();
    }

    private void OnSurfaceUp(PointerEvent e)
    {
        _viewportRef.Current?.ReleasePointerCapture(e.PointerId);
        var (lx, ly) = ToLocal(e.Position);
        Orbit?.PointerUp((int)e.PointerId);

        if (e.PointerId == _primaryPointerId)
        {
            float dx = lx - _downX;
            float dy = ly - _downY;
            bool wasLeftClick = (_downButton & PointerButtons.Left) != 0 && (dx * dx + dy * dy <= 25f);
            _primaryPointerId = -1;
            _hasActivePointer = Orbit?.IsInteracting ?? false;

            if (wasLeftClick && OnPick is not null)
            {
                OnPick(Pick(lx, ly));
            }
        }
        else
        {
            _hasActivePointer = Orbit?.IsInteracting ?? false;
        }

        RequestRender();
    }

    private void OnSurfaceCancel(PointerEvent e)
    {
        _viewportRef.Current?.ReleasePointerCapture(e.PointerId);
        Orbit?.PointerCancel((int)e.PointerId);
        if (e.PointerId == _primaryPointerId)
        {
            _primaryPointerId = -1;
        }
        _hasActivePointer = Orbit?.IsInteracting ?? false;
        RequestRender();
    }

    private void OnSurfaceWheel(WheelEvent e)
    {
        if (Orbit is not { Enabled: true, EnableZoom: true }) return;
        e.PreventDefault();
        e.StopPropagation();
        var (lx, ly) = ToLocal(e.Position);
        var (lw, lh) = GetLogicalSize();
        Orbit.ViewportWidth = lw;
        Orbit.ViewportHeight = lh;
        Orbit.Wheel(e.DeltaY, lx, ly);
        RequestRender();
    }

    private void OnSurfaceKeyDown(KeyEvent e)
    {
        if (Orbit is not { Enabled: true }) return;
        ControlKey? key = e.Key switch
        {
            "ArrowLeft" => ControlKey.Left,
            "ArrowRight" => ControlKey.Right,
            "ArrowUp" => ControlKey.Up,
            "ArrowDown" => ControlKey.Down,
            _ => null,
        };
        if (key is null) return;
        e.PreventDefault();
        Orbit.KeyDown(key.Value, MapModifiers(e.Modifiers));
        RequestRender();
    }
}
