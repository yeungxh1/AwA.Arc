using System;
using AwAUI;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// Computed cell rectangles for a <see cref="ProviderStatus"/> row (and matching column header / skeleton rows).
/// Mirrors official <c>TKCode.Arc.ProviderStatusRowPanel</c> 1:1 across wide (1-line) and narrow (&lt; 560 px, 2-line) modes.
/// </summary>
internal readonly struct ProviderStatusRowCells
{
    public readonly Rect Mark;
    public readonly Rect Name;
    public readonly Rect Health;
    public readonly Rect Latency;
    public readonly Rect Bar;
    public readonly Rect Uptime;
    public readonly Rect Chevron;
    public readonly float TotalHeight;
    public readonly bool IsNarrow;

    public ProviderStatusRowCells(
        Rect mark,
        Rect name,
        Rect health,
        Rect latency,
        Rect bar,
        Rect uptime,
        Rect chevron,
        float totalHeight,
        bool isNarrow)
    {
        Mark = mark;
        Name = name;
        Health = health;
        Latency = latency;
        Bar = bar;
        Uptime = uptime;
        Chevron = chevron;
        TotalHeight = totalHeight;
        IsNarrow = isNarrow;
    }

    /// <summary>Returns the 7 cell rectangles in TKCode.Arc index order: Mark, Name, Health, Latency, Bar, Uptime, Chevron.</summary>
    public Rect[] ToArray() => [Mark, Name, Health, Latency, Bar, Uptime, Chevron];
}

/// <summary>
/// Pure geometry calculator for <see cref="ProviderStatus"/> rows, column header, and skeleton rows
/// (1:1 port of official <c>TKCode.Arc.ProviderStatusRowPanel</c>).
/// </summary>
internal static class ProviderStatusRowLayout
{
    /// <summary>Computes the 7 cell rectangles in row-local coordinates (including horizontal/vertical row padding).</summary>
    public static ProviderStatusRowCells Compute(float rowWidth, bool isNarrow, float? overrideHeight = null)
    {
        float w = float.IsFinite(rowWidth) && rowWidth > 0f ? rowWidth : 640f;
        return isNarrow ? ComputeNarrow(w) : ComputeWide(w, overrideHeight ?? ProviderStatusTokens.RowHeight);
    }

    // The cloud dashboard reserves the right-hand columns as a group. Keep the row,
    // column labels and the separate interactive history surface on identical coordinates.
    internal static ProviderStatusRowCells Dashboard(float width, bool narrow, float height = 56f)
    {
        float w = float.IsFinite(width) && width > 0f ? width : 599f;
        if (narrow)
        {
            float leftWidth = MathF.Max(8f, w - 126f);
            return new(
                new Rect(20f, 12f, 16f, 20f), new Rect(48f, 12f, leftWidth, 20f),
                new Rect(48f, 34f, leftWidth, 20f), new Rect(w - 75f, 34f, 55f, 20f),
                new Rect(48f, 62f, leftWidth, 24f), new Rect(w - 75f, 62f, 55f, 24f),
                new Rect(w - 36f, 12f, 16f, 20f), 96f, true);
        }
        float nameWidth = Math.Clamp(w - 540f, 46f, 244f);
        float statusX = 60f + nameWidth;
        float historyX = statusX + 192f;
        return new(
            new Rect(20f, 0f, 16f, height),
            new Rect(48f, 0f, nameWidth, height),
            new Rect(statusX, 0f, 104f, height),
            new Rect(statusX + 116f, 0f, 64f, height),
            new Rect(historyX, (height - 28f) * .5f, MathF.Max(8f, w - 112f - historyX), 28f),
            new Rect(w - 100f, 0f, 52f, height),
            new Rect(w - 36f, 0f, 16f, height),
            height, false);
    }

    /// <summary>Wide single-line layout (all 7 cells reserved so changing values never shift neighbors).</summary>
    public static ProviderStatusRowCells ComputeWide(float rowWidth, float rowHeight)
    {
        float padL = ProviderStatusTokens.RowPadLeft;
        float padR = ProviderStatusTokens.RowPadRight;
        float innerW = MathF.Max(0f, rowWidth - padL - padR);

        float markW = ProviderStatusTokens.MarkSize;
        float markGap = ProviderStatusTokens.MarkGap;
        float statusW = ProviderStatusTokens.StatusColumnWidth;
        float latencyW = ProviderStatusTokens.LatencyColumnWidth;
        float uptimeW = ProviderStatusTokens.UptimeColumnWidth;
        float chevronW = ProviderStatusTokens.ChevronColumnWidth;
        float gap = ProviderStatusTokens.ColumnGap;

        float free = MathF.Max(0f, innerW - markW - markGap - statusW - latencyW - uptimeW - chevronW - 5f * gap);
        float nameW = MathF.Min(free, Math.Clamp(free * ProviderStatusTokens.NameShare, ProviderStatusTokens.NameMinWidth, ProviderStatusTokens.NameMaxWidth));
        float barW = MathF.Max(0f, free - nameW);

        float x = padL;
        var mark = new Rect(x, 0f, markW, rowHeight);
        x += markW + markGap;
        var name = new Rect(x, 0f, nameW, rowHeight);
        x += nameW + gap;
        var health = new Rect(x, 0f, statusW, rowHeight);
        x += statusW + gap;
        var latency = new Rect(x, 0f, latencyW, rowHeight);
        x += latencyW + gap;
        float barH = ProviderStatusTokens.TickHeight + 2f * ProviderStatusTokens.TickLift;
        float barY = (rowHeight - barH) * 0.5f;
        var bar = new Rect(x, barY, barW, barH);
        x += barW + gap;
        var uptime = new Rect(x, 0f, uptimeW, rowHeight);
        x += uptimeW + gap;
        var chevron = new Rect(x, 0f, chevronW, rowHeight);

        return new ProviderStatusRowCells(mark, name, health, latency, bar, uptime, chevron, rowHeight, isNarrow: false);
    }

    /// <summary>Narrow two-line layout (&lt; 560 px): line 1 = mark, name+latency, health, chevron; line 2 = bar + uptime.</summary>
    public static ProviderStatusRowCells ComputeNarrow(float rowWidth)
    {
        float padL = ProviderStatusTokens.NarrowRowPadLeft;
        float padT = ProviderStatusTokens.NarrowRowPadTop;
        float padR = ProviderStatusTokens.NarrowRowPadRight;
        float padB = ProviderStatusTokens.NarrowRowPadBottom;
        float innerW = MathF.Max(0f, rowWidth - padL - padR);

        float markW = ProviderStatusTokens.MarkSize;
        float markGap = ProviderStatusTokens.MarkGap;
        float gap = ProviderStatusTokens.ColumnGap;
        float chevronW = ProviderStatusTokens.ChevronColumnWidth;
        float uptimeW = ProviderStatusTokens.UptimeColumnWidth;
        float healthW = MathF.Min(ProviderStatusTokens.StatusColumnWidth, MathF.Max(84f, innerW * 0.28f));

        float nameW = MathF.Max(0f, innerW - markW - markGap - healthW - gap - chevronW - gap);
        float nameH = ProviderStatusTokens.NameLineHeight;
        float latencyH = ProviderStatusTokens.DetailLineHeight;
        float line1 = MathF.Max(nameH + latencyH, 24f);

        float nameX = padL + markW + markGap;
        float stackTop = padT + (line1 - nameH - latencyH) * 0.5f;
        float chevronX = padL + innerW - chevronW;

        var mark = new Rect(padL, padT, markW, line1);
        var name = new Rect(nameX, stackTop, nameW, nameH);
        var latency = new Rect(nameX, stackTop + nameH, nameW, latencyH);
        var chevron = new Rect(chevronX, padT, chevronW, line1);
        var health = new Rect(chevronX - gap - healthW, padT, healthW, line1);

        float line2Top = padT + line1 + ProviderStatusTokens.NarrowLineGap;
        float barH = ProviderStatusTokens.NarrowTickHeight + 2f * ProviderStatusTokens.TickLift;
        float uptimeRight = chevronX - gap;
        float barW = MathF.Max(0f, (uptimeRight - padL) - uptimeW - gap);

        var bar = new Rect(padL, line2Top, barW, barH);
        var uptime = new Rect(uptimeRight - uptimeW, line2Top, uptimeW, barH);
        float totalH = line2Top + barH + padB;

        return new ProviderStatusRowCells(mark, name, health, latency, bar, uptime, chevron, totalH, isNarrow: true);
    }
}
