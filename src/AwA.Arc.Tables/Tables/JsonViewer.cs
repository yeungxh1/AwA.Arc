using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using AwA.Arc.Motion;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIInput = AwAUI.UI.Input;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc;

/// <summary>
/// High-performance 1:1 Arc JSON inspector powered by a zero-reflection <see cref="JsonDocument"/> tree model,
/// syntax-colored Light/Dark OKLCH primitives, collapsed summary previews, crisp vertical indent guide hairlines,
/// Expand All / Collapse All / DefaultExpandDepth, instant ancestor-preserving search with match stepping,
/// hover Copy-Value &amp; Copy-JSON-Path actions with Copy → Check confirmation, full WAI-ARIA tree keyboard
/// navigation, <see cref="ArcMotionLevel"/> compliance, and viewport row virtualization.
/// </summary>
public sealed partial class JsonViewer : Component
{
    private readonly JsonViewerProjectionEngine _engine = new();
    private readonly RowAccordionAnimator<JsonViewerRowModel> _accordion = new();
    private readonly HashSet<string> _expanded = new(StringComparer.Ordinal);
    private readonly HashSet<string> _closedWhileSearching = new(StringComparer.Ordinal);
    private readonly Dictionary<string, int> _pages = new(StringComparer.Ordinal);
    private string _closedNeedle = string.Empty;
    private string? _pendingExpandParent;

    private readonly State<int> _stateVersion = new(0);
    private readonly State<string> _uncontrolledQuery = new("");
    private readonly State<int> _matchIndex = new(0);
    private readonly State<string?> _activePath = new((string?)null);
    private readonly State<double> _scrollTop = new(0.0);
    private readonly State<string?> _copiedKey = new((string?)null);

    private string? _hoveredPath;
    private string? _lastActiveBranchId;
    private string? _lastCopiedKey;
    private readonly Dictionary<string, (Ref<Element> RowRef, Ref<Element>? ActionsRef)> _rowRefs = new(StringComparer.Ordinal);
    private readonly Dictionary<string, List<Ref<Element>>> _guideRefsByBranch = new(StringComparer.Ordinal);
    private readonly List<List<Ref<Element>>> _guideRefListPool = new();
    private readonly HashSet<Element> _overriddenRowEls = new();
    private readonly HashSet<Element> _overriddenActionEls = new();
    private readonly HashSet<Element> _overriddenGuideEls = new();
    private readonly KeyValuePair<string, string>[] _actionStyleBuf = new KeyValuePair<string, string>[2];
    private Action<string, Ref<Element>>? _registerGuideRefDelegate;
    private readonly Ref<Element> _bodyRef = new();

    private IDisposable? _copyResetTimer;
    private bool _readyNotified;
    private bool _hasMountedDoc;
    private int _docGeneration;
    private string? _resolvedActivePath;
    private JsonViewerViewportWindow _lastWindow;
    private JsonViewerPalette? _lastPalette;

    // ── Backward-compatible & TKCode.Arc parity properties ────────────────────────────────────

    /// <summary>Raw JSON text parsed via <see cref="JsonDocument"/>.</summary>
    public string Json { get; set; } = "{}";

    /// <summary>Optional <see cref="JsonNode"/> input (takes precedence over <see cref="Json"/>).</summary>
    public JsonNode? Value { get; set; }

    /// <summary>Optional <see cref="JsonElement"/> input (takes precedence over <see cref="Value"/> and <see cref="Json"/>).</summary>
    public JsonElement? Element { get; set; }

    /// <summary>Root name used when formatting JSON paths (default <c>"$"</c>, e.g. <c>$.user.roles[0]</c>).</summary>
    public string RootName { get; set; } = "$";

    /// <summary>Initial nesting depth expanded automatically when data loads (default 2).</summary>
    public int InitialExpandDepth { get; set; } = 2;

    /// <summary>Alias for <see cref="InitialExpandDepth"/> matching TKCode.Arc; overrides <see cref="InitialExpandDepth"/> when set.</summary>
    public int? DefaultExpandDepth { get; set; }

    /// <summary>Shows the search &amp; Expand/Collapse toolbar header (default true).</summary>
    public bool ShowToolbar { get; set; } = true;

    /// <summary>Shows the search input inside the toolbar (default true).</summary>
    public bool IsSearchable { get; set; } = true;

    /// <summary>When true (default), active search filters visible rows to matching nodes and their ancestors.</summary>
    public bool FilterMatchesOnly { get; set; } = true;

    /// <summary>Controlled search query. When null, search is managed internally.</summary>
    public string? Query { get; set; }

    /// <summary>Invoked when the search query changes.</summary>
    public Action<string>? QueryChanged { get; set; }

    /// <summary>Placeholder text for the search input.</summary>
    public string SearchPlaceholder { get; set; } = "Search keys and values";

    /// <summary>Shows hover Copy-Value and Copy-Path row actions and bottom path copy button (default true).</summary>
    public bool IsCopyable { get; set; } = true;

    /// <summary>Shows the bottom active JSON path bar (default true).</summary>
    public bool IsPathVisible { get; set; } = true;

    /// <summary>Draws 1px vertical indent guide hairlines with active-branch highlighting (default true).</summary>
    public bool ShowGuides { get; set; } = true;

    /// <summary>Optional per-branch child page size (0 = unlimited, relying on viewport virtualization; &gt; 0 shows "Show N more").</summary>
    public int PageSize { get; set; }

    /// <summary>Row density override. When null, follows <see cref="ArcThemeManager"/> density.</summary>
    public JsonViewerDensity? Density { get; set; }

    /// <summary>Motion level override. When null, follows <see cref="ArcThemeManager.MotionLevel"/>.</summary>
    public ArcMotionLevel? MotionLevelOverride { get; set; }

    /// <summary>Enables viewport row virtualization for large JSON trees (default true).</summary>
    public bool Virtualized { get; set; } = true;

    /// <summary>Row count threshold above which virtualization automatically activates (default 40).</summary>
    public int VirtualizationThreshold { get; set; } = JsonViewerTokens.DefaultVirtualizationThreshold;

    /// <summary>Explicit viewport height in px. When null, uses <see cref="MaxTreeHeight"/> when virtualized.</summary>
    public double? ViewportHeight { get; set; }

    /// <summary>Maximum scrollable height of the tree body in px (default 420).</summary>
    public double MaxTreeHeight { get; set; } = JsonViewerTokens.DefaultMaxTreeHeight;

    /// <summary>Extra rows materialized above and below the visible viewport window (default 5).</summary>
    public int Overscan { get; set; } = JsonViewerTokens.DefaultOverscan;

    /// <summary>Invoked after a value or JSON path is copied: (kind, path, copiedText).</summary>
    public Action<JsonViewerCopyKind, string, string>? OnCopied { get; set; }

    /// <summary>Invoked when the active row changes: (path, valueType).</summary>
    public Action<string, JsonViewerValueType>? OnRowSelected { get; set; }

    /// <summary>Invoked once after initial mount with this component instance.</summary>
    public Action<JsonViewer>? OnReady { get; set; }

    public string? Class { get; set; }
    public AttributeDictionary? Rest { get; set; }

    // ── Diagnostics & read-only state ─────────────────────────────────────────────────────────

    public int TotalVisibleRowCount => _engine.RowCount;
    public int RealizedRowCount => _lastWindow.RealizedCount;
    public bool IsVirtualized => _lastWindow.IsVirtualized;
    public int MatchCount => _engine.Search?.Matches.Count ?? 0;
    public int ActiveMatchIndex => _matchIndex.Peek();
    public string? CurrentPath => _activePath.Peek() ?? _resolvedActivePath;
    public string? ParseError => _engine.ParseError;
    public int BuildCount { get; private set; }
    public bool HasActiveAnimationTimer => _accordion.IsAnimating;

    // ── Imperative Public API ─────────────────────────────────────────────────────────────────

    /// <summary>Expands every object and array branch in the document.</summary>
    public void ExpandAll()
    {
        if (_engine.Root is null)
        {
            return;
        }
        _accordion.Cancel();
        _pendingExpandParent = null;
        _expanded.Clear();
        _expanded.UnionWith(JsonViewerPaths.AllBranches(_engine.Root.Element, EffectiveRootName));
        _closedNeedle = ActiveNeedle;
        _closedWhileSearching.Clear();
        BumpStateVersion();
    }

    /// <summary>Collapses all nested branches, leaving only the root open.</summary>
    public void CollapseAll()
    {
        if (_engine.Root is null)
        {
            return;
        }
        _accordion.Cancel();
        _pendingExpandParent = null;
        string rootName = EffectiveRootName;
        _expanded.Clear();
        if (_engine.Root.IsBranch)
        {
            _expanded.Add(rootName);
        }
        _closedNeedle = ActiveNeedle;
        _closedWhileSearching.Clear();
        if (_engine.Search is { } search)
        {
            foreach (string id in search.Ancestors)
            {
                if (!string.Equals(id, rootName, StringComparison.Ordinal))
                {
                    _closedWhileSearching.Add(id);
                }
            }
        }
        _pages.Clear();
        _activePath.Value = rootName;
        _scrollTop.Value = 0.0;
        BumpStateVersion();
    }

    /// <summary>Expands the branch at <paramref name="path"/>.</summary>
    public void Expand(string path) => SetExpanded(path, true);

    /// <summary>Collapses the branch at <paramref name="path"/>.</summary>
    public void Collapse(string path) => SetExpanded(path, false);

    /// <summary>Toggles the branch at <paramref name="path"/>.</summary>
    public void Toggle(string path)
    {
        bool currentlyOpen = _engine.IsBranchOpen(path, _expanded, _closedWhileSearching, _closedNeedle);
        SetExpanded(path, !currentlyOpen);
    }

    /// <summary>Sets the search query (updates uncontrolled state and invokes <see cref="QueryChanged"/>).</summary>
    public void SetQuery(string query)
    {
        _accordion.Cancel();
        _pendingExpandParent = null;
        string safe = query ?? "";
        if (Query is null)
        {
            _uncontrolledQuery.Value = safe;
        }
        _matchIndex.Value = 0;
        QueryChanged?.Invoke(safe);

        string needle = safe.Trim();
        _engine.EnsureSearch(needle);
        if (_engine.Search is { Matches.Count: > 0 } search)
        {
            string firstMatch = search.Matches[0];
            _activePath.Value = firstMatch;
            BumpStateVersion();
            EnsurePathVisibleInViewport(firstMatch, center: true);
        }
        else
        {
            BumpStateVersion();
        }
    }

    /// <summary>Steps to the next search match (wrapping around).</summary>
    public void NextMatch() => StepMatch(1);

    /// <summary>Steps to the previous search match (wrapping around).</summary>
    public void PreviousMatch() => StepMatch(-1);

    /// <summary>Selects and focuses the row at <paramref name="path"/>, scrolling it into view if virtualized.</summary>
    public void FocusPath(string path)
    {
        _activePath.Value = path;
        var row = _engine.FindRow(path);
        if (row?.Node is { } node)
        {
            OnRowSelected?.Invoke(node.Path, node.Type);
        }
        EnsurePathVisibleInViewport(path, center: false);
    }

    /// <summary>Programmatically sets the vertical scroll offset for viewport virtualization.</summary>
    public void SetScrollTop(double scrollTop)
    {
        double clamped = Math.Max(0.0, scrollTop);
        if (Math.Abs(clamped - _scrollTop.Peek()) > 0.5)
        {
            _scrollTop.Value = clamped;
        }
    }

    /// <summary>Copies the value or JSON path of the row at <paramref name="path"/> and triggers Copy → Check confirmation.</summary>
    public void CopyRow(string path, JsonViewerCopyKind kind)
    {
        var row = _engine.FindRow(path);
        if (row?.Node is not { } node)
        {
            return;
        }
        string text = kind == JsonViewerCopyKind.Path
            ? node.Path
            : JsonViewerPaths.CopyText(node.Element);
        OnCopied?.Invoke(kind, node.Path, text);
        TriggerCopyConfirmation(MakeCopyKey(path, kind));
    }

    // ── Lifecycle & Build ─────────────────────────────────────────────────────────────────────

    protected override void OnUnmount()
    {
        _accordion.Dispose();
        _pendingExpandParent = null;
        _copyResetTimer?.Dispose();
        _copyResetTimer = null;
        _engine.Dispose();
        _expanded.Clear();
        _closedWhileSearching.Clear();
        _pages.Clear();
        _readyNotified = false;
        _hasMountedDoc = false;
        _docGeneration = 0;
        _resolvedActivePath = null;
        _hoveredPath = null;
        _lastActiveBranchId = null;
        _lastCopiedKey = null;
        _rowRefs.Clear();
        _guideRefsByBranch.Clear();
        _guideRefListPool.Clear();
        _overriddenRowEls.Clear();
        _overriddenActionEls.Clear();
        _overriddenGuideEls.Clear();
    }

    protected override Node Build()
    {
        BuildCount++;
        ClearHoverOverrides();

        var tokens = ArcThemeManager.Tokens;
        var effectiveDensity = Density ?? (tokens.Density == ArcDensity.Compact ? JsonViewerDensity.Compact : JsonViewerDensity.Regular);
        var palette = JsonViewerTokens.ResolvePalette(tokens, effectiveDensity);
        _lastPalette = palette;

        var motionLevel = MotionLevelOverride ?? ArcThemeManager.MotionLevel;
        string rootName = EffectiveRootName;
        int expandDepth = Math.Max(0, DefaultExpandDepth ?? InitialExpandDepth);

        // 1. Ensure JsonDocument is parsed (skipped when input unchanged!)
        bool docChanged = _engine.EnsureDocument(Json, Value, Element, rootName, expandDepth);
        if (docChanged)
        {
            _accordion.Cancel();
            _pendingExpandParent = null;
            _expanded.Clear();
            _closedWhileSearching.Clear();
            _pages.Clear();
            _closedNeedle = string.Empty;
            if (_engine.Root is not null)
            {
                _expanded.UnionWith(JsonViewerPaths.AllBranches(_engine.Root.Element, rootName, expandDepth));
            }
            if (_hasMountedDoc)
            {
                _docGeneration++;
            }
            _hasMountedDoc = true;
        }

        int docGen = _docGeneration;
        UseEffect(() =>
        {
            if (docGen > 0)
            {
                _activePath.Value = null;
                _scrollTop.Value = 0.0;
                _matchIndex.Value = 0;
            }
            return null;
        }, docGen);

        // 2. Read reactive state
        int stateVersion = _stateVersion.Value;
        string rawQuery = Query ?? _uncontrolledQuery.Value;
        string needle = rawQuery.Trim();
        int matchIdx = _matchIndex.Value;
        string? activePath = _activePath.Value;
        string? hoveredPath = _hoveredPath;
        double scrollTop = _scrollTop.Value;
        string? copiedKey = _copiedKey.Value;
        _lastCopiedKey = copiedKey;

        // 3. Cached search & flat row projection (0 allocations on scroll/hover/focus!)
        _engine.EnsureSearch(needle);
        _engine.EnsureProjected(
            _expanded,
            _closedWhileSearching,
            _closedNeedle,
            _pages,
            PageSize,
            FilterMatchesOnly,
            stateVersion);

        var rows = _engine.Rows;
        var search = _engine.Search;
        string? currentMatchId = search is { Matches.Count: > 0 }
            ? search.Matches[Math.Clamp(matchIdx, 0, search.Matches.Count - 1)]
            : null;

        // Ensure activePath points to an existing visible row when available
        if (rows.Count > 0 && (activePath is null || _engine.IndexOf(activePath) < 0))
        {
            activePath = ResolveFallbackActive(activePath, rootName, rows);
        }
        _resolvedActivePath = activePath;

        string? activeBranchId = ShowGuides ? _engine.ComputeActiveBranch(hoveredPath, activePath) : null;
        _lastActiveBranchId = activeBranchId;

        // 4. Viewport row windowing (virtualization)
        var window = JsonViewerRowsHost.ComputeWindow(
            rows.Count,
            scrollTop,
            ViewportHeight,
            MaxTreeHeight,
            palette.RowSlotHeight,
            Overscan,
            Virtualized,
            VirtualizationThreshold);
        _lastWindow = window;

        if (_pendingExpandParent is { } expandParent)
        {
            _pendingExpandParent = null;
            if (!window.IsVirtualized && motionLevel == ArcMotionLevel.Full)
            {
                var revealed = CollectDescendantRowIds(rows, expandParent);
                if (revealed.Count > 0)
                {
                    _accordion.BeginExpand(expandParent, revealed, palette.RowSlotHeight, staggerSeconds: 0.018, maxStaggerIndex: 8, slideFromX: -4.0);
                }
            }
        }
        if (window.IsVirtualized && _accordion.ActiveCount > 0)
        {
            _accordion.Cancel();
        }
        _accordion.SyncLoop(Root, motionLevel, BumpStateVersion);

        if (!_readyNotified && OnReady is not null)
        {
            _readyNotified = true;
            OnReady(this);
        }

        // 5. Assemble viewer frame: [Toolbar] + [Error or Virtualized Tree Body] + [Path Bar]
        var frameChildren = new NodeList(3);

        if (ShowToolbar && _engine.ParseError is null)
        {
            frameChildren.Add(BuildToolbar(rawQuery, needle, search, matchIdx, palette, motionLevel));
        }

        if (_engine.ParseError is not null)
        {
            var errBox = new Div
            {
                Class = "m-3 rounded-control border border-danger/30 bg-danger-subtle px-3 py-2 font-mono text-xs text-danger",
                Children = [new UIText("Invalid JSON: " + _engine.ParseError)],
            };
            errBox.Attributes["data-slot"] = "arc-json-viewer-error";
            errBox.Attributes["role"] = "alert";
            frameChildren.Add(errBox);
        }
        else
        {
            frameChildren.Add(BuildTreeBody(
                rows,
                window,
                activePath,
                hoveredPath,
                search,
                currentMatchId,
                needle,
                activeBranchId,
                copiedKey,
                palette,
                motionLevel));
        }

        if (IsPathVisible && _engine.ParseError is null && activePath is not null)
        {
            var activeRow = _engine.FindRow(activePath);
            if (activeRow is not null)
            {
                frameChildren.Add(BuildPathBar(activeRow, copiedKey, palette, motionLevel));
            }
        }

        var rootDiv = ArcParts.Style(
            new Div { Children = frameChildren },
            "arc-json-viewer",
            "w-full text-left rounded-panel border border-border bg-surface font-mono shadow-resting overflow-hidden flex flex-col",
            Class,
            Rest);

        rootDiv.Attributes["data-density"] = effectiveDensity == JsonViewerDensity.Compact ? "compact" : "regular";
        rootDiv.Attributes["data-virtualized"] = window.IsVirtualized ? "true" : "false";
        rootDiv.Attributes["data-row-count"] = rows.Count.ToString(CultureInfo.InvariantCulture);
        rootDiv.Attributes["data-realized-count"] = window.RealizedCount.ToString(CultureInfo.InvariantCulture);
        rootDiv.Attributes["data-motion"] = motionLevel switch
        {
            ArcMotionLevel.Off => "off",
            ArcMotionLevel.Reduced => "reduced",
            _ => "full",
        };

        return rootDiv;
    }

    // ── Toolbar ───────────────────────────────────────────────────────────────────────────────

    private Div BuildToolbar(
        string rawQuery,
        string needle,
        JsonViewerSearch? search,
        int matchIdx,
        JsonViewerPalette palette,
        ArcMotionLevel motionLevel)
    {
        var toolbarChildren = new NodeList(4);
        int matchCount = search?.Matches.Count ?? 0;

        if (IsSearchable)
        {
            var pillChildren = new NodeList(4);

            // Flush-left search icon button (focuses / triggers search and keeps first button left-aligned)
            var searchBtn = new UIButton
            {
                Class = "inline-flex size-6 shrink-0 items-center justify-center rounded-md text-muted hover:text-foreground cursor-pointer outline-none",
                OnClick = _ => { },
                Children = [ArcParts.Glyph(ArcIcons.Search, "size-3.5 pointer-events-none")],
            };
            searchBtn.Attributes["type"] = "button";
            searchBtn.Attributes["tabindex"] = "-1";
            searchBtn.Attributes["aria-label"] = "Search JSON";
            searchBtn.Attributes["data-slot"] = "arc-json-viewer-search-icon";
            pillChildren.Add(searchBtn);

            var searchInput = new UIInput
            {
                Value = rawQuery,
                Placeholder = SearchPlaceholder,
                Class = "min-w-0 flex-1 bg-transparent font-sans text-xs text-foreground placeholder:text-muted outline-none py-1",
                OnInput = e => SetQuery(e.Value),
                OnKeyDown = HandleSearchKeyDown,
            };
            searchInput.Attributes["aria-label"] = "Search JSON";
            searchInput.Attributes["data-slot"] = "arc-json-viewer-search";
            pillChildren.Add(searchInput);

            if (needle.Length > 0)
            {
                string summary = matchCount > 0
                    ? string.Create(CultureInfo.InvariantCulture, $"{Math.Clamp(matchIdx, 0, matchCount - 1) + 1}/{matchCount}")
                    : "0/0";

                var countLabel = new UIText(summary)
                {
                    Class = "px-1.5 font-sans text-[11px] tabular-nums text-muted shrink-0",
                };
                countLabel.Attributes["data-slot"] = "arc-json-viewer-match-count";
                pillChildren.Add(countLabel);

                var prevBtn = new UIButton
                {
                    Disabled = matchCount == 0,
                    Class = ArcParts.Cn(
                        "inline-flex size-6 shrink-0 items-center justify-center rounded-md text-secondary hover:bg-surface hover:text-foreground disabled:opacity-40 cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                        motionLevel == ArcMotionLevel.Off ? null : "transition-colors"),
                    OnClick = _ => PreviousMatch(),
                    Children = [ArcParts.Glyph(ArcIcons.ChevronUp, "size-3.5 pointer-events-none")],
                };
                prevBtn.Attributes["type"] = "button";
                prevBtn.Attributes["aria-label"] = "Previous match";
                prevBtn.Attributes["data-slot"] = "arc-json-viewer-prev-match";

                var nextBtn = new UIButton
                {
                    Disabled = matchCount == 0,
                    Class = ArcParts.Cn(
                        "inline-flex size-6 shrink-0 items-center justify-center rounded-md text-secondary hover:bg-surface hover:text-foreground disabled:opacity-40 cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                        motionLevel == ArcMotionLevel.Off ? null : "transition-colors"),
                    OnClick = _ => NextMatch(),
                    Children = [ArcParts.Glyph(ArcIcons.ChevronDown, "size-3.5 pointer-events-none")],
                };
                nextBtn.Attributes["type"] = "button";
                nextBtn.Attributes["aria-label"] = "Next match";
                nextBtn.Attributes["data-slot"] = "arc-json-viewer-next-match";

                var clearBtn = new UIButton
                {
                    Class = ArcParts.Cn(
                        "inline-flex size-6 shrink-0 items-center justify-center rounded-md text-muted hover:bg-surface hover:text-foreground cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                        motionLevel == ArcMotionLevel.Off ? null : "transition-colors"),
                    OnClick = _ => SetQuery(""),
                    Children = [ArcParts.Glyph(ArcIcons.X, "size-3.5 pointer-events-none")],
                };
                clearBtn.Attributes["type"] = "button";
                clearBtn.Attributes["aria-label"] = "Clear search";
                clearBtn.Attributes["data-slot"] = "arc-json-viewer-clear-search";

                pillChildren.Add(new Div
                {
                    Class = "flex items-center gap-0.5 shrink-0",
                    Children = [prevBtn, nextBtn, clearBtn],
                });
            }

            var searchPill = new Div
            {
                Class = "flex min-w-0 flex-1 items-center gap-1.5 rounded-xl bg-surface-muted px-2 py-0.5",
                Children = pillChildren,
            };
            searchPill.Attributes["data-slot"] = "arc-json-viewer-search-pill";
            toolbarChildren.Add(searchPill);

            // Subtle vertical divider
            toolbarChildren.Add(new Div
            {
                Class = "h-4 w-px shrink-0 bg-border-subtle mx-0.5",
            });
        }

        string toolBtnClass = ArcParts.Cn(
            "inline-flex items-center justify-center rounded-xl text-secondary hover:bg-surface-muted hover:text-foreground cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring shrink-0",
            motionLevel == ArcMotionLevel.Off ? null : "transition-colors");
        string toolSizeStyle = string.Format(CultureInfo.InvariantCulture, "width: {0:0}px; height: {0:0}px;", palette.ToolSize);

        var expandAllBtn = new UIButton
        {
            Class = toolBtnClass,
            Style = toolSizeStyle,
            OnClick = _ => ExpandAll(),
            Children = [ArcParts.Glyph(ArcIcons.ChevronsUpDown, "size-3.5 pointer-events-none")],
        };
        expandAllBtn.Attributes["type"] = "button";
        expandAllBtn.Attributes["title"] = "Expand all";
        expandAllBtn.Attributes["aria-label"] = "Expand all";
        expandAllBtn.Attributes["data-slot"] = "arc-json-viewer-expand-all";
        toolbarChildren.Add(expandAllBtn);

        var collapseAllBtn = new UIButton
        {
            Class = toolBtnClass,
            Style = toolSizeStyle,
            OnClick = _ => CollapseAll(),
            Children = [ArcParts.Glyph(ArcIcons.ChevronsDownUp, "size-3.5 pointer-events-none")],
        };
        collapseAllBtn.Attributes["type"] = "button";
        collapseAllBtn.Attributes["title"] = "Collapse all";
        collapseAllBtn.Attributes["aria-label"] = "Collapse all";
        collapseAllBtn.Attributes["data-slot"] = "arc-json-viewer-collapse-all";
        toolbarChildren.Add(collapseAllBtn);

        var toolbar = new Div
        {
            Class = "flex items-center gap-1.5 border-b border-border-subtle px-2 py-1.5",
            Children = toolbarChildren,
        };
        toolbar.Attributes["data-slot"] = "arc-json-viewer-toolbar";
        return toolbar;
    }

    // ── Virtualized Tree Body ─────────────────────────────────────────────────────────────────

    private Div BuildTreeBody(
        IReadOnlyList<JsonViewerRowModel> rows,
        JsonViewerViewportWindow window,
        string? activePath,
        string? hoveredPath,
        JsonViewerSearch? search,
        string? currentMatchId,
        string needle,
        string? activeBranchId,
        string? copiedKey,
        JsonViewerPalette palette,
        ArcMotionLevel motionLevel)
    {
        var bodyNodes = new NodeList(Math.Max(1, window.RealizedCount + 2));
        ResetHoverRefMaps();
        Action<string, Ref<Element>>? registerGuideRef = ShowGuides
            ? (_registerGuideRefDelegate ??= RegisterGuideRef)
            : null;

        if (rows.Count == 0)
        {
            var emptyNode = new Div
            {
                Class = "flex items-center justify-center px-4 py-6 font-sans text-xs text-muted",
                Children = [new UIText(needle.Length > 0 ? "No matching keys or values" : "Empty JSON document")],
            };
            emptyNode.Attributes["data-slot"] = "arc-json-viewer-empty";
            bodyNodes.Add(emptyNode);
        }
        else
        {
            if (window.IsVirtualized && window.TopSpacerHeight > 0.0)
            {
                var topSpacer = new Div
                {
                    Class = "w-full shrink-0 pointer-events-none",
                    Style = string.Format(CultureInfo.InvariantCulture, "height: {0:0}px;", window.TopSpacerHeight),
                };
                topSpacer.Attributes["data-slot"] = "arc-json-viewer-spacer-top";
                topSpacer.Attributes["aria-hidden"] = "true";
                bodyNodes.Add(topSpacer);
            }

            for (int i = window.FirstIndex; i <= window.LastIndex; i++)
            {
                var row = rows[i];
                bool isActive = string.Equals(activePath, row.Id, StringComparison.Ordinal);
                bool isHovered = string.Equals(hoveredPath, row.Id, StringComparison.Ordinal);
                bool isMatch = search is not null && search.MatchSet.Contains(row.Id);
                bool isCurrentMatch = currentMatchId is not null && string.Equals(currentMatchId, row.Id, StringComparison.Ordinal);
                bool valueCopied = copiedKey is not null && string.Equals(copiedKey, MakeCopyKey(row.Id, JsonViewerCopyKind.Value), StringComparison.Ordinal);
                bool pathCopied = copiedKey is not null && string.Equals(copiedKey, MakeCopyKey(row.Id, JsonViewerCopyKind.Path), StringComparison.Ordinal);

                var rowRef = new Ref<Element>();
                Ref<Element>? actionsRef = (IsCopyable && row.Node is not null) ? new Ref<Element>() : null;
                _rowRefs[row.Id] = (rowRef, actionsRef);

                var rowNode = JsonViewerRowRenderer.BuildRow(
                    row: row,
                    visibleIndex: i,
                    isActive: isActive,
                    isHovered: isHovered,
                    isMatch: isMatch,
                    isCurrentMatch: isCurrentMatch,
                    searchNeedle: needle.Length > 0 ? needle : null,
                    showGuides: ShowGuides,
                    activeBranchId: activeBranchId,
                    isCopyable: IsCopyable,
                    valueCopied: valueCopied,
                    pathCopied: pathCopied,
                    pageSize: PageSize,
                    palette: palette,
                    motionLevel: motionLevel,
                    onSetExpanded: SetExpanded,
                    onRowSelect: HandleRowSelect,
                    onCopy: CopyRow,
                    onShowMore: HandleShowMore,
                    onRowKeyDown: HandleRowKeyDown,
                    rowRef: rowRef,
                    actionsRef: actionsRef,
                    onRegisterGuideRef: registerGuideRef);
                bodyNodes.Add(window.IsVirtualized ? rowNode : _accordion.WrapIfAnimating(row.Id, rowNode));

                if (!window.IsVirtualized && !row.IsOpen && _accordion.TryGetExitingGroup(row.Id, out var exitingRows))
                {
                    for (int ex = 0; ex < exitingRows.Count; ex++)
                    {
                        var exRow = exitingRows[ex].Row;
                        var exNode = JsonViewerRowRenderer.BuildRow(
                            row: exRow,
                            visibleIndex: -1,
                            isActive: false,
                            isHovered: false,
                            isMatch: false,
                            isCurrentMatch: false,
                            searchNeedle: null,
                            showGuides: ShowGuides,
                            activeBranchId: null,
                            isCopyable: false,
                            valueCopied: false,
                            pathCopied: false,
                            pageSize: PageSize,
                            palette: palette,
                            motionLevel: motionLevel,
                            onSetExpanded: SetExpanded,
                            onRowSelect: HandleRowSelect,
                            onCopy: CopyRow,
                            onShowMore: HandleShowMore,
                            onRowKeyDown: HandleRowKeyDown,
                            isExiting: true);
                        bodyNodes.Add(_accordion.WrapIfAnimating(exRow.Id, exNode, isExiting: true));
                    }
                }
            }

            if (window.IsVirtualized && window.BottomSpacerHeight > 0.0)
            {
                var bottomSpacer = new Div
                {
                    Class = "w-full shrink-0 pointer-events-none",
                    Style = string.Format(CultureInfo.InvariantCulture, "height: {0:0}px;", window.BottomSpacerHeight),
                };
                bottomSpacer.Attributes["data-slot"] = "arc-json-viewer-spacer-bottom";
                bottomSpacer.Attributes["aria-hidden"] = "true";
                bodyNodes.Add(bottomSpacer);
            }
        }

        string bodyStyle = window.IsVirtualized
            ? string.Format(CultureInfo.InvariantCulture, "max-height: {0:0}px; overflow-y: auto; overflow-x: auto;", window.EffectiveViewportHeight)
            : MaxTreeHeight > 0
                ? string.Format(CultureInfo.InvariantCulture, "max-height: {0:0}px; overflow-y: auto; overflow-x: auto;", MaxTreeHeight)
                : "overflow-x: auto;";

        var body = new Div
        {
            Ref = _bodyRef,
            Class = "flex flex-col p-1.5",
            Style = bodyStyle,
            OnScroll = window.IsVirtualized ? HandleBodyScroll : null,
            OnPointerMove = HandleBodyPointerMove,
            OnPointerLeave = HandleBodyPointerLeave,
            Children = bodyNodes,
        };
        body.Attributes["role"] = "tree";
        body.Attributes["aria-label"] = "JSON tree";
        body.Attributes["data-slot"] = "arc-json-viewer-body";
        return body;
    }

    // ── Bottom Path Bar ───────────────────────────────────────────────────────────────────────

    private Div BuildPathBar(JsonViewerRowModel activeRow, string? copiedKey, JsonViewerPalette palette, ArcMotionLevel motionLevel)
    {
        string displayPath = activeRow.Node is not null ? activeRow.Id : activeRow.Owner?.Path ?? EffectiveRootName;
        string typeLabel = activeRow.Node switch
        {
            null => "page",
            { IsBranch: true } n => string.Concat(JsonViewerPaths.TypeName(n.Type), ", ", JsonViewerPaths.CountLabel(n.Type, n.Count)),
            { } n => JsonViewerPaths.TypeName(n.Type),
        };

        var barChildren = new NodeList(3);
        var pathText = new UIText(displayPath)
        {
            Class = "min-w-0 flex-1 truncate font-mono text-xs text-secondary",
        };
        pathText.Attributes["data-slot"] = "arc-json-viewer-path";
        barChildren.Add(pathText);

        var typeText = new UIText(typeLabel)
        {
            Class = "shrink-0 font-sans text-[11px] text-muted px-2",
        };
        typeText.Attributes["data-slot"] = "arc-json-viewer-path-type";
        barChildren.Add(typeText);

        if (IsCopyable && activeRow.Node is not null)
        {
            bool pathCopied = copiedKey is not null && string.Equals(copiedKey, MakeCopyKey(displayPath, JsonViewerCopyKind.Path), StringComparison.Ordinal);
            var copyBtn = new UIButton
            {
                Class = ArcParts.Cn(
                    "inline-flex shrink-0 items-center justify-center rounded-lg cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                    motionLevel == ArcMotionLevel.Off ? null : "transition-colors",
                    pathCopied
                        ? "bg-success-subtle text-success"
                        : "text-secondary hover:bg-surface-muted hover:text-foreground"),
                Style = string.Format(CultureInfo.InvariantCulture, "width: {0:0}px; height: {0:0}px;", palette.PathCopySize),
                OnClick = _ => CopyRow(displayPath, JsonViewerCopyKind.Path),
                Children = [ArcParts.Glyph(pathCopied ? ArcIcons.Check : ArcIcons.Copy, "size-3.5 pointer-events-none")],
            };
            copyBtn.Attributes["type"] = "button";
            copyBtn.Attributes["title"] = pathCopied ? "Copied path" : "Copy path";
            copyBtn.Attributes["aria-label"] = pathCopied ? "Copied path" : "Copy path";
            copyBtn.Attributes["data-slot"] = "arc-json-viewer-path-copy";
            copyBtn.Attributes["data-copied"] = pathCopied ? "true" : "false";
            barChildren.Add(copyBtn);
        }

        var pathBar = new Div
        {
            Class = "flex items-center gap-1 border-t border-border-subtle px-3 py-1.5",
            Children = barChildren,
        };
        pathBar.Attributes["data-slot"] = "arc-json-viewer-pathbar";
        return pathBar;
    }

    // ── Event handlers ────────────────────────────────────────────────────────────────────────

    private void SetExpanded(string path, bool expanded)
    {
        if (_engine.Root is null)
        {
            return;
        }
        bool current = _engine.IsBranchOpen(path, _expanded, _closedWhileSearching, _closedNeedle);
        if (current == expanded)
        {
            return;
        }

        var motion = MotionLevelOverride ?? ArcThemeManager.MotionLevel;
        if (!_lastWindow.IsVirtualized && motion == ArcMotionLevel.Full && _lastPalette is { } pal)
        {
            if (expanded)
            {
                _pendingExpandParent = path;
            }
            else
            {
                _pendingExpandParent = null;
                var collapsing = CollectDescendantRows(_engine.Rows, path);
                if (collapsing.Count > 0)
                {
                    _accordion.BeginCollapse(path, collapsing, pal.RowSlotHeight, slideToX: -3.0);
                }
            }
        }

        if (_engine.Search is { } search && search.Ancestors.Contains(path))
        {
            string needle = ActiveNeedle;
            if (!string.Equals(_closedNeedle, needle, StringComparison.Ordinal))
            {
                _closedNeedle = needle;
                _closedWhileSearching.Clear();
            }
            if (expanded)
            {
                _closedWhileSearching.Remove(path);
                _expanded.Add(path);
            }
            else
            {
                _closedWhileSearching.Add(path);
            }
        }
        else if (expanded)
        {
            _expanded.Add(path);
        }
        else
        {
            _expanded.Remove(path);
        }

        BumpStateVersion();
    }

    private void HandleShowMore(JsonViewerNode owner)
    {
        int currentPages = _pages.TryGetValue(owner.Path, out int p) ? p : 1;
        _pages[owner.Path] = currentPages + 1;
        BumpStateVersion();
    }

    private void HandleRowSelect(string rowId)
    {
        if (!string.Equals(_activePath.Peek(), rowId, StringComparison.Ordinal))
        {
            _activePath.Value = rowId;
            var row = _engine.FindRow(rowId);
            if (row?.Node is { } node)
            {
                OnRowSelected?.Invoke(node.Path, node.Type);
            }
        }
    }

    private void HandleBodyPointerMove(PointerEvent e)
    {
        var bodyEl = _bodyRef.Current;
        string? rowId = null;
        for (var cur = e.Target; cur is not null && !ReferenceEquals(cur, bodyEl); cur = cur.Parent)
        {
            if (string.Equals(cur.GetAttribute("data-slot"), "arc-json-viewer-row", StringComparison.Ordinal))
            {
                rowId = cur.GetAttribute("data-path");
                break;
            }
        }
        SetHoveredPath(rowId);
    }

    private void HandleBodyPointerLeave(PointerEvent _) => SetHoveredPath(null);

    private void SetHoveredPath(string? nextHover)
    {
        if (string.Equals(nextHover, _hoveredPath, StringComparison.Ordinal))
        {
            return;
        }

        string? prevHover = _hoveredPath;
        _hoveredPath = nextHover;
        if (_lastPalette is not { } palette)
        {
            return;
        }

        if (prevHover is not null)
        {
            ApplyRowHoverVisual(prevHover, isHovered: false, palette);
        }
        if (nextHover is not null)
        {
            ApplyRowHoverVisual(nextHover, isHovered: true, palette);
        }

        if (ShowGuides)
        {
            string? nextBranchId = _engine.ComputeActiveBranch(_hoveredPath, _resolvedActivePath);
            if (!string.Equals(nextBranchId, _lastActiveBranchId, StringComparison.Ordinal))
            {
                if (_lastActiveBranchId is not null)
                {
                    ApplyGuideBranchVisual(_lastActiveBranchId, isActive: false, palette);
                }
                if (nextBranchId is not null)
                {
                    ApplyGuideBranchVisual(nextBranchId, isActive: true, palette);
                }
                _lastActiveBranchId = nextBranchId;
            }
        }
    }

    private void ApplyRowHoverVisual(string rowId, bool isHovered, JsonViewerPalette palette)
    {
        if (!_rowRefs.TryGetValue(rowId, out var refs))
        {
            return;
        }

        bool isActive = string.Equals(_resolvedActivePath, rowId, StringComparison.Ordinal);
        if (!isActive && refs.RowRef.Current is { IsAttached: true } rowEl)
        {
            rowEl.SetStyleOverride("background-color", isHovered ? palette.RowHoverFillCss : "transparent");
            _overriddenRowEls.Add(rowEl);
        }

        if (refs.ActionsRef?.Current is { IsAttached: true } actionsEl)
        {
            bool hasCopied = _lastCopiedKey is not null
                && (string.Equals(_lastCopiedKey, MakeCopyKey(rowId, JsonViewerCopyKind.Value), StringComparison.Ordinal)
                    || string.Equals(_lastCopiedKey, MakeCopyKey(rowId, JsonViewerCopyKind.Path), StringComparison.Ordinal));
            bool show = isHovered || isActive || hasCopied;
            _actionStyleBuf[0] = new KeyValuePair<string, string>("opacity", show ? "1" : "0");
            _actionStyleBuf[1] = new KeyValuePair<string, string>("pointer-events", show ? "auto" : "none");
            actionsEl.SetStyleOverrides(_actionStyleBuf);
            _overriddenActionEls.Add(actionsEl);
        }
    }

    private void ApplyGuideBranchVisual(string branchId, bool isActive, JsonViewerPalette palette)
    {
        if (!_guideRefsByBranch.TryGetValue(branchId, out var list))
        {
            return;
        }

        string bg = isActive ? palette.GuideActiveColorCss : palette.GuideColorCss;
        string attr = isActive ? "true" : "false";
        for (int i = 0; i < list.Count; i++)
        {
            if (list[i].Current is { IsAttached: true } guideEl)
            {
                guideEl.SetStyleOverride("background-color", bg);
                guideEl.SetAttributeOverride("data-guide-active", attr);
                _overriddenGuideEls.Add(guideEl);
            }
        }
    }

    private void RegisterGuideRef(string branchId, Ref<Element> guideRef)
    {
        if (!_guideRefsByBranch.TryGetValue(branchId, out var list))
        {
            if (_guideRefListPool.Count > 0)
            {
                int last = _guideRefListPool.Count - 1;
                list = _guideRefListPool[last];
                _guideRefListPool.RemoveAt(last);
            }
            else
            {
                list = new List<Ref<Element>>(4);
            }
            _guideRefsByBranch[branchId] = list;
        }
        list.Add(guideRef);
    }

    private void ResetHoverRefMaps()
    {
        _rowRefs.Clear();
        foreach (var list in _guideRefsByBranch.Values)
        {
            list.Clear();
            _guideRefListPool.Add(list);
        }
        _guideRefsByBranch.Clear();
    }

    private void ClearHoverOverrides()
    {
        if (_overriddenRowEls.Count > 0)
        {
            foreach (var el in _overriddenRowEls)
            {
                if (el.IsAttached)
                {
                    el.SetStyleOverride("background-color", null);
                }
            }
            _overriddenRowEls.Clear();
        }
        if (_overriddenActionEls.Count > 0)
        {
            foreach (var el in _overriddenActionEls)
            {
                if (el.IsAttached)
                {
                    el.SetStyleOverride("opacity", null);
                    el.SetStyleOverride("pointer-events", null);
                }
            }
            _overriddenActionEls.Clear();
        }
        if (_overriddenGuideEls.Count > 0)
        {
            foreach (var el in _overriddenGuideEls)
            {
                if (el.IsAttached)
                {
                    el.SetStyleOverride("background-color", null);
                    el.SetAttributeOverride("data-guide-active", null);
                }
            }
            _overriddenGuideEls.Clear();
        }
    }

    private void HandleBodyScroll(ScrollEvent e)
    {
        if (!_lastWindow.IsVirtualized || _lastPalette is null)
        {
            return;
        }
        double nextScroll = Math.Max(0.0, e.Offset.Y);
        if (JsonViewerRowsHost.ShouldUpdateWindow(
            nextScroll,
            _lastWindow.EffectiveViewportHeight,
            _lastPalette.RowSlotHeight,
            _engine.RowCount,
            _lastWindow.FirstIndex,
            _lastWindow.LastIndex,
            Overscan))
        {
            _scrollTop.Value = nextScroll;
        }
    }

    private void HandleSearchKeyDown(KeyEvent e)
    {
        if (e.Key == "Enter")
        {
            e.PreventDefault();
            StepMatch(e.Modifiers.HasFlag(AwAUI.Platform.KeyModifiers.Shift) ? -1 : 1);
        }
        else if (e.Key == "Escape" && !string.IsNullOrEmpty(Query ?? _uncontrolledQuery.Peek()))
        {
            e.PreventDefault();
            SetQuery("");
        }
    }

    private void HandleRowKeyDown(KeyEvent e, int index)
    {
        var rows = _engine.Rows;
        if (rows.Count == 0 || index < 0 || index >= rows.Count)
        {
            return;
        }

        var row = rows[index];

        // Ctrl/Cmd+C copies value (Shift copies JSON path)
        bool hasMod = e.Modifiers.HasFlag(AwAUI.Platform.KeyModifiers.Control)
            || e.Modifiers.HasFlag(AwAUI.Platform.KeyModifiers.Meta);
        if (hasMod && string.Equals(e.Key, "c", StringComparison.OrdinalIgnoreCase) && row.Node is not null)
        {
            e.PreventDefault();
            bool hasShift = e.Modifiers.HasFlag(AwAUI.Platform.KeyModifiers.Shift);
            CopyRow(row.Id, hasShift ? JsonViewerCopyKind.Path : JsonViewerCopyKind.Value);
            return;
        }

        switch (e.Key)
        {
            case "ArrowDown":
                e.PreventDefault();
                MoveToIndex(Math.Min(rows.Count - 1, index + 1));
                break;

            case "ArrowUp":
                e.PreventDefault();
                MoveToIndex(Math.Max(0, index - 1));
                break;

            case "Home":
                e.PreventDefault();
                MoveToIndex(0);
                break;

            case "End":
                e.PreventDefault();
                MoveToIndex(rows.Count - 1);
                break;

            case "ArrowRight":
                e.PreventDefault();
                if (row.Node is { IsBranch: true } branch)
                {
                    if (!row.IsOpen)
                    {
                        SetExpanded(row.Id, true);
                    }
                    else if (branch.Count > 0 && index + 1 < rows.Count)
                    {
                        MoveToIndex(index + 1);
                    }
                }
                break;

            case "ArrowLeft":
                e.PreventDefault();
                if (row.Node is { IsBranch: true } && row.IsOpen)
                {
                    SetExpanded(row.Id, false);
                }
                else if ((row.Node?.Parent ?? row.Owner) is { } parent)
                {
                    FocusPath(parent.Path);
                }
                break;

            case "Enter":
            case " ":
                e.PreventDefault();
                if (row.Node is null && row.Owner is { } owner)
                {
                    HandleShowMore(owner);
                }
                else if (row.Node is { IsBranch: true })
                {
                    SetExpanded(row.Id, !row.IsOpen);
                }
                break;
        }
    }

    private void MoveToIndex(int targetIndex)
    {
        var rows = _engine.Rows;
        if (targetIndex < 0 || targetIndex >= rows.Count)
        {
            return;
        }
        var target = rows[targetIndex];
        _activePath.Value = target.Id;
        if (target.Node is { } node)
        {
            OnRowSelected?.Invoke(node.Path, node.Type);
        }
        EnsureIndexVisibleInViewport(targetIndex, center: false);
    }

    private void StepMatch(int delta)
    {
        if (_engine.Search is not { Matches.Count: > 0 } search)
        {
            return;
        }
        int count = search.Matches.Count;
        int current = Math.Clamp(_matchIndex.Peek(), 0, count - 1);
        int next = ((current + delta) % count + count) % count;
        _matchIndex.Value = next;
        string matchPath = search.Matches[next];
        _activePath.Value = matchPath;
        EnsurePathVisibleInViewport(matchPath, center: true);
    }

    private void EnsurePathVisibleInViewport(string path, bool center)
    {
        int idx = _engine.IndexOf(path);
        if (idx >= 0)
        {
            EnsureIndexVisibleInViewport(idx, center);
        }
    }

    private void EnsureIndexVisibleInViewport(int index, bool center)
    {
        if (!_lastWindow.IsVirtualized || _lastPalette is null)
        {
            return;
        }
        double nextScroll = JsonViewerRowsHost.ComputeScrollOffsetForIndex(
            index,
            _scrollTop.Peek(),
            _lastWindow.EffectiveViewportHeight,
            _lastPalette.RowSlotHeight,
            center);
        if (Math.Abs(nextScroll - _scrollTop.Peek()) > 0.5)
        {
            _scrollTop.Value = nextScroll;
        }
    }

    private void TriggerCopyConfirmation(string key)
    {
        _copiedKey.Value = key;
        _copyResetTimer?.Dispose();
        _copyResetTimer = Root?.Clock?.Schedule(
            TimeSpan.FromMilliseconds(JsonViewerTokens.CopyResetMilliseconds),
            () =>
            {
                _copyResetTimer = null;
                if (string.Equals(_copiedKey.Peek(), key, StringComparison.Ordinal))
                {
                    _copiedKey.Value = null;
                }
            });
    }

    private void BumpStateVersion()
    {
        _engine.InvalidateProjection();
        _stateVersion.Value = _stateVersion.Peek() + 1;
    }

    private string EffectiveRootName => string.IsNullOrWhiteSpace(RootName) ? "$" : RootName;

    private string ActiveNeedle => (Query ?? _uncontrolledQuery.Peek()).Trim();

    private static string MakeCopyKey(string path, JsonViewerCopyKind kind)
        => kind == JsonViewerCopyKind.Path ? "P:" + path : "V:" + path;

    private string ResolveFallbackActive(string? desired, string rootName, IReadOnlyList<JsonViewerRowModel> rows)
    {
        if (desired is not null)
        {
            string? best = null;
            for (int i = 0; i < rows.Count; i++)
            {
                var r = rows[i];
                if (r.Node is not null && JsonViewerPaths.Within(r.Id, desired) && (best is null || r.Id.Length > best.Length))
                {
                    best = r.Id;
                }
            }
            if (best is not null)
            {
                return best;
            }
        }
        return _engine.IndexOf(rootName) >= 0 ? rootName : rows[0].Id;
    }

    private static List<string> CollectDescendantRowIds(IReadOnlyList<JsonViewerRowModel> rows, string parentId)
    {
        var list = new List<string>();
        int start = -1;
        int parentDepth = -1;
        for (int i = 0; i < rows.Count; i++)
        {
            if (string.Equals(rows[i].Id, parentId, StringComparison.Ordinal))
            {
                start = i + 1;
                parentDepth = rows[i].Depth;
                break;
            }
        }
        if (start < 0) return list;
        for (int i = start; i < rows.Count; i++)
        {
            if (rows[i].Depth <= parentDepth) break;
            list.Add(rows[i].Id);
        }
        return list;
    }

    private static List<(string Id, JsonViewerRowModel Row)> CollectDescendantRows(IReadOnlyList<JsonViewerRowModel> rows, string parentId)
    {
        var list = new List<(string, JsonViewerRowModel)>();
        int start = -1;
        int parentDepth = -1;
        for (int i = 0; i < rows.Count; i++)
        {
            if (string.Equals(rows[i].Id, parentId, StringComparison.Ordinal))
            {
                start = i + 1;
                parentDepth = rows[i].Depth;
                break;
            }
        }
        if (start < 0) return list;
        for (int i = start; i < rows.Count; i++)
        {
            if (rows[i].Depth <= parentDepth) break;
            list.Add((rows[i].Id, rows[i]));
        }
        return list;
    }
}
