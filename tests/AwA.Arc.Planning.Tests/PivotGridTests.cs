using AwAUI;

namespace AwA.Arc.Planning.Tests;

[Collection("PlanningTheme")]
public sealed class PivotGridTests
{
    private sealed record SaleRow(string Region, string Country, string Quarter, string Segment, double Revenue);

    private static readonly SaleRow[] s_sales =
    [
        new("Americas", "US", "Q1", "Enterprise", 100),
        new("Americas", "US", "Q2", "Enterprise", 150),
        new("Americas", "Canada", "Q1", "SMB", 40),
        new("EMEA", "UK", "Q1", "Enterprise", 90),
        new("EMEA", "Germany", "Q2", "SMB", 120),
        new("APAC", "Japan", "Q1", "Enterprise", 60),
    ];

    [Fact]
    public void PivotEngine_SupportsNestedDimsSubtotalsTopNAndDrillDownWithTypedAndDictRows()
    {
        var fields = new List<PivotField>
        {
            PivotField.Dimension<SaleRow>("region", "Region", r => r.Region, PivotZone.Rows),
            PivotField.Dimension<SaleRow>("country", "Country", r => r.Country, PivotZone.Rows),
            PivotField.Dimension<SaleRow>("quarter", "Quarter", r => r.Quarter, PivotZone.Columns),
            PivotField.Measure<SaleRow>("revenue", "Revenue", r => r.Revenue, PivotAggregate.Sum, "N0"),
        };

        var res = PivotEngine.Compute(s_sales, fields);
        // Grand total = 560
        Assert.Equal(560, res.Values[res.Rows.Count - 1, res.Columns.Count - 1]);
        Assert.Contains(res.Rows, r => r.Label == "Americas" && r.IsSubtotal);
        Assert.Contains(res.Rows, r => r.Label == "US" && r.Depth == 1);

        // Top 1 region by revenue => Americas only (290 > 210 > 60)
        var top1 = PivotEngine.Compute(s_sales, fields, new PivotTopNFilter("region", "revenue", 1));
        Assert.Equal(290, top1.Values[top1.Rows.Count - 1, top1.Columns.Count - 1]);

        // Drill-down on Americas/US, Q1 returns exact 1 fact row
        var drilled = PivotEngine.DrillDown(s_sales, fields, ["Americas", "US"], ["Q1"]);
        Assert.Single(drilled);
        Assert.Equal(100, ((SaleRow)drilled[0]).Revenue);

        // Dictionary row support (zero reflection)
        var dictRows = new List<object>
        {
            new Dictionary<string, object?> { ["region"] = "EMEA", ["rev"] = 42.5 },
            new Dictionary<string, object?> { ["region"] = "EMEA", ["rev"] = 57.5 },
        };
        var dictFields = new List<PivotField>
        {
            new("region", "Region", PivotZone.Rows),
            new("rev", "Revenue", PivotZone.Values, PivotAggregate.Sum),
        };
        var dictRes = PivotEngine.Compute(dictRows, dictFields);
        Assert.Equal(100.0, dictRes.Values[dictRes.Rows.Count - 1, 0]);
    }

    [Fact]
    public async Task PivotGrid_HandlesConfiguratorAndRemoteErrorRetry()
    {
        var remote = new FakeRemoteSource();
        var fields = new List<PivotField>
        {
            PivotField.Dimension<SaleRow>("region", "Region", r => r.Region, PivotZone.Rows),
            PivotField.Measure<SaleRow>("revenue", "Revenue", r => r.Revenue, PivotAggregate.Sum),
        };

        var grid = new PivotGrid { Fields = fields, RemoteSource = remote };
        using var host = new PlanningHost();
        host.Mount(grid);
        await Task.Delay(30);
        host.Frame();

        // First call fails -> error banner visible
        Assert.NotNull(grid.ErrorMessage);
        Assert.NotNull(host.FindBySlot("arc-pivot-error"));

        // Retry succeeds!
        remote.ShouldFail = false;
        await grid.RefreshRemoteAsync();
        host.Frame();
        Assert.Null(grid.ErrorMessage);
        Assert.NotNull(grid.CurrentResult);
        Assert.Equal(42.0, grid.CurrentResult!.Values[0, 0]);
    }

    private sealed class FakeRemoteSource : IPivotRemoteSource
    {
        public bool ShouldFail { get; set; } = true;

        public Task<PivotResult> QueryAsync(PivotRemoteRequest request, CancellationToken cancellationToken)
        {
            if (ShouldFail) throw new InvalidOperationException("Remote OLAP offline");
            var rowNode = new PivotAxisNode("GT", "Grand Total", [], 0, false, true, false, false);
            var colNode = new PivotAxisNode("GT", "Total", [], 0, false, true, false, false);
            var res = new PivotResult([rowNode], [colNode], request.Fields.Where(f => f.Zone == PivotZone.Values).ToList(),
                new double?[,] { { 42.0 } }, new string?[,] { { "42" } }, 1, 1);
            return Task.FromResult(res);
        }
    }

    private sealed record MarginFact(string Region, string Category, double Revenue, double Cost);

    [Fact]
    public void Issue42_PivotGrid_CustomAggregate_ComputesWeightedRatiosAcrossBodySubtotalsGrandTotalTopNAndDrillDown()
    {
        var facts = new object[]
        {
            // North / Hardware: Rev 1000, Cost 600 -> 40% margin
            new MarginFact("North", "Hardware", 1000, 600),
            // North / Software: Rev 200, Cost 20 -> 90% margin
            // Combined North subtotal: Rev 1200, Cost 620 -> (1200-620)/1200 = 48.333% (NOT average of 40% and 90% = 65%!)
            new MarginFact("North", "Software", 200, 20),
            // South / Hardware: Rev 500, Cost 400 -> 20% margin
            new MarginFact("South", "Hardware", 500, 400),
            // East / Hardware: Rev 300, Cost 90 -> 70% margin
            new MarginFact("East", "Hardware", 300, 90),
        };

        var fields = new PivotField[]
        {
            PivotField.Dimension<MarginFact>("region", "Region", f => f.Region, PivotZone.Rows),
            PivotField.Dimension<MarginFact>("cat", "Category", f => f.Category, PivotZone.Rows),
            PivotField.CustomMeasure<MarginFact>(
                "margin",
                "Gross Margin",
                rows =>
                {
                    double rev = rows.Sum(r => r.Revenue);
                    if (rev <= 0) return null;
                    double cost = rows.Sum(r => r.Cost);
                    return (rev - cost) / rev;
                },
                numberFormat: "P1"),
        };

        var result = PivotEngine.Compute(facts, fields);

        // Verify subtotal uses ratio of sums (580 / 1200 = 0.4833...), not unweighted average (0.65)
        int northSubtotalIdx = result.Rows.ToList().FindIndex(r => r.PathKey == "North");
        Assert.True(northSubtotalIdx >= 0);
        Assert.Equal(580.0 / 1200.0, result.Values[northSubtotalIdx, 0]!.Value, 4);

        // Verify grand total uses ratio of all sums: Rev=2000, Cost=1110 -> 890/2000 = 0.445
        int grandTotalIdx = result.Rows.ToList().FindIndex(r => r.IsGrandTotal);
        Assert.Equal(890.0 / 2000.0, result.Values[grandTotalIdx, 0]!.Value, 4);

        // Verify Top N ranking respects CustomAggregate (Top 2 regions by margin: East 70%, North 48.3%, excluding South 20%)
        var top2 = PivotEngine.Compute(facts, fields, topN: new PivotTopNFilter("region", "margin", Count: 2));
        var regionLabels = top2.Rows.Where(r => r.Depth == 0 && !r.IsGrandTotal).Select(r => r.Label).ToList();
        Assert.Contains("East", regionLabels);
        Assert.Contains("North", regionLabels);
        Assert.DoesNotContain("South", regionLabels);

        // Verify DrillDown still returns exact underlying fact rows
        var drillRows = PivotEngine.DrillDown(facts, fields, ["North"], []);
        Assert.Equal(2, drillRows.Count);
    }
}
