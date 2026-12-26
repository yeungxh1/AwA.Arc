using System;
using System.Runtime.InteropServices;
using AwAUI.Graphics;

namespace AwA.Arc.Graphics3D;

/// <summary>
/// Off-screen OpenGL context that needs no window: CGL (OpenGL 4.1 Core) on macOS,
/// EGL on Linux, and WGL / EGL on Windows. Used by <see cref="Viewport3D"/> to drive
/// the full GPU <see cref="Renderer"/> with zero-copy IOSurface presentation on macOS
/// or off-screen framebuffer readback on other backends.
/// </summary>
internal abstract class OffscreenGlContext : IDisposable
{
    public abstract Func<string, nint> GetProcAddress { get; }
    public abstract nint NativeContextHandle { get; }
    public abstract bool IsOpenGlEs { get; }

    public abstract void MakeCurrent();
    public abstract void Release();
    public abstract void Dispose();

    public static OffscreenGlContext? TryCreate(out string? error)
    {
        error = null;
        try
        {
            if (OperatingSystem.IsMacOS())
            {
                return CglOffscreenContext.TryCreate(out error);
            }

            if (OperatingSystem.IsLinux())
            {
                return EglOffscreenContext.TryCreate(out error);
            }

            if (OperatingSystem.IsWindows())
            {
                return EglOffscreenContext.TryCreate(out error);
            }

            error = "Off-screen OpenGL is not supported on this platform.";
            return null;
        }
        catch (Exception ex)
        {
            error = ex.Message;
            return null;
        }
    }
}

/// <summary>macOS CGL off-screen OpenGL 4.1 Core context.</summary>
internal sealed unsafe class CglOffscreenContext : OffscreenGlContext
{
    private const string OpenGlFramework = "/System/Library/Frameworks/OpenGL.framework/OpenGL";

    private const int KCglPfaColorSize = 8;
    private const int KCglPfaAlphaSize = 11;
    private const int KCglPfaDepthSize = 12;
    private const int KCglPfaAccelerated = 73;
    private const int KCglPfaAllowOfflineRenderers = 96;
    private const int KCglPfaOpenGlProfile = 99;
    private const int KCglOglpVersion32Core = 0x3200;

    private readonly nint _glLib;
    private nint _context;
    private nint _previous;
    private bool _disposed;

    private readonly delegate* unmanaged[Cdecl]<int*, nint*, int*, int> _cglChoosePixelFormat;
    private readonly delegate* unmanaged[Cdecl]<nint, int> _cglDestroyPixelFormat;
    private readonly delegate* unmanaged[Cdecl]<nint, nint, nint*, int> _cglCreateContext;
    private readonly delegate* unmanaged[Cdecl]<nint, int> _cglDestroyContext;
    private readonly delegate* unmanaged[Cdecl]<nint, int> _cglSetCurrentContext;
    private readonly delegate* unmanaged[Cdecl]<nint> _cglGetCurrentContext;

    private CglOffscreenContext(
        nint glLib,
        nint context,
        delegate* unmanaged[Cdecl]<int*, nint*, int*, int> choosePf,
        delegate* unmanaged[Cdecl]<nint, int> destroyPf,
        delegate* unmanaged[Cdecl]<nint, nint, nint*, int> createCtx,
        delegate* unmanaged[Cdecl]<nint, int> destroyCtx,
        delegate* unmanaged[Cdecl]<nint, int> setCurrent,
        delegate* unmanaged[Cdecl]<nint> getCurrent)
    {
        _glLib = glLib;
        _context = context;
        _cglChoosePixelFormat = choosePf;
        _cglDestroyPixelFormat = destroyPf;
        _cglCreateContext = createCtx;
        _cglDestroyContext = destroyCtx;
        _cglSetCurrentContext = setCurrent;
        _cglGetCurrentContext = getCurrent;
        GetProcAddress = name => NativeLibrary.TryGetExport(_glLib, name, out var addr) ? addr : 0;
    }

    public override Func<string, nint> GetProcAddress { get; }
    public override nint NativeContextHandle => _context;
    public override bool IsOpenGlEs => false;

    public static new CglOffscreenContext? TryCreate(out string? error)
    {
        error = null;
        if (!NativeLibrary.TryLoad(OpenGlFramework, out var glLib))
        {
            error = "Failed to load macOS OpenGL.framework.";
            return null;
        }

        if (!NativeLibrary.TryGetExport(glLib, "CGLChoosePixelFormat", out var pChoose)
            || !NativeLibrary.TryGetExport(glLib, "CGLDestroyPixelFormat", out var pDestroyPf)
            || !NativeLibrary.TryGetExport(glLib, "CGLCreateContext", out var pCreate)
            || !NativeLibrary.TryGetExport(glLib, "CGLDestroyContext", out var pDestroyCtx)
            || !NativeLibrary.TryGetExport(glLib, "CGLSetCurrentContext", out var pSetCurrent)
            || !NativeLibrary.TryGetExport(glLib, "CGLGetCurrentContext", out var pGetCurrent))
        {
            error = "Missing CGL entry points in OpenGL.framework.";
            return null;
        }

        var choosePf = (delegate* unmanaged[Cdecl]<int*, nint*, int*, int>)pChoose;
        var destroyPf = (delegate* unmanaged[Cdecl]<nint, int>)pDestroyPf;
        var createCtx = (delegate* unmanaged[Cdecl]<nint, nint, nint*, int>)pCreate;
        var destroyCtx = (delegate* unmanaged[Cdecl]<nint, int>)pDestroyCtx;
        var setCurrent = (delegate* unmanaged[Cdecl]<nint, int>)pSetCurrent;
        var getCurrent = (delegate* unmanaged[Cdecl]<nint>)pGetCurrent;

        nint pixelFormat = 0;
        int numScreens = 0;
        int* accelAttrs = stackalloc int[]
        {
            KCglPfaOpenGlProfile, KCglOglpVersion32Core,
            KCglPfaColorSize, 24,
            KCglPfaAlphaSize, 8,
            KCglPfaDepthSize, 24,
            KCglPfaAccelerated,
            KCglPfaAllowOfflineRenderers,
            0,
        };

        int err = choosePf(accelAttrs, &pixelFormat, &numScreens);
        if (err != 0 || pixelFormat == 0)
        {
            // Retry without hardware acceleration requirement (e.g. headless / VM software OpenGL).
            int* fallbackAttrs = stackalloc int[]
            {
                KCglPfaOpenGlProfile, KCglOglpVersion32Core,
                KCglPfaColorSize, 24,
                KCglPfaAlphaSize, 8,
                KCglPfaDepthSize, 24,
                0,
            };
            err = choosePf(fallbackAttrs, &pixelFormat, &numScreens);
        }

        if (err != 0 || pixelFormat == 0)
        {
            error = $"CGLChoosePixelFormat failed with error {err}.";
            return null;
        }

        nint ctx = 0;
        err = createCtx(pixelFormat, 0, &ctx);
        destroyPf(pixelFormat);
        if (err != 0 || ctx == 0)
        {
            error = $"CGLCreateContext failed with error {err}.";
            return null;
        }

        return new CglOffscreenContext(glLib, ctx, choosePf, destroyPf, createCtx, destroyCtx, setCurrent, getCurrent);
    }

    public override void MakeCurrent()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        _previous = _cglGetCurrentContext();
        if (_previous != _context)
        {
            _cglSetCurrentContext(_context);
        }
    }

    public override void Release()
    {
        if (_disposed) return;
        if (_previous != _context)
        {
            _cglSetCurrentContext(_previous);
        }
        _previous = 0;
    }

    public override void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        if (_context != 0)
        {
            if (_cglGetCurrentContext() == _context)
            {
                _cglSetCurrentContext(0);
            }
            _cglDestroyContext(_context);
            _context = 0;
        }
    }
}

/// <summary>EGL pbuffer off-screen OpenGL / OpenGL ES 3.0 context for Linux and Windows (ANGLE).</summary>
internal sealed unsafe class EglOffscreenContext : OffscreenGlContext
{
    private const int EglSuccess = 0x3000;
    private const int EglBufferSize = 0x3020;
    private const int EglAlphaSize = 0x3021;
    private const int EglBlueSize = 0x3022;
    private const int EglGreenSize = 0x3023;
    private const int EglRedSize = 0x3024;
    private const int EglDepthSize = 0x3025;
    private const int EglSurfaceType = 0x3033;
    private const int EglPbufferBit = 0x0001;
    private const int EglNone = 0x3038;
    private const int EglRenderableType = 0x3040;
    private const int EglOpenglEs3Bit = 0x0040;
    private const int EglOpenglBit = 0x0008;
    private const int EglOpenglEsApi = 0x30A0;
    private const int EglOpenglApi = 0x30A2;
    private const int EglContextMajorVersion = 0x3098;
    private const int EglContextMinorVersion = 0x30FB;
    private const int EglWidth = 0x3057;
    private const int EglHeight = 0x3056;
    private const int EglDraw = 0x3059;
    private const int EglRead = 0x305A;

    private readonly nint _eglLib;
    private readonly nint _glLib;
    private nint _display;
    private nint _surface;
    private nint _context;
    private nint _prevDisplay;
    private nint _prevDraw;
    private nint _prevRead;
    private nint _prevContext;
    private bool _disposed;

    private readonly delegate* unmanaged[Cdecl]<nint, nint, nint, nint, int> _eglMakeCurrent;
    private readonly delegate* unmanaged[Cdecl]<nint> _eglGetCurrentDisplay;
    private readonly delegate* unmanaged[Cdecl]<nint> _eglGetCurrentContext;
    private readonly delegate* unmanaged[Cdecl]<int, nint> _eglGetCurrentSurface;
    private readonly delegate* unmanaged[Cdecl]<nint, nint, int> _eglDestroySurface;
    private readonly delegate* unmanaged[Cdecl]<nint, nint, int> _eglDestroyContext;
    private readonly delegate* unmanaged[Cdecl]<nint, int> _eglTerminate;
    private readonly delegate* unmanaged[Cdecl]<byte*, nint> _eglGetProcAddress;

    private EglOffscreenContext(
        nint eglLib,
        nint glLib,
        nint display,
        nint surface,
        nint context,
        bool isEs,
        delegate* unmanaged[Cdecl]<nint, nint, nint, nint, int> makeCurrent,
        delegate* unmanaged[Cdecl]<nint> getCurDisplay,
        delegate* unmanaged[Cdecl]<nint> getCurContext,
        delegate* unmanaged[Cdecl]<int, nint> getCurSurface,
        delegate* unmanaged[Cdecl]<nint, nint, int> destroySurface,
        delegate* unmanaged[Cdecl]<nint, nint, int> destroyContext,
        delegate* unmanaged[Cdecl]<nint, int> terminate,
        delegate* unmanaged[Cdecl]<byte*, nint> getProc)
    {
        _eglLib = eglLib;
        _glLib = glLib;
        _display = display;
        _surface = surface;
        _context = context;
        IsOpenGlEs = isEs;
        _eglMakeCurrent = makeCurrent;
        _eglGetCurrentDisplay = getCurDisplay;
        _eglGetCurrentContext = getCurContext;
        _eglGetCurrentSurface = getCurSurface;
        _eglDestroySurface = destroySurface;
        _eglDestroyContext = destroyContext;
        _eglTerminate = terminate;
        _eglGetProcAddress = getProc;

        GetProcAddress = name =>
        {
            if (_glLib != 0 && NativeLibrary.TryGetExport(_glLib, name, out var sym))
            {
                return sym;
            }
            var utf8 = System.Text.Encoding.UTF8.GetBytes(name + "\0");
            fixed (byte* p = utf8)
            {
                return _eglGetProcAddress(p);
            }
        };
    }

    public override Func<string, nint> GetProcAddress { get; }
    public override nint NativeContextHandle => _context;
    public override bool IsOpenGlEs { get; }

    public static new EglOffscreenContext? TryCreate(out string? error)
    {
        error = null;
        string[] eglCandidates = OperatingSystem.IsWindows()
            ? ["libEGL.dll", "EGL.dll"]
            : ["libEGL.so.1", "libEGL.so"];
        nint eglLib = 0;
        foreach (var name in eglCandidates)
        {
            if (NativeLibrary.TryLoad(name, out eglLib)) break;
        }
        if (eglLib == 0)
        {
            error = "EGL library could not be loaded.";
            return null;
        }

        if (!NativeLibrary.TryGetExport(eglLib, "eglGetDisplay", out var pGetDisplay)
            || !NativeLibrary.TryGetExport(eglLib, "eglInitialize", out var pInit)
            || !NativeLibrary.TryGetExport(eglLib, "eglChooseConfig", out var pChooseConfig)
            || !NativeLibrary.TryGetExport(eglLib, "eglBindAPI", out var pBindApi)
            || !NativeLibrary.TryGetExport(eglLib, "eglCreatePbufferSurface", out var pCreatePbuf)
            || !NativeLibrary.TryGetExport(eglLib, "eglCreateContext", out var pCreateCtx)
            || !NativeLibrary.TryGetExport(eglLib, "eglMakeCurrent", out var pMakeCurrent)
            || !NativeLibrary.TryGetExport(eglLib, "eglGetCurrentDisplay", out var pGetCurDisp)
            || !NativeLibrary.TryGetExport(eglLib, "eglGetCurrentContext", out var pGetCurCtx)
            || !NativeLibrary.TryGetExport(eglLib, "eglGetCurrentSurface", out var pGetCurSurf)
            || !NativeLibrary.TryGetExport(eglLib, "eglDestroySurface", out var pDestroySurf)
            || !NativeLibrary.TryGetExport(eglLib, "eglDestroyContext", out var pDestroyCtx)
            || !NativeLibrary.TryGetExport(eglLib, "eglTerminate", out var pTerminate)
            || !NativeLibrary.TryGetExport(eglLib, "eglGetProcAddress", out var pGetProc))
        {
            error = "Missing EGL entry points.";
            return null;
        }

        var getDisplay = (delegate* unmanaged[Cdecl]<nint, nint>)pGetDisplay;
        var init = (delegate* unmanaged[Cdecl]<nint, int*, int*, int>)pInit;
        var chooseConfig = (delegate* unmanaged[Cdecl]<nint, int*, nint*, int, int*, int>)pChooseConfig;
        var bindApi = (delegate* unmanaged[Cdecl]<int, int>)pBindApi;
        var createPbuf = (delegate* unmanaged[Cdecl]<nint, nint, int*, nint>)pCreatePbuf;
        var createCtx = (delegate* unmanaged[Cdecl]<nint, nint, nint, int*, nint>)pCreateCtx;
        var makeCurrent = (delegate* unmanaged[Cdecl]<nint, nint, nint, nint, int>)pMakeCurrent;
        var getCurDisp = (delegate* unmanaged[Cdecl]<nint>)pGetCurDisp;
        var getCurCtx = (delegate* unmanaged[Cdecl]<nint>)pGetCurCtx;
        var getCurSurf = (delegate* unmanaged[Cdecl]<int, nint>)pGetCurSurf;
        var destroySurf = (delegate* unmanaged[Cdecl]<nint, nint, int>)pDestroySurf;
        var destroyCtx = (delegate* unmanaged[Cdecl]<nint, nint, int>)pDestroyCtx;
        var terminate = (delegate* unmanaged[Cdecl]<nint, int>)pTerminate;
        var getProc = (delegate* unmanaged[Cdecl]<byte*, nint>)pGetProc;

        nint display = getDisplay(0);
        if (display == 0)
        {
            error = "eglGetDisplay(EGL_DEFAULT_DISPLAY) returned null.";
            return null;
        }

        int major = 0, minor = 0;
        if (init(display, &major, &minor) == 0)
        {
            error = "eglInitialize failed.";
            return null;
        }

        // Prefer OpenGL ES 3.0 on Windows/ANGLE, desktop OpenGL 3.3 or ES 3.0 on Linux.
        bool isEs = true;
        int* cfgAttribs = stackalloc int[]
        {
            EglSurfaceType, EglPbufferBit,
            EglRenderableType, EglOpenglEs3Bit,
            EglRedSize, 8,
            EglGreenSize, 8,
            EglBlueSize, 8,
            EglAlphaSize, 8,
            EglDepthSize, 24,
            EglNone,
        };
        nint config = 0;
        int numConfigs = 0;
        if (chooseConfig(display, cfgAttribs, &config, 1, &numConfigs) == 0 || numConfigs == 0)
        {
            isEs = false;
            int* glCfgAttribs = stackalloc int[]
            {
                EglSurfaceType, EglPbufferBit,
                EglRenderableType, EglOpenglBit,
                EglRedSize, 8,
                EglGreenSize, 8,
                EglBlueSize, 8,
                EglAlphaSize, 8,
                EglDepthSize, 24,
                EglNone,
            };
            if (chooseConfig(display, glCfgAttribs, &config, 1, &numConfigs) == 0 || numConfigs == 0)
            {
                terminate(display);
                error = "eglChooseConfig found no compatible pbuffer config.";
                return null;
            }
        }

        bindApi(isEs ? EglOpenglEsApi : EglOpenglApi);

        int* pbufAttribs = stackalloc int[] { EglWidth, 1, EglHeight, 1, EglNone };
        nint surface = createPbuf(display, config, pbufAttribs);
        if (surface == 0)
        {
            terminate(display);
            error = "eglCreatePbufferSurface failed.";
            return null;
        }

        int* ctxAttribs = stackalloc int[]
        {
            EglContextMajorVersion, 3,
            EglContextMinorVersion, isEs ? 0 : 3,
            EglNone,
        };
        nint context = createCtx(display, config, 0, ctxAttribs);
        if (context == 0)
        {
            destroySurf(display, surface);
            terminate(display);
            error = "eglCreateContext failed.";
            return null;
        }

        nint glLib = 0;
        string[] glCandidates = isEs
            ? (OperatingSystem.IsWindows() ? ["libGLESv2.dll"] : ["libGLESv2.so.2", "libGLESv2.so"])
            : (OperatingSystem.IsWindows() ? ["opengl32.dll"] : ["libGL.so.1", "libGL.so"]);
        foreach (var name in glCandidates)
        {
            if (NativeLibrary.TryLoad(name, out glLib)) break;
        }

        return new EglOffscreenContext(
            eglLib, glLib, display, surface, context, isEs,
            makeCurrent, getCurDisp, getCurCtx, getCurSurf, destroySurf, destroyCtx, terminate, getProc);
    }

    public override void MakeCurrent()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        _prevDisplay = _eglGetCurrentDisplay();
        _prevDraw = _eglGetCurrentSurface(EglDraw);
        _prevRead = _eglGetCurrentSurface(EglRead);
        _prevContext = _eglGetCurrentContext();
        if (_prevContext != _context)
        {
            _eglMakeCurrent(_display, _surface, _surface, _context);
        }
    }

    public override void Release()
    {
        if (_disposed) return;
        if (_prevContext != _context)
        {
            if (_prevDisplay != 0 && _prevContext != 0)
            {
                _eglMakeCurrent(_prevDisplay, _prevDraw, _prevRead, _prevContext);
            }
            else
            {
                _eglMakeCurrent(_display, 0, 0, 0);
            }
        }
        _prevDisplay = 0;
        _prevDraw = 0;
        _prevRead = 0;
        _prevContext = 0;
    }

    public override void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        if (_display != 0)
        {
            if (_eglGetCurrentContext() == _context)
            {
                _eglMakeCurrent(_display, 0, 0, 0);
            }
            if (_context != 0) _eglDestroyContext(_display, _context);
            if (_surface != 0) _eglDestroySurface(_display, _surface);
            _eglTerminate(_display);
            _context = 0;
            _surface = 0;
            _display = 0;
        }
    }
}

/// <summary>
/// Off-screen RGBA8 + Depth24Stencil8 OpenGL framebuffer used when reading back GPU-rendered
/// frames into an AwAUI <see cref="Bitmap"/> (software UI renderer or non-IOSurface platforms).
/// </summary>
internal sealed unsafe class OffscreenGlFramebuffer : IDisposable
{
    private const int GlFramebuffer = 0x8D40;
    private const int GlRenderbuffer = 0x8D41;
    private const int GlColorAttachment0 = 0x8CE0;
    private const int GlDepthStencilAttachment = 0x821A;
    private const int GlFramebufferComplete = 0x8CD5;
    private const int GlTexture2D = 0x0DE1;
    private const int GlRgba8 = 0x8058;
    private const int GlRgba = 0x1908;
    private const int GlUnsignedByte = 0x1401;
    private const int GlDepth24Stencil8 = 0x88F0;
    private const int GlTextureMinFilter = 0x2801;
    private const int GlTextureMagFilter = 0x2800;
    private const int GlLinear = 0x2601;
    private const int GlPackAlignment = 0x0D05;
    private const int GlFrontAndBack = 0x0408;
    private const int GlLine = 0x1B01;
    private const int GlFill = 0x1B02;

    private readonly delegate* unmanaged[Cdecl]<int, uint*, void> _genFramebuffers;
    private readonly delegate* unmanaged[Cdecl]<int, uint*, void> _deleteFramebuffers;
    private readonly delegate* unmanaged[Cdecl]<int, uint, void> _bindFramebuffer;
    private readonly delegate* unmanaged[Cdecl]<int, int, int, uint, int, void> _framebufferTexture2D;
    private readonly delegate* unmanaged[Cdecl]<int, int, int, uint, void> _framebufferRenderbuffer;
    private readonly delegate* unmanaged[Cdecl]<int, int> _checkFramebufferStatus;
    private readonly delegate* unmanaged[Cdecl]<int, uint*, void> _genTextures;
    private readonly delegate* unmanaged[Cdecl]<int, uint*, void> _deleteTextures;
    private readonly delegate* unmanaged[Cdecl]<int, uint, void> _bindTexture;
    private readonly delegate* unmanaged[Cdecl]<int, int, int, int, int, int, int, int, void*, void> _texImage2D;
    private readonly delegate* unmanaged[Cdecl]<int, int, int, void> _texParameteri;
    private readonly delegate* unmanaged[Cdecl]<int, uint*, void> _genRenderbuffers;
    private readonly delegate* unmanaged[Cdecl]<int, uint*, void> _deleteRenderbuffers;
    private readonly delegate* unmanaged[Cdecl]<int, uint, void> _bindRenderbuffer;
    private readonly delegate* unmanaged[Cdecl]<int, int, int, int, void> _renderbufferStorage;
    private readonly delegate* unmanaged[Cdecl]<int, int, int, int, int, int, void*, void> _readPixels;
    private readonly delegate* unmanaged[Cdecl]<int, int, void> _pixelStorei;
    private readonly delegate* unmanaged[Cdecl]<void> _finish;
    private readonly delegate* unmanaged[Cdecl]<int, int, void> _polygonMode;

    private uint _fbo;
    private uint _colorTex;
    private uint _depthRb;
    [ThreadStatic]
    private static byte[]? t_readBuffer;
    private bool _disposed;

    public uint FboId => _fbo;
    public int Width { get; private set; }
    public int Height { get; private set; }

    public OffscreenGlFramebuffer(Func<string, nint> getProc)
    {
        _genFramebuffers = (delegate* unmanaged[Cdecl]<int, uint*, void>)Req(getProc, "glGenFramebuffers");
        _deleteFramebuffers = (delegate* unmanaged[Cdecl]<int, uint*, void>)Req(getProc, "glDeleteFramebuffers");
        _bindFramebuffer = (delegate* unmanaged[Cdecl]<int, uint, void>)Req(getProc, "glBindFramebuffer");
        _framebufferTexture2D = (delegate* unmanaged[Cdecl]<int, int, int, uint, int, void>)Req(getProc, "glFramebufferTexture2D");
        _framebufferRenderbuffer = (delegate* unmanaged[Cdecl]<int, int, int, uint, void>)Req(getProc, "glFramebufferRenderbuffer");
        _checkFramebufferStatus = (delegate* unmanaged[Cdecl]<int, int>)Req(getProc, "glCheckFramebufferStatus");
        _genTextures = (delegate* unmanaged[Cdecl]<int, uint*, void>)Req(getProc, "glGenTextures");
        _deleteTextures = (delegate* unmanaged[Cdecl]<int, uint*, void>)Req(getProc, "glDeleteTextures");
        _bindTexture = (delegate* unmanaged[Cdecl]<int, uint, void>)Req(getProc, "glBindTexture");
        _texImage2D = (delegate* unmanaged[Cdecl]<int, int, int, int, int, int, int, int, void*, void>)Req(getProc, "glTexImage2D");
        _texParameteri = (delegate* unmanaged[Cdecl]<int, int, int, void>)Req(getProc, "glTexParameteri");
        _genRenderbuffers = (delegate* unmanaged[Cdecl]<int, uint*, void>)Req(getProc, "glGenRenderbuffers");
        _deleteRenderbuffers = (delegate* unmanaged[Cdecl]<int, uint*, void>)Req(getProc, "glDeleteRenderbuffers");
        _bindRenderbuffer = (delegate* unmanaged[Cdecl]<int, uint, void>)Req(getProc, "glBindRenderbuffer");
        _renderbufferStorage = (delegate* unmanaged[Cdecl]<int, int, int, int, void>)Req(getProc, "glRenderbufferStorage");
        _readPixels = (delegate* unmanaged[Cdecl]<int, int, int, int, int, int, void*, void>)Req(getProc, "glReadPixels");
        _pixelStorei = (delegate* unmanaged[Cdecl]<int, int, void>)Req(getProc, "glPixelStorei");
        _finish = (delegate* unmanaged[Cdecl]<void>)Req(getProc, "glFinish");
        _polygonMode = (delegate* unmanaged[Cdecl]<int, int, void>)getProc("glPolygonMode");

        uint fbo = 0, tex = 0, rb = 0;
        _genFramebuffers(1, &fbo);
        _genTextures(1, &tex);
        _genRenderbuffers(1, &rb);
        _fbo = fbo;
        _colorTex = tex;
        _depthRb = rb;
    }

    public void SetWireframe(bool wireframe)
    {
        if (_polygonMode is not null)
        {
            _polygonMode(GlFrontAndBack, wireframe ? GlLine : GlFill);
        }
    }

    public void Resize(int width, int height)
    {
        width = Math.Max(1, width);
        height = Math.Max(1, height);
        if (Width == width && Height == height) return;

        _bindTexture(GlTexture2D, _colorTex);
        _texImage2D(GlTexture2D, 0, GlRgba8, width, height, 0, GlRgba, GlUnsignedByte, null);
        _texParameteri(GlTexture2D, GlTextureMinFilter, GlLinear);
        _texParameteri(GlTexture2D, GlTextureMagFilter, GlLinear);

        _bindRenderbuffer(GlRenderbuffer, _depthRb);
        _renderbufferStorage(GlRenderbuffer, GlDepth24Stencil8, width, height);

        _bindFramebuffer(GlFramebuffer, _fbo);
        _framebufferTexture2D(GlFramebuffer, GlColorAttachment0, GlTexture2D, _colorTex, 0);
        _framebufferRenderbuffer(GlFramebuffer, GlDepthStencilAttachment, GlRenderbuffer, _depthRb);

        int status = _checkFramebufferStatus(GlFramebuffer);
        if (status != GlFramebufferComplete)
        {
            throw new InvalidOperationException($"Off-screen OpenGL framebuffer incomplete (0x{status:X}).");
        }

        Width = width;
        Height = height;
    }

    public void ReadInto(Bitmap target)
    {
        int w = Width;
        int h = Height;
        if (w <= 0 || h <= 0 || target.Width != w || target.Height != h) return;

        int byteCount = w * h * 4;
        var readBuffer = t_readBuffer;
        if (readBuffer is null || readBuffer.Length < byteCount)
        {
            readBuffer = new byte[byteCount];
            if (byteCount <= 16 * 1024 * 1024)
            {
                t_readBuffer = readBuffer;
            }
        }

        _finish();
        _bindFramebuffer(GlFramebuffer, _fbo);
        _pixelStorei(GlPackAlignment, 1);
        fixed (byte* p = readBuffer)
        {
            _readPixels(0, 0, w, h, GlRgba, GlUnsignedByte, p);
        }

        int rowBytes = w * 4;
        bool swapRb = target.Format == PixelFormat.Bgra8888;
        for (int y = 0; y < h; y++)
        {
            // Flip OpenGL bottom-left rows into AwAUI top-left Bitmap rows.
            var src = readBuffer.AsSpan((h - 1 - y) * rowBytes, rowBytes);
            var dst = target.GetRow(y);
            if (!swapRb)
            {
                src.CopyTo(dst);
            }
            else
            {
                for (int i = 0; i < rowBytes; i += 4)
                {
                    dst[i] = src[i + 2];
                    dst[i + 1] = src[i + 1];
                    dst[i + 2] = src[i];
                    dst[i + 3] = src[i + 3];
                }
            }
        }

        target.Invalidate();
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        uint fbo = _fbo, tex = _colorTex, rb = _depthRb;
        _fbo = 0;
        _colorTex = 0;
        _depthRb = 0;
        if (fbo != 0) _deleteFramebuffers(1, &fbo);
        if (tex != 0) _deleteTextures(1, &tex);
        if (rb != 0) _deleteRenderbuffers(1, &rb);
    }

    private static nint Req(Func<string, nint> getProc, string name)
    {
        var p = getProc(name);
        if (p == 0) throw new EntryPointNotFoundException($"OpenGL function '{name}' not found.");
        return p;
    }
}
