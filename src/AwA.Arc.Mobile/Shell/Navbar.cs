using System;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Mobile;

/// <summary>
/// Mobile top navigation bar with 44px touch back button, centered title/subtitle,
/// optional iOS-style <see cref="LargeTitle"/>, and leading/trailing action slots.
/// </summary>
public sealed partial class Navbar : Component
{
    public string? Title { get; set; }
    public string? Subtitle { get; set; }
    public bool LargeTitle { get; set; }
    public bool ShowBackButton { get; set; }
    public string BackLabel { get; set; } = "Back";
    public Action? OnBack { get; set; }
    public Node? Leading { get; set; }
    public Node? Trailing { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        var leadingChildren = new NodeList();
        if (ShowBackButton)
        {
            string backLabel = string.Equals(BackLabel, "Back", StringComparison.Ordinal)
                ? ArcLocalization.Text(this, "arc.Mobile.Navbar.Back", "Back")
                : BackLabel;
            var backContent = new NodeList
            {
                MobileParts.Glyph(ArcIcons.ChevronLeft, "size-5 shrink-0 pointer-events-none"),
            };
            if (!string.IsNullOrEmpty(backLabel))
            {
                backContent.Add(new UIText(backLabel) { Class = "text-[15px] font-medium" });
            }

            var backBtn = new UIButton
            {
                Class = "arc-mobile-press inline-flex min-h-[44px] min-w-[44px] items-center gap-0.5 rounded-pill border-0 bg-transparent px-1.5 text-accent outline-none cursor-pointer focus-visible:ring-2 focus-visible:ring-focus-ring",
                Children = backContent,
                OnClick = _ =>
                {
                    Haptics.Trigger(HapticKind.Light);
                    OnBack?.Invoke();
                },
            };
            backBtn.Attributes["type"] = "button";
            backBtn.Attributes["aria-label"] = string.IsNullOrEmpty(backLabel) ? ArcLocalization.Text(this, "arc.Mobile.Navbar.Back", "Back") : backLabel;
            backBtn.Attributes["data-slot"] = "arc-mobile-navbar-back";
            MobileParts.TouchTarget(backBtn);
            leadingChildren.Add(backBtn);
        }
        if (Leading is not null)
        {
            leadingChildren.Add(Leading);
        }

        var leadingSlot = new Div
        {
            Class = "flex min-w-[44px] shrink-0 items-center justify-start gap-1",
            Children = leadingChildren,
        };
        leadingSlot.Attributes["data-slot"] = "arc-mobile-navbar-leading";

        var centerChildren = new NodeList();
        if (!LargeTitle && !string.IsNullOrEmpty(Title))
        {
            centerChildren.Add(new UIText(Title)
            {
                Class = "text-[17px] font-semibold tracking-tight text-foreground truncate",
            });
        }
        if (!LargeTitle && !string.IsNullOrEmpty(Subtitle))
        {
            centerChildren.Add(new UIText(Subtitle)
            {
                Class = "text-[11px] font-medium text-secondary truncate",
            });
        }

        var centerSlot = new Div
        {
            Class = "flex min-w-0 flex-1 flex-col items-center justify-center text-center px-2",
            Children = centerChildren,
        };
        centerSlot.Attributes["data-slot"] = "arc-mobile-navbar-center";

        var trailingSlot = new Div
        {
            Class = "flex min-w-[44px] shrink-0 items-center justify-end gap-1",
            Children = Trailing is not null ? [Trailing] : new NodeList(),
        };
        trailingSlot.Attributes["data-slot"] = "arc-mobile-navbar-trailing";

        var topRow = new Div
        {
            Class = "flex min-h-[52px] w-full items-center justify-between gap-2 px-2",
            Children = [leadingSlot, centerSlot, trailingSlot],
        };

        var navChildren = new NodeList { topRow };

        if (LargeTitle && (!string.IsNullOrEmpty(Title) || !string.IsNullOrEmpty(Subtitle)))
        {
            var largeStack = new NodeList();
            if (!string.IsNullOrEmpty(Title))
            {
                largeStack.Add(new UIText(Title)
                {
                    Class = "text-[28px] font-bold tracking-tight text-foreground leading-tight",
                });
            }
            if (!string.IsNullOrEmpty(Subtitle))
            {
                largeStack.Add(new UIText(Subtitle)
                {
                    Class = "text-sm text-secondary",
                });
            }
            var largeBar = new Div
            {
                Class = "flex flex-col gap-0.5 px-4 pb-3 pt-1",
                Children = largeStack,
            };
            largeBar.Attributes["data-slot"] = "arc-mobile-navbar-large-title";
            navChildren.Add(largeBar);
        }

        var nav = new Div { Children = navChildren };
        nav.Attributes["role"] = "banner";
        if (LargeTitle) nav.Attributes["data-large-title"] = "true";

        return MobileParts.Style(
            nav,
            "arc-mobile-navbar",
            "flex w-full flex-col border-b border-border-subtle bg-surface/95 text-foreground",
            Class,
            Rest);
    }
}
