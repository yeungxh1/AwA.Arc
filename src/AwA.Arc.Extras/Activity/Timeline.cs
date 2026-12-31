using System;
using System.Collections.Generic;
using System.Globalization;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Platform;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc;

/// <summary>
/// Chronological vertical activity feed (1:1 with TKCode.Arc <c>Timeline</c>) supporting semantic tone-colored
/// milestone markers (dots, rings, Lucide icons, portraits, pulsing live beacons), crisp retained
/// <see cref="DrawingSurface"/> connector rails (solid, dashed, pending), relative &amp; absolute timestamps,
/// calendar day dividers with update counts, lazy collapsible detail payloads, category filtering,
/// Default/Compact density, Light/Dark OKLCH theming, and <see cref="ArcMotionLevel"/> compliance.
/// </summary>
public sealed partial class Timeline : Component
{
    private static readonly TimeSpan s_frameStep = TimeSpan.FromMilliseconds(16);

    // ---- Reactive UI state (only mutated on discrete user interactions) ----
    private readonly State<int> _expandedVersion = new(0);
    private readonly State<string?> _localCategory = new((string?)null);

    // ---- Expansion & keyboard trigger tracking ----
    private readonly HashSet<string> _expanded = new(StringComparer.Ordinal);
    private readonly List<(string Id, Ref<Element> TriggerRef)> _expandableTriggers = new();
    private readonly Dictionary<string, Ref<Element>> _detailRefs = new(StringComparer.Ordinal);
    private bool _expandedInitialized;
    private IReadOnlyList<string>? _lastControlledExpanded;

    // ---- Shared zero-rebuild live pulse scheduler ----
    private readonly List<TimelineMarkerSurface> _liveMarkers = new();
    private Action<TimelineMarkerSurface>? _registerLiveDelegate;
    private Action<TimelineMarkerSurface>? _unregisterLiveDelegate;
    private Ref<Element>? _rootRef;
    private IDisposable? _pulseTimer;
    private DemoViewport? _viewport;
    private Action? _pulseStep;
    private TimeSpan _pulseOrigin;

    // ---- Imperative zero-rebuild detail reveal micro-motion ----
    private IDisposable? _detailAnimTimer;
    private Action? _detailAnimStep;
    private TimeSpan _detailAnimStart;
    private double _detailAnimDurationSec;
    private bool _detailAnimReduced;
    private string? _detailAnimId;

    // ---- Diagnostics & caching ----
    private int _buildCount;
    private TimelineSubtreeStats _subtreeStats;
    private IReadOnlyList<TimelineEvent> _effectiveEvents = Array.Empty<TimelineEvent>();
    private List<TimelineEvent>? _legacyAdapterCache;
    private IReadOnlyList<TimelineItem>? _lastLegacyItems;

    // =========================================================================
    // Public API — 100% backward compatible with legacy AwA.Arc.Timeline
    // =========================================================================

    /// <summary>Legacy chronological entries (preserved 100% for backward compatibility).</summary>
    public IReadOnlyList<TimelineItem> Items { get; set; } = Array.Empty<TimelineItem>();

    /// <summary>Rich TKCode.Arc chronological events (sorted newest-first and grouped by day).</summary>
    public IReadOnlyList<TimelineEvent>? Events { get; set; }

    /// <summary>Reference time for relative labels ("Now", "9m", "2h") and day headers ("Today", "Yesterday").</summary>
    public DateTimeOffset Now { get; set; }

    /// <summary>Accessible name of the timeline region (TKCode.Arc <c>Label</c>).</summary>
    public string Label { get; set; } = "Activity";

    /// <summary>Time zone used for day grouping and clock times (UTC by default, matching Arc).</summary>
    public TimeZoneInfo TimeZone { get; set; } = TimeZoneInfo.Utc;

    /// <summary>Culture for day headings and clock times (defaults to en-US).</summary>
    public CultureInfo? Culture { get; set; }

    /// <summary>Heading level of day labels (2..6; default 3).</summary>
    public int HeadingLevel { get; set; } = 3;

    /// <summary>Layout density (<see cref="TimelineDensity.Default"/> or <see cref="TimelineDensity.Compact"/>).</summary>
    public TimelineDensity Density { get; set; } = TimelineDensity.Default;

    /// <summary>Timestamp formatting mode (Relative, Absolute, or Both).</summary>
    public TimelineTimestampFormat TimestampFormat { get; set; } = TimelineTimestampFormat.Relative;

    /// <summary>
    /// Whether to render calendar day dividers. Defaults to <c>true</c> when <see cref="Events"/> is provided,
    /// and <c>false</c> when rendering legacy <see cref="Items"/>.
    /// </summary>
    public bool? ShowDayHeaders { get; set; }

    /// <summary>When true and events define categories, displays a filterable category pill bar.</summary>
    public bool ShowCategoryFilter { get; set; }

    /// <summary>Optional externally controlled active category filter (null = all categories).</summary>
    public string? SelectedCategory { get; set; }

    /// <summary>Callback invoked when the active category filter changes.</summary>
    public Action<string?>? OnCategoryChanged { get; set; }

    /// <summary>Controlled list of expanded event IDs.</summary>
    public IReadOnlyList<string>? ExpandedIds { get; set; }

    /// <summary>Initial list of expanded event IDs applied on first build.</summary>
    public IReadOnlyList<string>? DefaultExpandedIds { get; set; }

    /// <summary>Raised when a row expands or collapses.</summary>
    public Action<TimelineExpandedChangedEventArgs>? OnExpandedChanged { get; set; }

    /// <summary>Tightens row padding and gaps (TKCode.Arc narrow layout below 420px).</summary>
    public bool IsNarrow { get; set; }

    /// <summary>Optional motion preference override; defaults to <see cref="ArcThemeManager.MotionLevel"/>.</summary>
    public ArcMotionLevel? MotionLevel { get; set; }

    /// <summary>Empty state message when no events match the current filter.</summary>
    public string EmptyText { get; set; } = "No activity yet.";

    /// <summary>Callback invoked once when the component mounts, exposing the instance for imperative control/tests.</summary>
    public Action<Timeline>? OnReady { get; set; }

    /// <summary>Additional Tailwind classes merged onto the timeline root.</summary>
    public string? Class { get; set; }

    /// <summary>Additional HTML/ARIA attributes merged onto the timeline root.</summary>
    public AttributeDictionary? Rest { get; set; }

    // =========================================================================
    // Diagnostics & Imperative API (matching TKCode.Arc)
    // =========================================================================

    /// <summary>Number of times <see cref="Build"/> has executed (used to verify 0 per-frame DOM rebuilds).</summary>
    public int BuildCount => _buildCount;

    /// <summary>True while the shared live-marker pulse timer is actively ticking.</summary>
    public bool HasActivePulseTimer => _pulseTimer is not null;

    /// <summary>True while an imperative detail-reveal animation timer is actively ticking.</summary>
    public bool HasActiveAnimationTimer => _detailAnimTimer is not null;

    /// <summary>Snapshot of mounted vs lazy-unmounted subtrees from the most recent build.</summary>
    public TimelineSubtreeStats SubtreeStats => _subtreeStats;

    /// <summary>Active category filter (controlled <see cref="SelectedCategory"/> or internal state).</summary>
    public string? ActiveCategory => SelectedCategory ?? _localCategory.Peek();

    /// <summary>Whether the event row with <paramref name="id"/> is currently expanded.</summary>
    public bool IsExpanded(string id) => !string.IsNullOrEmpty(id) && _expanded.Contains(id);

    /// <summary>Expands the row with <paramref name="id"/> (rows without detail stay closed).</summary>
    public void Expand(string id) => SetExpanded(id, true);

    /// <summary>Collapses the row with <paramref name="id"/>.</summary>
    public void Collapse(string id) => SetExpanded(id, false);

    /// <summary>Toggles expansion of the row with <paramref name="id"/>.</summary>
    public void Toggle(string id) => SetExpanded(id, !_expanded.Contains(id));

    /// <summary>Sets the active category filter (null shows all categories).</summary>
    public void SetCategory(string? category)
    {
        string? normalized = string.IsNullOrWhiteSpace(category) ? null : category;
        if (string.Equals(_localCategory.Peek(), normalized, StringComparison.OrdinalIgnoreCase))
        {
            return;
        }
        _localCategory.Value = normalized;
        OnCategoryChanged?.Invoke(normalized);
    }

    // =========================================================================
    // Lifecycle
    // =========================================================================

    protected override void OnMount()
    {
        OnReady?.Invoke(this);
        SyncPulseTimer();
    }

    protected override void OnUnmount()
    {
        StopPulseTimer();
        StopDetailAnimation();
        _liveMarkers.Clear();
    }

    // =========================================================================
    // Build
    // =========================================================================

    protected override Node Build()
    {
        _buildCount++;
        _ = _expandedVersion.Value;
        string? localCat = _localCategory.Value;
        string? activeCategory = SelectedCategory ?? localCat;

        SyncExpandedState();

        var tokens = ArcThemeManager.Tokens;
        var palette = TimelineTokens.ResolvePalette(tokens);
        var motion = EffectiveMotionLevel;
        bool compact = Density == TimelineDensity.Compact;
        bool isRichMode = Events is not null;
        bool showDayHeaders = ShowDayHeaders ?? isRichMode;
        DateTimeOffset effectiveNow = Now == default ? DateTimeOffset.UtcNow : Now;
        var zone = TimeZone ?? TimeZoneInfo.Utc;
        var culture = Culture ?? TimelineFormatting.DefaultCulture;
        int headingLevel = Math.Clamp(HeadingLevel, 2, 6);

        var sourceEvents = ResolveSourceEvents();
        _effectiveEvents = sourceEvents;

        var categories = ShowCategoryFilter ? TimelineFormatting.ExtractCategories(sourceEvents) : Array.Empty<string>();
        var groups = TimelineFormatting.BuildGroups(
            sourceEvents,
            activeCategory,
            sortNewestFirst: isRichMode,
            groupByDay: showDayHeaders,
            effectiveNow,
            zone,
            culture);

        _expandableTriggers.Clear();
        _detailRefs.Clear();

        int mountedRows = 0;
        int mountedDayHeaders = 0;
        int mountedDetails = 0;
        int collapsedDetails = 0;
        int liveMarkers = 0;
        int mountedRails = 0;
        int filteredEventCount = 0;

        double markerSize = compact ? TimelineTokens.CompactMarkerSize : TimelineTokens.MarkerSize;
        double markerTop = compact ? TimelineTokens.CompactMarkerTop : TimelineTokens.MarkerTop;
        double dayGap = compact ? TimelineTokens.CompactDayGap : TimelineTokens.DayGap;
        DateOnly today = TimelineFormatting.DayOf(effectiveNow, zone);

        _registerLiveDelegate ??= RegisterLiveMarker;
        _unregisterLiveDelegate ??= UnregisterLiveMarker;

        var rootChildren = new NodeList(groups.Count + 2);

        // Optional category filter bar
        if (ShowCategoryFilter && categories.Count > 0)
        {
            rootChildren.Add(BuildCategoryFilterBar(categories, activeCategory, palette));
        }

        if (groups.Count == 0)
        {
            var empty = new Div
            {
                Class = "py-6 px-3 text-sm text-muted text-center rounded-control border border-dashed border-border",
                Children = [new UIText(EmptyText)],
            };
            empty.Attributes["data-slot"] = "arc-timeline-empty";
            rootChildren.Add(empty);
        }
        else
        {
            var listChildren = new NodeList(groups.Count * 4);
            for (int g = 0; g < groups.Count; g++)
            {
                var group = groups[g];
                filteredEventCount += group.Events.Count;

                if (showDayHeaders && !string.IsNullOrEmpty(group.Label))
                {
                    listChildren.Add(BuildDayHeader(group, headingLevel, compact, g > 0, dayGap, palette));
                    mountedDayHeaders++;
                }

                for (int i = 0; i < group.Events.Count; i++)
                {
                    var ev = group.Events[i];
                    bool isLastInGroup = i == group.Events.Count - 1;
                    bool hasDetail = ev.HasDetail;
                    bool isExpanded = hasDetail && _expanded.Contains(ev.Id);
                    bool isLive = ev.EffectiveIsLive;

                    if (hasDetail)
                    {
                        if (isExpanded)
                        {
                            mountedDetails++;
                        }
                        else
                        {
                            collapsedDetails++;
                        }
                    }
                    if (isLive)
                    {
                        liveMarkers++;
                    }
                    if (!isLastInGroup)
                    {
                        mountedRails++;
                    }
                    mountedRows++;

                    listChildren.Add(BuildEventRow(
                        ev,
                        isLastInGroup,
                        isExpanded,
                        isRichMode,
                        compact,
                        markerSize,
                        markerTop,
                        dayGap,
                        showDayHeaders,
                        today,
                        effectiveNow,
                        zone,
                        culture,
                        palette,
                        motion));
                }
            }

            var feedList = new Div
            {
                Class = "flex flex-col",
                Role = Role.List,
                Children = listChildren,
            };
            feedList.Attributes["data-slot"] = "arc-timeline-list";
            rootChildren.Add(feedList);
        }

        _subtreeStats = new TimelineSubtreeStats(
            MountedRows: mountedRows,
            MountedDayHeaders: mountedDayHeaders,
            MountedDetails: mountedDetails,
            CollapsedDetails: collapsedDetails,
            LiveMarkers: liveMarkers,
            MountedRails: mountedRails,
            TotalFilteredEvents: filteredEventCount,
            TotalEvents: sourceEvents.Count);

        // Keep pulse timer synced if motion level or live marker presence changed
        if (IsMounted)
        {
            if (liveMarkers == 0 || motion != ArcMotionLevel.Full)
            {
                StopPulseTimer();
            }
            else if (_liveMarkers.Count > 0)
            {
                EnsurePulseTimer();
            }
        }

        var root = ArcParts.Style(
            new Div
            {
                Ref = DemoViewport.Enabled ? _rootRef ??= new() : null,
                Role = Role.Region,
                Children = rootChildren,
            },
            "arc-timeline",
            "flex flex-col min-w-0",
            Class,
            Rest);

        root.Attributes["aria-label"] = Label;
        root.Attributes["data-density"] = compact ? "compact" : "default";
        if (IsNarrow)
        {
            root.Attributes["data-narrow"] = "true";
        }
        return root;
    }

    // =========================================================================
    // Subtree Builders
    // =========================================================================

    private Node BuildCategoryFilterBar(
        IReadOnlyList<string> categories,
        string? activeCategory,
        in TimelinePalette palette)
    {
        var pills = new NodeList(categories.Count + 1);
        pills.Add(BuildCategoryPill("All", null, activeCategory is null, palette));

        for (int i = 0; i < categories.Count; i++)
        {
            string cat = categories[i];
            bool active = string.Equals(activeCategory, cat, StringComparison.OrdinalIgnoreCase);
            pills.Add(BuildCategoryPill(cat, cat, active, palette));
        }

        var bar = new Div
        {
            Class = "flex flex-wrap items-center gap-1.5 pb-3",
            Role = Role.Group,
            Children = pills,
        };
        bar.Attributes["aria-label"] = "Filter by category";
        bar.Attributes["data-slot"] = "arc-timeline-filters";
        return bar;
    }

    private Node BuildCategoryPill(string label, string? value, bool active, in TimelinePalette palette)
    {
        string style = active
            ? FormattableString.Invariant(
                $"background-color:{Oklch.ToCssHex(palette.CategoryActiveBg)};color:{Oklch.ToCssHex(palette.CategoryActiveFg)};border-color:{Oklch.ToCssHex(palette.CategoryActiveBorder)};")
            : FormattableString.Invariant(
                $"background-color:{Oklch.ToCssHex(palette.CategoryIdleBg)};color:{Oklch.ToCssHex(palette.CategoryIdleFg)};border-color:transparent;");

        var btn = new UIButton
        {
            Class = "inline-flex items-center px-2.5 py-1 rounded-pill border text-xs font-medium cursor-pointer transition-colors outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
            OnClick = _ => SetCategory(value),
            Children = [new UIText(label)],
        };
        btn.Attributes["type"] = "button";
        btn.Attributes["style"] = style;
        btn.Attributes["aria-pressed"] = active ? "true" : "false";
        btn.Attributes["data-slot"] = "arc-timeline-filter-pill";
        btn.Attributes["data-category"] = value ?? "all";
        return btn;
    }

    private static Node BuildDayHeader(
        TimelineDayGroup group,
        int headingLevel,
        bool compact,
        bool hasTopSpacing,
        double dayGap,
        in TimelinePalette palette)
    {
        int count = group.Events.Count;
        string countText = count == 1 ? "1 update" : $"{count} updates";
        string padClass = compact ? "py-1.5 pr-2" : "py-2 pr-3";
        string marginStyle = hasTopSpacing
            ? FormattableString.Invariant($"margin-top:{dayGap:0}px;background-color:{Oklch.ToCssHex(palette.Surface)};")
            : FormattableString.Invariant($"background-color:{Oklch.ToCssHex(palette.Surface)};");

        var header = new Div
        {
            Class = ArcParts.Cn("flex items-baseline justify-between gap-2", padClass),
            Role = Role.Heading,
            Children =
            [
                new UIText(group.Label)
                {
                    Class = "text-sm font-medium text-foreground truncate",
                },
                new UIText(countText)
                {
                    Class = "text-xs text-muted tabular-nums shrink-0",
                },
            ],
        };
        header.Attributes["style"] = marginStyle;
        header.Attributes["aria-level"] = headingLevel.ToString(CultureInfo.InvariantCulture);
        header.Attributes["data-slot"] = "arc-timeline-day";
        return header;
    }

    private Node BuildEventRow(
        TimelineEvent ev,
        bool isLastInGroup,
        bool isExpanded,
        bool isRichMode,
        bool compact,
        double markerSize,
        double markerTop,
        double dayGap,
        bool showDayHeaders,
        DateOnly today,
        DateTimeOffset now,
        TimeZoneInfo zone,
        CultureInfo culture,
        in TimelinePalette palette,
        ArcMotionLevel motion)
    {
        bool hasDetail = ev.HasDetail;
        string eventId = ev.Id;

        // ---- 1. Left gutter: marker + retained DrawingSurface connector rail ----
        Node markerNode = BuildMarker(ev, markerSize, palette, motion);
        var railChildren = new NodeList(2);
        railChildren.Add(markerNode);

        if (!isLastInGroup)
        {
            Color railColor = ev.RailStyle switch
            {
                TimelineRailStyle.Dashed => palette.RailDashedColor,
                TimelineRailStyle.Pending => palette.RailPendingColor,
                _ => palette.RailSolidColor,
            };
            railChildren.Add(new TimelineConnectorRail
            {
                Key = $"rail:{eventId}",
                RailColor = railColor,
                RailStyle = ev.RailStyle,
            });
        }

        string gutterStyle = FormattableString.Invariant($"width:{markerSize:0}px;padding-top:{markerTop:0}px;");
        var gutter = new Div
        {
            Class = "flex flex-col items-center shrink-0 self-stretch",
            Children = railChildren,
        };
        gutter.Attributes["style"] = gutterStyle;

        // ---- 2. Time label formatting ----
        string timeLabel;
        string timeFull;
        if (!string.IsNullOrEmpty(ev.Timestamp))
        {
            timeLabel = ev.Timestamp!;
            timeFull = ev.Timestamp!;
        }
        else if (ev.At != default)
        {
            DateOnly evDay = TimelineFormatting.DayOf(ev.At, zone);
            (timeLabel, timeFull) = TimelineFormatting.FormatTimeLabels(
                ev.At, evDay, today, now, zone, culture, TimestampFormat);
        }
        else
        {
            timeLabel = string.Empty;
            timeFull = string.Empty;
        }

        // ---- 3. Trigger / header row ----
        var titleChildren = new NodeList(2);
        if (!string.IsNullOrEmpty(ev.Actor))
        {
            var actorSpan = new Span
            {
                Class = "font-medium text-foreground",
                Children = [new UIText(ev.Actor!)],
            };
            actorSpan.Attributes["data-slot"] = "arc-timeline-actor";
            titleChildren.Add(actorSpan);
            titleChildren.Add(new UIText(" " + ev.Title) { Class = "text-secondary" });
        }
        else
        {
            titleChildren.Add(new UIText(ev.Title)
            {
                Class = isRichMode ? "font-medium text-foreground" : "text-sm font-medium text-foreground",
            });
        }

        var textColChildren = new NodeList(3);
        var titleLine = new Div
        {
            Class = compact
                ? "text-xs leading-snug break-words"
                : "text-sm leading-5 break-words",
            Children = titleChildren,
        };
        titleLine.Attributes["data-slot"] = "arc-timeline-title";
        textColChildren.Add(titleLine);

        if (!string.IsNullOrEmpty(ev.Meta))
        {
            var metaNode = new UIText(ev.Meta!)
            {
                Class = compact
                    ? "text-xs text-muted leading-snug mt-0.5 break-words"
                    : "text-xs text-muted leading-relaxed mt-0.5 break-words",
            };
            metaNode.Attributes["data-slot"] = "arc-timeline-meta";
            textColChildren.Add(metaNode);
        }

        if (!string.IsNullOrEmpty(ev.Category) && !compact)
        {
            var badge = new Span
            {
                Class = "inline-flex items-center self-start mt-1 px-1.5 py-0.5 rounded text-[11px] font-medium text-muted bg-surface-muted",
                Children = [new UIText(ev.Category!)],
            };
            badge.Attributes["data-slot"] = "arc-timeline-category";
            textColChildren.Add(badge);
        }

        var textCol = new Div
        {
            Class = "flex flex-col flex-1 min-w-0",
            Children = textColChildren,
        };

        var triggerRowChildren = new NodeList(3);
        triggerRowChildren.Add(textCol);

        if (!string.IsNullOrEmpty(timeLabel))
        {
            var timeNode = new UIText(timeLabel)
            {
                Class = "text-xs text-muted tabular-nums shrink-0 text-right min-w-[44px] leading-5",
            };
            timeNode.Attributes["data-slot"] = "arc-timeline-time";
            if (!string.IsNullOrEmpty(timeFull))
            {
                timeNode.Attributes["title"] = timeFull;
            }
            triggerRowChildren.Add(timeNode);
        }

        if (hasDetail)
        {
            var chevronWrap = new Span
            {
                Class = "inline-flex items-center justify-center shrink-0 text-muted mt-0.5 transition-transform",
                Children = [ArcParts.Glyph(ArcIcons.ChevronDown, "size-4 pointer-events-none")],
            };
            chevronWrap.Attributes["style"] = isExpanded ? "transform:rotate(180deg);" : "transform:rotate(0deg);";
            chevronWrap.Attributes["data-slot"] = "arc-timeline-chevron";
            triggerRowChildren.Add(chevronWrap);
        }

        string triggerPad = compact
            ? (IsNarrow ? "py-1.5 px-2" : "py-1.5 px-2.5")
            : (IsNarrow ? "py-2.5 px-2" : "py-3 px-3");
        string triggerGap = IsNarrow ? "gap-2" : "gap-3";

        Node triggerNode;
        if (hasDetail)
        {
            var triggerRef = new Ref<Element>();
            _expandableTriggers.Add((eventId, triggerRef));

            string accTitle = string.IsNullOrEmpty(ev.Actor) ? ev.Title : $"{ev.Actor} {ev.Title}";
            string accName = string.IsNullOrEmpty(ev.Meta)
                ? (string.IsNullOrEmpty(timeFull) ? accTitle : $"{accTitle}, {timeFull}")
                : (string.IsNullOrEmpty(timeFull) ? $"{accTitle}, {ev.Meta}" : $"{accTitle}, {ev.Meta}, {timeFull}");

            var btn = new UIButton
            {
                Ref = triggerRef,
                Class = ArcParts.Cn(
                    "w-full flex items-start text-left rounded-control bg-transparent border-0 cursor-pointer hover:bg-surface-muted transition-colors outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                    triggerPad,
                    triggerGap),
                OnClick = _ => Toggle(eventId),
                OnKeyDown = e => HandleTriggerKeyDown(eventId, e),
                Children = triggerRowChildren,
            };
            btn.Attributes["type"] = "button";
            btn.Attributes["aria-expanded"] = isExpanded ? "true" : "false";
            btn.Attributes["aria-label"] = accName;
            btn.Attributes["data-slot"] = "arc-timeline-trigger";
            triggerNode = btn;
        }
        else
        {
            var header = new Div
            {
                Class = ArcParts.Cn("w-full flex items-start rounded-control", triggerPad, triggerGap),
                Children = triggerRowChildren,
            };
            header.Attributes["data-slot"] = "arc-timeline-header";
            triggerNode = header;
        }

        // ---- 4. Lazy collapsible detail subtree (ONLY mounted when expanded!) ----
        var contentChildren = new NodeList(2);
        contentChildren.Add(triggerNode);

        if (hasDetail && isExpanded)
        {
            var detailRef = new Ref<Element>();
            _detailRefs[eventId] = detailRef;

            Node detailInner = ev.Detail switch
            {
                Node node => node,
                _ => new UIText(ev.Detail?.ToString() ?? string.Empty)
                {
                    Class = "text-xs text-secondary leading-relaxed break-words",
                },
            };

            string detailPad = compact
                ? (IsNarrow ? "px-2 pb-2" : "px-2.5 pb-2.5")
                : (IsNarrow ? "px-2 pb-3" : "px-3 pb-4");

            var detailContainer = new Div
            {
                Ref = detailRef,
                Class = ArcParts.Cn("text-xs text-secondary", detailPad),
                Children = [detailInner],
            };
            detailContainer.Attributes["data-slot"] = "arc-timeline-detail";
            contentChildren.Add(detailContainer);
        }

        string rowBottomClass = isLastInGroup
            ? (showDayHeaders ? (compact ? "pb-2" : "pb-3") : "pb-0")
            : (compact ? "pb-1" : "pb-2");

        var contentCol = new Div
        {
            Class = ArcParts.Cn("flex-1 min-w-0 flex flex-col", rowBottomClass),
            Children = contentChildren,
        };

        var row = new Div
        {
            Class = ArcParts.Cn("flex items-stretch", IsNarrow ? "gap-2" : "gap-2.5"),
            Role = Role.ListItem,
            Children = [gutter, contentCol],
        };
        row.Attributes["data-slot"] = "arc-timeline-item";
        row.Attributes["data-event-id"] = eventId;
        row.Attributes["data-tone"] = ev.Tone.ToString().ToLowerInvariant();
        if (hasDetail)
        {
            row.Attributes["data-expandable"] = "true";
            row.Attributes["data-expanded"] = isExpanded ? "true" : "false";
        }
        return row;
    }

    private Node BuildMarker(
        TimelineEvent ev,
        double markerSize,
        in TimelinePalette palette,
        ArcMotionLevel motion)
    {
        bool isLive = ev.EffectiveIsLive;

        // Priority: Explicit Pulse/Live > Avatar > Icon > Ring > Dot
        if (isLive)
        {
            Color toneColor = ev.Tone == TimelineTone.Neutral
                ? palette.Accent
                : TimelineTokens.ToneColor(ev.Tone, palette);

            return new TimelineMarkerSurface
            {
                Key = $"marker:{ev.Id}",
                Kind = TimelineMarkerKind.Pulse,
                MarkerColor = toneColor,
                SurfaceColor = palette.Surface,
                RingHairlineColor = palette.MarkerRingColor,
                Diameter = markerSize,
                IsLive = true,
                ReducedStaticHalo = motion != ArcMotionLevel.Full,
                OnRegisterLive = _registerLiveDelegate,
                OnUnregisterLive = _unregisterLiveDelegate,
            };
        }

        if (ev.MarkerKind == TimelineMarkerKind.Auto && !string.IsNullOrWhiteSpace(ev.Avatar))
        {
            return TimelineVisuals.RenderAvatarMarker(ev.Actor ?? ev.Title, ev.Avatar, markerSize, palette);
        }

        if ((ev.MarkerKind == TimelineMarkerKind.Auto || ev.MarkerKind == TimelineMarkerKind.Icon) && ev.Icon is not null)
        {
            return TimelineVisuals.RenderIconMarker(ev, markerSize, palette);
        }

        TimelineMarkerKind resolvedKind = ev.MarkerKind == TimelineMarkerKind.Ring
            ? TimelineMarkerKind.Ring
            : TimelineMarkerKind.Dot;

        return new TimelineMarkerSurface
        {
            Key = $"marker:{ev.Id}",
            Kind = resolvedKind,
            MarkerColor = TimelineTokens.ToneColor(ev.Tone, palette),
            SurfaceColor = palette.Surface,
            RingHairlineColor = palette.MarkerRingColor,
            Diameter = markerSize,
            IsLive = false,
        };
    }

    // =========================================================================
    // Source & Expansion State Management
    // =========================================================================

    private IReadOnlyList<TimelineEvent> ResolveSourceEvents()
    {
        if (Events is not null)
        {
            return Events;
        }

        var legacy = Items ?? Array.Empty<TimelineItem>();
        if (legacy.Count == 0)
        {
            return Array.Empty<TimelineEvent>();
        }

        if (ReferenceEquals(_lastLegacyItems, legacy) && _legacyAdapterCache is not null)
        {
            return _legacyAdapterCache;
        }

        _lastLegacyItems = legacy;
        var adapted = new List<TimelineEvent>(legacy.Count);
        for (int i = 0; i < legacy.Count; i++)
        {
            var item = legacy[i];
            adapted.Add(new TimelineEvent
            {
                Id = $"item-{i}",
                Title = item.Title,
                Meta = item.Description,
                Timestamp = item.Timestamp,
                Tone = item.Tone,
                Icon = item.Icon,
            });
        }
        _legacyAdapterCache = adapted;
        return adapted;
    }

    private void SyncExpandedState()
    {
        if (ExpandedIds is not null)
        {
            if (!ReferenceEquals(_lastControlledExpanded, ExpandedIds))
            {
                _lastControlledExpanded = ExpandedIds;
                _expanded.Clear();
                for (int i = 0; i < ExpandedIds.Count; i++)
                {
                    if (!string.IsNullOrEmpty(ExpandedIds[i]))
                    {
                        _expanded.Add(ExpandedIds[i]);
                    }
                }
            }
            _expandedInitialized = true;
            return;
        }

        if (!_expandedInitialized)
        {
            _expandedInitialized = true;
            if (DefaultExpandedIds is not null)
            {
                for (int i = 0; i < DefaultExpandedIds.Count; i++)
                {
                    if (!string.IsNullOrEmpty(DefaultExpandedIds[i]))
                    {
                        _expanded.Add(DefaultExpandedIds[i]);
                    }
                }
            }
        }
    }

    private void SetExpanded(string id, bool expanded)
    {
        if (string.IsNullOrEmpty(id))
        {
            return;
        }

        TimelineEvent? target = FindEventById(id);
        if (expanded && target is not null && !target.HasDetail)
        {
            return;
        }

        bool changed = expanded ? _expanded.Add(id) : _expanded.Remove(id);
        if (!changed)
        {
            return;
        }

        _expandedVersion.Value = _expandedVersion.Peek() + 1;

        if (target is not null)
        {
            OnExpandedChanged?.Invoke(new TimelineExpandedChangedEventArgs(target, expanded));
        }

        if (expanded)
        {
            StartDetailReveal(id);
        }
        else if (string.Equals(_detailAnimId, id, StringComparison.Ordinal))
        {
            StopDetailAnimation();
        }
    }

    private TimelineEvent? FindEventById(string id)
    {
        var list = _effectiveEvents;
        for (int i = 0; i < list.Count; i++)
        {
            if (string.Equals(list[i].Id, id, StringComparison.Ordinal))
            {
                return list[i];
            }
        }
        return null;
    }

    // =========================================================================
    // Keyboard Roving Navigation (ArrowUp / ArrowDown / Home / End)
    // =========================================================================

    private void HandleTriggerKeyDown(string currentId, KeyEvent e)
    {
        if (_expandableTriggers.Count <= 1)
        {
            return;
        }

        int currentIdx = -1;
        for (int i = 0; i < _expandableTriggers.Count; i++)
        {
            if (string.Equals(_expandableTriggers[i].Id, currentId, StringComparison.Ordinal))
            {
                currentIdx = i;
                break;
            }
        }
        if (currentIdx < 0)
        {
            return;
        }

        int nextIdx = e.Key switch
        {
            "ArrowDown" => Math.Min(_expandableTriggers.Count - 1, currentIdx + 1),
            "ArrowUp" => Math.Max(0, currentIdx - 1),
            "Home" => 0,
            "End" => _expandableTriggers.Count - 1,
            _ => -1,
        };

        if (nextIdx >= 0 && nextIdx != currentIdx)
        {
            e.PreventDefault();
            _expandableTriggers[nextIdx].TriggerRef.Current?.Focus();
        }
    }

    // =========================================================================
    // Shared Imperative Zero-Rebuild Live Pulse Scheduler
    // =========================================================================

    private ArcMotionLevel EffectiveMotionLevel => MotionLevel ?? ArcThemeManager.MotionLevel;

    private void RegisterLiveMarker(TimelineMarkerSurface marker)
    {
        if (!_liveMarkers.Contains(marker))
        {
            _liveMarkers.Add(marker);
        }
        SyncPulseTimer();
    }

    private void UnregisterLiveMarker(TimelineMarkerSurface marker)
    {
        _liveMarkers.Remove(marker);
        if (_liveMarkers.Count == 0)
        {
            StopPulseTimer();
        }
    }

    private void SyncPulseTimer()
    {
        if (!IsMounted || _liveMarkers.Count == 0 || EffectiveMotionLevel != ArcMotionLevel.Full)
        {
            StopPulseTimer();
            return;
        }
        EnsurePulseTimer();
    }

    private void EnsurePulseTimer()
    {
        if (_pulseTimer is not null || !IsMounted || Root?.Clock is not { } clock)
        {
            return;
        }
        _pulseOrigin = clock.Now;
        _pulseStep ??= TickPulse;
        _pulseTimer = clock.Schedule(s_frameStep, _pulseStep);
    }

    private void TickPulse()
    {
        _pulseTimer = null;
        if (!IsMounted || _liveMarkers.Count == 0 || EffectiveMotionLevel != ArcMotionLevel.Full || Root?.Clock is not { } clock)
        {
            return;
        }

        if (DemoViewport.Enabled && _rootRef is { } view &&
            (_viewport ??= new(view, SyncPulseTimer)).WaitIfHidden(Root))
            return;

        double elapsed = Math.Max(0.0, (clock.Now - _pulseOrigin).TotalSeconds);
        double phase = (elapsed / TimelineTokens.LivePulsePeriodSeconds) % 1.0;

        for (int i = 0; i < _liveMarkers.Count; i++)
        {
            _liveMarkers[i].AdvancePulse(phase);
        }

        _pulseTimer = clock.Schedule(s_frameStep, _pulseStep!);
    }

    private void StopPulseTimer()
    {
        _viewport?.Cancel();
        _pulseTimer?.Dispose();
        _pulseTimer = null;
    }

    // =========================================================================
    // Imperative Zero-Rebuild Detail Reveal Micro-Motion
    // =========================================================================

    private void StartDetailReveal(string id)
    {
        StopDetailAnimation();
        var level = EffectiveMotionLevel;
        if (level == ArcMotionLevel.Off || !IsMounted || Root?.Clock is not { } clock)
        {
            return;
        }

        _detailAnimId = id;
        _detailAnimReduced = level == ArcMotionLevel.Reduced;
        _detailAnimDurationSec = _detailAnimReduced ? 0.15 : 0.22;
        _detailAnimStart = clock.Now;
        _detailAnimStep ??= TickDetailReveal;
        _detailAnimTimer = clock.Schedule(s_frameStep, _detailAnimStep);
    }

    private void TickDetailReveal()
    {
        _detailAnimTimer = null;
        if (!IsMounted || _detailAnimId is null || Root?.Clock is not { } clock)
        {
            StopDetailAnimation();
            return;
        }

        double elapsed = Math.Max(0.0, (clock.Now - _detailAnimStart).TotalSeconds);
        double t = _detailAnimDurationSec <= 0.0 ? 1.0 : Math.Clamp(elapsed / _detailAnimDurationSec, 0.0, 1.0);

        if (_detailRefs.TryGetValue(_detailAnimId, out var detailRef) && detailRef.Current is { } el)
        {
            if (t >= 1.0)
            {
                el.SetStyleOverride("opacity", null);
                el.SetStyleOverride("transform", null);
                StopDetailAnimation();
                return;
            }

            double eased = 1.0 - Math.Pow(1.0 - t, 3.0);
            el.SetStyleOverride("opacity", eased.ToString("0.###", CultureInfo.InvariantCulture));
            if (!_detailAnimReduced)
            {
                double dy = -4.0 * (1.0 - eased);
                el.SetStyleOverride("transform", FormattableString.Invariant($"translateY({dy:0.##}px)"));
            }
        }
        else if (t >= 1.0)
        {
            StopDetailAnimation();
            return;
        }

        _detailAnimTimer = clock.Schedule(s_frameStep, _detailAnimStep!);
    }

    private void StopDetailAnimation()
    {
        if (_detailAnimId is not null && _detailRefs.TryGetValue(_detailAnimId, out var detailRef) && detailRef.Current is { } el)
        {
            el.SetStyleOverride("opacity", null);
            el.SetStyleOverride("transform", null);
        }
        _detailAnimTimer?.Dispose();
        _detailAnimTimer = null;
        _detailAnimId = null;
    }
}
