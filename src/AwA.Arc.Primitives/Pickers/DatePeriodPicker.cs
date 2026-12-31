using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI.Controls.Primitives;
using AwAUI.UI;
using PopoverPrimitive = AwAUI.Controls.Primitives.Popover;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc;

/// <summary>Granularity selected by <see cref="DatePeriodPicker"/>.</summary>
public enum DatePeriodGranularity
{
    Month,
    Quarter,
    FiscalYear,
}

/// <summary>A resolved accounting/calendar period with inclusive start and end dates.</summary>
public readonly record struct DatePeriod(
    DatePeriodGranularity Granularity,
    int Year,
    int Index,
    DateOnly Start,
    DateOnly End,
    string Label)
{
    /// <summary>Returns true when <paramref name="date"/> falls inside this period (inclusive).</summary>
    public bool Contains(DateOnly date) => date >= Start && date <= End;

    /// <summary>Returns true when this period intersects <paramref name="closedPeriod"/>.</summary>
    public bool Overlaps(ClosedDatePeriod closedPeriod) => closedPeriod.Overlaps(Start, End);
}

/// <summary>Preset shortcut rendered in the <see cref="DatePeriodPicker"/> preset rail.</summary>
public sealed record DatePeriodPreset(
    string Label,
    DatePeriodGranularity Granularity,
    Func<DateOnly, int, DatePeriod> Resolve);

/// <summary>Period calculation helpers respecting configurable fiscal year start months (1..12).</summary>
public static class DatePeriodMath
{
    /// <summary>Normalizes a fiscal year start month to 1..12.</summary>
    public static int NormalizeStartMonth(int fiscalYearStartMonth)
        => Math.Clamp(fiscalYearStartMonth, 1, 12);

    /// <summary>Resolves a calendar month period (month 1..12).</summary>
    public static DatePeriod ResolveMonth(int year, int month)
    {
        int m = Math.Clamp(month, 1, 12);
        var start = new DateOnly(year, m, 1);
        var end = start.AddMonths(1).AddDays(-1);
        string label = start.ToString("yyyy-MM", CultureInfo.InvariantCulture);
        return new DatePeriod(DatePeriodGranularity.Month, year, m, start, end, label);
    }

    /// <summary>
    /// Resolves a fiscal quarter (1..4) for <paramref name="fiscalYear"/>.
    /// Fiscal year <c>Y</c> begins on <c>(Y, fiscalYearStartMonth, 1)</c> and spans 12 months.
    /// </summary>
    public static DatePeriod ResolveQuarter(int fiscalYear, int quarter, int fiscalYearStartMonth = 1)
    {
        int startMonth = NormalizeStartMonth(fiscalYearStartMonth);
        int q = Math.Clamp(quarter, 1, 4);
        var fyStart = new DateOnly(fiscalYear, startMonth, 1);
        var start = fyStart.AddMonths((q - 1) * 3);
        var end = start.AddMonths(3).AddDays(-1);
        string label = startMonth == 1
            ? string.Format(CultureInfo.InvariantCulture, "{0} Q{1}", fiscalYear, q)
            : string.Format(CultureInfo.InvariantCulture, "FY{0} Q{1}", fiscalYear, q);
        return new DatePeriod(DatePeriodGranularity.Quarter, fiscalYear, q, start, end, label);
    }

    /// <summary>
    /// Resolves a 12-month fiscal year starting on <c>(fiscalYear, fiscalYearStartMonth, 1)</c>.
    /// </summary>
    public static DatePeriod ResolveFiscalYear(int fiscalYear, int fiscalYearStartMonth = 1)
    {
        int startMonth = NormalizeStartMonth(fiscalYearStartMonth);
        var start = new DateOnly(fiscalYear, startMonth, 1);
        var end = start.AddMonths(12).AddDays(-1);
        string label = startMonth == 1
            ? fiscalYear.ToString(CultureInfo.InvariantCulture)
            : "FY" + fiscalYear.ToString(CultureInfo.InvariantCulture);
        return new DatePeriod(DatePeriodGranularity.FiscalYear, fiscalYear, 1, start, end, label);
    }

    /// <summary>Returns the fiscal year label containing <paramref name="date"/>.</summary>
    public static int GetFiscalYearForDate(DateOnly date, int fiscalYearStartMonth = 1)
    {
        int startMonth = NormalizeStartMonth(fiscalYearStartMonth);
        return date.Month >= startMonth ? date.Year : date.Year - 1;
    }

    /// <summary>Returns the fiscal quarter (1..4) containing <paramref name="date"/>.</summary>
    public static int GetFiscalQuarterForDate(DateOnly date, int fiscalYearStartMonth = 1)
    {
        int startMonth = NormalizeStartMonth(fiscalYearStartMonth);
        int monthOffset = (date.Month - startMonth + 12) % 12;
        return monthOffset / 3 + 1;
    }

    /// <summary>Resolves the period of <paramref name="granularity"/> containing <paramref name="date"/>.</summary>
    public static DatePeriod ResolvePeriodContaining(
        DateOnly date,
        DatePeriodGranularity granularity,
        int fiscalYearStartMonth = 1)
    {
        int fy = GetFiscalYearForDate(date, fiscalYearStartMonth);
        return granularity switch
        {
            DatePeriodGranularity.Month => ResolveMonth(date.Year, date.Month),
            DatePeriodGranularity.Quarter => ResolveQuarter(fy, GetFiscalQuarterForDate(date, fiscalYearStartMonth), fiscalYearStartMonth),
            _ => ResolveFiscalYear(fy, fiscalYearStartMonth),
        };
    }
}

/// <summary>Built-in default presets for <see cref="DatePeriodPicker"/>.</summary>
public static class DatePeriodPresets
{
    public static IReadOnlyList<DatePeriodPreset> Default { get; } = Array.AsReadOnly(new DatePeriodPreset[]
    {
        new("This month", DatePeriodGranularity.Month, (today, _) => DatePeriodMath.ResolveMonth(today.Year, today.Month)),
        new("Last month", DatePeriodGranularity.Month, (today, _) =>
        {
            var prev = today.AddMonths(-1);
            return DatePeriodMath.ResolveMonth(prev.Year, prev.Month);
        }),
        new("This quarter", DatePeriodGranularity.Quarter, (today, fyStart) => DatePeriodMath.ResolvePeriodContaining(today, DatePeriodGranularity.Quarter, fyStart)),
        new("Last quarter", DatePeriodGranularity.Quarter, (today, fyStart) =>
        {
            var prev = today.AddMonths(-3);
            return DatePeriodMath.ResolvePeriodContaining(prev, DatePeriodGranularity.Quarter, fyStart);
        }),
        new("This FY", DatePeriodGranularity.FiscalYear, (today, fyStart) => DatePeriodMath.ResolvePeriodContaining(today, DatePeriodGranularity.FiscalYear, fyStart)),
        new("Last FY", DatePeriodGranularity.FiscalYear, (today, fyStart) => DatePeriodMath.ResolveFiscalYear(DatePeriodMath.GetFiscalYearForDate(today, fyStart) - 1, fyStart)),
    });
}

/// <summary>
/// Month, Quarter, and Fiscal Year period selector with presets, disabled/closed period indicators,
/// blocking of closed periods, and configurable fiscal year start month.
/// </summary>
public sealed partial class DatePeriodPicker : Component
{
    private static readonly DatePeriodGranularity[] s_defaultGranularities =
        [DatePeriodGranularity.Month, DatePeriodGranularity.Quarter, DatePeriodGranularity.FiscalYear];

    private ControllableState<DatePeriod?> _selected => field ??= new();
    private ControllableState<DatePeriodGranularity> _granularity => field ??= new();
    private State<bool> _open => field ??= new(false);
    private readonly State<int> _viewYear;
    private State<int> _focusedIndex => field ??= new(0);
    private DatePeriod? _selectedPeriod;
    private bool _selectedPeriodAssigned;

    public DatePeriodPicker()
    {
        _viewYear = new State<int>(() =>
            SelectedPeriod?.Year ?? DefaultPeriod?.Year ?? DateOnly.FromDateTime(DateTime.Today).Year);
    }

    /// <summary>Controlled selected period. Explicitly assigning <c>null</c> keeps controlled mode and clears selection.</summary>
    public DatePeriod? SelectedPeriod
    {
        get => _selectedPeriod;
        set
        {
            _selectedPeriod = value;
            _selectedPeriodAssigned = true;
        }
    }

    /// <summary>Optional explicit override for controlled mode.</summary>
    public bool? IsControlled { get; set; }

    /// <summary>Initial period when uncontrolled.</summary>
    public DatePeriod? DefaultPeriod { get; set; }

    /// <summary>Callback invoked when the user selects a period.</summary>
    public Action<DatePeriod?>? SelectedPeriodChanged { get; set; }

    /// <summary>Controlled active granularity.</summary>
    public DatePeriodGranularity? Granularity { get; set; }

    /// <summary>Initial granularity when uncontrolled (default Month).</summary>
    public DatePeriodGranularity DefaultGranularity { get; set; } = DatePeriodGranularity.Month;

    /// <summary>Callback invoked when granularity changes.</summary>
    public Action<DatePeriodGranularity>? GranularityChanged { get; set; }

    /// <summary>Granularity tabs exposed in the popover switcher.</summary>
    public IReadOnlyList<DatePeriodGranularity>? AllowedGranularities { get; set; }

    /// <summary>First month of the fiscal year (1 = January, 4 = April, 7 = July, 10 = October).</summary>
    public int FiscalYearStartMonth { get; set; } = 1;

    /// <summary>Optional preset shortcuts; null uses <see cref="DatePeriodPresets.Default"/>.</summary>
    public IReadOnlyList<DatePeriodPreset>? Presets { get; set; }

    /// <summary>Shows the preset rail beside the period grid (default true).</summary>
    public bool ShowPresets { get; set; } = true;

    /// <summary>Explicit disabled period set.</summary>
    public IReadOnlySet<DatePeriod>? DisabledPeriods { get; set; }

    /// <summary>Predicate marking periods as disabled.</summary>
    public Func<DatePeriod, bool>? IsPeriodDisabled { get; set; }

    /// <summary>Closed accounting periods overlaid on Month/Quarter/FY cells.</summary>
    public IReadOnlyList<ClosedDatePeriod>? ClosedPeriods { get; set; }

    /// <summary>When true, closed periods remain clickable while still displaying a closed indicator.</summary>
    public bool AllowClosedPeriods { get; set; }

    /// <summary>Optional lower year bound.</summary>
    public int? MinYear { get; set; }

    /// <summary>Optional upper year bound.</summary>
    public int? MaxYear { get; set; }

    /// <summary>Shows the resolved inclusive date range below/beside the selected period label.</summary>
    public bool ShowDateRangePreview { get; set; } = true;

    /// <summary>Trigger placeholder when no period is selected.</summary>
    public string Placeholder { get; set; } = "Select period";

    /// <summary>Trigger height preset.</summary>
    public ControlSize Size { get; set; } = ControlSize.Medium;

    /// <summary>Disables interaction.</summary>
    public bool Disabled { get; set; }

    /// <summary>Additional Tailwind classes merged onto the trigger button.</summary>
    public string? Class { get; set; }

    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override bool PropsEqual(Component other) =>
        other is DatePeriodPicker o
        && _selectedPeriod == o._selectedPeriod
        && _selectedPeriodAssigned == o._selectedPeriodAssigned
        && IsControlled == o.IsControlled
        && DefaultPeriod == o.DefaultPeriod
        && Equals(SelectedPeriodChanged, o.SelectedPeriodChanged)
        && Granularity == o.Granularity
        && DefaultGranularity == o.DefaultGranularity
        && Equals(GranularityChanged, o.GranularityChanged)
        && Equals(AllowedGranularities, o.AllowedGranularities)
        && FiscalYearStartMonth == o.FiscalYearStartMonth
        && Equals(Presets, o.Presets)
        && ShowPresets == o.ShowPresets
        && Equals(DisabledPeriods, o.DisabledPeriods)
        && Equals(IsPeriodDisabled, o.IsPeriodDisabled)
        && Equals(ClosedPeriods, o.ClosedPeriods)
        && AllowClosedPeriods == o.AllowClosedPeriods
        && MinYear == o.MinYear
        && MaxYear == o.MaxYear
        && ShowDateRangePreview == o.ShowDateRangePreview
        && string.Equals(Placeholder, o.Placeholder, StringComparison.Ordinal)
        && Size == o.Size
        && Disabled == o.Disabled
        && string.Equals(Class, o.Class, StringComparison.Ordinal)
        && Equals(Rest, o.Rest);

    protected override void AdoptProps(Component other)
    {
        var o = (DatePeriodPicker)other;
        _selectedPeriod = o._selectedPeriod;
        _selectedPeriodAssigned = o._selectedPeriodAssigned;
        IsControlled = o.IsControlled;
        DefaultPeriod = o.DefaultPeriod;
        SelectedPeriodChanged = o.SelectedPeriodChanged;
        Granularity = o.Granularity;
        DefaultGranularity = o.DefaultGranularity;
        GranularityChanged = o.GranularityChanged;
        AllowedGranularities = o.AllowedGranularities;
        FiscalYearStartMonth = o.FiscalYearStartMonth;
        Presets = o.Presets;
        ShowPresets = o.ShowPresets;
        DisabledPeriods = o.DisabledPeriods;
        IsPeriodDisabled = o.IsPeriodDisabled;
        ClosedPeriods = o.ClosedPeriods;
        AllowClosedPeriods = o.AllowClosedPeriods;
        MinYear = o.MinYear;
        MaxYear = o.MaxYear;
        ShowDateRangePreview = o.ShowDateRangePreview;
        Placeholder = o.Placeholder;
        Size = o.Size;
        Disabled = o.Disabled;
        Class = o.Class;
        Rest = o.Rest;
    }

    protected override Node Build()
    {
        bool controlled = IsControlled ?? (_selectedPeriodAssigned || _selectedPeriod.HasValue || _selected.IsControlled);
        var applied = _selected.Sync(controlled, _selectedPeriod, DefaultPeriod, SelectedPeriodChanged);
        var granularity = _granularity.Sync(Granularity.HasValue, Granularity ?? DefaultGranularity, DefaultGranularity, GranularityChanged);
        var allowed = AllowedGranularities is { Count: > 0 } a ? a : s_defaultGranularities;
        if (!ContainsGranularity(allowed, granularity))
        {
            granularity = allowed[0];
        }

        bool isOpen = !Disabled && _open.Value;
        UseEffect(() =>
        {
            if (Disabled && _open.Peek())
            {
                _open.Value = false;
            }
            return null;
        }, Disabled);
        int fyStart = DatePeriodMath.NormalizeStartMonth(FiscalYearStartMonth);
        var today = DateOnly.FromDateTime(DateTime.Today);

        string triggerText = applied.HasValue ? applied.Value.Label : Placeholder;
        var triggerContent = new NodeList
        {
            ArcParts.Glyph(ArcIcons.CalendarDays, "size-4 shrink-0 text-secondary pointer-events-none"),
            new UIText(triggerText)
            {
                Class = ArcParts.Cn("truncate tabular-nums font-medium", applied.HasValue ? "text-foreground" : "text-muted"),
            },
        };
        if (applied.HasValue && ShowDateRangePreview)
        {
            string rangeHint = applied.Value.Start.ToString("MMM d", CultureInfo.InvariantCulture) + " – " +
                               applied.Value.End.ToString("MMM d, yyyy", CultureInfo.InvariantCulture);
            triggerContent.Add(new Span(rangeHint) { Class = "hidden truncate text-xs font-normal tabular-nums text-muted sm:inline" });
        }

        var triggerAttrs = new AttributeDictionary(Rest);
        triggerAttrs["type"] = "button";
        triggerAttrs["data-slot"] = "arc-date-period-picker-trigger";
        triggerAttrs["data-state"] = isOpen ? "open" : "closed";
        triggerAttrs["aria-haspopup"] = "dialog";
        triggerAttrs["aria-expanded"] = isOpen ? "true" : "false";
        if (Disabled) triggerAttrs["disabled"] = true;

        string triggerClass = ArcParts.Cn(
            "inline-flex w-full min-w-[200px] items-center justify-between gap-2.5 rounded-control border border-border bg-surface text-left text-foreground shadow-resting transition-colors " +
            "hover:border-border-strong outline-none focus-visible:ring-2 focus-visible:ring-focus-ring disabled:opacity-50 disabled:pointer-events-none cursor-pointer",
            ArcParts.SizeInputHeightClass(Size),
            Class);

        var contentAttrs = new AttributeDictionary { ["data-slot"] = "arc-date-period-picker-content" };
        Node? panel = isOpen ? BuildPanel(applied, granularity, allowed, fyStart, today) : null;

        return new PopoverPrimitive.Root
        {
            Open = isOpen,
            OnOpenChange = next =>
            {
                if (Disabled) return;
                if (next)
                {
                    _viewYear.Value = applied?.Year ?? (granularity == DatePeriodGranularity.Month ? today.Year : DatePeriodMath.GetFiscalYearForDate(today, fyStart));
                    _focusedIndex.Value = 0;
                    _open.Value = true;
                }
                else
                {
                    _open.Value = false;
                }
            },
            Children =
            [
                new PopoverPrimitive.Trigger
                {
                    Class = triggerClass,
                    Attributes = triggerAttrs,
                    Children =
                    [
                        new Div { Class = "flex min-w-0 items-center gap-2", Children = triggerContent },
                        ArcParts.Glyph(ArcIcons.ChevronDown, ArcParts.Cn("size-4 shrink-0 text-muted arc-chevron pointer-events-none", isOpen ? "rotate-180 text-foreground" : null)),
                    ],
                },
                new PopoverPrimitive.Portal
                {
                    Children =
                    [
                        new PopoverPrimitive.Content
                        {
                            Side = Side.Bottom,
                            Align = PopperAlign.Start,
                            SideOffset = 6,
                            Class = "z-50 animate-arc-popup-in rounded-[22px] border border-border bg-surface-raised shadow-floating outline-none overflow-hidden",
                            Attributes = contentAttrs,
                            Children = panel is not null ? [panel] : [],
                        },
                    ],
                },
            ],
        };
    }

    private Node BuildPanel(
        DatePeriod? applied,
        DatePeriodGranularity granularity,
        IReadOnlyList<DatePeriodGranularity> allowed,
        int fyStart,
        DateOnly today)
    {
        var presets = Presets ?? DatePeriodPresets.Default;
        int viewYear = _viewYear.Value;
        var rootRow = new Div
        {
            Class = "flex flex-row",
            OnKeyDown = e =>
            {
                if (string.Equals(e.Key, "Escape", StringComparison.Ordinal))
                {
                    e.PreventDefault();
                    _open.Value = false;
                }
            },
        };

        if (ShowPresets && presets.Count > 0)
        {
            var presetCol = new Div { Class = "flex w-[144px] shrink-0 flex-col gap-0.5 border-r border-border-subtle p-2.5" };
            presetCol.Attributes["data-slot"] = "arc-date-period-presets";
            for (int i = 0; i < presets.Count; i++)
            {
                var preset = presets[i];
                if (!ContainsGranularity(allowed, preset.Granularity)) continue;
                var resolved = preset.Resolve(today, fyStart);
                bool isBlocked = IsPeriodBlocked(resolved, out var closedLabel);
                bool active = applied.HasValue && applied.Value == resolved;

                var btn = new UIButton
                {
                    Key = "preset-" + preset.Label,
                    Disabled = isBlocked,
                    Class = ArcParts.Cn(
                        "flex w-full items-center justify-between gap-1 rounded-[10px] px-2.5 py-1.5 text-left text-[13px] transition-colors outline-none cursor-pointer disabled:pointer-events-none disabled:opacity-40",
                        active
                            ? "bg-accent-subtle font-medium text-accent"
                            : "text-secondary hover:bg-surface-muted hover:text-foreground"),
                    OnClick = _ =>
                    {
                        if (isBlocked) return;
                        _granularity.Set(resolved.Granularity);
                        _selected.Set(resolved);
                        _open.Value = false;
                    },
                    Children = closedLabel is not null
                        ? [new UIText(preset.Label) { Class = "truncate" }, ArcParts.Glyph(ArcIcons.Lock, "size-3 shrink-0 text-muted pointer-events-none")]
                        : [new UIText(preset.Label) { Class = "truncate" }],
                };
                btn.Attributes["type"] = "button";
                btn.Attributes["data-slot"] = "arc-date-period-preset";
                if (active) btn.Attributes["data-active"] = "true";
                if (closedLabel is not null) btn.Attributes["data-closed-period"] = "true";
                presetCol.Children.Add(btn);
            }
            rootRow.Children.Add(presetCol);
        }

        var mainCol = new Div { Class = "flex w-[296px] flex-col gap-3 p-3.5" };

        // Granularity switcher
        if (allowed.Count > 1)
        {
            var tabs = new Div { Role = Role.TabList, Class = "grid gap-1 rounded-control bg-surface-muted p-1" };
            tabs.Style = "grid-template-columns: repeat(" + allowed.Count.ToString(CultureInfo.InvariantCulture) + ", minmax(0, 1fr));";
            tabs.Attributes["data-slot"] = "arc-date-period-granularities";
            for (int i = 0; i < allowed.Count; i++)
            {
                var g = allowed[i];
                bool selected = g == granularity;
                var tab = new UIButton
                {
                    Role = Role.Tab,
                    Class = ArcParts.Cn(
                        "inline-flex h-7 items-center justify-center rounded-[10px] px-2 text-xs font-medium transition-colors outline-none focus-visible:ring-2 focus-visible:ring-focus-ring cursor-pointer",
                        selected ? "bg-surface text-foreground shadow-resting" : "text-secondary hover:text-foreground"),
                    OnClick = _ =>
                    {
                        _granularity.Set(g);
                        _focusedIndex.Value = 0;
                    },
                    Children = [new UIText(GranularityLabel(g))],
                };
                tab.Attributes["type"] = "button";
                tab.Attributes["aria-selected"] = selected ? "true" : "false";
                tab.Attributes["data-granularity"] = g.ToString().ToLowerInvariant();
                tab.Attributes["data-slot"] = "arc-date-period-granularity";
                tabs.Children.Add(tab);
            }
            mainCol.Children.Add(tabs);
        }

        // Year navigation header
        int navStep = granularity == DatePeriodGranularity.FiscalYear ? 9 : 1;
        string heading = granularity == DatePeriodGranularity.FiscalYear
            ? string.Format(CultureInfo.InvariantCulture, "{0} – {1}", viewYear - 4, viewYear + 4)
            : (granularity == DatePeriodGranularity.Quarter && fyStart != 1
                ? "FY" + viewYear.ToString(CultureInfo.InvariantCulture)
                : viewYear.ToString(CultureInfo.InvariantCulture));
        bool canPrev = !MinYear.HasValue || (granularity == DatePeriodGranularity.FiscalYear ? viewYear - 4 > MinYear.Value : viewYear > MinYear.Value);
        bool canNext = !MaxYear.HasValue || (granularity == DatePeriodGranularity.FiscalYear ? viewYear + 4 < MaxYear.Value : viewYear < MaxYear.Value);

        var nav = new Div
        {
            Class = "flex items-center justify-between gap-2",
            Children =
            [
                ArcParts.IconButton(ArcIcons.ChevronLeft, "Previous", _ => _viewYear.Value = viewYear - navStep, "size-7 rounded-pill", disabled: !canPrev),
                new UIText(heading) { Class = "text-sm font-semibold tabular-nums text-foreground select-none" },
                ArcParts.IconButton(ArcIcons.ChevronRight, "Next", _ => _viewYear.Value = viewYear + navStep, "size-7 rounded-pill", disabled: !canNext),
            ],
        };
        mainCol.Children.Add(nav);

        // Cells grid
        var periods = BuildCellsForView(granularity, viewYear, fyStart);
        int columns = granularity == DatePeriodGranularity.Quarter ? 2 : 3;
        var grid = new Div
        {
            Role = Role.ListBox,
            Class = "grid gap-1.5",
            Style = "grid-template-columns: repeat(" + columns.ToString(CultureInfo.InvariantCulture) + ", minmax(0, 1fr));",
            OnKeyDown = e => HandleGridKeyDown(e, periods, columns),
        };
        grid.Attributes["data-slot"] = "arc-date-period-grid";

        for (int i = 0; i < periods.Count; i++)
        {
            var p = periods[i];
            int idx = i;
            bool isSelected = applied.HasValue && applied.Value.Granularity == p.Granularity && applied.Value.Year == p.Year && applied.Value.Index == p.Index;
            bool disabledCell = IsPeriodBlocked(p, out var closedLabel);
            bool isClosed = closedLabel is not null;

            string cellLabel = granularity switch
            {
                DatePeriodGranularity.Month => new DateOnly(p.Year, p.Index, 1).ToString("MMM", CultureInfo.InvariantCulture),
                DatePeriodGranularity.Quarter => "Q" + p.Index.ToString(CultureInfo.InvariantCulture),
                _ => p.Label,
            };

            string subRange = granularity == DatePeriodGranularity.Quarter
                ? p.Start.ToString("MMM", CultureInfo.InvariantCulture) + "–" + p.End.ToString("MMM", CultureInfo.InvariantCulture)
                : (granularity == DatePeriodGranularity.FiscalYear && fyStart != 1
                    ? p.Start.ToString("MMM yy", CultureInfo.InvariantCulture) + "–" + p.End.ToString("MMM yy", CultureInfo.InvariantCulture)
                    : "");

            var cellChildren = new NodeList
            {
                new Div
                {
                    Class = "inline-flex items-center gap-1",
                    Children = isClosed
                        ? [new UIText(cellLabel), ArcParts.Glyph(ArcIcons.Lock, "size-3 shrink-0 pointer-events-none")]
                        : [new UIText(cellLabel)],
                },
            };
            if (subRange.Length > 0)
            {
                cellChildren.Add(new Span(subRange) { Class = isSelected ? "text-[10px] opacity-80" : "text-[10px] text-muted" });
            }

            var cellBtn = new UIButton
            {
                Key = "period-" + p.Granularity + "-" + p.Year + "-" + p.Index,
                Role = Role.Option,
                Disabled = disabledCell,
                Class = ArcParts.Cn(
                    "flex min-h-[40px] flex-col items-center justify-center rounded-[12px] border px-2 py-1.5 text-xs font-medium tabular-nums transition-colors outline-none " +
                    "focus-visible:ring-2 focus-visible:ring-focus-ring",
                    disabledCell ? "pointer-events-none opacity-40" : "cursor-pointer",
                    isSelected
                        ? "border-accent bg-accent text-accent-foreground"
                        : isClosed
                            ? "border-dashed border-border bg-surface-muted/80 text-muted line-through"
                            : "border-border-subtle bg-surface text-foreground hover:border-border-strong hover:bg-surface-muted"),
                OnClick = _ =>
                {
                    if (disabledCell) return;
                    _selected.Set(p);
                    _open.Value = false;
                },
                OnFocusIn = _ => _focusedIndex.Value = idx,
                Children = cellChildren,
            };
            cellBtn.Attributes["type"] = "button";
            cellBtn.Attributes["aria-selected"] = isSelected ? "true" : "false";
            cellBtn.Attributes["data-slot"] = "arc-date-period-cell";
            cellBtn.Attributes["data-period"] = p.Label;
            if (isClosed)
            {
                cellBtn.Attributes["data-closed-period"] = "true";
                cellBtn.Attributes["aria-label"] = p.Label + " (" + closedLabel + ")";
            }
            else
            {
                cellBtn.Attributes["aria-label"] = p.Label;
            }
            grid.Children.Add(cellBtn);
        }

        mainCol.Children.Add(grid);

        if (applied.HasValue && ShowDateRangePreview)
        {
            var footer = new Div
            {
                Class = "flex items-center justify-between gap-2 border-t border-border-subtle pt-2.5 text-[11px] tabular-nums text-secondary",
                Children =
                [
                    new UIText(applied.Value.Label) { Class = "font-medium text-foreground" },
                    new UIText(applied.Value.Start.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) + " – " +
                               applied.Value.End.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)),
                ],
            };
            footer.Attributes["data-slot"] = "arc-date-period-footer";
            mainCol.Children.Add(footer);
        }

        rootRow.Children.Add(mainCol);
        return rootRow;
    }

    private void HandleGridKeyDown(KeyEvent e, IReadOnlyList<DatePeriod> periods, int columns)
    {
        if (periods.Count == 0) return;
        int cur = Math.Clamp(_focusedIndex.Peek(), 0, periods.Count - 1);
        switch (e.Key)
        {
            case "ArrowRight":
                e.PreventDefault();
                _focusedIndex.Value = Math.Min(periods.Count - 1, cur + 1);
                break;
            case "ArrowLeft":
                e.PreventDefault();
                _focusedIndex.Value = Math.Max(0, cur - 1);
                break;
            case "ArrowDown":
                e.PreventDefault();
                _focusedIndex.Value = Math.Min(periods.Count - 1, cur + columns);
                break;
            case "ArrowUp":
                e.PreventDefault();
                _focusedIndex.Value = Math.Max(0, cur - columns);
                break;
            case "Enter":
            case " ":
                e.PreventDefault();
                var p = periods[cur];
                if (!IsPeriodBlocked(p, out _))
                {
                    _selected.Set(p);
                    _open.Value = false;
                }
                break;
        }
    }

    private bool IsPeriodBlocked(DatePeriod period, out string? closedLabel)
    {
        closedLabel = null;
        if (period.Year < MinYear || period.Year > MaxYear) return true;
        if (ClosedPeriods is { Count: > 0 } closed)
        {
            for (int i = 0; i < closed.Count; i++)
            {
                if (period.Overlaps(closed[i]))
                {
                    closedLabel = string.IsNullOrEmpty(closed[i].Label) ? "Closed period" : closed[i].Label;
                    if (!AllowClosedPeriods) return true;
                    break;
                }
            }
        }
        if (DisabledPeriods is not null && DisabledPeriods.Contains(period)) return true;
        if (IsPeriodDisabled is not null && IsPeriodDisabled(period)) return true;
        return false;
    }

    private static List<DatePeriod> BuildCellsForView(DatePeriodGranularity granularity, int viewYear, int fyStart)
    {
        var list = new List<DatePeriod>(12);
        switch (granularity)
        {
            case DatePeriodGranularity.Month:
                for (int m = 1; m <= 12; m++) list.Add(DatePeriodMath.ResolveMonth(viewYear, m));
                break;
            case DatePeriodGranularity.Quarter:
                for (int q = 1; q <= 4; q++) list.Add(DatePeriodMath.ResolveQuarter(viewYear, q, fyStart));
                break;
            default:
                for (int y = viewYear - 4; y <= viewYear + 4; y++) list.Add(DatePeriodMath.ResolveFiscalYear(y, fyStart));
                break;
        }
        return list;
    }

    private static bool ContainsGranularity(IReadOnlyList<DatePeriodGranularity> list, DatePeriodGranularity value)
    {
        for (int i = 0; i < list.Count; i++)
        {
            if (list[i] == value) return true;
        }
        return false;
    }

    private static string GranularityLabel(DatePeriodGranularity g) => g switch
    {
        DatePeriodGranularity.Month => "Month",
        DatePeriodGranularity.Quarter => "Quarter",
        _ => "Fiscal Year",
    };
}
