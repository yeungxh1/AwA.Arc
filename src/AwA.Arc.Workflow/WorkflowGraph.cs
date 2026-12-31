using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Text.Json;
using AwAUI;
using AwAUI.Svg;

namespace AwA.Arc.Workflow;

/// <summary>
/// Directed workflow graph holding nodes, edges, fast ID lookups, connection validation,
/// selection state, undo/redo history, clipboard copy/paste/duplicate, and AOT-safe JSON export/import.
/// </summary>
public sealed class WorkflowGraph
{
    private readonly List<WorkflowNode> _nodes = new();
    private readonly Dictionary<string, WorkflowNode> _nodeById = new(StringComparer.Ordinal);
    private readonly List<WorkflowEdge> _edges = new();
    private readonly Dictionary<string, WorkflowEdge> _edgeById = new(StringComparer.Ordinal);

    public WorkflowGraph()
    {
        History = new WorkflowHistory(this);
    }

    /// <summary>Ordered nodes in the graph.</summary>
    public IReadOnlyList<WorkflowNode> Nodes => _nodes;

    /// <summary>Ordered directed edges in the graph.</summary>
    public IReadOnlyList<WorkflowEdge> Edges => _edges;

    /// <summary>Undo/redo history bound to this graph.</summary>
    public WorkflowHistory History { get; }

    /// <summary>When false (default), <see cref="CanConnect"/> rejects edges that would introduce a cycle.</summary>
    public bool AllowCycles { get; set; }

    /// <summary>When true (default), <see cref="CanConnect"/> validates port <see cref="WorkflowPort.DataType"/> compatibility.</summary>
    public bool EnforcePortDataTypes { get; set; } = true;

    /// <summary>
    /// Optional lookup hook mapping serialized <see cref="WorkflowNode.IconKey"/> strings back to live
    /// <see cref="SvgDocument"/> instances during JSON import and paste.
    /// </summary>
    public Func<string, SvgDocument?>? IconRegistry { get; set; }

    /// <summary>Monotonically incremented on every structural, geometric, or selection change.</summary>
    public int Version { get; private set; }

    /// <summary>Raised whenever nodes, edges, positions, states, or selection change.</summary>
    public event Action? Changed;

    /// <summary>Raised whenever the selected node or edge set changes.</summary>
    public event Action? SelectionChanged;

    // ------------------------------------------------------------ Fast lookup

    /// <summary>Finds a node by ID in O(1), or returns null.</summary>
    public WorkflowNode? FindNode(string? id)
        => !string.IsNullOrEmpty(id) && _nodeById.TryGetValue(id, out var node) ? node : null;

    /// <summary>Attempts to find a node by ID in O(1).</summary>
    public bool TryGetNode(string? id, [NotNullWhen(true)] out WorkflowNode? node)
    {
        if (!string.IsNullOrEmpty(id) && _nodeById.TryGetValue(id, out var found))
        {
            node = found;
            return true;
        }
        node = null;
        return false;
    }

    /// <summary>Finds an edge by ID in O(1), or returns null.</summary>
    public WorkflowEdge? FindEdge(string? id)
        => !string.IsNullOrEmpty(id) && _edgeById.TryGetValue(id, out var edge) ? edge : null;

    /// <summary>Attempts to find an edge by ID in O(1).</summary>
    public bool TryGetEdge(string? id, [NotNullWhen(true)] out WorkflowEdge? edge)
    {
        if (!string.IsNullOrEmpty(id) && _edgeById.TryGetValue(id, out var found))
        {
            edge = found;
            return true;
        }
        edge = null;
        return false;
    }

    /// <summary>Returns all edges entering <paramref name="nodeId"/>.</summary>
    public IReadOnlyList<WorkflowEdge> GetIncomingEdges(string nodeId)
    {
        var result = new List<WorkflowEdge>();
        for (int i = 0; i < _edges.Count; i++)
        {
            if (string.Equals(_edges[i].TargetNodeId, nodeId, StringComparison.Ordinal))
            {
                result.Add(_edges[i]);
            }
        }
        return result;
    }

    /// <summary>Returns all edges leaving <paramref name="nodeId"/>.</summary>
    public IReadOnlyList<WorkflowEdge> GetOutgoingEdges(string nodeId)
    {
        var result = new List<WorkflowEdge>();
        for (int i = 0; i < _edges.Count; i++)
        {
            if (string.Equals(_edges[i].SourceNodeId, nodeId, StringComparison.Ordinal))
            {
                result.Add(_edges[i]);
            }
        }
        return result;
    }

    /// <summary>Returns all edges attached to a specific node port.</summary>
    public IReadOnlyList<WorkflowEdge> GetPortEdges(string nodeId, string portId)
    {
        var result = new List<WorkflowEdge>();
        for (int i = 0; i < _edges.Count; i++)
        {
            var e = _edges[i];
            if ((string.Equals(e.SourceNodeId, nodeId, StringComparison.Ordinal) && string.Equals(e.SourcePortId, portId, StringComparison.Ordinal))
                || (string.Equals(e.TargetNodeId, nodeId, StringComparison.Ordinal) && string.Equals(e.TargetPortId, portId, StringComparison.Ordinal)))
            {
                result.Add(e);
            }
        }
        return result;
    }

    /// <summary>Counts edges currently attached to a specific port.</summary>
    public int GetPortConnectionCount(string nodeId, string portId, string? ignoreEdgeId = null)
    {
        int count = 0;
        for (int i = 0; i < _edges.Count; i++)
        {
            var e = _edges[i];
            if (ignoreEdgeId is not null && string.Equals(e.Id, ignoreEdgeId, StringComparison.Ordinal))
            {
                continue;
            }
            if ((string.Equals(e.SourceNodeId, nodeId, StringComparison.Ordinal) && string.Equals(e.SourcePortId, portId, StringComparison.Ordinal))
                || (string.Equals(e.TargetNodeId, nodeId, StringComparison.Ordinal) && string.Equals(e.TargetPortId, portId, StringComparison.Ordinal)))
            {
                count++;
            }
        }
        return count;
    }

    // ------------------------------------------------------------ Mutations

    /// <summary>Adds a node to the graph and returns it.</summary>
    public WorkflowNode AddNode(WorkflowNode node)
    {
        ArgumentNullException.ThrowIfNull(node);
        if (string.IsNullOrWhiteSpace(node.Id))
        {
            node.Id = AllocateUniqueNodeId("node");
        }
        if (_nodeById.ContainsKey(node.Id))
        {
            throw new InvalidOperationException($"A workflow node with id '{node.Id}' already exists.");
        }

        History.RecordMutation("Add node", () =>
        {
            _nodes.Add(node);
            _nodeById[node.Id] = node;
            NotifyChanged();
        });
        return node;
    }

    /// <summary>Removes a node and all of its incident edges atomically.</summary>
    public bool RemoveNode(string nodeId)
    {
        if (!_nodeById.TryGetValue(nodeId, out var node))
        {
            return false;
        }

        return History.RecordMutation("Remove node", () =>
        {
            bool selectionAffected = node.IsSelected;
            for (int i = _edges.Count - 1; i >= 0; i--)
            {
                var e = _edges[i];
                if (string.Equals(e.SourceNodeId, nodeId, StringComparison.Ordinal)
                    || string.Equals(e.TargetNodeId, nodeId, StringComparison.Ordinal))
                {
                    if (e.IsSelected) selectionAffected = true;
                    _edgeById.Remove(e.Id);
                    _edges.RemoveAt(i);
                }
            }

            _nodeById.Remove(nodeId);
            _nodes.Remove(node);
            NotifyChanged();
            if (selectionAffected)
            {
                SelectionChanged?.Invoke();
            }
            return true;
        });
    }

    /// <summary>
    /// Validates whether a directed edge from <paramref name="sourceNodeId"/>:<paramref name="sourcePortId"/>
    /// to <paramref name="targetNodeId"/>:<paramref name="targetPortId"/> is legal.
    /// </summary>
    public bool CanConnect(
        string sourceNodeId,
        string? sourcePortId,
        string targetNodeId,
        string? targetPortId,
        out string? reason,
        string? ignoreEdgeId = null)
    {
        if (!TryGetNode(sourceNodeId, out var sourceNode))
        {
            reason = $"Source node '{sourceNodeId}' does not exist.";
            return false;
        }
        if (!TryGetNode(targetNodeId, out var targetNode))
        {
            reason = $"Target node '{targetNodeId}' does not exist.";
            return false;
        }
        if (string.Equals(sourceNodeId, targetNodeId, StringComparison.Ordinal))
        {
            reason = "Cannot connect a node to itself.";
            return false;
        }

        WorkflowPort? sourcePort = null;
        if (!string.IsNullOrEmpty(sourcePortId))
        {
            sourcePort = sourceNode.FindPort(sourcePortId);
            if (sourcePort is null)
            {
                reason = $"Source port '{sourcePortId}' was not found on node '{sourceNodeId}'.";
                return false;
            }
            if (sourcePort.Direction != WorkflowPortDirection.Output)
            {
                reason = $"Source port '{sourcePortId}' must be an Output port.";
                return false;
            }
        }

        WorkflowPort? targetPort = null;
        if (!string.IsNullOrEmpty(targetPortId))
        {
            targetPort = targetNode.FindPort(targetPortId);
            if (targetPort is null)
            {
                reason = $"Target port '{targetPortId}' was not found on node '{targetNodeId}'.";
                return false;
            }
            if (targetPort.Direction != WorkflowPortDirection.Input)
            {
                reason = $"Target port '{targetPortId}' must be an Input port.";
                return false;
            }
        }

        if (EnforcePortDataTypes && sourcePort is not null && targetPort is not null
            && !WorkflowPort.AreDataTypesCompatible(sourcePort.DataType, targetPort.DataType))
        {
            reason = $"Incompatible port types: '{sourcePort.DataType}' cannot connect to '{targetPort.DataType}'.";
            return false;
        }

        // Duplicate edge check
        for (int i = 0; i < _edges.Count; i++)
        {
            var e = _edges[i];
            if (ignoreEdgeId is not null && string.Equals(e.Id, ignoreEdgeId, StringComparison.Ordinal))
            {
                continue;
            }
            if (string.Equals(e.SourceNodeId, sourceNodeId, StringComparison.Ordinal)
                && string.Equals(e.SourcePortId, sourcePortId, StringComparison.Ordinal)
                && string.Equals(e.TargetNodeId, targetNodeId, StringComparison.Ordinal)
                && string.Equals(e.TargetPortId, targetPortId, StringComparison.Ordinal))
            {
                reason = "An identical connection already exists.";
                return false;
            }
        }

        // MaxConnections check
        if (sourcePort is not null && sourcePort.MaxConnections > 0 && sourcePort.MaxConnections < int.MaxValue)
        {
            int count = GetPortConnectionCount(sourceNodeId, sourcePort.Id, ignoreEdgeId);
            if (count >= sourcePort.MaxConnections)
            {
                reason = $"Source port '{sourcePort.Id}' has reached its maximum of {sourcePort.MaxConnections} connection(s).";
                return false;
            }
        }
        if (targetPort is not null && targetPort.MaxConnections > 0 && targetPort.MaxConnections < int.MaxValue)
        {
            int count = GetPortConnectionCount(targetNodeId, targetPort.Id, ignoreEdgeId);
            if (count >= targetPort.MaxConnections)
            {
                reason = $"Target port '{targetPort.Id}' has reached its maximum of {targetPort.MaxConnections} connection(s).";
                return false;
            }
        }

        // Cycle check
        if (!AllowCycles && WouldCreateCycle(sourceNodeId, targetNodeId, ignoreEdgeId))
        {
            reason = "Connection would create a cycle in the workflow graph.";
            return false;
        }

        reason = null;
        return true;
    }

    /// <summary>Validates and adds an existing <see cref="WorkflowEdge"/> instance.</summary>
    public WorkflowEdge AddEdge(WorkflowEdge edge)
    {
        ArgumentNullException.ThrowIfNull(edge);
        if (string.IsNullOrWhiteSpace(edge.Id))
        {
            edge.Id = AllocateUniqueEdgeId("edge");
        }
        if (_edgeById.ContainsKey(edge.Id))
        {
            throw new InvalidOperationException($"A workflow edge with id '{edge.Id}' already exists.");
        }
        if (!CanConnect(edge.SourceNodeId, edge.SourcePortId, edge.TargetNodeId, edge.TargetPortId, out var reason))
        {
            throw new InvalidOperationException(reason ?? "Invalid workflow connection.");
        }

        History.RecordMutation("Connect", () =>
        {
            _edges.Add(edge);
            _edgeById[edge.Id] = edge;
            NotifyChanged();
        });
        return edge;
    }

    /// <summary>Attempts to connect two nodes/ports, returning the new edge or null with a failure reason.</summary>
    public WorkflowEdge? TryConnect(
        string sourceNodeId,
        string? sourcePortId,
        string targetNodeId,
        string? targetPortId,
        out string? reason,
        string? label = null)
    {
        if (!CanConnect(sourceNodeId, sourcePortId, targetNodeId, targetPortId, out reason))
        {
            return null;
        }
        var edge = new WorkflowEdge(sourceNodeId, targetNodeId, sourcePortId, targetPortId, AllocateUniqueEdgeId("edge"), label);
        AddEdge(edge);
        return edge;
    }

    /// <summary>Creates and adds a validated edge between two nodes/ports.</summary>
    public WorkflowEdge Connect(
        string sourceNodeId,
        string targetNodeId,
        string? sourcePortId = null,
        string? targetPortId = null,
        string? label = null)
    {
        var edge = TryConnect(sourceNodeId, sourcePortId, targetNodeId, targetPortId, out var reason, label);
        return edge ?? throw new InvalidOperationException(reason ?? "Invalid workflow connection.");
    }

    /// <summary>Removes an edge by ID.</summary>
    public bool RemoveEdge(string edgeId)
    {
        if (!_edgeById.TryGetValue(edgeId, out var edge))
        {
            return false;
        }

        return History.RecordMutation("Remove edge", () =>
        {
            bool wasSelected = edge.IsSelected;
            _edgeById.Remove(edgeId);
            _edges.Remove(edge);
            NotifyChanged();
            if (wasSelected)
            {
                SelectionChanged?.Invoke();
            }
            return true;
        });
    }

    /// <summary>Rewires an existing edge to new source/target endpoints atomically with full validation.</summary>
    public bool ReconnectEdge(
        string edgeId,
        string newSourceNodeId,
        string? newSourcePortId,
        string newTargetNodeId,
        string? newTargetPortId,
        out string? reason)
    {
        if (!_edgeById.TryGetValue(edgeId, out var edge))
        {
            reason = $"Edge '{edgeId}' was not found.";
            return false;
        }
        if (!CanConnect(newSourceNodeId, newSourcePortId, newTargetNodeId, newTargetPortId, out reason, ignoreEdgeId: edgeId))
        {
            return false;
        }

        History.RecordMutation("Reconnect edge", () =>
        {
            edge.SourceNodeId = newSourceNodeId;
            edge.SourcePortId = newSourcePortId;
            edge.TargetNodeId = newTargetNodeId;
            edge.TargetPortId = newTargetPortId;
            NotifyChanged();
        });
        return true;
    }

    /// <summary>
    /// Applies an undoable mutation to an existing node (e.g. editing <see cref="WorkflowNode.Title"/>,
    /// <see cref="WorkflowNode.Subtitle"/>, <see cref="WorkflowNode.Metadata"/>, or <see cref="WorkflowNode.Ports"/>).
    /// </summary>
    public bool UpdateNode(string nodeId, Action<WorkflowNode> update, string label = "Edit node", bool recordHistory = true)
    {
        ArgumentNullException.ThrowIfNull(update);
        if (!_nodeById.TryGetValue(nodeId, out var node))
        {
            return false;
        }

        void Apply()
        {
            update(node);
            NotifyChanged();
        }

        if (recordHistory)
        {
            History.RecordMutation(label, Apply);
        }
        else
        {
            Apply();
        }
        return true;
    }

    /// <summary>Moves a node to <paramref name="x"/>, <paramref name="y"/>.</summary>
    public bool MoveNode(string nodeId, double x, double y, bool recordHistory = true)
    {
        if (!_nodeById.TryGetValue(nodeId, out var node))
        {
            return false;
        }
        if (node.X == x && node.Y == y)
        {
            return true;
        }

        void Apply()
        {
            node.X = x;
            node.Y = y;
            NotifyChanged();
        }

        if (recordHistory)
        {
            History.RecordMutation("Move node", Apply);
        }
        else
        {
            Apply();
        }
        return true;
    }

    /// <summary>Moves multiple nodes in one batched operation.</summary>
    public void MoveNodes(IReadOnlyDictionary<string, (double X, double Y)> positions, bool recordHistory = true)
    {
        ArgumentNullException.ThrowIfNull(positions);
        if (positions.Count == 0) return;

        void Apply()
        {
            bool changed = false;
            foreach (var kv in positions)
            {
                if (_nodeById.TryGetValue(kv.Key, out var node))
                {
                    if (node.X != kv.Value.X || node.Y != kv.Value.Y)
                    {
                        node.X = kv.Value.X;
                        node.Y = kv.Value.Y;
                        changed = true;
                    }
                }
            }
            if (changed)
            {
                NotifyChanged();
            }
        }

        if (recordHistory)
        {
            History.RecordMutation("Move nodes", Apply);
        }
        else
        {
            Apply();
        }
    }

    /// <summary>Removes all nodes and edges from the graph.</summary>
    public void Clear()
    {
        if (_nodes.Count == 0 && _edges.Count == 0) return;
        History.RecordMutation("Clear graph", () =>
        {
            _nodes.Clear();
            _nodeById.Clear();
            _edges.Clear();
            _edgeById.Clear();
            NotifyChanged();
            SelectionChanged?.Invoke();
        });
    }

    /// <summary>Increments <see cref="Version"/> and raises <see cref="Changed"/>.</summary>
    public void NotifyChanged()
    {
        Version++;
        Changed?.Invoke();
    }

    // ------------------------------------------------------------ Geometry & port positions

    /// <summary>Calculates the world-space position of a node port (or implicit side center when <paramref name="portId"/> is null).</summary>
    public Point GetPortWorldPosition(
        string nodeId,
        string? portId,
        WorkflowPortDirection fallbackDirection = WorkflowPortDirection.Output,
        WorkflowLayoutDirection layoutDirection = WorkflowLayoutDirection.LeftToRight)
    {
        if (!_nodeById.TryGetValue(nodeId, out var node))
        {
            return default;
        }
        return node.GetPortWorldPosition(portId, fallbackDirection, layoutDirection);
    }

    /// <summary>Returns the side of a node port (or implicit side when <paramref name="portId"/> is null).</summary>
    public WorkflowPortSide GetPortSide(
        string nodeId,
        string? portId,
        WorkflowPortDirection fallbackDirection = WorkflowPortDirection.Output,
        WorkflowLayoutDirection layoutDirection = WorkflowLayoutDirection.LeftToRight)
    {
        if (!_nodeById.TryGetValue(nodeId, out var node))
        {
            return WorkflowNode.DefaultSideFor(fallbackDirection, layoutDirection);
        }
        return node.GetPortSide(portId, fallbackDirection, layoutDirection);
    }

    /// <summary>Computes the world-space bounding box covering all nodes, optionally inflated by <paramref name="padding"/>.</summary>
    public Rect GetBoundingBox(double padding = 0)
    {
        if (_nodes.Count == 0) return Rect.Empty;
        double minX = double.PositiveInfinity;
        double minY = double.PositiveInfinity;
        double maxX = double.NegativeInfinity;
        double maxY = double.NegativeInfinity;
        for (int i = 0; i < _nodes.Count; i++)
        {
            var n = _nodes[i];
            minX = Math.Min(minX, n.X);
            minY = Math.Min(minY, n.Y);
            maxX = Math.Max(maxX, n.X + Math.Max(1.0, n.Width));
            maxY = Math.Max(maxY, n.Y + Math.Max(1.0, n.Height));
        }
        if (!double.IsFinite(minX)) return Rect.Empty;
        return new Rect(
            (float)(minX - padding),
            (float)(minY - padding),
            (float)(maxX - minX + padding * 2.0),
            (float)(maxY - minY + padding * 2.0));
    }

    /// <summary>Computes the world-space bounding box of currently selected nodes.</summary>
    public Rect GetSelectionBoundingBox(double padding = 0)
    {
        double minX = double.PositiveInfinity;
        double minY = double.PositiveInfinity;
        double maxX = double.NegativeInfinity;
        double maxY = double.NegativeInfinity;
        int count = 0;
        for (int i = 0; i < _nodes.Count; i++)
        {
            var n = _nodes[i];
            if (!n.IsSelected) continue;
            count++;
            minX = Math.Min(minX, n.X);
            minY = Math.Min(minY, n.Y);
            maxX = Math.Max(maxX, n.X + Math.Max(1.0, n.Width));
            maxY = Math.Max(maxY, n.Y + Math.Max(1.0, n.Height));
        }
        if (count == 0) return Rect.Empty;
        return new Rect(
            (float)(minX - padding),
            (float)(minY - padding),
            (float)(maxX - minX + padding * 2.0),
            (float)(maxY - minY + padding * 2.0));
    }

    // ------------------------------------------------------------ Selection management

    /// <summary>Returns all currently selected nodes.</summary>
    public IReadOnlyList<WorkflowNode> SelectedNodes
    {
        get
        {
            var list = new List<WorkflowNode>();
            for (int i = 0; i < _nodes.Count; i++)
            {
                if (_nodes[i].IsSelected) list.Add(_nodes[i]);
            }
            return list;
        }
    }

    /// <summary>Returns all currently selected edges.</summary>
    public IReadOnlyList<WorkflowEdge> SelectedEdges
    {
        get
        {
            var list = new List<WorkflowEdge>();
            for (int i = 0; i < _edges.Count; i++)
            {
                if (_edges[i].IsSelected) list.Add(_edges[i]);
            }
            return list;
        }
    }

    /// <summary>Selects a node, optionally preserving existing selection when <paramref name="additive"/> is true.</summary>
    public void SelectNode(string nodeId, bool additive = false)
    {
        if (!_nodeById.TryGetValue(nodeId, out var target)) return;
        bool changed = false;
        if (!additive)
        {
            changed |= ClearSelectionCore(exceptNode: target, exceptEdge: null);
        }
        if (!target.IsSelected)
        {
            target.IsSelected = true;
            changed = true;
        }
        if (changed)
        {
            NotifyChanged();
            SelectionChanged?.Invoke();
        }
    }

    /// <summary>Deselects a single node.</summary>
    public void DeselectNode(string nodeId)
    {
        if (_nodeById.TryGetValue(nodeId, out var node) && node.IsSelected)
        {
            node.IsSelected = false;
            NotifyChanged();
            SelectionChanged?.Invoke();
        }
    }

    /// <summary>Toggles selection on a single node while keeping other selections intact.</summary>
    public void ToggleNodeSelection(string nodeId)
    {
        if (!_nodeById.TryGetValue(nodeId, out var node)) return;
        node.IsSelected = !node.IsSelected;
        NotifyChanged();
        SelectionChanged?.Invoke();
    }

    /// <summary>Selects an edge, optionally preserving existing selection when <paramref name="additive"/> is true.</summary>
    public void SelectEdge(string edgeId, bool additive = false)
    {
        if (!_edgeById.TryGetValue(edgeId, out var target)) return;
        bool changed = false;
        if (!additive)
        {
            changed |= ClearSelectionCore(exceptNode: null, exceptEdge: target);
        }
        if (!target.IsSelected)
        {
            target.IsSelected = true;
            changed = true;
        }
        if (changed)
        {
            NotifyChanged();
            SelectionChanged?.Invoke();
        }
    }

    /// <summary>Toggles selection on an edge.</summary>
    public void ToggleEdgeSelection(string edgeId)
    {
        if (!_edgeById.TryGetValue(edgeId, out var edge)) return;
        edge.IsSelected = !edge.IsSelected;
        NotifyChanged();
        SelectionChanged?.Invoke();
    }

    /// <summary>Selects every node and edge in the graph.</summary>
    public void SelectAll()
    {
        bool changed = false;
        for (int i = 0; i < _nodes.Count; i++)
        {
            if (!_nodes[i].IsSelected)
            {
                _nodes[i].IsSelected = true;
                changed = true;
            }
        }
        for (int i = 0; i < _edges.Count; i++)
        {
            if (!_edges[i].IsSelected)
            {
                _edges[i].IsSelected = true;
                changed = true;
            }
        }
        if (changed)
        {
            NotifyChanged();
            SelectionChanged?.Invoke();
        }
    }

    /// <summary>Clears all selected nodes and edges.</summary>
    public void ClearSelection()
    {
        if (ClearSelectionCore(null, null))
        {
            NotifyChanged();
            SelectionChanged?.Invoke();
        }
    }

    /// <summary>Selects all nodes intersecting <paramref name="worldRect"/>.</summary>
    public void SelectInRect(Rect worldRect, bool additive = false)
    {
        bool changed = false;
        if (!additive)
        {
            changed |= ClearSelectionCore(null, null);
        }
        for (int i = 0; i < _nodes.Count; i++)
        {
            var n = _nodes[i];
            if (n.Bounds.Intersects(worldRect) && !n.IsSelected)
            {
                n.IsSelected = true;
                changed = true;
            }
        }
        if (changed)
        {
            NotifyChanged();
            SelectionChanged?.Invoke();
        }
    }

    /// <summary>Deletes all selected unlocked nodes (with incident edges) and all selected edges as one undoable operation.</summary>
    public int DeleteSelection()
    {
        var nodesToRemove = new HashSet<string>(StringComparer.Ordinal);
        for (int i = 0; i < _nodes.Count; i++)
        {
            var n = _nodes[i];
            if (n.IsSelected && !n.IsLocked)
            {
                nodesToRemove.Add(n.Id);
            }
        }

        var edgesToRemove = new HashSet<string>(StringComparer.Ordinal);
        for (int i = 0; i < _edges.Count; i++)
        {
            var e = _edges[i];
            if (e.IsSelected || nodesToRemove.Contains(e.SourceNodeId) || nodesToRemove.Contains(e.TargetNodeId))
            {
                edgesToRemove.Add(e.Id);
            }
        }

        if (nodesToRemove.Count == 0 && edgesToRemove.Count == 0)
        {
            return 0;
        }

        return History.RecordMutation("Delete selection", () =>
        {
            int removed = 0;
            for (int i = _edges.Count - 1; i >= 0; i--)
            {
                var e = _edges[i];
                if (edgesToRemove.Contains(e.Id))
                {
                    _edgeById.Remove(e.Id);
                    _edges.RemoveAt(i);
                    removed++;
                }
            }
            for (int i = _nodes.Count - 1; i >= 0; i--)
            {
                var n = _nodes[i];
                if (nodesToRemove.Contains(n.Id))
                {
                    _nodeById.Remove(n.Id);
                    _nodes.RemoveAt(i);
                    removed++;
                }
            }
            NotifyChanged();
            SelectionChanged?.Invoke();
            return removed;
        });
    }

    // ------------------------------------------------------------ Copy / Paste / Duplicate

    /// <summary>Creates a clipboard payload containing all currently selected nodes and internal edges between them.</summary>
    public WorkflowClipboardData CopySelection()
    {
        var ids = new List<string>();
        for (int i = 0; i < _nodes.Count; i++)
        {
            if (_nodes[i].IsSelected) ids.Add(_nodes[i].Id);
        }
        return CopyNodes(ids);
    }

    /// <summary>Creates a clipboard payload containing the specified nodes and edges whose endpoints are both included.</summary>
    public WorkflowClipboardData CopyNodes(IEnumerable<string> nodeIds)
    {
        ArgumentNullException.ThrowIfNull(nodeIds);
        var data = new WorkflowClipboardData();
        var included = new HashSet<string>(StringComparer.Ordinal);

        foreach (var id in nodeIds)
        {
            if (_nodeById.TryGetValue(id, out var node) && included.Add(node.Id))
            {
                data.Nodes.Add(WorkflowClipboard.ToDto(node, preserveState: false));
            }
        }

        if (included.Count == 0)
        {
            return data;
        }

        for (int i = 0; i < _edges.Count; i++)
        {
            var e = _edges[i];
            if (included.Contains(e.SourceNodeId) && included.Contains(e.TargetNodeId))
            {
                data.Edges.Add(WorkflowClipboard.ToDto(e, preserveState: false));
            }
        }
        return data;
    }

    /// <summary>
    /// Instantiates nodes and edges from <paramref name="data"/> with fresh non-colliding IDs,
    /// shifts them by <paramref name="offsetX"/>, <paramref name="offsetY"/>, and selects the pasted nodes.
    /// </summary>
    public IReadOnlyList<WorkflowNode> Paste(WorkflowClipboardData data, double offsetX = 32, double offsetY = 32)
    {
        ArgumentNullException.ThrowIfNull(data);
        if (data.Nodes.Count == 0) return Array.Empty<WorkflowNode>();

        return History.RecordMutation("Paste", () =>
        {
            ClearSelectionCore(null, null);
            var idMap = new Dictionary<string, string>(StringComparer.Ordinal);
            var pastedNodes = new List<WorkflowNode>(data.Nodes.Count);

            for (int i = 0; i < data.Nodes.Count; i++)
            {
                var dto = data.Nodes[i];
                string baseId = string.IsNullOrWhiteSpace(dto.Id) ? "node" : dto.Id;
                string newId = AllocateUniqueNodeId(baseId);
                idMap[dto.Id] = newId;

                var node = WorkflowClipboard.FromDto(dto, overrideId: newId);
                node.X += offsetX;
                node.Y += offsetY;
                node.IsSelected = true;

                // Preserve Icon from original node if still present in this graph, otherwise consult IconRegistry
                if (_nodeById.TryGetValue(dto.Id, out var original) && original.Icon is not null)
                {
                    node.Icon = original.Icon;
                }
                else if (node.Icon is null && !string.IsNullOrEmpty(node.IconKey) && IconRegistry?.Invoke(node.IconKey) is { } iconDoc)
                {
                    node.Icon = iconDoc;
                }

                _nodes.Add(node);
                _nodeById[node.Id] = node;
                pastedNodes.Add(node);
            }

            for (int i = 0; i < data.Edges.Count; i++)
            {
                var dto = data.Edges[i];
                if (!idMap.TryGetValue(dto.SourceNodeId, out var newSrc)
                    || !idMap.TryGetValue(dto.TargetNodeId, out var newTgt))
                {
                    continue;
                }
                if (!CanConnect(newSrc, dto.SourcePortId, newTgt, dto.TargetPortId, out _))
                {
                    continue;
                }
                var edge = WorkflowClipboard.FromDto(
                    dto,
                    overrideId: AllocateUniqueEdgeId(string.IsNullOrWhiteSpace(dto.Id) ? "edge" : dto.Id),
                    sourceNodeId: newSrc,
                    targetNodeId: newTgt);
                _edges.Add(edge);
                _edgeById[edge.Id] = edge;
            }

            NotifyChanged();
            SelectionChanged?.Invoke();
            return (IReadOnlyList<WorkflowNode>)pastedNodes;
        });
    }

    /// <summary>Duplicates currently selected nodes and their internal edges in place with an offset.</summary>
    public IReadOnlyList<WorkflowNode> DuplicateSelection(double offsetX = 32, double offsetY = 32)
    {
        var data = CopySelection();
        return data.IsEmpty ? Array.Empty<WorkflowNode>() : Paste(data, offsetX, offsetY);
    }

    // ------------------------------------------------------------ AOT-safe JSON Export / Import

    /// <summary>Exports the full graph as AOT-safe JSON via <see cref="WorkflowJsonContext"/>.</summary>
    public string ExportJson(bool indented = false)
    {
        var snapshot = new WorkflowGraphSnapshot
        {
            AllowCycles = AllowCycles,
        };
        for (int i = 0; i < _nodes.Count; i++)
        {
            snapshot.Nodes.Add(WorkflowClipboard.ToDto(_nodes[i], preserveState: true));
        }
        for (int i = 0; i < _edges.Count; i++)
        {
            snapshot.Edges.Add(WorkflowClipboard.ToDto(_edges[i], preserveState: true));
        }
        return indented
            ? JsonSerializer.Serialize(snapshot, WorkflowIndentedJsonContext.Default.WorkflowGraphSnapshot)
            : JsonSerializer.Serialize(snapshot, WorkflowJsonContext.Default.WorkflowGraphSnapshot);
    }

    /// <summary>Imports a <see cref="WorkflowGraph"/> from JSON via <see cref="WorkflowJsonContext"/>.</summary>
    public static WorkflowGraph ImportJson(string json)
        => ImportJson(json, iconRegistry: null);

    /// <summary>
    /// Imports a <see cref="WorkflowGraph"/> from JSON via <see cref="WorkflowJsonContext"/>,
    /// optionally restoring live <see cref="WorkflowNode.Icon"/> documents from <see cref="WorkflowNode.IconKey"/>
    /// via <paramref name="iconRegistry"/>.
    /// </summary>
    public static WorkflowGraph ImportJson(string json, Func<string, SvgDocument?>? iconRegistry)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(json);
        var snapshot = JsonSerializer.Deserialize(json, WorkflowJsonContext.Default.WorkflowGraphSnapshot)
            ?? throw new JsonException("Failed to deserialize workflow graph snapshot.");
        return FromSnapshot(snapshot, iconRegistry);
    }

    /// <summary>Attempts to import a <see cref="WorkflowGraph"/> from JSON without throwing on malformed input.</summary>
    public static bool TryImportJson(string? json, [NotNullWhen(true)] out WorkflowGraph? graph)
        => TryImportJson(json, iconRegistry: null, out graph);

    /// <summary>
    /// Attempts to import a <see cref="WorkflowGraph"/> from JSON without throwing on malformed input,
    /// optionally restoring live <see cref="WorkflowNode.Icon"/> documents via <paramref name="iconRegistry"/>.
    /// </summary>
    public static bool TryImportJson(string? json, Func<string, SvgDocument?>? iconRegistry, [NotNullWhen(true)] out WorkflowGraph? graph)
    {
        graph = null;
        if (string.IsNullOrWhiteSpace(json)) return false;
        try
        {
            var snapshot = JsonSerializer.Deserialize(json, WorkflowJsonContext.Default.WorkflowGraphSnapshot);
            if (snapshot is null) return false;
            graph = FromSnapshot(snapshot, iconRegistry);
            return true;
        }
        catch (JsonException)
        {
            return false;
        }
    }

    /// <summary>
    /// Restores missing or updated <see cref="WorkflowNode.Icon"/> documents from <see cref="WorkflowNode.IconKey"/>
    /// using <paramref name="iconRegistry"/> (or <see cref="IconRegistry"/> when omitted).
    /// </summary>
    public int ResolveIcons(Func<string, SvgDocument?>? iconRegistry = null)
    {
        var registry = iconRegistry ?? IconRegistry;
        if (registry is null)
        {
            return 0;
        }
        int resolved = 0;
        for (int i = 0; i < _nodes.Count; i++)
        {
            var node = _nodes[i];
            if (string.IsNullOrEmpty(node.IconKey))
            {
                continue;
            }
            if (registry(node.IconKey) is { } icon)
            {
                node.Icon = icon;
                resolved++;
            }
        }
        if (resolved > 0)
        {
            NotifyChanged();
        }
        return resolved;
    }

    private static WorkflowGraph FromSnapshot(WorkflowGraphSnapshot snapshot, Func<string, SvgDocument?>? iconRegistry)
    {
        if (snapshot.Nodes is null || snapshot.Edges is null ||
            snapshot.Nodes.Exists(static n => n is null || n.Ports?.Exists(static p => p is null) == true) ||
            snapshot.Edges.Exists(static e => e is null))
        {
            throw new JsonException("Workflow node and edge lists and their elements must not be null.");
        }

        var graph = new WorkflowGraph
        {
            AllowCycles = snapshot.AllowCycles,
            IconRegistry = iconRegistry,
        };
        graph.History.IsEnabled = false;
        try
        {
            for (int i = 0; i < snapshot.Nodes.Count; i++)
            {
                var node = WorkflowClipboard.FromDto(snapshot.Nodes[i]);
                if (string.IsNullOrWhiteSpace(node.Id) || graph._nodeById.ContainsKey(node.Id))
                {
                    node.Id = graph.AllocateUniqueNodeId(string.IsNullOrWhiteSpace(node.Id) ? "node" : node.Id);
                }
                if (node.Icon is null && !string.IsNullOrEmpty(node.IconKey) && iconRegistry?.Invoke(node.IconKey) is { } iconDoc)
                {
                    node.Icon = iconDoc;
                }
                graph._nodes.Add(node);
                graph._nodeById[node.Id] = node;
            }
            for (int i = 0; i < snapshot.Edges.Count; i++)
            {
                var edge = WorkflowClipboard.FromDto(snapshot.Edges[i]);
                if (string.IsNullOrWhiteSpace(edge.Id) || graph._edgeById.ContainsKey(edge.Id))
                {
                    edge.Id = graph.AllocateUniqueEdgeId(string.IsNullOrWhiteSpace(edge.Id) ? "edge" : edge.Id);
                }
                if (graph.CanConnect(edge.SourceNodeId, edge.SourcePortId, edge.TargetNodeId, edge.TargetPortId, out _))
                {
                    graph._edges.Add(edge);
                    graph._edgeById[edge.Id] = edge;
                }
            }
        }
        finally
        {
            graph.History.IsEnabled = true;
        }
        return graph;
    }

    // ------------------------------------------------------------ Internals

    internal void RestoreInternalState(List<WorkflowNode> nodes, List<WorkflowEdge> edges)
    {
        _nodes.Clear();
        _nodeById.Clear();
        for (int i = 0; i < nodes.Count; i++)
        {
            var n = nodes[i];
            _nodes.Add(n);
            _nodeById[n.Id] = n;
        }

        _edges.Clear();
        _edgeById.Clear();
        for (int i = 0; i < edges.Count; i++)
        {
            var e = edges[i];
            _edges.Add(e);
            _edgeById[e.Id] = e;
        }

        NotifyChanged();
        SelectionChanged?.Invoke();
    }

    private bool WouldCreateCycle(string sourceNodeId, string targetNodeId, string? ignoreEdgeId)
    {
        // Adding edge source -> target creates a cycle iff source is already reachable from target.
        var visited = new HashSet<string>(StringComparer.Ordinal) { targetNodeId };
        var queue = new Queue<string>();
        queue.Enqueue(targetNodeId);

        while (queue.Count > 0)
        {
            string current = queue.Dequeue();
            for (int i = 0; i < _edges.Count; i++)
            {
                var e = _edges[i];
                if (ignoreEdgeId is not null && string.Equals(e.Id, ignoreEdgeId, StringComparison.Ordinal))
                {
                    continue;
                }
                if (!string.Equals(e.SourceNodeId, current, StringComparison.Ordinal))
                {
                    continue;
                }
                if (string.Equals(e.TargetNodeId, sourceNodeId, StringComparison.Ordinal))
                {
                    return true;
                }
                if (visited.Add(e.TargetNodeId))
                {
                    queue.Enqueue(e.TargetNodeId);
                }
            }
        }
        return false;
    }

    private bool ClearSelectionCore(WorkflowNode? exceptNode, WorkflowEdge? exceptEdge)
    {
        bool changed = false;
        for (int i = 0; i < _nodes.Count; i++)
        {
            var n = _nodes[i];
            if (!ReferenceEquals(n, exceptNode) && n.IsSelected)
            {
                n.IsSelected = false;
                changed = true;
            }
        }
        for (int i = 0; i < _edges.Count; i++)
        {
            var e = _edges[i];
            if (!ReferenceEquals(e, exceptEdge) && e.IsSelected)
            {
                e.IsSelected = false;
                changed = true;
            }
        }
        return changed;
    }

    private string AllocateUniqueNodeId(string baseId)
    {
        if (!_nodeById.ContainsKey(baseId)) return baseId;
        for (int n = 2; ; n++)
        {
            string candidate = baseId + "-" + n.ToString(CultureInfo.InvariantCulture);
            if (!_nodeById.ContainsKey(candidate)) return candidate;
        }
    }

    private string AllocateUniqueEdgeId(string baseId)
    {
        if (!_edgeById.ContainsKey(baseId)) return baseId;
        for (int n = 2; ; n++)
        {
            string candidate = baseId + "-" + n.ToString(CultureInfo.InvariantCulture);
            if (!_edgeById.ContainsKey(candidate)) return candidate;
        }
    }
}
