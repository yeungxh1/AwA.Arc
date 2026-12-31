using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using AwA.Arc.Gallery.Catalog;
using AwA.Arc.Motion;
using AwAUI.Svg;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UISvg = AwAUI.UI.Svg;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Gallery.Shell;

/// <summary>
/// Replicates ArcGallery's 280px GallerySidebar: search field with shortcut hint, All / Ready / Planned filter,
/// collapsible Docs section and 22+ component groups whose items hang from a 1px vertical rail with a smoothly
/// gliding 2px foreground bar (matching Arc's GlidingIndicator) and ArcSpringDisclosure spring expand/collapse,
/// plus the bottom "Implemented X of Y >" progress card.
/// </summary>
public sealed partial class GallerySidebar : Component
{
    private readonly ScrollController _scroll = new() { ScrollAnchoring = false };
    private readonly Ref<Element> _activeEntry = new();
    private readonly Ref<Element> _list = new();
    private readonly State<string> _query = new("");
    private readonly State<bool> _docsOpen = new(true);
    private readonly State<bool> _componentsOpen = new(true);
    private readonly State<HashSet<string>> _expandedGroups = new(() => new HashSet<string>(StringComparer.Ordinal) { "Buttons" });
    private HashSet<string>? _lastOpenGroups;
    private string? _lastSelectedSlug;

    protected override void OnUnmount()
    {
        _lastOpenGroups?.Clear();
        _lastOpenGroups = null;
    }

    public bool CollapseOnMobile { get; set; }
    public string? SelectedSlug { get; set; }
    public Action<GalleryEntry>? OnSelect { get; set; }

    protected override Node Build()
    {
        string query = _query.Value.Trim();
        bool filtering = query.Length > 0;

        var selectedEntry = GalleryCatalog.FindBySlug(SelectedSlug);
        if (!string.Equals(_lastSelectedSlug, SelectedSlug, StringComparison.OrdinalIgnoreCase))
        {
            _lastSelectedSlug = SelectedSlug;
            if (selectedEntry is { IsDoc: false })
            {
                // Ensure the active page's group starts expanded on the same build pass without
                // triggering a redundant second Build(), while still allowing the user to manually
                // collapse that group afterwards via ToggleGroup.
                _expandedGroups.Peek().Add(selectedEntry.CategoryCode);
            }
        }
        var expanded = _expandedGroups.Value;
        UseEffect(() =>
        {
            if (selectedEntry?.CategoryCode == "Special.Ai" && !filtering) Root?.RequestAfterLayout(ShowSelected);
            return null;
        }, (SelectedSlug, filtering));

        // Top: Search box (ArcGallery exact spacing)
        var topBlock = new Div
        {
            Class = "flex flex-col gap-3 px-4 pt-5 pb-2 shrink-0",
            Children =
            [
                new SearchField
                {
                    Size = ControlSize.Small,
                    Placeholder = "Search components...",
                    ShortcutHint = OperatingSystem.IsMacOS() ? "⌘ K" : "Ctrl K",
                    Value = _query.Value,
                    ValueChanged = v => _query.Value = v,
                    OnSubmit = _ =>
                    {
                        var first = FirstMatch(query);
                        if (first is not null) OnSelect?.Invoke(first);
                    },
                },
            ],
        };

        // Middle: Docs section + Components section with 22+ collapsible groups on vertical rails
        var listNodes = new NodeList();
        int totalVisible = 0;

        // 1. Docs section (flattened, matching ArcGallery; zero LINQ)
        var visibleDocs = new List<GalleryEntry>(GalleryCatalog.Docs.Count);
        for (int i = 0; i < GalleryCatalog.Docs.Count; i++)
        {
            var d = GalleryCatalog.Docs[i];
            if (Matches(d, query)) visibleDocs.Add(d);
        }
        if (visibleDocs.Count > 0)
        {
            totalVisible += visibleDocs.Count;
            bool docsExpanded = filtering || _docsOpen.Value;
            listNodes.Add(BuildSectionHeader(ArcIcons.FileText, "Docs", visibleDocs.Count, docsExpanded, () => _docsOpen.Value = !_docsOpen.Value));

            var lastOpen = _lastOpenGroups ??= new HashSet<string>(StringComparer.Ordinal) { "Buttons" };
            Node? docsRail = null;
            if (docsExpanded || lastOpen.Contains("__docs"))
            {
                int selectedDocIdx = -1;
                var docRows = new NodeList(visibleDocs.Count);
                for (int i = 0; i < visibleDocs.Count; i++)
                {
                    bool isSel = string.Equals(visibleDocs[i].Slug, SelectedSlug, StringComparison.OrdinalIgnoreCase);
                    if (isSel) selectedDocIdx = i;
                    docRows.Add(BuildEntryRow(visibleDocs[i], isSel));
                }
                docsRail = BuildRail(docRows, selectedDocIdx, "ml-[15px] mb-2");
            }
            if (docsExpanded) lastOpen.Add("__docs");
            else lastOpen.Remove("__docs");

            listNodes.Add(filtering
                ? (docsRail ?? new Fragment())
                : WrapDisclosure("disc-docs", docsExpanded, docsRail));
        }

        // 2. Components section (23 sidebar groups + Forms; zero LINQ, lazy collapsed rows)
        var matchingCategories = new List<(GalleryCategory Category, IReadOnlyList<GalleryEntry> Entries)>(GalleryCatalog.Categories.Count);
        int visibleComponentsCount = 0;
        bool unfilteredAll = !filtering;
        for (int c = 0; c < GalleryCatalog.Categories.Count; c++)
        {
            var cat = GalleryCatalog.Categories[c];
            if (unfilteredAll)
            {
                if (cat.Entries.Count > 0)
                {
                    matchingCategories.Add((cat, cat.Entries));
                    visibleComponentsCount += cat.Entries.Count;
                }
                continue;
            }

            List<GalleryEntry>? matched = null;
            for (int e = 0; e < cat.Entries.Count; e++)
            {
                var entry = cat.Entries[e];
                if (Matches(entry, query))
                {
                    matched ??= new List<GalleryEntry>(cat.Entries.Count);
                    matched.Add(entry);
                }
            }
            if (matched is { Count: > 0 })
            {
                matchingCategories.Add((cat, matched));
                visibleComponentsCount += matched.Count;
            }
        }

        if (visibleComponentsCount > 0)
        {
            totalVisible += visibleComponentsCount;
            bool compExpanded = filtering || _componentsOpen.Value;
            listNodes.Add(BuildSectionHeader(ArcIcons.LayoutGrid, "Components", visibleComponentsCount, compExpanded, () => _componentsOpen.Value = !_componentsOpen.Value));

            var lastOpen = _lastOpenGroups ??= new HashSet<string>(StringComparer.Ordinal) { "Buttons" };
            var groupNodes = new NodeList(matchingCategories.Count * 2);
            for (int c = 0; c < matchingCategories.Count; c++)
            {
                var (cat, entries) = matchingCategories[c];
                bool isOpen = filtering
                    || expanded.Contains(cat.Code);

                groupNodes.Add(BuildGroupHeader(cat, entries.Count, isOpen, () => ToggleGroup(cat.Code)));

                // Only construct child rows & disclosure when open or just toggled closed;
                // never mount 23 idle ArcSpringDisclosures (each with MotionValue + Ref + UseEffect) for collapsed groups!
                bool wasOpen = lastOpen.Contains(cat.Code);
                if (!isOpen && !wasOpen)
                {
                    continue;
                }

                int selectedIdx = -1;
                var rows = new NodeList(entries.Count);
                for (int i = 0; i < entries.Count; i++)
                {
                    bool isSel = string.Equals(entries[i].Slug, SelectedSlug, StringComparison.OrdinalIgnoreCase);
                    if (isSel) selectedIdx = i;
                    rows.Add(BuildEntryRow(entries[i], isSel));
                }
                var rail = BuildRail(rows, selectedIdx, "ml-[15px] mt-0.5 mb-1.5");
                if (isOpen) lastOpen.Add(cat.Code);
                else lastOpen.Remove(cat.Code);

                // During live search, skip spawning 24 simultaneous 60fps spring disclosures
                if (filtering)
                {
                    groupNodes.Add(rail);
                }
                else
                {
                    groupNodes.Add(WrapDisclosure($"disc-{cat.Code}", isOpen, rail));
                }
            }
            listNodes.Add(filtering
                ? new Div { Class = "flex flex-col", Children = groupNodes }
                : WrapDisclosure("disc-components", compExpanded, new Div { Class = "flex flex-col", Children = groupNodes }));
        }

        if (totalVisible == 0)
        {
            listNodes.Add(new Div
            {
                Class = "px-4 py-6 text-center text-[13px] text-muted",
                Children = [new UIText("No matching components.")],
            });
        }

        var scrollList = new Div
        {
            Ref = _list,
            Class = "relative flex-1 min-h-0 overflow-y-auto overscroll-contain px-2 pt-1 pb-7",
            ScrollController = _scroll,
            Children = [new Div { Class = "flex flex-col", Children = listNodes }],
        };

        // Bottom: ArcGallery Implemented progress card
        int implemented = GalleryCatalog.ImplementedCount;
        int total = GalleryCatalog.TotalComponentCount;
        var footerCard = new UIButton
        {
            Class = "flex h-10 w-full items-center gap-2.5 rounded-control border border-border bg-surface pl-4 pr-3 text-[13px] font-medium text-foreground hover:bg-surface-muted transition-colors cursor-pointer outline-none",
            OnClick = _ => _query.Value = "",
            Children =
            [
                new Span { Class = "size-2 shrink-0 rounded-full bg-success" },
                new UIText("Implemented") { Class = "flex-1 text-left text-[13px] font-medium text-foreground" },
                new UIText($"{implemented} of {total}") { Class = "text-xs font-normal text-muted" },
                Glyph(ArcIcons.ChevronRight, "size-3.5 text-muted pointer-events-none"),
            ],
        };
        footerCard.Attributes["type"] = "button";
        footerCard.Attributes["aria-label"] = "Show all components";

        var footerWrap = new Div
        {
            Class = "px-4 pt-2 pb-4 shrink-0 border-t border-border-subtle/60",
            Children = [footerCard],
        };

        return new Div
        {
            Class = "flex h-full w-[280px] shrink-0 flex-col border-r border-border-subtle bg-background"
                + (CollapseOnMobile ? " gallery-hide-mobile gallery-ai-side" : ""),
            Children = [topBlock, scrollList, footerWrap],
        };
    }

    private void ToggleGroup(string code)
    {
        var next = new HashSet<string>(_expandedGroups.Peek(), StringComparer.Ordinal);
        if (!next.Remove(code))
        {
            next.Add(code);
        }
        _expandedGroups.Value = next;
    }

    private static bool Matches(GalleryEntry entry, string query)
    {
        if (query.Length == 0) return true;
        return entry.Title.Contains(query, StringComparison.OrdinalIgnoreCase)
            || entry.ClassName.Contains(query, StringComparison.OrdinalIgnoreCase)
            || entry.CategoryTitle.Contains(query, StringComparison.OrdinalIgnoreCase)
            || entry.Slug.Contains(query, StringComparison.OrdinalIgnoreCase);
    }

    private static GalleryEntry? FirstMatch(string query)
    {
        foreach (var d in GalleryCatalog.Docs)
            if (Matches(d, query)) return d;
        foreach (var c in GalleryCatalog.AllComponents)
            if (Matches(c, query)) return c;
        return null;
    }

    private static Node WrapDisclosure(string key, bool open, Node? content) => new ArcSpringDisclosure
    {
        Key = key,
        IsOpen = open,
        Spring = ArcSpring.Smooth,
        Children = content is null ? null : [content],
    };

    private static Node BuildSectionHeader(SvgDocument icon, string title, int count, bool expanded, Action onClick)
    {
        var btn = new UIButton
        {
            Class = "mt-1 mb-0.5 flex h-9 w-full items-center justify-start gap-2.5 rounded-[calc(var(--arc-radius-control)*0.55)] px-2 text-left text-sm font-medium text-foreground hover:bg-surface-muted transition-colors cursor-pointer outline-none",
            OnClick = _ => onClick(),
            Children =
            [
                Glyph(icon, "size-4 text-secondary pointer-events-none"),
                GalleryShell.ButtonText(title, "flex-1 text-left text-sm font-medium text-foreground"),
                GalleryShell.ButtonText(count.ToString(CultureInfo.InvariantCulture), "text-xs text-muted"),
                Glyph(ArcIcons.ChevronDown, expanded
                    ? "size-3.5 text-muted pointer-events-none transition-transform duration-200 rotate-0"
                    : "size-3.5 text-muted pointer-events-none transition-transform duration-200 -rotate-90"),
            ],
        };
        btn.Attributes["type"] = "button";
        btn.Attributes["aria-expanded"] = expanded ? "true" : "false";
        return btn;
    }

    private static Node BuildGroupHeader(GalleryCategory cat, int count, bool expanded, Action onClick)
    {
        var btn = new UIButton
        {
            Key = $"hdr-{cat.Code}",
            Class = "flex h-8 w-full items-center justify-start gap-2.5 rounded-[calc(var(--arc-radius-control)*0.55)] px-2 text-left text-sm text-foreground hover:bg-surface-muted transition-colors cursor-pointer outline-none",
            OnClick = _ => onClick(),
            Children =
            [
                Glyph(ArcIcons.ChevronRight, expanded
                    ? "size-3.5 text-muted pointer-events-none transition-transform duration-200 rotate-90"
                    : "size-3.5 text-muted pointer-events-none transition-transform duration-200 rotate-0"),
                GalleryShell.ButtonText(cat.Title, "flex-1 min-w-0 truncate text-left text-sm font-normal text-foreground"),
                new Span
                {
                    Class = "inline-flex items-center justify-center rounded-full bg-surface-muted px-[7px] py-[1px] text-[11px] text-muted",
                    Children = [GalleryShell.ButtonText(count.ToString(CultureInfo.InvariantCulture))],
                },
            ],
        };
        btn.Attributes["type"] = "button";
        btn.Attributes["aria-expanded"] = expanded ? "true" : "false";
        return btn;
    }

    private Node BuildEntryRow(GalleryEntry entry, bool selected)
    {
        var rowChildren = new NodeList
        {
            GalleryShell.ButtonText(entry.Title, "flex-1 truncate text-left"),
        };

        var btn = new UIButton
        {
            Key = entry.Slug,
            Ref = selected ? _activeEntry : null,
            Class = selected
                ? "relative flex h-8 w-full items-center justify-start rounded-r-[calc(var(--arc-radius-control)*0.45)] pl-3.5 pr-2 text-left text-[13px] font-medium text-foreground bg-surface-muted/70 transition-colors cursor-pointer outline-none"
                : "relative flex h-8 w-full items-center justify-start rounded-r-[calc(var(--arc-radius-control)*0.45)] pl-3.5 pr-2 text-left text-[13px] font-normal text-secondary hover:text-foreground hover:bg-surface-muted/50 transition-colors cursor-pointer outline-none",
            OnClick = _ => OnSelect?.Invoke(entry),
            Children = rowChildren,
        };
        btn.Attributes["type"] = "button";
        if (selected) btn.Attributes["aria-current"] = "page";
        return btn;
    }

    private void ShowSelected()
    {
        if (_activeEntry.Current is not { } button || _list.Current is not { } list) return;
        var row = button.GetBoundingClientRect();
        var viewport = list.GetBoundingClientRect();
        if (viewport.Height > 0 && (row.Top < viewport.Top || row.Bottom > viewport.Bottom))
            _scroll.JumpTo(0, _scroll.Offset.Y + row.Center.Y - viewport.Center.Y);
    }

    private static Node BuildRail(NodeList rows, int selectedIndex, string marginClass)
    {
        var children = new NodeList();
        if (selectedIndex >= 0)
        {
            // Each row is h-8 (32px); indicator sits centered at y = row * 32 + 7 with h = 18px (exact ArcGallery inset)
            int yPx = selectedIndex * 32 + 7;
            var bar = new Span
            {
                Key = "sidebar-gliding-rail",
                Class = "pointer-events-none absolute -left-px top-0 z-10 w-[2px] h-[18px] rounded-[1px] bg-foreground",
                Style = $"transform: translateY({yPx}px); transition: transform 260ms var(--ease-arc-snappy);",
            };
            bar.Attributes["aria-hidden"] = "true";
            bar.Attributes["data-slot"] = "sidebar-gliding-rail";
            children.Add(bar);
        }
        foreach (var r in rows)
        {
            children.Add(r);
        }

        return new Div
        {
            Class = $"relative flex flex-col border-l border-border {marginClass}",
            Children = children,
        };
    }

    private static UISvg Glyph(SvgDocument doc, string cls)
    {
        var svg = new UISvg(doc) { Class = cls };
        svg.Attributes["aria-hidden"] = "true";
        return svg;
    }
}
