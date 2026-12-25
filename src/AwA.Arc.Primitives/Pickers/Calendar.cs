using System;
using System.Globalization;
using AwAUI.Controls.Primitives;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc;

/// <summary>Interactive Arc month calendar grid built on <see cref="DateOnly"/> and <see cref="CalendarMath"/>.</summary>
public sealed partial class Calendar : Component
{
    private ControllableState<DateOnly?> _selected => field ??= new();
    private readonly State<DateOnly> _viewMonth;
    private bool _displayMonthSynced;
    private DateOnly? _selectedDate;
    private bool _selectedDateAssigned;

    public Calendar()
    {
        _viewMonth = new State<DateOnly>(() => FirstOfMonth(DisplayMonth ?? SelectedDate ?? DefaultDate ?? DateOnly.FromDateTime(DateTime.Today)));
    }

    /// <summary>Controlled selected date. Explicitly assigning <c>null</c> keeps controlled mode and clears selection.</summary>
    public DateOnly? SelectedDate
    {
        get => _selectedDate;
        set
        {
            _selectedDate = value;
            _selectedDateAssigned = true;
        }
    }

    /// <summary>Optional explicit override for controlled mode.</summary>
    public bool? IsControlled { get; set; }

    /// <summary>Initial selected date when uncontrolled.</summary>
    public DateOnly? DefaultDate { get; set; }

    /// <summary>Callback invoked whenever the user selects a date.</summary>
    public Action<DateOnly>? SelectedDateChanged { get; set; }

    /// <summary>Optional month to display (only year and month are used).</summary>
    public DateOnly? DisplayMonth { get; set; }

    /// <summary>Additional Tailwind classes merged onto the root container.</summary>
    public string? Class { get; set; }

    protected override bool PropsEqual(Component other) =>
        other is Calendar o
        && _selectedDate == o._selectedDate
        && _selectedDateAssigned == o._selectedDateAssigned
        && IsControlled == o.IsControlled
        && DefaultDate == o.DefaultDate
        && Equals(SelectedDateChanged, o.SelectedDateChanged)
        && DisplayMonth == o.DisplayMonth
        && string.Equals(Class, o.Class, StringComparison.Ordinal);

    protected override void AdoptProps(Component other)
    {
        var o = (Calendar)other;
        _selectedDate = o._selectedDate;
        _selectedDateAssigned = o._selectedDateAssigned;
        IsControlled = o.IsControlled;
        DefaultDate = o.DefaultDate;
        SelectedDateChanged = o.SelectedDateChanged;
        DisplayMonth = o.DisplayMonth;
        Class = o.Class;
    }

    protected override Node Build()
    {
        bool controlled = IsControlled ?? (_selectedDateAssigned || _selectedDate.HasValue || _selected.IsControlled);
        var selected = _selected.Sync(
            controlled,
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

            string cellClass = ArcParts.Cn(
                "flex h-9 w-9 items-center justify-center rounded-pill text-sm font-medium tabular-nums transition-colors outline-none focus-visible:ring-2 focus-visible:ring-focus-ring cursor-pointer",
                isSelected
                    ? "bg-accent text-accent-foreground font-semibold hover:bg-accent-strong"
                    : isToday
                        ? "ring-1 ring-accent text-accent font-semibold hover:bg-accent-subtle"
                        : inMonth
                            ? "text-foreground hover:bg-surface-muted"
                            : "text-muted opacity-50 hover:bg-surface-muted");

            var capturedDay = day;
            bool capturedInMonth = inMonth;
            var cellButton = new UIButton
            {
                Class = cellClass,
                AriaLabel = dt.ToString("D", culture),
                OnClick = _ =>
                {
                    _selected.Set(capturedDay);
                    if (!capturedInMonth)
                    {
                        _viewMonth.Value = FirstOfMonth(capturedDay);
                    }
                },
                Children = [new UIText(day.Day.ToString(CultureInfo.InvariantCulture))],
            };
            cellButton.Attributes["type"] = "button";
            cellButton.Attributes["data-slot"] = "arc-calendar-day";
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
            dayCells.Add(cellButton);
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
}
