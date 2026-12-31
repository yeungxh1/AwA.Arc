using System;
using AwA.Arc.Gallery.Catalog;
using AwA.Arc.Gallery.Docs;
using AwAUI.UI;

namespace AwA.Arc.Gallery.Shell;

/// <summary>
/// Root shell replicating ArcGallery's exact layout:
/// GalleryTopBar over either full-width Home / Components Atlas views, or the 280px GallerySidebar
/// beside GalleryPageView (with its sticky right "On this page" TOC), plus global ToastStack.
/// </summary>
public sealed partial class GalleryShell : Component
{
    private readonly State<GalleryRoute?> _route = new(null);
    private readonly State<bool> _navigationOpen = new(false);
    private readonly ToastStore _toasts = new();
    private readonly Action<GalleryRoute> _onNavigate;
    private readonly Action<GalleryEntry> _onSelectEntry;
    private readonly Action _onFocusSearch;

    // The label and count already form the button's accessible name. They are
    // presentation inside that control and should be read only once.
    internal static AwAUI.UI.Text ButtonText(string value, string? classes = null)
    {
        var text = new AwAUI.UI.Text(value) { Class = classes };
        text.Attributes["role"] = "presentation";
        return text;
    }

    public GalleryShell()
    {
        _onNavigate = Navigate;
        _onSelectEntry = selected => Navigate(selected.IsDoc
            ? GalleryRoute.ForDoc(selected.Slug)
            : GalleryRoute.ForComponent(selected.Slug));
        _onFocusSearch = () =>
        {
            if ((_route.Peek() ?? ResolvePage(InitialPage)).Kind is GalleryRouteKind.Home or GalleryRouteKind.ComponentsIndex)
            {
                Navigate(GalleryRoute.ForComponent("button"));
            }
        };
    }

    public string? InitialPage { get; set; }
    public bool InitialDark { get; set; }

    protected override void OnMount()
    {
        if (Root is { } root)
        {
            ArcTheme.Attach(root);
            if (InitialDark && ArcThemeManager.Peek().Appearance != ArcAppearance.Dark)
            {
                ArcTheme.Apply(t => t.Dark(true));
            }
        }
    }

    protected override void OnUnmount()
    {
        _toasts.Clear();
    }

    protected override Node Build()
    {
        var route = _route.Value ?? ResolvePage(InitialPage);

        Node body;
        GalleryEntry? aiEntry = null;

        if (route.Kind == GalleryRouteKind.Home)
        {
            body = new GalleryHomeView
            {
                Toasts = _toasts,
                OnNavigate = _onNavigate,
            };
        }
        else if (route.Kind == GalleryRouteKind.ComponentsIndex)
        {
            body = new GalleryComponentsView
            {
                OnNavigate = _onNavigate,
            };
        }
        else
        {
            var entry = GalleryCatalog.FindBySlug(route.Slug)
                        ?? (route.Kind == GalleryRouteKind.Docs ? GalleryCatalog.Docs[0] : GalleryCatalog.AllComponents[0]);

            if (entry.CategoryCode == "Special.Ai") aiEntry = entry;
            body = new Div
            {
                Class = "flex flex-1 min-h-0 w-full overflow-hidden",
                Children =
                [
                    new GallerySidebar
                    {
                        SelectedSlug = entry.Slug,
                        OnSelect = _onSelectEntry,
                        CollapseOnMobile = aiEntry is not null,
                    },
                    new GalleryPageView
                    {
                        Key = entry.Slug,
                        Entry = entry,
                        Toasts = _toasts,
                        OnNavigate = _onNavigate,
                    },
                ],
            };
        }

        return new Div
        {
            Class = "relative flex h-screen w-screen flex-col overflow-hidden bg-background text-foreground"
                + (aiEntry is null ? "" : " gallery-ai-shell"),
            Children =
            [
                new GalleryTopBar
                {
                    CurrentRoute = route,
                    OnNavigate = _onNavigate,
                    OnFocusSearch = _onFocusSearch,
                    OnOpenNavigation = aiEntry is null ? null : () => _navigationOpen.Value = true,
                },
                body,
                new ToastStack { Store = _toasts, Position = ToastPosition.BottomRight },
                aiEntry is null ? new Fragment([]) : new Drawer
                {
                    Open = _navigationOpen.Value,
                    OpenChanged = open => _navigationOpen.Value = open,
                    Children =
                    [
                        new DrawerContent
                        {
                            Side = DrawerSide.Left,
                            ShowCloseButton = false,
                            Class = "overflow-hidden",
                            Rest = new AttributeDictionary
                            {
                                ["aria-label"] = "Browse components",
                                ["style"] = "width:282px;padding:0;gap:0",
                            },
                            RenderBody = () => new GallerySidebar { SelectedSlug = aiEntry.Slug, OnSelect = _onSelectEntry },
                        },
                    ],
                },
            ],
        };
    }

    // A history traversal must not create another history entry.
    public void RestorePage(string? page) => SetRoute(ResolvePage(page));

    private void SetRoute(GalleryRoute next)
    {
        GalleryDocs.PrepareForNavigation(next.Slug);
        _route.Value = next;
    }

    private static GalleryRoute ResolvePage(string? page)
    {
        if (!string.IsNullOrWhiteSpace(page))
        {
            if (string.Equals(page, "components", StringComparison.OrdinalIgnoreCase))
            {
                return GalleryRoute.ComponentsIndex;
            }
            if (GalleryCatalog.FindBySlug(page) is { } found)
            {
                return found.IsDoc
                    ? GalleryRoute.ForDoc(found.Slug)
                    : GalleryRoute.ForComponent(found.Slug);
            }
        }
        return GalleryRoute.Home;
    }

    private void Navigate(GalleryRoute next)
    {
        if (next.Kind == GalleryRouteKind.Component
            && !string.IsNullOrEmpty(next.Slug)
            && GalleryBundleRouter.TrySwitchForSlug(next.Slug, ArcThemeManager.Peek().Appearance == ArcAppearance.Dark))
        {
            return;
        }
        _navigationOpen.Value = false;
        SetRoute(next);
        GalleryBundleRouter.PushPathHandler?.Invoke(GalleryBundleRouter.PathForRoute(next));
    }
}
