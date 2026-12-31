using System;
using System.Globalization;
using AwAUI.Controls.Primitives;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc;

/// <summary>Semantic classification of a holiday or schedule adjustment rendered on a <see cref="Calendar"/> day cell.</summary>
public enum CalendarHolidayKind
{
    /// <summary>A statutory or public holiday (for example, New Year's Day or National Day).</summary>
    Holiday,

    /// <summary>A non-working rest or compensatory day off.</summary>
    RestDay,

    /// <summary>A scheduled working day that overrides a normal weekend or holiday (for example, a make-up workday).</summary>
    Workday,
}

/// <summary>Holiday or schedule metadata displayed for a specific <see cref="Calendar"/> day cell.</summary>
/// <param name="Label">Full holiday or schedule name exposed on hover/focus and to assistive technology.</param>
/// <param name="ShortLabel">Optional compact cell badge (for example, <c>"休"</c> or <c>"班"</c>). When null or empty, a clean fallback indicator is rendered.</param>
/// <param name="Kind">Semantic classification controlling marker styling and accessibility description (defaults to <see cref="CalendarHolidayKind.Holiday"/>).</param>
public sealed record CalendarHolidayInfo(
    string Label,
    string? ShortLabel = null,
    CalendarHolidayKind Kind = CalendarHolidayKind.Holiday);

/// <summary>Interactive Arc month calendar grid built on <see cref="DateOnly"/> and <see cref="CalendarMath"/>.</summary>
public sealed partial class Calendar : Component
{
    private ControllableState<DateOnly?> _selected => field ??= new();
    private readonly State<DateOnly> _viewMonth;
    private bool _displayMonthSynced;
    private DateOnly? _selectedDate;
    private bool _selectedDateExplicit;

    public Calendar()
    {
        _viewMonth = new State<DateOnly>(() => FirstOfMonth(DisplayMonth ?? SelectedDate ?? DefaultDate ?? DateOnly.FromDateTime(DateTime.Today)));
    }

    /// <summary>Controlled selected date. Leave unset for uncontrolled mode; assign <c>null</c> explicitly to stay controlled with no selection.</summary>
    public DateOnly? SelectedDate
    {
        get => _selectedDate;
        set
        {
            _selectedDateExplicit = true;
            _selectedDate = value;
        }
    }

    /// <summary>Initial selected date when uncontrolled.</summary>
    public DateOnly? DefaultDate { get; set; }

    /// <summary>Callback invoked whenever the user selects a date.</summary>
    public Action<DateOnly>? SelectedDateChanged { get; set; }

    /// <summary>Optional month to display (only year and month are used).</summary>
    public DateOnly? DisplayMonth { get; set; }

    /// <summary>Optional callback supplying holiday or schedule metadata for each visible calendar day. Leave <c>null</c> for standard rendering without holiday markers.</summary>
    public Func<DateOnly, CalendarHolidayInfo?>? HolidayProvider { get; set; }

    /// <summary>Additional Tailwind classes merged onto the root container.</summary>
    public string? Class { get; set; }

    protected override bool PropsEqual(Component other)
    {
        if (other is not Calendar o) return false;
        return _selectedDateExplicit == o._selectedDateExplicit
            && _selectedDate == o._selectedDate
            && DefaultDate == o.DefaultDate
            && Equals(SelectedDateChanged, o.SelectedDateChanged)
            && DisplayMonth == o.DisplayMonth
            && Equals(HolidayProvider, o.HolidayProvider)
            && string.Equals(Class, o.Class, StringComparison.Ordinal);
    }

    protected override void AdoptProps(Component other)
    {
        var o = (Calendar)other;
        _selectedDateExplicit = o._selectedDateExplicit;
        _selectedDate = o._selectedDate;
        DefaultDate = o.DefaultDate;
        SelectedDateChanged = o.SelectedDateChanged;
        DisplayMonth = o.DisplayMonth;
        HolidayProvider = o.HolidayProvider;
        Class = o.Class;
    }

    protected override Node Build()
    {
        bool isControlled = _selectedDateExplicit || _selectedDate.HasValue;
        var selected = _selected.Sync(
            isControlled,
            _selectedDate,
            DefaultDate,
            next =>
            {
                if (next.HasValue)
                {
                    SelectedDateChanged?.Invoke(next.Value);
                }
            });

        UseEffect(() =>
        {
            if (!_displayMonthSynced)
            {
                _displayMonthSynced = true;
                return null;
            }
            if (DisplayMonth.HasValue)
            {
                _viewMonth.Value = FirstOfMonth(DisplayMonth.Value);
            }
            return null;
        }, DisplayMonth);

        var month = _viewMonth.Value;
        var culture = CultureInfo.CurrentCulture;
        var firstDay = CalendarMath.ResolveFirstDayOfWeek(culture, null);
        var monthStart = new DateTime(month.Year, month.Month, 1);
        var layout = CalendarMath.LayoutMonth(monthStart, firstDay);
        var today = DateOnly.FromDateTime(DateTime.Today);
        var holidayProvider = HolidayProvider;
        bool hasHolidayProvider = holidayProvider is not null;

        var header = new Div
        {
            Class = "mb-3 flex items-center justify-between gap-2",
            Children =
            [
                ArcParts.IconButton(
                    ArcIcons.ChevronLeft,
                    "Previous month",
                    _ => StepMonth(-1),
                    "size-8 rounded-pill"),
                new UIText(monthStart.ToString("MMMM yyyy", culture))
                {
                    Class = "text-sm font-semibold text-foreground select-none",
                },
                ArcParts.IconButton(
                    ArcIcons.ChevronRight,
                    "Next month",
                    _ => StepMonth(1),
                    "size-8 rounded-pill"),
            ],
        };

        var weekdayHeaders = new NodeList(7);
        var shortNames = culture.DateTimeFormat.ShortestDayNames;
        for (int i = 0; i < 7; i++)
        {
            int dow = ((int)firstDay + i) % 7;
            weekdayHeaders.Add(new Div
            {
                Class = "flex h-8 items-center justify-center text-xs font-medium text-muted select-none",
                Children = [new UIText(shortNames[dow])],
            });
        }

        var dayCells = new NodeList(layout.Days.Count);
        for (int i = 0; i < layout.Days.Count; i++)
        {
            var dt = layout.Days[i];
            var day = DateOnly.FromDateTime(dt);
            bool inMonth = layout.IsInMonth(dt);
            bool isToday = day == today;
            bool isSelected = selected.HasValue && selected.Value == day;
            var holiday = holidayProvider?.Invoke(day);

            string cellClass = ArcParts.Cn(
                hasHolidayProvider
                    ? "flex h-11 w-9 flex-col items-center justify-center gap-0.5 rounded-xl px-0.5 text-sm font-medium tabular-nums transition-colors outline-none focus-visible:ring-2 focus-visible:ring-focus-ring disabled:opacity-40 disabled:pointer-events-none cursor-pointer"
                    : "flex h-9 w-9 items-center justify-center rounded-pill text-sm font-medium tabular-nums transition-colors outline-none focus-visible:ring-2 focus-visible:ring-focus-ring disabled:opacity-40 disabled:pointer-events-none cursor-pointer",
                isSelected
                    ? "bg-accent text-accent-foreground font-semibold hover:bg-accent-strong"
                    : isToday
                        ? "ring-1 ring-accent text-accent font-semibold hover:bg-accent-subtle"
                        : inMonth
                            ? "text-foreground hover:bg-surface-muted"
                            : "text-muted opacity-50 hover:bg-surface-muted");

            string dateAriaLabel = dt.ToString("D", culture);
            string ariaLabel = dateAriaLabel;
            string? holidaySummary = null;
            string? kindToken = null;
            string? holidayLabel = null;
            NodeList cellChildren;

            if (holiday is not null)
            {
                holidayLabel = string.IsNullOrWhiteSpace(holiday.Label) ? null : holiday.Label.Trim();
                string? shortLabel = string.IsNullOrWhiteSpace(holiday.ShortLabel) ? null : holiday.ShortLabel.Trim();
                kindToken = HolidayKindToken(holiday.Kind);
                holidaySummary = FormatHolidaySummary(holidayLabel, shortLabel, holiday.Kind);
                ariaLabel = string.IsNullOrEmpty(holidaySummary)
                    ? dateAriaLabel
                    : dateAriaLabel + ", " + holidaySummary;

                var dayNumber = new Span(day.Day.ToString(CultureInfo.InvariantCulture))
                {
                    Class = "text-sm leading-none",
                };
                dayNumber.Attributes["data-slot"] = "arc-calendar-day-number";

                Span marker;
                if (shortLabel is not null)
                {
                    marker = new Span(shortLabel)
                    {
                        Class = "max-w-full truncate rounded-pill px-1 py-px text-[9px] font-semibold leading-none",
                    };
                    marker.Attributes["data-slot"] = "arc-calendar-holiday-badge";
                }
                else
                {
                    string dotShapeClass = holiday.Kind switch
                    {
                        CalendarHolidayKind.RestDay => "h-1 w-2.5 rounded-pill",
                        CalendarHolidayKind.Workday => "size-1.5 rounded-[1.5px]",
                        _ => "size-1.5 rounded-pill",
                    };
                    marker = new Span
                    {
                        Class = ArcParts.Cn("inline-block shrink-0", dotShapeClass),
                    };
                    marker.Attributes["data-slot"] = "arc-calendar-holiday-dot";
                }
                marker.Attributes["data-holiday-kind"] = kindToken;
                marker.Attributes["aria-hidden"] = "true";

                cellChildren = [dayNumber, marker];
            }
            else
            {
                cellChildren = [new UIText(day.Day.ToString(CultureInfo.InvariantCulture))];
            }

            var capturedDay = day;
            bool capturedInMonth = inMonth;
            string dateKey = day.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            var cellButton = new UIButton
            {
                Class = cellClass,
                AriaLabel = ariaLabel,
                OnClick = _ =>
                {
                    _selected.Set(capturedDay);
                    if (!capturedInMonth)
                    {
                        _viewMonth.Value = FirstOfMonth(capturedDay);
                    }
                },
                Children = cellChildren,
            };
            cellButton.Attributes["type"] = "button";
            cellButton.Attributes["data-slot"] = "arc-calendar-day";
            cellButton.Attributes["data-date"] = dateKey;
            if (isSelected)
            {
                cellButton.Attributes["data-selected"] = "true";
                cellButton.Attributes["aria-pressed"] = "true";
            }
            if (isToday)
            {
                cellButton.Attributes["data-today"] = "true";
            }
            if (!inMonth)
            {
                cellButton.Attributes["data-outside-month"] = "true";
            }
            if (holiday is not null)
            {
                cellButton.Attributes["data-holiday"] = "true";
                cellButton.Attributes["data-holiday-kind"] = kindToken!;
                if (holidayLabel is not null)
                {
                    cellButton.Attributes["data-holiday-label"] = holidayLabel;
                }
                if (!string.IsNullOrEmpty(holidaySummary))
                {
                    cellButton.Attributes["title"] = holidaySummary;
                }
            }

            if (holiday is not null && !string.IsNullOrEmpty(holidaySummary))
            {
                dayCells.Add(new Tooltip
                {
                    Key = "holiday-tip-" + dateKey,
                    Content = holidaySummary,
                    Side = Side.Top,
                    SideOffset = 6f,
                    DelayMs = 200,
                    CloseDelayMs = 80,
                    Children = [cellButton],
                });
            }
            else
            {
                dayCells.Add(cellButton);
            }
        }

        var root = new Div
        {
            Role = Role.Grid,
            AriaLabel = monthStart.ToString("MMMM yyyy", culture),
            Class = ArcParts.Cn(
                "w-[288px] rounded-panel border border-border bg-surface p-4 shadow-resting select-none",
                Class),
            Children =
            [
                header,
                new Div { Class = "mb-1 grid grid-cols-7 gap-1", Children = weekdayHeaders },
                new Div { Class = "grid grid-cols-7 gap-1", Children = dayCells },
            ],
        };
        root.Attributes["data-slot"] = "arc-calendar";
        return root;
    }

    private void StepMonth(int deltaMonths)
    {
        var current = _viewMonth.Peek();
        var next = CalendarMath.AddMonthsClamped(new DateTime(current.Year, current.Month, 1), deltaMonths);
        _viewMonth.Value = new DateOnly(next.Year, next.Month, 1);
    }

    private static DateOnly FirstOfMonth(DateOnly date) => new(date.Year, date.Month, 1);

    private static string HolidayKindToken(CalendarHolidayKind kind) => kind switch
    {
        CalendarHolidayKind.RestDay => "rest-day",
        CalendarHolidayKind.Workday => "workday",
        _ => "holiday",
    };

    private static string HolidayKindDisplayName(CalendarHolidayKind kind) => kind switch
    {
        CalendarHolidayKind.RestDay => "Rest day",
        CalendarHolidayKind.Workday => "Workday",
        _ => "Holiday",
    };

    private static string FormatHolidaySummary(string? label, string? shortLabel, CalendarHolidayKind kind)
    {
        string kindName = HolidayKindDisplayName(kind);
        bool hasLabel = !string.IsNullOrEmpty(label);
        bool hasDistinctShort = !string.IsNullOrEmpty(shortLabel)
            && !string.Equals(shortLabel, label, StringComparison.OrdinalIgnoreCase)
            && !string.Equals(shortLabel, kindName, StringComparison.OrdinalIgnoreCase);

        if (hasLabel)
        {
            return hasDistinctShort
                ? $"{label} ({kindName} · {shortLabel})"
                : $"{label} ({kindName})";
        }

        return hasDistinctShort
            ? $"{kindName} · {shortLabel}"
            : kindName;
    }
}
