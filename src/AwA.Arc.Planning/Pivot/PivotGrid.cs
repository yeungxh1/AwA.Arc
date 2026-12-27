using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using AwAUI;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Planning;

/// <summary>
/// Generic, controlled PivotGrid supporting typed getters or dictionary rows, nested multi-dimension
/// rows &amp; columns, drag/click field zone configurator, expand/collapse, subtotals &amp; grand totals,
/// Top N filter, sort &amp; value filters, drill-down detail callback, and async remote mode
/// (<see cref="IPivotRemoteSource"/> with cancellation, loading, error, and Retry).
/// </summary>
public sealed partial class PivotGrid : Component
{
    private readonly State<int> _version = new(0);
    private readonly State<string> _announcement = new("");

    private List<PivotField> _fields = [];
    private IReadOnlyList<object> _rows = Array.Empty<object>();
    private PivotTopNFilter? _topN;
    private readonly HashSet<string> _collapsedRowPaths = new(StringComparer.Ordinal);
    private readonly HashSet<string> _collapsedColPaths = new(StringComparer.Ordinal);

    private IReadOnlyList<PivotField>? _syncedFields;
    private IReadOnlyList<object>? _syncedRows;
    private PivotTopNFilter? _syncedTopN;
    private IPivotRemoteSource? _syncedRemote;

    private PivotResult? _result;
    private string? _draggingFieldKey;
    private bool _isLoading;
    private string? _errorMessage;
    private CancellationTokenSource? _remoteCts;
    private int _remoteRequestSeq;
    private bool _initialized;

    // ---- Public Controlled API ----
    public IReadOnlyList<PivotField>? Fields { get; set; }
    public IReadOnlyList<object>? Rows { get; set; }
    public PivotTopNFilter? TopN { get; set; }
    public IPivotRemoteSource? RemoteSource { get; set; }
    public bool ShowConfigurator { get; set; } = true;
    public string AriaLabel { get; set; } = "Pivot grid";
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    public Action<PivotDrillDownArgs>? OnDrillDown { get; set; }
    public Action<IReadOnlyList<PivotField>>? OnFieldsChange { get; set; }
    public Action<PivotTopNFilter?>? OnTopNChange { get; set; }

    public PivotResult? CurrentResult => _result;
    public bool IsLoading => _isLoading;
    public string? ErrorMessage => _errorMessage;

    // ---- Public Commands ----

    public void MoveFieldToZone(string fieldKey, PivotZone zone)
    {
        int idx = FindFieldIndex(fieldKey);
        if (idx < 0) return;
        if (_fields[idx].Zone == zone) return;
        _fields[idx] = _fields[idx] with { Zone = zone };
        OnFieldsChange?.Invoke(_fields);
        _announcement.Value = string.Concat("Moved ", _fields[idx].Label, " to ", zone.ToString());
        Recompute();
    }

    public void ToggleFieldSort(string fieldKey)
    {
        int idx = FindFieldIndex(fieldKey);
        if (idx < 0) return;
        var next = _fields[idx].SortDirection == PivotSortDirection.Ascending
            ? PivotSortDirection.Descending
            : PivotSortDirection.Ascending;
        _fields[idx] = _fields[idx] with { SortDirection = next };
        OnFieldsChange?.Invoke(_fields);
        Recompute();
    }

    public void CycleMeasureAggregate(string fieldKey)
    {
        int idx = FindFieldIndex(fieldKey);
        if (idx < 0) return;
        var next = _fields[idx].Aggregate switch
        {
            PivotAggregate.Sum => PivotAggregate.Average,
            PivotAggregate.Average => PivotAggregate.Count,
            PivotAggregate.Count => PivotAggregate.Min,
            PivotAggregate.Min => PivotAggregate.Max,
            PivotAggregate.Max => PivotAggregate.DistinctCount,
            PivotAggregate.DistinctCount => _fields[idx].CustomAggregate is not null ? PivotAggregate.Custom : PivotAggregate.Sum,
            _ => PivotAggregate.Sum,
        };
        _fields[idx] = _fields[idx] with { Aggregate = next };
        OnFieldsChange?.Invoke(_fields);
        Recompute();
    }

    public void SetTopN(PivotTopNFilter? filter)
    {
        _topN = filter;
        OnTopNChange?.Invoke(filter);
        Recompute();
    }

    public void ToggleRowCollapse(string pathKey)
    {
        if (!_collapsedRowPaths.Add(pathKey)) _collapsedRowPaths.Remove(pathKey);
        Recompute();
    }

    public void ToggleColumnCollapse(string pathKey)
    {
        if (!_collapsedColPaths.Add(pathKey)) _collapsedColPaths.Remove(pathKey);
        Recompute();
    }

    /// <summary>Executes or retries the remote pivot query when <see cref="RemoteSource"/> is configured.</summary>
    public Task RefreshRemoteAsync() => ExecuteRemoteQueryAsync();

    /// <summary>Invokes <see cref="OnDrillDown"/> with exact underlying rows for the given cell coordinates.</summary>
    public PivotDrillDownArgs InvokeDrillDown(int rowIndex, int colNodeIndex, int measureIndex = 0)
    {
        var res = _result ?? PivotEngine.Compute(_rows, _fields, _topN, _collapsedRowPaths, _collapsedColPaths);
        var rn = res.Rows[Math.Clamp(rowIndex, 0, Math.Max(0, res.Rows.Count - 1))];
        var cn = res.Columns[Math.Clamp(colNodeIndex, 0, Math.Max(0, res.Columns.Count - 1))];
        int measCount = Math.Max(1, res.MeasureFields.Count);
        int slot = Math.Clamp(colNodeIndex * measCount + measureIndex, 0, res.Values.GetLength(1) - 1);
        string measureKey = res.MeasureFields.Count > 0 ? res.MeasureFields[Math.Clamp(measureIndex, 0, res.MeasureFields.Count - 1)].Key : "__count__";
        var matching = RemoteSource is null
            ? PivotEngine.DrillDown(_rows, _fields, rn.Path, cn.Path, _topN)
            : [];
        var args = new PivotDrillDownArgs(rn.Path, cn.Path, measureKey, res.Values[Math.Clamp(rowIndex, 0, res.Rows.Count - 1), slot], matching);
        OnDrillDown?.Invoke(args);
        return args;
    }

    // ---- Lifecycle ----
    protected override void OnUnmount()
    {
        CancelPendingRemote();
    }

    protected override Node Build()
    {
        SyncProps();
        _ = _version.Value;

        var children = new NodeList(4);
        if (ShowConfigurator) children.Add(BuildConfigurator());

        if (_isLoading)
        {
            var loading = new Div
            {
                Class = "flex items-center justify-center gap-2 p-6 text-xs text-muted",
                Children = [PlanningParts.Glyph(ArcIcons.LoaderCircle, "size-4"), new UIText("Loading pivot data...")],
            };
            loading.Attributes["data-slot"] = "arc-pivot-loading";
            loading.Attributes["role"] = "status";
            children.Add(loading);
        }
        else if (!string.IsNullOrEmpty(_errorMessage))
        {
            var err = new Div
            {
                Class = "flex items-center justify-between gap-3 rounded-control border border-danger/30 bg-danger-subtle p-4 m-3 text-xs text-danger",
                Children =
                [
                    new UIText(_errorMessage),
                    PlanningParts.ToolbarButton("Retry", () => _ = RefreshRemoteAsync(), ArcIcons.RefreshCw, slot: "arc-pivot-retry"),
                ],
            };
            err.Attributes["data-slot"] = "arc-pivot-error";
            err.Attributes["role"] = "alert";
            children.Add(err);
        }
        else if (_result is not null)
        {
            children.Add(BuildMatrix(_result));
        }

        children.Add(PlanningParts.Announcer(() => _announcement.Value));
        var root = new Div { Children = children };
        root.Attributes["role"] = "region";
        root.Attributes["aria-label"] = AriaLabel;

        return PlanningParts.Style(
            root,
            "arc-pivot-grid",
            "flex w-full min-w-0 flex-col overflow-hidden rounded-panel border border-border bg-surface text-foreground",
            Class,
            Rest);
    }

    private Div BuildConfigurator()
    {
        var zones = new[] { PivotZone.Unused, PivotZone.Rows, PivotZone.Columns, PivotZone.Values, PivotZone.Filters };
        var cards = new NodeList(zones.Length);
        for (int z = 0; z < zones.Length; z++)
        {
            var zone = zones[z];
            var chips = new NodeList();
            for (int i = 0; i < _fields.Count; i++)
            {
                var f = _fields[i];
                if (f.Zone != zone) continue;
                string key = f.Key;
                string chipLabel = zone == PivotZone.Values ? string.Concat(f.Label, " (", f.Aggregate.ToString(), ")") : f.Label;
                var chip = new Div
                {
                    Class = "inline-flex items-center gap-1 rounded-pill border border-border bg-surface px-2 py-0.5 text-[11px] font-medium text-foreground cursor-grab",
                    Children =
                    [
                        new UIText(chipLabel),
                        PlanningParts.ToolbarButton(
                            "→",
                            () =>
                            {
                                var nextZone = zone == PivotZone.Filters ? PivotZone.Unused : zone + 1;
                                MoveFieldToZone(key, nextZone);
                            },
                            ariaLabel: "Move " + f.Label + " to next zone",
                            extraClass: "h-4 px-1 border-0 bg-transparent text-[10px]"),
                    ],
                    OnPointerDown = e =>
                    {
                        _draggingFieldKey = key;
                        e.StopPropagation();
                    },
                };
                chip.Attributes["data-slot"] = "arc-pivot-field-chip";
                chip.Attributes["data-field-key"] = key;
                chips.Add(chip);
            }

            var zoneBox = new Div
            {
                Class = "flex flex-col gap-1.5 rounded-control border border-border-subtle bg-surface-muted/40 p-2 min-w-[120px] flex-1",
                Children =
                [
                    new UIText(zone.ToString()) { Class = "text-[10px] font-semibold uppercase tracking-wide text-secondary" },
                    new Div { Class = "flex items-center gap-1 flex-wrap min-h-[24px]", Children = chips },
                ],
                OnPointerUp = _ =>
                {
                    if (_draggingFieldKey is { } fk)
                    {
                        _draggingFieldKey = null;
                        MoveFieldToZone(fk, zone);
                    }
                },
            };
            zoneBox.Attributes["data-slot"] = "arc-pivot-zone";
            zoneBox.Attributes["data-zone"] = zone.ToString();
            cards.Add(zoneBox);
        }

        return new Div
        {
            Class = "flex items-stretch gap-2 border-b border-border bg-surface-raised p-2.5 flex-wrap",
            Children = cards,
        };
    }

    private Div BuildMatrix(PivotResult res)
    {
        int measCount = Math.Max(1, res.MeasureFields.Count);
        var headerCells = new NodeList(res.Columns.Count * measCount + 1)
        {
            new Div
            {
                Class = "w-44 shrink-0 px-3 py-2 text-xs font-semibold text-secondary border-r border-border-subtle",
                Children = [new UIText("Rows / Columns")],
            },
        };

        for (int c = 0; c < res.Columns.Count; c++)
        {
            var cn = res.Columns[c];
            for (int m = 0; m < measCount; m++)
            {
                string colTitle = res.MeasureFields.Count > 1 ? string.Concat(cn.Label, " · ", res.MeasureFields[m].Label) : cn.Label;
                var hcChildren = new NodeList(2);
                if (cn.HasChildren && m == 0)
                {
                    string pk = cn.PathKey;
                    hcChildren.Add(PlanningParts.ToolbarButton(
                        cn.IsCollapsed ? "+" : "−",
                        () => ToggleColumnCollapse(pk),
                        ariaLabel: (cn.IsCollapsed ? "Expand " : "Collapse ") + cn.Label,
                        extraClass: "h-4 w-4 px-0 text-[10px]"));
                }
                hcChildren.Add(new UIText(colTitle) { Class = "truncate" });
                headerCells.Add(new Div
                {
                    Class = PlanningParts.Cn(
                        "flex-1 min-w-[92px] flex items-center justify-end gap-1 px-2.5 py-2 text-xs font-semibold",
                        cn.IsGrandTotal ? "bg-accent-subtle/40 text-accent" : "text-secondary"),
                    Children = hcChildren,
                });
            }
        }

        var rows = new NodeList(res.Rows.Count + 1)
        {
            new Div { Class = "flex items-center border-b border-border bg-surface-muted/50", Children = headerCells },
        };

        for (int r = 0; r < res.Rows.Count; r++)
        {
            var rn = res.Rows[r];
            int rowIdx = r;
            var labelChildren = new NodeList(2);
            if (rn.HasChildren)
            {
                string pk = rn.PathKey;
                labelChildren.Add(PlanningParts.ToolbarButton(
                    rn.IsCollapsed ? "+" : "−",
                    () => ToggleRowCollapse(pk),
                    ariaLabel: (rn.IsCollapsed ? "Expand " : "Collapse ") + rn.Label,
                    extraClass: "h-4 w-4 px-0 text-[10px] shrink-0"));
            }
            labelChildren.Add(new UIText(rn.Label) { Class = "truncate" });

            var cells = new NodeList(res.Columns.Count * measCount + 1)
            {
                new Div
                {
                    Class = PlanningParts.Cn(
                        "w-44 shrink-0 flex items-center gap-1.5 py-1.5 pr-2 text-xs border-r border-border-subtle",
                        rn.IsGrandTotal || rn.IsSubtotal ? "font-semibold text-foreground" : "text-foreground"),
                    Style = string.Create(CultureInfo.InvariantCulture, $"padding-left: {10 + rn.Depth * 14}px;"),
                    Children = labelChildren,
                },
            };

            for (int c = 0; c < res.Columns.Count; c++)
            {
                int colNodeIdx = c;
                var cn = res.Columns[c];
                for (int m = 0; m < measCount; m++)
                {
                    int measIdx = m;
                    int slot = c * measCount + m;
                    string txt = res.FormattedValues[r, slot] ?? "—";
                    var cellBtn = new UIButton
                    {
                        Class = PlanningParts.Cn(
                            "flex-1 min-w-[92px] border-0 bg-transparent px-2.5 py-1.5 text-right text-xs tabular-nums cursor-pointer hover:bg-accent-subtle/40 outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                            rn.IsGrandTotal || cn.IsGrandTotal ? "font-semibold text-accent bg-accent-subtle/20" : (rn.IsSubtotal ? "font-semibold text-foreground" : "text-foreground")),
                        OnClick = _ => InvokeDrillDown(rowIdx, colNodeIdx, measIdx),
                        Children = [new UIText(txt)],
                    };
                    cellBtn.Attributes["type"] = "button";
                    cellBtn.Attributes["role"] = "gridcell";
                    cells.Add(cellBtn);
                }
            }

            var rowEl = new Div
            {
                Class = PlanningParts.Cn(
                    "flex items-center border-b border-border-subtle",
                    rn.IsGrandTotal ? "bg-surface-muted/60" : (rn.IsSubtotal ? "bg-surface-muted/30" : null)),
                Children = cells,
            };
            rowEl.Attributes["role"] = "row";
            rows.Add(rowEl);
        }

        var grid = new Div { Class = "overflow-x-auto", Children = [new Div { Class = "min-w-fit", Children = rows }] };
        grid.Attributes["role"] = "grid";
        return grid;
    }

    private void SyncProps()
    {
        var fields = Fields ?? Array.Empty<PivotField>();
        var rows = Rows ?? Array.Empty<object>();
        bool changed = !_initialized
            || !ReferenceEquals(_syncedFields, fields)
            || !ReferenceEquals(_syncedRows, rows)
            || !Equals(_syncedTopN, TopN)
            || !ReferenceEquals(_syncedRemote, RemoteSource);

        if (!changed) return;
        _initialized = true;
        _syncedFields = fields;
        _syncedRows = rows;
        _syncedTopN = TopN;
        _syncedRemote = RemoteSource;
        _fields = new List<PivotField>(fields);
        _rows = rows;
        _topN = TopN;

        if (RemoteSource is null)
        {
            _isLoading = false;
            _errorMessage = null;
            _result = PivotEngine.Compute(_rows, _fields, _topN, _collapsedRowPaths, _collapsedColPaths);
        }
        else
        {
            // Keep state write out of Build() — caller or OnMount triggers RefreshRemoteAsync
            _result ??= null;
        }
    }

    protected override void OnMount()
    {
        if (RemoteSource is not null)
        {
            _ = ExecuteRemoteQueryAsync();
        }
    }

    private void Recompute()
    {
        if (RemoteSource is not null)
        {
            _ = ExecuteRemoteQueryAsync();
            return;
        }
        _errorMessage = null;
        _isLoading = false;
        _result = PivotEngine.Compute(_rows, _fields, _topN, _collapsedRowPaths, _collapsedColPaths);
        _version.Value = _version.Peek() + 1;
    }

    private async Task ExecuteRemoteQueryAsync()
    {
        var src = RemoteSource;
        if (src is null) return;

        CancelPendingRemote();
        var cts = new CancellationTokenSource();
        _remoteCts = cts;
        int seq = ++_remoteRequestSeq;

        _isLoading = true;
        _errorMessage = null;
        _version.Value = _version.Peek() + 1;

        try
        {
            var req = new PivotRemoteRequest(
                _fields.ToArray(),
                _topN,
                new HashSet<string>(_collapsedRowPaths, StringComparer.Ordinal),
                new HashSet<string>(_collapsedColPaths, StringComparer.Ordinal));
            var res = await src.QueryAsync(req, cts.Token);
            if (seq != _remoteRequestSeq || cts.IsCancellationRequested) return;
            _result = res;
            _isLoading = false;
            _errorMessage = null;
            _announcement.Value = "Loaded remote pivot data.";
            _version.Value = _version.Peek() + 1;
        }
        catch (OperationCanceledException)
        {
            // Superseded by newer query or unmount
        }
        catch (Exception ex)
        {
            if (seq != _remoteRequestSeq) return;
            _isLoading = false;
            _errorMessage = string.IsNullOrWhiteSpace(ex.Message) ? "Failed to load remote pivot data." : ex.Message;
            _announcement.Value = "Pivot error: " + _errorMessage;
            _version.Value = _version.Peek() + 1;
        }
    }

    private void CancelPendingRemote()
    {
        var cts = _remoteCts;
        _remoteCts = null;
        if (cts is not null)
        {
            cts.Cancel();
            cts.Dispose();
        }
    }

    private int FindFieldIndex(string key)
    {
        for (int i = 0; i < _fields.Count; i++)
        {
            if (string.Equals(_fields[i].Key, key, StringComparison.Ordinal)) return i;
        }
        return -1;
    }
}
