using System;
using System.Collections.Generic;
using System.Globalization;

namespace AwA.Arc.Planning;

/// <summary>
/// Pure, AOT-safe scheduling engine for <see cref="GanttChart"/>:
/// WBS tree flattening with rollups, CPM critical path analysis with cycle detection,
/// zoom scale math, and viewport row/column virtualization bounds.
/// </summary>
public static class GanttEngine
{
    /// <summary>Horizontal pixel density per elapsed hour for each <see cref="GanttZoomLevel"/>.</summary>
    public static double PixelsPerHour(GanttZoomLevel zoom) => zoom switch
    {
        GanttZoomLevel.Hour => 44.0,
        GanttZoomLevel.Day => 40.0 / 24.0,
        GanttZoomLevel.Week => 16.0 / 24.0,
        GanttZoomLevel.Month => 5.0 / 24.0,
        GanttZoomLevel.Quarter => 2.0 / 24.0,
        _ => 16.0 / 24.0,
    };

    /// <summary>Nominal time-axis column width in hours for virtualization and header tick generation.</summary>
    public static double ColumnStepHours(GanttZoomLevel zoom) => zoom switch
    {
        GanttZoomLevel.Hour => 1.0,
        GanttZoomLevel.Day => 24.0,
        GanttZoomLevel.Week => 24.0 * 7.0,
        GanttZoomLevel.Month => 24.0 * 30.0,
        GanttZoomLevel.Quarter => 24.0 * 91.0,
        _ => 24.0 * 7.0,
    };

    /// <summary>Projects a timestamp to world X pixels relative to <paramref name="origin"/>.</summary>
    public static double TimeToX(DateTimeOffset instant, DateTimeOffset origin, GanttZoomLevel zoom)
        => (instant - origin).TotalHours * PixelsPerHour(zoom);

    /// <summary>Inverse-projects world X pixels back to a timestamp relative to <paramref name="origin"/>.</summary>
    public static DateTimeOffset XToTime(double x, DateTimeOffset origin, GanttZoomLevel zoom)
        => origin + TimeSpan.FromHours(x / Math.Max(0.001, PixelsPerHour(zoom)));

    /// <summary>Computes the visible row slice with overscan for true row virtualization.</summary>
    public static GanttRowRange ComputeVisibleRowRange(int totalRows, double scrollY, double viewportHeight, double rowHeight, int overscan = 3)
    {
        if (totalRows <= 0 || rowHeight <= 0 || viewportHeight <= 0)
        {
            return new GanttRowRange(0, 0);
        }
        int first = Math.Max(0, (int)Math.Floor(scrollY / rowHeight) - overscan);
        int last = Math.Min(totalRows, (int)Math.Ceiling((scrollY + viewportHeight) / rowHeight) + overscan);
        return new GanttRowRange(first, Math.Max(first, last));
    }

    /// <summary>Computes the visible timeline column/tick slice with overscan for true column virtualization.</summary>
    public static GanttColumnRange ComputeVisibleColumnRange(
        DateTimeOffset origin,
        double totalWidthPx,
        double scrollX,
        double viewportWidth,
        GanttZoomLevel zoom,
        int overscan = 2)
    {
        double colWidth = Math.Max(1.0, ColumnStepHours(zoom) * PixelsPerHour(zoom));
        int totalCols = Math.Max(1, (int)Math.Ceiling(totalWidthPx / colWidth));
        if (viewportWidth <= 0) return new GanttColumnRange(0, 0, origin);
        int first = Math.Max(0, (int)Math.Floor(scrollX / colWidth) - overscan);
        int last = Math.Min(totalCols, (int)Math.Ceiling((scrollX + viewportWidth) / colWidth) + overscan);
        return new GanttColumnRange(first, Math.Max(first, last), origin);
    }

    /// <summary>Returns true when adding edge <paramref name="fromId"/> -&gt; <paramref name="toId"/> would create a cycle.</summary>
    public static bool WouldCreateCycle(IReadOnlyList<GanttDependency> dependencies, string fromId, string toId)
    {
        if (string.Equals(fromId, toId, StringComparison.Ordinal)) return true;

        var adj = new Dictionary<string, List<string>>(StringComparer.Ordinal);
        for (int i = 0; i < dependencies.Count; i++)
        {
            var d = dependencies[i];
            if (!adj.TryGetValue(d.FromTaskId, out var list))
            {
                list = [];
                adj[d.FromTaskId] = list;
            }
            list.Add(d.ToTaskId);
        }

        // BFS from toId to see if fromId is reachable
        var visited = new HashSet<string>(StringComparer.Ordinal) { toId };
        var queue = new Queue<string>();
        queue.Enqueue(toId);
        while (queue.Count > 0)
        {
            var cur = queue.Dequeue();
            if (!adj.TryGetValue(cur, out var nexts)) continue;
            for (int i = 0; i < nexts.Count; i++)
            {
                var nxt = nexts[i];
                if (string.Equals(nxt, fromId, StringComparison.Ordinal)) return true;
                if (visited.Add(nxt)) queue.Enqueue(nxt);
            }
        }
        return false;
    }

    /// <summary>
    /// Computes CPM Earliest Start/Finish, Latest Start/Finish, Total Float, and Critical Path
    /// respecting dependency types (FS, SS, FF, SF), lags, and optional working calendars.
    /// </summary>
    public static GanttCriticalPathResult ComputeCriticalPath(
        IReadOnlyList<GanttTask> tasks,
        IReadOnlyList<GanttDependency> dependencies,
        GanttWorkingCalendar? calendar = null)
    {
        var cal = calendar ?? GanttWorkingCalendar.Default;
        var taskById = new Dictionary<string, GanttTask>(tasks.Count, StringComparer.Ordinal);
        for (int i = 0; i < tasks.Count; i++)
        {
            taskById[tasks[i].Id] = tasks[i];
        }

        var parentIds = new HashSet<string>(StringComparer.Ordinal);
        for (int i = 0; i < tasks.Count; i++)
        {
            if (tasks[i].ParentId is { Length: > 0 } pid && taskById.ContainsKey(pid))
            {
                parentIds.Add(pid);
            }
        }

        // Filter valid dependencies between existing tasks (non-self)
        var outgoing = new Dictionary<string, List<GanttDependency>>(tasks.Count, StringComparer.Ordinal);
        var incoming = new Dictionary<string, List<GanttDependency>>(tasks.Count, StringComparer.Ordinal);
        var indegree = new Dictionary<string, int>(tasks.Count, StringComparer.Ordinal);
        for (int i = 0; i < tasks.Count; i++)
        {
            indegree[tasks[i].Id] = 0;
        }

        var validDeps = new List<GanttDependency>(dependencies.Count);
        for (int i = 0; i < dependencies.Count; i++)
        {
            var dep = dependencies[i];
            if (!taskById.ContainsKey(dep.FromTaskId) || !taskById.ContainsKey(dep.ToTaskId)) continue;
            if (string.Equals(dep.FromTaskId, dep.ToTaskId, StringComparison.Ordinal)) continue;
            validDeps.Add(dep);

            if (!outgoing.TryGetValue(dep.FromTaskId, out var outList))
            {
                outList = [];
                outgoing[dep.FromTaskId] = outList;
            }
            outList.Add(dep);

            if (!incoming.TryGetValue(dep.ToTaskId, out var inList))
            {
                inList = [];
                incoming[dep.ToTaskId] = inList;
            }
            inList.Add(dep);
            indegree[dep.ToTaskId]++;
        }

        // Kahn topological sort
        var queue = new Queue<string>();
        foreach (var kv in indegree)
        {
            if (kv.Value == 0) queue.Enqueue(kv.Key);
        }

        var topo = new List<string>(tasks.Count);
        while (queue.Count > 0)
        {
            var id = queue.Dequeue();
            topo.Add(id);
            if (!outgoing.TryGetValue(id, out var outs)) continue;
            for (int i = 0; i < outs.Count; i++)
            {
                var to = outs[i].ToTaskId;
                indegree[to]--;
                if (indegree[to] == 0) queue.Enqueue(to);
            }
        }

        bool hasCycle = topo.Count < tasks.Count;
        var cycleIds = new List<string>();
        if (hasCycle)
        {
            var inTopo = new HashSet<string>(topo, StringComparer.Ordinal);
            for (int i = 0; i < tasks.Count; i++)
            {
                if (!inTopo.Contains(tasks[i].Id)) cycleIds.Add(tasks[i].Id);
            }
        }

        var es = new Dictionary<string, DateTimeOffset>(tasks.Count, StringComparer.Ordinal);
        var ef = new Dictionary<string, DateTimeOffset>(tasks.Count, StringComparer.Ordinal);
        var ls = new Dictionary<string, DateTimeOffset>(tasks.Count, StringComparer.Ordinal);
        var lf = new Dictionary<string, DateTimeOffset>(tasks.Count, StringComparer.Ordinal);
        var totalFloat = new Dictionary<string, TimeSpan>(tasks.Count, StringComparer.Ordinal);
        var criticalTasks = new HashSet<string>(StringComparer.Ordinal);
        var criticalDeps = new HashSet<string>(StringComparer.Ordinal);

        if (tasks.Count == 0 || hasCycle)
        {
            return new GanttCriticalPathResult(
                criticalTasks, criticalDeps, totalFloat, es, ef, ls, lf, hasCycle, cycleIds, TimeSpan.Zero);
        }

        // Working-duration cache per task (leaf tasks drive CPM; summary tasks follow min/max)
        var dur = new Dictionary<string, TimeSpan>(tasks.Count, StringComparer.Ordinal);
        DateTimeOffset projectOrigin = DateTimeOffset.MaxValue;
        for (int i = 0; i < tasks.Count; i++)
        {
            var t = tasks[i];
            if (t.Start < projectOrigin) projectOrigin = t.Start;
            dur[t.Id] = t.IsMilestone ? TimeSpan.Zero : cal.EffectiveDuration(t.Start, t.End);
        }

        // Forward pass
        for (int i = 0; i < topo.Count; i++)
        {
            var id = topo[i];
            var t = taskById[id];
            var earliestStart = t.Start;
            var d = dur[id];

            if (incoming.TryGetValue(id, out var ins))
            {
                for (int j = 0; j < ins.Count; j++)
                {
                    var dep = ins[j];
                    var pEs = es[dep.FromTaskId];
                    var pEf = ef[dep.FromTaskId];
                    DateTimeOffset reqStart = dep.Type switch
                    {
                        GanttDependencyType.StartToStart => cal.AddWorkingDuration(pEs, dep.Lag),
                        GanttDependencyType.FinishToFinish => cal.AddWorkingDuration(cal.AddWorkingDuration(pEf, dep.Lag), -d),
                        GanttDependencyType.StartToFinish => cal.AddWorkingDuration(cal.AddWorkingDuration(pEs, dep.Lag), -d),
                        _ => cal.AddWorkingDuration(pEf, dep.Lag),
                    };
                    if (reqStart > earliestStart) earliestStart = reqStart;
                }
            }

            if (!t.IsMilestone && !parentIds.Contains(id) && !t.IsSummary)
            {
                earliestStart = cal.SnapToWorkingTime(earliestStart, forward: true);
            }

            es[id] = earliestStart;
            ef[id] = d <= TimeSpan.Zero ? earliestStart : cal.AddWorkingDuration(earliestStart, d);
        }

        DateTimeOffset projectFinish = DateTimeOffset.MinValue;
        for (int i = 0; i < tasks.Count; i++)
        {
            var f = ef[tasks[i].Id];
            if (f > projectFinish) projectFinish = f;
        }

        // Backward pass
        for (int i = topo.Count - 1; i >= 0; i--)
        {
            var id = topo[i];
            var d = dur[id];
            var latestFinish = projectFinish;

            if (outgoing.TryGetValue(id, out var outs))
            {
                for (int j = 0; j < outs.Count; j++)
                {
                    var dep = outs[j];
                    var sLs = ls[dep.ToTaskId];
                    var sLf = lf[dep.ToTaskId];
                    DateTimeOffset reqFinish = dep.Type switch
                    {
                        GanttDependencyType.StartToStart => cal.AddWorkingDuration(cal.AddWorkingDuration(sLs, -dep.Lag), d),
                        GanttDependencyType.FinishToFinish => cal.AddWorkingDuration(sLf, -dep.Lag),
                        GanttDependencyType.StartToFinish => cal.AddWorkingDuration(cal.AddWorkingDuration(sLf, -dep.Lag), d),
                        _ => cal.AddWorkingDuration(sLs, -dep.Lag),
                    };
                    if (reqFinish < latestFinish) latestFinish = reqFinish;
                }
            }

            if (d > TimeSpan.Zero && !parentIds.Contains(id) && !taskById[id].IsSummary)
            {
                latestFinish = cal.SnapToWorkingTime(latestFinish, forward: false);
            }
            lf[id] = latestFinish;
            ls[id] = d <= TimeSpan.Zero ? latestFinish : cal.AddWorkingDuration(latestFinish, -d);
        }

        var epsilon = TimeSpan.FromMinutes(1);
        for (int i = 0; i < tasks.Count; i++)
        {
            var id = tasks[i].Id;
            var flt = ls[id] >= es[id]
                ? cal.EffectiveDuration(es[id], ls[id])
                : -cal.EffectiveDuration(ls[id], es[id]);
            totalFloat[id] = flt;
            if (flt <= epsilon)
            {
                criticalTasks.Add(id);
            }
        }

        for (int i = 0; i < validDeps.Count; i++)
        {
            var dep = validDeps[i];
            if (!criticalTasks.Contains(dep.FromTaskId) || !criticalTasks.Contains(dep.ToTaskId)) continue;
            DateTimeOffset driven = dep.Type switch
            {
                GanttDependencyType.StartToStart => cal.AddWorkingDuration(es[dep.FromTaskId], dep.Lag),
                GanttDependencyType.FinishToFinish => cal.AddWorkingDuration(ef[dep.FromTaskId], dep.Lag),
                GanttDependencyType.StartToFinish => cal.AddWorkingDuration(es[dep.FromTaskId], dep.Lag),
                _ => cal.AddWorkingDuration(ef[dep.FromTaskId], dep.Lag),
            };
            DateTimeOffset target = dep.Type is GanttDependencyType.FinishToFinish or GanttDependencyType.StartToFinish
                ? ef[dep.ToTaskId]
                : es[dep.ToTaskId];
            // A predecessor can finish at closing time and drive a successor at the next opening.
            var gap = driven <= target
                ? cal.EffectiveDuration(driven, target)
                : cal.EffectiveDuration(target, driven);
            if (gap <= epsilon)
            {
                criticalDeps.Add(dep.Id);
            }
        }

        var projDuration = projectFinish > projectOrigin ? cal.EffectiveDuration(projectOrigin, projectFinish) : TimeSpan.Zero;
        return new GanttCriticalPathResult(
            criticalTasks, criticalDeps, totalFloat, es, ef, ls, lf, false, cycleIds, projDuration);
    }

    /// <summary>
    /// Flattens a multi-level WBS hierarchy into visible rows with automatic WBS codes,
    /// summary date/progress rollups, and critical path flags.
    /// </summary>
    public static List<GanttRow> BuildRows(
        IReadOnlyList<GanttTask> tasks,
        IReadOnlySet<string> collapsedIds,
        GanttCriticalPathResult? cpm = null)
    {
        var taskById = new Dictionary<string, GanttTask>(tasks.Count, StringComparer.Ordinal);
        var childrenByParent = new Dictionary<string, List<GanttTask>>(StringComparer.Ordinal);
        var roots = new List<GanttTask>();

        for (int i = 0; i < tasks.Count; i++)
        {
            taskById[tasks[i].Id] = tasks[i];
        }
        for (int i = 0; i < tasks.Count; i++)
        {
            var t = tasks[i];
            if (t.ParentId is { Length: > 0 } pid && !string.Equals(pid, t.Id, StringComparison.Ordinal) && taskById.ContainsKey(pid))
            {
                if (!childrenByParent.TryGetValue(pid, out var list))
                {
                    list = [];
                    childrenByParent[pid] = list;
                }
                list.Add(t);
            }
            else
            {
                roots.Add(t);
            }
        }

        // Compute summary rollups bottom-up with cycle guard
        var rollups = new Dictionary<string, (DateTimeOffset Start, DateTimeOffset End, double Progress)>(tasks.Count, StringComparer.Ordinal);
        var visiting = new HashSet<string>(StringComparer.Ordinal);

        (DateTimeOffset Start, DateTimeOffset End, double Progress) Rollup(GanttTask t)
        {
            if (rollups.TryGetValue(t.Id, out var cached)) return cached;
            if (!visiting.Add(t.Id)) return (t.Start, t.End, Math.Clamp(t.Progress, 0.0, 1.0));

            (DateTimeOffset Start, DateTimeOffset End, double Progress) res;
            if (childrenByParent.TryGetValue(t.Id, out var kids) && kids.Count > 0)
            {
                var minS = DateTimeOffset.MaxValue;
                var maxE = DateTimeOffset.MinValue;
                double wSum = 0;
                double wTotal = 0;
                for (int i = 0; i < kids.Count; i++)
                {
                    var r = Rollup(kids[i]);
                    if (r.Start < minS) minS = r.Start;
                    if (r.End > maxE) maxE = r.End;
                    double w = Math.Max(0.25, (r.End - r.Start).TotalHours);
                    wSum += r.Progress * w;
                    wTotal += w;
                }
                res = (minS, maxE >= minS ? maxE : minS, wTotal > 0 ? wSum / wTotal : 0.0);
            }
            else
            {
                res = (t.Start, t.IsMilestone ? t.Start : (t.End >= t.Start ? t.End : t.Start), Math.Clamp(t.Progress, 0.0, 1.0));
            }
            visiting.Remove(t.Id);
            rollups[t.Id] = res;
            return res;
        }

        var rows = new List<GanttRow>(tasks.Count);
        var emitted = new HashSet<string>(StringComparer.Ordinal);

        void Emit(GanttTask t, int depth, string wbs)
        {
            if (!emitted.Add(t.Id)) return;
            bool hasKids = childrenByParent.TryGetValue(t.Id, out var kids) && kids.Count > 0;
            bool collapsed = hasKids && (collapsedIds.Contains(t.Id) || t.Collapsed);
            var roll = Rollup(t);
            bool isCrit = cpm?.CriticalTaskIds.Contains(t.Id) ?? false;
            var flt = cpm is not null && cpm.TotalFloat.TryGetValue(t.Id, out var f) ? f : TimeSpan.Zero;
            rows.Add(new GanttRow(
                t,
                depth,
                string.IsNullOrEmpty(t.WbsCode) ? wbs : t.WbsCode!,
                hasKids,
                collapsed,
                roll.Start,
                roll.End,
                roll.Progress,
                isCrit,
                flt));

            if (hasKids && !collapsed)
            {
                for (int i = 0; i < kids!.Count; i++)
                {
                    Emit(kids[i], depth + 1, string.Concat(wbs, ".", (i + 1).ToString(CultureInfo.InvariantCulture)));
                }
            }
        }

        for (int i = 0; i < roots.Count; i++)
        {
            Emit(roots[i], 0, (i + 1).ToString(CultureInfo.InvariantCulture));
        }

        return rows;
    }

    /// <summary>Computes timeline start and end bounds encompassing all tasks, baseline bars, and <paramref name="today"/>.</summary>
    public static (DateTimeOffset Start, DateTimeOffset End) ComputeTimelineBounds(
        IReadOnlyList<GanttTask> tasks,
        DateTimeOffset today,
        GanttZoomLevel zoom)
    {
        var pad = zoom switch
        {
            GanttZoomLevel.Hour => TimeSpan.FromHours(12),
            GanttZoomLevel.Day => TimeSpan.FromDays(5),
            GanttZoomLevel.Week => TimeSpan.FromDays(14),
            GanttZoomLevel.Month => TimeSpan.FromDays(45),
            GanttZoomLevel.Quarter => TimeSpan.FromDays(90),
            _ => TimeSpan.FromDays(14),
        };

        var min = today;
        var max = today;
        for (int i = 0; i < tasks.Count; i++)
        {
            var t = tasks[i];
            if (t.Start < min) min = t.Start;
            if (t.End > max) max = t.End;
            if (t.BaselineStart is { } bs && bs < min) min = bs;
            if (t.BaselineEnd is { } be && be > max) max = be;
        }
        var alignedMin = new DateTimeOffset(min.Date.AddTicks(-(min.Date.Ticks % TimeSpan.TicksPerDay)), min.Offset) - pad;
        var alignedMax = new DateTimeOffset(max.Date.AddTicks(-(max.Date.Ticks % TimeSpan.TicksPerDay)), max.Offset) + pad;
        if (alignedMax <= alignedMin) alignedMax = alignedMin + pad * 2;
        return (alignedMin, alignedMax);
    }
}
