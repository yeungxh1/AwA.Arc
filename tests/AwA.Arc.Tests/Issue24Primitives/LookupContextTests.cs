using AwA.Arc;
using AwAUI;
using AwAUI.UI;

namespace AwA.Arc.Tests.Issue24Primitives;

[Collection("ArcTheme")]
public sealed class LookupContextTests
{
    private static LookupItem[] ContextualItems() =>
    [
        new("us-1", "US-001", "New York Hub", "NYH", Fields: new Dictionary<string, string?> { ["region"] = "us", ["dept"] = "ops" }),
        new("us-2", "US-002", "Austin Lab", "AL", Fields: new Dictionary<string, string?> { ["region"] = "us", ["dept"] = "eng" }),
        new("us-3", "US-003", "Seattle Depot", "SD", Fields: new Dictionary<string, string?> { ["region"] = "us", ["dept"] = "ops" }),
        new("eu-1", "EU-001", "Berlin Plant", "BP", Fields: new Dictionary<string, string?> { ["region"] = "eu", ["dept"] = "ops" }),
        new("eu-2", "EU-002", "Dublin R&D", "DRD", Fields: new Dictionary<string, string?> { ["region"] = "eu", ["dept"] = "eng" }),
        new("global-1", "GL-001", "Global Core", "GC", Fields: new Dictionary<string, string?> { ["region"] = "all", ["dept"] = "all" }),
    ];

    private static bool RegionFilter(LookupItem item, IReadOnlyDictionary<string, string?> ctx)
    {
        if (!ctx.TryGetValue("region", out var region) || string.IsNullOrEmpty(region))
        {
            return true;
        }
        string itemRegion = item.GetField("region");
        return string.Equals(itemRegion, region, StringComparison.Ordinal)
            || string.Equals(itemRegion, "all", StringComparison.Ordinal);
    }

    [Fact]
    public void LookupQuery_ThreeArgConstructor_IsBackwardCompatible_And_SnapshotsContext()
    {
        // 3-argument constructor & positional deconstruction remain 100% source compatible.
        var legacy = new LookupQuery("sku", 2, 25);
        var (search, page, size) = legacy;
        Assert.Equal("sku", search);
        Assert.Equal(2, page);
        Assert.Equal(25, size);
        Assert.NotNull(legacy.Context);
        Assert.Empty(legacy.Context);
        Assert.Same(LookupQuery.EmptyContext, legacy.Context);

        // Mutable source dictionary is snapshotted immutably.
        var source = new Dictionary<string, string?> { ["org"] = "acme", ["region"] = "us" };
        var withCtx = new LookupQuery("sku", 0, 10, source);
        source["org"] = "mutated";
        source["extra"] = "added";

        Assert.Equal(2, withCtx.Context.Count);
        Assert.Equal("acme", withCtx.Context["org"]);
        Assert.Equal("us", withCtx.Context["region"]);
        Assert.False(withCtx.Context.ContainsKey("extra"));

        // Value equality compares context entries regardless of insertion order.
        var sameEntriesReordered = new Dictionary<string, string?> { ["region"] = "us", ["org"] = "acme" };
        var equivalent = new LookupQuery("sku", 0, 10) { Context = sameEntriesReordered };
        Assert.Equal(withCtx, equivalent);
        Assert.Equal(withCtx.GetHashCode(), equivalent.GetHashCode());

        // Null and empty contexts are equal.
        var nullCtx = new LookupQuery("sku", 2, 25, null);
        var emptyCtx = new LookupQuery("sku", 2, 25, new Dictionary<string, string?>());
        Assert.Equal(legacy, nullCtx);
        Assert.Equal(legacy, emptyCtx);

        // Record `with` preserves snapshot and allows replacing context.
        var nextPage = withCtx with { PageIndex = 1 };
        Assert.Equal(1, nextPage.PageIndex);
        Assert.Equal("acme", nextPage.Context["org"]);
    }

    [Fact]
    public void Lookup_RemoteAsync_PassesImmutableContextSnapshot_WithSearchAndPage_And_SkipsIdenticalReRender()
    {
        using var host = new ArcTestHost(width: 960f, height: 640f);
        var ctxState = new State<IReadOnlyDictionary<string, string?>?>(
            new Dictionary<string, string?> { ["org"] = "org-1", ["region"] = "us" });
        var tick = new State<int>(0);
        var queries = new List<LookupQuery>();
        Lookup? control = null;

        host.Mount(() =>
        {
            _ = tick.Value;
            // Deliberately create a fresh dictionary instance with the same entries on every render.
            var snapshot = ctxState.Value is null
                ? null
                : new Dictionary<string, string?>(ctxState.Value);
            return new Lookup
            {
                DebounceMs = 100,
                PageSize = 2,
                QueryContext = snapshot,
                LoadAsync = (query, _) =>
                {
                    queries.Add(query);
                    return Task.FromResult(new LookupPageResult(
                        [
                            new LookupItem($"r-{query.PageIndex}-1", $"C{query.PageIndex}1", $"Row {query.PageIndex}.1"),
                            new LookupItem($"r-{query.PageIndex}-2", $"C{query.PageIndex}2", $"Row {query.PageIndex}.2"),
                        ],
                        TotalCount: 6));
                },
                OnReady = l => control = l,
            };
        });

        control!.Open();
        host.Frame();
        Assert.Single(queries);
        Assert.Equal("", queries[0].SearchText);
        Assert.Equal(0, queries[0].PageIndex);
        Assert.Equal(2, queries[0].PageSize);
        Assert.Equal("org-1", queries[0].Context["org"]);
        Assert.Equal("us", queries[0].Context["region"]);

        // Re-render with a brand-new dictionary having identical content (different key order too) -> NO spurious reload!
        ctxState.Value = new Dictionary<string, string?> { ["region"] = "us", ["org"] = "org-1" };
        tick.Value = 1;
        host.Frame();
        Assert.Single(queries);

        // Search with debounce passes context + search text + page 0
        var search = host.FindBySlot("arc-lookup-search")!;
        host.Click(search);
        host.TypeText("hub");
        host.AdvanceClock(110);
        Assert.Equal(2, queries.Count);
        Assert.Equal("hub", queries[1].SearchText);
        Assert.Equal(0, queries[1].PageIndex);
        Assert.Equal("org-1", queries[1].Context["org"]);

        // Next page passes context + search text + page 1
        host.Click(host.FindBySlot("arc-lookup-next-page")!);
        Assert.Equal(3, queries.Count);
        Assert.Equal("hub", queries[2].SearchText);
        Assert.Equal(1, queries[2].PageIndex);
        Assert.Equal("org-1", queries[2].Context["org"]);

        // Changing QueryContext resets PageIndex to 0 while keeping active search query
        ctxState.Value = new Dictionary<string, string?> { ["org"] = "org-2", ["region"] = "eu" };
        host.Frame();
        Assert.Equal(4, queries.Count);
        Assert.Equal("hub", queries[3].SearchText);
        Assert.Equal(0, queries[3].PageIndex);
        Assert.Equal("org-2", queries[3].Context["org"]);
        Assert.Equal("eu", queries[3].Context["region"]);

        // Earlier captured LookupQuery snapshot was NOT mutated by subsequent context changes
        Assert.Equal("org-1", queries[0].Context["org"]);
        Assert.DoesNotContain(host.Diagnostics, d => d.Code == "AW1005");
    }

    [Fact]
    public void Lookup_RemoteAsync_RapidContextChanges_CancelPrevious_And_IgnoreLateResponsesAndErrors()
    {
        using var host = new ArcTestHost(width: 960f, height: 640f);
        var ctxState = new State<IReadOnlyDictionary<string, string?>?>(
            new Dictionary<string, string?> { ["tenant"] = "A" });
        var pending = new List<(LookupQuery Query, TaskCompletionSource<LookupPageResult> Tcs)>();
        var cancelled = new List<bool>();
        Lookup? control = null;

        host.Mount(() => new Lookup
        {
            DebounceMs = 150,
            PageSize = 5,
            QueryContext = ctxState.Value,
            LoadAsync = (query, ct) =>
            {
                var tcs = new TaskCompletionSource<LookupPageResult>();
                int index = pending.Count;
                cancelled.Add(false);
                ct.Register(() => cancelled[index] = true);
                pending.Add((query, tcs));
                return tcs.Task;
            },
            OnReady = l => control = l,
        });

        // Open with tenant A and load initial items
        control!.Open();
        host.Frame();
        Assert.Single(pending);
        pending[0].Tcs.SetResult(new LookupPageResult([new LookupItem("a-1", "A1", "Alpha One")], 1));
        host.Frame();
        Assert.Single(host.FindAllBySlot("arc-lookup-row"));
        Assert.Equal("a-1", host.FindAllBySlot("arc-lookup-row")[0].GetAttribute("data-key"));

        // Rapid context change A -> B: invalidates A's stale rows immediately and starts load for B
        ctxState.Value = new Dictionary<string, string?> { ["tenant"] = "B" };
        host.Frame();
        Assert.Equal(2, pending.Count);
        Assert.Equal("B", pending[1].Query.Context["tenant"]);
        Assert.True(control.IsLoading);
        Assert.Empty(host.FindAllBySlot("arc-lookup-row")); // Zero stale rows from A!

        // Rapid context change B -> C while B is still in flight: cancels B, starts C
        ctxState.Value = new Dictionary<string, string?> { ["tenant"] = "C" };
        host.Frame();
        Assert.True(cancelled[1]);
        Assert.Equal(3, pending.Count);
        Assert.Equal("C", pending[2].Query.Context["tenant"]);
        Assert.True(control.IsLoading);
        Assert.Empty(host.FindAllBySlot("arc-lookup-row"));

        // Rapid context change C -> D while C is still in flight: cancels C, starts D
        ctxState.Value = new Dictionary<string, string?> { ["tenant"] = "D" };
        host.Frame();
        Assert.True(cancelled[2]);
        Assert.Equal(4, pending.Count);
        Assert.Equal("D", pending[3].Query.Context["tenant"]);

        // Late response from B and late error from C MUST be ignored completely!
        pending[1].Tcs.SetResult(new LookupPageResult([new LookupItem("b-stale", "B1", "Stale B")], 1));
        pending[2].Tcs.SetException(new InvalidOperationException("Late error from C"));
        host.Frame();

        Assert.True(control.IsLoading);
        Assert.Null(host.FindBySlot("arc-lookup-error"));
        Assert.Empty(host.FindAllBySlot("arc-lookup-row"));

        // Current request D resolves cleanly
        pending[3].Tcs.SetResult(new LookupPageResult([new LookupItem("d-1", "D1", "Delta Final")], 1));
        host.Frame();

        Assert.False(control.IsLoading);
        Assert.Null(host.FindBySlot("arc-lookup-error"));
        var rows = host.FindAllBySlot("arc-lookup-row");
        Assert.Single(rows);
        Assert.Equal("d-1", rows[0].GetAttribute("data-key"));
        Assert.DoesNotContain(host.Diagnostics, d => d.Code == "AW1005");
    }

    [Fact]
    public void Lookup_RemoteAsync_ContextChange_CancelsPendingDebounce_And_ClearsPreviousError()
    {
        using var host = new ArcTestHost(width: 960f, height: 640f);
        var ctxState = new State<IReadOnlyDictionary<string, string?>?>(
            new Dictionary<string, string?> { ["env"] = "dev" });
        var queries = new List<LookupQuery>();
        int call = 0;
        Lookup? control = null;

        host.Mount(() => new Lookup
        {
            DebounceMs = 200,
            PageSize = 5,
            QueryContext = ctxState.Value,
            LoadAsync = (query, _) =>
            {
                queries.Add(query);
                if (++call == 1)
                {
                    return Task.FromException<LookupPageResult>(new InvalidOperationException("Dev offline"));
                }
                return Task.FromResult(new LookupPageResult([new LookupItem("prod-1", "P1", "Prod Item")], 1));
            },
            OnReady = l => control = l,
        });

        control!.Open();
        host.Frame();
        Assert.Single(queries);
        Assert.NotNull(host.FindBySlot("arc-lookup-error"));

        // Start a debounced search (not dispatched yet)
        var search = host.FindBySlot("arc-lookup-search")!;
        host.Click(search);
        host.TypeText("prod");
        host.AdvanceClock(80);
        Assert.Single(queries);

        // Context change cancels the pending debounce, clears prior error, and dispatches ONE query for the new context
        ctxState.Value = new Dictionary<string, string?> { ["env"] = "prod" };
        host.Frame();
        Assert.Equal(2, queries.Count);
        Assert.Equal("prod", queries[1].SearchText);
        Assert.Equal("prod", queries[1].Context["env"]);
        Assert.Null(host.FindBySlot("arc-lookup-error"));
        Assert.Single(host.FindAllBySlot("arc-lookup-row"));
        Assert.Equal("prod-1", host.FindAllBySlot("arc-lookup-row")[0].GetAttribute("data-key"));

        // Advancing clock past original debounce delay must NOT trigger any stale query
        host.AdvanceClock(300);
        Assert.Equal(2, queries.Count);
        Assert.DoesNotContain(host.Diagnostics, d => d.Code == "AW1005");
    }

    [Fact]
    public void Lookup_RemoteAsync_ClosedContextChange_DoesNotLoadUntilNextOpen_And_HidesStaleItems()
    {
        using var host = new ArcTestHost(width: 960f, height: 640f);
        var ctxState = new State<IReadOnlyDictionary<string, string?>?>(
            new Dictionary<string, string?> { ["warehouse"] = "W1" });
        var pending = new List<(LookupQuery Query, TaskCompletionSource<LookupPageResult> Tcs)>();
        Lookup? control = null;

        host.Mount(() => new Lookup
        {
            DebounceMs = 0,
            PageSize = 5,
            QueryContext = ctxState.Value,
            LoadAsync = (query, _) =>
            {
                var tcs = new TaskCompletionSource<LookupPageResult>();
                pending.Add((query, tcs));
                return tcs.Task;
            },
            OnReady = l => control = l,
        });

        // Open -> load W1 items -> close
        control!.Open();
        host.Frame();
        Assert.Single(pending);
        pending[0].Tcs.SetResult(new LookupPageResult([new LookupItem("w1-a", "W1A", "Warehouse 1 Item")], 1));
        host.Frame();
        Assert.Single(host.FindAllBySlot("arc-lookup-row"));

        control.Close();
        host.Frame();
        Assert.False(control.IsOpen);

        // Context changes while closed -> must NOT trigger LoadAsync!
        ctxState.Value = new Dictionary<string, string?> { ["warehouse"] = "W2" };
        host.Frame();
        Assert.Single(pending);

        // Opening now triggers a single load for W2, and shows ZERO stale W1 rows while loading
        control.Open();
        host.Frame();
        Assert.Equal(2, pending.Count);
        Assert.Equal("W2", pending[1].Query.Context["warehouse"]);
        Assert.True(control.IsLoading);
        Assert.Empty(host.FindAllBySlot("arc-lookup-row"));

        pending[1].Tcs.SetResult(new LookupPageResult([new LookupItem("w2-a", "W2A", "Warehouse 2 Item")], 1));
        host.Frame();
        Assert.False(control.IsLoading);
        Assert.Single(host.FindAllBySlot("arc-lookup-row"));
        Assert.Equal("w2-a", host.FindAllBySlot("arc-lookup-row")[0].GetAttribute("data-key"));
        Assert.DoesNotContain(host.Diagnostics, d => d.Code == "AW1005");
    }

    [Fact]
    public void Lookup_ExplicitReloadAndRefresh_WorkWhenOpenAndClosed_And_SyncInPlaceContextMutation()
    {
        using var host = new ArcTestHost(width: 960f, height: 640f);
        var mutableContext = new Dictionary<string, string?> { ["project"] = "P1" };
        var pending = new List<(LookupQuery Query, TaskCompletionSource<LookupPageResult> Tcs)>();
        var cancelled = new List<bool>();
        Lookup? control = null;

        host.Mount(new Lookup
        {
            DebounceMs = 0,
            PageSize = 2,
            QueryContext = mutableContext,
            LoadAsync = (query, ct) =>
            {
                var tcs = new TaskCompletionSource<LookupPageResult>();
                int slot = pending.Count;
                cancelled.Add(false);
                ct.Register(() => cancelled[slot] = true);
                pending.Add((query, tcs));
                return tcs.Task;
            },
            OnReady = l => control = l,
        });

        control!.Open();
        host.Frame();
        Assert.Single(pending);
        pending[0].Tcs.SetResult(new LookupPageResult(
            [new LookupItem("p1-1", "P1-1", "P1 One"), new LookupItem("p1-2", "P1-2", "P1 Two")],
            TotalCount: 4));
        host.Frame();

        // Advance to page 2 (PageIndex = 1)
        host.Click(host.FindBySlot("arc-lookup-next-page")!);
        Assert.Equal(2, pending.Count);
        Assert.Equal(1, pending[1].Query.PageIndex);

        // Explicit Reload() while page 2 is still in flight cancels it, resets PageIndex to 0, and triggers fresh load
        control.Reload();
        host.Frame();
        Assert.True(cancelled[1]);
        Assert.Equal(3, pending.Count);
        Assert.Equal(0, pending[2].Query.PageIndex);
        Assert.Equal("P1", pending[2].Query.Context["project"]);
        pending[2].Tcs.SetResult(new LookupPageResult([new LookupItem("p1-fresh", "P1F", "P1 Fresh")], 1));
        host.Frame();
        Assert.Equal("p1-fresh", host.FindAllBySlot("arc-lookup-row")[0].GetAttribute("data-key"));

        // Mutate dictionary in-place and call Refresh() while open -> picks up mutated context
        mutableContext["project"] = "P2";
        control.Refresh();
        host.Frame();
        Assert.Equal(4, pending.Count);
        Assert.Equal("P2", pending[3].Query.Context["project"]);
        Assert.Equal("P1", pending[2].Query.Context["project"]); // prior snapshot unaffected
        pending[3].Tcs.SetResult(new LookupPageResult([new LookupItem("p2-1", "P2-1", "P2 One")], 1));
        host.Frame();
        Assert.Equal("p2-1", host.FindAllBySlot("arc-lookup-row")[0].GetAttribute("data-key"));

        // Close -> mutate -> Reload() while closed invalidates stale results without dispatching LoadAsync
        control.Close();
        host.Frame();
        mutableContext["project"] = "P3";
        control.Reload();
        host.Frame();
        Assert.Equal(4, pending.Count);

        // Next Open() loads P3 cleanly with no stale P2 rows while loading
        control.Open();
        host.Frame();
        Assert.Equal(5, pending.Count);
        Assert.Equal("P3", pending[4].Query.Context["project"]);
        Assert.Empty(host.FindAllBySlot("arc-lookup-row"));
        Assert.DoesNotContain(host.Diagnostics, d => d.Code == "AW1005");
    }

    [Fact]
    public void Lookup_LocalMode_ContextFilter_UpdatesOnContextAndItemsChange_And_ResetsPaging()
    {
        using var host = new ArcTestHost(width: 960f, height: 640f);
        var ctxState = new State<IReadOnlyDictionary<string, string?>?>(
            new Dictionary<string, string?> { ["region"] = "us" });
        var itemsState = new State<IReadOnlyList<LookupItem>>(ContextualItems());
        Lookup? control = null;

        host.Mount(() => new Lookup
        {
            Items = itemsState.Value,
            QueryContext = ctxState.Value,
            ContextFilter = RegionFilter,
            PageSize = 2,
            DefaultRecentKeys = ["us-1", "eu-1"],
            DefaultFavoriteKeys = ["us-2", "eu-2"],
            OnReady = l => control = l,
        });

        control!.Open();
        host.Frame();

        // US region matches us-1, us-2, us-3, global-1 (4 items, 2 per page)
        var page1Keys = host.FindAllBySlot("arc-lookup-row").Select(r => r.GetAttribute("data-key") ?? "").ToArray();
        Assert.Equal(["us-1", "us-2"], page1Keys);

        // Go to page 2 -> us-3, global-1
        host.Click(host.FindBySlot("arc-lookup-next-page")!);
        var page2Keys = host.FindAllBySlot("arc-lookup-row").Select(r => r.GetAttribute("data-key") ?? "").ToArray();
        Assert.Equal(["us-3", "global-1"], page2Keys);

        // Switch context to EU -> resets page to 0 and shows eu-1, eu-2 (page 1 of 2)
        ctxState.Value = new Dictionary<string, string?> { ["region"] = "eu" };
        host.Frame();
        var euPage1Keys = host.FindAllBySlot("arc-lookup-row").Select(r => r.GetAttribute("data-key") ?? "").ToArray();
        Assert.Equal(["eu-1", "eu-2"], euPage1Keys);

        // Recent and Favorites tabs also respect ContextFilter
        var recentTab = host.FindAllBySlot("arc-lookup-tab").First(e => e.GetAttribute("data-tab") == "recent");
        host.Click(recentTab);
        Assert.Equal(["eu-1"], host.FindAllBySlot("arc-lookup-row").Select(r => r.GetAttribute("data-key") ?? "").ToArray());

        var favTab = host.FindAllBySlot("arc-lookup-tab").First(e => e.GetAttribute("data-tab") == "favorites");
        host.Click(favTab);
        Assert.Equal(["eu-2"], host.FindAllBySlot("arc-lookup-row").Select(r => r.GetAttribute("data-key") ?? "").ToArray());

        // Switch back to All and update Items -> reflects newly added EU item immediately
        var allTab = host.FindAllBySlot("arc-lookup-tab").First(e => e.GetAttribute("data-tab") == "all");
        host.Click(allTab);
        itemsState.Value =
        [
            new LookupItem("eu-9", "EU-009", "Paris Studio", Fields: new Dictionary<string, string?> { ["region"] = "eu" }),
            new LookupItem("us-9", "US-009", "Boston Office", Fields: new Dictionary<string, string?> { ["region"] = "us" }),
        ];
        host.Frame();
        Assert.Equal(["eu-9"], host.FindAllBySlot("arc-lookup-row").Select(r => r.GetAttribute("data-key") ?? "").ToArray());
        Assert.DoesNotContain(host.Diagnostics, d => d.Code == "AW1005");
    }

    [Fact]
    public void Lookup_ContextChangePolicy_ClearInvalid_And_ClearAll_CleanSingleMultiAndModalDrafts()
    {
        // 1. Default policy (Keep) preserves selection and modal draft across context changes
        using (var host = new ArcTestHost(width: 960f, height: 720f))
        {
            var ctx = new State<IReadOnlyDictionary<string, string?>?>(new Dictionary<string, string?> { ["region"] = "us" });
            IReadOnlyList<string> committed = Array.Empty<string>();
            int changedCount = 0;

            host.Mount(() => new Lookup
            {
                Mode = LookupMode.Modal,
                SelectionMode = LookupSelectionMode.Multiple,
                Items = ContextualItems(),
                QueryContext = ctx.Value,
                ContextFilter = RegionFilter,
                DefaultValues = ["us-1"],
                ValuesChanged = v =>
                {
                    changedCount++;
                    committed = v;
                },
            });

            host.Click(host.FindBySlot("arc-lookup-trigger")!);
            host.Click(host.FindAllBySlot("arc-lookup-row").First(r => r.GetAttribute("data-key") == "us-2"));

            ctx.Value = new Dictionary<string, string?> { ["region"] = "eu" };
            host.Frame();
            Assert.Equal(0, changedCount);

            // Confirming still commits us-1 and us-2 because default policy is Keep
            host.Click(host.FindBySlot("arc-lookup-modal-confirm")!);
            Assert.Equal(["us-1", "us-2"], committed);
        }

        // 2. ClearInvalid removes stale committed values AND stale modal multi-select draft entries, while keeping valid ones
        using (var host = new ArcTestHost(width: 960f, height: 720f))
        {
            var ctx = new State<IReadOnlyDictionary<string, string?>?>(new Dictionary<string, string?> { ["region"] = "us" });
            var multiHistory = new List<IReadOnlyList<string>>();

            host.Mount(() => new Lookup
            {
                Mode = LookupMode.Modal,
                SelectionMode = LookupSelectionMode.Multiple,
                Items = ContextualItems(),
                QueryContext = ctx.Value,
                ContextFilter = RegionFilter,
                ContextChangePolicy = LookupContextChangePolicy.ClearInvalid,
                DefaultValues = ["us-1", "global-1"],
                ValuesChanged = v => multiHistory.Add(v),
            });

            // Open modal and add us-2 to uncommitted modal draft -> draft is [us-1, global-1, us-2]
            host.Click(host.FindBySlot("arc-lookup-trigger")!);
            host.Click(host.FindAllBySlot("arc-lookup-row").First(r => r.GetAttribute("data-key") == "us-2"));
            Assert.Empty(multiHistory);

            // Switch context from US -> EU: us-1 and us-2 are invalid; global-1 remains valid!
            ctx.Value = new Dictionary<string, string?> { ["region"] = "eu" };
            host.Frame();

            // Committed multi-selection pruned to ["global-1"] immediately
            Assert.Single(multiHistory);
            Assert.Equal(["global-1"], multiHistory[0]);

            // Select eu-1 in modal and confirm -> stale draft entry us-2 was ALSO pruned!
            host.Click(host.FindAllBySlot("arc-lookup-row").First(r => r.GetAttribute("data-key") == "eu-1"));
            host.Click(host.FindBySlot("arc-lookup-modal-confirm")!);
            Assert.Equal(2, multiHistory.Count);
            Assert.Equal(["global-1", "eu-1"], multiHistory[1]);
            Assert.DoesNotContain(host.Diagnostics, d => d.Code == "AW1005");
        }

        // 3. ClearAll clears controlled single selection (via ValueChanged + ItemSelected) and single modal draft
        using (var host = new ArcTestHost(width: 960f, height: 720f))
        {
            var ctx = new State<IReadOnlyDictionary<string, string?>?>(new Dictionary<string, string?> { ["region"] = "us" });
            var selected = new State<string?>("global-1");
            var valueChanges = new List<string>();
            var itemChanges = new List<LookupItem?>();

            host.Mount(() => new Lookup
            {
                Mode = LookupMode.Modal,
                SelectionMode = LookupSelectionMode.Single,
                Items = ContextualItems(),
                QueryContext = ctx.Value,
                ContextFilter = RegionFilter,
                ContextChangePolicy = LookupContextChangePolicy.ClearAll,
                Value = selected.Value,
                ValueChanged = v =>
                {
                    valueChanges.Add(v);
                    selected.Value = v.Length == 0 ? null : v;
                },
                ItemSelected = item => itemChanges.Add(item),
                Placeholder = "Pick one",
            });

            Assert.Contains("Global Core", host.FindBySlot("arc-lookup-trigger")!.TextContent);
            host.Click(host.FindBySlot("arc-lookup-trigger")!);
            host.Click(host.FindAllBySlot("arc-lookup-row").First(r => r.GetAttribute("data-key") == "us-1"));

            // Context changes -> ClearAll clears both controlled selection AND modal draft
            ctx.Value = new Dictionary<string, string?> { ["region"] = "eu" };
            host.Frame();

            Assert.Equal([""], valueChanges);
            Assert.Single(itemChanges);
            Assert.Null(itemChanges[0]);
            Assert.Contains("Pick one", host.FindBySlot("arc-lookup-trigger")!.TextContent);

            // Confirming modal commits empty draft (stale us-1 draft was cleared)
            host.Click(host.FindBySlot("arc-lookup-modal-confirm")!);
            Assert.Contains("Pick one", host.FindBySlot("arc-lookup-trigger")!.TextContent);
            Assert.DoesNotContain(host.Diagnostics, d => d.Code == "AW1005");
        }
    }

    [Fact]
    public void Lookup_RemoteMode_ClearInvalid_ClearsStaleSelectionAndModalDraft_And_NullEmptyContextIsNoOp()
    {
        using var host = new ArcTestHost(width: 960f, height: 720f);
        var ctx = new State<IReadOnlyDictionary<string, string?>?>(null);
        var multiChanges = new List<IReadOnlyList<string>>();
        int loadCount = 0;

        host.Mount(() => new Lookup
        {
            Mode = LookupMode.Modal,
            SelectionMode = LookupSelectionMode.Multiple,
            DebounceMs = 0,
            QueryContext = ctx.Value,
            ContextChangePolicy = LookupContextChangePolicy.ClearInvalid,
            DefaultValues = ["rem-1"],
            ValuesChanged = v => multiChanges.Add(v),
            LoadAsync = (query, _) =>
            {
                loadCount++;
                string tag = query.Context.TryGetValue("org", out var org) && !string.IsNullOrEmpty(org) ? org : "none";
                return Task.FromResult(new LookupPageResult(
                    [
                        new LookupItem($"{tag}-1", $"{tag}1", $"{tag} One"),
                        new LookupItem($"{tag}-2", $"{tag}2", $"{tag} Two"),
                    ],
                    2));
            },
        });

        // Transitioning between null and empty dictionary is NOT a context change -> preserves selection, no reload
        ctx.Value = new Dictionary<string, string?>();
        host.Frame();
        Assert.Empty(multiChanges);
        Assert.Equal(0, loadCount);

        // Open modal, draft none-2, then set non-empty org context -> clears stale remote selection & draft, reloads once
        host.Click(host.FindBySlot("arc-lookup-trigger")!);
        Assert.Equal(1, loadCount);
        host.Click(host.FindAllBySlot("arc-lookup-row").First(r => r.GetAttribute("data-key") == "none-2"));

        ctx.Value = new Dictionary<string, string?> { ["org"] = "acme" };
        host.Frame();
        Assert.Equal(2, loadCount);
        Assert.Single(multiChanges);
        Assert.Empty(multiChanges[0]);

        // Selecting acme-1 and confirming commits ONLY ["acme-1"] (proving stale rem-1 & none-2 draft were cleared)
        host.Click(host.FindAllBySlot("arc-lookup-row").First(r => r.GetAttribute("data-key") == "acme-1"));
        host.Click(host.FindBySlot("arc-lookup-modal-confirm")!);
        Assert.Equal(2, multiChanges.Count);
        Assert.Equal(["acme-1"], multiChanges[1]);
        Assert.DoesNotContain(host.Diagnostics, d => d.Code == "AW1005");
    }
}
