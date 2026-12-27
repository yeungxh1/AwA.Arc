using System;
using System.Globalization;
using AwAUI.Controls.Primitives;
using AwAUI.UI;

namespace AwA.Arc.Mobile;

/// <summary>
/// Mobile three-drum date wheel picker composing Year, Month, and Day <see cref="WheelPicker"/> columns
/// with automatic end-of-month day clamping and [MinDate, MaxDate] range enforcement.
/// </summary>
public sealed partial class DateWheelPicker : Component
{
    private static readonly string[] MonthNames =
    [
        "Jan", "Feb", "Mar", "Apr", "May", "Jun",
        "Jul", "Aug", "Sep", "Oct", "Nov", "Dec",
    ];

    private readonly ControllableState<DateOnly> _value = new();

    public DateOnly? Value { get; set; }
    public DateOnly? DefaultValue { get; set; }
    public Action<DateOnly>? ValueChanged { get; set; }
    public DateOnly MinDate { get; set; } = new DateOnly(1900, 1, 1);
    public DateOnly MaxDate { get; set; } = new DateOnly(2100, 12, 31);
    public bool Disabled { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        DateOnly minDate = MinDate;
        DateOnly maxDate = MaxDate >= minDate ? MaxDate : minDate;
        DateOnly fallback = ClampDate(DefaultValue ?? DateOnly.FromDateTime(DateTime.Today), minDate, maxDate);
        DateOnly current = ClampDate(_value.Sync(Value, fallback, ValueChanged), minDate, maxDate);

        int minYear = minDate.Year;
        int maxYear = maxDate.Year;
        int yearCount = Math.Max(1, maxYear - minYear + 1);
        string[] years = new string[yearCount];
        for (int i = 0; i < yearCount; i++)
        {
            years[i] = (minYear + i).ToString(CultureInfo.InvariantCulture);
        }

        int daysInMonth = DateTime.DaysInMonth(current.Year, current.Month);
        string[] days = new string[daysInMonth];
        for (int i = 0; i < daysInMonth; i++)
        {
            days[i] = (i + 1).ToString("00", CultureInfo.InvariantCulture);
        }

        void UpdateDate(int year, int month, int day)
        {
            int clampedMonth = Math.Clamp(month, 1, 12);
            int maxDay = DateTime.DaysInMonth(year, clampedMonth);
            int clampedDay = Math.Clamp(day, 1, maxDay);
            DateOnly next = ClampDate(new DateOnly(year, clampedMonth, clampedDay), minDate, maxDate);
            if (next != current)
            {
                _value.Set(next);
            }
        }

        var yearWheel = new WheelPicker
        {
            Key = "year",
            Items = years,
            SelectedIndex = current.Year - minYear,
            SelectedIndexChanged = idx => UpdateDate(minYear + idx, current.Month, current.Day),
            AriaLabel = "Year",
            Disabled = Disabled,
            Class = "flex-1",
        };

        var monthWheel = new WheelPicker
        {
            Key = "month",
            Items = MonthNames,
            SelectedIndex = current.Month - 1,
            SelectedIndexChanged = idx => UpdateDate(current.Year, idx + 1, current.Day),
            AriaLabel = "Month",
            Disabled = Disabled,
            Class = "flex-1",
        };

        var dayWheel = new WheelPicker
        {
            Key = "day",
            Items = days,
            SelectedIndex = current.Day - 1,
            SelectedIndexChanged = idx => UpdateDate(current.Year, current.Month, idx + 1),
            AriaLabel = "Day",
            Disabled = Disabled,
            Class = "flex-1",
        };

        var root = new Div
        {
            Children = [yearWheel, monthWheel, dayWheel],
        };
        root.Attributes["role"] = "group";
        root.Attributes["aria-label"] = ArcLocalization.Text(this, "arc.Mobile.DateWheelPicker.Label", "Date picker");
        root.Attributes["data-value"] = current.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        if (Disabled) root.Attributes["data-disabled"] = "true";

        return MobileParts.Style(
            root,
            "arc-mobile-date-wheel-picker",
            "flex w-full items-center gap-2",
            Class,
            Rest);
    }

    private static DateOnly ClampDate(DateOnly value, DateOnly min, DateOnly max)
    {
        if (value < min) return min;
        if (value > max) return max;
        return value;
    }
}
