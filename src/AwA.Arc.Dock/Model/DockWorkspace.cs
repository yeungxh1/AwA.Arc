using System;
using System.Collections.Generic;
using System.Linq;

namespace AwA.Arc.Dock;

/// <summary>
/// Root model and layout mutation engine for an IDE-style docking workspace:
/// manages the main split/group/document tree, floating containers, four auto-hide edge strips,
/// active flyout drawer, maximized pane/group state, MRU activation history, normalization, and change notifications.
/// </summary>
public sealed class DockWorkspace
{
    public const double DefaultEdgeShare = 0.25;
    public const double DefaultSplitShare = 0.5;

    private static readonly DockEdge[] s_edges = [DockEdge.Left, DockEdge.Right, DockEdge.Top, DockEdge.Bottom];

    private DockNode? _root;
    private readonly List<DockFloat> _floats = new();
    private readonly Dictionary<DockEdge, List<DockAutoHideEntry>> _autoHide = new()
    {
        [DockEdge.Left] = new List<DockAutoHideEntry>(),
        [DockEdge.Right] = new List<DockAutoHideEntry>(),
        [DockEdge.Top] = new List<DockAutoHideEntry>(),
        [DockEdge.Bottom] = new List<DockAutoHideEntry>(),
    };
    private readonly List<string> _activationHistory = new();

    private DockAutoHideEntry? _expandedFlyout;
    private string? _activePaneId;
    private string? _maximizedPaneId;
    private string? _maximizedGroupId;
    private int _nextFloatZOrder = 1;
    private int _batchDepth;
    private bool _pendingNotify;
    private DockLayoutChangeKind _pendingKind = DockLayoutChangeKind.Structure;
    private DockPane? _pendingPane;
    private int _version;

    /// <summary>Main dock tree root (<see cref="DockSplit"/>, <see cref="DockGroup"/>, or <see cref="DockDocumentArea"/>).</summary>
    public DockNode? Root
    {
        get => _root;
        set
        {
            if (ReferenceEquals(_root, value))
            {
                return;
            }
            if (value is not null && (value.Parent is not null || value.Owner is not null))
            {
                throw new InvalidOperationException($"DockNode '{value.Id}' already has a parent or workspace.");
            }
            if (_root is not null && ReferenceEquals(_root.Owner, this))
            {
                _root.Owner = null;
            }
            _root = value;
            if (_root is not null)
            {
                _root.Owner = this;
                SyncSubtreeStates(_root);
            }
            Notify(DockLayoutChangeKind.Structure);
        }
    }

    /// <summary>The <see cref="DockDocumentArea"/> inside the main tree, if present.</summary>
    public DockDocumentArea? DocumentArea
        => _root?.SelfAndDescendants().OfType<DockDocumentArea>().FirstOrDefault();

    /// <summary>Active floating containers.</summary>
    public IReadOnlyList<DockFloat> Floats => _floats;

    /// <summary>Auto-hidden panes docked to the left edge.</summary>
    public IReadOnlyList<DockAutoHideEntry> LeftAutoHide => _autoHide[DockEdge.Left];

    /// <summary>Auto-hidden panes docked to the right edge.</summary>
    public IReadOnlyList<DockAutoHideEntry> RightAutoHide => _autoHide[DockEdge.Right];

    /// <summary>Auto-hidden panes docked to the top edge.</summary>
    public IReadOnlyList<DockAutoHideEntry> TopAutoHide => _autoHide[DockEdge.Top];

    /// <summary>Auto-hidden panes docked to the bottom edge.</summary>
    public IReadOnlyList<DockAutoHideEntry> BottomAutoHide => _autoHide[DockEdge.Bottom];

    /// <summary>Returns the auto-hide entries for <paramref name="edge"/>.</summary>
    public IReadOnlyList<DockAutoHideEntry> GetAutoHideEntries(DockEdge edge) => _autoHide[edge];

    /// <summary>Currently expanded auto-hide flyout entry, or null.</summary>
    public DockAutoHideEntry? ExpandedFlyout => _expandedFlyout;

    /// <summary>Id of the active pane across the workspace, or null.</summary>
    public string? ActivePaneId => _activePaneId;

    /// <summary>Active pane across the workspace, or null.</summary>
    public DockPane? ActivePane => _activePaneId is null ? null : FindPane(_activePaneId);

    /// <summary>Id of the maximized pane, or null.</summary>
    public string? MaximizedPaneId => _maximizedPaneId;

    /// <summary>Id of the maximized group, or null.</summary>
    public string? MaximizedGroupId => _maximizedGroupId;

    /// <summary>True when either a pane or a group is maximized.</summary>
    public bool IsMaximized => _maximizedPaneId is not null || _maximizedGroupId is not null;

    /// <summary>MRU activation history of pane IDs (most recently activated first).</summary>
    public IReadOnlyList<string> ActivationHistory => _activationHistory;

    /// <summary>Monotonically increasing revision number incremented on every committed mutation.</summary>
    public int Version => _version;

    /// <summary>Raised whenever the layout structure, active pane, sizes, or states change.</summary>
    public event EventHandler<DockLayoutChangedEventArgs>? Changed;

    /// <summary>Raised when the workspace's <see cref="ActivePane"/> changes.</summary>
    public event EventHandler<DockPaneEventArgs>? ActivePaneChanged;

    /// <summary>Raised before a pane is closed; handlers may set <see cref="DockPaneClosingEventArgs.Cancel"/>.</summary>
    public event EventHandler<DockPaneClosingEventArgs>? PaneClosing;

    /// <summary>Raised after a pane is closed and removed from the workspace.</summary>
    public event EventHandler<DockPaneEventArgs>? PaneClosed;

    #region Queries

    /// <summary>Enumerates all panes in the workspace: main tree, auto-hide strips, and floating containers.</summary>
    public IEnumerable<DockPane> AllPanes()
    {
        if (_root is not null)
        {
            foreach (var pane in _root.AllPanes())
            {
                yield return pane;
            }
        }
        for (int e = 0; e < s_edges.Length; e++)
        {
            var list = _autoHide[s_edges[e]];
            for (int i = 0; i < list.Count; i++)
            {
                yield return list[i].Pane;
            }
        }
        for (int f = 0; f < _floats.Count; f++)
        {
            if (_floats[f].Root is { } fRoot)
            {
                foreach (var pane in fRoot.AllPanes())
                {
                    yield return pane;
                }
            }
        }
    }

    /// <summary>Enumerates all groups in the main tree and floating containers.</summary>
    public IEnumerable<DockGroup> AllGroups()
    {
        if (_root is not null)
        {
            foreach (var node in _root.SelfAndDescendants())
            {
                if (node is DockGroup g)
                {
                    yield return g;
                }
            }
        }
        for (int f = 0; f < _floats.Count; f++)
        {
            if (_floats[f].Root is { } fRoot)
            {
                foreach (var node in fRoot.SelfAndDescendants())
                {
                    if (node is DockGroup g)
                    {
                        yield return g;
                    }
                }
            }
        }
    }

    /// <summary>Returns all live panes ordered by MRU activation history, followed by any unvisited panes.</summary>
    public IReadOnlyList<DockPane> GetMruPanes()
    {
        var all = new Dictionary<string, DockPane>(StringComparer.Ordinal);
        var order = new List<DockPane>();
        foreach (var pane in AllPanes())
        {
            if (all.TryAdd(pane.Id, pane))
            {
                order.Add(pane);
            }
        }

        var result = new List<DockPane>(order.Count);
        var seen = new HashSet<string>(StringComparer.Ordinal);
        for (int i = 0; i < _activationHistory.Count; i++)
        {
            string id = _activationHistory[i];
            if (all.TryGetValue(id, out var pane) && seen.Add(id))
            {
                result.Add(pane);
            }
        }
        for (int i = 0; i < order.Count; i++)
        {
            if (seen.Add(order[i].Id))
            {
                result.Add(order[i]);
            }
        }
        return result;
    }

    /// <summary>Finds a pane anywhere in the workspace by its <see cref="DockPane.Id"/>.</summary>
    public DockPane? FindPane(string paneId)
    {
        if (string.IsNullOrEmpty(paneId))
        {
            return null;
        }
        foreach (var pane in AllPanes())
        {
            if (string.Equals(pane.Id, paneId, StringComparison.Ordinal))
            {
                return pane;
            }
        }
        return null;
    }

    /// <summary>Finds a <see cref="DockGroup"/> by its <see cref="DockNode.Id"/>.</summary>
    public DockGroup? FindGroup(string groupId)
    {
        if (string.IsNullOrEmpty(groupId))
        {
            return null;
        }
        foreach (var group in AllGroups())
        {
            if (string.Equals(group.Id, groupId, StringComparison.Ordinal))
            {
                return group;
            }
        }
        return null;
    }

    /// <summary>Finds the <see cref="DockGroup"/> currently containing <paramref name="paneId"/>.</summary>
    public DockGroup? FindGroupContaining(string paneId)
    {
        if (string.IsNullOrEmpty(paneId))
        {
            return null;
        }
        foreach (var group in AllGroups())
        {
            if (group.FindPane(paneId) is not null)
            {
                return group;
            }
        }
        return null;
    }

    /// <summary>Finds the <see cref="DockGroup"/> currently containing <paramref name="pane"/>.</summary>
    public DockGroup? FindGroupContaining(DockPane pane)
        => pane is null ? null : FindGroupContaining(pane.Id);

    /// <summary>Returns the parent node of <paramref name="node"/> in the tree, or null if root.</summary>
    public DockNode? FindParent(DockNode node)
    {
        ArgumentNullException.ThrowIfNull(node);
        return node.Parent;
    }

    /// <summary>Finds a floating container by <paramref name="floatId"/>.</summary>
    public DockFloat? FindFloat(string floatId)
    {
        for (int i = 0; i < _floats.Count; i++)
        {
            if (string.Equals(_floats[i].Id, floatId, StringComparison.Ordinal))
            {
                return _floats[i];
            }
        }
        return null;
    }

    /// <summary>Finds the floating container hosting <paramref name="paneId"/>, or null.</summary>
    public DockFloat? FindFloatContaining(string paneId)
    {
        for (int i = 0; i < _floats.Count; i++)
        {
            if (_floats[i].Root is { } root)
            {
                foreach (var p in root.AllPanes())
                {
                    if (string.Equals(p.Id, paneId, StringComparison.Ordinal))
                    {
                        return _floats[i];
                    }
                }
            }
        }
        return null;
    }

    /// <summary>Finds the auto-hide entry for <paramref name="paneId"/> across all edges, or null.</summary>
    public DockAutoHideEntry? FindAutoHideEntry(string paneId)
    {
        for (int e = 0; e < s_edges.Length; e++)
        {
            var list = _autoHide[s_edges[e]];
            for (int i = 0; i < list.Count; i++)
            {
                if (string.Equals(list[i].Pane.Id, paneId, StringComparison.Ordinal))
                {
                    return list[i];
                }
            }
        }
        return null;
    }

    #endregion

    #region Batching

    /// <summary>Defers normalization and change notifications until the returned scope is disposed.</summary>
    public IDisposable BeginBatch()
    {
        _batchDepth++;
        return new BatchScope(this);
    }

    private void EndBatch()
    {
        if (_batchDepth > 0 && --_batchDepth == 0 && _pendingNotify)
        {
            var kind = _pendingKind;
            var pane = _pendingPane;
            _pendingNotify = false;
            _pendingPane = null;
            CommitChange(kind, pane);
        }
    }

    internal void NotifyNodeMutation(DockLayoutChangeKind kind, DockPane? pane = null)
        => Notify(kind, pane);

    private void Notify(DockLayoutChangeKind kind, DockPane? pane = null)
    {
        if (_batchDepth > 0)
        {
            _pendingNotify = true;
            _pendingKind = kind;
            _pendingPane = pane ?? _pendingPane;
            return;
        }
        CommitChange(kind, pane);
    }

    private void CommitChange(DockLayoutChangeKind kind, DockPane? pane)
    {
        _version++;
        Changed?.Invoke(this, new DockLayoutChangedEventArgs(kind, pane));
    }

    private sealed class BatchScope(DockWorkspace owner) : IDisposable
    {
        private DockWorkspace? _owner = owner;
        public void Dispose()
        {
            var o = _owner;
            _owner = null;
            o?.EndBatch();
        }
    }

    #endregion

    #region Dock / Split / Move / Reorder

    /// <summary>
    /// Docks <paramref name="pane"/> into or beside <paramref name="targetGroup"/> according to <paramref name="zone"/>.
    /// </summary>
    public bool DockPane(DockPane pane, DockGroup targetGroup, DockDropZone zone = DockDropZone.Center, int? tabIndex = null)
    {
        ArgumentNullException.ThrowIfNull(pane);
        ArgumentNullException.ThrowIfNull(targetGroup);

        if (zone is DockDropZone.RootLeft or DockDropZone.RootRight or DockDropZone.RootTop or DockDropZone.RootBottom)
        {
            return DockPaneToEdge(pane, zone);
        }
        if (zone == DockDropZone.Float)
        {
            return FloatPane(pane) is not null;
        }
        if (zone != DockDropZone.Center && ReferenceEquals(pane.Group, targetGroup) && targetGroup.Panes.Count == 1)
        {
            return false;
        }

        using (BeginBatch())
        {
            if (zone == DockDropZone.Center)
            {
                if (ReferenceEquals(pane.Group, targetGroup))
                {
                    int from = targetGroup.IndexOf(pane);
                    int to = Math.Clamp(tabIndex ?? targetGroup.Panes.Count - 1, 0, Math.Max(0, targetGroup.Panes.Count - 1));
                    if (from >= 0 && from != to)
                    {
                        targetGroup.ReorderPane(from, to);
                    }
                    targetGroup.ActivatePane(pane);
                }
                else
                {
                    DetachPaneInternal(pane);
                    int insertAt = tabIndex.HasValue ? Math.Clamp(tabIndex.Value, 0, targetGroup.Panes.Count) : targetGroup.Panes.Count;
                    targetGroup.InsertPane(insertAt, pane, activate: true);
                }
            }
            else
            {
                DetachPaneInternal(pane);
                var newGroup = new DockGroup(targetGroup.IsDocumentGroup ? DockGroupKind.Document : DockGroupKind.Tool, pane);
                InsertNodeBeside(targetGroup, newGroup, zone, DefaultSplitShare);
            }

            NormalizeInternal();
            RecordActivationInternal(pane);
            Notify(DockLayoutChangeKind.Dock, pane);
        }
        return true;
    }

    /// <summary>Docks <paramref name="pane"/> along an outer edge of the entire workspace.</summary>
    public bool DockPaneToEdge(DockPane pane, DockDropZone rootZone, double share = DefaultEdgeShare)
    {
        ArgumentNullException.ThrowIfNull(pane);
        var edgeZone = rootZone switch
        {
            DockDropZone.RootLeft or DockDropZone.Left => DockDropZone.Left,
            DockDropZone.RootRight or DockDropZone.Right => DockDropZone.Right,
            DockDropZone.RootTop or DockDropZone.Top => DockDropZone.Top,
            DockDropZone.RootBottom or DockDropZone.Bottom => DockDropZone.Bottom,
            _ => DockDropZone.Left,
        };

        using (BeginBatch())
        {
            DetachPaneInternal(pane);
            var newGroup = new DockGroup(DockGroupKind.Tool, pane);
            InsertNodeAtWorkspaceEdge(newGroup, edgeZone, Math.Clamp(share, 0.08, 0.65));
            NormalizeInternal();
            RecordActivationInternal(pane);
            Notify(DockLayoutChangeKind.Dock, pane);
        }
        return true;
    }

    /// <summary>Docks <paramref name="pane"/> into a target group id (or workspace edge / float).</summary>
    public bool Dock(DockPane pane, string? targetGroupId, DockDropZone zone, int? tabIndex = null)
    {
        ArgumentNullException.ThrowIfNull(pane);
        if (zone == DockDropZone.Float)
        {
            return FloatPane(pane) is not null;
        }
        if (zone is DockDropZone.RootLeft or DockDropZone.RootRight or DockDropZone.RootTop or DockDropZone.RootBottom)
        {
            return DockPaneToEdge(pane, zone);
        }
        var target = targetGroupId is not null ? FindGroup(targetGroupId) : AllGroups().FirstOrDefault();
        if (target is null)
        {
            using (BeginBatch())
            {
                DetachPaneInternal(pane);
                var group = new DockGroup(DockGroupKind.Tool, pane);
                SetRootInternal(group);
                NormalizeInternal();
                RecordActivationInternal(pane);
                Notify(DockLayoutChangeKind.Dock, pane);
            }
            return true;
        }
        return DockPane(pane, target, zone, tabIndex);
    }

    /// <summary>Splits <paramref name="targetGroup"/> along <paramref name="zone"/> with <paramref name="pane"/>.</summary>
    public bool SplitGroup(DockGroup targetGroup, DockPane pane, DockDropZone zone, double share = DefaultSplitShare)
    {
        ArgumentNullException.ThrowIfNull(targetGroup);
        ArgumentNullException.ThrowIfNull(pane);
        if (zone is not (DockDropZone.Left or DockDropZone.Right or DockDropZone.Top or DockDropZone.Bottom))
        {
            return DockPane(pane, targetGroup, zone);
        }
        if (ReferenceEquals(pane.Group, targetGroup) && targetGroup.Panes.Count == 1)
        {
            return false;
        }

        using (BeginBatch())
        {
            DetachPaneInternal(pane);
            var newGroup = new DockGroup(targetGroup.IsDocumentGroup ? DockGroupKind.Document : DockGroupKind.Tool, pane);
            InsertNodeBeside(targetGroup, newGroup, zone, Math.Clamp(share, 0.1, 0.9));
            NormalizeInternal();
            RecordActivationInternal(pane);
            Notify(DockLayoutChangeKind.Move, pane);
        }
        return true;
    }

    /// <summary>Moves an existing pane by id to <paramref name="targetGroupId"/> and <paramref name="zone"/>.</summary>
    public bool MovePane(string paneId, string? targetGroupId, DockDropZone zone, int? tabIndex = null)
    {
        var pane = FindPane(paneId);
        if (pane is null || !pane.CanMove)
        {
            return false;
        }
        return Dock(pane, targetGroupId, zone, tabIndex);
    }

    /// <summary>Moves all panes of <paramref name="sourceGroup"/> to <paramref name="targetGroup"/> or workspace edge.</summary>
    public bool MoveGroup(DockGroup sourceGroup, DockGroup? targetGroup, DockDropZone zone)
    {
        ArgumentNullException.ThrowIfNull(sourceGroup);
        if (sourceGroup.Panes.Count == 0)
        {
            return false;
        }
        if (ReferenceEquals(sourceGroup, targetGroup))
        {
            return false;
        }
        if (zone == DockDropZone.Float)
        {
            return FloatGroup(sourceGroup) is not null;
        }

        var panes = new List<DockPane>(sourceGroup.Panes);
        var active = sourceGroup.ActivePane;

        using (BeginBatch())
        {
            RestoreIfMaximized(sourceGroup);
            sourceGroup.ClearPanesInternal();
            DockGroup destination;
            if (zone is DockDropZone.RootLeft or DockDropZone.RootRight or DockDropZone.RootTop or DockDropZone.RootBottom)
            {
                destination = new DockGroup(sourceGroup.Kind);
                for (int i = 0; i < panes.Count; i++) destination.AddPane(panes[i], activate: false);
                var edgeZone = zone switch
                {
                    DockDropZone.RootLeft => DockDropZone.Left,
                    DockDropZone.RootRight => DockDropZone.Right,
                    DockDropZone.RootTop => DockDropZone.Top,
                    _ => DockDropZone.Bottom,
                };
                InsertNodeAtWorkspaceEdge(destination, edgeZone, DefaultEdgeShare);
            }
            else if (targetGroup is null)
            {
                destination = new DockGroup(sourceGroup.Kind);
                for (int i = 0; i < panes.Count; i++) destination.AddPane(panes[i], activate: false);
                SetRootInternal(destination);
            }
            else if (zone == DockDropZone.Center)
            {
                destination = targetGroup;
                for (int i = 0; i < panes.Count; i++) destination.AddPane(panes[i], activate: false);
            }
            else
            {
                destination = new DockGroup(targetGroup.IsDocumentGroup ? DockGroupKind.Document : sourceGroup.Kind);
                for (int i = 0; i < panes.Count; i++) destination.AddPane(panes[i], activate: false);
                InsertNodeBeside(targetGroup, destination, zone, DefaultSplitShare);
            }

            if (active is not null)
            {
                destination.ActivatePane(active);
                RecordActivationInternal(active);
            }
            NormalizeInternal();
            Notify(DockLayoutChangeKind.Move, active);
        }
        return true;
    }

    /// <summary>Reorders a tab within a group.</summary>
    public bool ReorderTab(string groupId, int fromIndex, int toIndex)
    {
        var group = FindGroup(groupId);
        return group is not null && ReorderTab(group, fromIndex, toIndex);
    }

    /// <summary>Reorders a tab within <paramref name="group"/>.</summary>
    public bool ReorderTab(DockGroup group, int fromIndex, int toIndex)
    {
        ArgumentNullException.ThrowIfNull(group);
        return group.ReorderPane(fromIndex, toIndex);
    }

    /// <summary>Resizes a split divider and notifies listeners.</summary>
    public void ResizeSplit(DockSplit split, int dividerIndex, double deltaFraction)
    {
        ArgumentNullException.ThrowIfNull(split);
        split.ResizeDivider(dividerIndex, deltaFraction);
    }

    #endregion

    #region Close

    /// <summary>Closes the pane with <paramref name="paneId"/> if permitted.</summary>
    public bool ClosePane(string paneId, bool force = false)
    {
        var pane = FindPane(paneId);
        return pane is not null && ClosePane(pane, force);
    }

    /// <summary>Closes <paramref name="pane"/>, raising <see cref="PaneClosing"/> and <see cref="PaneClosed"/>.</summary>
    public bool ClosePane(DockPane pane, bool force = false)
    {
        ArgumentNullException.ThrowIfNull(pane);
        if (!force && !pane.CanClose)
        {
            return false;
        }
        if (!force && PaneClosing is not null)
        {
            var args = new DockPaneClosingEventArgs(pane);
            PaneClosing.Invoke(this, args);
            if (args.Cancel)
            {
                return false;
            }
        }

        bool wasActive = string.Equals(_activePaneId, pane.Id, StringComparison.Ordinal);
        using (BeginBatch())
        {
            if (!DetachPaneInternal(pane))
            {
                return false;
            }
            if (string.Equals(_maximizedPaneId, pane.Id, StringComparison.Ordinal))
            {
                _maximizedPaneId = null;
            }
            _activationHistory.RemoveAll(id => string.Equals(id, pane.Id, StringComparison.Ordinal));
            NormalizeInternal();

            if (wasActive)
            {
                var next = GetMruPanes().FirstOrDefault();
                SetActivePaneInternal(next);
            }
            Notify(DockLayoutChangeKind.Close, pane);
        }

        PaneClosed?.Invoke(this, new DockPaneEventArgs(pane));
        return true;
    }

    #endregion

    #region Floating

    /// <summary>Detaches <paramref name="paneId"/> into a floating container.</summary>
    public DockFloat? FloatPane(
        string paneId,
        double x = 80,
        double y = 60,
        double width = DockFloat.DefaultWidth,
        double height = DockFloat.DefaultHeight)
    {
        var pane = FindPane(paneId);
        return pane is null ? null : FloatPane(pane, x, y, width, height);
    }

    /// <summary>Detaches <paramref name="pane"/> into a new <see cref="DockFloat"/>.</summary>
    public DockFloat? FloatPane(
        DockPane pane,
        double x = 80,
        double y = 60,
        double width = DockFloat.DefaultWidth,
        double height = DockFloat.DefaultHeight)
    {
        ArgumentNullException.ThrowIfNull(pane);
        if (!pane.CanFloat)
        {
            return null;
        }

        DockFloat dockFloat;
        using (BeginBatch())
        {
            DetachPaneInternal(pane);
            if (string.Equals(_maximizedPaneId, pane.Id, StringComparison.Ordinal))
            {
                _maximizedPaneId = null;
            }
            var group = new DockGroup(DockGroupKind.Tool, pane);
            dockFloat = new DockFloat(group, x, y, width, height)
            {
                Workspace = this,
                ZOrder = _nextFloatZOrder++,
            };
            group.SyncPaneStates();
            _floats.Add(dockFloat);
            NormalizeInternal();
            RecordActivationInternal(pane);
            Notify(DockLayoutChangeKind.Float, pane);
        }
        return dockFloat;
    }

    /// <summary>Detaches an entire <paramref name="group"/> into a floating container.</summary>
    public DockFloat? FloatGroup(
        DockGroup group,
        double x = 80,
        double y = 60,
        double width = 460,
        double height = 340)
    {
        ArgumentNullException.ThrowIfNull(group);
        if (group.Panes.Count == 0)
        {
            return null;
        }
        var panes = new List<DockPane>(group.Panes);
        for (int i = 0; i < panes.Count; i++)
        {
            if (!panes[i].CanFloat)
            {
                return null;
            }
        }
        var active = group.ActivePane;

        DockFloat dockFloat;
        using (BeginBatch())
        {
            RestoreIfMaximized(group);
            group.ClearPanesInternal();
            var floatGroup = new DockGroup(DockGroupKind.Tool);
            for (int i = 0; i < panes.Count; i++)
            {
                floatGroup.AddPane(panes[i], activate: false);
            }
            if (active is not null)
            {
                floatGroup.ActivatePane(active);
            }
            dockFloat = new DockFloat(floatGroup, x, y, width, height)
            {
                Workspace = this,
                ZOrder = _nextFloatZOrder++,
            };
            floatGroup.SyncPaneStates();
            _floats.Add(dockFloat);
            NormalizeInternal();
            if (active is not null)
            {
                RecordActivationInternal(active);
            }
            Notify(DockLayoutChangeKind.Float, active);
        }
        return dockFloat;
    }

    /// <summary>Redocks all panes from a floating container back into the main tree.</summary>
    public bool RedockFloat(string floatId, string? targetGroupId = null, DockDropZone zone = DockDropZone.Center)
    {
        var dockFloat = FindFloat(floatId);
        if (dockFloat is null)
        {
            return false;
        }
        var panes = dockFloat.Root is not null ? dockFloat.Root.AllPanes().ToList() : new List<DockPane>();
        if (panes.Count == 0)
        {
            _floats.Remove(dockFloat);
            dockFloat.Workspace = null;
            Notify(DockLayoutChangeKind.Dock);
            return true;
        }

        using (BeginBatch())
        {
            // Detach all panes from the floating container.
            for (int i = 0; i < panes.Count; i++)
            {
                panes[i].Group?.RemovePaneInternal(panes[i]);
            }
            dockFloat.SetRootInternal(null);
            dockFloat.Workspace = null;
            _floats.Remove(dockFloat);

            var target = targetGroupId is not null
                ? FindGroup(targetGroupId)
                : _root?.SelfAndDescendants().OfType<DockGroup>().FirstOrDefault();

            if (target is not null && zone == DockDropZone.Center)
            {
                for (int i = 0; i < panes.Count; i++)
                {
                    target.AddPane(panes[i], activate: i == panes.Count - 1);
                }
            }
            else if (target is not null && zone is DockDropZone.Left or DockDropZone.Right or DockDropZone.Top or DockDropZone.Bottom)
            {
                var newGroup = new DockGroup(DockGroupKind.Tool);
                for (int i = 0; i < panes.Count; i++) newGroup.AddPane(panes[i], activate: i == 0);
                InsertNodeBeside(target, newGroup, zone, DefaultSplitShare);
            }
            else
            {
                var newGroup = new DockGroup(DockGroupKind.Tool);
                for (int i = 0; i < panes.Count; i++) newGroup.AddPane(panes[i], activate: i == 0);
                var edgeZone = zone switch
                {
                    DockDropZone.RootLeft => DockDropZone.Left,
                    DockDropZone.RootTop => DockDropZone.Top,
                    DockDropZone.RootBottom => DockDropZone.Bottom,
                    _ => DockDropZone.Right,
                };
                InsertNodeAtWorkspaceEdge(newGroup, edgeZone, DefaultEdgeShare);
            }

            NormalizeInternal();
            RecordActivationInternal(panes[^1]);
            Notify(DockLayoutChangeKind.Dock, panes[^1]);
        }
        return true;
    }

    /// <summary>Redocks a floating or auto-hidden pane back into the main tree.</summary>
    public bool RedockPane(string paneId)
    {
        var entry = FindAutoHideEntry(paneId);
        if (entry is not null)
        {
            return PinPane(paneId);
        }
        var pane = FindPane(paneId);
        if (pane is null)
        {
            return false;
        }
        var target = _root?.SelfAndDescendants().OfType<DockGroup>().FirstOrDefault();
        if (target is not null)
        {
            return DockPane(pane, target, DockDropZone.Center);
        }
        return DockPaneToEdge(pane, DockDropZone.RootRight);
    }

    /// <summary>Brings <paramref name="dockFloat"/> above all other floating cards.</summary>
    public void BringFloatToFront(DockFloat dockFloat)
    {
        ArgumentNullException.ThrowIfNull(dockFloat);
        if (!_floats.Contains(dockFloat))
        {
            return;
        }
        bool alreadyOnTop = dockFloat.ZOrder > 0;
        for (int i = 0; i < _floats.Count; i++)
        {
            var other = _floats[i];
            if (!ReferenceEquals(other, dockFloat) && other.ZOrder >= dockFloat.ZOrder)
            {
                alreadyOnTop = false;
                break;
            }
        }
        if (alreadyOnTop)
        {
            return;
        }
        int nextZ = _nextFloatZOrder++;
        if (dockFloat.ZOrder != nextZ)
        {
            dockFloat.ZOrder = nextZ;
            Notify(DockLayoutChangeKind.Activate);
        }
    }

    #endregion

    #region Auto-Hide

    /// <summary>Unpins a pane into an auto-hide strip along <paramref name="edge"/> (or inferred edge).</summary>
    public bool AutoHidePane(string paneId, DockEdge? edge = null)
    {
        var pane = FindPane(paneId);
        return pane is not null && AutoHidePane(pane, edge);
    }

    /// <summary>Unpins <paramref name="pane"/> into an auto-hide strip.</summary>
    public bool AutoHidePane(DockPane pane, DockEdge? edge = null)
    {
        ArgumentNullException.ThrowIfNull(pane);
        if (!pane.CanAutoHide)
        {
            return false;
        }
        if (FindAutoHideEntry(pane.Id) is not null)
        {
            return true;
        }

        var sourceGroup = pane.Group;
        string? prevGroupId = sourceGroup?.Id;
        int prevTabIdx = sourceGroup?.IndexOf(pane) ?? 0;
        var resolvedEdge = edge ?? pane.PreferredEdge ?? InferEdge(sourceGroup);

        using (BeginBatch())
        {
            DetachPaneInternal(pane);
            if (string.Equals(_maximizedPaneId, pane.Id, StringComparison.Ordinal))
            {
                _maximizedPaneId = null;
            }
            pane.State = DockPaneState.AutoHidden;
            pane.IsPinned = false;
            pane.AutoHideEdge = resolvedEdge;
            var entry = new DockAutoHideEntry(pane, resolvedEdge, pane.PreferredSize, prevGroupId, prevTabIdx);
            _autoHide[resolvedEdge].Add(entry);
            NormalizeInternal();
            Notify(DockLayoutChangeKind.AutoHide, pane);
        }
        return true;
    }

    /// <summary>Pins an auto-hidden pane back into its previous group or along its edge.</summary>
    public bool PinPane(string paneId)
    {
        var entry = FindAutoHideEntry(paneId);
        return entry is not null && PinPane(entry.Pane);
    }

    /// <summary>Pins an auto-hidden <paramref name="pane"/> back into the docked tree.</summary>
    public bool PinPane(DockPane pane)
    {
        ArgumentNullException.ThrowIfNull(pane);
        var entry = FindAutoHideEntry(pane.Id);
        if (entry is null)
        {
            return false;
        }

        using (BeginBatch())
        {
            _autoHide[entry.Edge].Remove(entry);
            if (ReferenceEquals(_expandedFlyout, entry))
            {
                entry.IsExpanded = false;
                _expandedFlyout = null;
            }
            pane.AutoHideEdge = null;
            pane.IsPinned = true;
            pane.State = DockPaneState.Docked;

            var prevGroup = entry.PreviousGroupId is not null ? FindGroup(entry.PreviousGroupId) : null;
            if (prevGroup is not null && prevGroup.Float is null)
            {
                prevGroup.InsertPane(entry.PreviousTabIndex, pane, activate: true);
            }
            else
            {
                var edgeZone = EdgeToDropZone(entry.Edge);
                var newGroup = new DockGroup(DockGroupKind.Tool, pane);
                InsertNodeAtWorkspaceEdge(newGroup, edgeZone, DefaultEdgeShare);
            }
            NormalizeInternal();
            RecordActivationInternal(pane);
            Notify(DockLayoutChangeKind.Pin, pane);
        }
        return true;
    }

    /// <summary>Expands the auto-hide flyout drawer for <paramref name="paneId"/>.</summary>
    public bool ExpandFlyout(string paneId)
    {
        var entry = FindAutoHideEntry(paneId);
        if (entry is null)
        {
            return false;
        }
        if (_expandedFlyout is not null && !ReferenceEquals(_expandedFlyout, entry))
        {
            _expandedFlyout.IsExpanded = false;
        }
        entry.IsExpanded = true;
        _expandedFlyout = entry;
        RecordActivationInternal(entry.Pane);
        Notify(DockLayoutChangeKind.Activate, entry.Pane);
        return true;
    }

    /// <summary>Toggles the auto-hide flyout drawer for <paramref name="paneId"/>.</summary>
    public bool ToggleFlyout(string paneId)
    {
        var entry = FindAutoHideEntry(paneId);
        if (entry is null)
        {
            return false;
        }
        if (ReferenceEquals(_expandedFlyout, entry))
        {
            CollapseFlyout();
            return true;
        }
        return ExpandFlyout(paneId);
    }

    /// <summary>Collapses any currently expanded auto-hide flyout drawer.</summary>
    public void CollapseFlyout()
    {
        if (_expandedFlyout is null)
        {
            return;
        }
        var pane = _expandedFlyout.Pane;
        _expandedFlyout.IsExpanded = false;
        _expandedFlyout = null;
        Notify(DockLayoutChangeKind.AutoHide, pane);
    }

    #endregion

    #region Maximize / Restore

    /// <summary>Maximizes a single pane to fill the workspace.</summary>
    public bool MaximizePane(string paneId)
    {
        var pane = FindPane(paneId);
        if (pane is null || !pane.CanMaximize)
        {
            return false;
        }
        _maximizedPaneId = pane.Id;
        _maximizedGroupId = pane.Group?.Id;
        CollapseFlyoutInternal();
        RecordActivationInternal(pane);
        Notify(DockLayoutChangeKind.Maximize, pane);
        return true;
    }

    /// <summary>Maximizes a group to fill the workspace.</summary>
    public bool MaximizeGroup(string groupId)
    {
        var group = FindGroup(groupId);
        if (group is null || group.Panes.Count == 0)
        {
            return false;
        }
        if (group.ActivePane is { CanMaximize: false })
        {
            return false;
        }
        _maximizedGroupId = group.Id;
        _maximizedPaneId = group.ActivePane?.Id;
        CollapseFlyoutInternal();
        if (group.ActivePane is { } active)
        {
            RecordActivationInternal(active);
        }
        Notify(DockLayoutChangeKind.Maximize, group.ActivePane);
        return true;
    }

    /// <summary>Toggles maximize state for <paramref name="groupId"/>.</summary>
    public bool ToggleMaximizeGroup(string groupId)
    {
        if (string.Equals(_maximizedGroupId, groupId, StringComparison.Ordinal))
        {
            RestoreMaximized();
            return true;
        }
        return MaximizeGroup(groupId);
    }

    /// <summary>Toggles maximize state for <paramref name="paneId"/>.</summary>
    public bool ToggleMaximizePane(string paneId)
    {
        if (string.Equals(_maximizedPaneId, paneId, StringComparison.Ordinal))
        {
            RestoreMaximized();
            return true;
        }
        return MaximizePane(paneId);
    }

    private void RestoreIfMaximized(DockGroup group)
    {
        if (_maximizedGroupId == group.Id || (_maximizedPaneId is not null && group.FindPane(_maximizedPaneId) is not null))
        {
            RestoreMaximized();
        }
    }

    /// <summary>Restores any maximized pane or group back to the normal layout.</summary>
    public void RestoreMaximized()
    {
        if (!IsMaximized)
        {
            return;
        }
        var pane = _maximizedPaneId is not null ? FindPane(_maximizedPaneId) : null;
        _maximizedPaneId = null;
        _maximizedGroupId = null;
        Notify(DockLayoutChangeKind.Restore, pane);
    }

    #endregion

    #region Activation & MRU

    /// <summary>Activates the pane with <paramref name="paneId"/>, bringing its tab/float/flyout forward and updating MRU history.</summary>
    public bool ActivatePane(string paneId)
    {
        var pane = FindPane(paneId);
        return pane is not null && ActivatePane(pane);
    }

    /// <summary>Activates <paramref name="pane"/> and records it at the front of <see cref="ActivationHistory"/>.</summary>
    public bool ActivatePane(DockPane pane)
    {
        ArgumentNullException.ThrowIfNull(pane);
        if (FindPane(pane.Id) is null)
        {
            return false;
        }

        using (BeginBatch())
        {
            if (pane.Group is { } group)
            {
                group.ActivatePane(pane);
                if (group.Float is { } fl)
                {
                    fl.ZOrder = _nextFloatZOrder++;
                }
                CollapseFlyoutInternal();
            }
            else if (FindAutoHideEntry(pane.Id) is { } entry)
            {
                if (_expandedFlyout is not null && !ReferenceEquals(_expandedFlyout, entry))
                {
                    _expandedFlyout.IsExpanded = false;
                }
                entry.IsExpanded = true;
                _expandedFlyout = entry;
            }
            RecordActivationInternal(pane);
            Notify(DockLayoutChangeKind.Activate, pane);
        }
        return true;
    }

    private void RecordActivationInternal(DockPane pane)
    {
        _activationHistory.RemoveAll(id => string.Equals(id, pane.Id, StringComparison.Ordinal));
        _activationHistory.Insert(0, pane.Id);
        SetActivePaneInternal(pane);
    }

    private void SetActivePaneInternal(DockPane? pane)
    {
        string? nextId = pane?.Id;
        if (!string.Equals(_activePaneId, nextId, StringComparison.Ordinal))
        {
            _activePaneId = nextId;
            ActivePaneChanged?.Invoke(this, new DockPaneEventArgs(pane));
        }
    }

    #endregion

    #region Normalization & Clear

    /// <summary>
    /// Cleans up the workspace tree: removes empty groups, collapses single-child splits,
    /// flattens nested splits of the same orientation, removes empty floating containers,
    /// preserves <see cref="DockDocumentArea"/>, and validates active/maximized references.
    /// </summary>
    public void Normalize()
    {
        using (BeginBatch())
        {
            NormalizeInternal();
            Notify(DockLayoutChangeKind.Structure);
        }
    }

    /// <summary>Removes all nodes, floating containers, auto-hide entries, and resets state.</summary>
    public void Clear()
    {
        using (BeginBatch())
        {
            ClearInternal();
            Notify(DockLayoutChangeKind.Structure);
        }
    }

    internal void ClearInternal()
    {
        if (_root is not null)
        {
            DetachSubtreePanes(_root);
            _root.Owner = null;
            _root = null;
        }
        for (int i = 0; i < _floats.Count; i++)
        {
            if (_floats[i].Root is { } fr)
            {
                DetachSubtreePanes(fr);
                fr.Owner = null;
            }
            _floats[i].SetRootInternal(null);
            _floats[i].Workspace = null;
        }
        _floats.Clear();
        for (int e = 0; e < s_edges.Length; e++)
        {
            var list = _autoHide[s_edges[e]];
            for (int i = 0; i < list.Count; i++)
            {
                list[i].Pane.AutoHideEdge = null;
                list[i].Pane.State = DockPaneState.Docked;
                list[i].Pane.IsPinned = true;
            }
            list.Clear();
        }
        _expandedFlyout = null;
        _activePaneId = null;
        _maximizedPaneId = null;
        _maximizedGroupId = null;
        _activationHistory.Clear();
    }

    internal void NormalizeInternal()
    {
        if (_root is not null)
        {
            var normalized = NormalizeNode(_root);
            if (!ReferenceEquals(normalized, _root))
            {
                SetRootInternal(normalized);
            }
            else
            {
                SyncSubtreeStates(_root);
            }
        }

        for (int i = _floats.Count - 1; i >= 0; i--)
        {
            var fl = _floats[i];
            if (fl.Root is null)
            {
                fl.Workspace = null;
                _floats.RemoveAt(i);
                continue;
            }
            var normalized = NormalizeNode(fl.Root);
            if (normalized is null)
            {
                fl.SetRootInternal(null);
                fl.Workspace = null;
                _floats.RemoveAt(i);
            }
            else
            {
                if (!ReferenceEquals(normalized, fl.Root))
                {
                    fl.SetRootInternal(normalized);
                }
                SyncSubtreeStates(normalized);
            }
        }

        if (_maximizedGroupId is not null && FindGroup(_maximizedGroupId) is null)
        {
            _maximizedGroupId = null;
        }
        if (_maximizedPaneId is not null && FindPane(_maximizedPaneId) is null)
        {
            _maximizedPaneId = null;
        }
        if (_activePaneId is not null && FindPane(_activePaneId) is null)
        {
            var fallback = AllPanes().FirstOrDefault();
            SetActivePaneInternal(fallback);
        }
        if (_expandedFlyout is not null && FindAutoHideEntry(_expandedFlyout.Pane.Id) is null)
        {
            _expandedFlyout = null;
        }
    }

    private static DockNode? NormalizeNode(DockNode node)
    {
        switch (node)
        {
            case DockGroup group:
                return group.IsEmpty ? null : group;

            case DockDocumentArea area:
                if (area.Root is { } inner)
                {
                    var normalizedInner = NormalizeNode(inner);
                    if (!ReferenceEquals(normalizedInner, inner))
                    {
                        area.SetRootInternal(normalizedInner);
                    }
                }
                return area;

            case DockSplit split:
                for (int i = 0; i < split.Children.Count; i++)
                {
                    var child = split.Children[i];
                    var normalizedChild = NormalizeNode(child);
                    if (normalizedChild is null)
                    {
                        split.RemoveChildAtInternal(i);
                        i--;
                    }
                    else if (!ReferenceEquals(normalizedChild, child))
                    {
                        normalizedChild.Weight = child.Weight;
                        split.SetChildAtInternal(i, normalizedChild);
                    }
                }
                return split.CollapseIfSingle();

            default:
                return node;
        }
    }

    internal void SetRootInternal(DockNode? node)
    {
        if (_root is not null && ReferenceEquals(_root.Owner, this))
        {
            _root.Owner = null;
        }
        _root = node;
        if (_root is not null)
        {
            _root.Parent = null;
            _root.Owner = this;
            SyncSubtreeStates(_root);
        }
    }

    internal void AddFloatInternal(DockFloat dockFloat)
    {
        dockFloat.Workspace = this;
        if (dockFloat.ZOrder <= 0)
        {
            dockFloat.ZOrder = _nextFloatZOrder++;
        }
        else if (dockFloat.ZOrder >= _nextFloatZOrder)
        {
            _nextFloatZOrder = dockFloat.ZOrder + 1;
        }
        _floats.Add(dockFloat);
        if (dockFloat.Root is { } root)
        {
            SyncSubtreeStates(root);
        }
    }

    internal void AddAutoHideEntryInternal(DockAutoHideEntry entry)
    {
        entry.Pane.Group = null;
        entry.Pane.State = DockPaneState.AutoHidden;
        entry.Pane.IsPinned = false;
        entry.Pane.AutoHideEdge = entry.Edge;
        _autoHide[entry.Edge].Add(entry);
    }

    internal void RestoreMetaInternal(string? activePaneId, string? maximizedPaneId, string? maximizedGroupId, IReadOnlyList<string>? history)
    {
        _activationHistory.Clear();
        if (history is not null)
        {
            for (int i = 0; i < history.Count; i++)
            {
                if (!string.IsNullOrEmpty(history[i]) && FindPane(history[i]) is not null && !_activationHistory.Contains(history[i]))
                {
                    _activationHistory.Add(history[i]);
                }
            }
        }
        _maximizedPaneId = maximizedPaneId is not null && FindPane(maximizedPaneId) is not null ? maximizedPaneId : null;
        _maximizedGroupId = maximizedGroupId is not null && FindGroup(maximizedGroupId) is not null ? maximizedGroupId : null;
        var active = activePaneId is not null ? FindPane(activePaneId) : AllPanes().FirstOrDefault();
        if (active is not null)
        {
            RecordActivationInternal(active);
        }
        else
        {
            SetActivePaneInternal(null);
        }
    }

    #endregion

    #region Private Tree Helpers

    private bool DetachPaneInternal(DockPane pane)
    {
        if (pane.Group is { } group)
        {
            return group.RemovePaneInternal(pane);
        }
        var entry = FindAutoHideEntry(pane.Id);
        if (entry is not null)
        {
            _autoHide[entry.Edge].Remove(entry);
            if (ReferenceEquals(_expandedFlyout, entry))
            {
                entry.IsExpanded = false;
                _expandedFlyout = null;
            }
            pane.AutoHideEdge = null;
            pane.IsPinned = true;
            pane.State = DockPaneState.Docked;
            return true;
        }
        return false;
    }

    private void CollapseFlyoutInternal()
    {
        if (_expandedFlyout is not null)
        {
            _expandedFlyout.IsExpanded = false;
            _expandedFlyout = null;
        }
    }

    private void InsertNodeBeside(DockNode anchor, DockNode added, DockDropZone zone, double share)
    {
        var orientation = zone is DockDropZone.Left or DockDropZone.Right
            ? DockOrientation.Horizontal
            : DockOrientation.Vertical;
        bool before = zone is DockDropZone.Left or DockDropZone.Top;

        if (anchor.Parent is DockSplit parentSplit && parentSplit.Orientation == orientation)
        {
            int idx = parentSplit.IndexOfChild(anchor);
            if (idx >= 0)
            {
                double oldWeight = anchor.Weight;
                added.Weight = oldWeight * share;
                anchor.Weight = oldWeight * (1.0 - share);
                parentSplit.InsertChildInternal(before ? idx : idx + 1, added);
                return;
            }
        }

        double originalWeight = anchor.Weight;
        var parent = anchor.Parent;
        var owner = anchor.Owner;

        var newSplit = new DockSplit { Orientation = orientation, Weight = originalWeight };
        anchor.Weight = 1.0 - share;
        added.Weight = share;

        if (parent is DockSplit splitParent)
        {
            int idx = splitParent.IndexOfChild(anchor);
            anchor.Parent = null;
            splitParent.SetChildAtInternal(idx, newSplit);
        }
        else if (parent is DockDocumentArea docArea)
        {
            anchor.Parent = null;
            docArea.SetRootInternal(newSplit);
        }
        else if (ReferenceEquals(owner, this))
        {
            anchor.Owner = null;
            SetRootInternal(newSplit);
        }
        else if (owner is DockFloat fl)
        {
            anchor.Owner = null;
            fl.SetRootInternal(newSplit);
        }

        if (before)
        {
            newSplit.InsertChildInternal(0, added);
            newSplit.InsertChildInternal(1, anchor);
        }
        else
        {
            newSplit.InsertChildInternal(0, anchor);
            newSplit.InsertChildInternal(1, added);
        }
    }

    private void InsertNodeAtWorkspaceEdge(DockNode added, DockDropZone edgeZone, double share)
    {
        if (_root is null)
        {
            added.Weight = 1.0;
            SetRootInternal(added);
            return;
        }
        var orientation = edgeZone is DockDropZone.Left or DockDropZone.Right
            ? DockOrientation.Horizontal
            : DockOrientation.Vertical;
        bool before = edgeZone is DockDropZone.Left or DockDropZone.Top;

        if (_root is DockSplit rootSplit && rootSplit.Orientation == orientation)
        {
            double total = rootSplit.TotalWeight();
            double addedWeight = total > 0 ? total * (share / Math.Max(0.05, 1.0 - share)) : share;
            added.Weight = addedWeight;
            rootSplit.InsertChildInternal(before ? 0 : rootSplit.Children.Count, added);
            return;
        }

        var oldRoot = _root;
        oldRoot.Owner = null;
        var split = new DockSplit { Orientation = orientation, Weight = 1.0 };
        added.Weight = share;
        oldRoot.Weight = 1.0 - share;
        if (before)
        {
            split.InsertChildInternal(0, added);
            split.InsertChildInternal(1, oldRoot);
        }
        else
        {
            split.InsertChildInternal(0, oldRoot);
            split.InsertChildInternal(1, added);
        }
        SetRootInternal(split);
    }

    private DockEdge InferEdge(DockGroup? group)
    {
        if (group is null)
        {
            return DockEdge.Left;
        }
        DockNode current = group;
        while (current.Parent is DockSplit split)
        {
            int idx = split.IndexOfChild(current);
            if (split.Orientation == DockOrientation.Horizontal)
            {
                if (idx == 0) return DockEdge.Left;
                if (idx == split.Children.Count - 1) return DockEdge.Right;
            }
            else
            {
                if (idx == 0) return DockEdge.Top;
                if (idx == split.Children.Count - 1) return DockEdge.Bottom;
            }
            current = split;
        }
        return DockEdge.Left;
    }

    private static DockDropZone EdgeToDropZone(DockEdge edge) => edge switch
    {
        DockEdge.Left => DockDropZone.Left,
        DockEdge.Right => DockDropZone.Right,
        DockEdge.Top => DockDropZone.Top,
        _ => DockDropZone.Bottom,
    };

    private static void SyncSubtreeStates(DockNode root)
    {
        foreach (var node in root.SelfAndDescendants())
        {
            if (node is DockGroup g)
            {
                if (g.IsInDocumentArea)
                {
                    g.Kind = DockGroupKind.Document;
                }
                g.SyncPaneStates();
            }
        }
    }

    private static void DetachSubtreePanes(DockNode node)
    {
        foreach (var desc in node.SelfAndDescendants())
        {
            if (desc is DockGroup g)
            {
                g.ClearPanesInternal();
            }
        }
    }

    #endregion
}
