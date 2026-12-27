using System.IO.Compression;
using System.Text;
using AwA.Arc.Reporting;

namespace AwA.Arc.Reporting.Tests;

[Collection("ReportingTheme")]
public sealed class ReportCustomAndChartTests
{
    private static ReportDataSource CreateSalesDataSource() => ReportDataSource.FromDictionaries(
    [
        new Dictionary<string, object?> { ["Name"] = "Q1", ["Amount"] = 120m },
        new Dictionary<string, object?> { ["Name"] = "Q2", ["Amount"] = 185m },
        new Dictionary<string, object?> { ["Name"] = "Q3", ["Amount"] = 240m },
        new Dictionary<string, object?> { ["Name"] = "Q4", ["Amount"] = 160m },
    ]);

    private sealed class ApprovalStampRenderer : IReportCustomElementRenderer
    {
        public string TypeKey => "approval-stamp";

        public void Render(ReportCustomElementRenderContext context)
        {
            string title = context.Element.Text ?? "APPROVED";
            string approver = context.GetProperty("approver", "CFO") ?? "CFO";
            context.AddRect(0, 0, context.WidthMm, context.HeightMm, fillColor: "#FEF2F2", borderColor: "#DC2626", borderWidthMm: 0.6, cornerRadiusMm: 2.0);
            context.AddLine(2.0, context.HeightMm * 0.55, context.WidthMm - 2.0, context.HeightMm * 0.55, color: "#DC2626", widthMm: 0.3);
            context.AddText(1.0, 1.0, context.WidthMm - 2.0, context.HeightMm * 0.45, title, fontSizePt: 10.0, bold: true, foregroundColor: "#DC2626", align: ReportHorizontalAlign.Center);
            context.AddText(1.0, context.HeightMm * 0.58, context.WidthMm - 2.0, context.HeightMm * 0.35, $"Signed: {approver}", fontSizePt: 7.5, foregroundColor: "#991B1B", align: ReportHorizontalAlign.Center);
        }
    }

    private static string ExtractXlsxSheetXml(byte[] xlsx)
    {
        using var ms = new MemoryStream(xlsx);
        using var zip = new ZipArchive(ms, ZipArchiveMode.Read);
        var entry = zip.GetEntry("xl/worksheets/sheet1.xml");
        Assert.NotNull(entry);
        using var reader = new StreamReader(entry!.Open(), Encoding.UTF8);
        return reader.ReadToEnd();
    }

    [Fact]
    public void Issue42_Reporting_ChartsAndCustomElements_RenderConsistentlyAcrossViewerHtmlPdfAndXlsx()
    {
        var registry = new ReportCustomElementRegistry()
            .Register(new ApprovalStampRenderer());

        var def = new ReportDefinition
        {
            Title = "ERP Executive Summary",
            Bands =
            [
                new ReportBand
                {
                    Name = "ReportHeader",
                    Kind = ReportBandKind.ReportHeader,
                    HeightMm = 145,
                    Elements =
                    [
                        new ReportElement
                        {
                            Name = "QuarterlyBarChart",
                            Kind = ReportElementKind.Chart,
                            ChartKind = ReportChartKind.Bar,
                            ChartTitle = "Quarterly Revenue",
                            ChartLabelExpression = "[Name]",
                            ChartValueExpression = "[Amount]",
                            ChartSeriesColor = "#2563EB",
                            XMm = 2,
                            YMm = 2,
                            WidthMm = 85,
                            HeightMm = 48,
                        },
                        new ReportElement
                        {
                            Name = "QuarterlyLineChart",
                            Kind = ReportElementKind.Chart,
                            ChartKind = ReportChartKind.Line,
                            ChartTitle = "Revenue Trend",
                            ChartLabelExpression = "[Name]",
                            ChartValueExpression = "[Amount]",
                            XMm = 92,
                            YMm = 2,
                            WidthMm = 85,
                            HeightMm = 48,
                        },
                        new ReportElement
                        {
                            Name = "QuarterlyPieChart",
                            Kind = ReportElementKind.Chart,
                            ChartKind = ReportChartKind.Pie,
                            ChartTitle = "Revenue Share",
                            ChartLabelExpression = "[Name]",
                            ChartValueExpression = "[Amount]",
                            XMm = 2,
                            YMm = 56,
                            WidthMm = 85,
                            HeightMm = 44,
                        },
                        new ReportElement
                        {
                            Name = "ApprovalSeal",
                            Kind = ReportElementKind.Custom,
                            CustomTypeKey = "approval-stamp",
                            Text = "FINANCE APPROVED",
                            CustomProperties = new Dictionary<string, string> { ["approver"] = "Alice Chen" },
                            XMm = 94,
                            YMm = 58,
                            WidthMm = 54,
                            HeightMm = 24,
                        },
                        new ReportElement
                        {
                            Name = "MissingWidget",
                            Kind = ReportElementKind.Custom,
                            CustomTypeKey = "unregistered-widget",
                            XMm = 94,
                            YMm = 88,
                            WidthMm = 54,
                            HeightMm = 14,
                        },
                    ],
                },
            ],
        };

        ReportDataSource ds = CreateSalesDataSource();
        RenderedReport rendered = ReportEngine.Render(def, ds, new ReportRenderOptions
        {
            CustomElementRegistry = registry,
        });

        Assert.Single(rendered.Pages);
        var primitives = rendered.Pages[0].Primitives;

        // Charts emitted vector rectangles, axes/polylines, and labels
        Assert.Contains(primitives.OfType<RenderedText>(), t => t.Text == "Quarterly Revenue");
        Assert.Contains(primitives.OfType<RenderedText>(), t => t.Text == "Revenue Trend");
        Assert.Contains(primitives.OfType<RenderedText>(), t => t.Text == "Revenue Share");
        Assert.Contains(primitives.OfType<RenderedText>(), t => t.Text.StartsWith("Q3:", StringComparison.Ordinal));
        Assert.True(primitives.OfType<RenderedRect>().Count() >= 10);
        Assert.True(primitives.OfType<RenderedLine>().Count() >= 6);

        // Registered custom element rendered its custom primitives
        Assert.Contains(primitives.OfType<RenderedText>(), t => t.Text == "FINANCE APPROVED");
        Assert.Contains(primitives.OfType<RenderedText>(), t => t.Text == "Signed: Alice Chen");

        // Unregistered custom element degraded cleanly with placeholder & warning
        Assert.Contains(primitives.OfType<RenderedText>(), t => t.Text == "[Custom: unregistered-widget]");
        Assert.Contains(rendered.Warnings, w => w.Contains("unregistered-widget", StringComparison.Ordinal));

        // HTML export includes charts & custom element text
        string html = ReportHtmlExporter.Export(rendered);
        Assert.Contains("Quarterly Revenue", html, StringComparison.Ordinal);
        Assert.Contains("FINANCE APPROVED", html, StringComparison.Ordinal);
        Assert.Contains("Signed: Alice Chen", html, StringComparison.Ordinal);

        // PDF export produces valid PDF containing rendered primitives
        byte[] pdf = ReportPdfExporter.Export(rendered);
        string pdfText = Encoding.Latin1.GetString(pdf);
        Assert.StartsWith("%PDF-1.4", pdfText, StringComparison.Ordinal);
        Assert.Contains("Quarterly Revenue", pdfText, StringComparison.Ordinal);
        Assert.Contains("FINANCE APPROVED", pdfText, StringComparison.Ordinal);

        // XLSX export (rendered path captures chart & custom text; tabular path exports dataset cleanly)
        byte[] xlsxRendered = ReportXlsxExporter.Export(rendered);
        string sheetXml = ExtractXlsxSheetXml(xlsxRendered);
        Assert.Contains("Quarterly Revenue", sheetXml, StringComparison.Ordinal);
        Assert.Contains("FINANCE APPROVED", sheetXml, StringComparison.Ordinal);

        byte[] xlsxTabular = ReportXlsxExporter.Export(def, ds);
        string tabularXml = ExtractXlsxSheetXml(xlsxTabular);
        Assert.Contains("Q1", tabularXml, StringComparison.Ordinal);
        Assert.Contains("240", tabularXml, StringComparison.Ordinal);

        // ReportViewer renders with CustomElementRegistry into live bitmap
        using var host = new ReportingHost(1080, 760);
        var viewer = new ReportViewer
        {
            Report = def,
            DataSource = ds,
            CustomElementRegistry = registry,
        };
        host.Mount(viewer);
        Assert.Equal(1, viewer.TotalPages);
        using var bmp = host.RenderBitmap();
        Assert.True(ReportingHost.CountNonColorPixels(bmp, AwAUI.Color.White) > 800);
    }

    [Fact]
    public void Issue42_ReportDesigner_SupportsChartAndCustomToolbox_JsonRoundTrip_AndPreview()
    {
        var registry = new ReportCustomElementRegistry()
            .Register(new ApprovalStampRenderer());

        var designer = new ReportDesigner
        {
            DataSource = CreateSalesDataSource(),
            CustomElementRegistry = registry,
        };

        using var host = new ReportingHost(1200, 780);
        host.Mount(designer);

        // Toolbox buttons for Chart and Custom exist
        Assert.NotNull(host.FindBySlot("arc-designer-tool-chart"));
        Assert.NotNull(host.FindBySlot("arc-designer-tool-custom"));

        ReportElement chart = designer.AddElement(ReportElementKind.Chart);
        chart.ChartKind = ReportChartKind.Line;
        chart.ChartTitle = "Pipeline Trend";
        ReportElement custom = designer.AddElement(ReportElementKind.Custom);
        custom.CustomTypeKey = "approval-stamp";
        custom.CustomProperties = new Dictionary<string, string> { ["approver"] = "VP Finance" };
        host.Frame();

        // JSON round-trip preserves all new Chart and Custom metadata
        string json = designer.SaveJson(indented: true);
        Assert.Contains("\"chartKind\"", json, StringComparison.Ordinal);
        Assert.Contains("\"customTypeKey\"", json, StringComparison.Ordinal);

        Assert.True(designer.LoadJson(json));
        host.Frame();

        var allElements = designer.CurrentReport.Bands.SelectMany(static b => b.Elements).ToList();
        var loadedChart = allElements.FirstOrDefault(static e => e.Kind == ReportElementKind.Chart);
        var loadedCustom = allElements.FirstOrDefault(static e => e.Kind == ReportElementKind.Custom);
        Assert.NotNull(loadedChart);
        Assert.NotNull(loadedCustom);
        Assert.Equal(ReportChartKind.Line, loadedChart!.ChartKind);
        Assert.Equal("Pipeline Trend", loadedChart.ChartTitle);
        Assert.Equal("approval-stamp", loadedCustom!.CustomTypeKey);
        Assert.Equal("VP Finance", loadedCustom.CustomProperties?["approver"]);

        // Toggle into preview mode seamlessly with custom registry
        designer.TogglePreview();
        host.Frame();
        Assert.True(designer.IsPreviewMode);
        Assert.NotNull(host.FindBySlot("arc-report-viewer"));
    }
}
