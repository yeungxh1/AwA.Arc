using System.Globalization;
using System.IO;
using System.IO.Compression;
using AwA.Arc.DataGrid;
using AwAUI;
using AwAUI.Platform;
using AwAUI.UI;

namespace AwA.Arc.Productivity.Tests;

[Collection("ProductivityTheme")]
public sealed class DataGridTests
{
    private static DataGridStore CreateSampleStore(int rowCount = 200)
    {
        var cols = new List<DataGridColumn>
        {
            new("name", "Name", DataGridColumnType.Text) { PinSide = DataGridPinSide.Left, Width = 160 },
            new("region", "Region", DataGridColumnType.Select)
            {
                Width = 120,
                SelectOptions = ["NA", "EMEA", "APAC"],
            },
            new("revenue", "Revenue", DataGridColumnType.Currency)
            {
                Width = 130,
                Align = DataGridAlign.Right,
                Aggregate = DataGridAggregate.Sum,
                Validator = v => v is decimal d && d < 0 ? DataGridValidationResult.Error("Must be >= 0") : DataGridValidationResult.Ok,
            },
            new("growth", "Growth", DataGridColumnType.Percent)
            {
                Width = 110,
                Align = DataGridAlign.Right,
                Aggregate = DataGridAggregate.Avg,
            },
            new("status", "Status", DataGridColumnType.Badge) { PinSide = DataGridPinSide.Right, Width = 110 },
        };

        string[] regions = ["NA", "EMEA", "APAC"];
        string[] statuses = ["Active", "Pending", "Closed"];
        var rows = new List<DataGridRow>(rowCount);
        for (int i = 0; i < rowCount; i++)
        {
            var row = new DataGridRow($"r-{i}", new Dictionary<string, object?>
            {
                ["name"] = $"Account {i + 1:D4}",
                ["region"] = regions[i % regions.Length],
                ["revenue"] = (decimal)((i + 1) * 100),
                ["growth"] = (decimal)((i % 15) * 0.01),
                ["status"] = statuses[i % statuses.Length],
            })
            {
                PinSide = i == 0 ? DataGridRowPinSide.Top : (i == rowCount - 1 ? DataGridRowPinSide.Bottom : DataGridRowPinSide.None),
            };
            rows.Add(row);
        }

        return new DataGridStore(cols, rows);
    }

    [Theory]
    [InlineData("double-click", "Escape", "Approved")]
    [InlineData("double-click", "Enter", "zx")]
    [InlineData("F2", "Enter", "zx")]
    [InlineData("Enter", "Enter", "zx")]
    [InlineData("a", "Enter", "azx")]
    public void TextEditor_ReceivesTypingWithoutExtraClick(string start, string key, string expected)
    {
        using var host = new ProductivityHost();
        var store = new DataGridStore(
            [new DataGridColumn("status", "Status", DataGridColumnType.Text) { Width = 180 }],
            [new DataGridRow("order", new Dictionary<string, object?> { ["status"] = "Approved" })]);
        host.Mount(new AwA.Arc.DataGrid.DataGrid { Store = store });
        var cell = Assert.Single(host.FindAll(e => e.GetAttribute("role") == "gridcell" &&
            e.GetAttribute("data-col-key") == "status"));
        void Press(PhysicalKey physical, string logical)
        {
            foreach (var type in new[] { RawKeyEventType.Down, RawKeyEventType.Up })
                host.Root.Input.DispatchKey(new RawKeyEvent(type, physical, KeyModifiers.None, false, 0, host.Clock.Now, logical));
            host.Frame();
        }

        host.Click(cell);
        if (start == "double-click") host.Click(cell);
        else Press(start switch { "F2" => PhysicalKey.F2, "Enter" => PhysicalKey.Enter, _ => PhysicalKey.KeyA }, start);
        host.Frame();
        var editor = Assert.Single(host.FindAll(e => e.GetAttribute("aria-label") == "Edit Status"));
        Assert.Same(editor, host.Root.FocusManager.FocusedElement);
        host.Root.Input.DispatchTextInput("z");
        host.Frame();
        host.Root.Input.DispatchTextInput("x");
        host.Frame();
        var input = Assert.IsType<InputElement>(editor);
        Assert.Equal(start == "a" ? "azx" : "zx", input.Value);
        Assert.Equal("Approved", store.GetValue("order", "status"));
        Press(key == "Enter" ? PhysicalKey.Enter : PhysicalKey.Escape, key);
        Assert.Equal("grid", host.Root.FocusManager.FocusedElement?.GetAttribute("role"));
        Assert.Equal(expected, store.GetValue("order", "status"));
        Assert.Empty(host.FindAll(e => e.GetAttribute("aria-label") == "Edit Status"));
    }

    [Fact]
    public void DataGrid_InitialDensityAndHiddenColumns_AreAppliedWithoutBuildWrites()
    {
        using var host = new ProductivityHost(1200, 640);
        var diagnostics = new List<UIDiagnostic>();
        host.Root.Diagnostic += diagnostics.Add;
        var store = CreateSampleStore(5);
        store.Columns[1].Hidden = true;
        var grid = new AwA.Arc.DataGrid.DataGrid { Store = store, DefaultDensity = DataGridDensity.Compact };

        host.Mount(grid);

        Assert.Empty(diagnostics);
        var state = grid.GetLayoutState();
        Assert.Equal(DataGridDensity.Compact, state.Density);
        Assert.NotNull(state.HiddenColumns);
        Assert.Contains(store.Columns[1].Key, state.HiddenColumns);
    }

    [Fact]
    public void StoreAndView_Virtualization_10000Rows_SortingFilteringGroupingPinning()
    {
        var store = CreateSampleStore(rowCount: 10_000);
        Assert.Equal(10_000, store.RowCount);

        var view = DataGridView.Build(store, new DataGridViewQuery
        {
            Sorts = [new DataGridSort("revenue", DataGridSortDirection.Descending)],
            Filters = new Dictionary<string, DataGridFilter>
            {
                ["revenue"] = new DataGridFilter { Expression = ">500000" },
            },
        });

        Assert.Single(view.LeftPinnedColumns);
        Assert.Single(view.RightPinnedColumns);
        Assert.Equal(3, view.CenterColumns.Count);
        Assert.True(view.FilteredRows.Count is > 4000 and < 6000);

        // Verify descending sort order across unpinned body lines & verify pinned bottom row preserved
        Assert.Single(view.BottomPinnedRows);
        Assert.Equal("r-9999", view.BottomPinnedRows[0].Id);
        decimal firstRev = Convert.ToDecimal(store.GetValue(view.BodyLines[0].Row!.Id, "revenue"), CultureInfo.InvariantCulture);
        decimal lastRev = Convert.ToDecimal(store.GetValue(view.BodyLines[^1].Row!.Id, "revenue"), CultureInfo.InvariantCulture);
        Assert.True(firstRev > lastRev);

        // O(1) virtualization window at deep scroll offset
        var layout = DataGridViewportLayout.Compute(
            totalRowCount: view.BodyLines.Count,
            rowHeight: DataGridViewportLayout.RowHeightFor(DataGridDensity.Standard),
            scrollTop: 80_000,
            viewportHeight: 480,
            columnWidths: view.VisibleColumns.Select(c => c.Width).ToArray(),
            scrollLeft: 0,
            viewportWidth: 900);
        Assert.True(layout.VisibleRowCount < 35);
        Assert.True(layout.FirstVisibleRow > 1800);
        Assert.True(layout.TopSpacerHeight > 70_000);

        // Grouping with aggregates & collapse
        var grouped = DataGridView.Build(store, new DataGridViewQuery
        {
            GroupBy = ["region"],
            CollapsedGroups = new HashSet<string>(["region=NA"]),
        });
        Assert.True(grouped.IsGrouped);
        Assert.Equal(3, grouped.Groups!.Count);
        Assert.True(grouped.Totals["revenue"] > 0);
    }

    [Fact]
    public void Editing_Validation_FillSeries_ClipboardTsv_AndUndoRedo()
    {
        var store = CreateSampleStore(rowCount: 20);
        var view = DataGridView.Build(store);

        // Inline edit validation failure
        var bad = store.SetCellValue("r-1", "revenue", -50m);
        Assert.False(bad.IsValid);

        // Valid edit + Undo/Redo
        var ok = store.SetCellValue("r-1", "revenue", 9999m);
        Assert.True(ok.IsValid);
        Assert.Equal(9999m, store.GetValue("r-1", "revenue"));
        Assert.True(store.CanUndo);
        store.Undo();
        Assert.Equal(200m, store.GetValue("r-1", "revenue"));
        store.Redo();
        Assert.Equal(9999m, store.GetValue("r-1", "revenue"));

        // Smart fill handle arithmetic series extrapolation
        var series = DataGridFillSeries.Extend([10m, 20m], 3, forward: true, type: DataGridColumnType.Number);
        Assert.Equal([30m, 40m, 50m], series);

        // FillRange across store rows (display rows 0..1 seeded with 10, 20 -> fills 2..4 with 30, 40, 50)
        store.SetCellValue(view.DisplayRows[0].Id, "revenue", 10m);
        store.SetCellValue(view.DisplayRows[1].Id, "revenue", 20m);
        int filled = store.FillRange(
            view,
            new DataGridCellRange(0, 2, 1, 2),
            new DataGridCellRange(0, 2, 4, 2));
        Assert.Equal(3, filled);
        Assert.Equal(50m, store.GetValue(view.DisplayRows[4].Id, "revenue"));

        // Clipboard TSV paste & Undo (row 0 was NA, row 1 was EMEA -> paste APAC & NA so all 4 cells change)
        int pasted = store.PasteTsv(view, new DataGridCellAddress(0, 0), "Alpha\tAPAC\nBeta\tNA");
        Assert.Equal(4, pasted);
        Assert.Equal("Alpha", store.GetValue(view.DisplayRows[0].Id, "name"));
        Assert.Equal("APAC", store.GetValue(view.DisplayRows[0].Id, "region"));
        Assert.Equal("Beta", store.GetValue(view.DisplayRows[1].Id, "name"));
        Assert.Equal("NA", store.GetValue(view.DisplayRows[1].Id, "region"));
        store.Undo();
        Assert.NotEqual("Alpha", store.GetValue(view.DisplayRows[0].Id, "name"));
    }

    [Fact]
    public void Export_CsvTsvAotJsonXlsx_AndLayoutStateAotRoundTrip()
    {
        var store = CreateSampleStore(rowCount: 12);
        var view = DataGridView.Build(store);

        string csv = DataGridExporter.ExportToCsv(store, view);
        Assert.Contains("Name,Region,Revenue", csv, StringComparison.Ordinal);

        string tsv = DataGridExporter.ExportToTsv(store, view);
        Assert.Contains("Name\tRegion\tRevenue", tsv, StringComparison.Ordinal);

        string json = DataGridExporter.ExportToJson(store, view);
        Assert.StartsWith("[", json, StringComparison.Ordinal);
        Assert.Contains("\"revenue\"", json, StringComparison.Ordinal);

        // OOXML .xlsx valid zip archive
        byte[] xlsxBytes = DataGridExporter.ExportToXlsx(store, view);
        Assert.True(xlsxBytes.Length > 500);
        using var ms = new MemoryStream(xlsxBytes);
        using var zip = new ZipArchive(ms, ZipArchiveMode.Read);
        Assert.Contains(zip.Entries, e => e.FullName == "[Content_Types].xml");
        Assert.Contains(zip.Entries, e => e.FullName == "xl/worksheets/sheet1.xml");

        // AOT layout state round-trip
        var state = new DataGridLayoutState
        {
            Density = DataGridDensity.Compact,
            GroupBy = ["region"],
            LeftPinnedColumns = ["name"],
            RightPinnedColumns = ["status"],
            SortDescriptions = [new DataGridSort("revenue", DataGridSortDirection.Descending)],
            ColumnWidths = new Dictionary<string, double> { ["name"] = 220 },
        };
        string stateJson = state.ToJson();
        var restored = DataGridLayoutState.FromJson(stateJson);
        Assert.NotNull(restored);
        Assert.Equal(DataGridDensity.Compact, restored!.Density);
        Assert.Single(restored.GroupBy);
        Assert.Equal(220, restored.ColumnWidths!["name"]);
    }

    [Fact]
    public void FindController_AndSelectionNavigation_WorkAcrossVisibleCells()
    {
        var store = CreateSampleStore(rowCount: 30);
        var view = DataGridView.Build(store);

        var find = new DataGridFindController { Query = "Account 000" };
        int count = find.Search(store, view);
        Assert.True(count >= 9);
        var first = find.CurrentMatch;
        Assert.NotNull(first);
        var next = find.Next();
        Assert.NotNull(next);
        Assert.NotEqual(first, next);

        var sel = new DataGridSelection();
        sel.SelectCell(0, 0);
        sel.ExtendTo(2, 2);
        Assert.Equal(new DataGridCellRange(0, 0, 2, 2), sel.PrimaryRange);
    }

    [Fact]
    public void DataGrid_HeadlessSoftwareRender_DrawsToolbarPinnedColumnsAndRows()
    {
        using var host = new ProductivityHost(1200, 640);
        var store = CreateSampleStore(rowCount: 150);

        var grid = new AwA.Arc.DataGrid.DataGrid
        {
            Store = store,
            Title = "Q4 Revenue Ledger",
            ShowToolbar = true,
            ShowTotals = true,
            ShowStatusBar = true,
            Height = 560f,
        };
        host.Mount(new Div { Class = "w-[1200px] p-4", Children = [grid] });

        using var bmp = host.RenderBitmap(Color.White);
        int painted = ProductivityHost.CountNonColorPixels(bmp, Color.White);
        Assert.True(painted > 6000, $"Expected DataGrid to render toolbar + header + rows + totals, got {painted} pixels.");
    }

    [Fact]
    public void DataGrid_ColumnResizeDrag_ZeroRebuildsDuringPointerMove_AndCommitsOnUp()
    {
        using var host = new ProductivityHost(1200, 640);
        var store = CreateSampleStore(rowCount: 40);
        var grid = new AwA.Arc.DataGrid.DataGrid
        {
            Store = store,
            Title = "Zero-Rebuild Resize",
            ShowToolbar = false,
            ShowTotals = true,
            ShowStatusBar = false,
            Height = 460f,
        };

        host.Mount(new Div { Class = "w-[1160px] p-4", Children = [grid] });
        var handles = host.FindAll(e => (e.GetAttribute("class") ?? "").Contains("cursor-col-resize", StringComparison.Ordinal));
        Assert.NotEmpty(handles);

        var handle = handles[0];
        var handleRect = handle.GetBoundingClientRect();
        if (!handleRect.IsFinite || handleRect.Width <= 0f) handleRect = handle.BoundingRect;
        var startPt = handleRect.Center;

        var colCells = host.FindAll(e => e.GetAttribute("data-col-key") == "name");
        Assert.True(colCells.Count >= 5, $"Expected header + visible body + totals cells for 'name', got {colCells.Count}.");
        float initialW = colCells[0].GetBoundingClientRect().Width;

        TimeSpan t = TimeSpan.FromMilliseconds(16);
        host.Root.Input.DispatchPointer(new RawPointerEvent(
            RawPointerEventType.Down, PointerType.Mouse, 1, startPt,
            PointerButtons.Left, PointerButtons.Left, KeyModifiers.None, t));
        host.Frame();

        int buildsDuringDrag = grid.BuildCount;
        for (int i = 1; i <= 20; i++)
        {
            t += TimeSpan.FromMilliseconds(16);
            host.Root.Input.DispatchPointer(new RawPointerEvent(
                RawPointerEventType.Move, PointerType.Mouse, 1, new Point(startPt.X + i * 3f, startPt.Y),
                PointerButtons.None, PointerButtons.Left, KeyModifiers.None, t));
            host.Frame();
        }

        Assert.Equal(buildsDuringDrag, grid.BuildCount);
        float liveW = colCells[0].GetBoundingClientRect().Width;
        Assert.True(liveW > initialW + 40f, $"Expected live imperative column width > {initialW + 40f:0.0}px, got {liveW:0.0}px.");

        t += TimeSpan.FromMilliseconds(16);
        host.Root.Input.DispatchPointer(new RawPointerEvent(
            RawPointerEventType.Up, PointerType.Mouse, 1, new Point(startPt.X + 60f, startPt.Y),
            PointerButtons.Left, PointerButtons.None, KeyModifiers.None, t));
        host.Frame();

        var finalCells = host.FindAll(e => e.GetAttribute("data-col-key") == "name");
        float finalW = finalCells[0].GetBoundingClientRect().Width;
        Assert.True(finalW > initialW + 40f, $"Expected committed column width > {initialW + 40f:0.0}px, got {finalW:0.0}px.");
    }

    [Fact]
    public void DataGrid_DragSelectionWithinSameCell_DeduplicatesRebuilds()
    {
        using var host = new ProductivityHost(1200, 640);
        var store = CreateSampleStore(rowCount: 30);
        var grid = new AwA.Arc.DataGrid.DataGrid
        {
            Store = store,
            Title = "Drag Dedup",
            ShowToolbar = false,
            ShowTotals = false,
            ShowStatusBar = false,
            Height = 440f,
        };

        host.Mount(new Div { Class = "w-[1160px] p-4", Children = [grid] });
        var nameCells = host.FindAll(e => e.GetAttribute("data-slot") == "arc-datagrid-cell" && e.GetAttribute("data-col-key") == "name");
        var regionCells = host.FindAll(e => e.GetAttribute("data-slot") == "arc-datagrid-cell" && e.GetAttribute("data-col-key") == "region");
        Assert.True(nameCells.Count >= 4 && regionCells.Count >= 4);

        var startRect = nameCells[0].GetBoundingClientRect();
        var startPt = startRect.Center;
        TimeSpan t = TimeSpan.FromMilliseconds(16);

        host.Root.Input.DispatchPointer(new RawPointerEvent(
            RawPointerEventType.Down, PointerType.Mouse, 1, startPt,
            PointerButtons.Left, PointerButtons.Left, KeyModifiers.None, t));
        host.Frame();

        int buildsAfterDown = grid.BuildCount;

        // 15 pointer moves strictly inside the same cell -> ZERO redundant rebuilds
        for (int i = 1; i <= 15; i++)
        {
            t += TimeSpan.FromMilliseconds(16);
            float dx = ((i % 5) - 2) * 2f;
            host.Root.Input.DispatchPointer(new RawPointerEvent(
                RawPointerEventType.Move, PointerType.Mouse, 1, new Point(startPt.X + dx, startPt.Y),
                PointerButtons.None, PointerButtons.Left, KeyModifiers.None, t));
            host.Frame();
        }
        Assert.Equal(buildsAfterDown, grid.BuildCount);

        // Moving into a different cell updates selection cleanly
        var targetPt = regionCells[2].GetBoundingClientRect().Center;
        t += TimeSpan.FromMilliseconds(16);
        host.Root.Input.DispatchPointer(new RawPointerEvent(
            RawPointerEventType.Move, PointerType.Mouse, 1, targetPt,
            PointerButtons.None, PointerButtons.Left, KeyModifiers.None, t));
        host.Frame();
        Assert.True(grid.BuildCount > buildsAfterDown);

        t += TimeSpan.FromMilliseconds(16);
        host.Root.Input.DispatchPointer(new RawPointerEvent(
            RawPointerEventType.Up, PointerType.Mouse, 1, targetPt,
            PointerButtons.Left, PointerButtons.None, KeyModifiers.None, t));
        host.Frame();
    }

    [Fact]
    public void DataGrid_NarrowSplitPane_ToolbarColumnsChooserPopover_StaysUnclippedWithinViewport()
    {
        using var host = new ProductivityHost(720, 560);
        var store = CreateSampleStore(rowCount: 15);
        var grid = new AwA.Arc.DataGrid.DataGrid
        {
            Store = store,
            ShowToolbar = true,
            ShowRowNumbers = true,
            ShowStatusBar = true,
            Height = 360f,
        };

        // Narrow right detail pane next to a 260px sidebar so toolbar wraps Columns onto the left edge of the grid
        host.Mount(new Div
        {
            Class = "flex h-full w-full",
            Children =
            [
                new Div { Class = "w-[260px] shrink-0" },
                new Div { Class = "min-w-0 flex-1 overflow-hidden p-4", Children = [grid] },
            ],
        });

        var gridEl = Assert.Single(host.FindAllBySlot("arc-datagrid"));
        var colsTrigger = Assert.Single(host.FindAllBySlot("arc-datagrid-columns-trigger"));
        host.Click(colsTrigger);

        var chooser = Assert.Single(host.FindAllBySlot("arc-datagrid-column-chooser"));
        // Rendered inside overlay portal (not clipped by DataGrid's overflow-hidden root)
        Assert.False(gridEl.IsInclusiveAncestorOf(chooser));

        var rect = chooser.GetBoundingClientRect();
        Assert.True(rect.Width >= 260f, $"Expected full column chooser width >= 260px, got {rect.Width:0.0}px.");
        Assert.True(rect.Left >= 7.5f, $"Expected column chooser to avoid left clipping (>= 8px padding), got Left={rect.Left:0.0}px.");
        Assert.True(rect.Right <= 720f - 7.5f, $"Expected column chooser within right viewport edge, got Right={rect.Right:0.0}px.");
        Assert.True(rect.Bottom <= 560f - 7.5f, $"Expected column chooser within bottom viewport edge, got Bottom={rect.Bottom:0.0}px.");

        // Clicking a column visibility button inside the portal popover toggles visibility without dismissing the popover
        var nameToggle = host.FindAll(e =>
            chooser.IsInclusiveAncestorOf(e)
            && string.Equals(e.Tag, "button", StringComparison.OrdinalIgnoreCase)
            && e.TextContent.Contains("Name", StringComparison.Ordinal)).First();
        host.Click(nameToggle);

        Assert.Single(host.FindAllBySlot("arc-datagrid-column-chooser"));
        Assert.Contains("name", grid.GetLayoutState().HiddenColumns ?? []);

        // Clicking outside closes the popover cleanly
        host.ClickPoint(new Point(40f, 40f));
        Assert.Empty(host.FindAllBySlot("arc-datagrid-column-chooser"));
    }

    [Fact]
    public void DataGrid_PinnedColumns_AlignWithHeaderCells_WithoutRelativeStickyOverride()
    {
        using var host = new ProductivityHost(960, 560);
        var store = CreateSampleStore(rowCount: 8);
        var grid = new AwA.Arc.DataGrid.DataGrid
        {
            Store = store,
            ShowCheckboxes = true,
            ShowRowNumbers = true,
            ShowTotals = true,
            ShowGroupFooters = true,
            Height = 420f,
        };

        host.Mount(grid);

        var header = Assert.Single(host.FindAllBySlot("arc-datagrid-header"));
        var nameHeader = host.FindAll(e =>
            header.IsInclusiveAncestorOf(e) && e.GetAttribute("data-col-key") == "name").Single();
        var regionHeader = host.FindAll(e =>
            header.IsInclusiveAncestorOf(e) && e.GetAttribute("data-col-key") == "region").Single();
        var statusHeader = host.FindAll(e =>
            header.IsInclusiveAncestorOf(e) && e.GetAttribute("data-col-key") == "status").Single();

        var firstRow = host.FindAllBySlot("arc-datagrid-row").First();
        var nameCell = host.FindAll(e =>
            firstRow.IsInclusiveAncestorOf(e) && e.GetAttribute("data-col-key") == "name").Single();
        var regionCell = host.FindAll(e =>
            firstRow.IsInclusiveAncestorOf(e) && e.GetAttribute("data-col-key") == "region").Single();
        var statusCell = host.FindAll(e =>
            firstRow.IsInclusiveAncestorOf(e) && e.GetAttribute("data-col-key") == "status").Single();

        var nameHeaderRect = nameHeader.GetBoundingClientRect();
        var regionHeaderRect = regionHeader.GetBoundingClientRect();
        var statusHeaderRect = statusHeader.GetBoundingClientRect();
        var nameCellRect = nameCell.GetBoundingClientRect();
        var regionCellRect = regionCell.GetBoundingClientRect();
        var statusCellRect = statusCell.GetBoundingClientRect();

        // Pinned body cells must keep position: sticky (not overridden by relative + left/right offset).
        Assert.InRange(MathF.Abs(nameCellRect.X - nameHeaderRect.X), 0f, 1f);
        Assert.True(nameCellRect.Right <= regionCellRect.X + 1f,
            $"Left-pinned 'name' cell ({nameCellRect}) overlapped adjacent 'region' cell ({regionCellRect}).");
        Assert.InRange(MathF.Abs(regionCellRect.X - regionHeaderRect.X), 0f, 1f);
        Assert.InRange(MathF.Abs(statusCellRect.X - statusHeaderRect.X), 0f, 1f);

        // Totals row pinned cells must also align with header columns.
        var totalsRow = Assert.Single(host.FindAllBySlot("arc-datagrid-totals"));
        var nameTotals = host.FindAll(e =>
            totalsRow.IsInclusiveAncestorOf(e) && e.GetAttribute("data-col-key") == "name").Single();
        var nameTotalsRect = nameTotals.GetBoundingClientRect();
        Assert.InRange(MathF.Abs(nameTotalsRect.X - nameHeaderRect.X), 0f, 1f);

        // Group footer pinned cells must also align with header columns.
        grid.SetLayoutState(new DataGridLayoutState { GroupBy = ["region"], ShowGroupFooters = true });
        host.Frame();
        var groupFooter = host.FindAllBySlot("arc-datagrid-group-footer").First();
        // Child 0 is the gutter cell, child 1 is the first visible column ('name', pinned left).
        var groupFooterPinnedCell = groupFooter.ElementChildren[1];
        var groupFooterPinnedRect = groupFooterPinnedCell.GetBoundingClientRect();
        Assert.InRange(MathF.Abs(groupFooterPinnedRect.X - nameHeaderRect.X), 0f, 1f);
    }

    [Theory]
    [InlineData(DataGridPinSide.Left, -60)]
    [InlineData(DataGridPinSide.Left, 40)]
    [InlineData(DataGridPinSide.Right, -60)]
    [InlineData(DataGridPinSide.Right, 40)]
    public void ResizePinnedColumn_UpdatesAdjacentOffsetsBeforePointerUp(DataGridPinSide side, int delta)
    {
        using var host = new ProductivityHost(1000, 600);
        bool left = side == DataGridPinSide.Left;
        var grid = new AwA.Arc.DataGrid.DataGrid
        {
            Rows = [new DataGridRow("row", new Dictionary<string, object?>())],
            Columns = Enumerable.Range(0, 10).Select(i => new DataGridColumn($"c{i}", $"Column{i}", width: 140,
                pinSide: (left ? i < 3 : i >= 7) ? side : DataGridPinSide.None)).ToList(),
            ShowToolbar = false,
            ShowTotals = false,
            ShowStatusBar = false,
            Height = 400,
        };
        host.Mount(grid);
        var handles = host.FindAllBySlot("arc-datagrid-resize-handle");
        var pt = handles[left ? 0 : handles.Count - 2].GetBoundingClientRect().Center;
        var target = new Point(pt.X + delta, pt.Y);
        host.Root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Down, PointerType.Mouse, 1, pt,
            PointerButtons.Left, PointerButtons.Left, KeyModifiers.None, TimeSpan.FromMilliseconds(16)));
        host.Frame();
        int builds = grid.BuildCount;
        host.Root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Move, PointerType.Mouse, 1, target,
            PointerButtons.None, PointerButtons.Left, KeyModifiers.None, TimeSpan.FromMilliseconds(32)));
        host.Frame();
        Assert.Equal(builds, grid.BuildCount);
        var headers = host.FindAll(e => e.GetAttribute("role") == "columnheader");
        var pinned = (left ? headers.Take(3) : headers.TakeLast(3)).Select(e => e.GetBoundingClientRect()).ToArray();
        Assert.Equal(140 + delta, pinned[left ? 0 : 1].Width, 1);
        for (int i = 1; i < pinned.Length; i++)
            Assert.True(Math.Abs(pinned[i].Left - pinned[i - 1].Right) < 1, string.Join(";", pinned));
        host.Root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Up, PointerType.Mouse, 1, target,
            PointerButtons.Left, PointerButtons.None, KeyModifiers.None, TimeSpan.FromMilliseconds(48)));
        host.Frame();
    }

    [Theory]
    [InlineData("A", "C", "BACD")]
    [InlineData("D", "B", "ADBC")]
    [InlineData("A", "B", "ABCD")]
    public void MoveColumnBefore_HonorsDropAnchorInBothDirections(string source, string target, string expected)
    {
        using var host = new ProductivityHost(900, 500);
        var grid = new AwA.Arc.DataGrid.DataGrid
        {
            Columns = "ABCD".Select(c => new DataGridColumn(c.ToString(), c.ToString())).ToList(),
            Rows = [new DataGridRow("row", new Dictionary<string, object?>())],
            ShowToolbar = false,
            Height = 400,
        };
        host.Mount(grid);
        Point Header(string key) => host.FindAll(e => e.GetAttribute("role") == "columnheader"
            && e.GetAttribute("data-col-key") == key).Single().GetBoundingClientRect().Center;
        var start = Header(source);
        var end = Header(target);
        host.Root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Down, PointerType.Mouse, 1, start,
            PointerButtons.Left, PointerButtons.Left, KeyModifiers.None, TimeSpan.FromMilliseconds(16)));
        host.Frame();
        host.Root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Move, PointerType.Mouse, 1, end,
            PointerButtons.None, PointerButtons.Left, KeyModifiers.None, TimeSpan.FromMilliseconds(32)));
        host.Frame();
        host.Root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Up, PointerType.Mouse, 1, end,
            PointerButtons.Left, PointerButtons.None, KeyModifiers.None, TimeSpan.FromMilliseconds(48)));
        host.Frame();
        Assert.Equal(expected, string.Concat(grid.GetLayoutState().ColumnOrder!));
        Assert.Empty(grid.GetLayoutState().GroupBy);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void DragHeader_GroupDropZoneKeepsHeadersStableAndAcceptsDrop(bool showGroupPanel)
    {
        using var host = new ProductivityHost(900, 500);
        var grid = new AwA.Arc.DataGrid.DataGrid
        {
            Columns = [new DataGridColumn("A", "A"), new DataGridColumn("B", "B")],
            Rows = [new DataGridRow("row", new Dictionary<string, object?> { ["A"] = "x" })],
            ShowToolbar = false,
            ShowGroupPanel = showGroupPanel,
            Height = 400,
        };
        host.Mount(grid);
        Point Header() => host.FindAll(e => e.GetAttribute("role") == "columnheader")[0].GetBoundingClientRect().Center;
        var start = Header();
        host.Root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Down, PointerType.Mouse, 1, start,
            PointerButtons.Left, PointerButtons.Left, KeyModifiers.None, TimeSpan.FromMilliseconds(16)));
        host.Frame();
        host.Root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Move, PointerType.Mouse, 1, new Point(start.X + 10, start.Y),
            PointerButtons.None, PointerButtons.Left, KeyModifiers.None, TimeSpan.FromMilliseconds(32)));
        host.Frame();
        Assert.Equal(start, Header());
        var end = Assert.Single(host.FindAllBySlot("arc-datagrid-group-panel")).GetBoundingClientRect().Center;
        host.Root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Move, PointerType.Mouse, 1, end,
            PointerButtons.None, PointerButtons.Left, KeyModifiers.None, TimeSpan.FromMilliseconds(48)));
        host.Frame();
        host.Root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Up, PointerType.Mouse, 1, end,
            PointerButtons.Left, PointerButtons.None, KeyModifiers.None, TimeSpan.FromMilliseconds(64)));
        host.Frame();
        Assert.Equal(["A"], grid.GetLayoutState().GroupBy);
    }
}
