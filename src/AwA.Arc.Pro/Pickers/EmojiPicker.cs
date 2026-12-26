using System;
using System.Collections.Generic;
using System.Globalization;
using AwA.Arc.Motion;
using AwAUI.Platform;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIInput = AwAUI.UI.Input;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Pro;

/// <summary>
/// Arc Pro emoji picker matching official TKCode.Arc geometry and behavior 1:1:
/// 352px raised panel, full Unicode 16.0 + CLDR English dataset (1,905 emoji across 9 groups),
/// virtualized 9-column × 36px cell grid (288px viewport rendering only visible rows + 2 overscan rows),
/// pinned sticky section headers with push-off motion, instant inverted-index search,
/// 6-tone Fitzpatrick selector with ZWJ/VS16 &amp; version-aware composition, gliding spring category tabs,
/// LRU recent picks, full keyboard grid navigation, and isolated 40px hover preview footer.
/// </summary>
public sealed partial class EmojiPicker : Component
{
    private const string ToneHandGlyph = "✋";
    private const int ToneCount = 6;
    private const double DefaultInnerWidth = 334.0; // 352px panel - 16px padding - 2px border

    private static readonly EmojiSkinTone[] s_allTones =
    [
        EmojiSkinTone.Default,
        EmojiSkinTone.Light,
        EmojiSkinTone.MediumLight,
        EmojiSkinTone.Medium,
        EmojiSkinTone.MediumDark,
        EmojiSkinTone.Dark,
    ];

    // ---- Reactive panel-level state (ONLY mutated in event handlers / public methods, NEVER in Build!) ----
    private readonly State<string?> _localQuery = new((string?)null);
    private readonly State<EmojiSkinTone?> _localSkinTone = new((EmojiSkinTone?)null);
    private readonly State<bool> _tonesOpen = new(false);
    private readonly State<int> _toneFocusIndex = new(0);
    private readonly State<List<string>?> _localRecents = new((List<string>?)null);

    // ---- Isolated child-component revision ticks (NEVER mutated in Build; mutated only on hover/scroll/keys!) ----
    private readonly State<int> _previewTick = new(0);
    private readonly State<int> _windowTick = new(0);
    private readonly State<int> _activeCellTick = new(0);
    private readonly State<int> _stickyTick = new(0);
    private readonly State<int> _tabTick = new(0);

    // ---- Shared plain-field model read by isolated child components ----
    private readonly EmojiGridLayout _layout = new();
    private readonly ScrollController _scrollController = new();
    private readonly Ref<Element> _searchInputRef = new();
    private readonly Ref<Element> _toneTriggerRef = new();
    private readonly Ref<Element> _toneStripRef = new();
    private readonly Ref<Element> _tabsRowRef = new();
    private readonly Ref<Element> _tabIndicatorRef = new();
    private readonly Ref<Element> _scrollRef = new();
    private readonly Ref<Element> _stickyHeaderRef = new();
    private readonly List<Ref<Element>> _tabRefs = new(10);

    private EmojiSpringDriver? _tabIndicatorSpring;
    private EmojiSpringDriver? _scrollSpring;
    private EmojiSpringDriver? _toneRevealSpring;

    // ---- Cached catalog & section computation ----
    private IReadOnlyList<EmojiEntry>? _customEntriesRef;
    private EmojiCatalogIndex? _customCatalog;
    private IReadOnlyList<EmojiPickerSection>? _browseSections;
    private EmojiCategory[] _tabCategories = Array.Empty<EmojiCategory>();
    private double _builtMaxVersion = double.NaN;
    private int _builtMaxRecent = -1;
    private EmojiPickerLabels? _builtLabels;
    private IReadOnlyList<string>? _builtRecentsRef;
    private IReadOnlyList<EmojiEntry>? _builtEntriesRef;
    private string? _lastBuiltQuery;
    private IReadOnlyList<EmojiPickerSection> _activeSections = Array.Empty<EmojiPickerSection>();

    // ---- Controlled prop tracking (plain fields — zero State writes in Build!) ----
    private bool _propTrackingReady;
    private EmojiSkinTone _lastPropSkinTone;
    private string? _lastPropSearchText;
    private IReadOnlyList<string>? _lastInitialRecentRef;
    private List<string> _effectiveRecents = new();

    // ---- Live viewport, hover, sticky header & active cell fields (read by children, updated without AW1005) ----
    private bool _scrollingToSection;
    private int _activeSection = -1;
    private int _activeIndex = -1;
    private bool _gridFocused;
    private EmojiPickerItem? _previewItem;
    private EmojiCategory _activeCategory = EmojiCategory.Smileys;
    private bool _stickyVisible;
    private string _stickyTitle = "";
    private double _indicatorX = double.NaN;
    private double _lastScrollTop;
    private int _renderedFirstRow;
    private int _renderedLastRow = -1;
    private EmojiSkinTone _currentTone;
    private string _currentQuery = "";
    private int _layoutRevision;

    // ---- Public API (100% backward compatible + full official TKCode.Arc surface) ----

    /// <summary>Optional custom emoji dataset; defaults to the full official Unicode 16.0 CLDR dataset (1,905 emoji).</summary>
    public IReadOnlyList<EmojiEntry>? Entries { get; set; }

    /// <summary>Placeholder text for the search input.</summary>
    public string SearchPlaceholder { get; set; } = "Search emoji...";

    /// <summary>Raised with the tone-adjusted glyph and descriptor when an emoji is picked.</summary>
    public Action<string, EmojiEntry>? OnSelect { get; set; }

    /// <summary>Raised with rich selection metadata (toned emoji, base emoji, name, category, entry) when picked.</summary>
    public Action<EmojiSelectedInfo>? OnEmojiSelected { get; set; }

    /// <summary>Active Fitzpatrick skin tone (default <see cref="EmojiSkinTone.Default"/>).</summary>
    public EmojiSkinTone SkinTone { get; set; } = EmojiSkinTone.Default;

    /// <summary>Raised when the user selects a skin tone.</summary>
    public Action<EmojiSkinTone>? OnSkinToneChanged { get; set; }

    /// <summary>Emoji and tone variants newer than this Unicode version are excluded (official default 15.0).</summary>
    public double MaxEmojiVersion { get; set; } = 15.0;

    /// <summary>Maximum number of recent emoji kept in LRU order (official default 24; 0 hides the Recent section).</summary>
    public int MaxRecent { get; set; } = 24;

    /// <summary>Optional initial recently-used emoji list (base or toned glyphs, most recent first).</summary>
    public IReadOnlyList<string>? InitialRecent { get; set; }

    /// <summary>Raised whenever the recent emoji list changes after a pick.</summary>
    public Action<IReadOnlyList<string>>? OnRecentChanged { get; set; }

    /// <summary>Optional controlled/initial search query.</summary>
    public string? SearchText { get; set; }

    /// <summary>Raised whenever the search query changes.</summary>
    public Action<string>? OnSearchTextChanged { get; set; }

    /// <summary>Whether the search bar and skin-tone selector are shown (default true).</summary>
    public bool IsSearchVisible { get; set; } = true;

    /// <summary>Whether the 40px hover preview footer is shown (default true).</summary>
    public bool IsPreviewVisible { get; set; } = true;

    /// <summary>Customizable English/localized labels matching official TKCode.Arc <c>EmojiPickerLabels</c>.</summary>
    private EmojiPickerLabels? _labelsOverride;
    [System.Diagnostics.CodeAnalysis.AllowNull]
    public EmojiPickerLabels Labels
    {
        get => _labelsOverride ?? EmojiPickerLabels.FromLocalization(ArcLocalization.ResolveManager(this));
        set { _labelsOverride = value; }
    }

    private EmojiPickerLabels EffectiveLabels =>
        _labelsOverride ?? EmojiPickerLabels.ResolveCached(ArcLocalization.ResolveManager(this));

    /// <summary>Additional CSS classes merged onto the outer panel.</summary>
    public string? Class { get; set; }

    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    // ---- Read-only state & virtualization telemetry ----

    /// <summary>Current recently-used emoji list (base glyphs, most recent first).</summary>
    public IReadOnlyList<string> Recent => _effectiveRecents;

    /// <summary>Currently active Fitzpatrick skin tone.</summary>
    public EmojiSkinTone CurrentSkinTone => _currentTone;

    /// <summary>Currently active category tab.</summary>
    public EmojiCategory ActiveCategory => _activeCategory;

    /// <summary>Total emoji currently indexed across all active sections.</summary>
    public int TotalEmojiCount => _layout.TotalEmojiCount;

    /// <summary>Total virtual rows (headers + 9-column emoji rows) in the current layout.</summary>
    public int TotalRowCount => _layout.Rows.Count;

    /// <summary>Number of virtual rows currently materialized in the viewport DOM window.</summary>
    public int RenderedRowCount => _renderedLastRow >= _renderedFirstRow ? (_renderedLastRow - _renderedFirstRow + 1) : 0;

    /// <summary>Number of emoji cells currently materialized in the viewport DOM window.</summary>
    public int RenderedCellCount
    {
        get
        {
            if (_renderedLastRow < _renderedFirstRow || _layout.Rows.Count == 0)
            {
                return 0;
            }
            int sum = 0;
            int end = Math.Min(_renderedLastRow, _layout.Rows.Count - 1);
            for (int r = Math.Max(0, _renderedFirstRow); r <= end; r++)
            {
                var row = _layout.Rows[r];
                if (!row.IsHeader)
                {
                    sum += row.Count;
                }
            }
            return sum;
        }
    }

    /// <summary>Moves keyboard focus to the search input (or the grid when search is hidden).</summary>
    public void FocusSearch()
    {
        if (IsSearchVisible && _searchInputRef.Current is { } input)
        {
            input.Focus();
        }
        else
        {
            _scrollRef.Current?.Focus();
        }
    }

    /// <summary>Scrolls the grid to <paramref name="category"/> and activates its first emoji (clears search first).</summary>
    public void ScrollToCategory(EmojiCategory category)
    {
        if (!string.IsNullOrEmpty(_currentQuery))
        {
            SetQuery("");
        }

        // Ensure layout reflects non-search browse sections immediately
        EnsureLayout(_currentQuery, _effectiveRecents, EffectiveLabels, MaxEmojiVersion);

        int sectionIndex = _layout.IndexOfSection(category);
        if (sectionIndex < 0)
        {
            return;
        }

        EmojiCategory resolvedCategory = _layout.Sections[sectionIndex].Category;
        SetActiveCell(sectionIndex, 0, bringIntoView: false);
        SetActiveTab(resolvedCategory, animate: true);

        double targetY = _layout.SectionTop(sectionIndex);
        ScrollGridTo(targetY);
    }

    protected override void OnUnmount()
    {
        _tabIndicatorSpring?.Dispose();
        _tabIndicatorSpring = null;
        _scrollSpring?.Dispose();
        _scrollSpring = null;
        _toneRevealSpring?.Dispose();
        _toneRevealSpring = null;
        _scrollController.Stop();

        _customEntriesRef = null;
        _customCatalog = null;
        _browseSections = null;
        _builtRecentsRef = null;
        _builtEntriesRef = null;
        _builtLabels = null;
        _activeSections = Array.Empty<EmojiPickerSection>();
        _tabCategories = Array.Empty<EmojiCategory>();
        _tabRefs.Clear();
    }

    protected override Node Build()
    {
        // Read reactive state (ZERO State writes inside Build!)
        string? localQuery = _localQuery.Value;
        EmojiSkinTone? localTone = _localSkinTone.Value;
        bool tonesOpen = _tonesOpen.Value;
        int toneFocus = _toneFocusIndex.Value;
        List<string>? localRecents = _localRecents.Value;

        // Resolve effective query / tone / recents with controlled-prop override support
        if (!_propTrackingReady)
        {
            _propTrackingReady = true;
            _lastPropSkinTone = SkinTone;
            _lastPropSearchText = SearchText;
        }
        else
        {
            if (SkinTone != _lastPropSkinTone)
            {
                _lastPropSkinTone = SkinTone;
                localTone = null;
            }
            if (!string.Equals(SearchText, _lastPropSearchText, StringComparison.Ordinal))
            {
                _lastPropSearchText = SearchText;
                localQuery = null;
            }
        }

        string rawQuery = localQuery ?? SearchText ?? "";
        EmojiSkinTone tone = localTone ?? SkinTone;
        _currentQuery = rawQuery;
        _currentTone = tone;

        if (localRecents is not null)
        {
            _effectiveRecents = localRecents;
        }
        else if (!ReferenceEquals(_lastInitialRecentRef, InitialRecent))
        {
            _lastInitialRecentRef = InitialRecent;
            _effectiveRecents = NormalizeInitialRecents(InitialRecent, MaxRecent);
        }

        _ = _labelsOverride is null ? EmojiPickerLabels.ResolveCached(ArcLocalization.ResolveManager(this)) : null;
        var labels = EffectiveLabels;
        double maxVersion = MaxEmojiVersion;
        bool isSearching = !string.IsNullOrWhiteSpace(rawQuery);

        // Build / reuse cached sections + virtual row layout (pure field updates, zero State writes)
        EnsureLayout(rawQuery, _effectiveRecents, labels, maxVersion);

        bool noResults = isSearching && _layout.TotalEmojiCount == 0;
        var panelChildren = new NodeList(4);

        // 1. Search bar + skin tone trigger (+ spring-revealed 6-tone selector strip)
        if (IsSearchVisible)
        {
            panelChildren.Add(BuildSearchHeader(rawQuery, tone, tonesOpen, labels, maxVersion));
            if (tonesOpen)
            {
                panelChildren.Add(BuildSkinToneStrip(tone, toneFocus, labels, maxVersion));
            }
        }

        // 2. Category tab strip (official Lucide glyphs + zero-DOM-rebuild spring indicator bar)
        if (_tabCategories.Length > 0)
        {
            panelChildren.Add(BuildCategoryTabs(isSearching, labels));
        }

        // 3. Virtualized 9-column × 36px scrolling grid (288px height) + sticky pinned header
        panelChildren.Add(BuildVirtualizedGridHost(noResults, tone, maxVersion, labels));

        // 4. 40px hover preview footer (isolated component — hover never rebuilds the grid!)
        if (IsPreviewVisible)
        {
            panelChildren.Add(new EmojiPreviewFooter
            {
                Owner = this,
                PreviewTick = _previewTick,
                LayoutRevision = _layoutRevision,
                SkinTone = tone,
                MaxEmojiVersion = maxVersion,
                Labels = labels,
            });
        }

        var panel = new Div { Children = panelChildren };
        panel.Attributes["data-searching"] = isSearching ? "true" : "false";
        panel.Attributes["data-no-results"] = noResults ? "true" : "false";
        panel.Attributes["data-tones-open"] = tonesOpen ? "true" : "false";
        panel.Attributes["data-skin-tone"] = tone.ToString().ToLowerInvariant();
        panel.Attributes["data-active-category"] = _activeCategory.ToString().ToLowerInvariant();
        panel.Attributes["data-emoji-count"] = _layout.TotalEmojiCount.ToString(CultureInfo.InvariantCulture);

        return ArcProParts.Style(
            panel,
            "arc-emoji-picker",
            "flex w-[352px] flex-col gap-1.5 rounded-panel border border-border bg-surface-raised p-2 shadow-floating text-foreground select-none",
            Class,
            Rest);
    }

    // ---- Section & Virtual Layout Management (pure, zero State<T> writes!) ----

    private List<string> NormalizeInitialRecents(IReadOnlyList<string>? initial, int maxRecent)
    {
        if (initial is not { Count: > 0 } || maxRecent <= 0)
        {
            return new List<string>();
        }
        EnsureCatalogIndexed();
        var list = new List<string>(Math.Min(maxRecent, initial.Count));
        for (int i = 0; i < initial.Count && list.Count < maxRecent; i++)
        {
            string normalized = FindItem(initial[i])?.Emoji ?? initial[i];
            if (!string.IsNullOrEmpty(normalized) && !list.Contains(normalized))
            {
                list.Add(normalized);
            }
        }
        return list;
    }

    private void EnsureLayout(string rawQuery, IReadOnlyList<string> recents, EmojiPickerLabels labels, double maxVersion)
    {
        EnsureCatalogIndexed();

        bool browseDirty = _browseSections is null
            || !ReferenceEquals(_builtEntriesRef, Entries)
            || !ReferenceEquals(_builtRecentsRef, recents)
            || !ReferenceEquals(_builtLabels, labels)
            || !_builtMaxVersion.Equals(maxVersion)
            || _builtMaxRecent != MaxRecent;

        if (browseDirty)
        {
            _browseSections = BuildBrowseSections(recents, labels, maxVersion);
            _builtEntriesRef = Entries;
            _builtRecentsRef = recents;
            _builtLabels = labels;
            _builtMaxVersion = maxVersion;
            _builtMaxRecent = MaxRecent;
            _lastBuiltQuery = null;

            var cats = new EmojiCategory[_browseSections.Count];
            for (int i = 0; i < _browseSections.Count; i++)
            {
                cats[i] = _browseSections[i].Category;
            }
            _tabCategories = cats;
            while (_tabRefs.Count < cats.Length)
            {
                _tabRefs.Add(new Ref<Element>());
            }
        }

        string trimmedQuery = rawQuery.Trim();
        if (!browseDirty && string.Equals(_lastBuiltQuery, trimmedQuery, StringComparison.Ordinal))
        {
            return;
        }

        _lastBuiltQuery = trimmedQuery;
        if (trimmedQuery.Length > 0)
        {
            var catalog = _customCatalog ?? EmojiPickerData.Official;
            var hits = EmojiPickerData.Search(trimmedQuery, catalog, maxVersion);
            _activeSections = hits.Count > 0
                ? [new EmojiPickerSection(EmojiCategory.Recent, labels.SearchResults, hits)]
                : Array.Empty<EmojiPickerSection>();
        }
        else
        {
            _activeSections = _browseSections!;
        }

        _layout.Build(_activeSections);
        _layoutRevision++;

        // Reset scroll & virtual window cleanly when sections change
        _scrollSpring?.Stop();
        _scrollingToSection = false;
        _lastScrollTop = 0;
        _scrollController.JumpTo(0, 0);

        var (firstRow, lastRow) = _layout.VisibleRange(0, EmojiGridLayout.GridHeight);
        _renderedFirstRow = firstRow;
        _renderedLastRow = lastRow;
        _stickyVisible = false;
        _stickyTitle = "";

        var (fs, fi) = _layout.FirstItem();
        _activeSection = fs;
        _activeIndex = fi;
        _previewItem = _layout.GetItem(fs, fi);

        if (trimmedQuery.Length == 0 && _tabCategories.Length > 0)
        {
            if (Array.IndexOf(_tabCategories, _activeCategory) < 0)
            {
                _activeCategory = _tabCategories[0];
                _indicatorX = double.NaN;
            }
        }
    }

    private void EnsureCatalogIndexed()
    {
        if (Entries is { Count: > 0 })
        {
            if (!ReferenceEquals(_customEntriesRef, Entries) || _customCatalog is null)
            {
                _customEntriesRef = Entries;
                _customCatalog = EmojiPickerData.AdaptCustomCatalog(Entries);
            }
        }
        else if (_customEntriesRef is not null)
        {
            _customEntriesRef = null;
            _customCatalog = null;
        }
    }

    private IReadOnlyList<EmojiPickerSection> BuildBrowseSections(IReadOnlyList<string> recents, EmojiPickerLabels labels, double maxVersion)
    {
        var sections = new List<EmojiPickerSection>(10);

        if (MaxRecent > 0 && recents.Count > 0)
        {
            var recentItems = new List<EmojiPickerItem>(Math.Min(MaxRecent, recents.Count));
            for (int i = 0; i < recents.Count && recentItems.Count < MaxRecent; i++)
            {
                var found = FindItem(recents[i]);
                if (found is not null && found.Version <= maxVersion && !recentItems.Contains(found))
                {
                    recentItems.Add(found);
                }
            }
            if (recentItems.Count > 0)
            {
                sections.Add(new EmojiPickerSection(EmojiCategory.Recent, labels.Category(EmojiCategory.Recent), recentItems));
            }
        }

        if (_customCatalog is not null)
        {
            var items = _customCatalog.Items;
            var byCat = new Dictionary<EmojiCategory, List<EmojiPickerItem>>();
            var catOrder = new List<EmojiCategory>();
            for (int i = 0; i < items.Length; i++)
            {
                var item = items[i];
                if (!byCat.TryGetValue(item.Category, out var list))
                {
                    list = new List<EmojiPickerItem>();
                    byCat[item.Category] = list;
                    catOrder.Add(item.Category);
                }
                list.Add(item);
            }
            for (int i = 0; i < catOrder.Count; i++)
            {
                var cat = catOrder[i];
                sections.Add(new EmojiPickerSection(cat, labels.Category(cat), byCat[cat]));
            }
            return sections;
        }

        var groups = new List<EmojiPickerItem>[EmojiPickerData.OfficialGroups.Length];
        for (int i = 0; i < groups.Length; i++)
        {
            groups[i] = new List<EmojiPickerItem>(256);
        }

        var all = EmojiPickerData.Official.Items;
        for (int i = 0; i < all.Length; i++)
        {
            var item = all[i];
            if (item.Version <= maxVersion)
            {
                int groupIdx = (int)item.Category - 1;
                if ((uint)groupIdx < (uint)groups.Length)
                {
                    groups[groupIdx].Add(item);
                }
            }
        }

        for (int i = 0; i < groups.Length; i++)
        {
            if (groups[i].Count > 0)
            {
                var cat = EmojiPickerData.OfficialGroups[i];
                sections.Add(new EmojiPickerSection(cat, labels.Category(cat), groups[i]));
            }
        }

        return sections;
    }

    private EmojiPickerItem? FindItem(string glyph)
    {
        if (string.IsNullOrEmpty(glyph))
        {
            return null;
        }
        if (_customCatalog is not null)
        {
            if (_customCatalog.ByForm.TryGetValue(glyph, out var hit))
            {
                return hit;
            }
            if (glyph.IndexOf('\uFE0F') >= 0 && _customCatalog.ByForm.TryGetValue(glyph.Replace("\uFE0F", string.Empty, StringComparison.Ordinal), out hit))
            {
                return hit;
            }
        }
        return EmojiPickerData.Find(glyph);
    }

    // ---- Sub-tree Builders ----

    private Div BuildSearchHeader(string rawQuery, EmojiSkinTone tone, bool tonesOpen, EmojiPickerLabels labels, double maxVersion)
    {
        string placeholder = !string.Equals(SearchPlaceholder, "Search emoji...", StringComparison.Ordinal) || ReferenceEquals(labels, EmojiPickerLabels.Default)
            ? SearchPlaceholder
            : labels.Search;

        var searchInput = new UIInput
        {
            Ref = _searchInputRef,
            Value = rawQuery,
            Placeholder = placeholder,
            Class = "h-8 w-full min-w-0 overflow-hidden bg-transparent text-[13px] text-foreground placeholder:text-muted outline-none",
            OnInput = e => SetQuery(e.Value),
            OnKeyDown = OnSearchKeyDown,
        };
        searchInput.Attributes["aria-label"] = labels.Search;
        searchInput.Attributes["data-slot"] = "arc-emoji-search";

        var searchChildren = new NodeList(3)
        {
            ArcProParts.Glyph(ArcIcons.Search, "size-3.5 text-muted shrink-0 pointer-events-none"),
            searchInput,
        };

        if (rawQuery.Length > 0)
        {
            var clearBtn = new UIButton
            {
                Class = "inline-flex size-5 shrink-0 items-center justify-center rounded-pill border-0 bg-transparent p-0 text-muted hover:text-foreground cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                OnClick = _ =>
                {
                    SetQuery("");
                    _searchInputRef.Current?.Focus();
                },
                Children = [ArcProParts.Glyph(ArcIcons.X, "size-3 pointer-events-none")],
            };
            clearBtn.Attributes["type"] = "button";
            clearBtn.Attributes["aria-label"] = "Clear search";
            clearBtn.Attributes["data-slot"] = "arc-emoji-search-clear";
            searchChildren.Add(clearBtn);
        }

        var searchWrap = new Div
        {
            Class = "flex flex-1 min-w-0 items-center gap-2 rounded-control border border-border bg-surface-muted/70 px-2.5 focus-within:border-border-strong focus-within:bg-surface transition-colors",
            Children = searchChildren,
        };

        string toneHand = EmojiPickerData.ApplyTone(ToneHandGlyph, tone, true, maxVersion);
        var toneTrigger = new UIButton
        {
            Ref = _toneTriggerRef,
            Class = ArcProParts.Cn(
                "inline-flex size-8 shrink-0 items-center justify-center overflow-hidden rounded-control border border-border bg-surface p-0 text-[18px] leading-none arc-press-96 hover:bg-surface-muted cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                tonesOpen ? "bg-surface-muted border-border-strong" : null),
            OnClick = _ => ToggleTonesOpen(!_tonesOpen.Peek()),
            OnKeyDown = OnToneKeyDown,
            Children = [new UIText(toneHand)],
        };
        toneTrigger.Attributes["type"] = "button";
        toneTrigger.Attributes["aria-label"] = labels.SkinTone + ": " + labels.Tone(tone);
        toneTrigger.Attributes["aria-expanded"] = tonesOpen ? "true" : "false";
        toneTrigger.Attributes["data-slot"] = "arc-emoji-tone-trigger";

        return new Div
        {
            Class = "flex items-center gap-1.5",
            Children = [searchWrap, toneTrigger],
        };
    }

    private Div BuildSkinToneStrip(EmojiSkinTone activeTone, int focusIdx, EmojiPickerLabels labels, double maxVersion)
    {
        var buttons = new NodeList(ToneCount);
        for (int i = 0; i < ToneCount; i++)
        {
            int idx = i;
            var tone = s_allTones[i];
            bool selected = tone == activeTone;
            bool kbFocused = idx == focusIdx;
            string hand = EmojiPickerData.ApplyTone(ToneHandGlyph, tone, true, maxVersion);

            var tb = new UIButton
            {
                Key = idx,
                Class = ArcProParts.Cn(
                    "inline-flex size-8 items-center justify-center rounded-control border-0 bg-transparent p-0 text-[18px] leading-none arc-press-96 transition-colors cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                    selected
                        ? "bg-accent-subtle ring-1 ring-accent"
                        : kbFocused ? "bg-surface-muted" : "hover:bg-surface-muted"),
                OnClick = _ => ChooseSkinTone(tone),
                OnKeyDown = OnToneKeyDown,
                Children = [new UIText(hand)],
            };
            tb.Attributes["type"] = "button";
            tb.Attributes["aria-label"] = labels.Tone(tone) + " skin tone";
            tb.Attributes["aria-pressed"] = selected ? "true" : "false";
            tb.Attributes["data-slot"] = "arc-emoji-tone";
            tb.Attributes["data-tone"] = tone.ToString().ToLowerInvariant();
            buttons.Add(tb);
        }

        var strip = new Div
        {
            Ref = _toneStripRef,
            Class = "flex items-center justify-between rounded-control border border-border-subtle bg-surface-muted/60 px-2 py-1",
            OnKeyDown = OnToneKeyDown,
            Children = buttons,
        };
        strip.Attributes["data-slot"] = "arc-emoji-tone-strip";
        strip.Attributes["role"] = "radiogroup";
        strip.Attributes["aria-label"] = labels.SkinTone;
        return strip;
    }

    private Node BuildCategoryTabs(bool isSearching, EmojiPickerLabels labels)
    {
        return new EmojiCategoryTabsView
        {
            Owner = this,
            TabTick = _tabTick,
            LayoutRevision = _layoutRevision,
            IsSearching = isSearching,
            Labels = labels,
        };
    }

    private Div BuildVirtualizedGridHost(bool noResults, EmojiSkinTone tone, double maxVersion, EmojiPickerLabels labels)
    {
        Node scrollChild;
        if (noResults)
        {
            var empty = new Div
            {
                Class = "flex h-full items-center justify-center text-xs text-muted",
                Children = [new UIText(labels.NoResults)],
            };
            empty.Attributes["data-slot"] = "arc-emoji-empty";
            scrollChild = empty;
        }
        else
        {
            scrollChild = new EmojiVirtualGrid
            {
                Owner = this,
                WindowTick = _windowTick,
                ActiveCellTick = _activeCellTick,
                LayoutRevision = _layoutRevision,
                SkinTone = tone,
                MaxEmojiVersion = maxVersion,
            };
        }

        var scrollViewport = new Div
        {
            Ref = _scrollRef,
            TabIndex = 0,
            ScrollController = _scrollController,
            Class = "h-full w-full overflow-y-auto overflow-x-hidden outline-none focus-visible:ring-1 focus-visible:ring-focus-ring rounded-control",
            OnScroll = OnGridScroll,
            OnWheel = OnGridWheel,
            OnKeyDown = OnGridKeyDown,
            OnFocus = _ => SetGridFocused(true),
            OnBlur = _ => SetGridFocused(false),
            Children = [scrollChild],
        };
        scrollViewport.Attributes["data-slot"] = "arc-emoji-grid";
        scrollViewport.Attributes["role"] = "grid";
        scrollViewport.Attributes["aria-label"] = labels.Grid;

        var hostChildren = new NodeList(2) { scrollViewport };
        if (!noResults)
        {
            hostChildren.Add(new EmojiPinnedHeader
            {
                Owner = this,
                StickyTick = _stickyTick,
                LayoutRevision = _layoutRevision,
            });
        }

        var host = new Div
        {
            Class = "relative h-[288px] overflow-hidden",
            Children = hostChildren,
        };
        host.Attributes["data-slot"] = "arc-emoji-grid-host";
        return host;
    }

    // ---- Event Handlers & Animations (ONLY place State<T> is mutated!) ----

    private void SetQuery(string next)
    {
        string normalized = next ?? "";
        if (string.Equals(_currentQuery, normalized, StringComparison.Ordinal))
        {
            return;
        }
        _currentQuery = normalized;
        _localQuery.Value = normalized;
        OnSearchTextChanged?.Invoke(normalized);
    }

    private void ToggleTonesOpen(bool open)
    {
        if (_tonesOpen.Peek() == open)
        {
            return;
        }
        _toneFocusIndex.Value = (int)_currentTone;
        _tonesOpen.Value = open;

        if (open)
        {
            _toneRevealSpring ??= new EmojiSpringDriver(ApplyToneStripStyle, initial: 0);
            _toneRevealSpring.Jump(0, notify: false);
            _toneRevealSpring.AnimateTo(Root?.Clock, 1.0, ArcSpring.Snappy);
        }
        else
        {
            _toneRevealSpring?.Stop();
        }
    }

    private void ApplyToneStripStyle(double progress)
    {
        if (_toneStripRef.Current is not { IsAttached: true } el)
        {
            return;
        }
        double p = Math.Clamp(progress, 0.0, 1.05);
        double op = Math.Clamp(progress, 0.0, 1.0);
        double scale = 0.94 + 0.06 * p;
        double ty = (1.0 - p) * -4.0;
        el.SetStyleOverride("opacity", op.ToString("0.###", CultureInfo.InvariantCulture));
        el.SetStyleOverride("transform", FormattableString.Invariant($"translateY({ty:0.##}px) scale({scale:0.###})"));
    }

    private void ChooseSkinTone(EmojiSkinTone tone)
    {
        bool changed = _currentTone != tone;
        _currentTone = tone;
        _localSkinTone.Value = tone;
        _toneFocusIndex.Value = (int)tone;
        ToggleTonesOpen(false);
        if (changed)
        {
            OnSkinToneChanged?.Invoke(tone);
            _previewTick.Value = _previewTick.Peek() + 1;
        }
    }

    private void OnCellHover(EmojiPickerItem item, int sectionIndex, int itemIndex)
    {
        _activeSection = sectionIndex;
        _activeIndex = itemIndex;
        if (!ReferenceEquals(_previewItem, item))
        {
            _previewItem = item;
            _previewTick.Value = _previewTick.Peek() + 1;
        }
    }

    private void SelectEmoji(EmojiPickerItem item)
    {
        var tone = _currentTone;
        string rendered = item.Display(tone, MaxEmojiVersion);

        if (MaxRecent > 0)
        {
            int cap = Math.Max(0, MaxRecent);
            var next = new List<string>(Math.Min(cap, _effectiveRecents.Count + 1)) { item.Emoji };
            for (int i = 0; i < _effectiveRecents.Count && next.Count < cap; i++)
            {
                if (!string.Equals(_effectiveRecents[i], item.Emoji, StringComparison.Ordinal))
                {
                    next.Add(_effectiveRecents[i]);
                }
            }
            _effectiveRecents = next;
            _localRecents.Value = next;
            OnRecentChanged?.Invoke(next);
        }

        OnSelect?.Invoke(rendered, item.Entry);
        OnEmojiSelected?.Invoke(new EmojiSelectedInfo(rendered, item.Emoji, item.Name, item.Category, item.Entry));
    }

    // ---- Scroll Virtualization, Sticky Header & Tab Sync ----

    private void OnGridScroll(ScrollEvent e) => SyncScrollOffset(e.Offset.Y);

    private void OnGridWheel(WheelEvent e)
    {
        if (_scrollSpring is { IsAnimating: true })
        {
            _scrollSpring.Stop();
            _scrollingToSection = false;
        }
    }

    private void SyncScrollOffset(double scrollTop)
    {
        _lastScrollTop = Math.Max(0, scrollTop);
        double viewportH = _scrollRef.Current?.BoundingRect.Height is > 32f and var h
            ? h
            : EmojiGridLayout.GridHeight;

        // 1. Update virtual row window ONLY when crossing a row boundary (zero DOM churn!)
        var (firstRow, lastRow) = _layout.VisibleRange(_lastScrollTop, viewportH);
        if (firstRow != _renderedFirstRow || lastRow != _renderedLastRow)
        {
            _renderedFirstRow = firstRow;
            _renderedLastRow = lastRow;
            _windowTick.Value = _windowTick.Peek() + 1;
        }

        // 2. Update sticky pinned section header + push-off transform (direct SetStyleOverride!)
        var (pinnedVisible, pinnedSec, translateY) = _layout.PinnedHeaderState(_lastScrollTop);
        string title = pinnedVisible && pinnedSec >= 0 && pinnedSec < _layout.Sections.Count
            ? _layout.Sections[pinnedSec].Title
            : "";
        if (_stickyVisible != pinnedVisible || !string.Equals(_stickyTitle, title, StringComparison.Ordinal))
        {
            _stickyVisible = pinnedVisible;
            _stickyTitle = title;
            _stickyTick.Value = _stickyTick.Peek() + 1;
        }
        if (_stickyHeaderRef.Current is { IsAttached: true } headerEl)
        {
            headerEl.SetStyleOverride("transform", FormattableString.Invariant($"translateY({translateY:0.##}px)"));
        }

        // 3. Sync active category tab on user scroll (skip while searching or during programmatic jump)
        if (!_scrollingToSection && string.IsNullOrWhiteSpace(_currentQuery) && _layout.Sections.Count > 0)
        {
            int secIdx = _layout.SectionAt(_lastScrollTop + 1.0);
            if (secIdx >= 0 && secIdx < _layout.Sections.Count)
            {
                SetActiveTab(_layout.Sections[secIdx].Category, animate: true);
            }
        }
    }

    private void ScrollGridTo(double targetY)
    {
        double viewportH = _scrollRef.Current?.BoundingRect.Height is > 32f and var h
            ? h
            : EmojiGridLayout.GridHeight;
        double maxScroll = Math.Max(0, _layout.TotalHeight - viewportH);
        double clamped = Math.Clamp(targetY, 0, maxScroll);

        var motion = ArcThemeManager.Peek().MotionLevel;
        var clock = Root?.Clock;
        if (motion != ArcMotionLevel.Full || clock is null)
        {
            _scrollSpring?.Stop();
            _scrollingToSection = false;
            _scrollController.JumpTo(0, clamped);
            SyncScrollOffset(clamped);
            return;
        }

        _scrollSpring ??= new EmojiSpringDriver(v =>
        {
            _scrollController.JumpTo(0, v);
            SyncScrollOffset(v);
        }, _lastScrollTop);

        if (!_scrollSpring.IsAnimating)
        {
            _scrollSpring.Jump(_scrollController.OffsetY, notify: false);
        }

        _scrollingToSection = true;
        _scrollSpring.AnimateTo(clock, clamped, ArcSpring.Smooth, () =>
        {
            _scrollingToSection = false;
            SyncScrollOffset(clamped);
        });
    }

    private void SetActiveTab(EmojiCategory category, bool animate)
    {
        if (_activeCategory == category || Array.IndexOf(_tabCategories, category) < 0)
        {
            return;
        }
        _activeCategory = category;
        _tabTick.Value = _tabTick.Peek() + 1;

        double targetX = ComputeIndicatorX(category);
        if (!animate || double.IsNaN(_indicatorX) || Root?.Clock is not { } clock || ArcThemeManager.Peek().MotionLevel != ArcMotionLevel.Full)
        {
            _tabIndicatorSpring?.Stop();
            _indicatorX = targetX;
            ApplyIndicatorTransform(targetX);
            return;
        }

        _tabIndicatorSpring ??= new EmojiSpringDriver(x =>
        {
            _indicatorX = x;
            ApplyIndicatorTransform(x);
        }, _indicatorX);

        if (!_tabIndicatorSpring.IsAnimating)
        {
            _tabIndicatorSpring.Jump(_indicatorX, notify: false);
        }
        _tabIndicatorSpring.AnimateTo(clock, targetX, ArcSpring.Snappy);
    }

    private double GetTabsStripWidth()
        => _tabsRowRef.Current?.BoundingRect.Width is > 40f and var w ? w : DefaultInnerWidth;

    private double ComputeIndicatorWidth()
    {
        if (_tabCategories.Length == 0)
        {
            return 16.0;
        }
        double pitch = GetTabsStripWidth() / _tabCategories.Length;
        double tabSize = Math.Min(EmojiGridLayout.TabSize, pitch);
        return Math.Max(12.0, tabSize * 0.5);
    }

    private double ComputeIndicatorX(EmojiCategory category)
    {
        if (_tabCategories.Length == 0)
        {
            return 0;
        }
        int idx = Array.IndexOf(_tabCategories, category);
        if (idx < 0)
        {
            idx = 0;
        }
        double width = GetTabsStripWidth();
        double pitch = width / _tabCategories.Length;
        double barW = ComputeIndicatorWidth();
        return idx * pitch + (pitch - barW) * 0.5;
    }

    private void ApplyIndicatorTransform(double x)
    {
        if (_tabIndicatorRef.Current is { IsAttached: true } el)
        {
            el.SetStyleOverride("transform", FormattableString.Invariant($"translateX({x:0.##}px)"));
        }
    }

    // ---- Keyboard Navigation (1:1 with TKCode.Arc) ----

    private void OnSearchKeyDown(KeyEvent e)
    {
        if (e.Key == "Escape")
        {
            if (_tonesOpen.Peek())
            {
                e.PreventDefault();
                ToggleTonesOpen(false);
            }
            else if (!string.IsNullOrEmpty(_currentQuery))
            {
                e.PreventDefault();
                SetQuery("");
            }
            return;
        }
        if (e.Key == "ArrowDown")
        {
            e.PreventDefault();
            if (_activeSection < 0)
            {
                var (fs, fi) = _layout.FirstItem();
                if (fs >= 0)
                {
                    SetActiveCell(fs, fi, bringIntoView: true);
                }
            }
            _scrollRef.Current?.Focus();
            SetGridFocused(true);
            return;
        }
        if (e.Key == "Enter" && !string.IsNullOrWhiteSpace(_currentQuery))
        {
            if (_layout.GetItem(_activeSection, _activeIndex) is { } active)
            {
                e.PreventDefault();
                SelectEmoji(active);
            }
        }
    }

    private void OnToneKeyDown(KeyEvent e)
    {
        bool open = _tonesOpen.Peek();
        if (!open)
        {
            if (e.Key is "Enter" or " " or "ArrowDown")
            {
                e.PreventDefault();
                ToggleTonesOpen(true);
            }
            return;
        }

        int focus = _toneFocusIndex.Peek();
        switch (e.Key)
        {
            case "ArrowLeft":
                e.PreventDefault();
                _toneFocusIndex.Value = Math.Max(0, focus - 1);
                break;
            case "ArrowRight":
                e.PreventDefault();
                _toneFocusIndex.Value = Math.Min(ToneCount - 1, focus + 1);
                break;
            case "Home":
                e.PreventDefault();
                _toneFocusIndex.Value = 0;
                break;
            case "End":
                e.PreventDefault();
                _toneFocusIndex.Value = ToneCount - 1;
                break;
            case "Enter":
            case " ":
                e.PreventDefault();
                ChooseSkinTone(s_allTones[Math.Clamp(focus, 0, ToneCount - 1)]);
                _toneTriggerRef.Current?.Focus();
                break;
            case "Escape":
                e.PreventDefault();
                ToggleTonesOpen(false);
                _toneTriggerRef.Current?.Focus();
                break;
        }
    }

    private void OnTabsKeyDown(KeyEvent e)
    {
        if (_tabCategories.Length == 0)
        {
            return;
        }
        int current = Array.IndexOf(_tabCategories, _activeCategory);
        if (current < 0)
        {
            current = 0;
        }

        int next = e.Key switch
        {
            "ArrowLeft" => (current - 1 + _tabCategories.Length) % _tabCategories.Length,
            "ArrowRight" => (current + 1) % _tabCategories.Length,
            "Home" => 0,
            "End" => _tabCategories.Length - 1,
            "Enter" or " " => current,
            _ => -1,
        };
        if (next < 0)
        {
            return;
        }
        e.PreventDefault();
        ScrollToCategory(_tabCategories[next]);
        if (next < _tabRefs.Count)
        {
            _tabRefs[next].Current?.Focus();
        }
    }

    private void OnGridKeyDown(KeyEvent e)
    {
        if (e.Key == "Escape")
        {
            if (_tonesOpen.Peek())
            {
                e.PreventDefault();
                ToggleTonesOpen(false);
            }
            else if (!string.IsNullOrEmpty(_currentQuery))
            {
                e.PreventDefault();
                SetQuery("");
                _searchInputRef.Current?.Focus();
            }
            return;
        }

        if (e.Key is "Enter" or " ")
        {
            if (_layout.GetItem(_activeSection, _activeIndex) is { } active)
            {
                e.PreventDefault();
                SelectEmoji(active);
            }
            return;
        }

        if (_layout.TotalEmojiCount == 0)
        {
            return;
        }

        if (_activeSection < 0)
        {
            var (fs, fi) = _layout.FirstItem();
            if (fs >= 0)
            {
                e.PreventDefault();
                SetActiveCell(fs, fi, bringIntoView: true);
            }
            return;
        }

        bool ctrl = (e.Modifiers & (KeyModifiers.Control | KeyModifiers.Meta)) != 0;
        int pageRows = Math.Max(1, (int)Math.Floor(EmojiGridLayout.GridHeight / EmojiGridLayout.CellSize) - 1);

        var target = e.Key switch
        {
            "ArrowLeft" => _layout.Step(_activeSection, _activeIndex, -1),
            "ArrowRight" => _layout.Step(_activeSection, _activeIndex, 1),
            "ArrowUp" => _layout.Vertical(_activeSection, _activeIndex, -1),
            "ArrowDown" => _layout.Vertical(_activeSection, _activeIndex, 1),
            "Home" when ctrl => _layout.FirstItem(),
            "End" when ctrl => _layout.LastItem(),
            "Home" => _layout.RowEdge(_activeSection, _activeIndex, start: true),
            "End" => _layout.RowEdge(_activeSection, _activeIndex, start: false),
            "PageUp" => _layout.Vertical(_activeSection, _activeIndex, -pageRows),
            "PageDown" => _layout.Vertical(_activeSection, _activeIndex, pageRows),
            _ => (-2, -2),
        };

        if (target.Item1 == -2)
        {
            return;
        }

        e.PreventDefault();
        if (target.Item1 >= 0)
        {
            SetActiveCell(target.Item1, target.Item2, bringIntoView: true);
        }
    }

    private void SetGridFocused(bool focused)
    {
        if (_gridFocused == focused)
        {
            return;
        }
        _gridFocused = focused;
        if (focused && _activeSection < 0)
        {
            var (fs, fi) = _layout.FirstItem();
            _activeSection = fs;
            _activeIndex = fi;
        }
        _activeCellTick.Value = _activeCellTick.Peek() + 1;
    }

    private void SetActiveCell(int section, int index, bool bringIntoView)
    {
        _activeSection = section;
        _activeIndex = index;
        _activeCellTick.Value = _activeCellTick.Peek() + 1;

        var item = _layout.GetItem(section, index);
        if (!ReferenceEquals(_previewItem, item))
        {
            _previewItem = item;
            _previewTick.Value = _previewTick.Peek() + 1;
        }

        if (bringIntoView && section >= 0)
        {
            var (top, bottom) = _layout.CellVerticalBounds(section, index);
            double desiredTop = Math.Max(0, top - EmojiGridLayout.HeaderHeight);
            double viewportH = _scrollRef.Current?.BoundingRect.Height is > 32f and var h
                ? h
                : EmojiGridLayout.GridHeight;
            double offset = _lastScrollTop;
            if (desiredTop < offset)
            {
                _scrollSpring?.Stop();
                _scrollController.JumpTo(0, desiredTop);
                SyncScrollOffset(desiredTop);
            }
            else if (bottom > offset + viewportH)
            {
                double nextOffset = bottom - viewportH;
                _scrollSpring?.Stop();
                _scrollController.JumpTo(0, nextOffset);
                SyncScrollOffset(nextOffset);
            }
        }
    }

    /// <summary>Total official Unicode 16.0 emoji shipped in the built-in dataset.</summary>
    public static int DefaultEmojiCount => EmojiPickerData.All.Count;

    /// <summary>Searches the built-in Unicode emoji catalog using the precomputed inverted index.</summary>
    public static IReadOnlyList<EmojiEntry> SearchCatalog(string query, double maxEmojiVersion = 15.0)
    {
        var hits = EmojiPickerData.Search(query, EmojiPickerData.Official, maxEmojiVersion);
        if (hits.Count == 0)
        {
            return Array.Empty<EmojiEntry>();
        }
        var entries = new EmojiEntry[hits.Count];
        for (int i = 0; i < hits.Count; i++)
        {
            entries[i] = hits[i].Entry;
        }
        return entries;
    }

    /// <summary>Applies a Fitzpatrick skin tone to <paramref name="glyph"/> using the official Unicode table (ZWJ/VS16 &amp; version aware).</summary>
    public static string ApplySkinTone(string glyph, EmojiSkinTone tone, double maxEmojiVersion = 15.0)
        => EmojiPickerData.ApplyTone(glyph, tone, supportsSkinTone: false, maxVersion: maxEmojiVersion);

    /// <summary>Backward-compatible internal helper delegating to <see cref="EmojiPickerData.ApplyTone"/>.</summary>
    internal static string ApplyTone(string glyph, int toneIndex, bool supportsSkinTone)
    {
        if (toneIndex <= 0 || toneIndex >= ToneCount)
        {
            return glyph;
        }
        return EmojiPickerData.ApplyTone(glyph, (EmojiSkinTone)toneIndex, supportsSkinTone);
    }

    // ---- Isolated Sub-components (hover/scroll/tab/sticky updates NEVER rebuild the outer picker) ----

    private sealed partial class EmojiCategoryTabsView : Component
    {
        public EmojiPicker? Owner { get; set; }
        public State<int>? TabTick { get; set; }
        public int LayoutRevision { get; set; }
        public bool IsSearching { get; set; }
        public EmojiPickerLabels Labels { get; set; } = EmojiPickerLabels.Default;

        protected override Node Build()
        {
            _ = TabTick?.Value;
            var owner = Owner;
            if (owner is null || owner._tabCategories.Length == 0)
            {
                return new Fragment();
            }

            var categories = owner._tabCategories;
            var activeCat = owner._activeCategory;
            var children = new NodeList(categories.Length + 1);

            for (int i = 0; i < categories.Length; i++)
            {
                var cat = categories[i];
                bool selected = !IsSearching && cat == activeCat;
                string label = Labels.Category(cat);
                var tabBtn = new UIButton
                {
                    Key = cat.ToString(),
                    Ref = i < owner._tabRefs.Count ? owner._tabRefs[i] : null,
                    Class = ArcProParts.Cn(
                        "relative z-10 inline-flex h-8 flex-1 items-center justify-center rounded-control border-0 bg-transparent p-0 arc-press-96 transition-colors cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring hover:bg-surface-muted/80",
                        selected ? "text-foreground" : "text-muted hover:text-foreground"),
                    OnClick = _ => owner.ScrollToCategory(cat),
                    OnKeyDown = owner.OnTabsKeyDown,
                    Children = [ArcProParts.Glyph(EmojiPickerIcons.ForCategory(cat), "size-[18px] pointer-events-none")],
                };
                tabBtn.Attributes["type"] = "button";
                tabBtn.Attributes["aria-label"] = label;
                tabBtn.Attributes["aria-pressed"] = selected ? "true" : "false";
                tabBtn.Attributes["data-slot"] = "arc-emoji-tab";
                tabBtn.Attributes["data-category"] = cat.ToString().ToLowerInvariant();
                children.Add(tabBtn);
            }

            if (!IsSearching)
            {
                double indicatorW = owner.ComputeIndicatorWidth();
                double indicatorX = double.IsNaN(owner._indicatorX)
                    ? owner.ComputeIndicatorX(activeCat)
                    : owner._indicatorX;

                var indicator = new Span
                {
                    Key = "__arc-emoji-tab-indicator",
                    Ref = owner._tabIndicatorRef,
                    Class = "pointer-events-none absolute bottom-0 left-0 h-[2px] rounded-pill bg-accent",
                    Style = FormattableString.Invariant($"width: {indicatorW:0.##}px; transform: translateX({indicatorX:0.##}px);"),
                };
                indicator.Attributes["aria-hidden"] = "true";
                indicator.Attributes["data-slot"] = "arc-emoji-tab-indicator";
                children.Add(indicator);
            }

            var strip = new Div
            {
                Ref = owner._tabsRowRef,
                Class = ArcProParts.Cn(
                    "relative flex h-9 items-center border-b border-border-subtle pb-1 transition-opacity",
                    IsSearching ? "opacity-50" : "opacity-100"),
                Children = children,
            };
            strip.Attributes["data-slot"] = "arc-emoji-tabs";
            strip.Attributes["role"] = "tablist";
            strip.Attributes["aria-label"] = Labels.Categories;
            return strip;
        }
    }

    private sealed partial class EmojiVirtualGrid : Component
    {
        public EmojiPicker? Owner { get; set; }
        public State<int>? WindowTick { get; set; }
        public State<int>? ActiveCellTick { get; set; }
        public int LayoutRevision { get; set; }
        public EmojiSkinTone SkinTone { get; set; }
        public double MaxEmojiVersion { get; set; } = 15.0;

        protected override Node Build()
        {
            _ = WindowTick?.Value;
            _ = ActiveCellTick?.Value;
            var owner = Owner;
            var layout = owner?._layout;

            if (owner is null || layout is null || layout.Rows.Count == 0 || owner._renderedLastRow < owner._renderedFirstRow)
            {
                return new Div { Style = "position: relative; height: 0px; width: 100%;" };
            }

            int first = Math.Max(0, owner._renderedFirstRow);
            int last = Math.Min(layout.Rows.Count - 1, owner._renderedLastRow);
            int activeSection = owner._activeSection;
            int activeIndex = owner._activeIndex;
            bool gridFocused = owner._gridFocused;

            var rows = layout.Rows;
            var sections = layout.Sections;
            var rowNodes = new NodeList(last - first + 1);

            for (int r = first; r <= last; r++)
            {
                var row = rows[r];
                var section = sections[row.SectionIndex];

                if (row.IsHeader)
                {
                    var headerRow = new Div
                    {
                        Key = "h-" + row.SectionIndex.ToString(CultureInfo.InvariantCulture),
                        Class = "flex items-center px-2 text-[12px] font-medium text-muted select-none",
                        Style = FormattableString.Invariant($"position: absolute; top: {row.Y:0.##}px; left: 0; right: 0; height: {row.Height:0.##}px;"),
                        Children = [new UIText(section.Title)],
                    };
                    headerRow.Attributes["data-slot"] = "arc-emoji-section-header";
                    headerRow.Attributes["data-category"] = section.Category.ToString().ToLowerInvariant();
                    rowNodes.Add(headerRow);
                    continue;
                }

                var cellNodes = new NodeList(row.Count);
                for (int c = 0; c < row.Count; c++)
                {
                    int itemIndex = row.StartIndex + c;
                    int sectionIndex = row.SectionIndex;
                    var item = section.Items[itemIndex];
                    string rendered = item.Display(SkinTone, MaxEmojiVersion);
                    bool isActiveKb = gridFocused && activeSection == sectionIndex && activeIndex == itemIndex;

                    var cell = new UIButton
                    {
                        Key = item.Order,
                        Class = isActiveKb
                            ? "inline-flex size-9 shrink-0 items-center justify-center rounded-[8px] border-0 bg-surface-muted ring-2 ring-focus-ring p-0 text-[22px] leading-none arc-press-95 cursor-pointer outline-none"
                            : "inline-flex size-9 shrink-0 items-center justify-center rounded-[8px] border-0 bg-transparent p-0 text-[22px] leading-none arc-press-95 hover:bg-surface-muted cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                        OnPointerEnter = _ => owner.OnCellHover(item, sectionIndex, itemIndex),
                        OnFocusIn = _ => owner.OnCellHover(item, sectionIndex, itemIndex),
                        OnClick = _ => owner.SelectEmoji(item),
                        Children = [new UIText(rendered)],
                    };
                    cell.Attributes["type"] = "button";
                    cell.Attributes["aria-label"] = item.DisplayName;
                    cell.Attributes["data-slot"] = "arc-emoji-cell";
                    cell.Attributes["data-emoji"] = item.Emoji;
                    cellNodes.Add(cell);
                }

                var emojiRow = new Div
                {
                    Key = "r-" + row.SectionIndex.ToString(CultureInfo.InvariantCulture) + "-" + row.StartIndex.ToString(CultureInfo.InvariantCulture),
                    Class = "flex items-center justify-start px-[5px]",
                    Style = FormattableString.Invariant($"position: absolute; top: {row.Y:0.##}px; left: 0; right: 0; height: {row.Height:0.##}px;"),
                    Children = cellNodes,
                };
                emojiRow.Attributes["data-slot"] = "arc-emoji-row";
                rowNodes.Add(emojiRow);
            }

            var canvas = new Div
            {
                Style = FormattableString.Invariant($"position: relative; height: {layout.TotalHeight:0.##}px; width: 100%;"),
                Children = rowNodes,
            };
            canvas.Attributes["data-slot"] = "arc-emoji-canvas";
            return canvas;
        }
    }

    private sealed partial class EmojiPinnedHeader : Component
    {
        public EmojiPicker? Owner { get; set; }
        public State<int>? StickyTick { get; set; }
        public int LayoutRevision { get; set; }

        protected override Node Build()
        {
            _ = StickyTick?.Value;
            var owner = Owner;
            if (owner is null || !owner._stickyVisible || string.IsNullOrEmpty(owner._stickyTitle))
            {
                return new Fragment();
            }

            var header = new Div
            {
                Ref = owner._stickyHeaderRef,
                Class = "pointer-events-none absolute top-0 left-0 right-0 z-10 flex h-[28px] items-center bg-surface-raised px-2 text-[12px] font-medium text-muted select-none",
                Children = [new UIText(owner._stickyTitle)],
            };
            header.Attributes["data-slot"] = "arc-emoji-sticky-header";
            header.Attributes["aria-hidden"] = "true";
            return header;
        }
    }

    private sealed partial class EmojiPreviewFooter : Component
    {
        private Func<string?>? _glyphGetter;
        private Func<string?>? _nameGetter;
        private Func<string?>? _metaGetter;

        public EmojiPicker? Owner { get; set; }
        public State<int>? PreviewTick { get; set; }
        public int LayoutRevision { get; set; }
        public EmojiSkinTone SkinTone { get; set; }
        public double MaxEmojiVersion { get; set; } = 15.0;
        public EmojiPickerLabels Labels { get; set; } = EmojiPickerLabels.Default;

        private string ComputeGlyph()
        {
            _ = PreviewTick?.Value;
            var owner = Owner;
            var item = owner?._previewItem;
            var tone = owner is not null ? owner._currentTone : SkinTone;
            return item is not null ? item.Display(tone, MaxEmojiVersion) : "";
        }

        private string ComputeName()
        {
            _ = PreviewTick?.Value;
            var item = Owner?._previewItem;
            return item is not null ? item.DisplayName : Labels.PreviewHint;
        }

        private string ComputeMeta()
        {
            _ = PreviewTick?.Value;
            var owner = Owner;
            var item = owner?._previewItem;
            if (item is null)
            {
                return "";
            }
            var tone = owner is not null ? owner._currentTone : SkinTone;
            double maxVer = MaxEmojiVersion;
            string meta = item.Shortcode;
            if (item.SupportsSkinToneAt(maxVer))
            {
                return meta.Length > 0
                    ? meta + " · " + Labels.Tone(tone)
                    : Labels.Tone(tone);
            }
            if (item.Keywords.Length > 0)
            {
                return meta.Length > 0
                    ? meta + " · " + item.Keywords
                    : item.Keywords;
            }
            return meta;
        }

        protected override Node Build()
        {
            _glyphGetter ??= ComputeGlyph;
            _nameGetter ??= ComputeName;
            _metaGetter ??= ComputeMeta;

            var glyphEl = new Span
            {
                Class = "inline-flex w-7 shrink-0 items-center justify-center text-[24px] leading-none",
                Children = [new UIText { BindContent = _glyphGetter }],
            };
            glyphEl.Attributes["data-slot"] = "arc-emoji-preview-glyph";
            glyphEl.Attributes["aria-hidden"] = "true";

            var nameEl = new UIText
            {
                BindContent = _nameGetter,
                Class = "truncate text-[12px] font-medium text-foreground",
            };
            nameEl.Attributes["data-slot"] = "arc-emoji-preview-name";

            var metaEl = new UIText
            {
                BindContent = _metaGetter,
                Class = "truncate text-[11px] text-muted",
            };
            metaEl.Attributes["data-slot"] = "arc-emoji-preview-meta";

            var footer = new Div
            {
                Class = "flex h-10 shrink-0 items-center gap-2.5 overflow-hidden border-t border-border-subtle px-1.5",
                Children =
                [
                    glyphEl,
                    new Div
                    {
                        Class = "flex min-w-0 flex-1 flex-col justify-center overflow-hidden",
                        Children = [nameEl, metaEl],
                    },
                ],
            };
            footer.Attributes["data-slot"] = "arc-emoji-preview";
            return footer;
        }
    }
}
