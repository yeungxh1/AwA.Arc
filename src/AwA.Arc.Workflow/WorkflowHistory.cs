using System;
using System.Collections.Generic;

namespace AwA.Arc.Workflow;

/// <summary>
/// Undo/redo history stack for a <see cref="WorkflowGraph"/> supporting single edits and batched transactions
/// (node moves, add/remove nodes and edges, reconnections, paste/duplicate, and auto-layout).
/// </summary>
public sealed class WorkflowHistory
{
    private readonly WorkflowGraph _graph;
    private readonly LinkedList<HistoryEntry> _undo = new();
    private readonly Stack<HistoryEntry> _redo = new();

    private int _transactionDepth;
    private GraphStateSnapshot? _transactionStart;
    private string? _transactionLabel;

    internal WorkflowHistory(WorkflowGraph graph)
    {
        _graph = graph ?? throw new ArgumentNullException(nameof(graph));
    }

    /// <summary>Raised whenever the undo/redo stack changes.</summary>
    public event Action? Changed;

    /// <summary>Whether edits are recorded (default true).</summary>
    public bool IsEnabled { get; set; } = true;

    /// <summary>Maximum number of undo entries retained (default 100).</summary>
    public int MaxEntries { get; set; } = 100;

    /// <summary>Whether at least one edit can be undone.</summary>
    public bool CanUndo => _undo.Count > 0;

    /// <summary>Whether at least one undone edit can be redone.</summary>
    public bool CanRedo => _redo.Count > 0;

    /// <summary>Current depth of the undo stack.</summary>
    public int UndoCount => _undo.Count;

    /// <summary>Current depth of the redo stack.</summary>
    public int RedoCount => _redo.Count;

    /// <summary>True while a transaction opened by <see cref="BeginTransaction"/> is active.</summary>
    public bool IsInTransaction => _transactionDepth > 0;

    /// <summary>Label of the next edit that <see cref="Undo"/> will revert, if any.</summary>
    public string? NextUndoLabel => _undo.Last?.Value.Label;

    /// <summary>Label of the next edit that <see cref="Redo"/> will re-apply, if any.</summary>
    public string? NextRedoLabel => _redo.Count > 0 ? _redo.Peek().Label : null;

    /// <summary>True while applying an undo, redo, or rollback so mutations are not re-recorded.</summary>
    internal bool IsApplying { get; private set; }

    /// <summary>
    /// Opens a batched history transaction. Nested transactions collapse into the outermost transaction
    /// and record a single undoable entry when the outermost <see cref="Commit"/> completes.
    /// </summary>
    public void BeginTransaction(string? label = null)
    {
        if (_transactionDepth++ == 0)
        {
            _transactionStart = GraphStateSnapshot.Capture(_graph);
            _transactionLabel = label;
        }
        else if (string.IsNullOrEmpty(_transactionLabel) && !string.IsNullOrEmpty(label))
        {
            _transactionLabel = label;
        }
    }

    /// <summary>
    /// Commits the current transaction. Returns true when an outermost transaction actually changed graph state
    /// and pushed a new undo entry.
    /// </summary>
    public bool Commit()
    {
        if (_transactionDepth <= 0)
        {
            return false;
        }
        if (--_transactionDepth > 0)
        {
            return false;
        }

        var before = _transactionStart;
        var label = _transactionLabel;
        _transactionStart = null;
        _transactionLabel = null;

        if (!IsEnabled || IsApplying || before is null)
        {
            return false;
        }

        var after = GraphStateSnapshot.Capture(_graph);
        if (before.EqualsSnapshot(after))
        {
            return false;
        }

        PushEntry(new HistoryEntry(label, before, after));
        return true;
    }

    /// <summary>Aborts the active transaction and restores the graph to its pre-transaction state.</summary>
    public void Rollback()
    {
        if (_transactionDepth <= 0)
        {
            return;
        }
        var before = _transactionStart;
        _transactionDepth = 0;
        _transactionStart = null;
        _transactionLabel = null;

        if (before is not null)
        {
            ApplySnapshot(before);
        }
    }

    /// <summary>Convenience <see cref="IDisposable"/> wrapper around <see cref="BeginTransaction"/> and <see cref="Commit"/>.</summary>
    public IDisposable BeginGroup(string? label = null)
    {
        BeginTransaction(label);
        return new TransactionScope(this);
    }

    /// <summary>Undoes the most recent edit. Returns true if an entry was undone.</summary>
    public bool Undo()
    {
        if (_undo.Last?.Value is not { } entry)
        {
            return false;
        }
        _undo.RemoveLast();
        ApplySnapshot(entry.Before);
        _redo.Push(entry);
        Changed?.Invoke();
        return true;
    }

    /// <summary>Redoes the most recently undone edit. Returns true if an entry was redone.</summary>
    public bool Redo()
    {
        if (!_redo.TryPop(out var entry))
        {
            return false;
        }
        ApplySnapshot(entry.After);
        _undo.AddLast(entry);
        Changed?.Invoke();
        return true;
    }

    /// <summary>Clears both undo and redo stacks.</summary>
    public void Clear()
    {
        if (_undo.Count == 0 && _redo.Count == 0)
        {
            return;
        }
        _undo.Clear();
        _redo.Clear();
        Changed?.Invoke();
    }

    /// <summary>
    /// Runs an automatic single-mutation record when recording is enabled and no explicit transaction is open.
    /// </summary>
    internal T RecordMutation<T>(string label, Func<T> mutation)
    {
        if (!IsEnabled || IsApplying || _transactionDepth > 0)
        {
            return mutation();
        }
        var before = GraphStateSnapshot.Capture(_graph);
        T result = mutation();
        var after = GraphStateSnapshot.Capture(_graph);
        if (!before.EqualsSnapshot(after))
        {
            PushEntry(new HistoryEntry(label, before, after));
        }
        return result;
    }

    internal void RecordMutation(string label, Action mutation)
    {
        if (!IsEnabled || IsApplying || _transactionDepth > 0)
        {
            mutation();
            return;
        }
        var before = GraphStateSnapshot.Capture(_graph);
        mutation();
        var after = GraphStateSnapshot.Capture(_graph);
        if (!before.EqualsSnapshot(after))
        {
            PushEntry(new HistoryEntry(label, before, after));
        }
    }

    private void PushEntry(HistoryEntry entry)
    {
        _undo.AddLast(entry);
        int limit = Math.Max(1, MaxEntries);
        while (_undo.Count > limit)
        {
            _undo.RemoveFirst();
        }
        _redo.Clear();
        Changed?.Invoke();
    }

    private void ApplySnapshot(GraphStateSnapshot snapshot)
    {
        IsApplying = true;
        try
        {
            snapshot.Restore(_graph);
        }
        finally
        {
            IsApplying = false;
        }
    }

    private sealed class TransactionScope(WorkflowHistory owner) : IDisposable
    {
        private bool _disposed;

        public void Dispose()
        {
            if (!_disposed)
            {
                _disposed = true;
                owner.Commit();
            }
        }
    }

    private sealed record HistoryEntry(string? Label, GraphStateSnapshot Before, GraphStateSnapshot After);

    private readonly record struct NodeSnapshotState(
        WorkflowNode Node,
        string Title,
        string? Subtitle,
        string? Kind,
        string? Category,
        string? IconKey,
        AwAUI.Svg.SvgDocument? Icon,
        double X,
        double Y,
        double Width,
        double Height,
        bool IsLocked,
        KeyValuePair<string, string>[] Metadata,
        WorkflowPort[] Ports);

    private readonly record struct EdgeLinkState(
        WorkflowEdge Edge,
        string SourceNodeId,
        string? SourcePortId,
        string TargetNodeId,
        string? TargetPortId,
        string? Label,
        WorkflowEdgeStyle? Style,
        bool IsAnimated,
        WorkflowNodeState State);

    private sealed class GraphStateSnapshot
    {
        private readonly NodeSnapshotState[] _nodes;
        private readonly EdgeLinkState[] _edges;

        private GraphStateSnapshot(NodeSnapshotState[] nodes, EdgeLinkState[] edges)
        {
            _nodes = nodes;
            _edges = edges;
        }

        public static GraphStateSnapshot Capture(WorkflowGraph graph)
        {
            var nodes = new NodeSnapshotState[graph.Nodes.Count];
            for (int i = 0; i < graph.Nodes.Count; i++)
            {
                var n = graph.Nodes[i];
                var meta = n.Metadata.Count == 0
                    ? Array.Empty<KeyValuePair<string, string>>()
                    : CaptureMetadata(n.Metadata);
                var ports = n.Ports.Count == 0
                    ? Array.Empty<WorkflowPort>()
                    : CapturePorts(n.Ports);
                nodes[i] = new NodeSnapshotState(
                    n,
                    n.Title,
                    n.Subtitle,
                    n.Kind,
                    n.Category,
                    n.IconKey,
                    n.Icon,
                    n.X,
                    n.Y,
                    n.Width,
                    n.Height,
                    n.IsLocked,
                    meta,
                    ports);
            }

            var edges = new EdgeLinkState[graph.Edges.Count];
            for (int i = 0; i < graph.Edges.Count; i++)
            {
                var e = graph.Edges[i];
                edges[i] = new EdgeLinkState(
                    e,
                    e.SourceNodeId,
                    e.SourcePortId,
                    e.TargetNodeId,
                    e.TargetPortId,
                    e.Label,
                    e.Style,
                    e.IsAnimated,
                    e.State);
            }

            return new GraphStateSnapshot(nodes, edges);
        }

        public bool EqualsSnapshot(GraphStateSnapshot other)
        {
            if (_nodes.Length != other._nodes.Length || _edges.Length != other._edges.Length)
            {
                return false;
            }
            for (int i = 0; i < _nodes.Length; i++)
            {
                var a = _nodes[i];
                var b = other._nodes[i];
                if (!ReferenceEquals(a.Node, b.Node)
                    || !string.Equals(a.Title, b.Title, StringComparison.Ordinal)
                    || !string.Equals(a.Subtitle, b.Subtitle, StringComparison.Ordinal)
                    || a.Kind != b.Kind || a.Category != b.Category || a.IconKey != b.IconKey
                    || !ReferenceEquals(a.Icon, b.Icon)
                    || !SameDouble(a.X, b.X)
                    || !SameDouble(a.Y, b.Y)
                    || !SameDouble(a.Width, b.Width)
                    || !SameDouble(a.Height, b.Height)
                    || a.IsLocked != b.IsLocked
                    || !SameMetadata(a.Metadata, b.Metadata)
                    || !SamePorts(a.Ports, b.Ports))
                {
                    return false;
                }
            }
            for (int i = 0; i < _edges.Length; i++)
            {
                var a = _edges[i];
                var b = other._edges[i];
                if (!ReferenceEquals(a.Edge, b.Edge)
                    || !string.Equals(a.SourceNodeId, b.SourceNodeId, StringComparison.Ordinal)
                    || !string.Equals(a.SourcePortId, b.SourcePortId, StringComparison.Ordinal)
                    || !string.Equals(a.TargetNodeId, b.TargetNodeId, StringComparison.Ordinal)
                    || !string.Equals(a.TargetPortId, b.TargetPortId, StringComparison.Ordinal)
                    || !string.Equals(a.Label, b.Label, StringComparison.Ordinal)
                    || a.Style != b.Style
                    || a.IsAnimated != b.IsAnimated
                    || a.State != b.State)
                {
                    return false;
                }
            }
            return true;
        }

        public void Restore(WorkflowGraph graph)
        {
            var restoredNodes = new List<WorkflowNode>(_nodes.Length);
            for (int i = 0; i < _nodes.Length; i++)
            {
                var s = _nodes[i];
                s.Node.Title = s.Title;
                s.Node.Subtitle = s.Subtitle;
                s.Node.Kind = s.Kind;
                s.Node.Category = s.Category;
                s.Node.IconKey = s.IconKey;
                s.Node.Icon = s.Icon;
                s.Node.X = s.X;
                s.Node.Y = s.Y;
                s.Node.Width = s.Width;
                s.Node.Height = s.Height;
                s.Node.IsLocked = s.IsLocked;

                s.Node.Metadata.Clear();
                for (int m = 0; m < s.Metadata.Length; m++)
                {
                    s.Node.Metadata[s.Metadata[m].Key] = s.Metadata[m].Value;
                }

                s.Node.Ports.Clear();
                for (int p = 0; p < s.Ports.Length; p++)
                {
                    s.Node.Ports.Add(s.Ports[p].Clone());
                }

                restoredNodes.Add(s.Node);
            }

            var restoredEdges = new List<WorkflowEdge>(_edges.Length);
            for (int i = 0; i < _edges.Length; i++)
            {
                var s = _edges[i];
                s.Edge.SourceNodeId = s.SourceNodeId;
                s.Edge.SourcePortId = s.SourcePortId;
                s.Edge.TargetNodeId = s.TargetNodeId;
                s.Edge.TargetPortId = s.TargetPortId;
                s.Edge.Label = s.Label;
                s.Edge.Style = s.Style;
                s.Edge.IsAnimated = s.IsAnimated;
                s.Edge.State = s.State;
                restoredEdges.Add(s.Edge);
            }

            graph.RestoreInternalState(restoredNodes, restoredEdges);
        }

        private static KeyValuePair<string, string>[] CaptureMetadata(Dictionary<string, string> metadata)
        {
            var arr = new KeyValuePair<string, string>[metadata.Count];
            int idx = 0;
            foreach (var kv in metadata)
            {
                arr[idx++] = kv;
            }
            return arr;
        }

        private static WorkflowPort[] CapturePorts(List<WorkflowPort> ports)
        {
            var arr = new WorkflowPort[ports.Count];
            for (int i = 0; i < ports.Count; i++)
            {
                arr[i] = ports[i].Clone();
            }
            return arr;
        }

        private static bool SameMetadata(KeyValuePair<string, string>[] a, KeyValuePair<string, string>[] b)
        {
            if (a.Length != b.Length) return false;
            if (a.Length == 0) return true;
            var map = new Dictionary<string, string>(b.Length, StringComparer.Ordinal);
            for (int i = 0; i < b.Length; i++)
            {
                map[b[i].Key] = b[i].Value;
            }
            for (int i = 0; i < a.Length; i++)
            {
                if (!map.TryGetValue(a[i].Key, out var bVal) || !string.Equals(a[i].Value, bVal, StringComparison.Ordinal))
                {
                    return false;
                }
            }
            return true;
        }

        private static bool SamePorts(WorkflowPort[] a, WorkflowPort[] b)
        {
            if (a.Length != b.Length) return false;
            for (int i = 0; i < a.Length; i++)
            {
                var pa = a[i];
                var pb = b[i];
                if (!string.Equals(pa.Id, pb.Id, StringComparison.Ordinal)
                    || !string.Equals(pa.Label, pb.Label, StringComparison.Ordinal)
                    || pa.Direction != pb.Direction
                    || pa.Side != pb.Side
                    || !string.Equals(pa.DataType, pb.DataType, StringComparison.Ordinal)
                    || pa.MaxConnections != pb.MaxConnections
                    || !SameNullableDouble(pa.Offset, pb.Offset))
                {
                    return false;
                }
            }
            return true;
        }

        private static bool SameDouble(double a, double b)
            => a == b || (double.IsNaN(a) && double.IsNaN(b));

        private static bool SameNullableDouble(double? a, double? b)
            => a.HasValue == b.HasValue && (!a.HasValue || SameDouble(a.Value, b!.Value));
    }
}
