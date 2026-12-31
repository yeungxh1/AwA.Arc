using AwA.Arc;
using AwAUI;
using AwAUI.Platform;
using AwAUI.UI;

namespace AwA.Arc.Tests.Issue24Primitives;

[Collection("ArcTheme")]
public sealed class LookupAndTreeSelectTests
{
    private static LookupItem[] SampleItems(int count = 15)
    {
        var items = new LookupItem[count];
        for (int i = 0; i < count; i++)
        {
            items[i] = new LookupItem(
                Key: $"item-{i + 1}",
                Code: $"SKU-{i + 1:000}",
                Name: i == 0 ? "北京分公司" : i == 1 ? "上海研发中心" : $"Item {i + 1}",
                Mnemonic: i == 0 ? "BJFGS" : i == 1 ? "SHYFZX" : $"IT{i + 1:00}",
                Fields: new Dictionary<string, string?> { ["category"] = i % 2 == 0 ? "Hardware" : "Software" });
        }
        return items;
    }

    [Fact]
    public void Lookup_Dropdown_SearchesMnemonic_Paginates_TracksRecentAndFavorites_And_QuickCreates()
    {
        using var host = new ArcTestHost(width: 960f, height: 640f);
        Lookup? control = null;
        string? selectedKey = null;
        string? quickCreatedQuery = null;

        host.Mount(new Lookup
        {
            Items = SampleItems(12),
            Columns =
            [
                new("code", "Code", Width: "100px"),
                new("name", "Name"),
                new("category", "Category", Width: "110px"),
            ],
            PageSize = 5,
            MnemonicMatcher = (item, q) =>
                string.Equals(q, "bj", StringComparison.OrdinalIgnoreCase) && item.Key == "item-1",
            ValueChanged = v => selectedKey = v,
            OnQuickCreate = q => quickCreatedQuery = q,
            OnReady = l => control = l,
        });

        Assert.NotNull(control);
        Assert.DoesNotContain(host.Diagnostics, d => d.Code == "AW1005");

        var trigger = host.FindBySlot("arc-lookup-trigger")!;
        Assert.Equal("combobox", trigger.GetAttribute("role"));
        Assert.Equal("false", trigger.GetAttribute("aria-expanded"));

        host.Click(trigger);
        Assert.True(control!.IsOpen);
        Assert.Equal("true", host.FindBySlot("arc-lookup-trigger")!.GetAttribute("aria-expanded"));
        Assert.NotNull(host.FindBySlot("arc-lookup-grid"));
        Assert.Equal(5, host.FindAllBySlot("arc-lookup-row").Count);

        // Local pagination: next page shows items 6..10
        host.Click(host.FindBySlot("arc-lookup-next-page")!);
        var page2Rows = host.FindAllBySlot("arc-lookup-row");
        Assert.Equal("item-6", page2Rows[0].GetAttribute("data-key"));

        // Favorite toggle on first visible row
        var favBtn = host.FindAllBySlot("arc-lookup-favorite-toggle")[0];
        host.Click(favBtn);
        Assert.Equal("true", host.FindAllBySlot("arc-lookup-favorite-toggle")[0].GetAttribute("aria-pressed"));

        // Custom mnemonic callback matches "bj" -> item-1
        var search = host.FindBySlot("arc-lookup-search")!;
        host.Click(search);
        host.TypeText("bj");
        var filtered = host.FindAllBySlot("arc-lookup-row");
        Assert.Single(filtered);
        Assert.Equal("item-1", filtered[0].GetAttribute("data-key"));

        // Quick-create passes active search query
        host.Click(host.FindBySlot("arc-lookup-quick-create")!);
        Assert.Equal("bj", quickCreatedQuery);

        // Keyboard Enter selects active row, closes dropdown, and records recent
        host.KeyDown(host.FindBySlot("arc-lookup-search")!, PhysicalKey.Enter, "Enter");
        Assert.Equal("item-1", selectedKey);
        Assert.False(control.IsOpen);

        // Re-open and inspect Recent & Favorites tabs
        control.Open();
        host.Frame();
        var recentTab = host.FindAllBySlot("arc-lookup-tab").First(e => e.GetAttribute("data-tab") == "recent");
        host.Click(recentTab);
        Assert.Single(host.FindAllBySlot("arc-lookup-row"));
        Assert.Equal("item-1", host.FindAllBySlot("arc-lookup-row")[0].GetAttribute("data-key"));

        var favTab = host.FindAllBySlot("arc-lookup-tab").First(e => e.GetAttribute("data-tab") == "favorites");
        host.Click(favTab);
        Assert.Single(host.FindAllBySlot("arc-lookup-row"));
        Assert.Equal("item-6", host.FindAllBySlot("arc-lookup-row")[0].GetAttribute("data-key"));
    }

    [Fact]
    public void Lookup_Modal_MultiSelect_CommitsOnConfirm_And_DiscardsOnCancel()
    {
        using var host = new ArcTestHost(width: 960f, height: 720f);
        IReadOnlyList<string> values = Array.Empty<string>();

        host.Mount(new Lookup
        {
            Mode = LookupMode.Modal,
            SelectionMode = LookupSelectionMode.Multiple,
            Items = SampleItems(6),
            DefaultValues = ["item-1"],
            ValuesChanged = v => values = v,
        });

        host.Click(host.FindBySlot("arc-lookup-trigger")!);
        Assert.NotNull(host.FindBySlot("arc-lookup-modal"));

        var rows = host.FindAllBySlot("arc-lookup-row");
        host.Click(rows[1]); // select item-2 in modal draft
        Assert.Empty(values); // not committed yet

        host.Click(host.FindBySlot("arc-lookup-modal-cancel")!);
        Assert.Null(host.FindBySlot("arc-lookup-modal"));
        Assert.Empty(values); // discarded

        // Re-open, select item-2, confirm -> committed
        host.Click(host.FindBySlot("arc-lookup-trigger")!);
        host.Click(host.FindAllBySlot("arc-lookup-row")[1]);
        host.Click(host.FindBySlot("arc-lookup-modal-confirm")!);
        Assert.Equal(["item-1", "item-2"], values);
    }

    [Fact]
    public async Task Lookup_RemoteAsync_Debounces_And_CancelsSupersededRequests()
    {
        using var host = new ArcTestHost(width: 960f, height: 640f);
        var pending = new List<(string Query, CancellationToken Token, TaskCompletionSource<LookupPageResult> Tcs)>();
        var cancelledFlags = new List<bool>();
        Lookup? control = null;

        host.Mount(new Lookup
        {
            DebounceMs = 150,
            PageSize = 5,
            LoadAsync = async (query, ct) =>
            {
                // Run continuation synchronously on the test's UI thread so UIRoot is never mutated concurrently.
                var tcs = new TaskCompletionSource<LookupPageResult>();
                int slot = pending.Count;
                cancelledFlags.Add(false);
                ct.Register(() => cancelledFlags[slot] = true);
                pending.Add((query.SearchText, ct, tcs));
                return await tcs.Task;
            },
            OnReady = l => control = l,
        });

        control!.Open();
        host.Frame();
        Assert.Single(pending); // initial immediate load
        pending[0].Tcs.SetResult(new LookupPageResult(SampleItems(3), 3));
        host.Frame();

        // First typed query starts debounce timer (NOT dispatched yet)
        var search = host.FindBySlot("arc-lookup-search")!;
        host.Click(search);
        host.TypeText("a");
        host.AdvanceClock(80);
        Assert.Single(pending); // still debouncing

        // Second typed query resets debounce
        host.TypeText("b");
        host.AdvanceClock(160);
        Assert.Equal(2, pending.Count);
        Assert.Equal("ab", pending[1].Query);

        // Next page cancels in-flight "ab" query
        pending[1].Tcs.TrySetResult(new LookupPageResult(SampleItems(5), 20));
        // Wait: trigger a fresh in-flight query then cancel by changing search immediately
        host.TypeText("c");
        host.AdvanceClock(160);
        Assert.Equal(3, pending.Count);
        Assert.False(cancelledFlags[2]);

        host.TypeText("d");
        host.AdvanceClock(160);
        Assert.True(cancelledFlags[2]); // superseded request cancelled!
        Assert.Equal(4, pending.Count);
        pending[3].Tcs.SetResult(new LookupPageResult([new LookupItem("x", "X1", "Final Match")], 1));
        host.Frame();

        Assert.Single(host.FindAllBySlot("arc-lookup-row"));
        Assert.Equal("x", host.FindAllBySlot("arc-lookup-row")[0].GetAttribute("data-key"));
    }

    [Fact]
    public void TreeSelect_LazyLoadsChildren_HandlesErrorRetry_HighlightsMatches_And_SetsAriaChecked()
    {
        using var host = new ArcTestHost(width: 720f, height: 600f);
        // Completing these runs the continuations on the test's UI thread, so UIRoot is never mutated concurrently.
        var pending = new List<TaskCompletionSource<IReadOnlyList<TreeSelectNode>>>();
        IReadOnlyList<string> selected = Array.Empty<string>();

        var roots = new TreeSelectNode[]
        {
            new("dept", "Department") { HasChildren = true },
            new("ops", "Operations", Children: [new("ops-a", "Ops Alpha"), new("ops-b", "Ops Beta")]),
        };

        host.Mount(new TreeSelect
        {
            Nodes = roots,
            SelectionMode = TreeSelectMode.Multiple,
            CheckStrategy = TreeSelectCheckStrategy.Leaves,
            ExpandDepth = 0,
            ValuesChanged = v => selected = v,
            LoadChildrenAsync = (node, ct) =>
            {
                pending.Add(new TaskCompletionSource<IReadOnlyList<TreeSelectNode>>());
                return pending[^1].Task;
            },
        });

        Assert.DoesNotContain(host.Diagnostics, d => d.Code == "AW1005");

        host.Click(host.FindBySlot("arc-tree-select-trigger")!);
        // First click on toggle triggers failing lazy load
        host.Click(host.FindAllBySlot("arc-tree-select-toggle")[0]);
        Assert.Single(pending);
        pending[0].SetException(new InvalidOperationException("Network error"));
        host.Frame();
        Assert.NotNull(host.FindBySlot("arc-tree-select-error"));

        // Retry enters loading state
        host.Click(host.FindBySlot("arc-tree-select-retry")!);
        host.Frame();
        Assert.Equal(2, pending.Count);
        Assert.NotNull(host.FindBySlot("arc-tree-select-loading"));

        // Complete lazy load
        pending[1].SetResult([new TreeSelectNode("dept-fe", "Frontend Team"), new TreeSelectNode("dept-be", "Backend Team")]);
        host.Frame();
        Assert.Null(host.FindBySlot("arc-tree-select-loading"));
        Assert.Equal(4, host.FindAllBySlot("arc-tree-select-row").Count); // dept, dept-fe, dept-be, ops

        // Partial check sets aria-checked="mixed" on parent row and checkbox
        var rows = host.FindAllBySlot("arc-tree-select-row");
        host.Click(rows[1]); // Frontend Team
        Assert.Equal(["dept-fe"], selected);
        rows = host.FindAllBySlot("arc-tree-select-row");
        Assert.Equal("mixed", rows[0].GetAttribute("aria-checked"));
        Assert.Equal("true", rows[1].GetAttribute("aria-checked"));
        Assert.Equal("false", rows[2].GetAttribute("aria-checked"));
        Assert.Equal("mixed", host.FindAllBySlot("arc-tree-select-checkbox")[0].GetAttribute("aria-checked"));

        // Keyboard navigation: ArrowLeft collapses expanded parent, ArrowRight expands it
        host.KeyDown(rows[0], PhysicalKey.ArrowLeft, "ArrowLeft");
        Assert.Equal("false", host.FindAllBySlot("arc-tree-select-row")[0].GetAttribute("aria-expanded"));
        host.KeyDown(host.FindAllBySlot("arc-tree-select-row")[0], PhysicalKey.ArrowRight, "ArrowRight");
        Assert.Equal("true", host.FindAllBySlot("arc-tree-select-row")[0].GetAttribute("aria-expanded"));

        // Space toggles check state in Multiple mode
        host.KeyDown(host.FindAllBySlot("arc-tree-select-row")[0], PhysicalKey.Space, " ");
        Assert.Equal(["dept-fe", "dept-be"], selected);
        Assert.Equal("true", host.FindAllBySlot("arc-tree-select-row")[0].GetAttribute("aria-checked"));

        // Search highlights matching substring in <mark> and shows match count
        var search = host.FindBySlot("arc-tree-select-search")!;
        host.Click(search);
        host.TypeText("Team");
        Assert.NotEmpty(host.FindAllBySlot("arc-tree-select-match"));
        Assert.Equal("1/2", host.FindBySlot("arc-tree-select-match-count")!.TextContent);
        host.Click(host.FindBySlot("arc-tree-select-match-next")!);
        Assert.Equal("2/2", host.FindBySlot("arc-tree-select-match-count")!.TextContent);
    }

    [Fact]
    public void Lookup_LoaderCancellationAllowsRetry()
    {
        using var host = new ArcTestHost();
        int calls = 0;
        var lookup = new Lookup
        {
            DebounceMs = 0,
            LoadAsync = (_, _) => ++calls == 1 ? throw new OperationCanceledException() : Task.FromResult(new LookupPageResult(SampleItems(1), 1)),
        };
        host.Mount(lookup);
        host.Click(host.FindBySlot("arc-lookup-trigger")!);
        host.AdvanceClock(500);
        Assert.False(lookup.IsLoading);
        host.Click(host.FindBySlot("arc-lookup-retry")!);
        host.AdvanceClock(500);
        Assert.Equal(2, calls);
        Assert.Null(host.FindBySlot("arc-lookup-retry"));
    }

    [Fact]
    public void TreeSelect_LoaderCancellationAllowsRetry()
    {
        using var host = new ArcTestHost();
        int calls = 0;
        host.Mount(new TreeSelect
        {
            ExpandDepth = 0,
            Nodes = [new("A", "A") { HasChildren = true }],
            LoadChildrenAsync = (_, _) => ++calls == 1
                ? Task.FromCanceled<IReadOnlyList<TreeSelectNode>>(new CancellationToken(true))
                : Task.FromResult<IReadOnlyList<TreeSelectNode>>([new("B", "B")]),
        });
        host.Click(host.FindBySlot("arc-tree-select-trigger")!);
        host.Click(host.FindBySlot("arc-tree-select-toggle")!);
        host.AdvanceClock(500);
        Assert.Null(host.FindBySlot("arc-tree-select-loading"));
        host.Click(host.FindBySlot("arc-tree-select-retry")!);
        Assert.Equal(2, calls);
        Assert.Null(host.FindBySlot("arc-tree-select-retry"));
    }

    [Theory]
    [InlineData("date-picker")]
    [InlineData("date-range-picker")]
    [InlineData("time-picker")]
    [InlineData("date-period-picker")]
    [InlineData("lookup")]
    [InlineData("tree-select")]
    [InlineData("multi-select")]
    [InlineData("cascader")]
    public void DisablingOpenPopup_DoesNotReopenOnEnable(string control)
    {
        using var host = new ArcTestHost();
        var disabled = new State<bool>(false);
        host.Mount(() => control switch
        {
            "date-picker" => new DatePicker { Disabled = disabled.Value },
            "date-range-picker" => new DateRangePicker { Disabled = disabled.Value },
            "time-picker" => new TimePicker { Disabled = disabled.Value },
            "date-period-picker" => new DatePeriodPicker { Disabled = disabled.Value },
            "lookup" => new Lookup { Disabled = disabled.Value },
            "tree-select" => new TreeSelect { Disabled = disabled.Value },
            "multi-select" => new MultiSelect { Disabled = disabled.Value },
            _ => new Cascader { Disabled = disabled.Value },
        });
        host.Click(host.FindBySlot($"arc-{control}-trigger")!);
        string contentSlot = control == "date-picker" ? "arc-popover-content" : $"arc-{control}-content";
        Assert.NotNull(host.FindBySlot(contentSlot));
        foreach (bool value in new[] { true, false })
        {
            disabled.Value = value;
            host.Frame();
            host.AdvanceClock(500);
            Assert.Null(host.FindBySlot(contentSlot));
        }
    }
}
