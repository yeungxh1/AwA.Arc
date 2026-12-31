using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using AwA.Arc.Motion;
using AwAUI.Svg;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIInput = AwAUI.UI.Input;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc;

/// <summary>An applied filter chip shown in <see cref="FilterToolbar"/> (e.g. "Status: Open").</summary>
public sealed record FilterChip(string Id, string Label, string? Value = null)
{
    /// <summary>Formatted display string ("Label: Value" or "Label").</summary>
    public string Text => string.IsNullOrEmpty(Value) ? Label : Label + ": " + Value;
}

/// <summary>One selectable option under a <see cref="FilterField"/>.</summary>
public sealed record FilterOption(string Value, string? Label = null, string? Hint = null, SvgDocument? Icon = null)
{
    public string Text => string.IsNullOrEmpty(Label) ? Value : Label;
}

/// <summary>A filterable field exposed in <see cref="FilterMenu"/> and <see cref="FilterToolbar"/>.</summary>
public sealed record FilterField(
    string Id,
    string Label,
    IReadOnlyList<FilterOption> Options,
    SvgDocument? Icon = null);

/// <summary>
/// Two-step filter picker menu: pick a <see cref="FilterField"/>, then pick one of its <see cref="FilterOption"/> values.
/// Supports instant inline search filtering and keyboard Escape dismissal.
/// </summary>
public sealed partial class FilterMenu : Component
{
    private readonly State<bool> _open = new(false);
    private readonly State<string?> _selectedFieldId = new((string?)null);
    private readonly State<string> _query = new("");
    private string? _lastFieldId;
    private bool _wasOpen;

    /// <summary>Filterable fields shown in the menu.</summary>
    public IReadOnlyList<FilterField> Fields { get; set; } = Array.Empty<FilterField>();

    /// <summary>Currently applied filter chips (highlighted with check indicators).</summary>
    public IReadOnlyList<FilterChip>? ActiveFilters { get; set; }

    /// <summary>Trigger button text (default "Add filter").</summary>
    public string TriggerLabel { get; set; } = "Add filter";

    /// <summary>Invoked when a field and option are selected.</summary>
    public Action<FilterChip>? OnSelectFilter { get; set; }

    /// <summary>Disables the trigger button.</summary>
    public bool Disabled { get; set; }

    /// <summary>Additional Tailwind classes merged onto the root wrapper.</summary>
    public string? Class { get; set; }

    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        var fields = Fields ?? Array.Empty<FilterField>();
        bool isOpen = _open.Value && !Disabled;
        string? activeFieldId = _selectedFieldId.Value;
        string query = _query.Value;

        FilterField? activeField = null;
        if (activeFieldId is not null)
        {
            for (int i = 0; i < fields.Count; i++)
            {
                if (string.Equals(fields[i].Id, activeFieldId, StringComparison.Ordinal))
                {
                    activeField = fields[i];
                    break;
                }
            }
        }

        var trigger = new UIButton
        {
            Disabled = Disabled || fields.Count == 0,
            Class = "inline-flex h-8 items-center gap-1.5 rounded-pill border border-border bg-surface px-3 text-xs font-medium text-foreground hover:border-border-strong hover:bg-surface-muted arc-press-97 transition-colors outline-none focus-visible:ring-2 focus-visible:ring-focus-ring disabled:opacity-40 cursor-pointer",
            OnClick = _ =>
            {
                bool next = !_open.Peek();
                _open.Value = next;
                if (!next)
                {
                    _selectedFieldId.Value = null;
                    _query.Value = "";
                }
            },
            Children =
            [
                ArcParts.Glyph(ArcIcons.ListFilter, "size-3.5 text-secondary pointer-events-none"),
                new UIText(TriggerLabel),
            ],
        };
        trigger.Attributes["type"] = "button";
        trigger.Attributes["aria-haspopup"] = "menu";
        trigger.Attributes["aria-expanded"] = isOpen ? "true" : "false";
        trigger.Attributes["data-slot"] = "arc-filter-menu-trigger";

        var children = new NodeList(2) { trigger };

        if (isOpen)
        {
            string? stepAnim = null;
            if (_wasOpen && !string.Equals(_lastFieldId, activeFieldId, StringComparison.Ordinal))
            {
                stepAnim = activeField is not null ? "animate-arc-tab-next" : "animate-arc-tab-prev";
            }
            _wasOpen = true;
            _lastFieldId = activeFieldId;

            var menuNodes = new NodeList();

            if (activeField is not null)
            {
                var backBtn = new UIButton
                {
                    Class = "flex w-full items-center gap-1.5 border-b border-border-subtle px-2.5 py-2 text-xs font-medium text-secondary hover:bg-surface-muted hover:text-foreground transition-colors cursor-pointer",
                    OnClick = _ =>
                    {
                        _selectedFieldId.Value = null;
                        _query.Value = "";
                    },
                    Children =
                    [
                        ArcParts.Glyph(ArcIcons.ChevronLeft, "size-3.5 pointer-events-none"),
                        new UIText(activeField.Label) { Class = "text-foreground" },
                    ],
                };
                backBtn.Attributes["type"] = "button";
                backBtn.Attributes["data-slot"] = "arc-filter-menu-back";
                menuNodes.Add(backBtn);
            }

            var searchInput = new UIInput
            {
                Value = query,
                Placeholder = activeField is null ? "Filter fields..." : "Filter " + activeField.Label.ToLowerInvariant() + "...",
                Class = "h-8 w-full border-b border-border-subtle bg-transparent px-3 text-xs text-foreground placeholder:text-muted outline-none",
                OnInput = e => _query.Value = e.Value ?? "",
                OnKeyDown = e =>
                {
                    if (e.Key == "Escape")
                    {
                        e.PreventDefault();
                        CloseMenu();
                    }
                },
            };
            searchInput.Attributes["data-slot"] = "arc-filter-menu-search";
            menuNodes.Add(searchInput);

            var listItems = new NodeList();
            if (activeField is null)
            {
                for (int i = 0; i < fields.Count; i++)
                {
                    var field = fields[i];
                    if (!string.IsNullOrEmpty(query) &&
                        !field.Label.Contains(query, StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }

                    string fid = field.Id;
                    var rowChildren = new NodeList(3);
                    if (field.Icon is not null)
                    {
                        rowChildren.Add(ArcParts.Glyph(field.Icon, "size-3.5 shrink-0 text-secondary pointer-events-none"));
                    }
                    rowChildren.Add(new UIText(field.Label) { Class = "flex-1 truncate text-left text-xs font-medium text-foreground" });
                    rowChildren.Add(ArcParts.Glyph(ArcIcons.ChevronRight, "size-3.5 shrink-0 text-muted pointer-events-none"));

                    var fieldBtn = new UIButton
                    {
                        Role = Role.MenuItem,
                        Class = "flex w-full items-center gap-2 rounded-control px-2.5 py-1.5 text-left hover:bg-surface-muted transition-colors cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                        OnClick = _ =>
                        {
                            _selectedFieldId.Value = fid;
                            _query.Value = "";
                        },
                        Children = rowChildren,
                    };
                    fieldBtn.Attributes["type"] = "button";
                    fieldBtn.Attributes["data-slot"] = "arc-filter-menu-field";
                    fieldBtn.Attributes["data-field-id"] = fid;
                    listItems.Add(fieldBtn);
                }
            }
            else
            {
                var field = activeField;
                for (int i = 0; i < field.Options.Count; i++)
                {
                    var opt = field.Options[i];
                    if (!string.IsNullOrEmpty(query) &&
                        !opt.Text.Contains(query, StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }

                    bool isApplied = IsOptionApplied(field.Id, opt.Value);
                    var optChildren = new NodeList(4);
                    if (opt.Icon is not null)
                    {
                        optChildren.Add(ArcParts.Glyph(opt.Icon, "size-3.5 shrink-0 text-secondary pointer-events-none"));
                    }
                    optChildren.Add(new UIText(opt.Text) { Class = "flex-1 truncate text-left text-xs text-foreground" });
                    if (!string.IsNullOrEmpty(opt.Hint))
                    {
                        optChildren.Add(new UIText(opt.Hint) { Class = "text-[11px] tabular-nums text-muted" });
                    }
                    if (isApplied)
                    {
                        optChildren.Add(ArcParts.Glyph(ArcIcons.Check, "size-3.5 shrink-0 text-accent pointer-events-none animate-arc-icon-pop"));
                    }

                    var capturedOpt = opt;
                    var optBtn = new UIButton
                    {
                        Role = Role.MenuItem,
                        Class = ArcParts.Cn(
                            "flex w-full items-center gap-2 rounded-control px-2.5 py-1.5 text-left transition-colors cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                            isApplied ? "bg-accent-subtle/70 font-medium" : "hover:bg-surface-muted"),
                        OnClick = _ =>
                        {
                            OnSelectFilter?.Invoke(new FilterChip(field.Id, field.Label, capturedOpt.Value));
                            CloseMenu();
                        },
                        Children = optChildren,
                    };
                    optBtn.Attributes["type"] = "button";
                    optBtn.Attributes["data-slot"] = "arc-filter-menu-option";
                    optBtn.Attributes["data-value"] = capturedOpt.Value;
                    if (isApplied) optBtn.Attributes["data-applied"] = "true";
                    listItems.Add(optBtn);
                }
            }

            if (listItems.Count == 0)
            {
                listItems.Add(new UIText("No matching filters") { Class = "px-3 py-2 text-xs text-muted" });
            }

            menuNodes.Add(new Div
            {
                Key = activeField is null ? "fields" : "opts-" + activeField.Id,
                Class = ArcParts.Cn("flex max-h-56 flex-col gap-0.5 overflow-y-auto p-1", stepAnim),
                Children = listItems,
            });

            var panel = new Div
            {
                Role = Role.Menu,
                Class = "absolute left-0 top-full z-40 mt-1.5 w-56 overflow-hidden rounded-panel border border-border bg-surface-raised shadow-floating origin-top-left animate-arc-menu-in",
                Children = menuNodes,
            };
            panel.Attributes["data-slot"] = "arc-filter-menu-panel";
            children.Add(panel);
        }
        else
        {
            _wasOpen = false;
            _lastFieldId = null;
        }

        return ArcParts.Style(
            new Div { Children = children },
            "arc-filter-menu",
            "relative inline-flex",
            Class,
            Rest);
    }

    private bool IsOptionApplied(string fieldId, string optionValue)
    {
        if (ActiveFilters is null) return false;
        for (int i = 0; i < ActiveFilters.Count; i++)
        {
            var chip = ActiveFilters[i];
            if (string.Equals(chip.Id, fieldId, StringComparison.Ordinal) &&
                string.Equals(chip.Value, optionValue, StringComparison.Ordinal))
            {
                return true;
            }
        }
        return false;
    }

    private void CloseMenu()
    {
        _open.Value = false;
        _selectedFieldId.Value = null;
        _query.Value = "";
    }
}

/// <summary>
/// Arc filter toolbar combining removable active filter chips, an Add filter <see cref="FilterMenu"/>,
/// optional search input, and a Clear all action.
/// </summary>
[SuppressMessage("Design", "CA1001:Types that own disposable fields should be disposable", Justification = "Animation timer is disposed in Component.OnUnmount.")]
public sealed partial class FilterToolbar : Component
{
    private static readonly TimeSpan s_frameStep = TimeSpan.FromMilliseconds(16);

    private sealed class ChipFlipState
    {
        public double OffsetX;
        public double VelocityX;
    }

    private readonly State<FilterChip[]?> _internalFilters = new((FilterChip[]?)null);
    private readonly State<string> _internalQuery = new("");
    private readonly Dictionary<string, Ref<Element>> _chipRefs = new(StringComparer.Ordinal);
    private readonly Dictionary<string, double> _pendingChipX = new(StringComparer.Ordinal);
    private readonly Dictionary<string, ChipFlipState> _activeChipFlips = new(StringComparer.Ordinal);
    private readonly HashSet<string> _knownChipIds = new(StringComparer.Ordinal);
    private readonly Ref<Element> _clearRef = new();
    private IDisposable? _flipTimer;
    private Action? _flipTickAction;
    private TimeSpan _lastFlipTick;
    private bool _hasLastFlipTick;
    private bool _hasMountedOnce;
    private bool _pendingFlip;
    private double _pendingClearX = double.NaN;
    private double _clearOffsetX;
    private double _clearVelocityX;
    private bool _clearAnimating;
    private int _buildCount;

    internal int BuildCount => _buildCount;
    internal bool IsAnimating => _flipTimer is not null;

    protected override void OnUnmount()
    {
        StopFlipLoop();
        _activeChipFlips.Clear();
        _pendingChipX.Clear();
        _chipRefs.Clear();
        _knownChipIds.Clear();
    }

    private Ref<Element> GetChipRef(string id)
    {
        if (!_chipRefs.TryGetValue(id, out var r))
        {
            r = new Ref<Element>();
            _chipRefs[id] = r;
        }
        return r;
    }

    private void CaptureChipPositionsBeforeChange()
    {
        if (ArcThemeManager.Peek().MotionLevel != ArcMotionLevel.Full) return;
        _pendingChipX.Clear();
        foreach (var (id, r) in _chipRefs)
        {
            if (r.Current is { IsAttached: true } el)
            {
                var rect = el.GetBoundingClientRect();
                if (rect.IsFinite && rect.Width > 0.5f)
                {
                    _pendingChipX[id] = rect.X;
                }
            }
        }
        if (_clearRef.Current is { IsAttached: true } clearEl)
        {
            var cr = clearEl.GetBoundingClientRect();
            _pendingClearX = cr.IsFinite && cr.Width > 0.5f ? cr.X : double.NaN;
        }
        else
        {
            _pendingClearX = double.NaN;
        }
        _pendingFlip = _pendingChipX.Count > 0 || !double.IsNaN(_pendingClearX);
    }

    private void ScheduleHorizontalFlip()
    {
        if (!_pendingFlip || Root is not { } root) return;
        _pendingFlip = false;
        if (ArcThemeManager.Peek().MotionLevel != ArcMotionLevel.Full)
        {
            _pendingChipX.Clear();
            _pendingClearX = double.NaN;
            return;
        }

        root.RequestAfterLayout(() =>
        {
            if (!IsMounted) return;
            bool anyStarted = false;
            foreach (var (id, prevX) in _pendingChipX)
            {
                if (_chipRefs.TryGetValue(id, out var r) && r.Current is { IsAttached: true } el)
                {
                    var rect = el.BoundingRect;
                    if (!rect.IsFinite || rect.Width <= 0.5f) continue;
                    double dx = prevX - rect.X;
                    if (Math.Abs(dx) > 0.75)
                    {
                        if (!_activeChipFlips.TryGetValue(id, out var st))
                        {
                            st = new ChipFlipState();
                            _activeChipFlips[id] = st;
                        }
                        st.OffsetX = dx;
                        el.SetStyleOverride("transform", FormattableString.Invariant($"translate3d({dx:0.##}px, 0, 0)"));
                        anyStarted = true;
                    }
                }
            }
            if (!double.IsNaN(_pendingClearX) && _clearRef.Current is { IsAttached: true } clearEl)
            {
                var cr = clearEl.BoundingRect;
                if (cr.IsFinite && cr.Width > 0.5f)
                {
                    double dx = _pendingClearX - cr.X;
                    if (Math.Abs(dx) > 0.75)
                    {
                        _clearOffsetX = dx;
                        _clearAnimating = true;
                        clearEl.SetStyleOverride("transform", FormattableString.Invariant($"translate3d({dx:0.##}px, 0, 0)"));
                        anyStarted = true;
                    }
                }
            }
            _pendingChipX.Clear();
            _pendingClearX = double.NaN;
            if (anyStarted) EnsureFlipLoop();
        });
    }

    private void EnsureFlipLoop()
    {
        if (_flipTimer is not null || !IsMounted || Root?.Clock is not { } clock) return;
        _lastFlipTick = clock.Now;
        _hasLastFlipTick = true;
        _flipTickAction ??= OnFlipTick;
        _flipTimer = clock.Schedule(s_frameStep, _flipTickAction);
    }

    private void StopFlipLoop()
    {
        _flipTimer?.Dispose();
        _flipTimer = null;
        _hasLastFlipTick = false;
    }

    private void OnFlipTick()
    {
        _flipTimer = null;
        if (!IsMounted || Root?.Clock is not { } clock) return;
        double dt = _hasLastFlipTick ? (clock.Now - _lastFlipTick).TotalSeconds : 0.016;
        _lastFlipTick = clock.Now;
        _hasLastFlipTick = true;
        if (dt <= 0.0005 || dt > 0.08) dt = 0.016;

        bool anyMoving = false;
        List<string>? done = null;
        foreach (var (id, st) in _activeChipFlips)
        {
            var (dx, vel) = SpringSolver.Evaluate(ArcMotionPresets.Smooth, st.OffsetX, st.VelocityX, dt);
            if (Math.Abs(dx) < 0.25 && Math.Abs(vel) < 1.0)
            {
                done ??= new List<string>(4);
                done.Add(id);
                if (_chipRefs.TryGetValue(id, out var r) && r.Current is { IsAttached: true } el)
                {
                    el.SetStyleOverride("transform", null);
                }
            }
            else
            {
                st.OffsetX = dx;
                st.VelocityX = vel;
                anyMoving = true;
                if (_chipRefs.TryGetValue(id, out var r) && r.Current is { IsAttached: true } el)
                {
                    el.SetStyleOverride("transform", FormattableString.Invariant($"translate3d({dx:0.##}px, 0, 0)"));
                }
            }
        }
        if (done is not null)
        {
            for (int i = 0; i < done.Count; i++) _activeChipFlips.Remove(done[i]);
        }

        if (_clearAnimating)
        {
            var (dx, vel) = SpringSolver.Evaluate(ArcMotionPresets.Smooth, _clearOffsetX, _clearVelocityX, dt);
            if (Math.Abs(dx) < 0.25 && Math.Abs(vel) < 1.0)
            {
                _clearOffsetX = 0;
                _clearVelocityX = 0;
                _clearAnimating = false;
                _clearRef.Current?.SetStyleOverride("transform", null);
            }
            else
            {
                _clearOffsetX = dx;
                _clearVelocityX = vel;
                anyMoving = true;
                _clearRef.Current?.SetStyleOverride("transform", FormattableString.Invariant($"translate3d({dx:0.##}px, 0, 0)"));
            }
        }

        if (anyMoving)
        {
            _flipTickAction ??= OnFlipTick;
            _flipTimer = clock.Schedule(s_frameStep, _flipTickAction);
        }
    }

    /// <summary>Filterable field definitions available in the Add filter menu.</summary>
    public IReadOnlyList<FilterField> Fields { get; set; } = Array.Empty<FilterField>();

    /// <summary>Controlled active filter chips.</summary>
    public IReadOnlyList<FilterChip>? ActiveFilters { get; set; }

    /// <summary>Initial active filter chips in uncontrolled mode.</summary>
    public IReadOnlyList<FilterChip>? DefaultActiveFilters { get; set; }

    /// <summary>Invoked whenever the active filter chip collection changes.</summary>
    public Action<IReadOnlyList<FilterChip>>? FiltersChanged { get; set; }

    /// <summary>Shows the inline search input when true (default true).</summary>
    public bool ShowSearch { get; set; } = true;

    /// <summary>Controlled search text.</summary>
    public string? SearchQuery { get; set; }

    /// <summary>Invoked when the search query changes.</summary>
    public Action<string>? SearchQueryChanged { get; set; }

    /// <summary>Placeholder for the search input.</summary>
    public string SearchPlaceholder { get; set; } = "Search...";

    /// <summary>Label for the Add filter trigger.</summary>
    public string AddFilterLabel { get; set; } = "Add filter";

    /// <summary>Label for the Clear all button.</summary>
    public string ClearAllLabel { get; set; } = "Clear all";

    /// <summary>Optional trailing action nodes rendered on the right end of the toolbar.</summary>
    public NodeList? Actions { get; set; }

    /// <summary>Disables toolbar interactions.</summary>
    public bool Disabled { get; set; }

    /// <summary>Additional Tailwind classes merged onto the root container.</summary>
    public string? Class { get; set; }

    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        _buildCount++;
        var active = ResolveFilters();
        string query = SearchQuery ?? _internalQuery.Value;
        bool animateNew = _hasMountedOnce && ArcThemeManager.MotionLevel != ArcMotionLevel.Off;

        var rowChildren = new NodeList();

        if (ShowSearch)
        {
            var searchChildren = new NodeList(3)
            {
                ArcParts.Glyph(ArcIcons.Search, "size-3.5 shrink-0 text-muted pointer-events-none"),
                new UIInput
                {
                    Disabled = Disabled,
                    Value = query,
                    Placeholder = SearchPlaceholder,
                    Class = "h-full min-w-[120px] flex-1 bg-transparent text-xs text-foreground placeholder:text-muted outline-none",
                    OnInput = e => SetSearch(e.Value ?? ""),
                },
            };

            if (!string.IsNullOrEmpty(query))
            {
                var clearSearch = new UIButton
                {
                    Class = "inline-flex size-5 items-center justify-center rounded-pill text-muted hover:bg-surface-muted hover:text-foreground cursor-pointer",
                    OnClick = _ => SetSearch(""),
                    Children = [ArcParts.Glyph(ArcIcons.X, "size-3 pointer-events-none")],
                };
                clearSearch.Attributes["type"] = "button";
                clearSearch.Attributes["aria-label"] = "Clear search";
                clearSearch.Attributes["data-slot"] = "arc-filter-toolbar-clear-search";
                searchChildren.Add(clearSearch);
            }

            var searchBox = new Div
            {
                Class = "flex h-8 w-52 items-center gap-1.5 rounded-pill border border-border bg-surface px-2.5 focus-within:border-accent focus-within:ring-2 focus-within:ring-focus-ring",
                Children = searchChildren,
            };
            searchBox.Attributes["data-slot"] = "arc-filter-toolbar-search";
            rowChildren.Add(searchBox);
        }

        if (Fields is { Count: > 0 })
        {
            rowChildren.Add(new FilterMenu
            {
                Fields = Fields,
                ActiveFilters = active,
                TriggerLabel = AddFilterLabel,
                Disabled = Disabled,
                OnSelectFilter = chip => UpsertFilter(active, chip),
            });
        }

        for (int i = 0; i < active.Count; i++)
        {
            var chip = active[i];
            string chipId = chip.Id;
            string? displayValue = ResolveDisplayValue(chip);
            bool isNewChip = animateNew && !_knownChipIds.Contains(chipId);
            var removeBtn = new UIButton
            {
                Disabled = Disabled,
                Class = "ml-0.5 inline-flex size-4 items-center justify-center rounded-pill text-secondary hover:bg-surface-raised hover:text-foreground transition-colors arc-press-96 cursor-pointer",
                OnClick = _ => RemoveFilter(active, chipId),
                Children = [ArcParts.Glyph(ArcIcons.X, "size-3 pointer-events-none")],
            };
            removeBtn.Attributes["type"] = "button";
            removeBtn.Attributes["aria-label"] = "Remove " + (chip with { Value = displayValue }).Text;
            removeBtn.Attributes["data-slot"] = "arc-filter-chip-remove";

            var chipEl = new Div
            {
                Key = chip.Id,
                Ref = GetChipRef(chip.Id),
                Class = ArcParts.Cn(
                    "inline-flex h-8 items-center gap-1 rounded-pill border border-accent/30 bg-accent-subtle/70 pl-3 pr-1.5 text-xs text-foreground",
                    isNewChip ? "animate-arc-pop-in" : null),
                Children =
                [
                    new Span(chip.Label) { Class = "font-medium text-secondary" },
                    new Span(string.IsNullOrEmpty(displayValue) ? "" : ": " + displayValue) { Class = "font-medium text-foreground" },
                    removeBtn,
                ],
            };
            chipEl.Attributes["data-slot"] = "arc-filter-chip";
            chipEl.Attributes["data-filter-id"] = chip.Id;
            rowChildren.Add(chipEl);
        }

        _knownChipIds.Clear();
        for (int i = 0; i < active.Count; i++) _knownChipIds.Add(active[i].Id);
        _hasMountedOnce = true;

        if (active.Count > 0 || !string.IsNullOrEmpty(query))
        {
            var clearBtn = new UIButton(ClearAllLabel)
            {
                Key = "__arc-filter-clear",
                Ref = _clearRef,
                Disabled = Disabled,
                Class = ArcParts.Cn(
                    "inline-flex h-8 items-center rounded-pill px-2.5 text-xs font-medium text-secondary hover:bg-surface-muted hover:text-foreground transition-colors arc-press-97 cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                    animateNew ? "animate-arc-pop-in" : null),
                OnClick = _ => ClearAll(),
            };
            clearBtn.Attributes["type"] = "button";
            clearBtn.Attributes["data-slot"] = "arc-filter-toolbar-clear";
            rowChildren.Add(clearBtn);
        }

        ScheduleHorizontalFlip();

        if (Actions is { Count: > 0 })
        {
            rowChildren.Add(new Div
            {
                Class = "ml-auto flex items-center gap-2",
                Children = Actions,
            });
        }

        var root = new Div
        {
            Role = Role.Toolbar,
            AriaLabel = "Filters",
            Children = rowChildren,
        };
        root.Attributes["data-filter-count"] = active.Count.ToString(CultureInfo.InvariantCulture);

        return ArcParts.Style(
            root,
            "arc-filter-toolbar",
            "flex w-full flex-wrap items-center gap-2 rounded-panel border border-border bg-surface p-2.5 shadow-resting",
            Class,
            Rest);
    }

    private IReadOnlyList<FilterChip> ResolveFilters()
    {
        if (ActiveFilters is not null) return ActiveFilters;
        return _internalFilters.Value ?? DefaultActiveFilters ?? Array.Empty<FilterChip>();
    }

    private void UpsertFilter(IReadOnlyList<FilterChip> current, FilterChip chip)
    {
        var list = new List<FilterChip>(current.Count + 1);
        bool replaced = false;
        for (int i = 0; i < current.Count; i++)
        {
            if (string.Equals(current[i].Id, chip.Id, StringComparison.Ordinal))
            {
                list.Add(chip);
                replaced = true;
            }
            else
            {
                list.Add(current[i]);
            }
        }
        if (!replaced) list.Add(chip);
        CommitFilters(list.ToArray());
    }

    private void RemoveFilter(IReadOnlyList<FilterChip> current, string id)
    {
        var list = new List<FilterChip>(current.Count);
        for (int i = 0; i < current.Count; i++)
        {
            if (!string.Equals(current[i].Id, id, StringComparison.Ordinal))
            {
                list.Add(current[i]);
            }
        }
        CommitFilters(list.ToArray());
    }

    private void ClearAll()
    {
        CommitFilters(Array.Empty<FilterChip>());
        SetSearch("");
    }

    private void CommitFilters(FilterChip[] next)
    {
        CaptureChipPositionsBeforeChange();
        if (ActiveFilters is null)
        {
            _internalFilters.Value = next;
        }
        FiltersChanged?.Invoke(next);
    }

    private void SetSearch(string value)
    {
        if (SearchQuery is null)
        {
            _internalQuery.Value = value;
        }
        SearchQueryChanged?.Invoke(value);
    }

    private string? ResolveDisplayValue(FilterChip chip)
    {
        foreach (var field in Fields)
        {
            if (field.Id != chip.Id) continue;
            foreach (var option in field.Options)
            {
                if (option.Value == chip.Value) return option.Text;
            }
        }
        return chip.Value;
    }
}
