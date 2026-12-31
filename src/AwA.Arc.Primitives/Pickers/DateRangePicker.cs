using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI.Controls.Primitives;
using AwAUI.UI;
using PopoverPrimitive = AwAUI.Controls.Primitives.Popover;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc;

/// <summary>An inclusive range of whole calendar days.</summary>
public readonly record struct DateRange(DateOnly Start, DateOnly End)
{
    /// <summary>Creates an ordered range from two dates in either order.</summary>
    public static DateRange Ordered(DateOnly a, DateOnly b) => a <= b ? new DateRange(a, b) : new DateRange(b, a);

    /// <summary>Total number of days, inclusive of both endpoints.</summary>
    public int Days => End.DayNumber - Start.DayNumber + 1;

    /// <summary>Returns true when <paramref name="date"/> falls inside the range (inclusive).</summary>
    public bool Contains(DateOnly date) => date >= Start && date <= End;
}

/// <summary>A closed accounting/fiscal period that can be highlighted or blocked in date and period pickers.</summary>
public sealed record ClosedDatePeriod(DateOnly Start, DateOnly End, string? Label = null)
{
    /// <summary>Returns true when <paramref name="date"/> falls inside the closed period (inclusive).</summary>
    public bool Contains(DateOnly date) => date >= Start && date <= End;

    /// <summary>Returns true when [<paramref name="start"/>, <paramref name="end"/>] intersects this closed period.</summary>
    public bool Overlaps(DateOnly start, DateOnly end) => start <= End && end >= Start;
}

/// <summary>A preset shortcut rendered in the <see cref="DateRangePicker"/> preset rail.</summary>
public sealed record DateRangePreset(string Label, Func<DateOnly, DateRange> ResolveRange);

/// <summary>Built-in default presets for <see cref="DateRangePicker"/>.</summary>
public static class DateRangePresets
{
    private static DateOnly MonthStart(DateOnly d) => new(d.Year, d.Month, 1);

    /// <summary>Arc's eight default date-range presets.</summary>
    public static IReadOnlyList<DateRangePreset> Default { get; } = Array.AsReadOnly(new DateRangePreset[]
    {
        new("Today", today => new DateRange(today, today)),
        new("Yesterday", today => new DateRange(today.AddDays(-1), today.AddDays(-1))),
        new("Last 7 days", today => new DateRange(today.AddDays(-6), today)),
        new("Last 30 days", today => new DateRange(today.AddDays(-29), today)),
        new("This month", today => new DateRange(MonthStart(today), today)),
        new("Last month", today => new DateRange(MonthStart(today).AddMonths(-1), MonthStart(today).AddDays(-1))),
        new("This quarter", today => new DateRange(new DateOnly(today.Year, (today.Month - 1) / 3 * 3 + 1, 1), today)),
        new("Year to date", today => new DateRange(new DateOnly(today.Year, 1, 1), today)),
    });
}

/// <summary>How many calendar months <see cref="DateRangePicker"/> displays side by side.</summary>
public enum DateRangePickerMonths
{
    Auto,
    One,
    Two,
}

/// <summary>
/// Arc date range picker: formatted range trigger paired with a floating dual-month calendar + preset rail popover.
/// Selections inside the popover are drafted with live hover preview and committed only on Apply; Cancel or Escape discards.
/// </summary>
public sealed partial class DateRangePicker : Component
{
    private ControllableState<DateRange?> _selected => field ??= new();
    private State<bool> _open => field ??= new(false);
    private readonly State<DateOnly> _viewMonth;
    private State<DateOnly?> _draftStart => field ??= new((DateOnly?)null);
    private State<DateOnly?> _draftEnd => field ??= new((DateOnly?)null);
    private List<(DateOnly Day, Ref<Element> Ref)> _dayCells => field ??= new(84);
    private List<Ref<Element>> _dayRefPool => field ??= new(84);
    private DateOnly? _hoverDay;
    private int _buildCount;
    private DateRange? _selectedRange;
    private bool _selectedRangeAssigned;

    internal int BuildCount => _buildCount;

    public DateRangePicker()
    {
        _viewMonth = new State<DateOnly>(() => FirstOfMonth(SelectedRange?.Start ?? DefaultRange?.Start ?? DateOnly.FromDateTime(DateTime.Today)));
    }

    /// <summary>Controlled applied range. Explicitly assigning <c>null</c> keeps controlled mode and clears selection.</summary>
    public DateRange? SelectedRange
    {
        get => _selectedRange;
        set
        {
            _selectedRange = value;
            _selectedRangeAssigned = true;
        }
    }

    /// <summary>Optional explicit override for controlled mode.</summary>
    public bool? IsControlled { get; set; }

    /// <summary>Initial range when uncontrolled.</summary>
    public DateRange? DefaultRange { get; set; }

    /// <summary>Callback invoked when the user applies a range.</summary>
    public Action<DateRange?>? SelectedRangeChanged { get; set; }

    /// <summary>Preset shortcuts displayed beside the calendar; null uses <see cref="DateRangePresets.Default"/>.</summary>
    public IReadOnlyList<DateRangePreset>? Presets { get; set; }

    /// <summary>When false, hides the preset rail.</summary>
    public bool ShowPresets { get; set; } = true;

    /// <summary>One or two calendar months (Auto defaults to Two).</summary>
    public DateRangePickerMonths MonthCount { get; set; } = DateRangePickerMonths.Auto;

    /// <summary>Minimum selectable date.</summary>
    public DateOnly? MinDate { get; set; }

    /// <summary>Maximum selectable date.</summary>
    public DateOnly? MaxDate { get; set; }

    /// <summary>Optional maximum inclusive span in calendar days (e.g. 7 allows a 7-day range).</summary>
    public int? MaxRangeDays { get; set; }

    /// <summary>Optional explicit set of individually disabled dates.</summary>
    public IReadOnlySet<DateOnly>? DisabledDates { get; set; }

    /// <summary>Optional predicate returning true for dates that cannot be selected.</summary>
    public Func<DateOnly, bool>? IsDateDisabled { get; set; }

    /// <summary>Closed accounting/fiscal periods rendered with closed indicators (and blocked unless <see cref="AllowClosedPeriods"/> is true).</summary>
    public IReadOnlyList<ClosedDatePeriod>? ClosedPeriods { get; set; }

    /// <summary>When true, closed periods remain visually indicated but can still be selected.</summary>
    public bool AllowClosedPeriods { get; set; }

    /// <summary>Placeholder displayed when no range is selected.</summary>
    public string Placeholder { get; set; } = "Select dates";

    /// <summary>Date format used for trigger and footer display.</summary>
    public string Format { get; set; } = "MMM d, yyyy";

    /// <summary>Trigger height preset.</summary>
    public ControlSize Size { get; set; } = ControlSize.Medium;

    /// <summary>Disables interaction.</summary>
    public bool Disabled { get; set; }

    /// <summary>Additional Tailwind classes merged onto the trigger button.</summary>
    public string? Class { get; set; }

    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override bool PropsEqual(Component other) =>
        other is DateRangePicker o
        && _selectedRange == o._selectedRange
        && _selectedRangeAssigned == o._selectedRangeAssigned
        && IsControlled == o.IsControlled
        && DefaultRange == o.DefaultRange
        && Equals(SelectedRangeChanged, o.SelectedRangeChanged)
        && Equals(Presets, o.Presets)
        && ShowPresets == o.ShowPresets
        && MonthCount == o.MonthCount
        && MinDate == o.MinDate
        && MaxDate == o.MaxDate
        && MaxRangeDays == o.MaxRangeDays
        && Equals(DisabledDates, o.DisabledDates)
        && Equals(IsDateDisabled, o.IsDateDisabled)
        && Equals(ClosedPeriods, o.ClosedPeriods)
        && AllowClosedPeriods == o.AllowClosedPeriods
        && string.Equals(Placeholder, o.Placeholder, StringComparison.Ordinal)
        && string.Equals(Format, o.Format, StringComparison.Ordinal)
        && Size == o.Size
        && Disabled == o.Disabled
        && string.Equals(Class, o.Class, StringComparison.Ordinal)
        && Equals(Rest, o.Rest);

    protected override void AdoptProps(Component other)
    {
        var o = (DateRangePicker)other;
        _selectedRange = o._selectedRange;
        _selectedRangeAssigned = o._selectedRangeAssigned;
        IsControlled = o.IsControlled;
        DefaultRange = o.DefaultRange;
        SelectedRangeChanged = o.SelectedRangeChanged;
        Presets = o.Presets;
        ShowPresets = o.ShowPresets;
        MonthCount = o.MonthCount;
        MinDate = o.MinDate;
        MaxDate = o.MaxDate;
        MaxRangeDays = o.MaxRangeDays;
        DisabledDates = o.DisabledDates;
        IsDateDisabled = o.IsDateDisabled;
        ClosedPeriods = o.ClosedPeriods;
        AllowClosedPeriods = o.AllowClosedPeriods;
        Placeholder = o.Placeholder;
        Format = o.Format;
        Size = o.Size;
        Disabled = o.Disabled;
        Class = o.Class;
        Rest = o.Rest;
    }

    protected override Node Build()
    {
        _buildCount++;
        bool controlled = IsControlled ?? (_selectedRangeAssigned || _selectedRange.HasValue || _selected.IsControlled);
        var applied = _selected.Sync(controlled, _selectedRange, DefaultRange, SelectedRangeChanged);
        bool isOpen = !Disabled && _open.Value;
        UseEffect(() =>
        {
            if (Disabled && _open.Peek())
            {
                ClosePanel();
            }
            return null;
        }, Disabled);
        var today = DateOnly.FromDateTime(DateTime.Today);
        var presets = Presets ?? DateRangePresets.Default;
        int monthCount = MonthCount == DateRangePickerMonths.One ? 1 : 2;

        string triggerLabel = applied.HasValue
            ? FormatRange(applied.Value, Format)
            : Placeholder;

        var triggerAttrs = new AttributeDictionary(Rest);
        triggerAttrs["type"] = "button";
        triggerAttrs["data-slot"] = "arc-date-range-picker-trigger";
        triggerAttrs["data-state"] = isOpen ? "open" : "closed";
        if (Disabled) triggerAttrs["disabled"] = true;

        string triggerClass = ArcParts.Cn(
            "inline-flex w-full min-w-0 items-center justify-between gap-2.5 rounded-control border border-border bg-surface text-left text-foreground shadow-resting transition-colors " +
            "hover:border-border-strong outline-none focus-visible:ring-2 focus-visible:ring-focus-ring disabled:opacity-50 disabled:pointer-events-none cursor-pointer",
            ArcParts.SizeInputHeightClass(Size),
            Class);

        var contentAttrs = new AttributeDictionary
        {
            ["data-slot"] = "arc-date-range-picker-content",
        };

        Node? panelBody = isOpen ? BuildPanel(today, presets, monthCount) : null;

        return new PopoverPrimitive.Root
        {
            Open = isOpen,
            OnOpenChange = next =>
            {
                if (Disabled) return;
                if (next)
                {
                    OpenPanel(applied, today);
                }
                else
                {
                    ClosePanel();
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
                        new Div
                        {
                            Class = "flex min-w-0 items-center gap-2",
                            Children =
                            [
                                ArcParts.Glyph(ArcIcons.CalendarRange, "size-4 shrink-0 text-secondary pointer-events-none"),
                                new UIText(triggerLabel)
                                {
                                    Class = ArcParts.Cn(
                                        "truncate tabular-nums",
                                        applied.HasValue ? "text-foreground" : "text-muted"),
                                },
                            ],
                        },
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
                            Class = "z-50 animate-arc-popup-in rounded-[24px] border border-border bg-surface-raised shadow-floating outline-none overflow-hidden",
                            Attributes = contentAttrs,
                            Children = panelBody is not null ? [panelBody] : [],
                        },
                    ],
                },
            ],
        };
    }

    private Node BuildPanel(DateOnly today, IReadOnlyList<DateRangePreset> presets, int monthCount)
    {
        var draftStart = _draftStart.Value;
        var draftEnd = _draftEnd.Value;
        var hover = _hoverDay;
        var viewMonth = _viewMonth.Value;

        DateRange? previewRange = null;
        if (draftStart.HasValue && draftEnd.HasValue)
        {
            previewRange = DateRange.Ordered(draftStart.Value, draftEnd.Value);
        }
        else if (draftStart.HasValue && hover.HasValue)
        {
            previewRange = DateRange.Ordered(draftStart.Value, hover.Value);
        }

        // Reset pooled day refs & clear any prior imperative hover preview overrides before building months
        for (int i = 0; i < _dayCells.Count; i++)
        {
            var el = _dayCells[i].Ref.Current;
            if (el is not null)
            {
                el.SetAttributeOverride("data-preview-selected", null);
                el.SetAttributeOverride("data-preview-in-range", null);
            }
        }
        _dayCells.Clear();
        int dayPoolCursor = 0;

        var bodyRow = new Div { Class = "flex flex-row" };

        if (ShowPresets && presets.Count > 0)
        {
            var presetCol = new Div
            {
                Class = "flex w-[152px] shrink-0 flex-col gap-0.5 border-r border-border-subtle p-2.5",
            };
            presetCol.Attributes["data-slot"] = "arc-date-range-presets";

            for (int i = 0; i < presets.Count; i++)
            {
                var preset = presets[i];
                var presetRange = preset.ResolveRange(today);
                bool active = draftStart.HasValue && draftEnd.HasValue &&
                              DateRange.Ordered(draftStart.Value, draftEnd.Value) == presetRange;

                var presetBtn = new UIButton
                {
                    Key = preset.Label,
                    Class = ArcParts.Cn(
                        "flex w-full items-center rounded-[10px] px-2.5 py-1.5 text-left text-[13px] transition-colors outline-none select-none cursor-pointer",
                        active
                            ? "bg-accent-subtle font-medium text-accent"
                            : "text-secondary hover:bg-surface-muted hover:text-foreground"),
                    OnClick = _ =>
                    {
                        var clamped = ClampRange(presetRange);
                        _hoverDay = null;
                        _draftStart.Value = clamped.Start;
                        _draftEnd.Value = clamped.End;
                        _viewMonth.Value = FirstOfMonth(clamped.Start);
                    },
                    Children = [new UIText(preset.Label)],
                };
                presetBtn.Attributes["type"] = "button";
                presetBtn.Attributes["data-slot"] = "arc-date-range-preset";
                if (active) presetBtn.Attributes["data-active"] = "true";
                presetCol.Children.Add(presetBtn);
            }
            bodyRow.Children.Add(presetCol);
        }

        var monthsRow = new Div
        {
            Class = "flex flex-row gap-5 p-4",
            OnPointerLeave = _ => UpdateHoverPreview(null),
        };
        for (int m = 0; m < monthCount; m++)
        {
            var monthDate = AddMonths(viewMonth, m);
            monthsRow.Children.Add(BuildMonthPane(
                monthDate,
                today,
                draftStart,
                draftEnd,
                previewRange,
                showPrev: m == 0,
                showNext: m == monthCount - 1,
                ref dayPoolCursor));
        }

        string statusText;
        string? validationWarning = null;
        if (draftStart.HasValue && draftEnd.HasValue)
        {
            var r = DateRange.Ordered(draftStart.Value, draftEnd.Value);
            string daysLabel = r.Days == 1 ? "1 day" : r.Days.ToString(CultureInfo.InvariantCulture) + " days";
            statusText = FormatRange(r, Format) + " · " + daysLabel;
            if (r.Start < MinDate || r.End > MaxDate)
            {
                validationWarning = "Range is outside the allowed dates";
            }
            else if (MaxRangeDays is int maxDays and > 0 && r.Days > maxDays)
            {
                validationWarning = "Maximum range is " + maxDays.ToString(CultureInfo.InvariantCulture) + " days";
            }
            else if (!AllowClosedPeriods && FindOverlappingClosedPeriod(r.Start, r.End) is { } closed)
            {
                validationWarning = string.IsNullOrEmpty(closed.Label) ? "Includes closed period" : "Includes closed period: " + closed.Label;
            }
        }
        else if (draftStart.HasValue)
        {
            statusText = MaxRangeDays is int maxHint and > 0
                ? draftStart.Value.ToString(Format, CultureInfo.InvariantCulture) + " — Pick end (max " + maxHint.ToString(CultureInfo.InvariantCulture) + "d)"
                : draftStart.Value.ToString(Format, CultureInfo.InvariantCulture) + " — Pick an end date";
        }
        else
        {
            statusText = "No dates selected";
        }

        bool canApply = draftStart.HasValue && draftEnd.HasValue && validationWarning is null;

        var cancelBtn = new UIButton
        {
            Class = "inline-flex h-8 items-center justify-center rounded-control border border-border bg-surface px-3 text-xs font-medium text-foreground transition-colors hover:bg-surface-muted cursor-pointer",
            OnClick = _ => ClosePanel(),
            Children = [new UIText("Cancel")],
        };
        cancelBtn.Attributes["type"] = "button";
        cancelBtn.Attributes["data-slot"] = "arc-date-range-cancel";

        var applyBtn = new UIButton
        {
            Disabled = !canApply,
            Class = "inline-flex h-8 items-center justify-center rounded-control bg-accent px-3.5 text-xs font-medium text-accent-foreground transition-colors hover:bg-accent-strong disabled:pointer-events-none disabled:opacity-45 cursor-pointer",
            OnClick = _ =>
            {
                if (canApply && draftStart.HasValue && draftEnd.HasValue)
                {
                    _selected.Set(DateRange.Ordered(draftStart.Value, draftEnd.Value));
                    ClosePanel();
                }
            },
            Children = [new UIText("Apply")],
        };
        applyBtn.Attributes["type"] = "button";
        applyBtn.Attributes["data-slot"] = "arc-date-range-apply";

        var statusNode = new UIText(validationWarning ?? statusText)
        {
            Class = ArcParts.Cn(
                "truncate text-xs tabular-nums",
                validationWarning is not null ? "font-medium text-danger" : "text-secondary"),
        };
        if (validationWarning is not null)
        {
            statusNode.Attributes["role"] = "alert";
            statusNode.Attributes["data-slot"] = "arc-date-range-validation";
        }

        var footer = new Div
        {
            Class = "flex items-center justify-between gap-4 border-t border-border-subtle px-4 py-2.5",
            Children =
            [
                statusNode,
                new Div { Class = "flex shrink-0 items-center gap-2", Children = [cancelBtn, applyBtn] },
            ],
        };
        footer.Attributes["data-slot"] = "arc-date-range-footer";

        var rightPane = new Div
        {
            Class = "flex flex-col",
            Children = [monthsRow, footer],
        };
        bodyRow.Children.Add(rightPane);
        return bodyRow;
    }

    private Node BuildMonthPane(
        DateOnly month,
        DateOnly today,
        DateOnly? draftStart,
        DateOnly? draftEnd,
        DateRange? previewRange,
        bool showPrev,
        bool showNext,
        ref int dayPoolCursor)
    {
        var culture = CultureInfo.CurrentCulture;
        var firstDay = CalendarMath.ResolveFirstDayOfWeek(culture, null);
        var monthStart = new DateTime(month.Year, month.Month, 1);
        var layout = CalendarMath.LayoutMonth(monthStart, firstDay);

        var header = new Div
        {
            Class = "mb-2.5 flex items-center justify-between gap-2",
            Children =
            [
                showPrev
                    ? ArcParts.IconButton(ArcIcons.ChevronLeft, "Previous month", _ => _viewMonth.Value = AddMonths(_viewMonth.Peek(), -1), "size-7 rounded-pill")
                    : new Div { Class = "size-7 shrink-0" },
                new UIText(monthStart.ToString("MMMM yyyy", culture)) { Class = "text-sm font-semibold text-foreground select-none" },
                showNext
                    ? ArcParts.IconButton(ArcIcons.ChevronRight, "Next month", _ => _viewMonth.Value = AddMonths(_viewMonth.Peek(), 1), "size-7 rounded-pill")
                    : new Div { Class = "size-7 shrink-0" },
            ],
        };

        var weekdayHeaders = new NodeList(7);
        var shortNames = culture.DateTimeFormat.ShortestDayNames;
        for (int i = 0; i < 7; i++)
        {
            int dow = ((int)firstDay + i) % 7;
            weekdayHeaders.Add(new Div
            {
                Class = "flex h-7 items-center justify-center text-[11px] font-medium text-muted select-none",
                Children = [new UIText(shortNames[dow])],
            });
        }

        var dayCells = new NodeList(layout.Days.Count);
        for (int i = 0; i < layout.Days.Count; i++)
        {
            var dt = layout.Days[i];
            var day = DateOnly.FromDateTime(dt);
            bool inMonth = layout.IsInMonth(dt);
            var closedPeriod = FindClosedPeriod(day);
            bool isClosed = closedPeriod is not null;
            bool isExplicitlyDisabled = IsIndividuallyDisabled(day);
            bool exceedsMaxRange = draftStart.HasValue && !draftEnd.HasValue &&
                MaxRangeDays is int maxDays and > 0 &&
                Math.Abs(day.DayNumber - draftStart.Value.DayNumber) + 1 > maxDays;
            bool isDisabled = isExplicitlyDisabled || (!AllowClosedPeriods && isClosed) || exceedsMaxRange;
            bool isToday = day == today;

            bool isStart = previewRange.HasValue ? day == previewRange.Value.Start : (draftStart.HasValue && day == draftStart.Value);
            bool isEnd = previewRange.HasValue ? day == previewRange.Value.End : (draftEnd.HasValue && day == draftEnd.Value);
            bool isEndpoint = isStart || isEnd;
            bool isInRange = previewRange.HasValue && previewRange.Value.Contains(day) && !isEndpoint;

            string cellClass = ArcParts.Cn(
                "flex h-8 w-8 items-center justify-center text-[13px] font-medium tabular-nums transition-colors outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                isDisabled ? "pointer-events-none opacity-30" : "cursor-pointer",
                isClosed ? "line-through" : null,
                isEndpoint
                    ? "rounded-pill bg-accent text-accent-foreground font-semibold hover:bg-accent-strong"
                    : isInRange
                        ? "rounded-md bg-accent-subtle text-accent hover:bg-accent-subtle"
                        : isToday
                            ? "rounded-pill ring-1 ring-accent text-accent font-semibold hover:bg-accent-subtle"
                            : inMonth
                                ? "rounded-pill text-foreground hover:bg-surface-muted"
                                : "rounded-pill text-muted opacity-45 hover:bg-surface-muted");

            var capturedDay = day;
            if (dayPoolCursor >= _dayRefPool.Count)
            {
                _dayRefPool.Add(new Ref<Element>());
            }
            var dayRef = _dayRefPool[dayPoolCursor++];
            _dayCells.Add((day, dayRef));

            string ariaLabel = dt.ToString("D", culture);
            if (closedPeriod is not null)
            {
                ariaLabel += string.IsNullOrEmpty(closedPeriod.Label)
                    ? " (Closed period)"
                    : " (Closed: " + closedPeriod.Label + ")";
            }

            var btn = new UIButton
            {
                Ref = dayRef,
                Disabled = isDisabled,
                Class = cellClass,
                AriaLabel = ariaLabel,
                OnPointerEnter = _ =>
                {
                    if (!isDisabled)
                    {
                        UpdateHoverPreview(capturedDay);
                    }
                },
                OnClick = _ =>
                {
                    if (!isDisabled) HandleDayClick(capturedDay);
                },
                Children = [new UIText(day.Day.ToString(CultureInfo.InvariantCulture))],
            };
            btn.Attributes["type"] = "button";
            btn.Attributes["data-slot"] = "arc-date-range-day";
            btn.Attributes["data-date"] = day.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            if (isEndpoint) btn.Attributes["data-selected"] = "true";
            if (isInRange) btn.Attributes["data-in-range"] = "true";
            if (isClosed)
            {
                btn.Attributes["data-closed-period"] = "true";
                if (!string.IsNullOrEmpty(closedPeriod!.Label))
                {
                    btn.Attributes["data-closed-label"] = closedPeriod.Label;
                    btn.Attributes["title"] = closedPeriod.Label;
                }
            }
            if (isExplicitlyDisabled) btn.Attributes["data-disabled-date"] = "true";
            if (exceedsMaxRange) btn.Attributes["data-exceeds-max-range"] = "true";
            dayCells.Add(btn);
        }

        return new Div
        {
            Class = "w-[244px] select-none",
            Children =
            [
                header,
                new Div { Class = "mb-1 grid grid-cols-7 gap-0.5", Children = weekdayHeaders },
                new Div { Class = "grid grid-cols-7 gap-0.5", Children = dayCells },
            ],
        };
    }

    private void UpdateHoverPreview(DateOnly? hoverDay)
    {
        var draftStart = _draftStart.Peek();
        var draftEnd = _draftEnd.Peek();
        if (!draftStart.HasValue || draftEnd.HasValue)
        {
            hoverDay = null;
        }
        if (_hoverDay == hoverDay) return;
        _hoverDay = hoverDay;

        DateRange? preview = draftStart.HasValue && hoverDay.HasValue
            ? DateRange.Ordered(draftStart.Value, hoverDay.Value)
            : null;

        for (int i = 0; i < _dayCells.Count; i++)
        {
            var (day, cellRef) = _dayCells[i];
            if (cellRef.Current is not { IsAttached: true } el) continue;
            bool isEndpoint = preview.HasValue && (day == preview.Value.Start || day == preview.Value.End);
            bool isInRange = preview.HasValue && preview.Value.Contains(day) && !isEndpoint;
            el.SetAttributeOverride("data-preview-selected", isEndpoint ? "true" : null);
            el.SetAttributeOverride("data-preview-in-range", isInRange ? "true" : null);
        }
    }

    private void HandleDayClick(DateOnly day)
    {
        var start = _draftStart.Peek();
        var end = _draftEnd.Peek();

        if (!start.HasValue || end.HasValue)
        {
            _hoverDay = null;
            _draftStart.Value = day;
            _draftEnd.Value = null;
        }
        else
        {
            var ordered = DateRange.Ordered(start.Value, day);
            if (MaxRangeDays is int maxDays and > 0 && ordered.Days > maxDays)
            {
                return;
            }
            _hoverDay = null;
            _draftStart.Value = ordered.Start;
            _draftEnd.Value = ordered.End;
        }
    }

    private bool IsIndividuallyDisabled(DateOnly day)
    {
        if (MinDate.HasValue && day < MinDate.Value) return true;
        if (MaxDate.HasValue && day > MaxDate.Value) return true;
        if (DisabledDates is not null && DisabledDates.Contains(day)) return true;
        if (IsDateDisabled is not null && IsDateDisabled(day)) return true;
        return false;
    }

    private ClosedDatePeriod? FindClosedPeriod(DateOnly day)
    {
        var periods = ClosedPeriods;
        if (periods is null || periods.Count == 0) return null;
        for (int i = 0; i < periods.Count; i++)
        {
            if (periods[i].Contains(day)) return periods[i];
        }
        return null;
    }

    private ClosedDatePeriod? FindOverlappingClosedPeriod(DateOnly start, DateOnly end)
    {
        var periods = ClosedPeriods;
        if (periods is null || periods.Count == 0) return null;
        for (int i = 0; i < periods.Count; i++)
        {
            if (periods[i].Overlaps(start, end)) return periods[i];
        }
        return null;
    }

    private void OpenPanel(DateRange? applied, DateOnly today)
    {
        _hoverDay = null;
        _draftStart.Value = applied?.Start;
        _draftEnd.Value = applied?.End;
        _viewMonth.Value = FirstOfMonth(applied?.Start ?? today);
        _open.Value = true;
    }

    private void ClosePanel()
    {
        _hoverDay = null;
        _open.Value = false;
    }

    private DateRange ClampRange(DateRange range)
    {
        DateOnly Clamp(DateOnly date) => date < MinDate ? MinDate.Value : date > MaxDate ? MaxDate.Value : date;
        var s = Clamp(range.Start);
        var e = Clamp(range.End);
        if (MaxRangeDays is int maxDays and > 0 && e.DayNumber - s.DayNumber + 1 > maxDays)
        {
            e = s.AddDays(maxDays - 1);
        }
        if (s > e) e = s;
        return new DateRange(s, e);
    }

    private static string FormatRange(DateRange range, string format)
    {
        var culture = CultureInfo.InvariantCulture;
        string fmt = string.IsNullOrEmpty(format) ? "MMM d, yyyy" : format;
        if (range.Start == range.End)
        {
            return range.Start.ToString(fmt, culture);
        }
        return range.Start.ToString(fmt, culture) + " – " + range.End.ToString(fmt, culture);
    }

    private static DateOnly FirstOfMonth(DateOnly date) => new(date.Year, date.Month, 1);

    private static DateOnly AddMonths(DateOnly month, int delta)
    {
        var next = CalendarMath.AddMonthsClamped(new DateTime(month.Year, month.Month, 1), delta);
        return new DateOnly(next.Year, next.Month, 1);
    }
}
