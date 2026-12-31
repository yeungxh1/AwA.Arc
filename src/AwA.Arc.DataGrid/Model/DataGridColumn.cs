using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI.UI;

namespace AwA.Arc.DataGrid;

/// <summary>
/// Column definition for <see cref="DataGrid"/> and <see cref="DataGridStore"/>.
/// </summary>
public sealed class DataGridColumn
{
    public DataGridColumn()
    {
    }

    public DataGridColumn(
        string key,
        string header,
        DataGridColumnType columnType = DataGridColumnType.Text,
        double width = 140.0,
        double minWidth = 64.0,
        double maxWidth = 640.0,
        DataGridPinSide pinSide = DataGridPinSide.None,
        bool sortable = true,
        bool filterable = true,
        bool editable = true,
        bool hidden = false,
        DataGridAlign? align = null,
        string? format = null,
        IReadOnlyList<string>? selectOptions = null,
        DataGridAggregate aggregate = DataGridAggregate.None,
        Func<object?, DataGridValidationResult>? validator = null)
    {
        Key = key ?? throw new ArgumentNullException(nameof(key));
        Header = header ?? throw new ArgumentNullException(nameof(header));
        ColumnType = columnType;
        Width = width;
        MinWidth = minWidth;
        MaxWidth = maxWidth;
        PinSide = pinSide;
        Sortable = sortable;
        Filterable = filterable;
        Editable = editable;
        Hidden = hidden;
        Align = align;
        Format = format;
        SelectOptions = selectOptions;
        Aggregate = aggregate;
        Validator = validator;
    }

    /// <summary>Unique column key matching row dictionary keys.</summary>
    public string Key { get; set; } = string.Empty;

    /// <summary>Display header text.</summary>
    public string Header { get; set; } = string.Empty;

    /// <summary>Column value type controlling formatting, sorting, filtering, and editing.</summary>
    public DataGridColumnType ColumnType { get; set; } = DataGridColumnType.Text;

    /// <summary>Initial or preferred column width in pixels.</summary>
    public double Width { get; set; } = 140.0;

    /// <summary>Minimum allowed width in pixels during resizing.</summary>
    public double MinWidth { get; set; } = 64.0;

    /// <summary>Maximum allowed width in pixels during resizing.</summary>
    public double MaxWidth { get; set; } = 640.0;

    /// <summary>Horizontal pinning edge (<see cref="DataGridPinSide.None"/>, <see cref="DataGridPinSide.Left"/>, or <see cref="DataGridPinSide.Right"/>).</summary>
    public DataGridPinSide PinSide { get; set; } = DataGridPinSide.None;

    /// <summary>Whether clicking the header sorts by this column.</summary>
    public bool Sortable { get; set; } = true;

    /// <summary>Whether the column participates in filter row expressions.</summary>
    public bool Filterable { get; set; } = true;

    /// <summary>Whether cells in this column can be edited inline, pasted into, cleared, or filled.</summary>
    public bool Editable { get; set; } = true;

    /// <summary>Whether the column is hidden by default.</summary>
    public bool Hidden { get; set; }

    /// <summary>Explicit alignment; when null, numeric columns align right, booleans align center, and others align left.</summary>
    public DataGridAlign? Align { get; set; }

    /// <summary>Optional format string (e.g. <c>"N2"</c>, <c>"C2"</c>, <c>"P1"</c>, <c>"yyyy-MM-dd"</c>).</summary>
    public string? Format { get; set; }

    /// <summary>Number of decimal places when formatting numeric values without an explicit numeric format specifier.</summary>
    public int Decimals { get; set; }

    /// <summary>Currency symbol for <see cref="DataGridColumnType.Currency"/> columns.</summary>
    public string CurrencySymbol { get; set; } = "$";

    /// <summary>Allowed options for <see cref="DataGridColumnType.Select"/> columns.</summary>
    public IReadOnlyList<string>? SelectOptions { get; set; }

    /// <summary>Summary aggregation function displayed in totals and group header rows.</summary>
    public DataGridAggregate Aggregate { get; set; } = DataGridAggregate.None;

    /// <summary>Optional validator invoked before committing edits to cells in this column.</summary>
    public Func<object?, DataGridValidationResult>? Validator { get; set; }

    /// <summary>Declarative validation rules evaluated alongside <see cref="Validator"/>.</summary>
    public IReadOnlyList<DataGridValidationRule>? ValidationRules { get; set; }

    /// <summary>Optional column band/group header path (e.g. <c>"Sales"</c> or <c>"Sales/Q1"</c>) for multi-level headers.</summary>
    public string? Band { get; set; }

    /// <summary>When true, cell text wraps across multiple lines instead of single-line ellipsis truncation.</summary>
    public bool WrapText { get; set; }

    /// <summary>Optional max wrapped lines when <see cref="WrapText"/> is enabled.</summary>
    public int? MaxLines { get; set; }

    /// <summary>When true, contiguous rows with equal values merge vertically in this column.</summary>
    public bool MergeSameValue { get; set; }

    /// <summary>Optional custom predicate determining whether two contiguous rows merge vertically.</summary>
    public Func<DataGridRow, DataGridRow, DataGridColumn, bool>? MergePredicate { get; set; }

    /// <summary>Optional custom aggregate delegate used when <see cref="Aggregate"/> is <see cref="DataGridAggregate.Custom"/>.</summary>
    public Func<IReadOnlyList<object?>, decimal?>? CustomAggregate { get; set; }

    /// <summary>Optional custom text formatter aggregate delegate.</summary>
    public Func<IReadOnlyList<object?>, string>? CustomAggregateText { get; set; }

    /// <summary>Additional summary definitions displayed alongside <see cref="Aggregate"/> (multi-summary per column).</summary>
    public IReadOnlyList<DataGridAggregateDefinition>? AdditionalAggregates { get; set; }

    /// <summary>When true on numeric columns, renders +/- stepper controls inside the inline editor.</summary>
    public bool UseStepper { get; set; }

    /// <summary>Step increment for numeric stepper editors.</summary>
    public decimal NumberStep { get; set; } = 1m;

    /// <summary>Optional minimum allowed value for numeric stepper editors.</summary>
    public decimal? NumberMin { get; set; }

    /// <summary>Optional maximum allowed value for numeric stepper editors.</summary>
    public decimal? NumberMax { get; set; }

    /// <summary>Optional callback providing filtered options for <see cref="DataGridColumnType.Lookup"/> inline editors.</summary>
    public Func<string, IReadOnlyList<string>>? LookupProvider { get; set; }

    /// <summary>
    /// Optional rich <see cref="Lookup"/> picker configuration for <see cref="DataGridColumnType.Lookup"/> columns.
    /// When set, editing opens the full <see cref="Lookup"/> Dropdown or Modal picker with multi-column search,
    /// local or async remote paging, display label resolution, and atomic multi-field writeback.
    /// When null, <see cref="DataGridColumnType.Lookup"/> falls back to <see cref="LookupProvider"/>.
    /// </summary>
    public DataGridLookupEditorOptions? LookupEditor { get; set; }

    /// <summary>Optional input mask for <see cref="DataGridColumnType.Masked"/> editors (e.g. <c>"(###) ###-####"</c>).</summary>
    public string? InputMask { get; set; }

    /// <summary>Sparkline rendering mode for <see cref="DataGridColumnType.Sparkline"/> columns.</summary>
    public DataGridSparklineMode SparklineMode { get; set; } = DataGridSparklineMode.Line;

    /// <summary>Optional stroke/fill CSS color for sparklines.</summary>
    public string? SparklineColor { get; set; }

    /// <summary>Thumbnail pixel size for <see cref="DataGridColumnType.Image"/> cells.</summary>
    public double ImageSize { get; set; } = 28.0;

    /// <summary>
    /// Optional custom cell content renderer for non-editing cells. When set and returning a non-null
    /// <see cref="Node"/>, replaces the built-in typed display renderer; returning <see langword="null"/>
    /// falls back to the built-in renderer for that cell.
    /// </summary>
    public Func<DataGridCellRenderContext, Node?>? CellTemplate { get; set; }

    /// <summary>
    /// Optional custom inline cell editor factory. When set and returning a non-null <see cref="Node"/>,
    /// replaces the built-in inline editor while reusing <see cref="DataGridEditSession"/>,
    /// <see cref="DataGridStore"/> validation, undo/redo, change events, and focus restoration.
    /// Returning <see langword="null"/> falls back to the built-in editor for that cell.
    /// </summary>
    public Func<DataGridCellEditorContext, Node?>? CellEditorTemplate { get; set; }

    /// <summary>True when <see cref="ColumnType"/> is Number, Currency, or Percent.</summary>
    public bool IsNumeric => ColumnType is DataGridColumnType.Number or DataGridColumnType.Currency or DataGridColumnType.Percent;

    /// <summary>Resolved horizontal alignment.</summary>
    public DataGridAlign EffectiveAlign => Align ?? ColumnType switch
    {
        DataGridColumnType.Number or DataGridColumnType.Currency or DataGridColumnType.Percent => DataGridAlign.Right,
        DataGridColumnType.Boolean or DataGridColumnType.Image or DataGridColumnType.Sparkline => DataGridAlign.Center,
        _ => DataGridAlign.Left,
    };

    /// <summary>Resolved format descriptor combining <see cref="ColumnType"/>, <see cref="Decimals"/>, <see cref="CurrencySymbol"/>, and <see cref="Format"/>.</summary>
    public DataGridCellFormat CellFormat
    {
        get
        {
            int decimals = Decimals;
            if (decimals == 0 && !string.IsNullOrEmpty(Format))
            {
                decimals = ParseDecimalsFromFormat(Format, ColumnType);
            }
            return new DataGridCellFormat(ColumnType, decimals, string.IsNullOrEmpty(CurrencySymbol) ? "$" : CurrencySymbol, Format);
        }
    }

    /// <summary>Clamps <paramref name="width"/> into [<see cref="MinWidth"/>, <see cref="MaxWidth"/>].</summary>
    public double ClampWidth(double width)
    {
        double min = Math.Max(32.0, MinWidth);
        double max = Math.Max(min, MaxWidth > 0 ? MaxWidth : 640.0);
        return Math.Clamp(width, min, max);
    }

    private static int ParseDecimalsFromFormat(string format, DataGridColumnType type)
    {
        if (type is not (DataGridColumnType.Number or DataGridColumnType.Currency or DataGridColumnType.Percent))
        {
            return 0;
        }
        ReadOnlySpan<char> span = format.AsSpan().Trim();
        if (span.Length >= 2 && char.IsLetter(span[0]) && int.TryParse(span[1..], NumberStyles.None, CultureInfo.InvariantCulture, out int prec))
        {
            return Math.Clamp(prec, 0, 10);
        }
        int dot = span.IndexOf('.');
        if (dot >= 0)
        {
            int count = 0;
            for (int i = dot + 1; i < span.Length; i++)
            {
                if (span[i] is '0' or '#')
                {
                    count++;
                }
                else
                {
                    break;
                }
            }
            return Math.Clamp(count, 0, 10);
        }
        return 0;
    }
}
