using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace AwA.Arc.DataGrid;

public sealed partial class DataGrid
{
    private long _remoteRequestSeq;
    private CancellationTokenSource? _remoteCts;
    private IDataGridRemoteSource? _lastRemoteSource;

    private void OnQueryStateChanged()
    {
        if (RemoteSource is not null)
        {
            _remotePageIndex.Value = 0;
            _ = LoadRemotePageAsync(0);
        }
    }

    public Task ReloadRemoteAsync() => LoadRemotePageAsync(_remotePageIndex.Peek());

    public Task GoToRemotePageAsync(int pageIndex)
    {
        int totalCount = _remoteTotalCount.Peek();
        int pageSize = Math.Max(1, PageSize);
        int maxPage = Math.Max(0, (int)Math.Ceiling(totalCount / (double)pageSize) - 1);
        int clamped = Math.Clamp(pageIndex, 0, maxPage);
        _remotePageIndex.Value = clamped;
        return LoadRemotePageAsync(clamped);
    }

    private async Task LoadRemotePageAsync(int pageIndex)
    {
        IDataGridRemoteSource? source = RemoteSource;
        if (source is null)
        {
            return;
        }

        _remoteCts?.Cancel();
        _remoteCts?.Dispose();
        var cts = new CancellationTokenSource();
        _remoteCts = cts;
        long seq = Interlocked.Increment(ref _remoteRequestSeq);

        _remoteLoadState.Value = DataGridLoadState.Loading;
        _remoteError.Value = null;

        var req = new DataGridRemoteRequest
        {
            PageIndex = Math.Max(0, pageIndex),
            PageSize = Math.Max(1, PageSize),
            Sorts = new List<DataGridSort>(_sorts.Peek()),
            Filters = new Dictionary<string, DataGridFilter>(_filters.Peek(), StringComparer.Ordinal),
            FilterGroup = _filterGroup.Peek().IsActive ? _filterGroup.Peek().Clone() : null,
            SearchQuery = _searchQuery.Peek(),
            SearchRegex = _searchRegex.Peek(),
            GroupBy = new List<string>(_groupBy.Peek()),
            Aggregates = _aggregateOverrides.Peek().Count > 0
                ? new Dictionary<string, IReadOnlyList<DataGridAggregateDefinition>>(_aggregateOverrides.Peek(), StringComparer.Ordinal)
                : null,
            Sequence = seq,
        };

        try
        {
            DataGridRemoteResult result = await source.LoadAsync(req, cts.Token).ConfigureAwait(false);
            // Stale-response guard: ignore superseded responses or cancelled requests
            if (cts.IsCancellationRequested || seq != Volatile.Read(ref _remoteRequestSeq))
            {
                return;
            }

            _remoteTotalCount.Value = Math.Max(0, result.TotalCount);
            _remoteTotals = result.Totals;
            _remoteAllTotals = result.AllTotals;
            // Remote page loads establish a fresh server baseline without creating false user modifications.
            ActiveStore.LoadRows(result.Rows ?? Array.Empty<DataGridRow>());
            _remoteLoadState.Value = result.Rows is { Count: > 0 } ? DataGridLoadState.Loaded : DataGridLoadState.Empty;
            _cachedViewKey = int.MinValue;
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
            if (cts.IsCancellationRequested || seq != Volatile.Read(ref _remoteRequestSeq))
            {
                return;
            }
            _remoteError.Value = ex.Message;
            _remoteLoadState.Value = DataGridLoadState.Error;
            if (IsMounted)
            {
                BumpRevision();
            }
        }
    }

    private void CancelRemoteLoad()
    {
        _remoteCts?.Cancel();
        _remoteCts?.Dispose();
        _remoteCts = null;
    }
}
