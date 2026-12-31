using System.Globalization;
using AwA.Arc.DataGrid;
using AwAUI;
using AwAUI.Platform;
using AwAUI.UI;

namespace AwA.Arc.Productivity.Tests;

[Collection("ProductivityTheme")]
public sealed class DataGridChangeTrackingTests
{
    private static DataGridStore CreateStore(int rowCount = 5)
    {
        var cols = new List<DataGridColumn>
        {
            new("name", "Name", DataGridColumnType.Text) { Width = 140 },
            new("region", "Region", DataGridColumnType.Select)
            {
                Width = 110,
                SelectOptions = ["NA", "EMEA", "APAC"],
            },
            new("revenue", "Revenue", DataGridColumnType.Currency)
            {
                Width = 120,
                Validator = v => v is decimal d && d < 0m
                    ? DataGridValidationResult.Error("Must be >= 0")
                    : DataGridValidationResult.Ok,
            },
            new("owner", "Owner", DataGridColumnType.Lookup)
            {
                Width = 120,
                LookupProvider = q => new[] { "Alice", "Bob", "Carol" }
                    .Where(x => x.Contains(q, StringComparison.OrdinalIgnoreCase))
                    .ToList(),
            },
            new("notes", "Notes", DataGridColumnType.Text) { Width = 150 },
        };

        string[] regions = ["NA", "EMEA", "APAC"];
        var rows = new List<DataGridRow>(rowCount);
        for (int i = 0; i < rowCount; i++)
        {
            rows.Add(new DataGridRow($"r-{i}", new Dictionary<string, object?>
            {
                ["name"] = $"Account {i}",
                ["region"] = regions[i % regions.Length],
                ["revenue"] = (decimal)((i + 1) * 100),
                ["owner"] = i % 2 == 0 ? "Alice" : "Bob",
            })
            {
                PinSide = i == 0 ? DataGridRowPinSide.Top : DataGridRowPinSide.None,
            });
        }

        return new DataGridStore(cols, rows);
    }

    private sealed class FakeRemoteSource : IDataGridRemoteSource
    {
        private readonly Func<DataGridRemoteRequest, IReadOnlyList<DataGridRow>> _factory;

        public FakeRemoteSource(Func<DataGridRemoteRequest, IReadOnlyList<DataGridRow>> factory)
        {
            _factory = factory;
        }

        public Task<DataGridRemoteResult> LoadAsync(DataGridRemoteRequest request, CancellationToken cancellationToken = default)
        {
            IReadOnlyList<DataGridRow> rows = _factory(request);
            return Task.FromResult(new DataGridRemoteResult
            {
                Rows = rows,
                TotalCount = rows.Count,
            });
        }
    }

    [Fact]
    public void InitialLoad_HasNoChanges_AndAllRowsAreUnchanged()
    {
        var store = CreateStore(4);

        Assert.False(store.HasChanges);
        Assert.True(store.GetChanges().IsEmpty);
        Assert.False(store.GetChanges().HasChanges);
        Assert.Equal(0, store.GetChanges().Count);
        Assert.Equal(DataGridRowState.Unchanged, store.GetRowState("r-0"));
        Assert.Equal(DataGridRowState.Unchanged, store.GetRowState("r-3"));
        Assert.Equal(DataGridRowState.Unchanged, store.GetRowState("non-existent"));
        Assert.Equal(DataGridRowState.Unchanged, store.GetRowState(string.Empty));
    }

    [Fact]
    public void EditPasteFillClearReplace_TracksModifiedRowsWithOriginalAndCurrentValues()
    {
        var store = CreateStore(6);
        var events = new List<DataGridChangeSet>();
        store.ChangeSetChanged += events.Add;

        // 1. Single edit
        Assert.True(store.SetCellValue("r-0", "revenue", 999m).IsValid);
        Assert.True(store.HasChanges);
        Assert.Equal(DataGridRowState.Modified, store.GetRowState("r-0"));
        Assert.Single(events);

        var change0 = store.GetChanges().GetChange("r-0");
        Assert.NotNull(change0);
        Assert.Equal(DataGridRowState.Modified, change0!.State);
        Assert.Equal(100m, change0.OriginalValues["revenue"]);
        Assert.Equal(999m, change0.CurrentValues["revenue"]);
        Assert.Equal(["revenue"], change0.ModifiedColumns);

        // 2. Paste TSV across r-1 and r-2
        var view = DataGridView.Build(store);
        int pasted = store.PasteTsv(view, new DataGridCellAddress(1, 0), "Pasted 1\tEMEA\nPasted 2\tAPAC");
        Assert.True(pasted >= 2);
        Assert.Equal(DataGridRowState.Modified, store.GetRowState("r-1"));
        Assert.Equal(DataGridRowState.Modified, store.GetRowState("r-2"));
        var change1 = store.GetChanges().GetChange("r-1");
        Assert.NotNull(change1);
        Assert.Equal("Account 1", change1!.OriginalValues["name"]);
        Assert.Equal("Pasted 1", change1.CurrentValues["name"]);

        // 3. Fill down revenue from r-2 into r-3..r-4
        int filled = store.FillRange(view, new DataGridCellRange(2, 2, 2, 2), new DataGridCellRange(2, 2, 4, 2));
        Assert.Equal(2, filled);
        Assert.Equal(DataGridRowState.Modified, store.GetRowState("r-3"));
        Assert.Equal(DataGridRowState.Modified, store.GetRowState("r-4"));
        Assert.Equal(400m, store.GetChanges().GetChange("r-3")!.OriginalValues["revenue"]);
        Assert.Equal(300m, store.GetChanges().GetChange("r-3")!.CurrentValues["revenue"]);

        // 4. Clear cell on r-5
        int cleared = store.ClearRange(view, new DataGridCellRange(5, 0, 5, 0));
        Assert.Equal(1, cleared);
        Assert.Equal(DataGridRowState.Modified, store.GetRowState("r-5"));
        Assert.Equal("Account 5", store.GetChanges().GetChange("r-5")!.OriginalValues["name"]);
        Assert.Null(store.GetChanges().GetChange("r-5")!.CurrentValues["name"]);

        // 5. Find & Replace on r-0
        var finder = new DataGridFindController { Query = "Account 0" };
        Assert.Equal(1, finder.Search(store, view, CultureInfo.InvariantCulture));
        Assert.True(finder.ReplaceCurrent(store, view, "Renamed 0", CultureInfo.InvariantCulture));
        var change0After = store.GetChanges().GetChange("r-0")!;
        Assert.Equal(["name", "revenue"], change0After.ModifiedColumns);
        Assert.Equal(5, events.Count);
    }

    [Fact]
    public void RevertCellToBaseline_TransitionsBackToUnchanged()
    {
        var store = CreateStore(3);
        int eventCount = 0;
        store.ChangeSetChanged += _ => eventCount++;

        // Edit two columns on r-0 (including notes which was initially absent -> null baseline)
        Assert.True(store.SetCellValue("r-0", "revenue", 550m).IsValid);
        Assert.True(store.SetCellValue("r-0", "notes", "Draft").IsValid);
        Assert.Equal(DataGridRowState.Modified, store.GetRowState("r-0"));
        Assert.Equal(["revenue", "notes"], store.GetChanges().GetChange("r-0")!.ModifiedColumns);

        // Revert only revenue back to baseline (using int 100 to verify normalized comparison against decimal 100m)
        Assert.True(store.SetCellValue("r-0", "revenue", 100).IsValid);
        Assert.Equal(DataGridRowState.Modified, store.GetRowState("r-0"));
        Assert.Equal(["notes"], store.GetChanges().GetChange("r-0")!.ModifiedColumns);

        // Revert notes back to empty string (normalizes to null == baseline)
        Assert.True(store.SetCellValue("r-0", "notes", "").IsValid);
        Assert.Equal(DataGridRowState.Unchanged, store.GetRowState("r-0"));
        Assert.False(store.HasChanges);
        Assert.True(store.GetChanges().IsEmpty);
        Assert.Equal(4, eventCount);
    }

    [Fact]
    public void InsertDelete_AndAddThenDelete_LeaveExactExpectedChangeSet()
    {
        var store = CreateStore(3);

        // Insert a new row -> Added
        var added = new DataGridRow("r-new", new Dictionary<string, object?>
        {
            ["name"] = "New Co",
            ["region"] = "NA",
            ["revenue"] = 750m,
            ["owner"] = "Carol",
        });
        store.AddRow(added);
        Assert.Equal(DataGridRowState.Added, store.GetRowState("r-new"));
        var addedChange = store.GetChanges().GetChange("r-new")!;
        Assert.Equal(DataGridRowState.Added, addedChange.State);
        Assert.Empty(addedChange.OriginalValues);
        Assert.Equal("New Co", addedChange.CurrentValues["name"]);
        Assert.Equal(750m, addedChange.CurrentValues["revenue"]);

        // Editing an Added row keeps it Added with updated current values
        Assert.True(store.SetCellValue("r-new", "revenue", 850m).IsValid);
        Assert.Equal(DataGridRowState.Added, store.GetRowState("r-new"));
        Assert.Equal(850m, store.GetChanges().GetChange("r-new")!.CurrentValues["revenue"]);

        // Deleting an Added row removes it completely from the change set
        Assert.True(store.RemoveRow("r-new"));
        Assert.Equal(DataGridRowState.Unchanged, store.GetRowState("r-new"));
        Assert.False(store.HasChanges);
        Assert.True(store.GetChanges().IsEmpty);

        // Modifying then deleting a baseline row marks it Deleted with ORIGINAL baseline values
        Assert.True(store.SetCellValue("r-1", "revenue", 9999m).IsValid);
        Assert.True(store.RemoveRow("r-1"));
        Assert.Equal(DataGridRowState.Deleted, store.GetRowState("r-1"));
        var deletedChange = store.GetChanges().GetChange("r-1")!;
        Assert.Equal(DataGridRowState.Deleted, deletedChange.State);
        Assert.Equal(200m, deletedChange.OriginalValues["revenue"]);
        Assert.Equal("Account 1", deletedChange.OriginalValues["name"]);
        Assert.Empty(deletedChange.CurrentValues);
    }

    [Fact]
    public void AcceptChanges_FullAndScoped_PromotesCurrentValuesToNewBaseline()
    {
        var store = CreateStore(4);
        var events = new List<DataGridChangeSet>();
        store.ChangeSetChanged += events.Add;

        // Modify r-0, modify r-1, delete r-2, add r-new
        store.SetCellValue("r-0", "revenue", 150m);
        store.SetCellValue("r-1", "revenue", 250m);
        store.RemoveRow("r-2");
        store.AddRow(new DataGridRow("r-new", new Dictionary<string, object?> { ["name"] = "Added", ["revenue"] = 50m }));

        var beforeAccept = store.GetChanges();
        Assert.Equal(4, beforeAccept.Count);
        Assert.Single(beforeAccept.Added);
        Assert.Equal(2, beforeAccept.Modified.Count);
        Assert.Single(beforeAccept.Deleted);

        // Scoped AcceptChanges for r-0 and r-2 only
        store.AcceptChanges(["r-0", "r-2", "r-3"]); // r-3 is unchanged and ignored
        Assert.Equal(DataGridRowState.Unchanged, store.GetRowState("r-0"));
        Assert.Equal(DataGridRowState.Unchanged, store.GetRowState("r-2"));
        Assert.Equal(DataGridRowState.Modified, store.GetRowState("r-1"));
        Assert.Equal(DataGridRowState.Added, store.GetRowState("r-new"));
        Assert.Equal(2, store.GetChanges().Count);

        // Editing r-0 back to 100m now differs from its newly accepted baseline (150m)
        store.SetCellValue("r-0", "revenue", 100m);
        var r0After = store.GetChanges().GetChange("r-0")!;
        Assert.Equal(DataGridRowState.Modified, r0After.State);
        Assert.Equal(150m, r0After.OriginalValues["revenue"]);
        Assert.Equal(100m, r0After.CurrentValues["revenue"]);

        // Full AcceptChanges promotes all remaining changes (including r-new) to baseline
        store.AcceptChanges();
        Assert.False(store.HasChanges);
        Assert.True(store.GetChanges().IsEmpty);
        Assert.Equal(DataGridRowState.Unchanged, store.GetRowState("r-0"));
        Assert.Equal(DataGridRowState.Unchanged, store.GetRowState("r-1"));
        Assert.Equal(DataGridRowState.Unchanged, store.GetRowState("r-new"));

        // Calling AcceptChanges again when clean is a no-op (no extra event)
        int countBeforeNoOp = events.Count;
        store.AcceptChanges();
        store.AcceptChanges(["r-0"]);
        Assert.Equal(countBeforeNoOp, events.Count);

        // Subsequent edit on promoted r-new tracks against accepted baseline
        store.SetCellValue("r-new", "revenue", 75m);
        var newMod = store.GetChanges().GetChange("r-new")!;
        Assert.Equal(DataGridRowState.Modified, newMod.State);
        Assert.Equal(50m, newMod.OriginalValues["revenue"]);
        Assert.Equal(75m, newMod.CurrentValues["revenue"]);
    }

    [Fact]
    public void RejectChanges_FullAndScoped_RestoresBaselineValuesRowsAndOrder()
    {
        var store = CreateStore(4);
        var cellEvents = new List<(IReadOnlyList<DataGridCellChange> Changes, DataGridChangeReason Reason)>();
        store.CellsChanged += (c, r) => cellEvents.Add((c, r));

        // Modify r-0 and r-1, modify-then-delete r-2, add r-new at index 0
        store.SetCellValue("r-0", "revenue", 111m);
        store.SetCellValue("r-0", "notes", "Temp note");
        store.SetCellValue("r-1", "name", "Changed 1");
        store.SetCellValue("r-2", "revenue", 999m);
        store.RemoveRow("r-2");
        store.InsertRow(0, new DataGridRow("r-new", new Dictionary<string, object?> { ["name"] = "Temp", ["revenue"] = 10m }));

        // Scoped reject on r-1 and r-new only
        store.RejectChanges(["r-1", "r-new"]);
        Assert.Equal(DataGridRowState.Unchanged, store.GetRowState("r-1"));
        Assert.Equal("Account 1", store.GetValue("r-1", "name"));
        Assert.Null(store.GetRow("r-new"));
        Assert.Equal(DataGridRowState.Unchanged, store.GetRowState("r-new"));
        Assert.Equal(DataGridRowState.Modified, store.GetRowState("r-0"));
        Assert.Equal(DataGridRowState.Deleted, store.GetRowState("r-2"));
        Assert.Equal(DataGridChangeReason.Reject, cellEvents[^1].Reason);

        // Full reject restores r-0 (including clearing extra key) and restores r-2 with original baseline value & position
        store.RejectChanges();
        Assert.False(store.HasChanges);
        Assert.Equal(4, store.RowCount);
        Assert.Equal(["r-0", "r-1", "r-2", "r-3"], store.Rows.Select(r => r.Id).ToArray());
        Assert.Equal(100m, store.GetValue("r-0", "revenue"));
        Assert.Null(store.GetValue("r-0", "notes"));
        Assert.False(store.GetRow("r-0")!.ContainsKey("notes"));
        Assert.Equal(DataGridRowPinSide.Top, store.GetRow("r-0")!.PinSide);
        Assert.Equal(300m, store.GetValue("r-2", "revenue"));
        Assert.Equal("Account 2", store.GetValue("r-2", "name"));
    }

    [Fact]
    public void UndoRedo_CoherenceAndIndependenceFromChangeTracking()
    {
        var store = CreateStore(3);

        // Edit -> Undo -> Redo
        store.SetCellValue("r-0", "revenue", 500m);
        Assert.Equal(DataGridRowState.Modified, store.GetRowState("r-0"));
        store.Undo();
        Assert.Equal(DataGridRowState.Unchanged, store.GetRowState("r-0"));
        Assert.False(store.HasChanges);
        store.Redo();
        Assert.Equal(DataGridRowState.Modified, store.GetRowState("r-0"));

        // Delete a Modified row -> Undo restores Modified -> Undo again restores Unchanged
        store.RemoveRow("r-0");
        Assert.Equal(DataGridRowState.Deleted, store.GetRowState("r-0"));
        store.Undo();
        Assert.Equal(DataGridRowState.Modified, store.GetRowState("r-0"));
        Assert.Equal(500m, store.GetValue("r-0", "revenue"));
        store.Undo();
        Assert.Equal(DataGridRowState.Unchanged, store.GetRowState("r-0"));
        Assert.False(store.HasChanges);

        // Add row -> Undo removes from change set -> Redo marks Added again
        store.AddRow(new DataGridRow("r-add", new Dictionary<string, object?> { ["name"] = "Added", ["revenue"] = 10m }));
        Assert.Equal(DataGridRowState.Added, store.GetRowState("r-add"));
        store.Undo();
        Assert.Equal(DataGridRowState.Unchanged, store.GetRowState("r-add"));
        Assert.False(store.HasChanges);
        store.Redo();
        Assert.Equal(DataGridRowState.Added, store.GetRowState("r-add"));

        // Independence: ClearHistory does NOT lose tracked changes
        store.SetCellValue("r-1", "revenue", 777m);
        store.ClearHistory();
        Assert.False(store.CanUndo);
        Assert.Equal(DataGridRowState.Added, store.GetRowState("r-add"));
        Assert.Equal(DataGridRowState.Modified, store.GetRowState("r-1"));
        Assert.Equal(2, store.GetChanges().Count);

        // Independence + coherence: AcceptChanges keeps Undo stack intact; Undoing past accepted baseline marks Modified!
        store.SetCellValue("r-2", "revenue", 888m);
        store.AcceptChanges();
        Assert.False(store.HasChanges);
        Assert.True(store.CanUndo);

        store.Undo(); // reverts r-2 from accepted 888m back to 300m
        Assert.Equal(DataGridRowState.Modified, store.GetRowState("r-2"));
        var undoDiff = store.GetChanges().GetChange("r-2")!;
        Assert.Equal(888m, undoDiff.OriginalValues["revenue"]);
        Assert.Equal(300m, undoDiff.CurrentValues["revenue"]);

        store.Redo(); // returns r-2 to accepted 888m -> Unchanged
        Assert.Equal(DataGridRowState.Unchanged, store.GetRowState("r-2"));
        Assert.False(store.HasChanges);
    }

    [Fact]
    public void RejectedValidation_DoesNotCreateChangeOrRaiseEvent()
    {
        var store = CreateStore(3);
        int changeEvents = 0;
        store.ChangeSetChanged += _ => changeEvents++;

        // Direct SetCellValue fails column validator (revenue < 0)
        DataGridValidationResult res = store.SetCellValue("r-0", "revenue", -50m);
        Assert.False(res.IsValid);
        Assert.False(store.HasChanges);
        Assert.Equal(DataGridRowState.Unchanged, store.GetRowState("r-0"));
        Assert.Equal(0, changeEvents);

        // ApplyCellChanges skips invalid cells and creates no change when all fail
        int applied = store.ApplyCellChanges([("r-0", "revenue", -10m), ("r-1", "region", "INVALID_REGION")]);
        Assert.Equal(0, applied);
        Assert.False(store.HasChanges);
        Assert.Equal(0, changeEvents);

        // Edit session commit rejected by validation creates no change
        var view = DataGridView.Build(store);
        var session = new DataGridEditSession();
        Assert.True(session.Begin(store, view, 0, 2, "-100", CultureInfo.InvariantCulture));
        Assert.False(session.Commit(store, CultureInfo.InvariantCulture).IsValid);
        Assert.False(store.HasChanges);
        Assert.Equal(0, changeEvents);
    }

    [Fact]
    public void RowState_PreservedAcrossSortFilterGroupAndVirtualization()
    {
        var store = CreateStore(30);
        store.SetCellValue("r-2", "revenue", 50000m);
        store.SetCellValue("r-15", "name", "Updated 15");
        store.AddRow(new DataGridRow("r-extra", new Dictionary<string, object?>
        {
            ["name"] = "Extra Account",
            ["region"] = "EMEA",
            ["revenue"] = 25000m,
            ["owner"] = "Carol",
        }));
        store.RemoveRow("r-5");

        // Build sorted, filtered, and grouped view
        var view = DataGridView.Build(store, new DataGridViewQuery
        {
            Sorts = [new DataGridSort("revenue", DataGridSortDirection.Descending)],
            Filters = new Dictionary<string, DataGridFilter> { ["region"] = new("=EMEA") },
            GroupBy = ["owner"],
        });

        Assert.True(view.IsGrouped);
        Assert.Contains(view.DisplayRows, r => r.Id == "r-extra");
        // r-2 is filtered out (region=APAC), yet its state remains attached to row identity
        Assert.DoesNotContain(view.DisplayRows, r => r.Id == "r-2");
        Assert.Equal(DataGridRowState.Modified, store.GetRowState("r-2"));
        Assert.Equal(DataGridRowState.Modified, store.GetRowState("r-15"));
        Assert.Equal(DataGridRowState.Added, store.GetRowState("r-extra"));
        Assert.Equal(DataGridRowState.Deleted, store.GetRowState("r-5"));

        // Verify mounted DataGrid renders data-row-state attributes accurately across sorting & virtualization
        using var host = new ProductivityHost(1200, 400);
        var grid = new AwA.Arc.DataGrid.DataGrid { Store = store, Height = 300f };
        host.Mount(grid);

        // r-0 is pinned top (Unchanged), r-2 is Modified -> should carry data-row-state="modified"
        var modifiedRows = host.FindAll(e => e.GetAttribute("data-slot") == "arc-datagrid-row" && e.GetAttribute("data-row-state") == "modified");
        Assert.NotEmpty(modifiedRows);

        grid.AcceptChanges();
        host.Frame();
        Assert.Empty(host.FindAll(e => e.GetAttribute("data-slot") == "arc-datagrid-row" && e.GetAttribute("data-row-state") is not null));
    }

    [Fact]
    public async Task LoadRows_AndRemoteReload_ResetBaselineWithoutFalseModifications()
    {
        var store = CreateStore(3);
        var changeEvents = new List<DataGridChangeSet>();
        store.ChangeSetChanged += changeEvents.Add;

        // Baseline LoadRows when clean does not fire false ChangeSetChanged
        store.LoadRows([
            new DataGridRow("b-1", new Dictionary<string, object?> { ["name"] = "Base 1", ["revenue"] = 10m }),
            new DataGridRow("b-2", new Dictionary<string, object?> { ["name"] = "Base 2", ["revenue"] = 20m }),
        ]);
        Assert.False(store.HasChanges);
        Assert.Empty(changeEvents);

        // Mutate, then LoadRows clears pending changes and resets baseline
        store.SetCellValue("b-1", "revenue", 99m);
        Assert.True(store.HasChanges);
        Assert.Single(changeEvents);

        store.LoadRows([
            new DataGridRow("b-1", new Dictionary<string, object?> { ["name"] = "Base 1", ["revenue"] = 500m }),
        ]);
        Assert.False(store.HasChanges);
        Assert.Equal(DataGridRowState.Unchanged, store.GetRowState("b-1"));
        Assert.Equal(2, changeEvents.Count);
        Assert.True(changeEvents[^1].IsEmpty);

        // Remote reload via DataGrid resets baseline cleanly
        int serverVersion = 1;
        var remote = new FakeRemoteSource(_ =>
        [
            new DataGridRow("srv-1", new Dictionary<string, object?> { ["name"] = $"Server v{serverVersion}", ["revenue"] = 100m * serverVersion }),
            new DataGridRow("srv-2", new Dictionary<string, object?> { ["name"] = "Server 2", ["revenue"] = 200m }),
        ]);

        using var host = new ProductivityHost(1000, 500);
        var remoteStore = CreateStore(0);
        var grid = new AwA.Arc.DataGrid.DataGrid
        {
            Store = remoteStore,
            RemoteSource = remote,
        };
        host.Mount(grid);
        await grid.ReloadRemoteAsync();
        host.Frame();

        Assert.False(grid.HasChanges);
        Assert.Equal(DataGridRowState.Unchanged, grid.GetRowState("srv-1"));

        // Local edit makes srv-1 Modified, then remote reload resets baseline to server v2
        remoteStore.SetCellValue("srv-1", "revenue", 999m);
        Assert.True(grid.HasChanges);
        Assert.Equal(DataGridRowState.Modified, grid.GetRowState("srv-1"));

        serverVersion = 2;
        await grid.ReloadRemoteAsync();
        host.Frame();

        Assert.False(grid.HasChanges);
        Assert.Equal(DataGridRowState.Unchanged, grid.GetRowState("srv-1"));
        Assert.Equal(200m, remoteStore.GetValue("srv-1", "revenue"));
    }

    [Fact]
    public void DataGridUi_LookupCommit_TracksModified_AndRejectChangesKeepsFocusValidationSelectionCoherent()
    {
        var store = CreateStore(3);
        store.RowValidator = row =>
        {
            if (row["owner"] is string o && o == "Bob" && row["revenue"] is decimal rev && rev > 500m)
            {
                return [new DataGridCellError(row.Id, "revenue", "Bob revenue exceeds 500")];
            }
            return Array.Empty<DataGridCellError>();
        };

        var observedChangeSets = new List<DataGridChangeSet>();
        using var host = new ProductivityHost(1200, 600);
        var grid = new AwA.Arc.DataGrid.DataGrid
        {
            Store = store,
            ShowValidationErrors = true,
            OnChangeSetChanged = observedChangeSets.Add,
        };
        host.Mount(grid);

        // 1. Lookup commit via UI: double-click owner cell on r-0 (Alice), type "B" to filter lookup options, click "Bob"
        var ownerCell = host.FindAll(e => e.GetAttribute("role") == "gridcell" && e.GetAttribute("data-col-key") == "owner")[0];
        host.Click(ownerCell);
        host.Click(ownerCell);
        host.Frame();

        // Editor has "Alice" selected; typing "B" replaces the draft so LookupProvider returns "Bob"
        host.Root.Input.DispatchTextInput("B");
        host.Frame();

        var bobOption = Assert.Single(host.FindAll(e => e is ButtonElement && e.TextContent == "Bob"));
        host.Click(bobOption);
        host.Frame();

        Assert.Equal("Bob", store.GetValue("r-0", "owner"));
        Assert.Equal(DataGridRowState.Modified, grid.GetRowState("r-0"));
        Assert.True(grid.HasChanges);
        Assert.NotEmpty(observedChangeSets);
        Assert.Equal("Alice", grid.GetChanges().GetChange("r-0")!.OriginalValues["owner"]);
        Assert.Equal("Bob", grid.GetChanges().GetChange("r-0")!.CurrentValues["owner"]);

        // 2. Trigger row validation error on r-0 (Bob + revenue 800 > 500)
        Assert.True(store.SetCellValue("r-0", "revenue", 800m).IsValid);
        host.Frame();
        Assert.Single(host.FindAll(e => e.GetAttribute("data-slot") == "arc-datagrid-validation-summary"));

        // 3. Add a row and check it in selection
        var added = new DataGridRow("r-added", new Dictionary<string, object?> { ["name"] = "Temp", ["revenue"] = 50m, ["owner"] = "Alice" });
        store.AddRow(added);
        grid.Selection.SetRowChecked("r-added", true);
        host.Frame();
        Assert.Contains("r-added", grid.Selection.SelectedRowIds);

        // 4. Open inline editor on r-0 name cell so editor has focus
        var nameCell = host.FindAll(e => e.GetAttribute("role") == "gridcell" && e.GetAttribute("data-col-key") == "name")[0];
        host.Click(nameCell);
        host.Click(nameCell);
        host.Frame();
        var editor = Assert.Single(host.FindAll(e => e.GetAttribute("aria-label") == "Edit Name"));
        Assert.Same(editor, host.Root.FocusManager.FocusedElement);

        // 5. RejectChanges must cancel active edit, restore focus to grid viewport, clear validation summary, remove Added row & its checked selection, and revert Modified row
        grid.RejectChanges();
        host.Frame();

        Assert.False(grid.HasChanges);
        Assert.Equal(DataGridRowState.Unchanged, grid.GetRowState("r-0"));
        Assert.Equal("Alice", store.GetValue("r-0", "owner"));
        Assert.Equal(100m, store.GetValue("r-0", "revenue"));
        Assert.Null(store.GetRow("r-added"));
        Assert.DoesNotContain("r-added", grid.Selection.SelectedRowIds);
        Assert.Empty(host.FindAll(e => e.GetAttribute("aria-label") == "Edit Name"));
        Assert.Empty(host.FindAll(e => e.GetAttribute("data-slot") == "arc-datagrid-validation-summary"));
        Assert.Equal("grid", host.Root.FocusManager.FocusedElement?.GetAttribute("role"));

        // 6. Scoped RejectChanges cancels active edit only when its row is targeted
        store.SetCellValue("r-0", "revenue", 222m);
        store.SetCellValue("r-1", "revenue", 333m);
        host.Frame();

        var r0NameCell = host.FindAll(e => e.GetAttribute("role") == "gridcell" && e.GetAttribute("data-col-key") == "name")[0];
        host.Click(r0NameCell);
        host.Click(r0NameCell);
        host.Frame();
        Assert.Single(host.FindAll(e => e.GetAttribute("aria-label") == "Edit Name"));

        // Rejecting r-1 keeps r-0 edit and r-0 Modified state intact
        grid.RejectChanges(["r-1"]);
        host.Frame();
        Assert.Equal(DataGridRowState.Unchanged, grid.GetRowState("r-1"));
        Assert.Equal(200m, store.GetValue("r-1", "revenue"));
        Assert.Equal(DataGridRowState.Modified, grid.GetRowState("r-0"));
        Assert.Single(host.FindAll(e => e.GetAttribute("aria-label") == "Edit Name"));

        // Rejecting r-0 cancels r-0's active edit, restores focus to grid, and reverts r-0
        grid.RejectChanges(["r-0"]);
        host.Frame();
        Assert.False(grid.HasChanges);
        Assert.Equal(100m, store.GetValue("r-0", "revenue"));
        Assert.Empty(host.FindAll(e => e.GetAttribute("aria-label") == "Edit Name"));
        Assert.Equal("grid", host.Root.FocusManager.FocusedElement?.GetAttribute("role"));
    }
}
