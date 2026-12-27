using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace AwA.Arc.Reporting;

/// <summary>
/// Source-generated AOT and trimming-safe JSON serialization context for <c>AwA.Arc.Reporting</c>.
/// </summary>
[JsonSourceGenerationOptions(
    GenerationMode = JsonSourceGenerationMode.Default,
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    UseStringEnumConverter = true,
    PropertyNameCaseInsensitive = true,
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    WriteIndented = false)]
[JsonSerializable(typeof(ReportDefinition))]
[JsonSerializable(typeof(PrintTemplateDefinition))]
[JsonSerializable(typeof(ReportPageSettings))]
[JsonSerializable(typeof(ReportMargins))]
[JsonSerializable(typeof(ReportBand))]
[JsonSerializable(typeof(List<ReportBand>))]
[JsonSerializable(typeof(CrossTabDefinition))]
[JsonSerializable(typeof(ReportElement))]
[JsonSerializable(typeof(List<ReportElement>))]
[JsonSerializable(typeof(ReportTableColumn))]
[JsonSerializable(typeof(List<ReportTableColumn>))]
[JsonSerializable(typeof(Dictionary<string, string>))]
[JsonSerializable(typeof(ReportUnit))]
[JsonSerializable(typeof(ReportPaperSize))]
[JsonSerializable(typeof(ReportOrientation))]
[JsonSerializable(typeof(ReportHorizontalAlign))]
[JsonSerializable(typeof(ReportVerticalAlign))]
[JsonSerializable(typeof(ReportLineOrientation))]
[JsonSerializable(typeof(ReportBarcodeType))]
[JsonSerializable(typeof(ReportElementKind))]
[JsonSerializable(typeof(ReportChartKind))]
[JsonSerializable(typeof(ReportBandKind))]
[JsonSerializable(typeof(CrossTabAggregate))]
public sealed partial class ReportJsonContext : JsonSerializerContext;

/// <summary>Indented variant of <see cref="ReportJsonContext"/> for human-readable save/export output.</summary>
[JsonSourceGenerationOptions(
    GenerationMode = JsonSourceGenerationMode.Default,
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    UseStringEnumConverter = true,
    PropertyNameCaseInsensitive = true,
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    WriteIndented = true)]
[JsonSerializable(typeof(ReportDefinition))]
[JsonSerializable(typeof(PrintTemplateDefinition))]
internal sealed partial class ReportIndentedJsonContext : JsonSerializerContext;
