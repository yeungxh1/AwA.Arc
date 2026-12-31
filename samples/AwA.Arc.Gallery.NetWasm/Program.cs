using System;
using System.Runtime.InteropServices.JavaScript;
using System.Threading.Tasks;
using AwA.Arc.Fonts;
using AwA.Arc.Gallery.Catalog;
using AwA.Arc.Gallery.Docs;
using AwA.Arc.Gallery.NetWasm.Bridge;
using AwAUI.Browser;
using AwAUI.Browser.Interop;
using AwAUI.Graphics;
using AwAUI.Render;
using AwAUI.Rhi.WebGL;
using AwAUI.Text;
using AwAUI.UI;

namespace AwA.Arc.Gallery.NetWasm;

/// <summary>
/// NetWasm 页面模块入口：由 <c>main.mjs</c> 调用 <see cref="Start"/> 挂载 <see cref="ArcGalleryApp"/>，
/// 页面关闭时调用 <see cref="Stop"/> 释放渲染后端与窗口会话。
/// </summary>
public static partial class Program
{
    const string CjkFontAssetPath = "Assets/Fonts/NotoSansSC-Subset.otf";
    static readonly string[] SansGenericFamilies = ["sans-serif", "system-ui", "ui-sans-serif", "serif"];
    static readonly string[] MonoGenericFamilies = ["monospace", "ui-monospace"];

    static IDisposable? s_session;
    static ArcGalleryApp? s_gallery;
    static BrowserWindow? s_window;
    static RenderBackend? s_backend;
    static BrowserVsyncClock? s_clock;
    static FontCollection? s_fonts;
    static Task? s_cjkFontTask;
    static UIHost? s_host;

    [JSExport("onClockRaf")]
    public static void OnClockRaf() => BrowserVsyncClock.DispatchRaf();

    [JSExport("onClockTimer")]
    public static void OnClockTimer(int id) => BrowserVsyncClock.DispatchTimer(id);

    [JSExport("start")]
    public static async Task Start()
    {
        NetWasmHeap.EnsureSynced();
        GalleryAssets.NetworkLoader = static url => BrowserInterop.FetchAssetBytes(url);
        GalleryBundleRouter.SwitchBundleHandler = static (bundle, slug, isDark) =>
        {
            BrowserInterop.SwitchBundle(bundle, slug, isDark);
            return true;
        };
        GalleryBundleRouter.PushPathHandler = static path => BrowserInterop.PushRoutePath(path);

        string search = BrowserInterop.GetLocationSearch();
        string pathname = BrowserInterop.GetLocationPathname();
        bool useWebGL = search.IndexOf("renderer=software", StringComparison.OrdinalIgnoreCase) < 0
            && search.IndexOf("renderer=canvas", StringComparison.OrdinalIgnoreCase) < 0;
        bool dark = search.IndexOf("dark=1", StringComparison.OrdinalIgnoreCase) >= 0
            || search.IndexOf("theme=dark", StringComparison.OrdinalIgnoreCase) >= 0;
        string? page = ResolvePageFromPath(pathname) ?? QueryParam(search, "page");

        // The preflight index may be stale or unavailable. Check the managed routing
        // table before mounting the placeholder in the wrong bundle.
        if (page is not null && GalleryBundleRouter.TrySwitchForSlug(page, dark))
        {
            return;
        }

        var textEngine = CreateTextEngine();
        GalleryDocs.LanguageFontLoader = EnsureLocaleFontAsync;
        GalleryDocs.LanguageSaver = static language => BrowserInterop.SaveLanguage(language);
        string language = GalleryDocLanguages.Normalize(BrowserInterop.GetSavedLanguage());
        GalleryDocs.CurrentLanguage.Value = language;
        Task languageFont = GalleryDocs.EnsureLanguageFontAsync(language);
        GalleryDocs.PrepareForNavigation(page);
        var platform = await BrowserPlatform.CreateAsync().ConfigureAwait(true);
        var window = s_window = platform.AttachCanvas("app", new BrowserWindowOptions
        {
            WebGL = useWebGL,
            // 浏览器已按 vsync 合并 pointermove；展开 getCoalescedEvents() 会在高刷鼠/触控板上每帧触发 3-6 次冗余 HitTest 与状态更新。
            UseCoalescedEvents = false,
        });
        s_backend = useWebGL
            ? await WebGLRenderer.CreateAsync(window.Handle, preferGpu: true).ConfigureAwait(true)
            : new SoftwareRenderBackend();

        // The loading overlay is still up: wait for the font rather than show a page of empty boxes first.
        await languageFont.ConfigureAwait(true);

        s_clock?.Dispose();
        s_clock = new BrowserVsyncClock();
        var clock = s_clock;

        var lifetime = new SingleViewApplicationLifetime(window, platform, s_backend, textEngine)
        {
            HostConfiguring = host =>
            {
                host.Root.Clock = clock;
                s_host = host;
            },
        };
        s_gallery = new ArcGalleryApp(page, dark);
        s_session = lifetime.Attach(s_gallery, Array.Empty<string>());
    }

    [JSExport("restoreRoute")]
    public static void RestoreRoute()
    {
        string? page = ResolvePageFromPath(BrowserInterop.GetLocationPathname())
            ?? QueryParam(BrowserInterop.GetLocationSearch(), "page");
        s_gallery?.RestorePage(page);
    }

    [JSExport("stop")]
    public static void Stop()
    {
        try
        {
            s_clock?.Dispose();
            s_session?.Dispose();
            s_backend?.Dispose();
            // Disposing the attached lifetime releases UIHost. The canvas window
            // is owned by this entry point and has a separate lifetime.
            s_window?.Close();
        }
        finally
        {
            s_clock = null;
            s_session = null;
            s_gallery = null;
            s_window = null;
            s_host = null;
            s_backend = null;
            s_fonts = null;
            s_cjkFontTask = null;
        }
    }

    static string? ResolvePageFromPath(string pathname)
    {
        if (string.IsNullOrWhiteSpace(pathname)) return null;
        string trimmed = pathname.Trim('/');
        if (trimmed.StartsWith("arc/", StringComparison.OrdinalIgnoreCase))
        {
            trimmed = trimmed[4..];
        }
        else if (string.Equals(trimmed, "arc", StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }
        if (string.IsNullOrEmpty(trimmed)) return null;

        string[] parts = trimmed.Split('/', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length == 1)
        {
            return parts[0];
        }
        if (parts.Length >= 2)
        {
            // /arc/{bundle}/{slug} or /arc/docs/{slug}
            return parts[1];
        }
        return null;
    }

    static string? QueryParam(string search, string key)
    {
        if (string.IsNullOrEmpty(search)) return null;
        string trimmed = search[0] == '?' ? search[1..] : search;
        foreach (string part in trimmed.Split('&', StringSplitOptions.RemoveEmptyEntries))
        {
            int eq = part.IndexOf('=');
            if (eq <= 0) continue;
            if (string.Equals(part[..eq], key, StringComparison.OrdinalIgnoreCase))
            {
                return Uri.UnescapeDataString(part[(eq + 1)..]);
            }
        }
        return null;
    }

    static TextEngine CreateTextEngine()
    {
        ArcFontAsset.SharedLoader = BrowserInterop.TakeFont;
        var fonts = new FontCollection();
        foreach (var asset in ArcFonts.Geist.Assets)
        {
            fonts.Register(asset.GetBytes());
        }
        foreach (var asset in ArcFonts.GeistMono.Assets)
        {
            fonts.Register(asset.GetBytes());
        }
        fonts.Register(BrowserInterop.TakeFont("NotoSans-Regular.ttf"));

        foreach (string family in SansGenericFamilies)
            fonts.SetGenericFamily(family, "Geist");
        foreach (string family in MonoGenericFamilies)
            fonts.SetGenericFamily(family, "Geist Mono");
        s_fonts = fonts;
        s_cjkFontTask = null;
        return new DefaultTextEngine(fonts);
    }

    static Task EnsureLocaleFontAsync(string language)
    {
        if (!string.Equals(language, GalleryDocLanguages.ZhCn, StringComparison.OrdinalIgnoreCase))
        {
            return Task.CompletedTask;
        }
        return s_cjkFontTask ??= LoadCjkFontOnceAsync();
    }

    static async Task LoadCjkFontOnceAsync()
    {
        try
        {
            byte[] bytes = await GalleryAssets.LoadBytesAsync(CjkFontAssetPath);
            if (bytes.Length > 0 && s_fonts is { } fonts)
            {
                fonts.Register(bytes);
                // Text already on screen was shaped without this font and would stay as empty boxes.
                s_host?.Pipeline.InvalidateTextLayout();
                GalleryDocs.FontVersion.Value = GalleryDocs.FontVersion.Peek() + 1;
                s_host?.RequestFrame();
            }
        }
        catch
        {
            // Allow retry on next switch if the network request failed transiently.
            s_cjkFontTask = null;
        }
    }
}
