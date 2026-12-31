using System;
using System.Collections.Generic;
using AwAUI.Svg;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UISvg = AwAUI.UI.Svg;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Gallery.Shell;

/// <summary>
/// Replicates ArcGallery's 196px sticky right "On this page" table of contents on a 1px vertical rail
/// with a smoothly gliding 2px foreground bar (matching ArcGallery's GlidingIndicator).
/// </summary>
public sealed partial class GalleryToc : Component
{
    public IReadOnlyList<string> Sections { get; set; } = Array.Empty<string>();
    public int ActiveIndex { get; set; }
    public State<int>? ActiveIndexState { get; set; }
    public Action<int>? OnSelect { get; set; }
    public Action? OnBackToTop { get; set; }
    public Action<string>? OnOpenExternal { get; set; }
    public string? UiArcSlug { get; set; }
    public string HeadingText { get; set; } = "On this page";
    public string BackToTopText { get; set; } = "Back to top";

    protected override Node Build()
    {
        // Keeping the subscription in this component lets the live demos stay mounted as sections change.
        int activeIndex = Math.Clamp(ActiveIndexState?.Value ?? ActiveIndex, 0, Math.Max(0, Sections.Count - 1));
        var railRows = new NodeList();
        if (Sections.Count > 0)
        {
            // Each row is h-7 (28px); bar is 16px tall centered at y = index * 28 + 6 (exact ArcGallery inset)
            int yPx = activeIndex * 28 + 6;
            var glidingBar = new Span
            {
                Class = "pointer-events-none absolute -left-px top-0 w-[2px] h-[16px] rounded-[1px] bg-foreground",
                Style = $"transform: translateY({yPx}px); transition: transform 260ms var(--ease-arc-snappy);",
            };
            glidingBar.Attributes["aria-hidden"] = "true";
            glidingBar.Attributes["data-slot"] = "toc-gliding-rail";
            railRows.Add(glidingBar);
        }

        for (int i = 0; i < Sections.Count; i++)
        {
            int idx = i;
            bool active = i == activeIndex;
            var btn = new UIButton
            {
                Class = active
                    ? "flex h-7 w-full items-center justify-start bg-transparent pl-3 text-left text-xs font-medium text-foreground transition-colors cursor-pointer outline-none"
                    : "flex h-7 w-full items-center justify-start bg-transparent pl-3 text-left text-xs text-muted hover:text-foreground transition-colors cursor-pointer outline-none",
                OnClick = _ => OnSelect?.Invoke(idx),
                Children = [GalleryShell.ButtonText(Sections[i], "truncate")],
            };
            btn.Attributes["type"] = "button";
            if (active) btn.Attributes["aria-current"] = "location";
            railRows.Add(btn);
        }

        var footerLinks = new NodeList
        {
            new Div { Class = "my-4 h-px w-full bg-border-subtle" },
        };

        if (!string.IsNullOrEmpty(UiArcSlug))
        {
            string url = $"https://uiarc.dev/components/{UiArcSlug}";
            var externalLink = new UIButton
            {
                Class = "flex h-7 w-full min-w-0 items-center justify-start gap-1.5 bg-transparent p-0 text-left text-xs text-muted hover:text-foreground transition-colors cursor-pointer outline-none",
                OnClick = _ => OpenExternalUrl(url),
                Children =
                [
                    new UIText($"uiarc.dev/components/{UiArcSlug}") { Class = "min-w-0 truncate" },
                    Glyph(ArcIcons.ExternalLink, "size-3 shrink-0 pointer-events-none"),
                ],
            };
            externalLink.Attributes["type"] = "button";
            externalLink.Attributes["title"] = url;
            externalLink.Attributes["aria-label"] = $"Open {url}";
            externalLink.Attributes["data-slot"] = "toc-external-link";
            footerLinks.Add(externalLink);
        }

        var backToTop = new UIButton
        {
            Class = "inline-flex h-7 items-center justify-start gap-1.5 bg-transparent p-0 text-left text-xs text-muted hover:text-foreground transition-colors cursor-pointer outline-none",
            OnClick = _ => OnBackToTop?.Invoke(),
            Children =
            [
                GalleryShell.ButtonText(BackToTopText),
                Glyph(ArcIcons.ArrowUp, "size-3 pointer-events-none"),
            ],
        };
        backToTop.Attributes["type"] = "button";
        footerLinks.Add(backToTop);

        return new Div
        {
            Class = "gallery-toc-rail w-[196px] shrink-0 flex-col pt-9 pr-8",
            Children =
            [
                new UIText(HeadingText) { Class = "mb-2.5 text-[13px] font-medium text-foreground" },
                new Div
                {
                    Class = "relative flex flex-col border-l border-border-subtle",
                    Children = railRows,
                },
                new Div { Class = "flex flex-col gap-0.5", Children = footerLinks },
            ],
        };
    }

    private void OpenExternalUrl(string url)
    {
        if (OnOpenExternal is not null)
        {
            OnOpenExternal(url);
            return;
        }

        if (Uri.TryCreate(url, UriKind.Absolute, out var uri)
            && Platform.Launcher is { IsSupported: true } launcher
            && launcher.CanLaunchUri(uri))
        {
            _ = launcher.LaunchUriAsync(uri);
        }
    }

    private static UISvg Glyph(SvgDocument doc, string cls)
    {
        var svg = new UISvg(doc) { Class = cls };
        svg.Attributes["aria-hidden"] = "true";
        return svg;
    }
}
