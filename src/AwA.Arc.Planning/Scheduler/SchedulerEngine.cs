using System;
using System.Collections.Generic;
using System.Globalization;

namespace AwA.Arc.Planning;

/// <summary>
/// Pure, AOT-safe scheduling math for <see cref="Scheduler"/>:
/// RRULE recurrence expansion, overlap cluster packing, real-time resource/global conflict detection,
/// and single-vs-series recurrence mutation helpers.
/// </summary>
public static class SchedulerEngine
{
    /// <summary>
    /// Expands events intersecting [<paramref name="rangeStart"/>, <paramref name="rangeEnd"/>).
    /// A detached event takes precedence over a generated occurrence of the same series
    /// with identical start and end times.
    /// </summary>
    public static List<SchedulerEventOccurrence> ExpandOccurrences(
        IReadOnlyList<SchedulerEvent> events,
        DateTimeOffset rangeStart,
        DateTimeOffset rangeEnd)
    {
        var result = new List<SchedulerEventOccurrence>(events.Count);
        if (rangeEnd <= rangeStart) return result;
        HashSet<(string SeriesId, DateTimeOffset Start, DateTimeOffset End)>? overrides = null;
        for (int i = 0; i < events.Count; i++)
        {
            var ev = events[i];
            var duration = ev.End > ev.Start ? ev.End - ev.Start : TimeSpan.FromMinutes(30);
            if (ev.Recurrence is null)
            {
                if (ev.End > rangeStart && ev.Start < rangeEnd)
                {
                    var end = ev.Start + duration;
                    result.Add(new SchedulerEventOccurrence(
                        ev, ev.Id, ev.Start, end, false, ev.OriginalStart ?? ev.Start));
                    if (ev.SeriesId is { } seriesId && ev.OriginalStart.HasValue)
                    {
                        (overrides ??= []).Add((seriesId, ev.Start, end));
                    }
                }
                continue;
            }

            ExpandSeries(ev, ev.Recurrence, duration, rangeStart, rangeEnd, result);
        }

        // Month-end clamping can move a generated slot onto an override. Do not persist
        // an extra exception: moving the override away must reveal the slot again.
        if (overrides is { } occupied)
        {
            result.RemoveAll(o => o.IsRecurring && occupied.Contains((o.SourceEvent.Id, o.Start, o.End)));
        }

        result.Sort(static (a, b) =>
        {
            int cmp = a.Start.CompareTo(b.Start);
            if (cmp != 0) return cmp;
            cmp = b.End.CompareTo(a.End);
            return cmp != 0 ? cmp : string.Compare(a.OccurrenceId, b.OccurrenceId, StringComparison.Ordinal);
        });
        return result;
    }

    private static void ExpandSeries(
        SchedulerEvent ev,
        SchedulerRecurrenceRule rule,
        TimeSpan duration,
        DateTimeOffset rangeStart,
        DateTimeOffset rangeEnd,
        List<SchedulerEventOccurrence> output)
    {
        if (ev.Start >= rangeEnd || rule.Until < ev.Start || rule.Count <= 0) return;

        // Each start is a whole number of days from DTSTART at its original offset.
        // Keep starts strictly after rangeStart - duration, strictly before rangeEnd and at or before UNTIL.
        var elapsed = rangeStart - ev.Start - duration;
        int firstDay = elapsed < TimeSpan.Zero ? 0 : elapsed.Days + 1;
        int lastDay = (rangeEnd - ev.Start - TimeSpan.FromTicks(1)).Days;
        if (rule.Until is { } until) lastDay = Math.Min(lastDay, (until - ev.Start).Days);
        var origin = DateOnly.FromDateTime(ev.Start.Date);
        lastDay = Math.Min(lastDay, DateOnly.MaxValue.DayNumber - origin.DayNumber);
        if (firstDay > lastDay) return;

        int interval = Math.Max(1, rule.Interval);
        int maxCount = rule.Count ?? int.MaxValue;
        var exceptions = rule.Exceptions is { Count: > 0 } exc ? new HashSet<DateOnly>(exc) : null;

        void TryAdd(int day)
        {
            if (day < firstDay || day > lastDay || exceptions?.Contains(origin.AddDays(day)) == true) return;
            var start = ev.Start.AddDays(day);
            string occId = string.Concat(ev.Id, "@", start.UtcDateTime.ToString("yyyyMMdd'T'HHmmss'Z'", CultureInfo.InvariantCulture));
            output.Add(new SchedulerEventOccurrence(ev, occId, start, start + duration, true, start));
        }

        // Bound every loop by the requested dates. COUNT refers to the ordinal from DTSTART
        // before exclusions, even when whole periods are skipped to reach the window.
        switch (rule.Frequency)
        {
            case SchedulerRecurrenceFrequency.Daily:
            {
                for (int step = firstDay / interval; step <= lastDay / interval && step < maxCount; step++)
                {
                    TryAdd(step * interval);
                }
                break;
            }
            case SchedulerRecurrenceFrequency.Weekly:
            {
                var allowedDays = rule.ByDay is { Count: > 0 } bd ? bd : [ev.Start.DayOfWeek];
                int startDay = (int)ev.Start.DayOfWeek;
                Span<int> offsets = stackalloc int[7];
                int daysPerWeek = 0;
                int beforeStart = 0;
                for (int day = 0; day < 7; day++)
                {
                    if (!ContainsDay(allowedDays, (DayOfWeek)day)) continue;
                    offsets[daysPerWeek++] = day - startDay;
                    if (day < startDay) beforeStart++;
                }
                if (daysPerWeek == 0) return;

                // Weeks start on Sunday. The first week may omit days before DTSTART.
                long weekLength = 7L * interval;
                long firstWeek = (firstDay + startDay) / weekLength;
                long lastWeek = (lastDay + startDay) / weekLength;
                for (long week = firstWeek; week <= lastWeek; week++)
                {
                    long ordinal = week * daysPerWeek - beforeStart;
                    if (ordinal >= maxCount) break;
                    for (int i = 0; i < daysPerWeek && ordinal + i < maxCount; i++)
                    {
                        TryAdd((int)(week * weekLength) + offsets[i]);
                    }
                }
                break;
            }
            case SchedulerRecurrenceFrequency.Monthly:
            {
                int targetDay = Math.Clamp(rule.ByMonthDay ?? origin.Day, 1, 31);
                int firstValidStep = targetDay < origin.Day ? 1 : 0;
                int MonthsSinceStart(DateOnly date) => (date.Year - origin.Year) * 12 + date.Month - origin.Month;
                int firstStep = Math.Max(firstValidStep, MonthsSinceStart(origin.AddDays(firstDay)) / interval);
                int lastStep = MonthsSinceStart(origin.AddDays(lastDay)) / interval;
                for (int step = firstStep; step <= lastStep && step - firstValidStep < maxCount; step++)
                {
                    var month = origin.AddMonths(step * interval);
                    int day = Math.Min(targetDay, DateTime.DaysInMonth(month.Year, month.Month));
                    TryAdd(month.DayNumber - origin.DayNumber + day - month.Day);
                }
                break;
            }
            case SchedulerRecurrenceFrequency.Yearly:
            {
                int firstStep = (origin.AddDays(firstDay).Year - origin.Year) / interval;
                int lastStep = (origin.AddDays(lastDay).Year - origin.Year) / interval;
                for (int step = firstStep; step <= lastStep && step < maxCount; step++)
                {
                    TryAdd(origin.AddYears(step * interval).DayNumber - origin.DayNumber);
                }
                break;
            }
        }
    }

    private static bool ContainsDay(IReadOnlyList<DayOfWeek> days, DayOfWeek target)
    {
        for (int i = 0; i < days.Count; i++)
        {
            if (days[i] == target) return true;
        }
        return false;
    }

    /// <summary>
    /// Detects overlapping timed occurrences in real time (scoped per resource when resources are used,
    /// respecting each resource's <see cref="SchedulerResource.Capacity"/>), and annotates each occurrence.
    /// </summary>
    public static (List<SchedulerEventOccurrence> Annotated, List<SchedulerConflict> Conflicts) DetectConflicts(
        IReadOnlyList<SchedulerEventOccurrence> occurrences,
        IReadOnlyList<SchedulerResource>? resources = null)
    {
        var capacityByRes = new Dictionary<string, int>(StringComparer.Ordinal);
        if (resources is not null)
        {
            for (int i = 0; i < resources.Count; i++)
            {
                capacityByRes[resources[i].Id] = Math.Max(1, resources[i].Capacity);
            }
        }

        var conflicts = new List<SchedulerConflict>();
        var conflictCounts = new Dictionary<string, int>(StringComparer.Ordinal);

        // Group timed events by resource key (empty string for shared/unassigned lane)
        var byLane = new Dictionary<string, List<SchedulerEventOccurrence>>(StringComparer.Ordinal);
        for (int i = 0; i < occurrences.Count; i++)
        {
            var occ = occurrences[i];
            if (occ.SourceEvent.IsAllDay) continue;
            string lane = occ.SourceEvent.ResourceId ?? "";
            if (!byLane.TryGetValue(lane, out var list))
            {
                list = [];
                byLane[lane] = list;
            }
            list.Add(occ);
        }

        foreach (var kv in byLane)
        {
            int cap = kv.Key.Length > 0 && capacityByRes.TryGetValue(kv.Key, out int c) ? c : 1;
            var laneList = kv.Value;
            laneList.Sort(static (a, b) => a.Start.CompareTo(b.Start));

            for (int i = 0; i < laneList.Count; i++)
            {
                var a = laneList[i];
                int concurrent = 1;
                var overlapping = new List<SchedulerEventOccurrence>();
                for (int j = 0; j < laneList.Count; j++)
                {
                    if (i == j) continue;
                    var b = laneList[j];
                    if (b.Start < a.End && a.Start < b.End)
                    {
                        concurrent++;
                        if (j > i) overlapping.Add(b);
                    }
                }
                if (concurrent > cap)
                {
                    for (int k = 0; k < overlapping.Count; k++)
                    {
                        var b = overlapping[k];
                        var os = a.Start > b.Start ? a.Start : b.Start;
                        var oe = a.End < b.End ? a.End : b.End;
                        conflicts.Add(new SchedulerConflict(a.OccurrenceId, b.OccurrenceId, kv.Key.Length > 0 ? kv.Key : null, os, oe));
                        conflictCounts[a.OccurrenceId] = conflictCounts.GetValueOrDefault(a.OccurrenceId) + 1;
                        conflictCounts[b.OccurrenceId] = conflictCounts.GetValueOrDefault(b.OccurrenceId) + 1;
                    }
                }
            }
        }

        var annotated = new List<SchedulerEventOccurrence>(occurrences.Count);
        for (int i = 0; i < occurrences.Count; i++)
        {
            var occ = occurrences[i];
            int count = conflictCounts.GetValueOrDefault(occ.OccurrenceId);
            annotated.Add(count > 0 ? occ with { HasConflict = true, ConflictCount = count } : occ);
        }
        return (annotated, conflicts);
    }

    /// <summary>Packs overlapping occurrences into side-by-side column indices within each cluster.</summary>
    public static List<SchedulerClusterSlot> LayoutOverlapClusters(IReadOnlyList<SchedulerEventOccurrence> occurrences)
    {
        if (occurrences.Count == 0) return [];
        var sorted = new List<SchedulerEventOccurrence>(occurrences);
        sorted.Sort(static (a, b) =>
        {
            int cmp = a.Start.CompareTo(b.Start);
            return cmp != 0 ? cmp : b.End.CompareTo(a.End);
        });

        var result = new List<SchedulerClusterSlot>(sorted.Count);
        var cluster = new List<SchedulerEventOccurrence>();
        DateTimeOffset clusterEnd = DateTimeOffset.MinValue;

        void FlushCluster()
        {
            if (cluster.Count == 0) return;
            var colEnds = new List<DateTimeOffset>();
            var assigned = new int[cluster.Count];
            for (int i = 0; i < cluster.Count; i++)
            {
                var item = cluster[i];
                int placed = -1;
                for (int c = 0; c < colEnds.Count; c++)
                {
                    if (colEnds[c] <= item.Start)
                    {
                        colEnds[c] = item.End;
                        placed = c;
                        break;
                    }
                }
                if (placed < 0)
                {
                    placed = colEnds.Count;
                    colEnds.Add(item.End);
                }
                assigned[i] = placed;
            }
            int colCount = Math.Max(1, colEnds.Count);
            for (int i = 0; i < cluster.Count; i++)
            {
                result.Add(new SchedulerClusterSlot(cluster[i], assigned[i], colCount));
            }
            cluster.Clear();
        }

        for (int i = 0; i < sorted.Count; i++)
        {
            var occ = sorted[i];
            if (cluster.Count > 0 && occ.Start >= clusterEnd)
            {
                FlushCluster();
            }
            cluster.Add(occ);
            if (occ.End > clusterEnd) clusterEnd = occ.End;
        }
        FlushCluster();
        return result;
    }

    /// <summary>
    /// Applies a single-occurrence or series-wide edit to a recurring event list cleanly.
    /// For <see cref="SchedulerEditScope.Single"/>, adds the occurrence date to the master's
    /// <see cref="SchedulerRecurrenceRule.Exceptions"/> and inserts a detached override event.
    /// Moving a series shifts its exclusions and detached events together, retaining each override's
    /// own duration and resource.
    /// </summary>
    public static List<SchedulerEvent> ApplyOccurrenceEdit(
        IReadOnlyList<SchedulerEvent> events,
        SchedulerEventOccurrence occurrence,
        DateTimeOffset newStart,
        DateTimeOffset newEnd,
        string? newResourceId,
        SchedulerEditScope scope,
        string? detachedId = null)
    {
        var next = new List<SchedulerEvent>(events.Count + 1);
        var master = occurrence.SourceEvent;
        var deltaStart = newStart - occurrence.Start;
        var deltaEnd = newEnd - occurrence.End;

        if (!occurrence.IsRecurring || scope == SchedulerEditScope.Series)
        {
            var anchor = master.Recurrence is { Frequency: SchedulerRecurrenceFrequency.Monthly, ByMonthDay: not null }
                ? occurrence.Start : master.Start;
            var shifted = anchor + deltaStart;
            for (int i = 0; i < events.Count; i++)
            {
                var ev = events[i];
                if (string.Equals(ev.Id, master.Id, StringComparison.Ordinal))
                {
                    next.Add(ev with
                    {
                        Start = ev.Start + deltaStart,
                        End = ev.End + deltaEnd,
                        ResourceId = newResourceId,
                        Recurrence = ShiftRule(ev.Recurrence, anchor, shifted),
                    });
                }
                else if (occurrence.IsRecurring && ev.Recurrence is null &&
                         string.Equals(ev.SeriesId, master.Id, StringComparison.Ordinal))
                {
                    var shift = deltaStart;
                    if (shifted.Date != anchor.Date && ev.OriginalStart is { } original && master.Recurrence is { } series)
                    {
                        var date = ShiftDate(DateOnly.FromDateTime(original.Date), series.Frequency, anchor, shifted);
                        shift = date.ToDateTime(TimeOnly.FromTimeSpan(shifted.TimeOfDay)) - original.DateTime;
                    }
                    next.Add(ev with
                    {
                        OriginalStart = ev.OriginalStart + shift,
                        Start = ev.Start + shift,
                        End = ev.End + shift,
                    });
                }
                else
                {
                    next.Add(ev);
                }
            }
            return next;
        }

        // Single-instance override: add exception to master + insert detached instance
        var exDate = DateOnly.FromDateTime(occurrence.OriginalOccurrenceStart.Date);
        for (int i = 0; i < events.Count; i++)
        {
            var ev = events[i];
            if (string.Equals(ev.Id, master.Id, StringComparison.Ordinal) && ev.Recurrence is { } rule)
            {
                var excList = rule.Exceptions is not null ? new List<DateOnly>(rule.Exceptions) : new List<DateOnly>(1);
                if (!excList.Contains(exDate)) excList.Add(exDate);
                next.Add(ev with { Recurrence = rule with { Exceptions = excList } });
            }
            else
            {
                next.Add(ev);
            }
        }
        next.Add(master with
        {
            Id = detachedId ?? PlanningParts.NextId("sched-ex"),
            SeriesId = master.Id,
            OriginalStart = occurrence.OriginalOccurrenceStart,
            Start = newStart,
            End = newEnd,
            ResourceId = newResourceId,
            Recurrence = null,
        });
        return next;
    }

    private static DateOnly ShiftDate(DateOnly date, SchedulerRecurrenceFrequency frequency,
        DateTimeOffset anchor, DateTimeOffset shifted)
    {
        // Month ends and leap days may clamp differently after a move. Match the same calendar
        // period in the shifted series rather than applying a fixed day count to a clamped date.
        if (frequency == SchedulerRecurrenceFrequency.Monthly)
        {
            var month = date.AddMonths((shifted.Year - anchor.Year) * 12 + shifted.Month - anchor.Month);
            return new DateOnly(month.Year, month.Month, Math.Min(shifted.Day, DateTime.DaysInMonth(month.Year, month.Month)));
        }
        if (frequency == SchedulerRecurrenceFrequency.Yearly)
        {
            return DateOnly.FromDateTime(shifted.Date).AddYears(date.Year - anchor.Year);
        }
        return date.AddDays((shifted.Date - anchor.Date).Days);
    }

    private static SchedulerRecurrenceRule? ShiftRule(SchedulerRecurrenceRule? rule, DateTimeOffset anchor, DateTimeOffset shifted)
    {
        if (rule is null) return null;
        // A sub-day move can still cross midnight in the series' offset.
        int days = (shifted.Date - anchor.Date).Days;
        if (days == 0) return rule;

        if (rule.Exceptions is { Count: > 0 } exceptions)
        {
            var moved = new DateOnly[exceptions.Count];
            for (int i = 0; i < moved.Length; i++) moved[i] = ShiftDate(exceptions[i], rule.Frequency, anchor, shifted);
            rule = rule with { Exceptions = moved };
        }
        if (rule.Frequency == SchedulerRecurrenceFrequency.Weekly && rule.ByDay is { Count: > 0 } weekdays)
        {
            var moved = new DayOfWeek[weekdays.Count];
            for (int i = 0; i < moved.Length; i++)
            {
                moved[i] = (DayOfWeek)(((int)weekdays[i] + days % 7 + 7) % 7);
            }
            rule = rule with { ByDay = moved };
        }
        else if (rule.Frequency == SchedulerRecurrenceFrequency.Monthly && rule.ByMonthDay.HasValue)
        {
            rule = rule with { ByMonthDay = shifted.Day };
        }
        return rule;
    }

    /// <summary>Computes the visible date window for any <see cref="SchedulerView"/>.</summary>
    public static (DateTimeOffset Start, DateTimeOffset End, List<DateOnly> Days) ComputeVisibleRange(
        DateOnly anchor,
        SchedulerView view,
        DayOfWeek weekStart = DayOfWeek.Monday)
    {
        var days = new List<DateOnly>();
        DateOnly start;
        switch (view)
        {
            case SchedulerView.Day:
            case SchedulerView.ResourceTimeline:
                start = anchor;
                days.Add(anchor);
                break;
            case SchedulerView.WorkWeek:
                start = StartOfWeek(anchor, DayOfWeek.Monday);
                for (int i = 0; i < 5; i++) days.Add(start.AddDays(i));
                break;
            case SchedulerView.Week:
                start = StartOfWeek(anchor, weekStart);
                for (int i = 0; i < 7; i++) days.Add(start.AddDays(i));
                break;
            case SchedulerView.Month:
                var firstOfMonth = new DateOnly(anchor.Year, anchor.Month, 1);
                start = StartOfWeek(firstOfMonth, weekStart);
                for (int i = 0; i < 42; i++) days.Add(start.AddDays(i));
                break;
            case SchedulerView.Agenda:
            default:
                start = anchor;
                for (int i = 0; i < 14; i++) days.Add(start.AddDays(i));
                break;
        }

        var rs = new DateTimeOffset(days[0].ToDateTime(TimeOnly.MinValue), TimeSpan.Zero);
        var re = new DateTimeOffset(days[^1].AddDays(1).ToDateTime(TimeOnly.MinValue), TimeSpan.Zero);
        return (rs, re, days);
    }

    private static DateOnly StartOfWeek(DateOnly date, DayOfWeek weekStart)
    {
        int diff = ((int)date.DayOfWeek - (int)weekStart + 7) % 7;
        return date.AddDays(-diff);
    }
}
