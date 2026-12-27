using System;
using System.Collections.Generic;
using System.Linq;

namespace AwA.Arc.Reporting;

/// <summary>Supported visual element types inside a <see cref="ReportBand"/>.</summary>
public enum ReportElementKind
{
    Text = 0,
    Field = 1,
    Image = 2,
    Line = 3,
    Rect = 4,
    CheckBox = 5,
    Barcode = 6,
    Table = 7,
    Chart = 8,
    Custom = 9,
}

/// <summary>Supported built-in chart visualizations for <see cref="ReportElementKind.Chart"/>.</summary>
public enum ReportChartKind
{
    Bar = 0,
    Line = 1,
    Pie = 2,
}

/// <summary>Column definition for a dynamic <see cref="ReportElementKind.Table"/> element.</summary>
public sealed class ReportTableColumn
{
    public string Header { get; set; } = string.Empty;
    public string Expression { get; set; } = string.Empty;
    public double WidthMm { get; set; } = 30.0;
    public ReportHorizontalAlign Align { get; set; } = ReportHorizontalAlign.Left;
    public string? Format { get; set; }
    /// <summary>Optional footer aggregate expression (e.g., <c>Sum([Amount])</c>).</summary>
    public string? FooterExpression { get; set; }

    public ReportTableColumn Clone() => new()
    {
        Header = Header,
        Expression = Expression,
        WidthMm = WidthMm,
        Align = Align,
        Format = Format,
        FooterExpression = FooterExpression,
    };
}

/// <summary>
/// Declarative element placed inside a <see cref="ReportBand"/>. Uses a flat AOT-friendly DTO structure
/// covering Text, Field, Image, Line, Rect, CheckBox, Barcode, Table, Chart, and Custom elements without polymorphic reflection.
/// </summary>
public sealed class ReportElement
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N")[..10];
    public string Name { get; set; } = string.Empty;
    public ReportElementKind Kind { get; set; } = ReportElementKind.Text;

    // Position and size in report units (default mm) relative to band top-left.
    public double XMm { get; set; }
    public double YMm { get; set; }
    public double WidthMm { get; set; } = 40.0;
    public double HeightMm { get; set; } = 7.0;

    // Content and data binding
    public string? Text { get; set; }
    public string? Expression { get; set; }
    public string? Format { get; set; }

    // Typography & styling
    public string FontFamily { get; set; } = "Helvetica";
    public double FontSizePt { get; set; } = 9.5;
    public bool Bold { get; set; }
    public bool Italic { get; set; }
    public bool Underline { get; set; }
    public string ForegroundColor { get; set; } = "#0F172A";
    public string? BackgroundColor { get; set; }
    public string? BorderColor { get; set; }
    public double BorderWidthMm { get; set; }
    public double CornerRadiusMm { get; set; }
    public ReportHorizontalAlign Align { get; set; } = ReportHorizontalAlign.Left;
    public ReportVerticalAlign VerticalAlign { get; set; } = ReportVerticalAlign.Middle;
    public double PaddingMm { get; set; } = 1.0;
    public bool WordWrap { get; set; } = true;

    // Visibility
    public bool Visible { get; set; } = true;
    public string? VisibleExpression { get; set; }

    // Line properties
    public ReportLineOrientation LineOrientation { get; set; } = ReportLineOrientation.Horizontal;
    public double StrokeWidthMm { get; set; } = 0.35;
    public bool Dashed { get; set; }

    // CheckBox properties
    public bool Checked { get; set; }

    // Barcode properties (encoded via AwA.Arc.QrCode)
    public ReportBarcodeType BarcodeType { get; set; } = ReportBarcodeType.QrCode;
    public bool BarcodeShowText { get; set; } = true;

    // Image properties
    public string? ImageBase64 { get; set; }
    public string? ImageDataUri { get; set; }
    public string? ImageMimeType { get; set; }
    public bool PreserveAspectRatio { get; set; } = true;

    // Table properties
    public string? TableDataKey { get; set; }
    public double TableHeaderHeightMm { get; set; } = 8.0;
    public double TableRowHeightMm { get; set; } = 7.0;
    public bool RepeatHeaderOnNewPage { get; set; } = true;
    public bool TableShowFooter { get; set; }
    public string TableHeaderBackgroundColor { get; set; } = "#EEF2F7";
    public string? TableZebraBackgroundColor { get; set; } = "#F8FAFC";
    public List<ReportTableColumn> TableColumns { get; set; } = new();

    // Chart properties
    public ReportChartKind ChartKind { get; set; } = ReportChartKind.Bar;
    public string? ChartTitle { get; set; }
    public string? ChartDataKey { get; set; }
    public string? ChartLabelExpression { get; set; }
    public string? ChartValueExpression { get; set; }
    public string? ChartSeriesColor { get; set; }

    // Custom element properties (dispatched via ReportCustomElementRegistry)
    public string? CustomTypeKey { get; set; }
    public Dictionary<string, string>? CustomProperties { get; set; }

    public ReportElement Clone() => new()
    {
        Id = Id,
        Name = Name,
        Kind = Kind,
        XMm = XMm,
        YMm = YMm,
        WidthMm = WidthMm,
        HeightMm = HeightMm,
        Text = Text,
        Expression = Expression,
        Format = Format,
        FontFamily = FontFamily,
        FontSizePt = FontSizePt,
        Bold = Bold,
        Italic = Italic,
        Underline = Underline,
        ForegroundColor = ForegroundColor,
        BackgroundColor = BackgroundColor,
        BorderColor = BorderColor,
        BorderWidthMm = BorderWidthMm,
        CornerRadiusMm = CornerRadiusMm,
        Align = Align,
        VerticalAlign = VerticalAlign,
        PaddingMm = PaddingMm,
        WordWrap = WordWrap,
        Visible = Visible,
        VisibleExpression = VisibleExpression,
        LineOrientation = LineOrientation,
        StrokeWidthMm = StrokeWidthMm,
        Dashed = Dashed,
        Checked = Checked,
        BarcodeType = BarcodeType,
        BarcodeShowText = BarcodeShowText,
        ImageBase64 = ImageBase64,
        ImageDataUri = ImageDataUri,
        ImageMimeType = ImageMimeType,
        PreserveAspectRatio = PreserveAspectRatio,
        TableDataKey = TableDataKey,
        TableHeaderHeightMm = TableHeaderHeightMm,
        TableRowHeightMm = TableRowHeightMm,
        RepeatHeaderOnNewPage = RepeatHeaderOnNewPage,
        TableShowFooter = TableShowFooter,
        TableHeaderBackgroundColor = TableHeaderBackgroundColor,
        TableZebraBackgroundColor = TableZebraBackgroundColor,
        TableColumns = TableColumns.Select(static c => c.Clone()).ToList(),
        ChartKind = ChartKind,
        ChartTitle = ChartTitle,
        ChartDataKey = ChartDataKey,
        ChartLabelExpression = ChartLabelExpression,
        ChartValueExpression = ChartValueExpression,
        ChartSeriesColor = ChartSeriesColor,
        CustomTypeKey = CustomTypeKey,
        CustomProperties = CustomProperties is not null
            ? new Dictionary<string, string>(CustomProperties, StringComparer.OrdinalIgnoreCase)
            : null,
    };
}
