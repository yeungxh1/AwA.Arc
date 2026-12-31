using System;
using AwA.Arc.Gallery.Catalog;
using AwA.Arc.Gallery.Docs;
using AwAUI.Controls.Primitives;
using AwAUI.Svg;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UISvg = AwAUI.UI.Svg;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Gallery.Shell;

/// <summary>
/// Replicates ArcGallery's GalleryTopBar: brand logo on the left, centered top nav pill strip
/// (Components / Explorer / Docs), and icon buttons on the right (Search, Appearance popover, Light/Dark toggle).
/// </summary>
public sealed partial class GalleryTopBar : Component
{
    public GalleryRoute CurrentRoute { get; set; } = GalleryRoute.Home;
    public Action<GalleryRoute>? OnNavigate { get; set; }
    public Action? OnFocusSearch { get; set; }
    public Action? OnOpenNavigation { get; set; }

    protected override void OnMount()
    {
        GalleryAppearancePanel.EnsureFontsRegistered(Root);
    }

    protected override Node Build()
    {
        var theme = ArcThemeManager.Current;
        bool isDark = theme.Appearance == ArcAppearance.Dark;
        bool isPixel = GalleryAppearancePanel.IsPixelActive;

        // Left: Brand mark (click returns to Home, matching ArcGallery)
        var brandTile = new Div
        {
            Class = "flex size-7 items-center justify-center rounded-[calc(var(--arc-radius-control)*0.5)] bg-foreground text-background shadow-resting",
            Children = [Glyph(ArcIcons.Sparkles, "size-4 pointer-events-none")],
        };

        var brandButton = new UIButton
        {
            Class = "inline-flex items-center gap-2.5 rounded-control px-1.5 py-1 text-left transition-opacity hover:opacity-85 cursor-pointer outline-none",
            OnClick = _ => OnNavigate?.Invoke(GalleryRoute.Home),
            Children =
            [
                brandTile,
                new UIText("AwA.Arc") { Class = "text-[15px] font-semibold tracking-tight text-foreground" },
                new Span
                {
                    Class = isPixel
                        ? "gallery-brand-tag rounded-full bg-accent px-2 py-0.5 text-[11px] font-medium text-accent-foreground border border-border"
                        : "gallery-brand-tag rounded-full bg-surface-muted px-2 py-0.5 text-[11px] font-medium text-muted border border-border-subtle",
                    Children = [new UIText(isPixel ? "Pixel" : "Gallery")],
                },
            ],
        };
        brandButton.Attributes["type"] = "button";
        brandButton.Attributes["aria-label"] = "Go to home";

        // Center: ArcGallery top navigation links
        var navRow = new Div
        {
            Class = "inline-flex items-center gap-1 rounded-full border border-border-subtle bg-surface-muted/70 p-1",
            Children =
            [
                NavPill("Components", CurrentRoute.Kind == GalleryRouteKind.ComponentsIndex,
                    () => OnNavigate?.Invoke(GalleryRoute.ComponentsIndex)),
                NavPill("Explorer", CurrentRoute.Kind == GalleryRouteKind.Component,
                    () => OnNavigate?.Invoke(GalleryRoute.ForComponent("button"))),
                NavPill("Docs", CurrentRoute.Kind == GalleryRouteKind.Docs,
                    () => OnNavigate?.Invoke(GalleryRoute.ForDoc("getting-started"))),
            ],
        };

        // Right: Search, Appearance Popover, Light/Dark toggle
        var searchBtn = IconAction(ArcIcons.Search, "Search components (Cmd+K)", _ => OnFocusSearch?.Invoke());

        var appearanceTrigger = new UIButton
        {
            Class = "inline-flex size-9 items-center justify-center rounded-control border border-border bg-surface text-secondary hover:bg-surface-muted hover:text-foreground transition-colors cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
            Children = [Glyph(ArcIcons.SlidersHorizontal, "size-4 pointer-events-none")],
        };
        appearanceTrigger.Attributes["type"] = "button";
        appearanceTrigger.Attributes["aria-label"] = "Appearance";
        appearanceTrigger.Attributes["title"] = "Appearance";

        var appearancePopover = new Popover
        {
            Children =
            [
                new PopoverTrigger { AsChild = true, Children = [appearanceTrigger] },
                new PopoverContent
                {
                    Side = Side.Bottom,
                    Align = PopperAlign.End,
                    SideOffset = 8f,
                    Class = "p-0 border-0 bg-transparent shadow-none",
                    Children = [new GalleryAppearancePanel { TargetRoot = Root }],
                },
            ],
        };

        var darkToggle = IconAction(
            isDark ? ArcIcons.Sun : ArcIcons.Moon,
            isDark ? "Switch to light mode" : "Switch to dark mode",
            _ => GalleryAppearancePanel.SetDark(Root, !isDark));

        _ = GalleryDocs.FontVersion.Value;
        string currentLang = GalleryDocs.CurrentLanguage.Value;
        var langToggle = new UIButton
        {
            Class = "inline-flex h-9 min-w-10 items-center justify-center rounded-control border border-border bg-surface px-2.5 text-xs font-medium text-secondary hover:bg-surface-muted hover:text-foreground transition-colors cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
            OnClick = _ => GalleryDocs.SetLanguage(GalleryDocLanguages.Toggle(GalleryDocs.CurrentLanguage.Peek())),
            Children = [new UIText(GalleryDocLanguages.DisplayCode(currentLang))],
        };
        langToggle.Attributes["type"] = "button";
        langToggle.Attributes["aria-label"] = currentLang == GalleryDocLanguages.ZhCn
            ? "Switch documentation language to English"
            : "将文档语言切换为简体中文";
        langToggle.Attributes["title"] = langToggle.Attributes["aria-label"]!;

        var actions = new NodeList { searchBtn, langToggle, appearancePopover, darkToggle };
        if (OnOpenNavigation is not null)
        {
            var menu = IconAction(ArcIcons.PanelLeft, "Browse components", _ => OnOpenNavigation.Invoke());
            menu.Class += " gallery-show-mobile";
            actions.Add(menu);
            navRow.Class += " gallery-hide-mobile";
            searchBtn.Class += " gallery-hide-mobile";
        }
        var rightCluster = new Div
        {
            Class = "flex items-center gap-2 justify-end",
            Children = actions,
        };

        // 3-column grid: brand left, nav centered across full bar (matches uiarc.dev / ArcGallery), tools right
        bool fullWidth = CurrentRoute.Kind is GalleryRouteKind.Component or GalleryRouteKind.Docs;
        string innerClass = fullWidth
            ? "mx-auto grid h-[60px] w-full grid-cols-[1fr_auto_1fr] items-center px-5"
            : "mx-auto grid h-[60px] w-full max-w-[1200px] grid-cols-[1fr_auto_1fr] items-center px-6";

        return new Div
        {
            Class = "w-full shrink-0 border-b border-border-subtle bg-background",
            Children =
            [
                new Div
                {
                    Class = innerClass + " gallery-top-bar",
                    Children =
                    [
                        new Div { Class = "flex items-center justify-start", Children = [brandButton] },
                        navRow,
                        rightCluster,
                    ],
                },
            ],
        };
    }

    private static Node NavPill(string label, bool active, Action onClick)
    {
        var btn = new UIButton
        {
            Class = active
                ? "inline-flex h-8 items-center rounded-full bg-surface px-3.5 text-[13px] font-medium text-foreground shadow-resting transition-all cursor-pointer outline-none"
                : "inline-flex h-8 items-center rounded-full bg-transparent px-3.5 text-[13px] font-medium text-secondary hover:text-foreground transition-colors cursor-pointer outline-none",
            OnClick = _ => onClick(),
            Children = [GalleryShell.ButtonText(label)],
        };
        btn.Attributes["type"] = "button";
        return btn;
    }

    private static UIButton IconAction(SvgDocument icon, string label, Action<PointerEvent> onClick)
    {
        var btn = new UIButton
        {
            Class = "inline-flex size-9 items-center justify-center rounded-control border border-border bg-surface text-secondary hover:bg-surface-muted hover:text-foreground transition-colors cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
            OnClick = onClick,
            Children = [Glyph(icon, "size-4 pointer-events-none")],
        };
        btn.Attributes["type"] = "button";
        btn.Attributes["aria-label"] = label;
        btn.Attributes["title"] = label;
        return btn;
    }

    private static UISvg Glyph(SvgDocument doc, string cls)
    {
        var svg = new UISvg(doc) { Class = cls };
        svg.Attributes["aria-hidden"] = "true";
        return svg;
    }
}
