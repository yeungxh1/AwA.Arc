using System.Globalization;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.UI;

namespace AwA.Arc.Tests;

[Collection("ArcTheme")]
public sealed class CalendarHolidayTests
{
    private static Element FindDay(ArcTestHost host, DateOnly date)
    {
        string key = date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        return host.FindAllBySlot("arc-calendar-day")
            .Single(e => string.Equals(e.GetAttribute("data-date"), key, StringComparison.Ordinal));
    }

    private static Element? FindDescendantBySlot(Element root, string slot)
    {
        var stack = new Stack<Element>();
        stack.Push(root);
        while (stack.Count > 0)
        {
            var current = stack.Pop();
            if (string.Equals(current.GetAttribute("data-slot"), slot, StringComparison.Ordinal))
            {
                return current;
            }
            for (int i = current.Children.Count - 1; i >= 0; i--)
            {
                stack.Push(current.Children[i]);
            }
        }
        return null;
    }

    [Fact]
    public void Calendar_WithoutHolidayProvider_RendersUnchanged()
    {
        using var host = new ArcTestHost();
        DateOnly? picked = null;

        host.Mount(new Div
        {
            Class = "p-6",
            Children =
            [
                new Calendar
                {
                    DisplayMonth = new DateOnly(2025, 10, 1),
                    SelectedDateChanged = d => picked = d,
                },
            ],
        });

        Assert.Empty(host.FindAllBySlot("arc-calendar-holiday-badge"));
        Assert.Empty(host.FindAllBySlot("arc-calendar-holiday-dot"));

        var days = host.FindAllBySlot("arc-calendar-day");
        Assert.NotEmpty(days);
        foreach (var cell in days)
        {
            Assert.Null(cell.GetAttribute("data-holiday"));
            Assert.Null(cell.GetAttribute("data-holiday-kind"));
            Assert.Null(cell.GetAttribute("data-holiday-label"));
            Assert.Null(cell.GetAttribute("title"));
        }

        var oct15 = FindDay(host, new DateOnly(2025, 10, 15));
        Assert.Equal("15", oct15.TextContent);
        Assert.Equal(new DateTime(2025, 10, 15).ToString("D", CultureInfo.CurrentCulture), oct15.GetAttribute("aria-label"));

        host.Click(oct15);
        Assert.Equal(new DateOnly(2025, 10, 15), picked);
        Assert.Equal("true", FindDay(host, new DateOnly(2025, 10, 15)).GetAttribute("data-selected"));
    }

    [Fact]
    public void Calendar_HolidayKinds_RenderNonOverlappingMarkersAccessibilityAndTooltip()
    {
        using var host = new ArcTestHost();
        DateOnly? picked = null;

        var defaultKindInfo = new CalendarHolidayInfo("National Day", "休");
        Assert.Equal(CalendarHolidayKind.Holiday, defaultKindInfo.Kind);

        CalendarHolidayInfo? Provider(DateOnly date) => date switch
        {
            { Year: 2025, Month: 10, Day: 1 } => defaultKindInfo,
            { Year: 2025, Month: 10, Day: 2 } => new CalendarHolidayInfo("Compensatory Off", "休", CalendarHolidayKind.RestDay),
            { Year: 2025, Month: 10, Day: 11 } => new CalendarHolidayInfo("Makeup Workday", "班", CalendarHolidayKind.Workday),
            _ => null,
        };

        host.Mount(new Div
        {
            Class = "p-12",
            Children =
            [
                new Calendar
                {
                    DisplayMonth = new DateOnly(2025, 10, 1),
                    HolidayProvider = Provider,
                    SelectedDateChanged = d => picked = d,
                },
            ],
        });

        var holidayCell = FindDay(host, new DateOnly(2025, 10, 1));
        var restDayCell = FindDay(host, new DateOnly(2025, 10, 2));
        var workdayCell = FindDay(host, new DateOnly(2025, 10, 11));
        var normalCell = FindDay(host, new DateOnly(2025, 10, 15));

        // Semantic data attributes
        Assert.Equal("true", holidayCell.GetAttribute("data-holiday"));
        Assert.Equal("holiday", holidayCell.GetAttribute("data-holiday-kind"));
        Assert.Equal("National Day", holidayCell.GetAttribute("data-holiday-label"));

        Assert.Equal("true", restDayCell.GetAttribute("data-holiday"));
        Assert.Equal("rest-day", restDayCell.GetAttribute("data-holiday-kind"));
        Assert.Equal("Compensatory Off", restDayCell.GetAttribute("data-holiday-label"));

        Assert.Equal("true", workdayCell.GetAttribute("data-holiday"));
        Assert.Equal("workday", workdayCell.GetAttribute("data-holiday-kind"));
        Assert.Equal("Makeup Workday", workdayCell.GetAttribute("data-holiday-label"));

        Assert.Null(normalCell.GetAttribute("data-holiday"));
        Assert.Null(normalCell.GetAttribute("title"));

        // Primary day number and non-overlapping compact badges
        var holidayNum = FindDescendantBySlot(holidayCell, "arc-calendar-day-number");
        var holidayBadge = FindDescendantBySlot(holidayCell, "arc-calendar-holiday-badge");
        var restBadge = FindDescendantBySlot(restDayCell, "arc-calendar-holiday-badge");
        var workBadge = FindDescendantBySlot(workdayCell, "arc-calendar-holiday-badge");

        Assert.NotNull(holidayNum);
        Assert.NotNull(holidayBadge);
        Assert.NotNull(restBadge);
        Assert.NotNull(workBadge);

        Assert.Equal("1", holidayNum.TextContent);
        Assert.Equal("休", holidayBadge.TextContent);
        Assert.Equal("休", restBadge.TextContent);
        Assert.Equal("班", workBadge.TextContent);
        Assert.Equal("holiday", holidayBadge.GetAttribute("data-holiday-kind"));
        Assert.Equal("rest-day", restBadge.GetAttribute("data-holiday-kind"));
        Assert.Equal("workday", workBadge.GetAttribute("data-holiday-kind"));

        var numRect = holidayNum.GetBoundingClientRect();
        var badgeRect = holidayBadge.GetBoundingClientRect();
        Assert.True(numRect.Height > 0 && badgeRect.Height > 0, "Expected non-zero layout rects for day number and badge.");
        Assert.True(badgeRect.Y >= numRect.Bottom - 0.5f, $"Holiday badge ({badgeRect}) should not overlap day number ({numRect}).");

        // Accessibility labels and title attributes expose full label, kind, and short info
        string holidayAria = holidayCell.GetAttribute("aria-label") ?? "";
        string restAria = restDayCell.GetAttribute("aria-label") ?? "";
        string workAria = workdayCell.GetAttribute("aria-label") ?? "";

        Assert.Contains("National Day", holidayAria, StringComparison.Ordinal);
        Assert.Contains("Holiday", holidayAria, StringComparison.Ordinal);
        Assert.Contains("休", holidayAria, StringComparison.Ordinal);
        Assert.Contains("National Day", holidayCell.GetAttribute("title") ?? "", StringComparison.Ordinal);

        Assert.Contains("Compensatory Off", restAria, StringComparison.Ordinal);
        Assert.Contains("Rest day", restAria, StringComparison.Ordinal);
        Assert.Contains("Compensatory Off", restDayCell.GetAttribute("title") ?? "", StringComparison.Ordinal);

        Assert.Contains("Makeup Workday", workAria, StringComparison.Ordinal);
        Assert.Contains("Workday", workAria, StringComparison.Ordinal);
        Assert.Contains("班", workAria, StringComparison.Ordinal);
        Assert.Contains("Makeup Workday", workdayCell.GetAttribute("title") ?? "", StringComparison.Ordinal);

        // Hover tooltip reveals full holiday info and closes on pointer leave
        Assert.Null(host.FindBySlot("arc-tooltip-content"));
        host.MoveTo(holidayCell);
        host.AdvanceClock(250);

        var tooltip = host.FindBySlot("arc-tooltip-content");
        Assert.NotNull(tooltip);
        Assert.Contains("National Day", tooltip.TextContent, StringComparison.Ordinal);
        Assert.Contains("Holiday", tooltip.TextContent, StringComparison.Ordinal);

        host.MoveTo(new Point(900f, 680f));
        host.AdvanceClock(150);
        host.AdvanceClock(250);
        Assert.Null(host.FindBySlot("arc-tooltip-content"));

        // Holiday cells remain selectable by default
        host.Click(holidayCell);
        Assert.Equal(new DateOnly(2025, 10, 1), picked);
        Assert.Equal("true", FindDay(host, new DateOnly(2025, 10, 1)).GetAttribute("data-selected"));
        Assert.Equal("true", FindDay(host, new DateOnly(2025, 10, 1)).GetAttribute("data-holiday"));
    }

    [Fact]
    public void Calendar_MissingShortLabel_RendersFallbackIndicatorDotWithFullAccessibility()
    {
        using var host = new ArcTestHost();

        CalendarHolidayInfo? Provider(DateOnly date) => date switch
        {
            { Year: 2025, Month: 1, Day: 1 } => new CalendarHolidayInfo("New Year's Day", ShortLabel: null, Kind: CalendarHolidayKind.Holiday),
            { Year: 2025, Month: 1, Day: 2 } => new CalendarHolidayInfo("Winter Break", ShortLabel: "", Kind: CalendarHolidayKind.RestDay),
            { Year: 2025, Month: 1, Day: 4 } => new CalendarHolidayInfo("Adjusted Shift", ShortLabel: "   ", Kind: CalendarHolidayKind.Workday),
            _ => null,
        };

        host.Mount(new Div
        {
            Class = "p-6",
            Children =
            [
                new Calendar
                {
                    DisplayMonth = new DateOnly(2025, 1, 1),
                    HolidayProvider = Provider,
                },
            ],
        });

        Assert.Empty(host.FindAllBySlot("arc-calendar-holiday-badge"));
        Assert.Equal(3, host.FindAllBySlot("arc-calendar-holiday-dot").Count);

        var jan1 = FindDay(host, new DateOnly(2025, 1, 1));
        var jan2 = FindDay(host, new DateOnly(2025, 1, 2));
        var jan4 = FindDay(host, new DateOnly(2025, 1, 4));

        var dot1 = FindDescendantBySlot(jan1, "arc-calendar-holiday-dot");
        var num1 = FindDescendantBySlot(jan1, "arc-calendar-day-number");
        Assert.NotNull(dot1);
        Assert.NotNull(num1);
        Assert.Equal("holiday", dot1.GetAttribute("data-holiday-kind"));
        Assert.Equal("true", dot1.GetAttribute("aria-hidden"));
        Assert.True(dot1.GetBoundingClientRect().Y >= num1.GetBoundingClientRect().Bottom - 0.5f);

        Assert.Equal("rest-day", FindDescendantBySlot(jan2, "arc-calendar-holiday-dot")!.GetAttribute("data-holiday-kind"));
        Assert.Equal("workday", FindDescendantBySlot(jan4, "arc-calendar-holiday-dot")!.GetAttribute("data-holiday-kind"));

        Assert.Contains("New Year's Day", jan1.GetAttribute("aria-label") ?? "", StringComparison.Ordinal);
        Assert.Contains("Holiday", jan1.GetAttribute("aria-label") ?? "", StringComparison.Ordinal);
        Assert.Contains("New Year's Day", jan1.GetAttribute("title") ?? "", StringComparison.Ordinal);

        Assert.Contains("Winter Break", jan2.GetAttribute("aria-label") ?? "", StringComparison.Ordinal);
        Assert.Contains("Rest day", jan2.GetAttribute("aria-label") ?? "", StringComparison.Ordinal);

        Assert.Contains("Adjusted Shift", jan4.GetAttribute("aria-label") ?? "", StringComparison.Ordinal);
        Assert.Contains("Workday", jan4.GetAttribute("aria-label") ?? "", StringComparison.Ordinal);
    }

    [Fact]
    public void Calendar_ComposesWithTodaySelectedAndOutsideMonthStates()
    {
        using var host = new ArcTestHost();
        var today = DateOnly.FromDateTime(DateTime.Today);
        var monthStart = new DateOnly(today.Year, today.Month, 1);
        var selectedDay = today.Day == 1 ? monthStart.AddDays(1) : monthStart;

        host.Mount(new Div
        {
            Class = "p-6",
            Children =
            [
                new Calendar
                {
                    DisplayMonth = monthStart,
                    SelectedDate = selectedDay,
                    HolidayProvider = d =>
                    {
                        if (d == today) return new CalendarHolidayInfo("Today Festival", "节", CalendarHolidayKind.Holiday);
                        if (d == selectedDay) return new CalendarHolidayInfo("Selected Off", "休", CalendarHolidayKind.RestDay);
                        if (d.Month != today.Month) return new CalendarHolidayInfo("Adjacent Work", "班", CalendarHolidayKind.Workday);
                        return null;
                    },
                },
            ],
        });

        var todayCell = FindDay(host, today);
        Assert.Equal("true", todayCell.GetAttribute("data-today"));
        Assert.Equal("true", todayCell.GetAttribute("data-holiday"));
        Assert.Equal("holiday", todayCell.GetAttribute("data-holiday-kind"));
        Assert.Equal("节", FindDescendantBySlot(todayCell, "arc-calendar-holiday-badge")!.TextContent);

        var selectedCell = FindDay(host, selectedDay);
        Assert.Equal("true", selectedCell.GetAttribute("data-selected"));
        Assert.Equal("true", selectedCell.GetAttribute("aria-pressed"));
        Assert.Equal("true", selectedCell.GetAttribute("data-holiday"));
        Assert.Equal("rest-day", selectedCell.GetAttribute("data-holiday-kind"));
        Assert.Equal("休", FindDescendantBySlot(selectedCell, "arc-calendar-holiday-badge")!.TextContent);

        var outsideCells = host.FindAllBySlot("arc-calendar-day")
            .Where(e => string.Equals(e.GetAttribute("data-outside-month"), "true", StringComparison.Ordinal))
            .ToList();
        Assert.NotEmpty(outsideCells);
        Assert.All(outsideCells, cell =>
        {
            Assert.Equal("true", cell.GetAttribute("data-holiday"));
            Assert.Equal("workday", cell.GetAttribute("data-holiday-kind"));
            Assert.Equal("班", FindDescendantBySlot(cell, "arc-calendar-holiday-badge")!.TextContent);
        });
    }

    [Fact]
    public void Calendar_MonthSwitchingAndAdjacentMonthCells_HaveNoStaleDataOrMonthBleed()
    {
        using var host = new ArcTestHost();
        DateOnly? picked = null;

        CalendarHolidayInfo? Provider(DateOnly date) => date switch
        {
            { Year: 2025, Month: 9, Day: 28 } => new CalendarHolidayInfo("Sep Makeup", "班", CalendarHolidayKind.Workday),
            { Year: 2025, Month: 10, Day: 1 } => new CalendarHolidayInfo("Oct National Day", "休", CalendarHolidayKind.Holiday),
            { Year: 2025, Month: 10, Day: 15 } => new CalendarHolidayInfo("Oct Midday", "假", CalendarHolidayKind.RestDay),
            { Year: 2025, Month: 11, Day: 1 } => new CalendarHolidayInfo("Nov Start", "休", CalendarHolidayKind.Holiday),
            _ => null,
        };

        host.Mount(new Div
        {
            Class = "p-6",
            Children =
            [
                new Calendar
                {
                    DisplayMonth = new DateOnly(2025, 9, 1),
                    HolidayProvider = Provider,
                    SelectedDateChanged = d => picked = d,
                },
            ],
        });

        // In September 2025, 2025-10-01 is visible as a trailing adjacent-month cell
        var sep28 = FindDay(host, new DateOnly(2025, 9, 28));
        Assert.Null(sep28.GetAttribute("data-outside-month"));
        Assert.Equal("workday", sep28.GetAttribute("data-holiday-kind"));

        var trailingOct1 = FindDay(host, new DateOnly(2025, 10, 1));
        Assert.Equal("true", trailingOct1.GetAttribute("data-outside-month"));
        Assert.Equal("true", trailingOct1.GetAttribute("data-holiday"));
        Assert.Equal("holiday", trailingOct1.GetAttribute("data-holiday-kind"));
        Assert.Equal("Oct National Day", trailingOct1.GetAttribute("data-holiday-label"));

        // Switch to October 2025 via Next month button
        var nextMonth = host.FindAll(e => string.Equals(e.GetAttribute("aria-label"), "Next month", StringComparison.Ordinal)).Single();
        host.Click(nextMonth);

        var oct1 = FindDay(host, new DateOnly(2025, 10, 1));
        Assert.Null(oct1.GetAttribute("data-outside-month"));
        Assert.Equal("holiday", oct1.GetAttribute("data-holiday-kind"));

        var oct15 = FindDay(host, new DateOnly(2025, 10, 15));
        Assert.Equal("rest-day", oct15.GetAttribute("data-holiday-kind"));

        var trailingNov1 = FindDay(host, new DateOnly(2025, 11, 1));
        Assert.Equal("true", trailingNov1.GetAttribute("data-outside-month"));
        Assert.Equal("holiday", trailingNov1.GetAttribute("data-holiday-kind"));

        // Switch to November 2025 via Next month button — October's 15th must NOT bleed into November 15th
        nextMonth = host.FindAll(e => string.Equals(e.GetAttribute("aria-label"), "Next month", StringComparison.Ordinal)).Single();
        host.Click(nextMonth);

        var nov1 = FindDay(host, new DateOnly(2025, 11, 1));
        Assert.Null(nov1.GetAttribute("data-outside-month"));
        Assert.Equal("holiday", nov1.GetAttribute("data-holiday-kind"));

        var nov15 = FindDay(host, new DateOnly(2025, 11, 15));
        Assert.Null(nov15.GetAttribute("data-holiday"));
        Assert.Null(nov15.GetAttribute("data-holiday-kind"));
        Assert.Null(nov15.GetAttribute("title"));

        // Navigate back to September by clicking Previous twice, then click trailing adjacent-month Oct 1 cell
        var prevMonth = host.FindAll(e => string.Equals(e.GetAttribute("aria-label"), "Previous month", StringComparison.Ordinal)).Single();
        host.Click(prevMonth);
        prevMonth = host.FindAll(e => string.Equals(e.GetAttribute("aria-label"), "Previous month", StringComparison.Ordinal)).Single();
        host.Click(prevMonth);

        var sepTrailingOct1 = FindDay(host, new DateOnly(2025, 10, 1));
        Assert.Equal("true", sepTrailingOct1.GetAttribute("data-outside-month"));
        host.Click(sepTrailingOct1);

        Assert.Equal(new DateOnly(2025, 10, 1), picked);
        // Clicking outside-month cell switches view month to October 2025 with fresh holiday markers
        var activeOct1 = FindDay(host, new DateOnly(2025, 10, 1));
        Assert.Null(activeOct1.GetAttribute("data-outside-month"));
        Assert.Equal("true", activeOct1.GetAttribute("data-selected"));
        Assert.Equal("holiday", activeOct1.GetAttribute("data-holiday-kind"));
        Assert.Equal("rest-day", FindDay(host, new DateOnly(2025, 10, 15)).GetAttribute("data-holiday-kind"));
    }

    [Fact]
    public void Calendar_DynamicHolidayProviderUpdate_RefreshesDisplayedMarkersCleanly()
    {
        using var host = new ArcTestHost();
        var provider = new State<Func<DateOnly, CalendarHolidayInfo?>?>(null);

        host.Mount(() => new Div
        {
            Class = "p-6",
            Children =
            [
                new Calendar
                {
                    DisplayMonth = new DateOnly(2025, 10, 1),
                    HolidayProvider = provider.Value,
                },
            ],
        });

        Assert.Null(FindDay(host, new DateOnly(2025, 10, 1)).GetAttribute("data-holiday"));
        Assert.Empty(host.FindAllBySlot("arc-calendar-holiday-badge"));

        // Attach provider A
        provider.Value = d => d == new DateOnly(2025, 10, 1)
            ? new CalendarHolidayInfo("National Day", "休", CalendarHolidayKind.Holiday)
            : null;
        host.Frame();

        var oct1 = FindDay(host, new DateOnly(2025, 10, 1));
        Assert.Equal("holiday", oct1.GetAttribute("data-holiday-kind"));
        Assert.Equal("National Day", oct1.GetAttribute("data-holiday-label"));
        Assert.Equal("休", FindDescendantBySlot(oct1, "arc-calendar-holiday-badge")!.TextContent);

        // Swap to provider B
        provider.Value = d => d switch
        {
            { Year: 2025, Month: 10, Day: 1 } => new CalendarHolidayInfo("Special Shift", "班", CalendarHolidayKind.Workday),
            { Year: 2025, Month: 10, Day: 5 } => new CalendarHolidayInfo("Observed Rest", null, CalendarHolidayKind.RestDay),
            _ => null,
        };
        host.Frame();

        oct1 = FindDay(host, new DateOnly(2025, 10, 1));
        Assert.Equal("workday", oct1.GetAttribute("data-holiday-kind"));
        Assert.Equal("Special Shift", oct1.GetAttribute("data-holiday-label"));
        Assert.Equal("班", FindDescendantBySlot(oct1, "arc-calendar-holiday-badge")!.TextContent);
        Assert.Contains("Special Shift", oct1.GetAttribute("aria-label") ?? "", StringComparison.Ordinal);

        var oct5 = FindDay(host, new DateOnly(2025, 10, 5));
        Assert.Equal("rest-day", oct5.GetAttribute("data-holiday-kind"));
        Assert.NotNull(FindDescendantBySlot(oct5, "arc-calendar-holiday-dot"));

        // Clear provider back to null
        provider.Value = null;
        host.Frame();

        Assert.Empty(host.FindAllBySlot("arc-calendar-holiday-badge"));
        Assert.Empty(host.FindAllBySlot("arc-calendar-holiday-dot"));
        Assert.Null(FindDay(host, new DateOnly(2025, 10, 1)).GetAttribute("data-holiday"));
        Assert.Null(FindDay(host, new DateOnly(2025, 10, 1)).GetAttribute("title"));
        Assert.Equal("1", FindDay(host, new DateOnly(2025, 10, 1)).TextContent);
    }

    [Fact]
    public void DatePicker_ForwardsHolidayProvider_OpensSelectedMonthAndClosesOnHolidaySelection()
    {
        using var host = new ArcTestHost();
        DateOnly? picked = null;

        CalendarHolidayInfo? Provider(DateOnly date) => date switch
        {
            { Year: 2025, Month: 10, Day: 1 } => new CalendarHolidayInfo("National Day", "休", CalendarHolidayKind.Holiday),
            { Year: 2025, Month: 10, Day: 2 } => new CalendarHolidayInfo("Compensatory Off", "休", CalendarHolidayKind.RestDay),
            { Year: 2025, Month: 10, Day: 11 } => new CalendarHolidayInfo("Makeup Workday", "班", CalendarHolidayKind.Workday),
            _ => null,
        };

        host.Mount(new Div
        {
            Class = "p-10 w-[300px]",
            Children =
            [
                new DatePicker
                {
                    DefaultDate = new DateOnly(2025, 10, 10),
                    HolidayProvider = Provider,
                    SelectedDateChanged = d => picked = d,
                },
            ],
        });

        var trigger = host.FindBySlot("arc-date-picker-trigger")!;
        Assert.Contains("2025-10-10", trigger.TextContent, StringComparison.Ordinal);

        // Open popover — calendar opens to October 2025 with forwarded holidays
        host.Click(trigger);

        var oct1 = FindDay(host, new DateOnly(2025, 10, 1));
        var oct2 = FindDay(host, new DateOnly(2025, 10, 2));
        var oct11 = FindDay(host, new DateOnly(2025, 10, 11));

        Assert.Equal("holiday", oct1.GetAttribute("data-holiday-kind"));
        Assert.Equal("rest-day", oct2.GetAttribute("data-holiday-kind"));
        Assert.Equal("workday", oct11.GetAttribute("data-holiday-kind"));
        Assert.Equal("休", FindDescendantBySlot(oct1, "arc-calendar-holiday-badge")!.TextContent);
        Assert.Contains("National Day", oct1.GetAttribute("aria-label") ?? "", StringComparison.Ordinal);

        // Hover to reveal tooltip inside the open DatePicker popover, then click the holiday cell
        host.MoveTo(oct1);
        host.AdvanceClock(250);
        var tip = host.FindBySlot("arc-tooltip-content");
        Assert.NotNull(tip);
        Assert.Contains("National Day", tip.TextContent, StringComparison.Ordinal);

        host.Click(oct1);
        host.AdvanceClock(400);

        Assert.Equal(new DateOnly(2025, 10, 1), picked);
        Assert.Contains("2025-10-01", host.FindBySlot("arc-date-picker-trigger")!.TextContent, StringComparison.Ordinal);
        Assert.Null(host.FindBySlot("arc-calendar"));
        Assert.Null(host.FindBySlot("arc-tooltip-content"));
    }

    [Fact]
    public void DatePicker_DynamicHolidayProviderUpdateAndDisabledState_BehaveCleanly()
    {
        using var host = new ArcTestHost();
        var provider = new State<Func<DateOnly, CalendarHolidayInfo?>?>(
            d => d == new DateOnly(2025, 10, 1)
                ? new CalendarHolidayInfo("Initial Holiday", "休", CalendarHolidayKind.Holiday)
                : null);
        var disabled = new State<bool>(false);

        host.Mount(() => new Div
        {
            Class = "p-10 w-[300px]",
            Children =
            [
                new DatePicker
                {
                    DefaultDate = new DateOnly(2025, 10, 10),
                    HolidayProvider = provider.Value,
                    Disabled = disabled.Value,
                },
            ],
        });

        host.Click(host.FindBySlot("arc-date-picker-trigger")!);
        Assert.Equal("Initial Holiday", FindDay(host, new DateOnly(2025, 10, 1)).GetAttribute("data-holiday-label"));

        // Update HolidayProvider while popover is open
        provider.Value = d => d == new DateOnly(2025, 10, 1)
            ? new CalendarHolidayInfo("Updated Workday", "班", CalendarHolidayKind.Workday)
            : null;
        host.Frame();

        var updatedCell = FindDay(host, new DateOnly(2025, 10, 1));
        Assert.Equal("workday", updatedCell.GetAttribute("data-holiday-kind"));
        Assert.Equal("Updated Workday", updatedCell.GetAttribute("data-holiday-label"));
        Assert.Equal("班", FindDescendantBySlot(updatedCell, "arc-calendar-holiday-badge")!.TextContent);

        // Disabling DatePicker closes the open popover and prevents reopening
        disabled.Value = true;
        host.Frame();
        host.AdvanceClock(400);
        Assert.Null(host.FindBySlot("arc-calendar"));

        host.Click(host.FindBySlot("arc-date-picker-trigger")!);
        Assert.Null(host.FindBySlot("arc-calendar"));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Calendar_HolidayMarkers_RenderVisiblyInLightAndDarkThemes(bool dark)
    {
        using var host = new ArcTestHost();
        ArcTheme.Apply(t => t.Dark(dark));

        host.Mount(new Div
        {
            Class = "p-6 bg-background",
            Children =
            [
                new Calendar
                {
                    DisplayMonth = new DateOnly(2025, 10, 1),
                    SelectedDate = new DateOnly(2025, 10, 1),
                    HolidayProvider = d => d switch
                    {
                        { Year: 2025, Month: 10, Day: 1 } => new CalendarHolidayInfo("Selected Holiday", "休", CalendarHolidayKind.Holiday),
                        { Year: 2025, Month: 10, Day: 2 } => new CalendarHolidayInfo("Holiday Badge", "休", CalendarHolidayKind.Holiday),
                        { Year: 2025, Month: 10, Day: 3 } => new CalendarHolidayInfo("Rest Badge", "调", CalendarHolidayKind.RestDay),
                        { Year: 2025, Month: 10, Day: 11 } => new CalendarHolidayInfo("Workday Badge", "班", CalendarHolidayKind.Workday),
                        { Year: 2025, Month: 10, Day: 12 } => new CalendarHolidayInfo("Holiday Dot", null, CalendarHolidayKind.Holiday),
                        { Year: 2025, Month: 10, Day: 13 } => new CalendarHolidayInfo("Rest Dot", null, CalendarHolidayKind.RestDay),
                        { Year: 2025, Month: 10, Day: 14 } => new CalendarHolidayInfo("Workday Dot", null, CalendarHolidayKind.Workday),
                        _ => null,
                    },
                },
            ],
        });

        var selectedBadge = FindDescendantBySlot(FindDay(host, new DateOnly(2025, 10, 1)), "arc-calendar-holiday-badge")!;
        var holidayBadge = FindDescendantBySlot(FindDay(host, new DateOnly(2025, 10, 2)), "arc-calendar-holiday-badge")!;
        var restBadge = FindDescendantBySlot(FindDay(host, new DateOnly(2025, 10, 3)), "arc-calendar-holiday-badge")!;
        var workdayBadge = FindDescendantBySlot(FindDay(host, new DateOnly(2025, 10, 11)), "arc-calendar-holiday-badge")!;

        var holidayDot = FindDescendantBySlot(FindDay(host, new DateOnly(2025, 10, 12)), "arc-calendar-holiday-dot")!;
        var restDot = FindDescendantBySlot(FindDay(host, new DateOnly(2025, 10, 13)), "arc-calendar-holiday-dot")!;
        var workdayDot = FindDescendantBySlot(FindDay(host, new DateOnly(2025, 10, 14)), "arc-calendar-holiday-dot")!;

        // Distinct semantic token colors for Holiday, RestDay, and Workday in both Light & Dark themes
        Assert.NotEqual(holidayBadge.ComputedStyle!.Color, restBadge.ComputedStyle!.Color);
        Assert.NotEqual(holidayBadge.ComputedStyle.Color, workdayBadge.ComputedStyle!.Color);
        Assert.NotEqual(restBadge.ComputedStyle.Color, workdayBadge.ComputedStyle.Color);

        Assert.NotEqual(holidayBadge.ComputedStyle.BackgroundColor, restBadge.ComputedStyle.BackgroundColor);
        Assert.NotEqual(holidayBadge.ComputedStyle.BackgroundColor, workdayBadge.ComputedStyle.BackgroundColor);
        Assert.NotEqual(restBadge.ComputedStyle.BackgroundColor, workdayBadge.ComputedStyle.BackgroundColor);

        Assert.NotEqual(holidayDot.ComputedStyle!.BackgroundColor, restDot.ComputedStyle!.BackgroundColor);
        Assert.NotEqual(holidayDot.ComputedStyle.BackgroundColor, workdayDot.ComputedStyle!.BackgroundColor);
        Assert.NotEqual(restDot.ComputedStyle.BackgroundColor, workdayDot.ComputedStyle.BackgroundColor);

        // Selected holiday badge switches to high-contrast accent foreground styling
        Assert.NotEqual(selectedBadge.ComputedStyle!.Color, holidayBadge.ComputedStyle.Color);

        var clear = dark ? new Color(0.08f, 0.08f, 0.08f, 1f) : Color.White;
        using var bitmap = host.RenderBitmap(clear);
        Assert.True(ArcTestHost.CountNonColorPixels(bitmap, clear) > 500);
        Assert.Empty(host.Diagnostics);
    }
}
