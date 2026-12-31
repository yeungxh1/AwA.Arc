using AwA.Arc.Gallery.Shell;
using AwAUI;
using AwAUI.Platform;
using AwAUI.UI;

namespace AwA.Arc.Gallery;

/// <summary>
/// Cross-platform entry point for the AwA.Arc component gallery (modeled 1:1 on ArcGallery).
/// Extension package stylesheets are registered lazily on demand when a page from that package is opened,
/// keeping startup instant and avoiding redundant CSS cascade overhead.
/// </summary>
public sealed class ArcGalleryApp : Application
{
    private GalleryShell? _shell;

    public ArcGalleryApp(string? initialPage = null, bool dark = false)
    {
        InitialPage = initialPage;
        Dark = dark;
    }

    public ArcGalleryApp() : this(null, false)
    {
    }

    public string? InitialPage { get; }
    public bool Dark { get; }

    public override void Initialize()
    {
        ArcBundleControls.Register();
        ArcControls.Register();
#if !ARC_BUNDLE_CORE && !ARC_BUNDLE_AI && !ARC_BUNDLE_BLOCKS && !ARC_BUNDLE_STUDIO && !ARC_BUNDLE_OFFICE
        ArcHighlighting.Enable();
#endif
        ArcTheme.Register();
        GalleryTailwind.Register();
    }

    public void RestorePage(string? page) => _shell?.RestorePage(page);

    protected override Node CreateMainView() => _shell = new GalleryShell
    {
        InitialPage = InitialPage,
        InitialDark = Dark,
    };

    protected override void ConfigureMainWindow(WindowOptions options)
    {
        options.Title = "AwA.Arc — Component Gallery";
        options.Size = new Size(1380, 880);
    }
}
