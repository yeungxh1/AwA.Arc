using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AwA.Arc;
using AwA.Arc.DataGrid;
using AwAUI;
using AwAUI.Platform;
using AwAUI.UI;

namespace AwA.Arc.Productivity.Tests;

[Collection("ProductivityTheme")]
public sealed class DataGridLookupEditorTests
{
    private static void ClickElement(ProductivityHost host, Element element)
    {
        ArgumentNullException.ThrowIfNull(element);
        Rect rect = element.GetBoundingClientRect();
        if (!rect.IsFinite || rect.Width <= 0f) rect = element.BoundingRect;
        host.ClickPoint(new Point(rect.Left + rect.Width * 0.5f, rect.Top + rect.Height * 0.5f));
    }

    private static void PressKey(ProductivityHost host, PhysicalKey physical, string logical, KeyModifiers modifiers = KeyModifiers.None)
    {
        host.Root.Input.DispatchKey(new RawKeyEvent(RawKeyEventType.Down, physical, modifiers, false, 0, host.Clock.Now, logical));
        host.Root.Input.DispatchKey(new RawKeyEvent(RawKeyEventType.Up, physical, modifiers, false, 0, host.Clock.Now, logical));
        host.Frame();
    }

    private static void TypeText(ProductivityHost host, string text)
    {
        host.Root.Input.DispatchTextInput(text);
        host.Frame();
    }

    private static void AdvanceClock(ProductivityHost host, double milliseconds)
    {
        host.Clock.Advance(TimeSpan.FromMilliseconds(milliseconds));
        host.Frame();
    }

    private static LookupItem[] SupplierCatalog() =>
    [
        new LookupItem(
            Key: "SUP-001",
            Code: "S001",
            Name: "Acme Industrial",
            Mnemonic: "ACME",
            Description: "Primary metals supplier",
            Fields: new Dictionary<string, string?>
            {
                ["uom"] = "BOX",
                ["taxRate"] = "13",
                ["region"] = "NA",
            }),
        new LookupItem(
            Key: "SUP-002",
            Code: "S002",
            Name: "Globex Logistics",
            Mnemonic: "GLX",
            Description: "Global freight & parts",
            Fields: new Dictionary<string, string?>
            {
                ["uom"] = "PALLET",
                ["taxRate"] = "8",
                ["region"] = "EMEA",
            }),
        new LookupItem(
            Key: "SUP-003",
            Code: "S003",
            Name: "Zenith Components",
            Mnemonic: "ZTH",
            Description: "Precision electronics",
            Fields: new Dictionary<string, string?>
            {
                ["uom"] = "PCS",
                ["taxRate"] = "17",
                ["region"] = "APAC",
            }),
        new LookupItem(
            Key: "SUP-004",
            Code: "S004",
            Name: "Hyperion HighTax",
            Mnemonic: "HYP",
            Description: "Special tariff vendor",
            Fields: new Dictionary<string, string?>
            {
                ["uom"] = "KG",
                ["taxRate"] = "50",
                ["region"] = "EU",
            }),
        new LookupItem(
            Key: "SUP-005",
            Code: "S005",
            Name: "BadNumber Vendor",
            Mnemonic: "BAD",
            Fields: new Dictionary<string, string?>
            {
                ["uom"] = "EA",
                ["taxRate"] = "not-a-number",
            }),
    ];

    private static LookupColumn[] SupplierColumns() =>
    [
        new("code", "Code", Width: "90px"),
        new("name", "Supplier Name"),
        new("uom", "UOM", Width: "80px"),
        new("taxRate", "Tax %", Width: "70px", AlignEnd: true),
    ];

    [Fact]
    public void DropdownLookup_LocalItems_KeyboardSelection_AtomicReturnFieldMap_And_SingleUndoRedo()
    {
        using var host = new ProductivityHost(1200, 640);
        var items = SupplierCatalog();
        var changeBatches = new List<(IReadOnlyList<DataGridCellChange> Changes, DataGridChangeReason Reason)>();

        var lookupOpts = new DataGridLookupEditorOptions
        {
            Mode = LookupMode.Dropdown,
            Items = items,
            Columns = SupplierColumns(),
            PageSize = 5,
            DisplayResolver = (val, item) => item is not null ? $"{item.Code} - {item.Name}" : val?.ToString(),
            ReturnFieldMap = new Dictionary<string, string>
            {
                ["name"] = "supplierName",
                ["uom"] = "uom",
                ["taxRate"] = "taxRate",
            },
            OnLookupSelected = ctx =>
            {
                if (ctx.SelectedItem is { } picked)
                {
                    ctx.SetField("region", picked.GetField("region"));
                }
            },
        };

        var store = new DataGridStore(
        [
            new DataGridColumn("supplier", "Supplier", DataGridColumnType.Lookup) { Width = 220, LookupEditor = lookupOpts },
            new DataGridColumn("supplierName", "Supplier Name", DataGridColumnType.Text) { Width = 180 },
            new DataGridColumn("uom", "UOM", DataGridColumnType.Text) { Width = 90 },
            new DataGridColumn("taxRate", "Tax Rate", DataGridColumnType.Percent) { Width = 100 },
            new DataGridColumn("region", "Region", DataGridColumnType.Text) { Width = 100 },
        ],
        [
            new DataGridRow("r1", new Dictionary<string, object?>
            {
                ["supplier"] = "SUP-001",
                ["supplierName"] = "Acme Industrial",
                ["uom"] = "BOX",
                ["taxRate"] = 13m,
                ["region"] = "NA",
            }),
            new DataGridRow("r2", new Dictionary<string, object?>
            {
                ["supplier"] = "SUP-002",
                ["supplierName"] = "Globex Logistics",
                ["uom"] = "PALLET",
                ["taxRate"] = 8m,
                ["region"] = "EMEA",
            }),
        ]);

        var grid = new AwA.Arc.DataGrid.DataGrid
        {
            Store = store,
            OnCellsChanged = (changes, reason) => changeBatches.Add((changes, reason)),
        };
        host.Mount(grid);

        // Before opening editor: primary key is stored in cell, resolved display label is shown
        Assert.Equal("SUP-001", store.GetValue("r1", "supplier"));
        var supplierCells = host.FindAll(e => e.GetAttribute("role") == "gridcell" && e.GetAttribute("data-col-key") == "supplier");
        Assert.Contains("S001 - Acme Industrial", supplierCells[0].TextContent, StringComparison.Ordinal);
        Assert.Contains("S002 - Globex Logistics", supplierCells[1].TextContent, StringComparison.Ordinal);

        // Open Lookup editor via F2 -> Dropdown opens automatically with search focused
        ClickElement(host, supplierCells[0]);
        PressKey(host, PhysicalKey.F2, "F2");
        host.Frame();

        Assert.NotNull(host.FindBySlot("arc-datagrid-lookup-editor"));
        Assert.NotNull(host.FindBySlot("arc-lookup-content"));
        var search = host.FindBySlot("arc-lookup-search")!;
        Assert.Same(search, host.Root.FocusManager.FocusedElement);
        Assert.Equal(5, host.FindAllBySlot("arc-lookup-row").Count);

        // Navigate with ArrowDown twice (row 0 -> row 1 -> row 2: SUP-003 Zenith) and press Enter
        PressKey(host, PhysicalKey.ArrowDown, "ArrowDown");
        PressKey(host, PhysicalKey.ArrowDown, "ArrowDown");
        // Browsing with arrows must NOT mutate store yet
        Assert.Equal("SUP-001", store.GetValue("r1", "supplier"));
        Assert.Equal(0, store.UndoCount);

        PressKey(host, PhysicalKey.Enter, "Enter");
        host.Frame();

        // Editor closed, primary key + all mapped & callback fields updated atomically
        Assert.Null(host.FindBySlot("arc-datagrid-lookup-editor"));
        Assert.Null(host.FindBySlot("arc-lookup-content"));
        Assert.Equal("SUP-003", store.GetValue("r1", "supplier"));
        Assert.Equal("Zenith Components", store.GetValue("r1", "supplierName"));
        Assert.Equal("PCS", store.GetValue("r1", "uom"));
        Assert.Equal(17m, store.GetValue("r1", "taxRate"));
        Assert.Equal("APAC", store.GetValue("r1", "region"));

        // Cell displays resolved label for new primary key
        supplierCells = host.FindAll(e => e.GetAttribute("role") == "gridcell" && e.GetAttribute("data-col-key") == "supplier");
        Assert.Contains("S003 - Zenith Components", supplierCells[0].TextContent, StringComparison.Ordinal);

        // Single atomic transaction: 1 CellsChanged batch with all 5 cells, 1 Undo entry
        Assert.Single(changeBatches);
        Assert.Equal(5, changeBatches[0].Changes.Count);
        Assert.Equal(DataGridChangeReason.Edit, changeBatches[0].Reason);
        Assert.Equal(1, store.UndoCount);

        // Focus returned cleanly to grid and keyboard navigation works immediately
        Assert.Equal("grid", host.Root.FocusManager.FocusedElement?.GetAttribute("role"));
        PressKey(host, PhysicalKey.ArrowDown, "ArrowDown");
        Assert.Equal(new DataGridCellAddress(1, 0), grid.Selection.ActiveCell);

        // 1 Undo restores primary cell AND all mapped sibling cells
        grid.Undo();
        host.Frame();
        Assert.Equal("SUP-001", store.GetValue("r1", "supplier"));
        Assert.Equal("Acme Industrial", store.GetValue("r1", "supplierName"));
        Assert.Equal("BOX", store.GetValue("r1", "uom"));
        Assert.Equal(13m, store.GetValue("r1", "taxRate"));
        Assert.Equal("NA", store.GetValue("r1", "region"));
        Assert.Equal(0, store.UndoCount);
        Assert.Equal(1, store.RedoCount);

        // 1 Redo re-applies primary cell AND all mapped sibling cells
        grid.Redo();
        host.Frame();
        Assert.Equal("SUP-003", store.GetValue("r1", "supplier"));
        Assert.Equal("Zenith Components", store.GetValue("r1", "supplierName"));
        Assert.Equal("PCS", store.GetValue("r1", "uom"));
        Assert.Equal(17m, store.GetValue("r1", "taxRate"));
        Assert.Equal("APAC", store.GetValue("r1", "region"));
    }

    [Fact]
    public void DropdownLookup_BrowseSearchPage_EscapeAndOutsideClick_LeaveRowUnchanged_AndRestoreFocus()
    {
        using var host = new ProductivityHost(1200, 640);
        var manyItems = Enumerable.Range(1, 12).Select(i => new LookupItem(
            Key: $"K-{i:00}",
            Code: $"C{i:00}",
            Name: $"Vendor {i:00}",
            Fields: new Dictionary<string, string?> { ["uom"] = $"U{i:00}" })).ToArray();

        var store = new DataGridStore(
        [
            new DataGridColumn("vendor", "Vendor", DataGridColumnType.Lookup)
            {
                Width = 200,
                LookupEditor = new DataGridLookupEditorOptions
                {
                    Mode = LookupMode.Dropdown,
                    Items = manyItems,
                    PageSize = 4,
                    ReturnFieldMap = new Dictionary<string, string> { ["uom"] = "uom" },
                },
            },
            new DataGridColumn("spacer", "Description", DataGridColumnType.Text) { Width = 360 },
            new DataGridColumn("uom", "UOM", DataGridColumnType.Text) { Width = 120 },
        ],
        [
            new DataGridRow("r1", new Dictionary<string, object?> { ["vendor"] = "K-01", ["spacer"] = "Row 1", ["uom"] = "U01" }),
            new DataGridRow("r2", new Dictionary<string, object?> { ["vendor"] = "K-02", ["spacer"] = "Row 2", ["uom"] = "U02" }),
        ]);

        var grid = new AwA.Arc.DataGrid.DataGrid { Store = store };
        host.Mount(grid);
        int initialVersion = store.Version;

        var vendorCells = host.FindAll(e => e.GetAttribute("role") == "gridcell" && e.GetAttribute("data-col-key") == "vendor");
        ClickElement(host, vendorCells[0]);
        PressKey(host, PhysicalKey.F2, "F2");
        host.Frame();

        // Page to page 2 and search -> must NOT mutate row
        ClickElement(host, host.FindBySlot("arc-lookup-next-page")!);
        Assert.Equal("K-05", host.FindAllBySlot("arc-lookup-row")[0].GetAttribute("data-key"));

        var search = host.FindBySlot("arc-lookup-search")!;
        ClickElement(host, search);
        TypeText(host, "Vendor 09");
        Assert.Single(host.FindAllBySlot("arc-lookup-row"));
        Assert.Equal(initialVersion, store.Version);
        Assert.Equal("K-01", store.GetValue("r1", "vendor"));

        // Escape closes editor without mutating row and restores focus cleanly to the grid
        PressKey(host, PhysicalKey.Escape, "Escape");
        host.Frame();
        Assert.Null(host.FindBySlot("arc-datagrid-lookup-editor"));
        Assert.Null(host.FindBySlot("arc-lookup-content"));
        Assert.Equal(initialVersion, store.Version);
        Assert.Equal("K-01", store.GetValue("r1", "vendor"));
        Assert.Equal("U01", store.GetValue("r1", "uom"));
        Assert.Equal("grid", host.Root.FocusManager.FocusedElement?.GetAttribute("role"));

        // Re-open by typing a character directly (which seeds search), then click outside in empty area -> must NOT commit typed text!
        PressKey(host, PhysicalKey.KeyV, "v");
        host.Frame();
        Assert.NotNull(host.FindBySlot("arc-lookup-content"));
        Assert.Equal("v", Assert.IsType<InputElement>(host.FindBySlot("arc-lookup-search")).Value);

        host.ClickPoint(new Point(950f, 320f));
        host.Frame();
        Assert.Null(host.FindBySlot("arc-datagrid-lookup-editor"));
        Assert.Equal(initialVersion, store.Version);
        Assert.Equal("K-01", store.GetValue("r1", "vendor"));
        Assert.Equal("grid", host.Root.FocusManager.FocusedElement?.GetAttribute("role"));

        // Re-open again and click an uncovered cell outside the dropdown -> cancels without committing and selects target cell
        PressKey(host, PhysicalKey.F2, "F2");
        host.Frame();
        Assert.NotNull(host.FindBySlot("arc-lookup-content"));

        var uomCells = host.FindAll(e => e.GetAttribute("role") == "gridcell" && e.GetAttribute("data-col-key") == "uom");
        ClickElement(host, uomCells[1]);
        host.Frame();

        Assert.Null(host.FindBySlot("arc-datagrid-lookup-editor"));
        Assert.Equal(initialVersion, store.Version);
        Assert.Equal("K-01", store.GetValue("r1", "vendor"));
        Assert.Equal("U01", store.GetValue("r1", "uom"));

        // Subsequent editing on the newly selected cell works cleanly
        PressKey(host, PhysicalKey.F2, "F2");
        host.Frame();
        Assert.NotNull(host.FindAll(e => e.GetAttribute("aria-label") == "Edit UOM").FirstOrDefault());
        PressKey(host, PhysicalKey.Escape, "Escape");
    }

    [Fact]
    public void ModalLookup_SingleAndMultiSelect_CancelDiscards_ConfirmCommitsAtomically()
    {
        using var host = new ProductivityHost(1200, 720);
        var items = SupplierCatalog().Take(3).ToArray();

        var singleModalOpts = new DataGridLookupEditorOptions
        {
            Mode = LookupMode.Modal,
            ModalTitle = "Choose Supplier",
            Items = items,
            Columns = SupplierColumns(),
            ReturnFieldMap = new Dictionary<string, string>
            {
                ["name"] = "supplierName",
                ["uom"] = "uom",
            },
        };

        var multiModalOpts = new DataGridLookupEditorOptions
        {
            Mode = LookupMode.Modal,
            SelectionMode = LookupSelectionMode.Multiple,
            MultiValueSeparator = ";",
            ModalTitle = "Choose Backup Suppliers",
            Items = items,
        };

        var store = new DataGridStore(
        [
            new DataGridColumn("supplier", "Supplier", DataGridColumnType.Lookup) { Width = 200, LookupEditor = singleModalOpts },
            new DataGridColumn("supplierName", "Name", DataGridColumnType.Text) { Width = 160 },
            new DataGridColumn("uom", "UOM", DataGridColumnType.Text) { Width = 90 },
            new DataGridColumn("backups", "Backups", DataGridColumnType.Lookup) { Width = 220, LookupEditor = multiModalOpts },
        ],
        [
            new DataGridRow("r1", new Dictionary<string, object?>
            {
                ["supplier"] = "SUP-001",
                ["supplierName"] = "Acme Industrial",
                ["uom"] = "BOX",
                ["backups"] = "SUP-001",
            }),
        ]);

        var grid = new AwA.Arc.DataGrid.DataGrid { Store = store };
        host.Mount(grid);

        // 1. Single Modal: open, select SUP-002 draft, click Cancel -> row unchanged, focus restored
        var supplierCell = Assert.Single(host.FindAll(e => e.GetAttribute("role") == "gridcell" && e.GetAttribute("data-col-key") == "supplier"));
        ClickElement(host, supplierCell);
        PressKey(host, PhysicalKey.Enter, "Enter");
        host.Frame();

        Assert.NotNull(host.FindBySlot("arc-lookup-modal"));
        ClickElement(host, host.FindAllBySlot("arc-lookup-row")[1]); // SUP-002 draft only
        Assert.Equal("SUP-001", store.GetValue("r1", "supplier")); // NOT committed before Confirm

        ClickElement(host, host.FindBySlot("arc-lookup-modal-cancel")!);
        host.Frame();
        Assert.Null(host.FindBySlot("arc-lookup-modal"));
        Assert.Null(host.FindBySlot("arc-datagrid-lookup-editor"));
        Assert.Equal("SUP-001", store.GetValue("r1", "supplier"));
        Assert.Equal("Acme Industrial", store.GetValue("r1", "supplierName"));
        Assert.Equal(0, store.UndoCount);
        Assert.Equal("grid", host.Root.FocusManager.FocusedElement?.GetAttribute("role"));

        // 2. Single Modal: re-open, select SUP-002, click Confirm -> commits atomically
        PressKey(host, PhysicalKey.F2, "F2");
        host.Frame();
        ClickElement(host, host.FindAllBySlot("arc-lookup-row")[1]);
        ClickElement(host, host.FindBySlot("arc-lookup-modal-confirm")!);
        host.Frame();

        Assert.Null(host.FindBySlot("arc-lookup-modal"));
        Assert.Equal("SUP-002", store.GetValue("r1", "supplier"));
        Assert.Equal("Globex Logistics", store.GetValue("r1", "supplierName"));
        Assert.Equal("PALLET", store.GetValue("r1", "uom"));
        Assert.Equal(1, store.UndoCount);
        Assert.Equal("grid", host.Root.FocusManager.FocusedElement?.GetAttribute("role"));

        // 3. Multiple Modal: open on backups, toggle SUP-002 & SUP-003, Confirm -> encoded with ";"
        var backupsCell = Assert.Single(host.FindAll(e => e.GetAttribute("role") == "gridcell" && e.GetAttribute("data-col-key") == "backups"));
        ClickElement(host, backupsCell);
        PressKey(host, PhysicalKey.F2, "F2");
        host.Frame();

        var modalRows = host.FindAllBySlot("arc-lookup-row");
        ClickElement(host, modalRows[1]); // toggle SUP-002
        ClickElement(host, modalRows[2]); // toggle SUP-003
        Assert.Equal("SUP-001", store.GetValue("r1", "backups")); // still draft

        ClickElement(host, host.FindBySlot("arc-lookup-modal-confirm")!);
        host.Frame();

        Assert.Equal("SUP-001;SUP-002;SUP-003", store.GetValue("r1", "backups"));
        backupsCell = Assert.Single(host.FindAll(e => e.GetAttribute("role") == "gridcell" && e.GetAttribute("data-col-key") == "backups"));
        Assert.Contains("Acme Industrial, Globex Logistics, Zenith Components", backupsCell.TextContent, StringComparison.Ordinal);

        // Single Undo reverts all multi-select changes
        grid.Undo();
        host.Frame();
        Assert.Equal("SUP-001", store.GetValue("r1", "backups"));
    }

    [Fact]
    public void RemoteAsyncLookup_Debounces_CancelsSupersededAndOnClose_Paginates_And_ResolvesDisplayAfterReload()
    {
        using var host = new ProductivityHost(1200, 640);
        var pending = new List<(LookupQuery Query, TaskCompletionSource<LookupPageResult> Tcs)>();
        var cancelledFlags = new List<bool>();

        // Simulate reload: cold-start DisplayResolver knows pre-loaded label from row's denormalized column
        var remoteOpts = new DataGridLookupEditorOptions
        {
            Mode = LookupMode.Dropdown,
            DebounceMs = 150,
            PageSize = 2,
            Columns = SupplierColumns(),
            FormatDisplay = (row, val, item) =>
            {
                if (item is not null) return $"{item.Code} · {item.Name}";
                string? savedName = row["supplierName"]?.ToString();
                string key = val?.ToString() ?? string.Empty;
                return !string.IsNullOrEmpty(savedName) ? $"{key} · {savedName}" : key;
            },
            ReturnFieldMap = new Dictionary<string, string>
            {
                ["name"] = "supplierName",
                ["uom"] = "uom",
            },
            LoadAsync = async (query, ct) =>
            {
                var tcs = new TaskCompletionSource<LookupPageResult>();
                int slot = pending.Count;
                cancelledFlags.Add(false);
                ct.Register(() => cancelledFlags[slot] = true);
                pending.Add((query, tcs));
                return await tcs.Task;
            },
        };

        var store = new DataGridStore(
        [
            new DataGridColumn("supplier", "Supplier", DataGridColumnType.Lookup) { Width = 240, LookupEditor = remoteOpts },
            new DataGridColumn("supplierName", "Name", DataGridColumnType.Text) { Width = 180 },
            new DataGridColumn("uom", "UOM", DataGridColumnType.Text) { Width = 90 },
        ],
        [
            new DataGridRow("r1", new Dictionary<string, object?>
            {
                ["supplier"] = "REM-001",
                ["supplierName"] = "Reloaded Vendor",
                ["uom"] = "EA",
            }),
        ]);

        host.Mount(new AwA.Arc.DataGrid.DataGrid { Store = store });

        // Cold-start display label resolves without ever opening the remote picker
        var cell = Assert.Single(host.FindAll(e => e.GetAttribute("role") == "gridcell" && e.GetAttribute("data-col-key") == "supplier"));
        Assert.Contains("REM-001 · Reloaded Vendor", cell.TextContent, StringComparison.Ordinal);

        // Open editor -> triggers immediate page 0 remote load
        ClickElement(host, cell);
        PressKey(host, PhysicalKey.F2, "F2");
        host.Frame();

        Assert.Single(pending);
        Assert.Equal("", pending[0].Query.SearchText);
        Assert.Equal(0, pending[0].Query.PageIndex);
        Assert.Equal(2, pending[0].Query.PageSize);

        var page0 = new LookupItem[]
        {
            new("REM-001", "R001", "Reloaded Vendor", Fields: new Dictionary<string, string?> { ["uom"] = "EA" }),
            new("REM-002", "R002", "Remote Alpha", Fields: new Dictionary<string, string?> { ["uom"] = "SET" }),
        };
        pending[0].Tcs.SetResult(new LookupPageResult(page0, TotalCount: 4));
        host.Frame();
        Assert.Equal(2, host.FindAllBySlot("arc-lookup-row").Count);

        // Next page loads page 1 immediately
        ClickElement(host, host.FindBySlot("arc-lookup-next-page")!);
        Assert.Equal(2, pending.Count);
        Assert.Equal(1, pending[1].Query.PageIndex);

        var page1 = new LookupItem[]
        {
            new("REM-003", "R003", "Remote Page2 Corp", Fields: new Dictionary<string, string?> { ["uom"] = "DRUM" }),
            new("REM-004", "R004", "Remote Page2 Ltd", Fields: new Dictionary<string, string?> { ["uom"] = "ROLL" }),
        };
        pending[1].Tcs.SetResult(new LookupPageResult(page1, TotalCount: 4));
        host.Frame();
        Assert.Equal("REM-003", host.FindAllBySlot("arc-lookup-row")[0].GetAttribute("data-key"));

        // Debounced search + cancellation of superseded in-flight request
        var search = host.FindBySlot("arc-lookup-search")!;
        ClickElement(host, search);
        TypeText(host, "r");
        AdvanceClock(host, 80);
        Assert.Equal(2, pending.Count); // still debouncing

        TypeText(host, "e");
        AdvanceClock(host, 160);
        Assert.Equal(3, pending.Count);
        Assert.Equal("re", pending[2].Query.SearchText);
        Assert.False(cancelledFlags[2]);

        // Supersede in-flight "re" with "rem" -> cancels request #2
        TypeText(host, "m");
        AdvanceClock(host, 160);
        Assert.True(cancelledFlags[2]);
        Assert.Equal(4, pending.Count);
        Assert.Equal("rem", pending[3].Query.SearchText);

        var remotePicked = new LookupItem("REM-099", "R099", "Cloud Foundry", Fields: new Dictionary<string, string?> { ["uom"] = "CASE" });
        pending[3].Tcs.SetResult(new LookupPageResult([remotePicked], TotalCount: 1));
        host.Frame();

        // Click the remote item -> commits atomically and caches remote item for display formatting
        ClickElement(host, host.FindAllBySlot("arc-lookup-row")[0]);
        host.Frame();

        Assert.Equal("REM-099", store.GetValue("r1", "supplier"));
        Assert.Equal("Cloud Foundry", store.GetValue("r1", "supplierName"));
        Assert.Equal("CASE", store.GetValue("r1", "uom"));
        cell = Assert.Single(host.FindAll(e => e.GetAttribute("role") == "gridcell" && e.GetAttribute("data-col-key") == "supplier"));
        Assert.Contains("R099 · Cloud Foundry", cell.TextContent, StringComparison.Ordinal);

        // Re-open and close while a new request is in-flight -> cancels CancellationToken cleanly
        PressKey(host, PhysicalKey.F2, "F2");
        host.Frame();
        Assert.Equal(5, pending.Count);
        Assert.False(cancelledFlags[4]);

        PressKey(host, PhysicalKey.Escape, "Escape");
        host.Frame();
        Assert.True(cancelledFlags[4]);
        Assert.Equal("REM-099", store.GetValue("r1", "supplier"));
    }

    [Fact]
    public void ValidationAndInvalidMapping_AndReadOnlyColumns_NeverPartiallyMutateRow()
    {
        using var host = new ProductivityHost(1200, 640);
        var items = SupplierCatalog();

        // Case 1: Target column validation failure (taxRate max 25, SUP-004 has taxRate 50)
        // Case 2: Unparseable field mapping (SUP-005 has taxRate "not-a-number")
        // Case 3: OnLookupSelected rejection (reject SUP-003)
        var lookupOpts = new DataGridLookupEditorOptions
        {
            Mode = LookupMode.Dropdown,
            Items = items,
            ReturnFieldMap = new Dictionary<string, string>
            {
                ["name"] = "supplierName",
                ["taxRate"] = "taxRate",
            },
            OnLookupSelected = ctx =>
            {
                if (ctx.SelectedItem?.Key == "SUP-003")
                {
                    ctx.Reject("Zenith is temporarily on hold");
                }
            },
        };

        var store = new DataGridStore(
        [
            new DataGridColumn("supplier", "Supplier", DataGridColumnType.Lookup) { Width = 200, LookupEditor = lookupOpts },
            new DataGridColumn("supplierName", "Name", DataGridColumnType.Text) { Width = 160 },
            new DataGridColumn("taxRate", "Tax Rate", DataGridColumnType.Percent)
            {
                Width = 100,
                ValidationRules = [DataGridValidationRule.Range(0m, 25m, "Tax rate must be 0..25%")],
            },
            new DataGridColumn("lockedLookup", "Locked Lookup", DataGridColumnType.Lookup)
            {
                Width = 160,
                Editable = false,
                LookupEditor = new DataGridLookupEditorOptions { Items = items },
            },
        ],
        [
            new DataGridRow("r1", new Dictionary<string, object?>
            {
                ["supplier"] = "SUP-001",
                ["supplierName"] = "Acme Industrial",
                ["taxRate"] = 13m,
                ["lockedLookup"] = "SUP-001",
            }),
        ]);

        host.Mount(new AwA.Arc.DataGrid.DataGrid { Store = store });

        // 0. Read-only lookup column cannot open editor
        var lockedCell = Assert.Single(host.FindAll(e => e.GetAttribute("role") == "gridcell" && e.GetAttribute("data-col-key") == "lockedLookup"));
        ClickElement(host, lockedCell);
        PressKey(host, PhysicalKey.F2, "F2");
        host.Frame();
        Assert.Null(host.FindBySlot("arc-datagrid-lookup-editor"));

        // 1. Target column range validation failure -> NO partial mutation
        var supplierCell = Assert.Single(host.FindAll(e => e.GetAttribute("role") == "gridcell" && e.GetAttribute("data-col-key") == "supplier"));
        ClickElement(host, supplierCell);
        PressKey(host, PhysicalKey.F2, "F2");
        host.Frame();

        ClickElement(host, host.FindAllBySlot("arc-lookup-row")[3]); // SUP-004 (taxRate = 50 -> invalid)
        host.Frame();

        Assert.Equal("SUP-001", store.GetValue("r1", "supplier"));
        Assert.Equal("Acme Industrial", store.GetValue("r1", "supplierName"));
        Assert.Equal(13m, store.GetValue("r1", "taxRate"));
        Assert.Equal(0, store.UndoCount);
        Assert.Contains("Tax rate must be 0..25%", host.Root.RootElement.TextContent, StringComparison.Ordinal);

        // Escape exits failed validation edit cleanly and restores focus to grid
        PressKey(host, PhysicalKey.Escape, "Escape");
        host.Frame();
        Assert.Null(host.FindBySlot("arc-datagrid-lookup-editor"));
        Assert.Equal("grid", host.Root.FocusManager.FocusedElement?.GetAttribute("role"));

        // 2. Unparseable numeric field mapping (SUP-005 taxRate = "not-a-number") -> NO partial mutation
        PressKey(host, PhysicalKey.F2, "F2");
        host.Frame();
        ClickElement(host, host.FindAllBySlot("arc-lookup-row")[4]); // SUP-005
        host.Frame();
        Assert.Equal("SUP-001", store.GetValue("r1", "supplier"));
        Assert.Equal("Acme Industrial", store.GetValue("r1", "supplierName"));
        Assert.Equal(13m, store.GetValue("r1", "taxRate"));
        Assert.Equal(0, store.UndoCount);
        PressKey(host, PhysicalKey.Escape, "Escape");
        host.Frame();

        // 3. OnLookupSelected rejection (SUP-003) -> NO partial mutation
        PressKey(host, PhysicalKey.F2, "F2");
        host.Frame();
        ClickElement(host, host.FindAllBySlot("arc-lookup-row")[2]); // SUP-003
        host.Frame();
        Assert.Equal("SUP-001", store.GetValue("r1", "supplier"));
        Assert.Equal("Acme Industrial", store.GetValue("r1", "supplierName"));
        Assert.Contains("Zenith is temporarily on hold", host.Root.RootElement.TextContent, StringComparison.Ordinal);
        PressKey(host, PhysicalKey.Escape, "Escape");
        host.Frame();

        // 4. Unknown target column in ReturnFieldMap -> NO partial mutation
        lookupOpts.ReturnFieldMap = new Dictionary<string, string> { ["name"] = "nonExistentCol" };
        PressKey(host, PhysicalKey.F2, "F2");
        host.Frame();
        ClickElement(host, host.FindAllBySlot("arc-lookup-row")[1]); // SUP-002
        host.Frame();
        Assert.Equal("SUP-001", store.GetValue("r1", "supplier"));
        Assert.Equal("Acme Industrial", store.GetValue("r1", "supplierName"));
        Assert.Equal(0, store.UndoCount);
        PressKey(host, PhysicalKey.Escape, "Escape");
        host.Frame();

        // 5. Read-only mapped target sibling column -> NO partial mutation
        store.GetColumn("supplierName")!.Editable = false;
        lookupOpts.ReturnFieldMap = new Dictionary<string, string> { ["name"] = "supplierName" };
        PressKey(host, PhysicalKey.F2, "F2");
        host.Frame();
        ClickElement(host, host.FindAllBySlot("arc-lookup-row")[1]); // SUP-002
        host.Frame();
        Assert.Equal("SUP-001", store.GetValue("r1", "supplier"));
        Assert.Equal("Acme Industrial", store.GetValue("r1", "supplierName"));
        Assert.Equal(0, store.UndoCount);
        Assert.Contains("read-only", host.Root.RootElement.TextContent, StringComparison.OrdinalIgnoreCase);
        PressKey(host, PhysicalKey.Escape, "Escape");
        host.Frame();

        // 6. Cross-field RowValidator failure -> NO partial mutation
        store.GetColumn("supplierName")!.Editable = true;
        store.RowValidator = row => string.Equals(row["supplier"]?.ToString(), "SUP-002", StringComparison.Ordinal)
            ? [new DataGridCellError(row.Id, "supplier", "Globex blocked by row policy")]
            : Array.Empty<DataGridCellError>();
        PressKey(host, PhysicalKey.F2, "F2");
        host.Frame();
        ClickElement(host, host.FindAllBySlot("arc-lookup-row")[1]); // SUP-002
        host.Frame();
        Assert.Equal("SUP-001", store.GetValue("r1", "supplier"));
        Assert.Equal("Acme Industrial", store.GetValue("r1", "supplierName"));
        Assert.Equal(0, store.UndoCount);
        Assert.Contains("Globex blocked by row policy", host.Root.RootElement.TextContent, StringComparison.Ordinal);
    }

    [Fact]
    public void RecentFavorites_QuickCreate_AndClearMappedFields_WorkAcrossRowEdits()
    {
        using var host = new ProductivityHost(1200, 640);
        string? quickCreatedQuery = null;

        var lookupOpts = new DataGridLookupEditorOptions
        {
            Mode = LookupMode.Dropdown,
            Items = SupplierCatalog().Take(3).ToArray(),
            ShowRecent = true,
            ShowFavorites = true,
            IsClearable = true,
            ClearMappedFieldsOnClear = true,
            QuickCreateLabel = "Add supplier",
            OnQuickCreate = q => quickCreatedQuery = q,
            ReturnFieldMap = new Dictionary<string, string>
            {
                ["name"] = "supplierName",
                ["uom"] = "uom",
            },
        };

        var store = new DataGridStore(
        [
            new DataGridColumn("supplier", "Supplier", DataGridColumnType.Lookup) { Width = 220, LookupEditor = lookupOpts },
            new DataGridColumn("supplierName", "Name", DataGridColumnType.Text) { Width = 180 },
            new DataGridColumn("uom", "UOM", DataGridColumnType.Text) { Width = 90 },
        ],
        [
            new DataGridRow("r1", new Dictionary<string, object?> { ["supplier"] = "SUP-001", ["supplierName"] = "Acme Industrial", ["uom"] = "BOX" }),
            new DataGridRow("r2", new Dictionary<string, object?> { ["supplier"] = null, ["supplierName"] = null, ["uom"] = null }),
        ]);

        var grid = new AwA.Arc.DataGrid.DataGrid { Store = store };
        host.Mount(grid);

        // Open row 1, star SUP-003 as favorite, test quick-create, then select SUP-002 (adds to Recent)
        var supplierCells = host.FindAll(e => e.GetAttribute("role") == "gridcell" && e.GetAttribute("data-col-key") == "supplier");
        ClickElement(host, supplierCells[0]);
        PressKey(host, PhysicalKey.F2, "F2");
        host.Frame();

        ClickElement(host, host.FindAllBySlot("arc-lookup-favorite-toggle")[2]); // star SUP-003
        var search = host.FindBySlot("arc-lookup-search")!;
        ClickElement(host, search);
        TypeText(host, "NewCo");
        ClickElement(host, host.FindBySlot("arc-lookup-quick-create")!);
        Assert.Equal("NewCo", quickCreatedQuery);

        // Clear search via the Lookup clear-search button and select SUP-002
        var clearSearchBtn = host.FindAll(e => e.GetAttribute("aria-label") == "Clear search").First();
        ClickElement(host, clearSearchBtn);
        ClickElement(host, host.FindAllBySlot("arc-lookup-row")[1]); // SUP-002
        host.Frame();
        Assert.Equal("SUP-002", store.GetValue("r1", "supplier"));

        // Open row 2 -> Recent tab has SUP-002, Favorites tab has SUP-003 persisted across rows!
        supplierCells = host.FindAll(e => e.GetAttribute("role") == "gridcell" && e.GetAttribute("data-col-key") == "supplier");
        ClickElement(host, supplierCells[1]);
        PressKey(host, PhysicalKey.F2, "F2");
        host.Frame();

        var recentTab = host.FindAllBySlot("arc-lookup-tab").First(e => e.GetAttribute("data-tab") == "recent");
        ClickElement(host, recentTab);
        var recentRows = host.FindAllBySlot("arc-lookup-row");
        Assert.Single(recentRows);
        Assert.Equal("SUP-002", recentRows[0].GetAttribute("data-key"));

        var favTab = host.FindAllBySlot("arc-lookup-tab").First(e => e.GetAttribute("data-tab") == "favorites");
        ClickElement(host, favTab);
        var favRows = host.FindAllBySlot("arc-lookup-row");
        Assert.Single(favRows);
        Assert.Equal("SUP-003", favRows[0].GetAttribute("data-key"));

        // Pick SUP-003 from Favorites
        ClickElement(host, favRows[0]);
        host.Frame();
        Assert.Equal("SUP-003", store.GetValue("r2", "supplier"));
        Assert.Equal("Zenith Components", store.GetValue("r2", "supplierName"));
        Assert.Equal("PCS", store.GetValue("r2", "uom"));

        // Re-open row 2 and click Clear button -> clears primary AND mapped fields atomically in 1 Undo
        PressKey(host, PhysicalKey.F2, "F2");
        host.Frame();
        ClickElement(host, host.FindBySlot("arc-lookup-clear")!);
        host.Frame();
        Assert.Null(store.GetValue("r2", "supplier"));
        Assert.Null(store.GetValue("r2", "supplierName"));
        Assert.Null(store.GetValue("r2", "uom"));

        grid.Undo();
        host.Frame();
        Assert.Equal("SUP-003", store.GetValue("r2", "supplier"));
        Assert.Equal("Zenith Components", store.GetValue("r2", "supplierName"));
        Assert.Equal("PCS", store.GetValue("r2", "uom"));
    }

    [Fact]
    public void FilteringSorting_PinnedColumns_AndVirtualization_WorkWithLookupEditor()
    {
        using var host = new ProductivityHost(1000, 460);
        var items = new LookupItem[]
        {
            new("K-9", "C9", "Alpha Supply", Fields: new Dictionary<string, string?> { ["uom"] = "BOX" }),
            new("K-2", "C2", "Middle Corp", Fields: new Dictionary<string, string?> { ["uom"] = "EA" }),
            new("K-1", "C1", "Zeta Traders", Fields: new Dictionary<string, string?> { ["uom"] = "KG" }),
        };

        var lookupOpts = new DataGridLookupEditorOptions
        {
            Mode = LookupMode.Dropdown,
            Items = items,
            DisplayResolver = (_, item) => item?.Name,
            ReturnFieldMap = new Dictionary<string, string> { ["uom"] = "uom" },
        };

        var cols = new List<DataGridColumn>
        {
            new("supplier", "Supplier", DataGridColumnType.Lookup)
            {
                Width = 180,
                PinSide = DataGridPinSide.Left,
                LookupEditor = lookupOpts,
            },
            new("uom", "UOM", DataGridColumnType.Text) { Width = 100 },
        };
        for (int c = 0; c < 8; c++)
        {
            cols.Add(new DataGridColumn($"extra{c}", $"Extra {c}", DataGridColumnType.Text) { Width = 140 });
        }

        var rows = new List<DataGridRow>(100);
        string?[] seedKeys = ["K-1", "K-9", "K-2", null];
        for (int r = 0; r < 100; r++)
        {
            var dict = new Dictionary<string, object?>
            {
                ["supplier"] = seedKeys[r % seedKeys.Length],
                ["uom"] = "INIT",
            };
            for (int c = 0; c < 8; c++) dict[$"extra{c}"] = $"R{r}-C{c}";
            rows.Add(new DataGridRow($"row-{r}", dict));
        }

        var store = new DataGridStore(cols, rows);

        // 1. Sorting by resolved display label (Alpha < Middle < Zeta, empty sinks to bottom)
        var sortedView = DataGridView.Build(store, new DataGridViewQuery
        {
            Sorts = [new DataGridSort("supplier", DataGridSortDirection.Ascending)],
        });
        Assert.Equal("K-9", sortedView.DisplayRows[0]["supplier"]); // Alpha Supply
        Assert.Equal("K-2", sortedView.DisplayRows[25]["supplier"]); // Middle Corp
        Assert.Equal("K-1", sortedView.DisplayRows[50]["supplier"]); // Zeta Traders
        Assert.Null(sortedView.DisplayRows[99]["supplier"]); // null sinks to bottom

        // 2. Filtering by resolved display label, by primary key, and negated expression
        var byLabel = DataGridView.Build(store, new DataGridViewQuery
        {
            Filters = new Dictionary<string, DataGridFilter> { ["supplier"] = new("Alpha") },
        });
        Assert.Equal(25, byLabel.FilteredRows.Count);
        Assert.All(byLabel.FilteredRows, r => Assert.Equal("K-9", r["supplier"]));

        var byKey = DataGridView.Build(store, new DataGridViewQuery
        {
            Filters = new Dictionary<string, DataGridFilter> { ["supplier"] = new("=K-1") },
        });
        Assert.Equal(25, byKey.FilteredRows.Count);

        var negated = DataGridView.Build(store, new DataGridViewQuery
        {
            Filters = new Dictionary<string, DataGridFilter> { ["supplier"] = new("!Zeta") },
        });
        Assert.Equal(75, negated.FilteredRows.Count);
        Assert.DoesNotContain(negated.FilteredRows, r => Equals(r["supplier"], "K-1"));

        // 3. Pinned-left column editing inside a virtualized grid (after scrolling down)
        var grid = new AwA.Arc.DataGrid.DataGrid
        {
            Store = store,
            Height = 320f,
            ViewportWidth = 820,
        };
        host.Mount(grid);

        var scroller = Assert.Single(host.FindAll(e => e.GetAttribute("role") == "grid"));
        scroller.ScrollController.JumpTo(0, 1600);
        host.Frame();
        host.Frame();

        // Pick a rendered virtualized row's pinned-left supplier cell and edit it with Lookup Dropdown
        var visibleSupplierCells = host.FindAll(e => e.GetAttribute("role") == "gridcell" && e.GetAttribute("data-col-key") == "supplier");
        Assert.NotEmpty(visibleSupplierCells);
        int targetIndex = visibleSupplierCells.Count / 2;
        ClickElement(host, visibleSupplierCells[targetIndex]);
        int activeDispRow = grid.Selection.ActiveCell!.Value.Row;
        string editedRowId = grid.CurrentView.DisplayRows[activeDispRow].Id;

        PressKey(host, PhysicalKey.F2, "F2");
        host.Frame();
        Assert.NotNull(host.FindBySlot("arc-lookup-content"));

        ClickElement(host, host.FindAllBySlot("arc-lookup-row")[0]); // K-9 Alpha Supply -> uom = BOX
        host.Frame();

        Assert.Equal("K-9", store.GetValue(editedRowId, "supplier"));
        Assert.Equal("BOX", store.GetValue(editedRowId, "uom"));
        Assert.Equal("grid", host.Root.FocusManager.FocusedElement?.GetAttribute("role"));
    }

    [Fact]
    public void LegacyLookupProvider_Remains100PercentBackwardCompatible()
    {
        using var host = new ProductivityHost(1000, 560);
        var store = new DataGridStore(
        [
            new DataGridColumn("owner", "Owner", DataGridColumnType.Lookup)
            {
                Width = 180,
                LookupProvider = q => new[] { "Alice", "Bob", "Carol" }
                    .Where(x => x.Contains(q, StringComparison.OrdinalIgnoreCase))
                    .ToList(),
            },
        ],
        [
            new DataGridRow("r1", new Dictionary<string, object?> { ["owner"] = "Alice" }),
        ]);

        host.Mount(new AwA.Arc.DataGrid.DataGrid { Store = store });

        var ownerCell = Assert.Single(host.FindAll(e => e.GetAttribute("role") == "gridcell" && e.GetAttribute("data-col-key") == "owner"));
        ClickElement(host, ownerCell);
        PressKey(host, PhysicalKey.F2, "F2");
        host.Frame();

        // Must NOT mount the rich Lookup picker; must mount the legacy inline search InputElement
        Assert.Null(host.FindBySlot("arc-datagrid-lookup-editor"));
        Assert.Null(host.FindBySlot("arc-lookup-content"));
        var input = Assert.IsType<InputElement>(host.Root.FocusManager.FocusedElement);
        Assert.Equal("Alice", input.Value);

        // Replace selected draft with "Car" so LookupProvider returns "Carol", then click option button
        TypeText(host, "Car");
        var carolBtn = host.FindAll(e => e.GetAttribute("type") == "button" && e.TextContent == "Carol").First();
        ClickElement(host, carolBtn);
        host.Frame();

        Assert.Equal("Carol", store.GetValue("r1", "owner"));
        Assert.Equal("grid", host.Root.FocusManager.FocusedElement?.GetAttribute("role"));
        Assert.True(store.CanUndo);
        store.Undo();
        Assert.Equal("Alice", store.GetValue("r1", "owner"));
    }
}
