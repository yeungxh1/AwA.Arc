using AwA.Arc.Reporting;

namespace AwA.Arc.Reporting.Tests;

public sealed class ReportEnginePaginationTests
{
    [Theory]
    [InlineData(15, 2, null)]
    [InlineData(24, 3, null)]
    [InlineData(15, 2, "PageNumber == TotalPages")]
    public void Render_MultiPageTable_FollowingBandStartsAtLastRowBottom(int rowCount, int expectedPages, string? visibility)
    {
        var report = new ReportDefinition
        {
            PageSettings = new ReportPageSettings
            {
                PaperSize = ReportPaperSize.Custom,
                CustomWidthMm = 180,
                CustomHeightMm = 90,
                Margins = new ReportMargins(8, 8, 8, 8),
            },
            Bands =
            [
                new ReportBand { Kind = ReportBandKind.ReportHeader, HeightMm = 24 },
                new ReportBand
                {
                    Kind = ReportBandKind.ReportHeader,
                    Elements =
                    [
                        new ReportElement
                        {
                            Id = "table",
                            Kind = ReportElementKind.Table,
                            VisibleExpression = visibility,
                            TableHeaderHeightMm = 5,
                            TableRowHeightMm = 5,
                            RepeatHeaderOnNewPage = true,
                            TableColumns = [new ReportTableColumn { Header = "ID", Expression = "[ID]", WidthMm = 40 }],
                        },
                    ],
                },
                new ReportBand
                {
                    Kind = ReportBandKind.ReportFooter,
                    HeightMm = 6,
                    Elements = [new ReportElement { Kind = ReportElementKind.Text, Text = "END", HeightMm = 6 }],
                },
            ],
        };
        var rows = Enumerable.Range(1, rowCount).Select(i => new Dictionary<string, object?> { ["ID"] = i });

        RenderedReport rendered = ReportEngine.Render(report, ReportDataSource.FromDictionaries(rows));

        Assert.Equal(expectedPages, rendered.TotalPages);
        Assert.Equal(visibility is null, rendered.Pages[0].Primitives.Any(p => p.ElementId == "table"));
        var texts = rendered.Pages[^1].Primitives.OfType<RenderedText>().ToList();
        var lastRow = texts.Last(t => t.ElementId == "table");
        Assert.Equal(rowCount.ToString(), lastRow.Text);
        Assert.Equal(lastRow.YMm + lastRow.HeightMm, texts.Single(t => t.Text == "END").YMm);
    }

    private sealed class TrackingRenderer : IReportCustomElementRenderer
    {
        public string TypeKey => "track";
        public List<(string Id, int Page)> Calls { get; } = [];

        public void Render(ReportCustomElementRenderContext context)
        {
            Calls.Add((context.Element.Id, context.ExpressionContext.PageNumber));
            context.AddText(0, 0, 20, 6, context.Element.Id);
        }
    }

    [Fact]
    public void Render_VisibleExpression_PageAggregateInvokesCustomRendererOnlyOnVisiblePages()
    {
        var tracker = new TrackingRenderer();
        var options = new ReportRenderOptions { CustomElementRegistry = new ReportCustomElementRegistry().Register(tracker) };
        var report = new ReportDefinition
        {
            Bands =
            [
                new ReportBand
                {
                    Kind = ReportBandKind.PageHeader,
                    Elements =
                    [
                        new ReportElement { Kind = ReportElementKind.Custom, Id = "always", CustomTypeKey = tracker.TypeKey },
                        new ReportElement
                        {
                            Kind = ReportElementKind.Custom, Id = "positive", CustomTypeKey = tracker.TypeKey,
                            VisibleExpression = "Sum([Amount], \"Page\") > 0",
                        },
                    ],
                },
                new ReportBand { Kind = ReportBandKind.ReportHeader, PageBreakAfter = true },
                new ReportBand { Kind = ReportBandKind.Detail },
            ],
        };
        var data = ReportDataSource.FromDictionaries([new Dictionary<string, object?> { ["Amount"] = 42m }]);

        RenderedReport rendered = ReportEngine.Render(report, data, options);

        Assert.Equal(2, rendered.TotalPages);
        Assert.Equal(new[] { ("always", 1), ("always", 2), ("positive", 2) }, tracker.Calls);
        Assert.DoesNotContain(rendered.Pages[0].Primitives, p => p.ElementId == "positive");
        Assert.Contains(rendered.Pages[1].Primitives, p => p.ElementId == "positive");
    }

    [Fact]
    public void Render_VisibleExpression_UsesFinalPageCountAndPreservesElementOrder()
    {
        var report = new ReportDefinition
        {
            Bands =
            [
                new ReportBand { Kind = ReportBandKind.ReportHeader, PageBreakAfter = true },
                new ReportBand { Kind = ReportBandKind.Detail },
                new ReportBand
                {
                    Kind = ReportBandKind.PageFooter,
                    Elements =
                    [
                        new ReportElement { Kind = ReportElementKind.Text, Text = "BEFORE" },
                        new ReportElement { Kind = ReportElementKind.Text, Text = "LAST {{TotalPages}}", VisibleExpression = "PageNumber == TotalPages" },
                        new ReportElement { Kind = ReportElementKind.Field, Expression = "PageNumber", VisibleExpression = "TotalPages > 1" },
                        new ReportElement { Kind = ReportElementKind.Rect, Id = "continued", VisibleExpression = "PageNumber < TotalPages" },
                        new ReportElement { Kind = ReportElementKind.Custom, CustomTypeKey = "hidden", VisibleExpression = "TotalPages == 1" },
                        new ReportElement { Kind = ReportElementKind.Text, Text = "AFTER" },
                    ],
                },
            ],
        };

        var data = ReportDataSource.FromDictionaries([new Dictionary<string, object?>()]);
        RenderedReport rendered = ReportEngine.Render(report, data);

        Assert.Equal(2, rendered.TotalPages);
        Assert.Empty(rendered.Warnings);
        Assert.Equal(new[] { "BEFORE", "1", "AFTER" }, rendered.Pages[0].Primitives.OfType<RenderedText>().Select(t => t.Text));
        Assert.Equal(new[] { "BEFORE", "LAST 2", "2", "AFTER" }, rendered.Pages[1].Primitives.OfType<RenderedText>().Select(t => t.Text));
        Assert.Contains(rendered.Pages[0].Primitives, p => p.ElementId == "continued");
        Assert.DoesNotContain(rendered.Pages[1].Primitives, p => p.ElementId == "continued");
    }

    [Fact]
    public void Render_NestedGrouping_RepeatingGroupHeaders_TwoPassTotalPages_AndPageAggregates()
    {
        var report = new ReportDefinition
        {
            Title = "Grouped Sales",
            PageSettings = new ReportPageSettings
            {
                PaperSize = ReportPaperSize.Custom,
                CustomWidthMm = 180,
                CustomHeightMm = 100,
                Margins = new ReportMargins(8, 8, 8, 8),
            },
            Bands =
            [
                new ReportBand
                {
                    Id = "rh",
                    Kind = ReportBandKind.ReportHeader,
                    HeightMm = 12,
                    Elements = [new ReportElement { Kind = ReportElementKind.Text, Text = "SALES SUMMARY", WidthMm = 100, HeightMm = 8 }],
                },
                new ReportBand
                {
                    Id = "ph",
                    Kind = ReportBandKind.PageHeader,
                    HeightMm = 8,
                    Elements = [new ReportElement { Kind = ReportElementKind.Text, Text = "HEADER LINE", WidthMm = 80, HeightMm = 6 }],
                },
                new ReportBand
                {
                    Id = "g0-h",
                    Kind = ReportBandKind.GroupHeader,
                    GroupLevel = 0,
                    GroupExpression = "[Region]",
                    RepeatOnEveryPage = true,
                    HeightMm = 9,
                    Elements = [new ReportElement { Kind = ReportElementKind.Field, Expression = "\"Region: \" + [Region]", WidthMm = 100, HeightMm = 7 }],
                },
                new ReportBand
                {
                    Id = "g1-h",
                    Kind = ReportBandKind.GroupHeader,
                    GroupLevel = 1,
                    GroupExpression = "[Category]",
                    RepeatOnEveryPage = true,
                    HeightMm = 8,
                    Elements = [new ReportElement { Kind = ReportElementKind.Field, Expression = "\"Cat: \" + [Category]", WidthMm = 100, HeightMm = 6 }],
                },
                new ReportBand
                {
                    Id = "dt",
                    Kind = ReportBandKind.Detail,
                    HeightMm = 12,
                    KeepTogether = true,
                    Elements =
                    [
                        new ReportElement { Kind = ReportElementKind.Field, Expression = "[Item]", XMm = 0, WidthMm = 80, HeightMm = 10 },
                        new ReportElement { Kind = ReportElementKind.Field, Expression = "[Amount]", XMm = 90, WidthMm = 40, HeightMm = 10, Format = "0" },
                    ],
                },
                new ReportBand
                {
                    Id = "g1-f",
                    Kind = ReportBandKind.GroupFooter,
                    GroupLevel = 1,
                    HeightMm = 8,
                    Elements = [new ReportElement { Kind = ReportElementKind.Field, Expression = "\"CatSum=\" + Sum([Amount])", WidthMm = 100, HeightMm = 6 }],
                },
                new ReportBand
                {
                    Id = "g0-f",
                    Kind = ReportBandKind.GroupFooter,
                    GroupLevel = 0,
                    HeightMm = 9,
                    Elements = [new ReportElement { Kind = ReportElementKind.Field, Expression = "\"RegSum=\" + Sum([Amount])", WidthMm = 100, HeightMm = 7 }],
                },
                new ReportBand
                {
                    Id = "pf",
                    Kind = ReportBandKind.PageFooter,
                    HeightMm = 8,
                    Elements =
                    [
                        new ReportElement { Kind = ReportElementKind.Field, Expression = "\"Page \" + PageNumber + \"/\" + TotalPages", WidthMm = 60, HeightMm = 6 },
                        new ReportElement { Kind = ReportElementKind.Field, Expression = "IIF(PageNumber == TotalPages, \"FINAL\", \"CONT\")", XMm = 65, WidthMm = 30, HeightMm = 6 },
                        new ReportElement { Kind = ReportElementKind.Field, Expression = "\"PageSum=\" + Sum([Amount], \"Page\")", XMm = 100, WidthMm = 60, HeightMm = 6 },
                    ],
                },
                new ReportBand
                {
                    Id = "rf",
                    Kind = ReportBandKind.ReportFooter,
                    HeightMm = 10,
                    Elements = [new ReportElement { Kind = ReportElementKind.Field, Expression = "\"GrandSum=\" + Sum([Amount], \"Report\")", WidthMm = 100, HeightMm = 8 }],
                },
            ],
        };

        var rows = new List<IDictionary<string, object?>>();
        for (int i = 1; i <= 8; i++)
        {
            rows.Add(new Dictionary<string, object?>
            {
                ["Region"] = i <= 6 ? "East" : "West",
                ["Category"] = i <= 6 ? "Hardware" : "Software",
                ["Item"] = $"Item-{i}",
                ["Amount"] = i * 10m,
            });
        }

        RenderedReport rendered = ReportEngine.Render(report, ReportDataSource.FromDictionaries(rows));

        Assert.True(rendered.TotalPages >= 2);
        Assert.Empty(rendered.Warnings);

        // Verify ReportHeader only on page 1
        Assert.Contains(rendered.Pages[0].Primitives.OfType<RenderedText>(), t => t.Text == "SALES SUMMARY");
        Assert.DoesNotContain(rendered.Pages[1].Primitives.OfType<RenderedText>(), t => t.Text == "SALES SUMMARY");

        // Verify PageHeader & repeating GroupHeader on page 2
        Assert.Contains(rendered.Pages[1].Primitives.OfType<RenderedText>(), t => t.Text == "HEADER LINE");
        Assert.Contains(rendered.Pages[1].Primitives.OfType<RenderedText>(), t => t.Text == "Region: East");
        Assert.Contains(rendered.Pages[1].Primitives.OfType<RenderedText>(), t => t.Text == "Cat: Hardware");

        // Verify two-pass TotalPages substitution and IIF condition
        for (int p = 0; p < rendered.TotalPages; p++)
        {
            string expectedPageLbl = $"Page {p + 1}/{rendered.TotalPages}";
            Assert.Contains(rendered.Pages[p].Primitives.OfType<RenderedText>(), t => t.Text == expectedPageLbl);
            string expectedFlag = p == rendered.TotalPages - 1 ? "FINAL" : "CONT";
            Assert.Contains(rendered.Pages[p].Primitives.OfType<RenderedText>(), t => t.Text == expectedFlag);
        }

        // Verify page-scoped sum matches exact rows on each page
        foreach (RenderedPage page in rendered.Pages)
        {
            decimal expectedPageSum = page.RowsOnPage.Sum(r => r.TryGetValue("Amount", out object? v) && v is decimal d ? d : 0m);
            Assert.Contains(page.Primitives.OfType<RenderedText>(), t => t.Text == $"PageSum={expectedPageSum:0.##}");
        }

        // Verify nested group footers & report grand total
        var allTexts = rendered.Pages.SelectMany(p => p.Primitives.OfType<RenderedText>()).Select(t => t.Text).ToList();
        Assert.Contains("CatSum=210", allTexts); // 10+20+30+40+50+60
        Assert.Contains("RegSum=210", allTexts);
        Assert.Contains("CatSum=150", allTexts); // 70+80
        Assert.Contains("RegSum=150", allTexts);
        Assert.Contains("GrandSum=360", allTexts);
    }

    [Fact]
    public void Render_TableWithRepeatingHeader_Subreport_CrossTab_AndBarcodes()
    {
        var subDef = new ReportDefinition
        {
            Bands =
            [
                new ReportBand
                {
                    Kind = ReportBandKind.Detail,
                    HeightMm = 6,
                    Elements = [new ReportElement { Kind = ReportElementKind.Field, Expression = "\"SUB:\" + [Note]", WidthMm = 80, HeightMm = 5 }],
                },
            ],
        };

        var report = new ReportDefinition
        {
            PageSettings = new ReportPageSettings
            {
                PaperSize = ReportPaperSize.Custom,
                CustomWidthMm = 180,
                CustomHeightMm = 100,
                Margins = new ReportMargins(8, 8, 8, 8),
            },
            Bands =
            [
                new ReportBand
                {
                    Kind = ReportBandKind.ReportHeader,
                    HeightMm = 28,
                    Elements =
                    [
                        new ReportElement { Kind = ReportElementKind.Barcode, BarcodeType = ReportBarcodeType.QrCode, Text = "https://awaui.com", XMm = 0, YMm = 0, WidthMm = 20, HeightMm = 20 },
                        new ReportElement { Kind = ReportElementKind.Barcode, BarcodeType = ReportBarcodeType.Code128, Text = "AWA-12345", XMm = 25, YMm = 0, WidthMm = 50, HeightMm = 16 },
                        new ReportElement { Kind = ReportElementKind.Barcode, BarcodeType = ReportBarcodeType.Ean13, Text = "590123412345", XMm = 80, YMm = 0, WidthMm = 45, HeightMm = 16 },
                        new ReportElement { Kind = ReportElementKind.Barcode, BarcodeType = ReportBarcodeType.DataMatrix, Text = "DM-2026", XMm = 130, YMm = 0, WidthMm = 18, HeightMm = 18 },
                        new ReportElement { Kind = ReportElementKind.Barcode, BarcodeType = ReportBarcodeType.Code39, Text = "CODE39", XMm = 152, YMm = 0, WidthMm = 12, HeightMm = 16 },
                        new ReportElement
                        {
                            Kind = ReportElementKind.Table,
                            XMm = 0,
                            YMm = 24,
                            TableHeaderHeightMm = 8,
                            TableRowHeightMm = 9,
                            RepeatHeaderOnNewPage = true,
                            TableShowFooter = true,
                            TableColumns =
                            [
                                new ReportTableColumn { Header = "COL_NAME", Expression = "[Name]", WidthMm = 60 },
                                new ReportTableColumn { Header = "COL_AMT", Expression = "[Amt]", WidthMm = 40, Align = ReportHorizontalAlign.Right, FooterExpression = "Sum([Amt])" },
                            ],
                        },
                    ],
                },
                new ReportBand
                {
                    Kind = ReportBandKind.Subreport,
                    SubreportDataKey = "Notes",
                    SubreportDefinition = subDef,
                },
                new ReportBand
                {
                    Kind = ReportBandKind.CrossTab,
                    CrossTab = new CrossTabDefinition
                    {
                        DataKey = "Pivot",
                        RowField = "Region",
                        ColumnField = "Q",
                        ValueField = "Rev",
                        Aggregate = CrossTabAggregate.Sum,
                        CornerLabel = "Pivot",
                        TotalLabel = "Sum",
                        RowHeightMm = 7,
                    },
                },
            ],
        };

        var mainRows = Enumerable.Range(1, 10).Select(i => (IDictionary<string, object?>)new Dictionary<string, object?>
        {
            ["Name"] = $"Row{i}",
            ["Amt"] = i * 5m,
        });
        var subRows = new[]
        {
            (IDictionary<string, object?>)new Dictionary<string, object?> { ["Note"] = "Alpha" },
            (IDictionary<string, object?>)new Dictionary<string, object?> { ["Note"] = "Beta" },
        };
        var pivotRows = new[]
        {
            (IDictionary<string, object?>)new Dictionary<string, object?> { ["Region"] = "North", ["Q"] = "Q1", ["Rev"] = 100m },
            (IDictionary<string, object?>)new Dictionary<string, object?> { ["Region"] = "North", ["Q"] = "Q2", ["Rev"] = 150m },
            (IDictionary<string, object?>)new Dictionary<string, object?> { ["Region"] = "South", ["Q"] = "Q1", ["Rev"] = 200m },
        };

        var ds = ReportDataSource.FromDictionaries(mainRows, new Dictionary<string, ReportDataSource>
        {
            ["Notes"] = ReportDataSource.FromDictionaries(subRows),
            ["Pivot"] = ReportDataSource.FromDictionaries(pivotRows),
        });

        RenderedReport rendered = ReportEngine.Render(report, ds);

        Assert.True(rendered.TotalPages >= 2);
        Assert.Empty(rendered.Warnings);

        // Barcodes encoded with real modules via AwA.Arc.QrCode
        var barcodes = rendered.Pages[0].Primitives.OfType<RenderedBarcode>().ToList();
        Assert.Equal(5, barcodes.Count);
        Assert.All(barcodes, static bc =>
        {
            Assert.NotNull(bc.Modules);
            Assert.True(bc.MatrixWidth > 0);
        });

        // Table header repeated on continuation page
        Assert.Contains(rendered.Pages[0].Primitives.OfType<RenderedText>(), t => t.Text == "COL_NAME");
        Assert.Contains(rendered.Pages[1].Primitives.OfType<RenderedText>(), t => t.Text == "COL_NAME");

        var allTexts = rendered.Pages.SelectMany(p => p.Primitives.OfType<RenderedText>()).Select(t => t.Text).ToList();
        // Table footer aggregate
        Assert.Contains("275", allTexts);
        // Subreport expanded
        Assert.Contains("SUB:Alpha", allTexts);
        Assert.Contains("SUB:Beta", allTexts);
        // CrossTab pivot matrix cells & grand total
        Assert.Contains("North", allTexts);
        Assert.Contains("South", allTexts);
        Assert.Contains("250", allTexts); // North row total (100+150)
        Assert.Contains("300", allTexts); // Q1 col total (100+200)
        Assert.Contains("450", allTexts); // Grand total (100+150+200)
    }

    [Fact]
    public void Render_CrossTab_CaseVariantsShareCellsAndTotalsAndKeepFirstLabels()
    {
        var report = new ReportDefinition
        {
            Bands =
            [
                new ReportBand
                {
                    Kind = ReportBandKind.CrossTab,
                    CrossTab = new CrossTabDefinition
                    {
                        CornerLabel = "Region",
                        RowField = "Region",
                        ColumnField = "Quarter",
                        ValueField = "Amount",
                        Aggregate = CrossTabAggregate.Sum,
                    },
                },
            ],
        };
        static IDictionary<string, object?> Sale(string region, string quarter, decimal amount)
            => new Dictionary<string, object?> { ["Region"] = region, ["Quarter"] = quarter, ["Amount"] = amount };

        var data = ReportDataSource.FromDictionaries(
        [
            Sale("South", "q2", 20m),
            Sale("South", "Q2", 4m),
            Sale("North", "Q2", 10m),
            Sale("North", "Q1", 100m),
            Sale("north", "Q1", 50m),
            Sale("SOUTH", "q1", 3m),
        ]);

        RenderedReport rendered = ReportEngine.Render(report, data);
        var page = Assert.Single(rendered.Pages);
        string[] expected =
        [
            "Region", "q2", "Q1", "Total",
            "South", "24", "3", "27",
            "North", "10", "150", "160",
            "Total", "34", "153", "187",
        ];
        Assert.Equal(expected, page.Primitives.OfType<RenderedText>().Select(t => t.Text));
    }

    [Fact]
    public void Render_ManualPageBreaks_AndCrossTabAvgCount()
    {
        var report = new ReportDefinition
        {
            Bands =
            [
                new ReportBand
                {
                    Kind = ReportBandKind.ReportHeader,
                    HeightMm = 10,
                    PageBreakAfter = true,
                    Elements = [new ReportElement { Kind = ReportElementKind.Text, Text = "COVER", WidthMm = 60, HeightMm = 8 }],
                },
                new ReportBand
                {
                    Kind = ReportBandKind.CrossTab,
                    CrossTab = new CrossTabDefinition
                    {
                        RowField = "Dept",
                        ColumnField = "Type",
                        ValueField = "Score",
                        Aggregate = CrossTabAggregate.Avg,
                        ShowRowTotals = true,
                        ShowColumnTotals = false,
                        Format = "0.0",
                    },
                },
            ],
        };
        var ds = ReportDataSource.FromDictionaries(
        [
            new Dictionary<string, object?> { ["Dept"] = "Eng", ["Type"] = "A", ["Score"] = 80m },
            new Dictionary<string, object?> { ["Dept"] = "Eng", ["Type"] = "A", ["Score"] = 100m },
            new Dictionary<string, object?> { ["Dept"] = "Eng", ["Type"] = "B", ["Score"] = 60m },
        ]);

        RenderedReport rendered = ReportEngine.Render(report, ds);
        Assert.Equal(2, rendered.TotalPages);
        Assert.Contains(rendered.Pages[0].Primitives.OfType<RenderedText>(), t => t.Text == "COVER");
        var p2Texts = rendered.Pages[1].Primitives.OfType<RenderedText>().Select(t => t.Text).ToList();
        Assert.Contains("90.0", p2Texts); // Avg(80, 100)
        Assert.Contains("60.0", p2Texts);
        Assert.Contains("80.0", p2Texts); // Avg(80, 100, 60)
    }
}
