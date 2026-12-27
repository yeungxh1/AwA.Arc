using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using AwA.Arc;
using AwA.Arc.Gallery.Catalog;
using AwAUI;
using AwAUI.Platform;
using AwAUI.UI;
using Xunit.Abstractions;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Tests.Fidelity;

[Collection("ArcTheme")]
public sealed partial class TableFidelityTests(ITestOutputHelper output)
{
    private static readonly TableColumn[] s_columns =
    [
        new("Name", "name"),
        new("Version", "version"),
        new("Budget", "budget", AlignRight: true),
        new("Notes", "notes", Sortable: false),
    ];

    private static readonly TableRow[] s_rows =
    [
        Row("r1", "Charlie", "v10", "$42,000", "Core"),
        Row("r2", "Alice", "v2", "$9,500", "UI"),
        Row("r3", "Bob", "v1", "", "Backend"),
        Row("r4", "Diana", "v20", "$120,000", "Infra"),
    ];

    private static TableRow Row(string id, string name, string version, string budget, string notes, bool disabled = false)
        => new(
            id,
            new Dictionary<string, string>(StringComparer.Ordinal)
            {
                ["name"] = name,
                ["version"] = version,
                ["budget"] = budget,
                ["notes"] = notes,
            },
            Disabled: disabled);

    [Fact]
    public void TableTokens_GeometryConstants_AndCachedOklchPalette_MatchOfficialSpec()
    {
        // Official TKCode.Arc TableToken geometry constants
        Assert.Equal(44.0, TableTokens.HeaderHeight);
        Assert.Equal(52.0, TableTokens.RowHeight);
        Assert.Equal(36.0, TableTokens.CompactRowHeight);
        Assert.Equal(34.0, TableTokens.CompactHeaderHeight);
        Assert.Equal(16.0, TableTokens.CellInlinePadding);
        Assert.Equal(12.0, TableTokens.CompactCellInlinePadding);
        Assert.Equal(44.0, TableTokens.SelectColumnWidth);
        Assert.Equal(36.0, TableTokens.CompactSelectColumnWidth);
        Assert.Equal(120.0, TableTokens.EmptyRowHeight);
        Assert.Equal(44.0, TableTokens.FooterHeight);
        Assert.Equal(560.0, TableTokens.MinTableWidth);
        Assert.Equal(620.0, TableTokens.CompactBreakpoint);

        // Cached OKLCH palette (c5af74c8 theme-switch cascade elimination)
        var lightTokens = ArcDesignTokens.Compute(ArcThemeState.Default with { Appearance = ArcAppearance.Light });
        var darkTokens = ArcDesignTokens.Compute(ArcThemeState.Default with { Appearance = ArcAppearance.Dark });

        var lightPal1 = TableTokens.ResolvePalette(lightTokens);
        var lightPal2 = TableTokens.ResolvePalette(lightTokens);
        Assert.Same(lightPal1, lightPal2);
        Assert.False(lightPal1.IsDark);

        var darkPal = TableTokens.ResolvePalette(darkTokens);
        Assert.True(darkPal.IsDark);
        Assert.NotEqual(lightPal1.SurfaceCss, darkPal.SurfaceCss);
        Assert.NotEqual(lightPal1.StripeBaseCss, darkPal.StripeBaseCss);
        Assert.NotEqual(lightPal1.SelectedBaseCss, darkPal.SelectedBaseCss);
    }

    [Fact]
    public void TableValues_NaturalSorting_NumericParsing_AndEmptyLastInBothDirections()
    {
        // Natural ordering: "v2" < "v10" < "v20"
        Assert.True(TableValues.CompareNatural("v2", "v10") < 0);
        Assert.True(TableValues.CompareNatural("v10", "v20") < 0);
        Assert.True(TableValues.CompareNatural("item 02", "item 10") < 0);

        // Currency & percent numeric parsing
        Assert.True(TableValues.TryParseNumeric("$42,000", out double d1));
        Assert.Equal(42000.0, d1);
        Assert.True(TableValues.TryParseNumeric("-12.5%", out double d2));
        Assert.Equal(-12.5, d2);
        Assert.True(TableValues.Compare("$9,500", "$42,000") < 0);

        // Empty values stay at the bottom in BOTH Ascending and Descending
        Assert.True(TableValues.CompareForSort("", "$9,500", 0, 1, descending: false) > 0);
        Assert.True(TableValues.CompareForSort("", "$9,500", 0, 1, descending: true) > 0);
        Assert.True(TableValues.CompareForSort("$9,500", "", 0, 1, descending: false) < 0);
        Assert.True(TableValues.CompareForSort("$9,500", "", 0, 1, descending: true) < 0);
    }

    [Fact]
    public void Table_TriStateSorting_NaturalNumericOrder_AndEmptyLast()
    {
        using var host = new ArcTestHost(width: 720f, height: 480f);
        Table? table = null;
        string? lastSortKey = null;
        TableSortDirection lastSortDir = TableSortDirection.None;

        host.Mount(new Div
        {
            Class = "p-4 w-[700px]",
            Children =
            [
                new Table
                {
                    Columns = s_columns,
                    Rows = s_rows,
                    SortChanged = (k, d) => { lastSortKey = k; lastSortDir = d; },
                    OnReady = t => table = t,
                },
            ],
        });

        Assert.NotNull(table);
        var headers = host.FindBySlot("arc-table-header")!.Children;
        Assert.Equal(4, headers.Count);

        // Click Version column -> natural Asc: v1 (Bob), v2 (Alice), v10 (Charlie), v20 (Diana)
        host.Click(headers[1]);
        Assert.Equal("version", lastSortKey);
        Assert.Equal(TableSortDirection.Ascending, lastSortDir);
        var rows = host.FindAllBySlot("arc-table-row");
        Assert.Contains("Bob", rows[0].TextContent, StringComparison.Ordinal);
        Assert.Contains("Alice", rows[1].TextContent, StringComparison.Ordinal);
        Assert.Contains("Charlie", rows[2].TextContent, StringComparison.Ordinal);
        Assert.Contains("Diana", rows[3].TextContent, StringComparison.Ordinal);

        // Click Budget column -> numeric Asc with empty last: $9,500, $42,000, $120,000, "" (Bob)
        host.Click(host.FindBySlot("arc-table-header")!.Children[2]);
        rows = host.FindAllBySlot("arc-table-row");
        Assert.Contains("Alice", rows[0].TextContent, StringComparison.Ordinal);
        Assert.Contains("Charlie", rows[1].TextContent, StringComparison.Ordinal);
        Assert.Contains("Diana", rows[2].TextContent, StringComparison.Ordinal);
        Assert.Contains("Bob", rows[3].TextContent, StringComparison.Ordinal);

        // Second click on Budget -> numeric Desc with empty STILL last: $120,000, $42,000, $9,500, "" (Bob)
        host.Click(host.FindBySlot("arc-table-header")!.Children[2]);
        Assert.Equal(TableSortDirection.Descending, lastSortDir);
        rows = host.FindAllBySlot("arc-table-row");
        Assert.Contains("Diana", rows[0].TextContent, StringComparison.Ordinal);
        Assert.Contains("Charlie", rows[1].TextContent, StringComparison.Ordinal);
        Assert.Contains("Alice", rows[2].TextContent, StringComparison.Ordinal);
        Assert.Contains("Bob", rows[3].TextContent, StringComparison.Ordinal);

        // Third click on Budget (IsSortClearable = true) -> clears sort back to original order
        host.Click(host.FindBySlot("arc-table-header")!.Children[2]);
        Assert.Null(lastSortKey);
        Assert.Equal(TableSortDirection.None, lastSortDir);
        rows = host.FindAllBySlot("arc-table-row");
        Assert.Contains("Charlie", rows[0].TextContent, StringComparison.Ordinal);
    }

    [Fact]
    public void Table_MultiSelect_SelectAllIndeterminate_ClearFooter_AndEscape()
    {
        using var host = new ArcTestHost(width: 720f, height: 520f);
        Table? table = null;
        IReadOnlyList<string> selected = Array.Empty<string>();

        host.Mount(new Div
        {
            Class = "p-4 w-[700px]",
            Children =
            [
                new Table
                {
                    Columns = s_columns,
                    Rows = s_rows,
                    Selectable = true,
                    ItemNameOne = "project",
                    ItemNameOther = "projects",
                    SelectedIdsChanged = ids => selected = ids,
                    OnReady = t => table = t,
                },
            ],
        });

        Assert.NotNull(table);
        var selectAll = host.FindBySlot("arc-table-select-all")!;
        Assert.Equal("false", selectAll.GetAttribute("aria-checked"));
        Assert.Contains("4 projects", host.FindBySlot("arc-table-footer")!.TextContent, StringComparison.Ordinal);

        // Select row 0 -> Indeterminate header checkbox + "1 selected" + Clear selection button
        var rows = host.FindAllBySlot("arc-table-row");
        host.Click(rows[0]);
        Assert.Single(selected);
        Assert.Equal("r1", selected[0]);
        Assert.Equal("mixed", host.FindBySlot("arc-table-select-all")!.GetAttribute("aria-checked"));
        Assert.Contains("1 selected", host.FindBySlot("arc-table-footer")!.TextContent, StringComparison.Ordinal);
        Assert.NotNull(host.FindBySlot("arc-table-clear-selection"));

        // Click Select All -> all 4 selected
        host.Click(host.FindBySlot("arc-table-select-all")!);
        Assert.Equal(4, selected.Count);
        Assert.Equal("true", host.FindBySlot("arc-table-select-all")!.GetAttribute("aria-checked"));
        Assert.Contains("4 selected", host.FindBySlot("arc-table-footer")!.TextContent, StringComparison.Ordinal);

        // Click Clear selection button -> 0 selected
        host.Click(host.FindBySlot("arc-table-clear-selection")!);
        Assert.Empty(selected);
        Assert.Equal("false", host.FindBySlot("arc-table-select-all")!.GetAttribute("aria-checked"));
        Assert.Null(host.FindBySlot("arc-table-clear-selection"));

        // Select row 0, then Shift+Space on row 2 -> range selects r1, r2, r3
        var grid = host.FindBySlot("arc-table")!;
        host.Click(host.FindAllBySlot("arc-table-row")[0]);
        Assert.Single(selected);
        host.KeyDown(grid, PhysicalKey.ArrowDown, "ArrowDown");
        host.KeyDown(grid, PhysicalKey.ArrowDown, "ArrowDown");
        host.KeyDown(grid, PhysicalKey.Space, " ", KeyModifiers.Shift);
        Assert.Equal(3, selected.Count);

        // Escape clears selection
        host.KeyDown(grid, PhysicalKey.Escape, "Escape");
        Assert.Empty(selected);
    }

    [Fact]
    public void Table_EnterOnEmbeddedButton_DoesNotActivateAnotherRow()
    {
        using var host = new ArcTestHost();
        var clicks = 0;
        var button = new AwAUI.UI.Button { OnClick = _ => clicks++, Children = ["Edit"] };
        button.Attributes["data-slot"] = "inline-action";
        string? activatedId = null;
        host.Mount(new Table
        {
            Columns = s_columns,
            Rows = [s_rows[0], s_rows[1] with { CellNodes = new Dictionary<string, Node> { ["notes"] = button } }],
            OnRowActivated = (row, _) => activatedId = row.Id,
        });

        var action = host.FindBySlot("inline-action");
        Assert.NotNull(action);
        host.KeyDown(action, PhysicalKey.Enter, "Enter");
        Assert.Null(activatedId);
        Assert.Equal(1, clicks);
    }

    [Fact]
    public void Table_VirtualFillHeight_CoversResizedBodyWithoutScrolling_AndSettles()
    {
        using var host = new ArcTestHost(width: 800f, height: 400f);
        var table = new Table
        {
            Columns = s_columns,
            Rows = Enumerable.Range(0, 500).Select(i => Row($"r{i}", "Name", "", "", "")).ToArray(),
            Density = TableDensity.Compact,
            FillHeight = true,
            OverscanRows = 0,
        };
        host.Mount(table);
        host.Layout(800f, 1100f);
        var body = host.FindBySlot("arc-table-body")!;
        Assert.True(body.BoundingRect.Height > 900);
        Assert.True(table.VisibleRowCount * TableTokens.CompactRowHeight >= body.BoundingRect.Height,
            $"Only {table.VisibleRowCount} rows for {body.BoundingRect.Height}px body");
        host.Layout(800f, 400f);
        Assert.InRange(table.VisibleRowCount, 9, 12);
        int builds = table.BuildCount;
        host.Frame();
        Assert.Equal(builds, table.BuildCount);
    }

    [Fact]
    public void Table_KeyboardEnd_RevealsLastRowInNonVirtualFillHeightBody()
    {
        using var host = new ArcTestHost(width: 800f, height: 400f);
        host.Mount(new Table
        {
            Columns = s_columns,
            Rows = Enumerable.Range(0, 30).Select(i => Row($"r{i}", "Name", "", "", "")).ToArray(),
            FillHeight = true,
            Virtualize = false,
        });
        host.KeyDown(host.FindBySlot("arc-table"), PhysicalKey.End, "End");
        host.AdvanceClock(500);
        var body = host.FindBySlot("arc-table-body")!.GetBoundingClientRect();
        var last = host.FindAllBySlot("arc-table-row").Last();
        Assert.Equal("true", last.GetAttribute("data-focused"));
        Assert.InRange(last.GetBoundingClientRect().Bottom, body.Y, body.Bottom + 1f);
    }

    [Fact]
    public void Table_FullKeyboardNavigation_ArrowsHomeEndPageAndEnterActivate()
    {
        using var host = new ArcTestHost(width: 720f, height: 520f);
        Table? table = null;
        string? activatedId = null;

        host.Mount(new Div
        {
            Class = "p-4 w-[700px]",
            Children =
            [
                new Table
                {
                    Columns = s_columns,
                    Rows = s_rows,
                    OnRowActivated = (row, _) => activatedId = row.Id,
                    OnReady = t => table = t,
                },
            ],
        });

        Assert.NotNull(table);
        var grid = host.FindBySlot("arc-table")!;

        host.KeyDown(grid, PhysicalKey.ArrowDown, "ArrowDown");
        Assert.Equal(0, table!.FocusedDisplayIndex);

        host.KeyDown(grid, PhysicalKey.ArrowDown, "ArrowDown");
        Assert.Equal(1, table.FocusedDisplayIndex);

        host.KeyDown(grid, PhysicalKey.End, "End");
        Assert.Equal(3, table.FocusedDisplayIndex);

        host.KeyDown(grid, PhysicalKey.ArrowUp, "ArrowUp");
        Assert.Equal(2, table.FocusedDisplayIndex);

        host.KeyDown(grid, PhysicalKey.Home, "Home");
        Assert.Equal(0, table.FocusedDisplayIndex);

        host.KeyDown(grid, PhysicalKey.PageDown, "PageDown");
        Assert.Equal(3, table.FocusedDisplayIndex);

        host.KeyDown(grid, PhysicalKey.PageUp, "PageUp");
        Assert.Equal(0, table.FocusedDisplayIndex);

        host.KeyDown(grid, PhysicalKey.Enter, "Enter");
        Assert.Equal("r1", activatedId);
        Assert.False(table.HasActiveAnimationTimer);
    }

    [Fact]
    public void Table_EmptyLoadingSkeleton_Density_Bordered_Footer_AndMotionCompliance()
    {
        using var host = new ArcTestHost(width: 720f, height: 520f);
        var isLoading = new State<bool>(true);
        var rowsState = new State<IReadOnlyList<TableRow>>(Array.Empty<TableRow>());

        host.Mount(() => new Table
        {
            Columns = s_columns,
            Rows = rowsState.Value,
            IsLoading = isLoading.Value,
            Density = TableDensity.Compact,
            Bordered = true,
            Striped = true,
            EmptyText = "Nothing matched.",
            Footer = new UIText("Page 1 of 4"),
            MotionLevelOverride = ArcMotionLevel.Off,
        });

        // Empty + Loading -> skeleton placeholder rows
        var root = host.FindBySlot("arc-table")!;
        Assert.Equal("compact", root.GetAttribute("data-density"));
        Assert.Equal("off", root.GetAttribute("data-motion"));
        Assert.Equal("true", root.GetAttribute("aria-busy"));
        Assert.NotNull(host.FindBySlot("arc-table-loading"));
        Assert.Contains("Page 1 of 4", host.FindBySlot("arc-table-footer")!.TextContent, StringComparison.Ordinal);

        // Stop loading with 0 rows -> Empty state
        isLoading.Value = false;
        host.Frame();
        Assert.NotNull(host.FindBySlot("arc-table-empty"));
        Assert.Contains("Nothing matched.", host.FindBySlot("arc-table-empty")!.TextContent, StringComparison.Ordinal);

        // Populate rows + Loading -> Loading veil over rows
        rowsState.Value = s_rows;
        isLoading.Value = true;
        host.Frame();
        Assert.Equal(4, host.FindAllBySlot("arc-table-row").Count);
        Assert.NotNull(host.FindBySlot("arc-table-loading"));
    }

    [Fact]
    public void Table_5000Rows_Virtualization_BuildsOnlyTheVisibleRows_OnMountAndScroll()
    {
        const int RowCount = 5000;
        var cols = new TableColumn[]
        {
            new("ID", "id", Width: "90px", IsNumeric: true),
            new("Name", "name"),
            new("Score", "score", AlignRight: true, Width: "100px", IsNumeric: true),
        };
        var bigRows = new TableRow[RowCount];
        for (int i = 0; i < RowCount; i++)
        {
            bigRows[i] = new TableRow(
                FormattableString.Invariant($"row-{i}"),
                new Dictionary<string, string>(StringComparer.Ordinal)
                {
                    ["id"] = (i + 1).ToString(CultureInfo.InvariantCulture),
                    ["name"] = FormattableString.Invariant($"Record #{i + 1}"),
                    ["score"] = ((i * 73) % 10000).ToString(CultureInfo.InvariantCulture),
                });
        }

        using var host = new ArcTestHost(width: 720f, height: 520f);
        Table? table = null;

        // Mount a small table first so one-time initialization is not counted below
        host.Mount(new Table { Columns = cols, Rows = bigRows.Take(5).ToArray() });

        // Work is checked by counts and allocations, not by elapsed time, which depends on how busy the machine is.
        // A mount allocates about 1.4 MB and a jump about 0.8 MB; building all 5,000 rows takes about 130 MB.
        long beforeMount = GC.GetAllocatedBytesForCurrentThread();
        host.Mount(new Div
        {
            Class = "w-[700px]",
            Children =
            [
                new Table
                {
                    Columns = cols,
                    Rows = bigRows,
                    MaxHeight = 360,
                    Density = TableDensity.Compact,
                    Selectable = true,
                    Striped = true,
                    OnReady = t => table = t,
                },
            ],
        });
        long mountBytes = GC.GetAllocatedBytesForCurrentThread() - beforeMount;

        Assert.NotNull(table);
        Assert.True(table!.IsVirtualized);
        Assert.Equal(RowCount, table.TotalRowCount);

        // Only a small viewport slice (~22 rows) is materialized instead of 5,000!
        var renderedRows = host.FindAllBySlot("arc-table-row");
        Assert.InRange(renderedRows.Count, 8, 40);
        Assert.Equal(renderedRows.Count, table.VisibleRowCount);
        Assert.Equal(1, table.BuildCount);
        Assert.True(mountBytes < 4_000_000, $"Expected the mount to build only the visible rows, but it allocated {mountBytes:N0} bytes");

        // Sub-row scroll that stays within the same visible window triggers ZERO rebuilds
        int buildsBeforeSubScroll = table.BuildCount;
        table.SetScrollOffset(5.0);
        host.Frame();
        Assert.Equal(buildsBeforeSubScroll, table.BuildCount);

        // Large scroll jump to row ~2,500 rebuilds once and materializes only the new slice
        long beforeJump = GC.GetAllocatedBytesForCurrentThread();
        table.SetScrollOffset(2500 * TableTokens.CompactRowHeight);
        host.Frame();
        long jumpBytes = GC.GetAllocatedBytesForCurrentThread() - beforeJump;

        Assert.Equal(buildsBeforeSubScroll + 1, table.BuildCount);
        Assert.True(table.VisibleStartIndex >= 2490 && table.VisibleStartIndex <= 2500,
            $"Expected visible window near 2500, got [{table.VisibleStartIndex}, {table.VisibleEndIndex})");
        var midRows = host.FindAllBySlot("arc-table-row");
        Assert.InRange(midRows.Count, 8, 40);
        Assert.Contains(midRows, r => r.TextContent.Contains("Record #2501", StringComparison.Ordinal));
        Assert.NotNull(host.FindBySlot("arc-table-spacer-top"));
        Assert.NotNull(host.FindBySlot("arc-table-spacer-bottom"));
        Assert.True(jumpBytes < 1_600_000, $"Expected the jump to build only the visible rows, but it allocated {jumpBytes:N0} bytes");
        Assert.False(table.HasActiveAnimationTimer);
        output.WriteLine($"[Table 5,000-row Virtualization] mount={mountBytes:N0} bytes, materialized={renderedRows.Count}/{RowCount} DOM rows, jumpTo2500={jumpBytes:N0} bytes");
    }

    [Fact]
    public void TableDemo_IsRegisteredAndRendersCleanly()
    {
        var entry = GalleryCatalog.AllComponents.Single(c => c.Slug == "table");
        var spec = ComponentDemoRegistry.Get(entry);
        Assert.NotNull(spec);
        Assert.True(spec.Examples.Count >= 2);
        Assert.NotNull(spec.Examples[0].Playground);

        using var host = new ArcTestHost(width: 900f, height: 640f);
        host.Mount(spec.Examples[0].CreatePreview(new ToastStore()));
        var tableEl = host.FindBySlot("arc-table");
        Assert.NotNull(tableEl);
        Assert.True(host.FindAllBySlot("arc-table-row").Count >= 4);
    }

    [Fact]
    public void Table_SortFlipAnimation_GlidesSmoothlyWithZeroRebuilds_AndSettlesCleanly()
    {
        using var host = new ArcTestHost(width: 720f, height: 480f);
        Table? table = null;

        host.Mount(new Div
        {
            Class = "p-4 w-[680px]",
            Children =
            [
                new Table
                {
                    Columns = s_columns,
                    Rows = s_rows,
                    MotionLevelOverride = ArcMotionLevel.Full,
                    OnReady = t => table = t,
                },
            ],
        });

        Assert.NotNull(table);
        Assert.False(table!.HasActiveAnimationTimer);
        Assert.Equal(0.0, table.GetRowFlipOffset("r1"));

        // Click Name header to sort ascending: r2 (Alice), r3 (Bob), r1 (Charlie), r4 (Diana)
        var headers = host.FindBySlot("arc-table-header")!.Children;
        host.Click(headers[0]);

        // FLIP animation must be active immediately with non-zero initial translateY displacement
        Assert.True(table.HasActiveAnimationTimer);
        double initialOffsetR1 = table.GetRowFlipOffset("r1");
        double initialOffsetR2 = table.GetRowFlipOffset("r2");
        Assert.True(initialOffsetR1 < -50.0, $"Expected r1 moving down to start with negative FLIP offset, got {initialOffsetR1:F2}");
        Assert.True(initialOffsetR2 > 20.0, $"Expected r2 moving up to start with positive FLIP offset, got {initialOffsetR2:F2}");

        int buildsAfterSort = table.BuildCount;

        // Advance mid-flight (160ms) -> offsets decay monotonically with ZERO VDOM rebuilds
        for (int i = 0; i < 10; i++)
        {
            host.AdvanceClock(16.0);
        }
        double midOffsetR1 = table.GetRowFlipOffset("r1");
        Assert.True(Math.Abs(midOffsetR1) < Math.Abs(initialOffsetR1), $"Expected FLIP offset to decay toward 0, initial={initialOffsetR1:F2}, mid={midOffsetR1:F2}");
        Assert.Equal(buildsAfterSort, table.BuildCount);

        // Advance until settled (~800ms total) -> offsets reach 0 and timer stops (0 idle timers)
        for (int i = 0; i < 50; i++)
        {
            host.AdvanceClock(16.0);
        }
        Assert.False(table.HasActiveAnimationTimer);
        Assert.Equal(0.0, table.GetRowFlipOffset("r1"));
        Assert.Equal(0.0, table.GetRowFlipOffset("r2"));
        Assert.Equal(buildsAfterSort, table.BuildCount);
    }

    [Fact]
    public void Issue57_ClassicScrollbarAxisLock_FillHeight_AndColumnMinWidthSync()
    {
        using var host = new ArcTestHost(width: 720f, height: 360f);
        var wideCols = new[]
        {
            new TableColumn("Name", "name", Width: "320px", Resizable: true),
            new TableColumn("Amount", "amount", Width: "320px", Resizable: true),
            new TableColumn("Role", "role", Width: "240px", Resizable: true),
        };

        host.Mount(new Div
        {
            Style = "width: 600px; height: 300px;",
            Class = "flex flex-col",
            Children =
            [
                new Table
                {
                    Columns = wideCols,
                    Rows = s_rows,
                    FillHeight = true,
                    Class = "flex-1 min-h-0",
                },
            ],
        });

        var scroller = host.FindBySlot("arc-table-scroller")!;
        var body = host.FindBySlot("arc-table-body")!;
        var innerWrapper = scroller.Children[0];

        // Orthogonal axes explicitly locked to prevent duplicate Classic scrollbars
        string scrollerClass = scroller.GetAttribute("class") ?? "";
        string bodyClass = body.GetAttribute("class") ?? "";
        string innerClass = innerWrapper.GetAttribute("class") ?? "";
        Assert.Contains("overflow-x-auto", scrollerClass, StringComparison.Ordinal);
        Assert.Contains("overflow-y-hidden", scrollerClass, StringComparison.Ordinal);
        Assert.Contains("overflow-x-hidden", bodyClass, StringComparison.Ordinal);
        Assert.Contains("overflow-y-auto", bodyClass, StringComparison.Ordinal);

        // FillHeight flex chain
        Assert.Contains("flex-1", scrollerClass, StringComparison.Ordinal);
        Assert.Contains("min-h-0", scrollerClass, StringComparison.Ordinal);
        Assert.Contains("flex-1", innerClass, StringComparison.Ordinal);
        Assert.Contains("min-h-0", innerClass, StringComparison.Ordinal);
        Assert.Contains("flex-1", bodyClass, StringComparison.Ordinal);
        Assert.Contains("min-h-0", bodyClass, StringComparison.Ordinal);
        Assert.DoesNotContain("height:", body.GetAttribute("style") ?? "", StringComparison.Ordinal);

        // Inner wrapper min-width synced to explicit column widths + vertical scrollbar gutter (320+320+240+12 = 892px)
        string innerStyle = innerWrapper.GetAttribute("style") ?? "";
        Assert.Contains("min-width: 892px;", innerStyle, StringComparison.Ordinal);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void Issue58_TranslucentSortedTint_DoubleClickActivation_AndExternalSort()
    {
        var palette = TableTokens.ResolvePalette(ArcThemeManager.Tokens);
        string overlayCss = TableTokens.SortedCellOverlayCss(palette);
        // Must be #rrggbbaa (9 chars) with low alpha rather than opaque 7-char #rrggbb
        Assert.Equal(9, overlayCss.Length);
        Assert.StartsWith("#", overlayCss, StringComparison.Ordinal);

        // Custom Comparer can implement NULLS FIRST
        static int NullsFirst(string a, string b)
        {
            bool ea = string.IsNullOrEmpty(a);
            bool eb = string.IsNullOrEmpty(b);
            if (ea != eb) return ea ? -1 : 1;
            return StringComparer.Ordinal.Compare(a, b);
        }
        Assert.True(TableValues.CompareForSort("", "Alpha", 0, 1, descending: false, customComparer: NullsFirst) < 0);

        using var host = new ArcTestHost(width: 720f, height: 480f);
        string? activatedId = null;
        int activatedSourceIdx = -1;
        int buttonClicks = 0;

        var rows = new TableRow[]
        {
            new("r-empty", new Dictionary<string, string>(StringComparer.Ordinal) { ["name"] = "", ["score"] = "0" }),
            new("r-zebra", new Dictionary<string, string>(StringComparer.Ordinal) { ["name"] = "Zebra", ["score"] = "10" },
                CellNodes: new Dictionary<string, Node>(StringComparer.Ordinal)
                {
                    ["score"] = new AwAUI.UI.Button
                    {
                        Class = "px-2 py-1",
                        OnClick = _ => buttonClicks++,
                        Children = [new AwAUI.UI.Text("Action")],
                    },
                }),
            new("r-alpha", new Dictionary<string, string>(StringComparer.Ordinal) { ["name"] = "Alpha", ["score"] = "20" }),
        };

        host.Mount(new Div
        {
            Class = "p-4 w-[680px]",
            Children =
            [
                new Table
                {
                    Columns =
                    [
                        new TableColumn("Name", "name"),
                        new TableColumn("Score", "score", IsNumeric: true),
                    ],
                    Rows = rows,
                    Selectable = true,
                    SortKey = "name",
                    SortDirection = TableSortDirection.Ascending,
                    ExternalSort = true,
                    OnRowActivated = (row, idx) =>
                    {
                        activatedId = row.Id;
                        activatedSourceIdx = idx;
                    },
                },
            ],
        });

        // ExternalSort keeps caller order (empty row remains first) while still marking sorted header & cells
        var renderedRows = host.FindAllBySlot("arc-table-row");
        Assert.Equal(["r-empty", "r-zebra", "r-alpha"], renderedRows.Select(r => r.GetAttribute("data-row-id") ?? "").ToArray());

        var sortedCell = renderedRows[0].Children.First(e => e.GetAttribute("data-sorted") == "true");
        Assert.Contains(overlayCss, sortedCell.GetAttribute("style") ?? "", StringComparison.Ordinal);

        // Double-clicking a row checkbox does NOT trigger OnRowActivated
        var firstCheckbox = host.FindAllBySlot("arc-table-checkbox").First();
        var chkCenter = firstCheckbox.GetBoundingClientRect().Center;
        host.ClickAt(chkCenter);
        host.ClickAt(chkCenter);
        Assert.Null(activatedId);

        // Double-clicking an interactive button inside CellNodes does NOT trigger OnRowActivated
        var actionBtn = host.FindAll(e => e.Tag == "button" && e.TextContent == "Action").First();
        var btnCenter = actionBtn.GetBoundingClientRect().Center;
        host.ClickAt(btnCenter);
        host.ClickAt(btnCenter);
        Assert.True(buttonClicks >= 1);
        Assert.Null(activatedId);

        // Double-clicking a non-interactive cell on the third row activates it
        var thirdRowNameCell = renderedRows[2].Children.First(c => c.GetAttribute("data-col-key") == "name");
        var cellCenter = thirdRowNameCell.GetBoundingClientRect().Center;
        host.ClickAt(cellCenter);
        host.ClickAt(cellCenter);
        Assert.Equal("r-alpha", activatedId);
        Assert.Equal(2, activatedSourceIdx);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void Table_NarrowContainer_PreservesReadableColumnWidthsWithoutCollapsing()
    {
        var entry = GalleryCatalog.AllComponents.Single(c => c.Slug == "table");
        Assert.Equal("sortable-data-table", entry.ArcSlug);

        using var host = new ArcTestHost(width: 440f, height: 520f);
        var spec = ComponentDemoRegistry.Get(entry);
        host.Mount(new Div
        {
            Class = "flex w-[420px] items-center justify-center p-4",
            Children = [spec.Examples[0].CreatePreview(new ToastStore())],
        });

        var header = host.FindBySlot("arc-table-header");
        Assert.NotNull(header);
        // Primary Project column must stay wide (>= 120px) inside the horizontal scroller rather than collapsing to "..."
        var projectHeader = header!.Children[1]; // index 0 is Select-All checkbox
        Assert.True(projectHeader.BoundingRect.Width >= 120f, $"Expected Project header >= 120px, got {projectHeader.BoundingRect.Width:F1}px");
    }
}
