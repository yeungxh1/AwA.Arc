using System.Globalization;
using AwAUI;
using AwAUI.Platform;
using AwAUI.UI;

namespace AwA.Arc.Track3.Tests.Issue24TablesBarcode;

[Collection("Track3Theme")]
public sealed class TreeTableIssue24Tests
{
    private static readonly TreeTableColumn[] s_aggColumns =
    [
        new("name", "Name", Sortable: true),
        new("hours", "Hours", AlignRight: true, Sortable: true, Aggregate: TreeTableAggregateKind.Sum),
        new("avg", "Avg", AlignRight: true, Aggregate: TreeTableAggregateKind.Avg),
        new("min", "Min", AlignRight: true, Aggregate: TreeTableAggregateKind.Min),
        new("max", "Max", AlignRight: true, Aggregate: TreeTableAggregateKind.Max),
        new("items", "Count", AlignRight: true, Aggregate: TreeTableAggregateKind.Count),
        new("note", "Summary", Aggregate: TreeTableAggregateKind.Custom, AggregateReducer: desc => $"{desc.Count} nodes"),
    ];

    private static void DispatchKey(Track3Host host, Element el, PhysicalKey key, string keyName, KeyModifiers modifiers = KeyModifiers.None)
    {
        el.Focus();
        host.Frame();
        host.Root.Input.DispatchKey(new RawKeyEvent(RawKeyEventType.Down, key, modifiers, false, 0, TimeSpan.Zero, keyName));
        host.Root.Input.DispatchKey(new RawKeyEvent(RawKeyEventType.Up, key, modifiers, false, 0, TimeSpan.FromMilliseconds(10), keyName));
        host.Frame();
    }

    [Fact]
    public async Task TreeTable_LazyLoading_HandlesLoadingErrorRetry_AndPreservesExpansionAcrossReload()
    {
        using var host = new Track3Host(width: 820f, height: 540f);
        TreeTable? table = null;
        int attempts = 0;
        var pending = new TaskCompletionSource<IReadOnlyList<TreeTableRow>>();

        var rows = new[]
        {
            new TreeTableRow("remote", new Dictionary<string, string> { ["name"] = "Remote Folder", ["hours"] = "0" }, HasChildren: true),
        };

        host.Mount(new TreeTable
        {
            Columns = [new("name", "Name"), new("hours", "Hours", AlignRight: true, Aggregate: TreeTableAggregateKind.Sum)],
            Rows = rows,
            MotionLevelOverride = ArcMotionLevel.Off,
            LoadChildrenAsync = (row, _) =>
            {
                attempts++;
                if (attempts == 1)
                {
                    return pending.Task; // Stay in Loading until we fault it
                }
                if (attempts == 2)
                {
                    return Task.FromResult<IReadOnlyList<TreeTableRow>>(
                    [
                        new("sub", new Dictionary<string, string> { ["name"] = "Subgroup" }, Children:
                        [
                            new("leaf-1", new Dictionary<string, string> { ["name"] = "Task 1", ["hours"] = "4" }),
                            new("leaf-2", new Dictionary<string, string> { ["name"] = "Task 2", ["hours"] = "6" }),
                        ]),
                    ]);
                }
                return Task.FromResult<IReadOnlyList<TreeTableRow>>(
                [
                    new("sub", new Dictionary<string, string> { ["name"] = "Subgroup (Reloaded)" }, Children:
                    [
                        new("leaf-1", new Dictionary<string, string> { ["name"] = "Task 1", ["hours"] = "10" }),
                        new("leaf-2", new Dictionary<string, string> { ["name"] = "Task 2", ["hours"] = "15" }),
                    ]),
                ]);
            },
            OnReady = t => table = t,
        });

        Assert.NotNull(table);
        Assert.Equal(1, table!.TotalVisibleRowCount);
        Assert.Equal(TreeNodeLoadState.Idle, table.GetLoadState("remote"));

        // Expanding triggers async load -> Loading row shown
        table.ExpandRow("remote");
        host.Frame();
        Assert.Equal(TreeNodeLoadState.Loading, table.GetLoadState("remote"));
        Assert.NotNull(host.FindBySlot("arc-tree-table-loading-row"));

        // Fail first attempt -> Error row + Retry button shown
        pending.SetException(new InvalidOperationException("Network timeout"));
        await Task.Delay(25);
        host.Frame();
        Assert.Equal(TreeNodeLoadState.Error, table.GetLoadState("remote"));
        Assert.Equal("Network timeout", table.GetLoadError("remote"));
        Assert.NotNull(host.FindBySlot("arc-tree-table-error-row"));
        var retryBtn = host.FindBySlot("arc-tree-table-retry");
        Assert.NotNull(retryBtn);

        // Click Retry -> succeeds, renders children, and rolls up aggregate hours (4+6 = 10)
        host.Click(retryBtn!);
        await Task.Delay(25);
        host.Frame();
        Assert.Equal(TreeNodeLoadState.Loaded, table.GetLoadState("remote"));
        Assert.Equal(2, table.TotalVisibleRowCount); // remote + sub
        Assert.Equal("10", table.GetAggregatedValue("remote", "hours"));

        // Expand nested child "sub", then reload "remote" -> expansion of "sub" is preserved and roll-up updates to 25!
        table.ExpandRow("sub");
        host.Frame();
        Assert.Equal(4, table.TotalVisibleRowCount); // remote + sub + leaf-1 + leaf-2

        await table.ReloadChildrenAsync("remote");
        host.Frame();
        Assert.Equal(4, table.TotalVisibleRowCount);
        Assert.Equal("25", table.GetAggregatedValue("remote", "hours"));
        Assert.Equal("25", table.GetAggregatedValue("sub", "hours"));
    }

    [Fact]
    public void TreeTable_SubtreeRollupAggregates_ComputeWithoutDoubleCounting_AndLiveUpdate()
    {
        using var host = new Track3Host(width: 900f, height: 520f);
        TreeTable? table = null;

        TreeTableRow[] MakeTree(string v2) =>
        [
            new("root", new Dictionary<string, string> { ["name"] = "Project", ["hours"] = "999" }, Children:
            [
                new("team-a", new Dictionary<string, string> { ["name"] = "Team A", ["hours"] = "500" }, Children:
                [
                    new("t1", new Dictionary<string, string> { ["name"] = "T1", ["hours"] = "10", ["avg"] = "10", ["min"] = "10", ["max"] = "10" }),
                    new("t2", new Dictionary<string, string> { ["name"] = "T2", ["hours"] = v2, ["avg"] = v2, ["min"] = v2, ["max"] = v2 }),
                ]),
                new("t3", new Dictionary<string, string> { ["name"] = "T3", ["hours"] = "30", ["avg"] = "30", ["min"] = "30", ["max"] = "30" }),
            ]),
        ];

        host.Mount(new TreeTable
        {
            Columns = s_aggColumns,
            Rows = MakeTree("20"),
            DefaultExpandedIds = ["root", "team-a"],
            MotionLevelOverride = ArcMotionLevel.Off,
            OnReady = t => table = t,
        });

        Assert.NotNull(table);
        // Leaves are 10, 20, 30 (intermediate team-a="500" and root="999" are NOT double-counted!)
        Assert.Equal("30", table!.GetAggregatedValue("team-a", "hours"));
        Assert.Equal("60", table.GetAggregatedValue("root", "hours"));
        Assert.Equal("20", table.GetAggregatedValue("root", "avg"));
        Assert.Equal("10", table.GetAggregatedValue("root", "min"));
        Assert.Equal("30", table.GetAggregatedValue("root", "max"));
        Assert.Equal("3", table.GetAggregatedValue("root", "items"));
        Assert.Equal("4 nodes", table.GetAggregatedValue("root", "note"));

        var aggCells = host.FindAll(e => e.GetAttribute("data-aggregated") == "true");
        Assert.True(aggCells.Count >= 6);

        // Live update with new Rows (t2 = 50 -> root sum = 90, avg = 30, max = 50)
        host.Mount(new TreeTable
        {
            Columns = s_aggColumns,
            Rows = MakeTree("50"),
            DefaultExpandedIds = ["root", "team-a"],
            MotionLevelOverride = ArcMotionLevel.Off,
            OnReady = t => table = t,
        });
        Assert.Equal("60", table.GetAggregatedValue("team-a", "hours"));
        Assert.Equal("90", table.GetAggregatedValue("root", "hours"));
        Assert.Equal("30", table.GetAggregatedValue("root", "avg"));
        Assert.Equal("50", table.GetAggregatedValue("root", "max"));
    }

    [Fact]
    public void TreeTable_ReadOnlyMode_BlocksSelectionChanges_WhileKeepingExpandAndKeyboardNavIntact()
    {
        using var host = new Track3Host(width: 760f, height: 520f);
        TreeTable? table = null;
        int selectionChanges = 0;

        var rows = new[]
        {
            new TreeTableRow("p1", new Dictionary<string, string> { ["name"] = "Parent 1" }, Children:
            [
                new("c1", new Dictionary<string, string> { ["name"] = "Child 1" }),
            ]),
            new TreeTableRow("p2", new Dictionary<string, string> { ["name"] = "Parent 2" }, Disabled: true),
        };

        host.Mount(new TreeTable
        {
            Columns = [new("name", "Name")],
            Rows = rows,
            Selectable = true,
            ReadOnly = true,
            SelectedIds = ["p1"],
            SelectedIdsChanged = _ => selectionChanges++,
            MotionLevelOverride = ArcMotionLevel.Off,
            OnReady = t => table = t,
        });

        Assert.NotNull(table);
        var grid = host.FindBySlot("arc-tree-table");
        Assert.Equal("true", grid!.GetAttribute("aria-readonly"));
        Assert.Equal("true", grid.GetAttribute("data-readonly"));

        // Distinct from Disabled: ReadOnly non-disabled row p1 is NOT dimmed with pointer-events-none!
        var domRows = host.FindAll(e => e.GetAttribute("data-slot") == "arc-tree-table-row");
        Assert.DoesNotContain("pointer-events-none", domRows[0].GetAttribute("class") ?? "", StringComparison.Ordinal);
        Assert.Contains("pointer-events-none", domRows[1].GetAttribute("class") ?? "", StringComparison.Ordinal);

        // Checkbox click, select-all click, Space, Ctrl+A, ClearSelection all blocked
        var cb = host.FindAll(e => e.GetAttribute("data-slot") == "arc-tree-table-checkbox")[0];
        Assert.Equal("true", cb.GetAttribute("aria-disabled"));
        host.Click(cb);
        host.Click(host.FindBySlot("arc-tree-table-select-all")!);
        DispatchKey(host, domRows[0], PhysicalKey.Space, " ");
        DispatchKey(host, domRows[0], PhysicalKey.KeyA, "a", KeyModifiers.Control);
        table!.ClearSelection();
        Assert.Equal(0, selectionChanges);
        Assert.Equal(TreeTableCheckState.Checked, table.GetCheckState("p1"));

        // Expand/collapse & keyboard navigation still work!
        DispatchKey(host, domRows[0], PhysicalKey.ArrowRight, "ArrowRight");
        Assert.Equal(3, table.TotalVisibleRowCount);
        DispatchKey(host, domRows[0], PhysicalKey.ArrowDown, "ArrowDown");
        Assert.Equal("c1", table.FocusedRowId);
    }

    [Fact]
    public void Issue42_TreeTable_CustomCellTemplate_InlineEditing_Validation_UndoRedo_AndFocusRestore()
    {
        var committed = new List<(string RowId, string ColKey, string OldVal, string NewVal)>();
        TreeTable? table = null;

        var columns = new TreeTableColumn[]
        {
            new("name", "Account", Editable: true, CellTemplate: ctx =>
                new Span { Class = "font-semibold", Children = [new Text($"[BOM] {ctx.Value}")] }),
            new(
                "qty",
                "Qty",
                AlignRight: true,
                Editable: true,
                Validator: (_, val) => int.TryParse(val, out int n) && n > 0 ? null : "Must be > 0",
                CellEditorTemplate: ctx => new Input
                {
                    Value = ctx.DraftValue,
                    Class = "h-7 w-20 border border-accent px-1 text-xs",
                    OnInput = e => ctx.SetDraft(e.Value),
                    Rest = new AttributeDictionary { ["data-slot"] = "custom-qty-editor" },
                }),
        };

        var rows = new TreeTableRow[]
        {
            new("bom-1", new Dictionary<string, string> { ["name"] = "Chassis", ["qty"] = "2" },
            [
                new("bom-1-a", new Dictionary<string, string> { ["name"] = "Bolt M6", ["qty"] = "12" }),
            ]),
        };

        using var host = new Track3Host();
        host.Mount(new TreeTable
        {
            Columns = columns,
            Rows = rows,
            DefaultExpandedIds = ["bom-1"],
            OnCellCommit = e => committed.Add((e.Row.Id, e.Column.Key, e.OldValue, e.NewValue)),
            OnReady = t => table = t,
        });

        Assert.NotNull(table);
        // 1. Custom CellTemplate renders in tree column while keeping hierarchy intact
        var rowEls = host.FindAll(e => e.GetAttribute("data-slot") == "arc-tree-table-row");
        Assert.Equal(2, rowEls.Count);
        Assert.Contains("[BOM] Chassis", rowEls[0].TextContent, StringComparison.Ordinal);
        Assert.Contains("[BOM] Bolt M6", rowEls[1].TextContent, StringComparison.Ordinal);

        // 2. Custom CellEditorTemplate + Validator blocks invalid commit and shows inline error
        Assert.True(table!.BeginEdit("bom-1-a", "qty"));
        host.Frame();
        Assert.NotNull(host.FindBySlot("custom-qty-editor"));
        table.SetEditDraft("-5");
        Assert.False(table.CommitEdit());
        host.Frame();
        Assert.Equal("Must be > 0", table.EditingError);
        Assert.NotNull(host.FindBySlot("arc-tree-table-cell-error"));
        Assert.True(table.IsEditing);

        // 3. Valid draft commits cleanly, fires OnCellCommit, updates rendered cell, and supports Undo/Redo
        table.SetEditDraft("24");
        Assert.True(table.CommitEdit());
        host.Frame();
        Assert.False(table.IsEditing);
        Assert.Single(committed);
        Assert.Equal(("bom-1-a", "qty", "12", "24"), committed[0]);
        Assert.Equal("24", table.ResolveCellValue(rows[0].Children![0], "qty"));

        Assert.True(table.CanUndo);
        Assert.True(table.Undo());
        host.Frame();
        Assert.Equal("12", table.ResolveCellValue(rows[0].Children![0], "qty"));
        Assert.True(table.CanRedo);
        Assert.True(table.Redo());
        host.Frame();
        Assert.Equal("24", table.ResolveCellValue(rows[0].Children![0], "qty"));

        // 4. CancelEdit discards draft and keeps committed value
        Assert.True(table.BeginEdit("bom-1", "name"));
        host.Frame();
        Assert.NotNull(host.FindBySlot("arc-tree-table-cell-editor"));
        table.SetEditDraft("Unsaved Rename");
        table.CancelEdit();
        host.Frame();
        Assert.False(table.IsEditing);
        Assert.Equal("Chassis", table.ResolveCellValue(rows[0], "name"));
    }

    [Theory]
    [InlineData("all")]
    [InlineData("default")]
    [InlineData("controlled")]
    public void ExpandedLazyNode_LoadsOnceAndShowsChildren(string mode)
    {
        using var host = new Track3Host(820, 540);
        var pending = new TaskCompletionSource<IReadOnlyList<TreeTableRow>>();
        int attempts = 0;
        var table = new TreeTable
        {
            Columns = [new("name", "Name")],
            Rows = [new("a", new Dictionary<string, string> { ["name"] = "A" }, HasChildren: true)],
            DefaultExpandedIds = mode == "default" ? ["a"] : null,
            ExpandedIds = mode == "controlled" ? ["a"] : null,
            LoadChildrenAsync = (_, _) => { attempts++; return pending.Task; },
        };
        host.Mount(table);
        if (mode == "all") table.ExpandAll();
        host.Frame();
        Assert.Equal(1, attempts);
        Assert.NotNull(host.FindBySlot("arc-tree-table-loading-row"));
        pending.SetResult([new("b", new Dictionary<string, string> { ["name"] = "B" })]);
        host.Frame();
        Assert.Equal(2, table.TotalVisibleRowCount);
        Assert.Equal(1, attempts);
    }

    [Fact]
    public void EditingSortedColumn_ReordersOnCommitUndoAndRedo()
    {
        using var host = new Track3Host(820, 540);
        var table = new TreeTable
        {
            Columns = [new("qty", "Qty", Editable: true, Sortable: true)],
            Rows =
            [
                new("a", new Dictionary<string, string> { ["qty"] = "2" }),
                new("b", new Dictionary<string, string> { ["qty"] = "1" }),
            ],
            SortKey = "qty",
            SortDirection = TreeTableSortDirection.Ascending,
        };
        host.Mount(table);
        string Order()
        {
            host.Frame();
            return string.Join(",", host.FindAll(e => e.GetAttribute("data-row-id") != null).Select(e => e.GetAttribute("data-row-id")));
        }
        Assert.Equal("b,a", Order());
        table.BeginEdit("a", "qty");
        table.SetEditDraft("0");
        Assert.True(table.CommitEdit());
        Assert.Equal("a,b", Order());
        Assert.True(table.Undo());
        Assert.Equal("b,a", Order());
        Assert.True(table.Redo());
        Assert.Equal("a,b", Order());
    }
}
