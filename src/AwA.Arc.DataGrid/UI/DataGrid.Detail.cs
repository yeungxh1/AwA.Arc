using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.DataGrid;

public sealed partial class DataGrid
{
    private sealed class DetailAsyncState
    {
        public DataGridLoadState Status { get; set; } = DataGridLoadState.Idle;
        public Node? Content { get; set; }
        public string? ErrorMessage { get; set; }
        public CancellationTokenSource? Cts { get; set; }
    }

    private bool HasMasterDetail =>
        DetailRowBuilder is not null ||
        DetailAsyncLoader is not null ||
        DetailTabs is { Count: > 0 };

    public void ExpandDetail(string rowId)
    {
        if (string.IsNullOrEmpty(rowId)) return;
        var next = new HashSet<string>(_expandedDetailIds.Peek(), StringComparer.Ordinal);
        if (next.Add(rowId))
        {
            _expandedDetailIds.Value = next;
            DataGridRow? row = ActiveStore.GetRow(rowId);
            if (row is not null)
            {
                EnsureDetailLoaded(row);
            }
        }
    }

    public void CollapseDetail(string rowId)
    {
        if (string.IsNullOrEmpty(rowId)) return;
        var next = new HashSet<string>(_expandedDetailIds.Peek(), StringComparer.Ordinal);
        if (next.Remove(rowId))
        {
            CancelDetailLoad(rowId);
            _expandedDetailIds.Value = next;
        }
    }

    public void ToggleDetail(string rowId)
    {
        if (_expandedDetailIds.Peek().Contains(rowId))
        {
            CollapseDetail(rowId);
        }
        else
        {
            ExpandDetail(rowId);
        }
    }

    private void CancelDetailLoad(string key)
    {
        if (_detailAsyncStates.TryGetValue(key, out DetailAsyncState? st))
        {
            st.Cts?.Cancel();
            st.Cts?.Dispose();
            st.Cts = null;
        }
    }

    private void CancelAllDetailLoads()
    {
        foreach (var kv in _detailAsyncStates)
        {
            kv.Value.Cts?.Cancel();
            kv.Value.Cts?.Dispose();
            kv.Value.Cts = null;
        }
        _detailAsyncStates.Clear();
    }

    private void EnsureDetailLoaded(DataGridRow row, string? tabId = null, bool forceRetry = false)
    {
        Func<DataGridRow, CancellationToken, Task<Node>>? loader = null;
        string stateKey = row.Id;

        if (DetailTabs is { Count: > 0 } tabs)
        {
            DataGridDetailTab? activeTab = FindActiveDetailTab(row.Id, tabs, tabId);
            if (activeTab?.AsyncLoader is { } tabLoader)
            {
                loader = tabLoader;
                stateKey = row.Id + "::" + activeTab.Id;
            }
        }
        else if (DetailAsyncLoader is { } rowLoader)
        {
            loader = rowLoader;
        }

        if (loader is null)
        {
            return;
        }

        if (_detailAsyncStates.TryGetValue(stateKey, out DetailAsyncState? existing))
        {
            if (!forceRetry && existing.Status is DataGridLoadState.Loading or DataGridLoadState.Loaded)
            {
                return;
            }
            existing.Cts?.Cancel();
            existing.Cts?.Dispose();
        }

        var cts = new CancellationTokenSource();
        var state = new DetailAsyncState
        {
            Status = DataGridLoadState.Loading,
            Cts = cts,
        };
        _detailAsyncStates[stateKey] = state;
        BumpRevision();

        _ = LoadDetailInternalAsync(stateKey, state, loader, row, cts);
    }

    private async Task LoadDetailInternalAsync(
        string stateKey,
        DetailAsyncState state,
        Func<DataGridRow, CancellationToken, Task<Node>> loader,
        DataGridRow row,
        CancellationTokenSource cts)
    {
        try
        {
            Node content = await loader(row, cts.Token).ConfigureAwait(false);
            if (cts.IsCancellationRequested || !_detailAsyncStates.TryGetValue(stateKey, out var cur) || !ReferenceEquals(cur, state))
            {
                return;
            }
            state.Content = content;
            state.Status = DataGridLoadState.Loaded;
            state.ErrorMessage = null;
            if (IsMounted)
            {
                BumpRevision();
            }
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception ex)
        {
            if (cts.IsCancellationRequested || !_detailAsyncStates.TryGetValue(stateKey, out var cur) || !ReferenceEquals(cur, state))
            {
                return;
            }
            state.Status = DataGridLoadState.Error;
            state.ErrorMessage = ex.Message;
            if (IsMounted)
            {
                BumpRevision();
            }
        }
    }

    private DataGridDetailTab? FindActiveDetailTab(string rowId, IReadOnlyList<DataGridDetailTab> tabs, string? overrideTabId = null)
    {
        if (tabs.Count == 0) return null;
        string? wanted = overrideTabId ?? (_activeDetailTabByRow.Peek().TryGetValue(rowId, out string? saved) ? saved : null);
        if (!string.IsNullOrEmpty(wanted))
        {
            for (int i = 0; i < tabs.Count; i++)
            {
                if (string.Equals(tabs[i].Id, wanted, StringComparison.Ordinal))
                {
                    return tabs[i];
                }
            }
        }
        return tabs[0];
    }

    private Node BuildDetailPanel(DataGridRow row, double totalW, double topPx, double panelHeight)
    {
        var kids = new NodeList();
        if (DetailTabs is { Count: > 0 } tabs)
        {
            DataGridDetailTab activeTab = FindActiveDetailTab(row.Id, tabs)!;
            var tabButtons = new NodeList(tabs.Count);
            for (int i = 0; i < tabs.Count; i++)
            {
                DataGridDetailTab tab = tabs[i];
                bool isActive = string.Equals(tab.Id, activeTab.Id, StringComparison.Ordinal);
                var btn = new UIButton(tab.Title)
                {
                    Key = "dtab-" + tab.Id,
                    Class = ArcDataGridParts.Cn(
                        "h-7 rounded-t-control border-b-2 bg-transparent px-3 text-xs font-medium cursor-pointer border-x-0 border-t-0",
                        isActive ? "border-accent text-accent" : "border-transparent text-muted hover:text-foreground"),
                    OnClick = _ =>
                    {
                        var next = new Dictionary<string, string>(_activeDetailTabByRow.Peek(), StringComparer.Ordinal)
                        {
                            [row.Id] = tab.Id,
                        };
                        _activeDetailTabByRow.Value = next;
                        EnsureDetailLoaded(row, tab.Id);
                    },
                };
                btn.Attributes["type"] = "button";
                btn.Attributes["role"] = "tab";
                btn.Attributes["aria-selected"] = isActive ? "true" : "false";
                tabButtons.Add(btn);
            }

            kids.Add(new Div
            {
                Class = "flex items-center gap-1 border-b border-border-subtle px-2",
                Children = tabButtons,
            });

            kids.Add(BuildDetailTabBody(row, activeTab));
        }
        else if (DetailAsyncLoader is not null)
        {
            kids.Add(BuildAsyncDetailBody(row.Id, row, DetailAsyncLoader));
        }
        else if (DetailRowBuilder is not null)
        {
            kids.Add(DetailRowBuilder(row));
        }

        var panel = new Div
        {
            Key = "detail-" + row.Id,
            Class = "absolute inset-x-0 top-0 flex flex-col gap-2 overflow-auto border-b border-border bg-surface-muted/30 px-10 py-2.5",
            Style = FormattableString.Invariant($"height: {panelHeight:0.##}px; min-width: {totalW:0}px; transform: translateY({topPx:0.##}px);"),
            Children = kids,
        };
        panel.Attributes["data-slot"] = "arc-datagrid-detail-panel";
        panel.Attributes["data-row-id"] = row.Id;
        return panel;
    }

    private Node BuildDetailTabBody(DataGridRow row, DataGridDetailTab tab)
    {
        if (tab.AsyncLoader is { } loader)
        {
            return BuildAsyncDetailBody(row.Id + "::" + tab.Id, row, loader);
        }
        if (tab.SubColumns is { Count: > 0 } subCols && tab.SubRowsSelector is { } subRowsFn)
        {
            IReadOnlyList<DataGridRow> subRows = subRowsFn(row) ?? Array.Empty<DataGridRow>();
            return BuildDetailSubTable(subCols, subRows);
        }
        if (tab.ContentBuilder is { } builder)
        {
            return builder(row);
        }
        return new UIText("No detail content") { Class = "text-xs text-muted" };
    }

    private Node BuildAsyncDetailBody(string stateKey, DataGridRow row, Func<DataGridRow, CancellationToken, Task<Node>> loader)
    {
        if (!_detailAsyncStates.TryGetValue(stateKey, out DetailAsyncState? state))
        {
            return new Div
            {
                Class = "flex items-center gap-2 py-4 text-xs text-muted",
                Children = [new ArcSpinner { Class = "size-4 text-accent" }, new UIText("Loading details...")],
            };
        }

        return state.Status switch
        {
            DataGridLoadState.Loading => new Div
            {
                Class = "flex items-center gap-2 py-4 text-xs text-muted",
                Children = [new ArcSpinner { Class = "size-4 text-accent" }, new UIText("Loading details...")],
            },
            DataGridLoadState.Error => new Div
            {
                Class = "flex items-center justify-between gap-2 rounded-control border border-danger/35 bg-danger-subtle px-3 py-2 text-xs text-danger",
                Children =
                [
                    new UIText(state.ErrorMessage ?? "Failed to load detail content."),
                    new UIButton("Retry")
                    {
                        Class = "h-6 rounded-control border border-danger/40 bg-surface px-2.5 text-[11px] font-medium text-danger hover:bg-danger-subtle cursor-pointer",
                        OnClick = _ => EnsureDetailLoaded(row, forceRetry: true),
                    },
                ],
            },
            DataGridLoadState.Loaded => state.Content ?? new UIText("Empty detail") { Class = "text-xs text-muted" },
            _ => new UIText("Preparing details...") { Class = "text-xs text-muted" },
        };
    }

    private Node BuildDetailSubTable(IReadOnlyList<DataGridColumn> subCols, IReadOnlyList<DataGridRow> subRows)
    {
        if (subRows.Count == 0)
        {
            return new UIText("No child records") { Class = "py-3 text-xs text-muted" };
        }

        var headerCells = new NodeList(subCols.Count);
        for (int c = 0; c < subCols.Count; c++)
        {
            headerCells.Add(new Div
            {
                Class = ArcDataGridParts.Cn("flex-1 min-w-[90px] px-2.5 py-1.5 text-[11px] font-semibold text-secondary", AlignClass(subCols[c].EffectiveAlign)),
                Children = [new UIText(subCols[c].Header) { Class = "truncate" }],
            });
        }

        var rows = new NodeList(subRows.Count + 1)
        {
            new Div
            {
                Class = "flex border-b border-border bg-surface-muted/70",
                Children = headerCells,
            },
        };

        for (int r = 0; r < subRows.Count; r++)
        {
            DataGridRow sr = subRows[r];
            var cells = new NodeList(subCols.Count);
            for (int c = 0; c < subCols.Count; c++)
            {
                DataGridColumn col = subCols[c];
                object? val = DataGridValueParser.Normalize(sr[col.Key], col.ColumnType);
                string formatted = DataGridValueFormat.Format(val, col, sr, EffectiveCulture);
                cells.Add(new Div
                {
                    Class = ArcDataGridParts.Cn("flex-1 min-w-[90px] px-2.5 py-1.5 text-xs text-foreground", AlignClass(col.EffectiveAlign)),
                    Children = [new UIText(formatted) { Class = col.IsNumeric ? "truncate tabular-nums" : "truncate" }],
                });
            }
            rows.Add(new Div
            {
                Key = "subr-" + sr.Id,
                Class = "flex border-b border-border-subtle/70 last:border-b-0 bg-surface",
                Children = cells,
            });
        }

        var subTable = new Div
        {
            Class = "w-full overflow-hidden rounded-control border border-border-subtle bg-surface",
            Children = rows,
        };
        subTable.Attributes["data-slot"] = "arc-datagrid-subtable";
        return subTable;
    }
}
