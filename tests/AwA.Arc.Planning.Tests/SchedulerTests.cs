using AwAUI;

namespace AwA.Arc.Planning.Tests;

[Collection("PlanningTheme")]
public sealed class SchedulerTests
{
    private static readonly DateTimeOffset BaseMon = new(2026, 11, 2, 10, 0, 0, TimeSpan.Zero); // Monday

    [Theory]
    [InlineData(null)]
    [InlineData(5000)]
    public void DailyRecurrence_OldSeriesStillFillsVisibleWeek(int? count)
    {
        var start = new DateTimeOffset(2018, 1, 1, 9, 0, 0, TimeSpan.Zero);
        var ev = new SchedulerEvent("daily", "Daily", start, start.AddHours(1),
            Recurrence: new SchedulerRecurrenceRule(SchedulerRecurrenceFrequency.Daily, Count: count));
        var from = BaseMon.AddHours(-10);

        var occurrences = SchedulerEngine.ExpandOccurrences([ev], from, from.AddDays(7));

        Assert.Equal(Enumerable.Range(0, 7).Select(day => from.AddDays(day).AddHours(9)), occurrences.Select(o => o.Start));
    }

    [Fact]
    public void DailyRecurrence_SeeksPastOldOccurrencesButIncludesEventsSpanningWindowStart()
    {
        var start = BaseMon.AddDays(-5000).ToOffset(TimeSpan.FromHours(8));
        var rule = new SchedulerRecurrenceRule(SchedulerRecurrenceFrequency.Daily, Interval: 2,
            Count: 2503, Until: BaseMon.AddDays(4), Exceptions: [DateOnly.FromDateTime(BaseMon.Date)]);
        var ev = new SchedulerEvent("overnight", "Overnight", start, start.AddHours(52), Recurrence: rule);
        var from = BaseMon.AddHours(2);
        var through = BaseMon.AddDays(10);

        var occurrences = SchedulerEngine.ExpandOccurrences([ev], from, through);
        Assert.Equal([BaseMon.AddDays(-2), BaseMon.AddDays(2), BaseMon.AddDays(4)], occurrences.Select(o => o.Start));
        Assert.All(occurrences, o => Assert.Equal(start.Offset, o.Start.Offset));

        var limited = ev with { Recurrence = rule with { Until = null, Count = 2502 } };
        Assert.Equal([BaseMon.AddDays(2)], SchedulerEngine.ExpandOccurrences([limited], BaseMon.AddHours(4), through).Select(o => o.Start));
        var until = ev with { Recurrence = rule with { Count = null, Until = BaseMon.AddDays(4).AddTicks(-1) } };
        Assert.Equal([BaseMon.AddDays(2)], SchedulerEngine.ExpandOccurrences([until], BaseMon.AddHours(4), through).Select(o => o.Start));
    }

    [Fact]
    public void WeeklyRecurrence_SkippedWeeksCountDistinctDaysAndPartialFirstWeek()
    {
        // The first week starts on Wednesday and only contributes Wednesday and Friday.
        var start = BaseMon.AddDays(2);
        var rule = new SchedulerRecurrenceRule(SchedulerRecurrenceFrequency.Weekly, Interval: 2, Count: 6004,
            ByDay: [DayOfWeek.Friday, DayOfWeek.Monday, DayOfWeek.Wednesday, DayOfWeek.Friday]);
        var ev = new SchedulerEvent("weekly", "Weekly", start, start.AddHours(1), Recurrence: rule);
        var from = BaseMon.AddDays(2001 * 14);

        var occurrences = SchedulerEngine.ExpandOccurrences([ev], from, from.AddDays(20));

        // 2 + 2000 * 3 = 6002 starts already consumed. Only Monday and Wednesday remain.
        Assert.Equal([from, from.AddDays(2)], occurrences.Select(o => o.Start));
    }

    [Fact]
    public void MonthlyRecurrence_SkipsEarlierMonthDayAndClampsAfterLongInterval()
    {
        var start = new DateTimeOffset(1800, 1, 31, 9, 0, 0, TimeSpan.Zero);
        var ev = new SchedulerEvent("month", "Month", start, start.AddHours(1),
            Recurrence: new SchedulerRecurrenceRule(SchedulerRecurrenceFrequency.Monthly, Count: 2401, ByMonthDay: 30));
        var from = start.AddYears(200).AddDays(-2);

        var occurrences = SchedulerEngine.ExpandOccurrences([ev], from, from.AddMonths(3));

        Assert.Equal([from.AddDays(1), start.AddMonths(2401)], occurrences.Select(o => o.Start));
    }

    [Fact]
    public void YearlyRecurrence_SeeksToLeapAndNonLeapYearsAndHonorsCount()
    {
        var start = new DateTimeOffset(4, 2, 29, 9, 0, 0, TimeSpan.Zero);
        var ev = new SchedulerEvent("year", "Year", start, start.AddHours(1),
            Recurrence: new SchedulerRecurrenceRule(SchedulerRecurrenceFrequency.Yearly, Count: 2022));
        var from = start.AddYears(2020);

        var occurrences = SchedulerEngine.ExpandOccurrences([ev], from, from.AddYears(4));

        Assert.Equal([from, from.AddYears(1)], occurrences.Select(o => o.Start));
    }

    [Fact]
    public void DailyRecurrence_WideWindowHasNoLifetimeCapAndLargeIntervalsDoNotOverflow()
    {
        var ev = new SchedulerEvent("daily", "Daily", BaseMon, BaseMon.AddHours(1),
            Recurrence: new SchedulerRecurrenceRule(SchedulerRecurrenceFrequency.Daily, Count: 2001));
        Assert.Equal(2001, SchedulerEngine.ExpandOccurrences([ev], BaseMon, BaseMon.AddDays(2100)).Count);

        foreach (var frequency in Enum.GetValues<SchedulerRecurrenceFrequency>())
        {
            var sparse = ev with { Recurrence = new SchedulerRecurrenceRule(frequency, Interval: int.MaxValue) };
            Assert.Single(SchedulerEngine.ExpandOccurrences([sparse], BaseMon, BaseMon.AddYears(1)));
        }
    }

    [Fact]
    public void SeriesEdit_MovesExceptionAndDetachedOverrideTogether()
    {
        var ev = new SchedulerEvent("weekly", "Weekly", BaseMon, BaseMon.AddHours(1),
            Recurrence: new SchedulerRecurrenceRule(SchedulerRecurrenceFrequency.Weekly, Count: 5));
        var second = SchedulerEngine.ExpandOccurrences([ev], BaseMon, BaseMon.AddDays(30))[1];
        var edited = SchedulerEngine.ApplyOccurrenceEdit([ev], second, second.Start.AddDays(1), second.End.AddDays(1),
            "custom", SchedulerEditScope.Single, "override");
        var third = SchedulerEngine.ExpandOccurrences(edited, BaseMon, BaseMon.AddDays(30))[2];

        var moved = SchedulerEngine.ApplyOccurrenceEdit(edited, third, third.Start.AddDays(1), third.End.AddDays(1),
            null, SchedulerEditScope.Series);

        Assert.Equal([new DateOnly(2026, 11, 10)], moved[0].Recurrence!.Exceptions);
        Assert.Equal(BaseMon.AddDays(8), moved[1].OriginalStart);
        Assert.Equal(BaseMon.AddDays(9), moved[1].Start);
        Assert.Equal("custom", moved[1].ResourceId);
        var occurrences = SchedulerEngine.ExpandOccurrences(moved, BaseMon, BaseMon.AddDays(30));
        Assert.Equal(new[] { 1, 9, 15, 22, 29 }.Select(d => BaseMon.AddDays(d)), occurrences.Select(o => o.Start));
        Assert.Equal([new DateOnly(2026, 11, 9)], edited[0].Recurrence!.Exceptions);
    }

    [Fact]
    public void SeriesEdit_RemapsClampedMonthEndOverrideToItsActualOccurrence()
    {
        var jan31 = new DateTimeOffset(2026, 1, 31, 9, 0, 0, TimeSpan.Zero);
        var ev = new SchedulerEvent("monthly", "Monthly", jan31, jan31.AddHours(1),
            Recurrence: new SchedulerRecurrenceRule(SchedulerRecurrenceFrequency.Monthly, Count: 3, ByMonthDay: 31));
        var original = SchedulerEngine.ExpandOccurrences([ev], jan31, jan31.AddMonths(3));
        var feb28 = original[1];
        var edited = SchedulerEngine.ApplyOccurrenceEdit([ev], feb28, feb28.Start.AddHours(2), feb28.End.AddHours(2),
            null, SchedulerEditScope.Single, "override");
        var moved = SchedulerEngine.ApplyOccurrenceEdit(edited, original[0], ev.Start.AddDays(-1), ev.End.AddDays(-1),
            null, SchedulerEditScope.Series);

        // Both the 30th and 31st clamp to February 28. Keep the two-hour override on that date.
        var occurrences = SchedulerEngine.ExpandOccurrences(moved, jan31.AddDays(-1), jan31.AddMonths(3));
        Assert.Equal([jan31.AddDays(-1), feb28.Start.AddHours(2), jan31.AddMonths(2).AddDays(-1)], occurrences.Select(o => o.Start));
        Assert.Equal(feb28.Start, moved[1].OriginalStart);
    }

    [Fact]
    public void SeriesEdit_WhenMonthEndMoveCreatesACollision_TheDetachedEventWins()
    {
        var jan31 = new DateTimeOffset(2026, 1, 31, 9, 0, 0, TimeSpan.Zero);
        var ev = new SchedulerEvent("monthly", "Monthly", jan31, jan31.AddHours(1),
            Recurrence: new SchedulerRecurrenceRule(SchedulerRecurrenceFrequency.Monthly, Count: 3));
        var original = SchedulerEngine.ExpandOccurrences([ev], jan31, jan31.AddMonths(3));
        var mar30 = jan31.AddMonths(2).AddDays(-1);
        var edited = SchedulerEngine.ApplyOccurrenceEdit([ev], original[1], mar30, mar30.AddHours(1),
            "custom", SchedulerEditScope.Single, "override");

        // The February occurrence stays on the 28th while the regular March event moves onto the override.
        var moved = SchedulerEngine.ApplyOccurrenceEdit(edited, original[0], ev.Start.AddDays(-1), ev.End.AddDays(-1),
            null, SchedulerEditScope.Series);
        var unrelated = new SchedulerEvent("other", "Other", mar30, mar30.AddHours(1));
        var visible = SchedulerEngine.ExpandOccurrences([.. moved, unrelated], mar30, mar30.AddDays(1));

        Assert.Equal(["other", "override"], visible.Select(o => o.OccurrenceId));
        Assert.Equal("custom", visible[1].SourceEvent.ResourceId);
        // The generated slot is available again if the override is moved away.
        var later = moved[1] with { Start = mar30.AddHours(1), End = mar30.AddHours(2) };
        var separate = SchedulerEngine.ExpandOccurrences([moved[0], later], mar30, mar30.AddDays(1));
        Assert.Equal([mar30, later.Start], separate.Select(o => o.Start));
    }

    [Fact]
    public void SeriesEdit_CrossingMidnightShiftsExplicitWeekdaysAndExclusions()
    {
        var rule = new SchedulerRecurrenceRule(SchedulerRecurrenceFrequency.Weekly, Count: 4,
            ByDay: [DayOfWeek.Monday, DayOfWeek.Wednesday], Exceptions: [new DateOnly(2026, 11, 4)]);
        var ev = new SchedulerEvent("weekly", "Weekly", BaseMon, BaseMon.AddHours(1), Recurrence: rule);
        var first = SchedulerEngine.ExpandOccurrences([ev], BaseMon, BaseMon.AddDays(14))[0];
        var moved = SchedulerEngine.ApplyOccurrenceEdit([ev], first, first.Start.AddHours(15), first.End.AddHours(15),
            null, SchedulerEditScope.Series);

        Assert.Equal([DayOfWeek.Tuesday, DayOfWeek.Thursday], moved[0].Recurrence!.ByDay);
        Assert.Equal([new DateOnly(2026, 11, 5)], moved[0].Recurrence!.Exceptions);
        var occurrences = SchedulerEngine.ExpandOccurrences(moved, BaseMon, BaseMon.AddDays(14));
        Assert.Equal([3, 10, 12], occurrences.Select(o => o.Start.Day));
    }

    [Fact]
    public void RRule_ParseAndFormatRoundTripsAndExpandsWithExceptions()
    {
        var rule = SchedulerRecurrenceRule.ParseRRule("FREQ=WEEKLY;INTERVAL=1;BYDAY=MO,WE,FR;COUNT=5");
        Assert.NotNull(rule);
        Assert.Equal(SchedulerRecurrenceFrequency.Weekly, rule!.Frequency);
        Assert.Equal(5, rule.Count);
        Assert.Equal("FREQ=WEEKLY;COUNT=5;BYDAY=MO,WE,FR", rule.ToRRuleString());

        var withEx = rule with { Exceptions = [new DateOnly(2026, 11, 4)] }; // skip Wed Nov 4
        var ev = new SchedulerEvent("standup", "Standup", BaseMon, BaseMon.AddMinutes(30), Recurrence: withEx);
        var occs = SchedulerEngine.ExpandOccurrences([ev], BaseMon.AddDays(-1), BaseMon.AddDays(21));

        // 5 generated (Mon 2, Wed 4 [skipped], Fri 6, Mon 9, Wed 11) => 4 visible
        Assert.Equal(4, occs.Count);
        Assert.DoesNotContain(occs, o => DateOnly.FromDateTime(o.Start.Date) == new DateOnly(2026, 11, 4));
    }

    [Fact]
    public void MonthlyRecurrence_ClampsDay31ToEndOfFebruary()
    {
        var jan31 = new DateTimeOffset(2026, 1, 31, 9, 0, 0, TimeSpan.Zero);
        var ev = new SchedulerEvent("bill", "Billing", jan31, jan31.AddHours(1),
            Recurrence: new SchedulerRecurrenceRule(SchedulerRecurrenceFrequency.Monthly, Count: 3, ByMonthDay: 31));
        var occs = SchedulerEngine.ExpandOccurrences([ev], jan31.AddDays(-1), jan31.AddMonths(4));

        Assert.Equal(3, occs.Count);
        Assert.Equal(new DateOnly(2026, 1, 31), DateOnly.FromDateTime(occs[0].Start.Date));
        Assert.Equal(new DateOnly(2026, 2, 28), DateOnly.FromDateTime(occs[1].Start.Date));
        Assert.Equal(new DateOnly(2026, 3, 31), DateOnly.FromDateTime(occs[2].Start.Date));
    }

    [Fact]
    public void ConflictDetection_RespectsResourceCapacityAndClustersOverlaps()
    {
        var resources = new List<SchedulerResource>
        {
            new("room-a", "Room A", Capacity: 1),
            new("room-b", "Room B", Capacity: 2),
        };
        var events = new List<SchedulerEvent>
        {
            new("e1", "Sync 1", BaseMon, BaseMon.AddHours(2), ResourceId: "room-a"),
            new("e2", "Sync 2", BaseMon.AddMinutes(30), BaseMon.AddHours(2), ResourceId: "room-a"),
            new("e3", "All day", BaseMon, BaseMon.AddHours(8), IsAllDay: true, ResourceId: "room-a"),
            new("e4", "Pair 1", BaseMon, BaseMon.AddHours(1), ResourceId: "room-b"),
            new("e5", "Pair 2", BaseMon, BaseMon.AddHours(1), ResourceId: "room-b"),
        };

        var occs = SchedulerEngine.ExpandOccurrences(events, BaseMon.AddDays(-1), BaseMon.AddDays(1));
        var (annotated, conflicts) = SchedulerEngine.DetectConflicts(occs, resources);

        Assert.Single(conflicts);
        Assert.Equal("room-a", conflicts[0].ResourceId);
        Assert.True(annotated.First(o => o.SourceEvent.Id == "e1").HasConflict);
        Assert.True(annotated.First(o => o.SourceEvent.Id == "e2").HasConflict);
        Assert.False(annotated.First(o => o.SourceEvent.Id == "e4").HasConflict); // capacity 2!

        var roomACluster = SchedulerEngine.LayoutOverlapClusters(annotated.Where(o => o.SourceEvent.ResourceId == "room-a" && !o.SourceEvent.IsAllDay).ToList());
        Assert.Equal(2, roomACluster[0].ColumnCount);
        Assert.NotEqual(roomACluster[0].ColumnIndex, roomACluster[1].ColumnIndex);
    }

    [Fact]
    public void Scheduler_RendersAllSixViewsAndHandlesRecurringSingleVsSeriesEdit()
    {
        var resources = new List<SchedulerResource>
        {
            new("r1", "Atlas Room"),
            new("r2", "Orion Room"),
        };
        var events = new List<SchedulerEvent>
        {
            new("rec", "Weekly Review", BaseMon, BaseMon.AddHours(1), ResourceId: "r1",
                Recurrence: new SchedulerRecurrenceRule(SchedulerRecurrenceFrequency.Weekly, Count: 4)),
            new("ov", "Overlap Call", BaseMon.AddMinutes(30), BaseMon.AddMinutes(90), ResourceId: "r1"),
        };

        SchedulerEventChangeEvent? lastChange = null;
        var scheduler = new Scheduler
        {
            Events = events,
            Resources = resources,
            Date = new DateOnly(2026, 11, 2),
            View = SchedulerView.Week,
            Height = 460,
            OnEventChange = e => lastChange = e,
        };

        using var host = new PlanningHost(1024, 620);
        host.Mount(scheduler);
        Assert.True(scheduler.ConflictCount >= 1);

        foreach (var v in Enum.GetValues<SchedulerView>())
        {
            scheduler.SetView(v);
            using var bmp = host.RenderBitmap(Color.White);
            Assert.True(PlanningHost.CountNonColorPixels(bmp, Color.White) > 500, $"View {v} rendered blank.");
        }

        // Cross-resource single occurrence move on recurring event
        scheduler.SetView(SchedulerView.ResourceTimeline);
        host.Frame();
        var recOcc = scheduler.VisibleOccurrences.First(o => o.SourceEvent.Id == "rec");
        scheduler.RequestEventChange(recOcc, recOcc.Start.AddHours(2), recOcc.End.AddHours(2), "r2", scope: null);
        host.Frame();
        Assert.NotNull(host.FindBySlot("arc-scheduler-scope-prompt"));

        scheduler.CommitPendingScope(SchedulerEditScope.Single);
        host.Frame();
        Assert.NotNull(lastChange);
        Assert.Equal(SchedulerEditScope.Single, lastChange!.Scope);
        Assert.Equal("r2", lastChange.NewResourceId);
        // Conflict cleared because moved to Room Orion!
        Assert.Equal(0, scheduler.ConflictCount);
    }
}
