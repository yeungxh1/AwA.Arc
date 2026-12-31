using System;
using System.Collections.Generic;
using System.Globalization;
using System.Runtime.InteropServices;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Platform;
using AwAUI.UI;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Workflow;

/// <summary>
/// Interactive multi-layer workflow graph canvas supporting pan &amp; zoom, coordinate transforms,
/// native <see cref="DrawingSurface"/> vector grid and edge layers with directional arrowheads,
/// animated running edge highlights, live port-to-port connection drafting, node dragging with
/// snap-to-grid, marquee box selection, undo/redo, clipboard operations, and keyboard shortcuts.
/// </summary>
public sealed partial class WorkflowCanvas : Component
{
    private const double DefaultViewportWidth = 800.0;
    private const double DefaultViewportHeight = 500.0;
    private const float DragThresholdPx = 3f;
    private const float PortSnapRadiusScreen = 20f;
    private const float EdgeHitToleranceScreen = 8f;
    private const float EdgeHandleSize = 14f;
    private const float EdgeHandleHalfSize = EdgeHandleSize * 0.5f;
    private static readonly TimeSpan AnimationFrameInterval = TimeSpan.FromMilliseconds(33);

    private readonly Ref<Element> _rootRef = new();
    private readonly Ref<Element> _gridSurfaceRef = new();
    private readonly Ref<Element> _edgeSurfaceRef = new();
    private readonly Ref<Element> _arrowSurfaceRef = new();
    private readonly Ref<Element> _worldLayerRef = new();
    private readonly Dictionary<string, Ref<Element>> _edgeLabelRefs = new(StringComparer.Ordinal);
    private readonly Dictionary<(string EdgeId, EdgeEndpoint End), Ref<Element>> _edgeHandleRefs = new();
    private readonly Dictionary<(string EdgeId, int DotIndex), Ref<Element>> _pulseDotRefs = new();
    private readonly Dictionary<string, Element> _dragNodeElements = new(StringComparer.Ordinal);
    private readonly PathBuilder _labelPathBuilder = new();
    private readonly PathBuilder _edgePathBuilder = new();
    private readonly Dictionary<Color, Action<DrawingSurfacePaintContext>> _pulseDotDelegates = new();
    [ThreadStatic]
    private static List<Point>? t_gridDotBatch;
    [ThreadStatic]
    private static List<LineSegment>? t_gridLineBatch;
    private readonly State<int> _revision = new(0);
    private Action<DrawingSurfacePaintContext>? _paintGridDelegate;
    private Action<DrawingSurfacePaintContext>? _paintEdgesDelegate;
    private Action<DrawingSurfacePaintContext>? _paintArrowsDelegate;
    private int _buildCount;

    internal int BuildCount => _buildCount;
    internal bool IsReconnecting => _mode == InteractionMode.Reconnecting;
    internal bool HasActiveInteraction => _mode != InteractionMode.None;
    internal long ActivePointerId => _activePointerId;
    internal WorkflowDraftConnection? ActiveDraftConnection => _draftConnection;

    private double _zoom = 1.0;
    private double _panX;
    private double _panY;
    private bool? _lockedOverride;
    private WorkflowGraph? _observedGraph;

    // Interaction state
    private InteractionMode _mode = InteractionMode.None;
    private long _activePointerId = -1;
    private WorkflowGraph? _interactionGraph;
    private Point _pointerDownScreen;
    private Point _lastPointerScreen;
    private bool _dragMoved;
    private bool _dragTransactionOpen;
    private readonly Dictionary<string, (double X, double Y)> _dragStartPositions = new(StringComparer.Ordinal);
    private WorkflowDraftConnection? _draftConnection;
    private ReconnectSession? _reconnectSession;
    private Rect? _marqueeScreen;
    private bool _marqueeAdditive;

    // Double-click detection on nodes
    private string? _lastClickNodeId;
    private TimeSpan _lastClickTime;

    // Running-edge animation phase [0, 1)
    private float _flowPhase;
    private IDisposable? _animTimer;
    private DemoViewport? _viewport;

    // ------------------------------------------------------------ Props

    /// <summary>The workflow graph displayed and edited by this canvas.</summary>
    public WorkflowGraph? Graph { get; set; }

    /// <summary>Default edge routing geometry when an edge does not specify its own <see cref="WorkflowEdge.Style"/>.</summary>
    public WorkflowEdgeStyle EdgeStyle { get; set; } = WorkflowEdgeStyle.Bezier;

    /// <summary>Primary flow direction used for implicit ports and <see cref="AutoArrange"/>.</summary>
    public WorkflowLayoutDirection LayoutDirection { get; set; } = WorkflowLayoutDirection.LeftToRight;

    /// <summary>Background grid rendering style.</summary>
    public WorkflowGridStyle GridStyle { get; set; } = WorkflowGridStyle.Dots;

    /// <summary>Spacing of the background grid and snap-to-grid increment in world units.</summary>
    public double GridSize { get; set; } = 20.0;

    /// <summary>When true, dragged nodes and auto-arranged nodes snap to multiples of <see cref="GridSize"/>.</summary>
    public bool SnapToGrid { get; set; }

    /// <summary>Minimum allowed zoom factor (default 0.25).</summary>
    public double MinZoom { get; set; } = 0.25;

    /// <summary>Maximum allowed zoom factor (default 2.5).</summary>
    public double MaxZoom { get; set; } = 2.5;

    /// <summary>Multiplicative zoom increment used by <see cref="ZoomIn"/> and <see cref="ZoomOut"/>.</summary>
    public double ZoomStep { get; set; } = 0.15;

    /// <summary>When true, prevents interactive editing (dragging, connecting, deleting, pasting).</summary>
    public bool IsLocked { get; set; }

    /// <summary>When true (default), allows panning and zooming with pointer and wheel.</summary>
    public bool IsPanZoomEnabled { get; set; } = true;

    /// <summary>When true, displays floating text badges next to named ports on node cards.</summary>
    public bool ShowPortLabels { get; set; }

    /// <summary>When true (default), animates flow indicators along running or <see cref="WorkflowEdge.IsAnimated"/> edges.</summary>
    public bool AnimateRunningEdges { get; set; } = true;

    /// <summary>When true, left-dragging on empty canvas starts marquee selection instead of panning (Shift always toggles).</summary>
    public bool MarqueeOnDrag { get; set; }

    /// <summary>Optional custom content renderer injected inside each <see cref="WorkflowNodeCard"/>.</summary>
    public Func<WorkflowNode, Node?>? NodeContentRenderer { get; set; }

    /// <summary>
    /// Optional custom edge wire/marker renderer invoked during canvas painting (once on the wire pass
    /// behind nodes and once on the marker pass above nodes). Return <c>true</c> to replace the default
    /// rendering for that pass, or <c>false</c> to draw custom decorations (e.g. crow's-foot, cardinality
    /// ticks, diamonds) alongside the built-in wire/arrowhead.
    /// </summary>
    public Func<WorkflowEdgeRenderContext, bool>? EdgeRenderer { get; set; }

    /// <summary>
    /// Optional custom edge midpoint overlay/label renderer positioned in screen coordinates.
    /// Return a <see cref="Node"/> to render a custom badge/label for an edge, or <c>null</c> to fall back
    /// to the default <see cref="WorkflowEdge.Label"/> pill.
    /// </summary>
    public Func<WorkflowEdgeRenderContext, Node?>? EdgeLabelRenderer { get; set; }

    /// <summary>Clipboard instance used by copy/paste/duplicate shortcuts (defaults to <see cref="WorkflowClipboard.Shared"/>).</summary>
    public WorkflowClipboard? Clipboard { get; set; }

    /// <summary>Invoked when a node card is clicked.</summary>
    public Action<WorkflowNode>? OnNodeClick { get; set; }

    /// <summary>Invoked when a node card is double-clicked.</summary>
    public Action<WorkflowNode>? OnNodeDoubleClick { get; set; }

    /// <summary>Invoked when an edge is clicked.</summary>
    public Action<WorkflowEdge>? OnEdgeClick { get; set; }

    /// <summary>Invoked when a new edge is created interactively by dragging between ports.</summary>
    public Action<WorkflowEdge>? OnEdgeConnected { get; set; }

    /// <summary>Invoked when an existing edge is reconnected interactively by dragging one of its endpoint handles.</summary>
    public Action<WorkflowEdge>? OnEdgeReconnected { get; set; }

    /// <summary>Invoked when node or edge selection changes.</summary>
    public Action<IReadOnlyList<WorkflowNode>, IReadOnlyList<WorkflowEdge>>? OnSelectionChanged { get; set; }

    /// <summary>Invoked whenever zoom or pan changes.</summary>
    public Action<double, Point>? OnViewportChanged { get; set; }

    /// <summary>Optional extra child overlay nodes (for example <see cref="WorkflowMinimap"/> or <see cref="WorkflowZoomControls"/>).</summary>
    public NodeList? Overlay { get; set; }

    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    // ------------------------------------------------------------ Public live state & events

    /// <summary>Raised whenever the canvas graph, selection, viewport, or lock state changes (observed by minimap and zoom controls).</summary>
    public event Action? SceneChanged;

    /// <summary>Current zoom factor, clamped within [<see cref="MinZoom"/>, <see cref="MaxZoom"/>].</summary>
    public double Zoom => _zoom;

    /// <summary>Current horizontal screen translation of world origin (0, 0).</summary>
    public double PanX => _panX;

    /// <summary>Current vertical screen translation of world origin (0, 0).</summary>
    public double PanY => _panY;

    /// <summary>Current screen offset of world origin as a <see cref="Point"/>.</summary>
    public Point Offset => new((float)_panX, (float)_panY);

    /// <summary>Effective interactive lock state (combines <see cref="IsLocked"/> prop and <see cref="ToggleLock"/>).</summary>
    public bool EffectiveLocked => _lockedOverride ?? IsLocked;

    /// <summary>Current viewport size in logical screen pixels (falls back to 800x500 before first layout).</summary>
    public Size ViewportSize
    {
        get
        {
            if (_rootRef.Current is { } el)
            {
                var r = el.BoundingRect;
                if (!r.IsFinite || r.Width <= 0f || r.Height <= 0f) r = el.GetBoundingClientRect();
                if (r.IsFinite && r.Width > 0f && r.Height > 0f)
                {
                    return new Size(r.Width, r.Height);
                }
            }
            return new Size((float)DefaultViewportWidth, (float)DefaultViewportHeight);
        }
    }

    // ------------------------------------------------------------ Coordinate transforms

    /// <summary>Converts a point in world/graph coordinates to local screen pixels inside the canvas viewport.</summary>
    public Point WorldToScreen(Point world)
        => new((float)(world.X * _zoom + _panX), (float)(world.Y * _zoom + _panY));

    /// <summary>Converts a point in local canvas screen pixels to world/graph coordinates.</summary>
    public Point ScreenToWorld(Point screen)
    {
        double z = _zoom > 1e-6 ? _zoom : 1.0;
        return new Point((float)((screen.X - _panX) / z), (float)((screen.Y - _panY) / z));
    }

    /// <summary>Returns the currently visible world-space rectangle.</summary>
    public Rect GetVisibleWorldRect()
    {
        var vp = ViewportSize;
        double z = _zoom > 1e-6 ? _zoom : 1.0;
        return new Rect(
            (float)(-_panX / z),
            (float)(-_panY / z),
            (float)(vp.Width / z),
            (float)(vp.Height / z));
    }

    // ------------------------------------------------------------ Programmatic view & editing API

    /// <summary>Sets zoom clamped to [<see cref="MinZoom"/>, <see cref="MaxZoom"/>], keeping <paramref name="screenAnchor"/> fixed.</summary>
    public void SetZoom(double zoom, Point? screenAnchor = null)
    {
        double minZ = Math.Max(0.05, MinZoom);
        double maxZ = Math.Max(minZ, MaxZoom);
        double clamped = Math.Clamp(double.IsFinite(zoom) ? zoom : 1.0, minZ, maxZ);
        if (Math.Abs(clamped - _zoom) < 1e-6)
        {
            return;
        }

        var vp = ViewportSize;
        double ax = screenAnchor?.X ?? vp.Width * 0.5;
        double ay = screenAnchor?.Y ?? vp.Height * 0.5;
        double oldZ = _zoom > 1e-6 ? _zoom : 1.0;
        double worldX = (ax - _panX) / oldZ;
        double worldY = (ay - _panY) / oldZ;

        _zoom = clamped;
        _panX = ax - worldX * clamped;
        _panY = ay - worldY * clamped;
        NotifyViewportChanged();
    }

    /// <summary>Zooms in by one <see cref="ZoomStep"/> around <paramref name="screenAnchor"/> (defaults to viewport center).</summary>
    public void ZoomIn(Point? screenAnchor = null)
    {
        double factor = 1.0 + Math.Clamp(ZoomStep, 0.05, 1.0);
        SetZoom(_zoom * factor, screenAnchor);
    }

    /// <summary>Zooms out by one <see cref="ZoomStep"/> around <paramref name="screenAnchor"/> (defaults to viewport center).</summary>
    public void ZoomOut(Point? screenAnchor = null)
    {
        double factor = 1.0 + Math.Clamp(ZoomStep, 0.05, 1.0);
        SetZoom(_zoom / factor, screenAnchor);
    }

    /// <summary>Resets zoom to 100% around viewport center.</summary>
    public void ResetZoom() => SetZoom(1.0);

    /// <summary>Sets the screen pan translation directly.</summary>
    public void SetPan(double panX, double panY)
    {
        if (!double.IsFinite(panX) || !double.IsFinite(panY)) return;
        if (Math.Abs(panX - _panX) < 1e-6 && Math.Abs(panY - _panY) < 1e-6) return;
        _panX = panX;
        _panY = panY;
        NotifyViewportChanged();
    }

    /// <summary>Pans the canvas by a screen pixel delta.</summary>
    public void PanBy(double deltaX, double deltaY) => SetPan(_panX + deltaX, _panY + deltaY);

    /// <summary>Centers the viewport on a world coordinate without changing zoom.</summary>
    public void CenterOn(Point worldPoint)
    {
        var vp = ViewportSize;
        SetPan(vp.Width * 0.5 - worldPoint.X * _zoom, vp.Height * 0.5 - worldPoint.Y * _zoom);
    }

    /// <summary>Centers the viewport on the node with the given <paramref name="nodeId"/>.</summary>
    public bool CenterOnNode(string nodeId)
    {
        if (Graph?.FindNode(nodeId) is not { } node) return false;
        CenterOn(node.Center);
        return true;
    }

    /// <summary>Centers the viewport on <paramref name="node"/>.</summary>
    public void CenterOnNode(WorkflowNode node)
    {
        ArgumentNullException.ThrowIfNull(node);
        CenterOn(node.Center);
    }

    /// <summary>Zooms and pans so all nodes in <see cref="Graph"/> fit comfortably inside the viewport.</summary>
    public void FitToView(double padding = 48.0)
    {
        var graph = Graph;
        if (graph is null || graph.Nodes.Count == 0)
        {
            _zoom = 1.0;
            _panX = 0.0;
            _panY = 0.0;
            NotifyViewportChanged();
            return;
        }

        var bounds = graph.GetBoundingBox();
        if (bounds.IsEmpty) return;

        var vp = ViewportSize;
        double pad = Math.Max(0.0, padding);
        double availW = Math.Max(32.0, vp.Width - pad * 2.0);
        double availH = Math.Max(32.0, vp.Height - pad * 2.0);

        double minZ = Math.Max(0.05, MinZoom);
        double maxZ = Math.Max(minZ, MaxZoom);
        double targetZoom = Math.Clamp(Math.Min(availW / bounds.Width, availH / bounds.Height), minZ, maxZ);

        double cx = bounds.X + bounds.Width * 0.5;
        double cy = bounds.Y + bounds.Height * 0.5;
        _zoom = targetZoom;
        _panX = vp.Width * 0.5 - cx * targetZoom;
        _panY = vp.Height * 0.5 - cy * targetZoom;
        NotifyViewportChanged();
    }

    /// <summary>Runs <see cref="WorkflowAutoLayout.Apply"/> using current canvas settings.</summary>
    public WorkflowAutoLayoutResult? AutoArrange(WorkflowAutoLayoutOptions? options = null)
    {
        var graph = Graph;
        if (graph is null || EffectiveLocked) return null;
        options ??= new WorkflowAutoLayoutOptions
        {
            Direction = LayoutDirection,
            SnapToGrid = SnapToGrid,
            GridSize = GridSize,
            RespectLockedNodes = true,
        };
        var result = WorkflowAutoLayout.Apply(graph, options, recordHistory: true);
        BumpScene();
        return result;
    }

    /// <summary>Undoes the last graph edit.</summary>
    public bool Undo()
    {
        if (Graph is not { } g || EffectiveLocked) return false;
        bool ok = g.History.Undo();
        if (ok) BumpScene();
        return ok;
    }

    /// <summary>Redoes the last undone graph edit.</summary>
    public bool Redo()
    {
        if (Graph is not { } g || EffectiveLocked) return false;
        bool ok = g.History.Redo();
        if (ok) BumpScene();
        return ok;
    }

    /// <summary>Toggles interactive editing lock state.</summary>
    public void ToggleLock()
    {
        _lockedOverride = !EffectiveLocked;
        if (EffectiveLocked && IsEditingMode(_mode))
        {
            CancelActiveInteraction(triggerSceneBump: false);
        }
        BumpScene();
    }

    /// <summary>Explicitly sets the interactive lock override.</summary>
    public void SetLocked(bool locked)
    {
        if (EffectiveLocked == locked) return;
        _lockedOverride = locked;
        if (locked && IsEditingMode(_mode))
        {
            CancelActiveInteraction(triggerSceneBump: false);
        }
        BumpScene();
    }

    /// <summary>Copies selected nodes to the active clipboard.</summary>
    public bool CopySelection()
    {
        if (Graph is not { } g) return false;
        var clip = Clipboard ?? WorkflowClipboard.Shared;
        var data = clip.CopySelection(g);
        return !data.IsEmpty;
    }

    /// <summary>Pastes nodes from the active clipboard into the graph.</summary>
    public int PasteSelection(double offsetX = 32, double offsetY = 32)
    {
        if (Graph is not { } g || EffectiveLocked) return 0;
        var clip = Clipboard ?? WorkflowClipboard.Shared;
        var pasted = clip.Paste(g, offsetX, offsetY);
        if (pasted.Count > 0) BumpScene();
        return pasted.Count;
    }

    /// <summary>Duplicates currently selected nodes in place.</summary>
    public int DuplicateSelection(double offsetX = 32, double offsetY = 32)
    {
        if (Graph is not { } g || EffectiveLocked) return 0;
        var dup = g.DuplicateSelection(offsetX, offsetY);
        if (dup.Count > 0) BumpScene();
        return dup.Count;
    }

    /// <summary>Deletes selected unlocked nodes and selected edges.</summary>
    public int DeleteSelection()
    {
        if (Graph is not { } g || EffectiveLocked) return 0;
        int removed = g.DeleteSelection();
        if (removed > 0) BumpScene();
        return removed;
    }

    // ------------------------------------------------------------ Lifecycle

    protected override void OnMount()
    {
        AttachGraph(Graph);
        UpdateAnimationLoop();
    }

    protected override void OnUnmount()
    {
        StopAnimationLoop();
        if (_mode != InteractionMode.None)
        {
            CancelActiveInteraction(triggerSceneBump: false);
        }
        ClearDragNodeOverrides();
        _edgeLabelRefs.Clear();
        _edgeHandleRefs.Clear();
        _pulseDotRefs.Clear();
        AttachGraph(null);
    }

    private void AttachGraph(WorkflowGraph? graph)
    {
        if (ReferenceEquals(_observedGraph, graph)) return;
        if (_mode != InteractionMode.None)
        {
            CancelActiveInteraction(triggerSceneBump: false);
        }
        if (_observedGraph is not null)
        {
            _observedGraph.Changed -= OnGraphChanged;
            _observedGraph.SelectionChanged -= OnGraphSelectionChanged;
            _observedGraph.History.Changed -= OnGraphChanged;
        }
        _observedGraph = graph;
        if (_observedGraph is not null)
        {
            _observedGraph.Changed += OnGraphChanged;
            _observedGraph.SelectionChanged += OnGraphSelectionChanged;
            _observedGraph.History.Changed += OnGraphChanged;
        }
    }

    private void OnGraphChanged()
    {
        UpdateAnimationLoop();
        BumpScene();
    }

    private void OnGraphSelectionChanged()
    {
        if (Graph is { } g)
        {
            OnSelectionChanged?.Invoke(g.SelectedNodes, g.SelectedEdges);
        }
        BumpScene();
    }

    private void NotifyViewportChanged()
    {
        ApplyViewportImperatively();
        OnViewportChanged?.Invoke(_zoom, Offset);
        SceneChanged?.Invoke();
    }

    private void ApplyViewportImperatively()
    {
        if (_worldLayerRef.Current is { IsAttached: true } worldEl)
        {
            worldEl.SetStyleOverride(
                "transform",
                string.Format(
                    CultureInfo.InvariantCulture,
                    "translate({0:0.##}px, {1:0.##}px) scale({2:0.####})",
                    _panX,
                    _panY,
                    _zoom));
        }
        _rootRef.Current?.SetAttributeOverride("data-zoom", _zoom.ToString("0.##", CultureInfo.InvariantCulture));
        UpdateEdgeLabelPositionsImperatively();
        UpdateEdgeHandlePositionsImperatively();
        UpdatePulseDotPositionsImperatively(invalidatePaint: true);
        InvalidateGridLayer();
        InvalidateEdgeLayer();
    }

    private void InvalidateGridLayer()
    {
        if (_gridSurfaceRef.Current is DrawingSurfaceElement surface)
        {
            surface.InvalidatePaint();
        }
    }

    private void InvalidateEdgeLayer()
    {
        if (_edgeSurfaceRef.Current is DrawingSurfaceElement surface)
        {
            surface.InvalidatePaint();
        }
        if (_arrowSurfaceRef.Current is DrawingSurfaceElement arrowSurface)
        {
            arrowSurface.InvalidatePaint();
        }
    }

    private void UpdateEdgeLabelPositionsImperatively()
    {
        if (_edgeLabelRefs.Count == 0 || Graph is not { } graph) return;
        var defaultEdgeStyle = EdgeStyle;
        var layoutDir = LayoutDirection;
        float scale = (float)_zoom;
        for (int i = 0; i < graph.Edges.Count; i++)
        {
            var edge = graph.Edges[i];
            if (EdgeLabelRenderer is null && string.IsNullOrWhiteSpace(edge.Label)) continue;
            if (!_edgeLabelRefs.TryGetValue(edge.Id, out var r) || r.Current is not { IsAttached: true } el) continue;
            if (!graph.TryGetNode(edge.SourceNodeId, out var src) || !graph.TryGetNode(edge.TargetNodeId, out var tgt)) continue;

            var startScreen = WorldToScreen(src.GetPortWorldPosition(edge.SourcePortId, WorkflowPortDirection.Output, layoutDir));
            var endScreen = WorldToScreen(tgt.GetPortWorldPosition(edge.TargetPortId, WorkflowPortDirection.Input, layoutDir));
            var startSide = src.GetPortSide(edge.SourcePortId, WorkflowPortDirection.Output, layoutDir);
            var endSide = tgt.GetPortSide(edge.TargetPortId, WorkflowPortDirection.Input, layoutDir);
            var style = edge.Style ?? defaultEdgeStyle;
            WorkflowEdgeGeometry.BuildPath(_labelPathBuilder, startScreen, startSide, endScreen, endSide, style, scale, out var mid, out _);

            el.SetStyleOverrides(
            [
                new("left", FormattableString.Invariant($"{mid.X:0.##}px")),
                new("top", FormattableString.Invariant($"{mid.Y:0.##}px")),
            ]);
        }
    }

    private void ClearEdgeLabelOverrides()
    {
        foreach (var r in _edgeLabelRefs.Values)
        {
            if (r.Current is { IsAttached: true } el)
            {
                el.SetStyleOverride("left", null);
                el.SetStyleOverride("top", null);
            }
        }
    }

    private void UpdateEdgeHandlePositionsImperatively()
    {
        if (_edgeHandleRefs.Count == 0 || Graph is not { } graph) return;
        var layoutDir = LayoutDirection;
        for (int i = 0; i < graph.Edges.Count; i++)
        {
            var edge = graph.Edges[i];
            if (!edge.IsSelected) continue;
            if (!graph.TryGetNode(edge.SourceNodeId, out var src) || !graph.TryGetNode(edge.TargetNodeId, out var tgt))
            {
                continue;
            }

            if (_edgeHandleRefs.TryGetValue((edge.Id, EdgeEndpoint.Source), out var srcRef)
                && srcRef.Current is { IsAttached: true } srcEl)
            {
                var pt = WorldToScreen(src.GetPortWorldPosition(edge.SourcePortId, WorkflowPortDirection.Output, layoutDir));
                srcEl.SetStyleOverrides(
                [
                    new("left", FormattableString.Invariant($"{pt.X - EdgeHandleHalfSize:0.##}px")),
                    new("top", FormattableString.Invariant($"{pt.Y - EdgeHandleHalfSize:0.##}px")),
                ]);
            }

            if (_edgeHandleRefs.TryGetValue((edge.Id, EdgeEndpoint.Target), out var tgtRef)
                && tgtRef.Current is { IsAttached: true } tgtEl)
            {
                var pt = WorldToScreen(tgt.GetPortWorldPosition(edge.TargetPortId, WorkflowPortDirection.Input, layoutDir));
                tgtEl.SetStyleOverrides(
                [
                    new("left", FormattableString.Invariant($"{pt.X - EdgeHandleHalfSize:0.##}px")),
                    new("top", FormattableString.Invariant($"{pt.Y - EdgeHandleHalfSize:0.##}px")),
                ]);
            }
        }
    }

    private void ClearEdgeHandleOverrides()
    {
        foreach (var r in _edgeHandleRefs.Values)
        {
            if (r.Current is { IsAttached: true } el)
            {
                el.SetStyleOverride("left", null);
                el.SetStyleOverride("top", null);
            }
        }
    }

    private Ref<Element> GetEdgeHandleRef(string edgeId, EdgeEndpoint end)
    {
        var key = (edgeId, end);
        if (!_edgeHandleRefs.TryGetValue(key, out var r))
        {
            r = new Ref<Element>();
            _edgeHandleRefs[key] = r;
        }
        return r;
    }

    private void CollectDragNodeElements()
    {
        _dragNodeElements.Clear();
        if (_worldLayerRef.Current is not { IsAttached: true } worldEl) return;
        for (int i = 0; i < worldEl.Children.Count; i++)
        {
            var child = worldEl.Children[i];
            string? id = child.GetAttribute("data-node-id");
            if (id is not null && _dragStartPositions.ContainsKey(id))
            {
                _dragNodeElements[id] = child;
            }
        }
    }

    private void ClearDragNodeOverrides()
    {
        foreach (var el in _dragNodeElements.Values)
        {
            el.SetStyleOverride("left", null);
            el.SetStyleOverride("top", null);
        }
        _dragNodeElements.Clear();
    }

    private Ref<Element> GetEdgeLabelRef(string edgeId)
    {
        if (!_edgeLabelRefs.TryGetValue(edgeId, out var r))
        {
            r = new Ref<Element>();
            _edgeLabelRefs[edgeId] = r;
        }
        return r;
    }

    private Ref<Element> GetPulseDotRef(string edgeId, int dotIndex)
    {
        var key = (edgeId, dotIndex);
        if (!_pulseDotRefs.TryGetValue(key, out var r))
        {
            r = new Ref<Element>();
            _pulseDotRefs[key] = r;
        }
        return r;
    }

    private Action<DrawingSurfacePaintContext> GetPulseDotDrawDelegate(Color wireColor)
    {
        if (!_pulseDotDelegates.TryGetValue(wireColor, out var del))
        {
            del = ctx =>
            {
                var tokens = ArcThemeManager.PeekTokens();
                float scale = (float)Math.Clamp(_zoom, 0.25, 3.0);
                var center = new Point(7f, 7f);
                ctx.DrawingContext.FillCircle(center, Math.Clamp(3.5f * scale, 2.2f, 6f), tokens.AccentForeground);
                ctx.DrawingContext.FillCircle(center, Math.Clamp(2.4f * scale, 1.6f, 4.5f), wireColor);
            };
            _pulseDotDelegates[wireColor] = del;
        }
        return del;
    }

    private void UpdatePulseDotPositionsImperatively(bool invalidatePaint = false)
    {
        if (_pulseDotRefs.Count == 0 || Graph is not { } graph) return;
        var defaultStyle = EdgeStyle;
        var layoutDir = LayoutDirection;
        float scale = (float)Math.Clamp(_zoom, 0.25, 3.0);
        float phase = _flowPhase;

        for (int i = 0; i < graph.Edges.Count; i++)
        {
            var edge = graph.Edges[i];
            if (!graph.TryGetNode(edge.SourceNodeId, out var src) || !graph.TryGetNode(edge.TargetNodeId, out var tgt))
            {
                continue;
            }
            var effectiveState = ResolveEdgeState(edge, src, tgt);
            bool isRunning = !edge.IsSelected && (effectiveState == WorkflowNodeState.Running || edge.IsAnimated);
            if (!isRunning) continue;

            var startPt = WorldToScreen(src.GetPortWorldPosition(edge.SourcePortId, WorkflowPortDirection.Output, layoutDir));
            var endPt = WorldToScreen(tgt.GetPortWorldPosition(edge.TargetPortId, WorkflowPortDirection.Input, layoutDir));
            var startSide = src.GetPortSide(edge.SourcePortId, WorkflowPortDirection.Output, layoutDir);
            var endSide = tgt.GetPortSide(edge.TargetPortId, WorkflowPortDirection.Input, layoutDir);
            var style = edge.Style ?? defaultStyle;

            for (int k = 0; k < 2; k++)
            {
                if (_pulseDotRefs.TryGetValue((edge.Id, k), out var dotRef) && dotRef.Current is { IsAttached: true } el)
                {
                    float t = (phase + k * 0.5f) % 1f;
                    var pulsePt = WorkflowEdgeGeometry.SampleAt(startPt, startSide, endPt, endSide, style, scale, t);
                    var visual = new VisualProps
                    {
                        TranslateX = pulsePt.X - 7f,
                        TranslateY = pulsePt.Y - 7f,
                    };
                    el.SetVisualOverride(in visual);
                    if (invalidatePaint && el is DrawingSurfaceElement dse)
                    {
                        dse.InvalidatePaint();
                    }
                }
            }
        }
    }

    private void SetInteractionCursor(string? cursor)
        => _rootRef.Current?.SetStyleOverride("cursor", cursor);

    private void BumpScene()
    {
        if (IsMounted)
        {
            _revision.Value = _revision.Peek() + 1;
        }
        SceneChanged?.Invoke();
    }

    private bool HasAnimatedEdges()
    {
        if (!AnimateRunningEdges || Graph is not { } g) return false;
        for (int i = 0; i < g.Edges.Count; i++)
        {
            var e = g.Edges[i];
            if (e.IsAnimated || e.State == WorkflowNodeState.Running)
            {
                return true;
            }
            if (g.TryGetNode(e.SourceNodeId, out var src) && src.State == WorkflowNodeState.Running)
            {
                return true;
            }
        }
        return false;
    }

    private void UpdateAnimationLoop()
    {
        if (!IsMounted)
        {
            StopAnimationLoop();
            return;
        }
        bool shouldRun = HasAnimatedEdges() && ArcThemeManager.Peek().MotionLevel != ArcMotionLevel.Off;
        if (!shouldRun)
        {
            StopAnimationLoop();
            return;
        }
        if (_animTimer is not null || Root?.Clock is not { } clock) return;

        void ScheduleNext() => _animTimer = clock.Schedule(AnimationFrameInterval, OnTick);

        void OnTick()
        {
            _animTimer = null;
            if (!IsMounted || !HasAnimatedEdges()) return;
            if (DemoViewport.Enabled && (_viewport ??= new(_rootRef, UpdateAnimationLoop)).WaitIfHidden(Root))
                return;

            _flowPhase = (_flowPhase + 0.025f) % 1f;
            UpdatePulseDotPositionsImperatively();
            ScheduleNext();
        }

        ScheduleNext();
    }

    private void StopAnimationLoop()
    {
        _viewport?.Cancel();
        _animTimer?.Dispose();
        _animTimer = null;
    }

    // ------------------------------------------------------------ Build

    protected override Node Build()
    {
        _buildCount++;
        // Keep graph subscription in sync when Graph prop changes across renders
        var graph = Graph;
        UseEffect(() =>
        {
            AttachGraph(graph);
            UpdateAnimationLoop();
            return null;
        }, graph, AnimateRunningEdges);

        int rev = _revision.Value;
        var tokens = ArcThemeManager.Tokens;
        bool locked = EffectiveLocked;
        if (_mode != InteractionMode.None
            && ((_interactionGraph is not null && !ReferenceEquals(_interactionGraph, graph))
                || (locked && IsEditingMode(_mode))))
        {
            CancelActiveInteraction(triggerSceneBump: false);
        }
        ClearEdgeLabelOverrides();
        ClearEdgeHandleOverrides();
        int graphVer = graph?.Version ?? 0;

        double zoom = _zoom;
        double panX = _panX;
        double panY = _panY;
        var gridStyle = GridStyle;
        double gridSize = GridSize > 2 ? GridSize : 20.0;
        var defaultEdgeStyle = EdgeStyle;
        var layoutDir = LayoutDirection;
        var draft = _draftConnection;
        var reconnect = _reconnectSession;
        var marquee = _marqueeScreen;

        int gridPaintVersion = HashCode.Combine(rev, tokens.IsDark, gridStyle, gridSize, zoom, panX, panY);
        int edgePaintVersion = HashCode.Combine(rev, graphVer, tokens.IsDark, defaultEdgeStyle, layoutDir, draft, marquee, reconnect?.EdgeId);

        _paintGridDelegate ??= ctx => DrawGrid(
            ctx.DrawingContext,
            ctx.ContentBox,
            ArcThemeManager.PeekTokens(),
            GridStyle,
            GridSize > 2 ? GridSize : 20.0,
            _zoom,
            _panX,
            _panY);

        _paintEdgesDelegate ??= ctx => DrawEdgesAndOverlays(
            ctx.DrawingContext,
            ctx.ContentBox,
            Graph,
            ArcThemeManager.PeekTokens(),
            EdgeStyle,
            LayoutDirection,
            _zoom,
            _panX,
            _panY,
            _draftConnection,
            _marqueeScreen,
            _edgePathBuilder,
            drawWires: true,
            drawArrowsAndOverlays: false,
            edgeRenderer: EdgeRenderer,
            reconnectingEdgeId: _reconnectSession?.EdgeId,
            draftStyle: _reconnectSession?.EdgeStyle ?? EdgeStyle);

        _paintArrowsDelegate ??= ctx => DrawEdgesAndOverlays(
            ctx.DrawingContext,
            ctx.ContentBox,
            Graph,
            ArcThemeManager.PeekTokens(),
            EdgeStyle,
            LayoutDirection,
            _zoom,
            _panX,
            _panY,
            _draftConnection,
            _marqueeScreen,
            _edgePathBuilder,
            drawWires: false,
            drawArrowsAndOverlays: true,
            edgeRenderer: EdgeRenderer,
            reconnectingEdgeId: _reconnectSession?.EdgeId,
            draftStyle: _reconnectSession?.EdgeStyle ?? EdgeStyle);

        // Layer 1: Background Grid DrawingSurface (retained, zero-rebuild repaint on pan/zoom)
        var gridLayer = new DrawingSurface(_paintGridDelegate)
        {
            Ref = _gridSurfaceRef,
            Class = "pointer-events-none absolute inset-0 w-full h-full",
            PaintVersion = gridPaintVersion,
        };

        // Layer 2: Edge wires + halos (never invalidated during idle pulse animation)
        var edgeLayer = new DrawingSurface(_paintEdgesDelegate)
        {
            Ref = _edgeSurfaceRef,
            Class = "pointer-events-none absolute inset-0 w-full h-full",
            PaintVersion = edgePaintVersion,
        };

        // Layer 2c: Arrowheads + Draft Wire + Marquee Box (sits above pulse dots so dots pass under arrowheads)
        var arrowLayer = new DrawingSurface(_paintArrowsDelegate)
        {
            Ref = _arrowSurfaceRef,
            Class = "pointer-events-none absolute inset-0 w-full h-full",
            PaintVersion = edgePaintVersion,
        };

        // Layer 3: Transformed world layer containing interactive WorkflowNodeCard elements
        var worldChildren = new NodeList(graph is not null ? graph.Nodes.Count : 0);
        if (graph is not null)
        {
            for (int i = 0; i < graph.Nodes.Count; i++)
            {
                var node = graph.Nodes[i];
                string? highlightPortId = draft is { HoverTargetNodeId: { } hnid } && string.Equals(hnid, node.Id, StringComparison.Ordinal)
                    ? draft.Value.HoverTargetPortId
                    : null;

                worldChildren.Add(new WorkflowNodeCard
                {
                    Key = node.Id,
                    Node = node,
                    GraphVersion = graphVer,
                    IsSelected = node.IsSelected,
                    IsCanvasLocked = locked,
                    ShowPortLabels = ShowPortLabels,
                    HighlightedPortId = highlightPortId,
                    HighlightedPortValid = draft is { IsTargetValid: true },
                    ContentRenderer = NodeContentRenderer,
                    OnNodePointerDown = HandleNodePointerDown,
                    OnNodeClick = HandleNodeClick,
                    OnPortPointerDown = HandlePortPointerDown,
                });
            }
        }

        var worldLayer = new Div
        {
            Ref = _worldLayerRef,
            Class = "absolute left-0 top-0 pointer-events-none",
            Style = string.Format(
                CultureInfo.InvariantCulture,
                "transform-origin: 0 0; transform: translate({0:0.##}px, {1:0.##}px) scale({2:0.####});",
                panX,
                panY,
                zoom),
            Children = worldChildren,
        };

        // Layer 4: Edge labels positioned in screen coordinates for crisp typography
        var labelChildren = new NodeList();
        if (graph is not null)
        {
            var pb = new PathBuilder();
            float scale = (float)Math.Clamp(zoom, 0.25, 3.0);
            float baseWidth = Math.Clamp(1.6f * scale, 1.1f, 3.5f);
            float activeWidth = Math.Clamp(2.2f * scale, 1.5f, 4.5f);
            var customLabelRenderer = EdgeLabelRenderer;

            for (int i = 0; i < graph.Edges.Count; i++)
            {
                var edge = graph.Edges[i];
                if (customLabelRenderer is null && string.IsNullOrWhiteSpace(edge.Label)) continue;
                if (!graph.TryGetNode(edge.SourceNodeId, out var src) || !graph.TryGetNode(edge.TargetNodeId, out var tgt))
                {
                    continue;
                }
                var startScreen = WorldToScreen(src.GetPortWorldPosition(edge.SourcePortId, WorkflowPortDirection.Output, layoutDir));
                var endScreen = WorldToScreen(tgt.GetPortWorldPosition(edge.TargetPortId, WorkflowPortDirection.Input, layoutDir));
                var startSide = src.GetPortSide(edge.SourcePortId, WorkflowPortDirection.Output, layoutDir);
                var endSide = tgt.GetPortSide(edge.TargetPortId, WorkflowPortDirection.Input, layoutDir);
                var style = edge.Style ?? defaultEdgeStyle;
                var edgePath = WorkflowEdgeGeometry.BuildPath(pb, startScreen, startSide, endScreen, endSide, style, scale, out var mid, out var endDir);

                Node? customLabel = null;
                if (customLabelRenderer is not null)
                {
                    var effectiveState = ResolveEdgeState(edge, src, tgt);
                    bool isRunning = effectiveState == WorkflowNodeState.Running || edge.IsAnimated;
                    bool isSkipped = effectiveState == WorkflowNodeState.Skipped;
                    Color wireColor = ResolveEdgeColor(edge, effectiveState, tokens);
                    customLabel = customLabelRenderer(new WorkflowEdgeRenderContext
                    {
                        Edge = edge,
                        SourceNode = src,
                        TargetNode = tgt,
                        Start = startScreen,
                        End = endScreen,
                        Midpoint = mid,
                        StartSide = startSide,
                        EndSide = endSide,
                        EndTangent = endDir,
                        EdgeStyle = style,
                        EffectiveState = effectiveState,
                        Color = wireColor,
                        StrokeWidth = (edge.IsSelected || isRunning) ? activeWidth : baseWidth,
                        Scale = scale,
                        IsSelected = edge.IsSelected,
                        IsRunning = isRunning,
                        IsSkipped = isSkipped,
                        Path = edgePath,
                    });
                }

                if (customLabel is not null)
                {
                    bool isReconnectingLabel = reconnect is { } rl && string.Equals(rl.EdgeId, edge.Id, StringComparison.Ordinal);
                    var customWrap = new Div
                    {
                        Key = "edge-lbl-" + edge.Id,
                        Ref = GetEdgeLabelRef(edge.Id),
                        Class = WorkflowParts.Cn(
                            "pointer-events-none absolute -translate-x-1/2 -translate-y-1/2",
                            isReconnectingLabel ? "opacity-40" : null),
                        Style = string.Format(CultureInfo.InvariantCulture, "left: {0:0.##}px; top: {1:0.##}px;", mid.X, mid.Y),
                        Children = [customLabel],
                    };
                    customWrap.Attributes["data-slot"] = "arc-workflow-edge-label";
                    customWrap.Attributes["data-edge-id"] = edge.Id;
                    labelChildren.Add(customWrap);
                    continue;
                }

                if (string.IsNullOrWhiteSpace(edge.Label)) continue;

                bool isReconnectingDefaultLabel = reconnect is { } rdl && string.Equals(rdl.EdgeId, edge.Id, StringComparison.Ordinal);
                var labelDiv = new Div
                {
                    Key = "edge-lbl-" + edge.Id,
                    Ref = GetEdgeLabelRef(edge.Id),
                    Class = WorkflowParts.Cn(
                        "pointer-events-none absolute -translate-x-1/2 -translate-y-1/2 rounded-pill border px-2 py-0.5 text-[10px] font-medium whitespace-nowrap shadow-resting",
                        edge.IsSelected
                            ? "border-accent bg-accent-subtle text-accent"
                            : "border-border bg-surface-raised/95 text-secondary",
                        isReconnectingDefaultLabel ? "opacity-40" : null),
                    Style = string.Format(CultureInfo.InvariantCulture, "left: {0:0.##}px; top: {1:0.##}px;", mid.X, mid.Y),
                    Children = [new UIText(edge.Label)],
                };
                labelDiv.Attributes["data-slot"] = "arc-workflow-edge-label";
                labelDiv.Attributes["data-edge-id"] = edge.Id;
                labelChildren.Add(labelDiv);
            }
        }

        // Layer 5: Interactive draggable endpoint handles for selected edges (screen coordinates, above node cards)
        var handleChildren = new NodeList();
        if (!locked && graph is not null)
        {
            for (int i = 0; i < graph.Edges.Count; i++)
            {
                var edge = graph.Edges[i];
                if (!edge.IsSelected) continue;
                if (!graph.TryGetNode(edge.SourceNodeId, out var src) || !graph.TryGetNode(edge.TargetNodeId, out var tgt))
                {
                    continue;
                }

                bool isReconnectingThisEdge = reconnect is { } rc && string.Equals(rc.EdgeId, edge.Id, StringComparison.Ordinal);
                bool isDraggingSource = isReconnectingThisEdge && reconnect!.Value.DraggedEnd == EdgeEndpoint.Source;
                bool isDraggingTarget = isReconnectingThisEdge && reconnect!.Value.DraggedEnd == EdgeEndpoint.Target;

                var startScreen = WorldToScreen(src.GetPortWorldPosition(edge.SourcePortId, WorkflowPortDirection.Output, layoutDir));
                var endScreen = WorldToScreen(tgt.GetPortWorldPosition(edge.TargetPortId, WorkflowPortDirection.Input, layoutDir));

                handleChildren.Add(BuildEdgeEndpointHandle(edge, EdgeEndpoint.Source, startScreen, isDraggingSource, isReconnectingThisEdge));
                handleChildren.Add(BuildEdgeEndpointHandle(edge, EdgeEndpoint.Target, endScreen, isDraggingTarget, isReconnectingThisEdge));
            }
        }

        // Layer 2b: Compositor-driven animated pulse dots on running edges (zero DrawingSurface repaint per tick)
        var pulseDotNodes = new NodeList();
        if (AnimateRunningEdges && graph is not null)
        {
            int dotPaintVer = HashCode.Combine(tokens.IsDark, (float)Math.Clamp(zoom, 0.25, 3.0));
            for (int i = 0; i < graph.Edges.Count; i++)
            {
                var edge = graph.Edges[i];
                if (edge.IsSelected) continue;
                if (!graph.TryGetNode(edge.SourceNodeId, out var src) || !graph.TryGetNode(edge.TargetNodeId, out var tgt))
                {
                    continue;
                }
                var effectiveState = ResolveEdgeState(edge, src, tgt);
                if (effectiveState != WorkflowNodeState.Running && !edge.IsAnimated) continue;

                Color wireColor = effectiveState switch
                {
                    WorkflowNodeState.Running => tokens.Accent,
                    WorkflowNodeState.Succeeded => tokens.Success,
                    WorkflowNodeState.Failed => tokens.Danger,
                    WorkflowNodeState.Warning => tokens.Warning,
                    WorkflowNodeState.Skipped => WorkflowParts.WithAlpha(tokens.TextMuted, 0.55f),
                    _ => tokens.BorderStrong,
                };
                var drawDot = GetPulseDotDrawDelegate(wireColor);
                for (int k = 0; k < 2; k++)
                {
                    pulseDotNodes.Add(new DrawingSurface(drawDot)
                    {
                        Key = $"edge-dot-{edge.Id}-{k}",
                        Ref = GetPulseDotRef(edge.Id, k),
                        Width = 14f,
                        Height = 14f,
                        PaintVersion = dotPaintVer,
                        Class = "pointer-events-none absolute left-0 top-0",
                        Style = "width: 14px; height: 14px;",
                    });
                }
            }
        }

        UseEffect(() =>
        {
            UpdatePulseDotPositionsImperatively();
            return null;
        });

        var rootChildren = new NodeList(8);
        rootChildren.Add(gridLayer);
        rootChildren.Add(edgeLayer);
        if (pulseDotNodes.Count > 0)
        {
            rootChildren.Add(new Div { Class = "pointer-events-none absolute inset-0 overflow-hidden", Children = pulseDotNodes });
        }
        rootChildren.Add(arrowLayer);
        rootChildren.Add(worldLayer);
        if (labelChildren.Count > 0)
        {
            rootChildren.Add(new Div { Class = "pointer-events-none absolute inset-0 overflow-hidden", Children = labelChildren });
        }
        if (handleChildren.Count > 0)
        {
            rootChildren.Add(new Div { Class = "pointer-events-none absolute inset-0 overflow-hidden", Children = handleChildren });
        }
        if (Overlay is { Count: > 0 })
        {
            for (int i = 0; i < Overlay.Count; i++)
            {
                rootChildren.Add(Overlay[i]);
            }
        }

        string cursorClass = _mode switch
        {
            InteractionMode.Panning => "cursor-grabbing",
            InteractionMode.Connecting => "cursor-crosshair",
            InteractionMode.Reconnecting => "cursor-crosshair",
            InteractionMode.Marquee => "cursor-crosshair",
            _ => "cursor-grab",
        };

        var root = new Div
        {
            Ref = _rootRef,
            TabIndex = 0,
            Role = Role.Region,
            AriaLabel = "Workflow canvas",
            OnWheel = HandleWheel,
            OnPointerDown = HandleCanvasPointerDown,
            OnPointerMove = HandleCanvasPointerMove,
            OnPointerUp = HandleCanvasPointerUp,
            OnPointerCancel = HandleCanvasPointerCancel,
            OnKeyDown = HandleKeyDown,
            Children = rootChildren,
        };
        root.Attributes["data-zoom"] = zoom.ToString("0.##", CultureInfo.InvariantCulture);
        if (locked) root.Attributes["data-locked"] = "true";
        if (_mode == InteractionMode.Reconnecting) root.Attributes["data-reconnecting"] = "true";

        return WorkflowParts.Style(
            root,
            "arc-workflow-canvas",
            WorkflowParts.Cn(
                "relative w-full h-full min-h-[360px] overflow-hidden select-none outline-none rounded-panel border border-border bg-background focus-visible:ring-2 focus-visible:ring-focus-ring",
                cursorClass),
            Class,
            Rest);
    }

    private Node BuildEdgeEndpointHandle(
        WorkflowEdge edge,
        EdgeEndpoint end,
        Point screenPos,
        bool isDraggingThisEnd,
        bool isReconnectingEdge)
    {
        string endName = end == EdgeEndpoint.Source ? "source" : "target";
        var handle = new Div
        {
            Key = $"edge-hdl-{edge.Id}-{endName}",
            Ref = GetEdgeHandleRef(edge.Id, end),
            Role = Role.Button,
            AriaLabel = end == EdgeEndpoint.Source
                ? $"Reconnect source endpoint of edge {edge.Id}"
                : $"Reconnect target endpoint of edge {edge.Id}",
            Style = string.Format(
                CultureInfo.InvariantCulture,
                "left: {0:0.##}px; top: {1:0.##}px; width: {2:0.##}px; height: {2:0.##}px;",
                screenPos.X - EdgeHandleHalfSize,
                screenPos.Y - EdgeHandleHalfSize,
                EdgeHandleSize),
            Class = WorkflowParts.Cn(
                "arc-wf-edge-handle absolute rounded-pill border-2 shadow-resting",
                isDraggingThisEnd
                    ? "pointer-events-none opacity-0"
                    : isReconnectingEdge
                        ? "pointer-events-none border-accent/60 bg-accent-subtle opacity-60"
                        : "pointer-events-auto cursor-grab active:cursor-grabbing border-accent bg-surface ring-2 ring-accent/35 hover:bg-accent"),
            OnPointerDown = e =>
            {
                e.StopPropagation();
                HandleEdgeHandlePointerDown(edge, end, e);
            },
        };
        handle.Attributes["data-slot"] = "arc-workflow-edge-handle";
        handle.Attributes["data-edge-id"] = edge.Id;
        handle.Attributes["data-edge-end"] = endName;
        handle.Attributes["title"] = "Reconnect edge";
        if (isDraggingThisEnd)
        {
            handle.Attributes["data-dragging"] = "true";
        }
        return handle;
    }

    // ------------------------------------------------------------ Rendering layers

    private static void DrawGrid(
        DrawingContext dc,
        Rect bounds,
        ArcDesignTokens tokens,
        WorkflowGridStyle style,
        double gridSize,
        double zoom,
        double panX,
        double panY)
    {
        if (style == WorkflowGridStyle.None || bounds.Width <= 0 || bounds.Height <= 0) return;

        double step = gridSize * zoom;
        if (step <= 0 || !double.IsFinite(step)) return;

        // Adaptively double spacing when zoomed out so markings stay crisp and legible
        while (step < 12.0) step *= 2.0;

        float ox = bounds.Left;
        float oy = bounds.Top;
        double startX = ((panX % step) + step) % step;
        double startY = ((panY % step) + step) % step;

        if (style == WorkflowGridStyle.Dots)
        {
            float dotRadius = Math.Clamp((float)(1.15 * Math.Sqrt(zoom)), 0.9f, 2.2f);
            Color dotColor = WorkflowParts.WithAlpha(tokens.BorderStrong, tokens.IsDark ? 0.45f : 0.55f);
            var gridDotBatch = t_gridDotBatch ??= new List<Point>(512);
            gridDotBatch.Clear();
            for (double y = startY; y <= bounds.Height; y += step)
            {
                float py = oy + (float)y;
                for (double x = startX; x <= bounds.Width; x += step)
                {
                    gridDotBatch.Add(new Point(ox + (float)x, py));
                }
            }
            if (gridDotBatch.Count > 0)
            {
                dc.FillCircles(CollectionsMarshal.AsSpan(gridDotBatch), dotRadius, dotColor);
            }
            return;
        }

        // Lines
        Color lineColor = WorkflowParts.WithAlpha(tokens.BorderSubtle, tokens.IsDark ? 0.55f : 0.7f);
        var stroke = new Stroke(1f);
        var gridLineBatch = t_gridLineBatch ??= new List<LineSegment>(128);
        gridLineBatch.Clear();
        for (double x = startX; x <= bounds.Width; x += step)
        {
            float sx = ox + (float)x;
            gridLineBatch.Add(new LineSegment(new Point(sx, oy), new Point(sx, oy + bounds.Height)));
        }
        for (double y = startY; y <= bounds.Height; y += step)
        {
            float sy = oy + (float)y;
            gridLineBatch.Add(new LineSegment(new Point(ox, sy), new Point(ox + bounds.Width, sy)));
        }
        if (gridLineBatch.Count > 0)
        {
            dc.DrawLines(CollectionsMarshal.AsSpan(gridLineBatch), lineColor, stroke);
        }
    }

    private static void DrawEdgesAndOverlays(
        DrawingContext dc,
        Rect bounds,
        WorkflowGraph? graph,
        ArcDesignTokens tokens,
        WorkflowEdgeStyle defaultStyle,
        WorkflowLayoutDirection layoutDir,
        double zoom,
        double panX,
        double panY,
        WorkflowDraftConnection? draft,
        Rect? marqueeScreen,
        PathBuilder pb,
        bool drawWires,
        bool drawArrowsAndOverlays,
        Func<WorkflowEdgeRenderContext, bool>? edgeRenderer = null,
        string? reconnectingEdgeId = null,
        WorkflowEdgeStyle? draftStyle = null)
    {
        if (bounds.Width <= 0 || bounds.Height <= 0) return;

        float ox = bounds.Left;
        float oy = bounds.Top;
        float scale = (float)Math.Clamp(zoom, 0.25, 3.0);

        Point ToCanvas(Point world)
            => new(ox + (float)(world.X * zoom + panX), oy + (float)(world.Y * zoom + panY));

        if (graph is not null)
        {
            float baseWidth = Math.Clamp(1.6f * scale, 1.1f, 3.5f);
            float activeWidth = Math.Clamp(2.2f * scale, 1.5f, 4.5f);
            float arrowLen = Math.Clamp(9f * scale, 5.5f, 15f);
            float arrowHalfW = arrowLen * 0.45f;

            var solidStroke = new Stroke(baseWidth, StrokeCap.Round, StrokeJoin.Round);
            var activeStroke = new Stroke(activeWidth, StrokeCap.Round, StrokeJoin.Round);
            var haloStroke = new Stroke(activeWidth + 5f * scale, StrokeCap.Round, StrokeJoin.Round);
            var skippedStroke = new Stroke(baseWidth, StrokeCap.Round, StrokeJoin.Round, 4f, [5f * scale, 5f * scale]);
            var reconnectOriginalStroke = new Stroke(baseWidth, StrokeCap.Round, StrokeJoin.Round, 4f, [4f * scale, 4f * scale]);

            for (int i = 0; i < graph.Edges.Count; i++)
            {
                var edge = graph.Edges[i];
                if (!graph.TryGetNode(edge.SourceNodeId, out var src) || !graph.TryGetNode(edge.TargetNodeId, out var tgt))
                {
                    continue;
                }

                var startPt = ToCanvas(src.GetPortWorldPosition(edge.SourcePortId, WorkflowPortDirection.Output, layoutDir));
                var endPt = ToCanvas(tgt.GetPortWorldPosition(edge.TargetPortId, WorkflowPortDirection.Input, layoutDir));
                var startSide = src.GetPortSide(edge.SourcePortId, WorkflowPortDirection.Output, layoutDir);
                var endSide = tgt.GetPortSide(edge.TargetPortId, WorkflowPortDirection.Input, layoutDir);
                var style = edge.Style ?? defaultStyle;

                var path = WorkflowEdgeGeometry.BuildPath(pb, startPt, startSide, endPt, endSide, style, scale, out var midPt, out var endDir);

                var effectiveState = ResolveEdgeState(edge, src, tgt);
                bool isRunning = effectiveState == WorkflowNodeState.Running || edge.IsAnimated;
                bool isSkipped = effectiveState == WorkflowNodeState.Skipped;
                bool isReconnecting = reconnectingEdgeId is not null
                    && string.Equals(edge.Id, reconnectingEdgeId, StringComparison.Ordinal);
                Color wireColor = ResolveEdgeColor(edge, effectiveState, tokens);
                if (isReconnecting)
                {
                    wireColor = WorkflowParts.WithAlpha(wireColor, 0.28f);
                }

                bool handledByCustom = false;
                if (edgeRenderer is not null)
                {
                    handledByCustom = edgeRenderer(new WorkflowEdgeRenderContext
                    {
                        Edge = edge,
                        SourceNode = src,
                        TargetNode = tgt,
                        Start = startPt,
                        End = endPt,
                        Midpoint = midPt,
                        StartSide = startSide,
                        EndSide = endSide,
                        EndTangent = endDir,
                        EdgeStyle = style,
                        EffectiveState = effectiveState,
                        Color = wireColor,
                        StrokeWidth = (edge.IsSelected || isRunning) ? activeWidth : baseWidth,
                        Scale = scale,
                        IsSelected = edge.IsSelected,
                        IsRunning = isRunning,
                        IsSkipped = isSkipped,
                        Path = path,
                        DrawingContext = dc,
                        PathBuilder = pb,
                        IsWirePass = drawWires,
                        IsMarkerPass = drawArrowsAndOverlays,
                    });
                }

                if (!handledByCustom && drawWires)
                {
                    if (isReconnecting)
                    {
                        dc.StrokePath(path, wireColor, reconnectOriginalStroke);
                    }
                    else if (edge.IsSelected)
                    {
                        dc.StrokePath(path, WorkflowParts.WithAlpha(tokens.Accent, 0.24f), haloStroke);
                        dc.StrokePath(path, tokens.Accent, activeStroke);
                    }
                    else if (isRunning)
                    {
                        dc.StrokePath(path, WorkflowParts.WithAlpha(wireColor, 0.22f), haloStroke);
                        dc.StrokePath(path, wireColor, activeStroke);
                    }
                    else if (isSkipped)
                    {
                        dc.StrokePath(path, wireColor, skippedStroke);
                    }
                    else
                    {
                        dc.StrokePath(path, wireColor, solidStroke);
                    }
                }

                if (!handledByCustom && drawArrowsAndOverlays)
                {
                    // Directional arrowhead at target port
                    var arrowPath = WorkflowEdgeGeometry.BuildArrowhead(pb, endPt, endDir.Dx, endDir.Dy, arrowLen, arrowHalfW);
                    dc.FillPath(arrowPath, wireColor);
                }
            }
        }

        if (!drawArrowsAndOverlays) return;

        // Live draft connection wire (used for both new connections and edge reconnection)
        if (draft is { } d)
        {
            var fixedPt = ToCanvas(d.StartWorld);
            var pointerPt = ToCanvas(d.CurrentWorld);
            var pointerSide = d.SourceSide switch
            {
                WorkflowPortSide.Left => WorkflowPortSide.Right,
                WorkflowPortSide.Right => WorkflowPortSide.Left,
                WorkflowPortSide.Top => WorkflowPortSide.Bottom,
                _ => WorkflowPortSide.Top,
            };
            if (graph is not null
                && d.HoverTargetNodeId is not null
                && d.HoverTargetPortId is not null
                && graph.TryGetNode(d.HoverTargetNodeId, out var hoverNode)
                && hoverNode.FindPort(d.HoverTargetPortId) is { } hoverPort)
            {
                pointerSide = hoverPort.Side;
            }

            Point wireStart;
            WorkflowPortSide wireStartSide;
            Point wireEnd;
            WorkflowPortSide wireEndSide;
            Point anchorDotPt;

            if (d.SourceDirection == WorkflowPortDirection.Output)
            {
                wireStart = fixedPt;
                wireStartSide = d.SourceSide;
                wireEnd = pointerPt;
                wireEndSide = pointerSide;
                anchorDotPt = fixedPt;
            }
            else
            {
                wireStart = pointerPt;
                wireStartSide = pointerSide;
                wireEnd = fixedPt;
                wireEndSide = d.SourceSide;
                anchorDotPt = pointerPt;
            }

            var draftPath = WorkflowEdgeGeometry.BuildPath(pb, wireStart, wireStartSide, wireEnd, wireEndSide, draftStyle ?? defaultStyle, scale, out _, out var dir);
            Color draftColor = d.HoverTargetNodeId is not null
                ? (d.IsTargetValid ? tokens.Success : tokens.Danger)
                : tokens.Accent;
            var draftStroke = new Stroke(Math.Clamp(2f * scale, 1.5f, 3.5f), StrokeCap.Round, StrokeJoin.Round, 4f, [6f, 4f]);
            dc.StrokePath(draftPath, draftColor, draftStroke);
            dc.FillCircle(anchorDotPt, Math.Clamp(3.5f * scale, 2.5f, 5.5f), draftColor);
            var arrowPath = WorkflowEdgeGeometry.BuildArrowhead(pb, wireEnd, dir.Dx, dir.Dy, Math.Clamp(8f * scale, 5f, 13f), Math.Clamp(3.8f * scale, 2.5f, 6f));
            dc.FillPath(arrowPath, draftColor);
        }

        // Marquee selection box
        if (marqueeScreen is { IsEmpty: false } m)
        {
            var rect = new Rect(ox + m.X, oy + m.Y, m.Width, m.Height);
            dc.FillRect(rect, WorkflowParts.WithAlpha(tokens.Accent, 0.12f));
            dc.StrokeRect(rect, WorkflowParts.WithAlpha(tokens.Accent, 0.78f), new Stroke(1.25f));
        }
    }

    private static Color ResolveEdgeColor(WorkflowEdge edge, WorkflowNodeState effectiveState, ArcDesignTokens tokens)
        => edge.IsSelected
            ? tokens.Accent
            : effectiveState switch
            {
                WorkflowNodeState.Running => tokens.Accent,
                WorkflowNodeState.Succeeded => tokens.Success,
                WorkflowNodeState.Failed => tokens.Danger,
                WorkflowNodeState.Warning => tokens.Warning,
                WorkflowNodeState.Skipped => WorkflowParts.WithAlpha(tokens.TextMuted, 0.55f),
                _ => tokens.BorderStrong,
            };

    private static WorkflowNodeState ResolveEdgeState(WorkflowEdge edge, WorkflowNode src, WorkflowNode tgt)
    {
        if (edge.State != WorkflowNodeState.Idle) return edge.State;
        if (src.State == WorkflowNodeState.Skipped || tgt.State == WorkflowNodeState.Skipped)
        {
            return WorkflowNodeState.Skipped;
        }
        if (src.State == WorkflowNodeState.Running || (src.State == WorkflowNodeState.Succeeded && tgt.State == WorkflowNodeState.Running))
        {
            return WorkflowNodeState.Running;
        }
        if (src.State == WorkflowNodeState.Failed)
        {
            return WorkflowNodeState.Failed;
        }
        if (src.State == WorkflowNodeState.Succeeded && tgt.State == WorkflowNodeState.Succeeded)
        {
            return WorkflowNodeState.Succeeded;
        }
        return WorkflowNodeState.Idle;
    }

    // ------------------------------------------------------------ Input handling

    private (Point Local, bool Ok) GetLocalPoint(Point clientPosition)
    {
        if (_rootRef.Current is not { } el) return (clientPosition, false);
        var rect = el.BoundingRect;
        if (!rect.IsFinite || rect.Width <= 0f) rect = el.GetBoundingClientRect();
        return (new Point(clientPosition.X - rect.Left, clientPosition.Y - rect.Top), true);
    }

    private void HandleWheel(WheelEvent e)
    {
        if (!IsPanZoomEnabled) return;
        e.PreventDefault();
        var (local, ok) = GetLocalPoint(e.Position);
        if (!ok) return;

        // Smooth zoom factor scaled by wheel delta
        double delta = e.DeltaY;
        if (Math.Abs(delta) < 1e-4) return;
        double steps = Math.Clamp(-delta / 120.0, -3.0, 3.0);
        double factor = Math.Pow(1.0 + Math.Clamp(ZoomStep, 0.05, 0.5), steps);
        SetZoom(_zoom * factor, local);
    }

    private void HandleCanvasPointerDown(PointerEvent e)
    {
        _rootRef.Current?.Focus();
        var (local, _) = GetLocalPoint(e.Position);
        _pointerDownScreen = local;
        _lastPointerScreen = local;
        _dragMoved = false;

        // Middle mouse button always pans
        if (e.Button == PointerButtons.Middle)
        {
            if (!IsPanZoomEnabled) return;
            BeginCapture(InteractionMode.Panning, e.PointerId);
            SetInteractionCursor("grabbing");
            return;
        }

        if (e.Button != PointerButtons.Left) return;

        bool shift = (e.Modifiers & KeyModifiers.Shift) != 0;

        // Hit-test edges on canvas click
        if (Graph is { } graph)
        {
            var worldPt = ScreenToWorld(local);
            var hitEdge = HitTestEdge(graph, worldPt);
            if (hitEdge is not null)
            {
                if (shift)
                {
                    graph.ToggleEdgeSelection(hitEdge.Id);
                }
                else
                {
                    graph.SelectEdge(hitEdge.Id, additive: false);
                }
                OnEdgeClick?.Invoke(hitEdge);
                return;
            }
        }

        bool startMarquee = MarqueeOnDrag ? !shift : shift;
        if (startMarquee)
        {
            _marqueeAdditive = shift;
            _marqueeScreen = new Rect(local.X, local.Y, 0, 0);
            BeginCapture(InteractionMode.Marquee, e.PointerId);
            SetInteractionCursor("crosshair");
            InvalidateEdgeLayer();
        }
        else if (IsPanZoomEnabled)
        {
            BeginCapture(InteractionMode.Panning, e.PointerId);
            SetInteractionCursor("grabbing");
        }
        else
        {
            Graph?.ClearSelection();
        }
    }

    private void HandleNodePointerDown(WorkflowNode node, PointerEvent e)
    {
        _rootRef.Current?.Focus();
        if (e.Button == PointerButtons.Middle)
        {
            if (!IsPanZoomEnabled) return;
            var (localMid, _) = GetLocalPoint(e.Position);
            _pointerDownScreen = localMid;
            _lastPointerScreen = localMid;
            _dragMoved = false;
            BeginCapture(InteractionMode.Panning, e.PointerId);
            SetInteractionCursor("grabbing");
            return;
        }

        if (e.Button != PointerButtons.Left || Graph is not { } graph) return;

        bool shift = (e.Modifiers & KeyModifiers.Shift) != 0;
        if (shift)
        {
            graph.ToggleNodeSelection(node.Id);
        }
        else if (!node.IsSelected)
        {
            graph.SelectNode(node.Id, additive: false);
        }

        if (EffectiveLocked || node.IsLocked)
        {
            return;
        }

        var (local, _) = GetLocalPoint(e.Position);
        _pointerDownScreen = local;
        _lastPointerScreen = local;
        _dragMoved = false;
        _dragTransactionOpen = false;
        _dragStartPositions.Clear();

        for (int i = 0; i < graph.Nodes.Count; i++)
        {
            var n = graph.Nodes[i];
            if (n.IsSelected && !n.IsLocked)
            {
                _dragStartPositions[n.Id] = (n.X, n.Y);
            }
        }
        if (!_dragStartPositions.ContainsKey(node.Id) && !node.IsLocked)
        {
            _dragStartPositions[node.Id] = (node.X, node.Y);
        }

        CollectDragNodeElements();
        BeginCapture(InteractionMode.DraggingNodes, e.PointerId);
    }

    private void HandleNodeClick(WorkflowNode node, PointerEvent e)
    {
        if (_dragMoved) return;
        if ((e.Modifiers & KeyModifiers.Shift) == 0 && Graph is { } graph && graph.SelectedNodes.Count > 1)
        {
            graph.SelectNode(node.Id, additive: false);
        }
        OnNodeClick?.Invoke(node);

        if (string.Equals(_lastClickNodeId, node.Id, StringComparison.Ordinal)
            && e.Timestamp - _lastClickTime <= TimeSpan.FromMilliseconds(400))
        {
            _lastClickNodeId = null;
            OnNodeDoubleClick?.Invoke(node);
        }
        else
        {
            _lastClickNodeId = node.Id;
            _lastClickTime = e.Timestamp;
        }
    }

    private void HandlePortPointerDown(WorkflowNode node, WorkflowPort port, PointerEvent e)
    {
        _rootRef.Current?.Focus();
        if (e.Button != PointerButtons.Left || EffectiveLocked || Graph is null) return;

        var (local, _) = GetLocalPoint(e.Position);
        var startWorld = node.GetPortWorldPosition(port);
        var curWorld = ScreenToWorld(local);

        _pointerDownScreen = local;
        _lastPointerScreen = local;
        _dragMoved = false;
        _reconnectSession = null;
        _draftConnection = new WorkflowDraftConnection(
            node.Id,
            port.Id,
            port.Direction,
            port.Side,
            startWorld,
            curWorld);

        BeginCapture(InteractionMode.Connecting, e.PointerId);
        SetInteractionCursor("crosshair");
        InvalidateEdgeLayer();
    }

    private void HandleEdgeHandlePointerDown(WorkflowEdge edge, EdgeEndpoint draggedEnd, PointerEvent e)
    {
        _rootRef.Current?.Focus();
        if (e.Button != PointerButtons.Left || EffectiveLocked || Graph is not { } graph) return;
        if (!graph.TryGetEdge(edge.Id, out var liveEdge)) return;
        if (!graph.TryGetNode(liveEdge.SourceNodeId, out var src) || !graph.TryGetNode(liveEdge.TargetNodeId, out var tgt))
        {
            return;
        }

        var layoutDir = LayoutDirection;
        var (local, _) = GetLocalPoint(e.Position);
        var curWorld = ScreenToWorld(local);

        string fixedNodeId;
        string? fixedPortId;
        WorkflowPortDirection fixedDirection;
        WorkflowPortSide fixedSide;
        Point fixedWorld;
        string originalNodeId;
        string? originalPortId;

        if (draggedEnd == EdgeEndpoint.Target)
        {
            fixedNodeId = liveEdge.SourceNodeId;
            fixedPortId = liveEdge.SourcePortId;
            fixedDirection = WorkflowPortDirection.Output;
            fixedSide = src.GetPortSide(liveEdge.SourcePortId, WorkflowPortDirection.Output, layoutDir);
            fixedWorld = src.GetPortWorldPosition(liveEdge.SourcePortId, WorkflowPortDirection.Output, layoutDir);
            originalNodeId = liveEdge.TargetNodeId;
            originalPortId = liveEdge.TargetPortId;
        }
        else
        {
            fixedNodeId = liveEdge.TargetNodeId;
            fixedPortId = liveEdge.TargetPortId;
            fixedDirection = WorkflowPortDirection.Input;
            fixedSide = tgt.GetPortSide(liveEdge.TargetPortId, WorkflowPortDirection.Input, layoutDir);
            fixedWorld = tgt.GetPortWorldPosition(liveEdge.TargetPortId, WorkflowPortDirection.Input, layoutDir);
            originalNodeId = liveEdge.SourceNodeId;
            originalPortId = liveEdge.SourcePortId;
        }

        _pointerDownScreen = local;
        _lastPointerScreen = local;
        _dragMoved = false;
        _reconnectSession = new ReconnectSession(
            liveEdge.Id,
            draggedEnd,
            fixedNodeId,
            fixedPortId,
            fixedDirection,
            fixedSide,
            originalNodeId,
            originalPortId,
            liveEdge.Style);
        _draftConnection = new WorkflowDraftConnection(
            fixedNodeId,
            fixedPortId ?? string.Empty,
            fixedDirection,
            fixedSide,
            fixedWorld,
            curWorld);

        BeginCapture(InteractionMode.Reconnecting, e.PointerId);
        SetInteractionCursor("crosshair");
        InvalidateEdgeLayer();
        BumpScene();
    }

    private void HandleCanvasPointerMove(PointerEvent e)
    {
        if (_mode == InteractionMode.None || e.PointerId != _activePointerId) return;
        if ((_interactionGraph is not null && !ReferenceEquals(_interactionGraph, Graph))
            || (EffectiveLocked && IsEditingMode(_mode)))
        {
            CancelActiveInteraction();
            return;
        }

        var (local, _) = GetLocalPoint(e.Position);
        float totalDx = local.X - _pointerDownScreen.X;
        float totalDy = local.Y - _pointerDownScreen.Y;
        if (!_dragMoved && MathF.Sqrt(totalDx * totalDx + totalDy * totalDy) >= DragThresholdPx)
        {
            _dragMoved = true;
        }

        switch (_mode)
        {
            case InteractionMode.Panning:
            {
                float dx = local.X - _lastPointerScreen.X;
                float dy = local.Y - _lastPointerScreen.Y;
                _lastPointerScreen = local;
                if (MathF.Abs(dx) > 0f || MathF.Abs(dy) > 0f)
                {
                    PanBy(dx, dy);
                }
                break;
            }
            case InteractionMode.DraggingNodes:
            {
                if (!_dragMoved || Graph is not { } graph) return;
                if (!_dragTransactionOpen)
                {
                    graph.History.BeginTransaction("Move nodes");
                    _dragTransactionOpen = true;
                }
                if (_dragNodeElements.Count == 0)
                {
                    CollectDragNodeElements();
                }
                double z = _zoom > 1e-6 ? _zoom : 1.0;
                double worldDx = totalDx / z;
                double worldDy = totalDy / z;

                foreach (var kv in _dragStartPositions)
                {
                    if (graph.TryGetNode(kv.Key, out var n) && !n.IsLocked)
                    {
                        double nx = kv.Value.X + worldDx;
                        double ny = kv.Value.Y + worldDy;
                        if (SnapToGrid && GridSize > 0)
                        {
                            nx = WorkflowParts.Snap(nx, GridSize);
                            ny = WorkflowParts.Snap(ny, GridSize);
                        }
                        n.X = nx;
                        n.Y = ny;
                        if (_dragNodeElements.TryGetValue(kv.Key, out var nodeEl) && nodeEl.IsAttached)
                        {
                            nodeEl.SetStyleOverrides(
                            [
                                new("left", FormattableString.Invariant($"{nx:0.##}px")),
                                new("top", FormattableString.Invariant($"{ny:0.##}px")),
                            ]);
                        }
                    }
                }
                UpdateEdgeLabelPositionsImperatively();
                UpdateEdgeHandlePositionsImperatively();
                UpdatePulseDotPositionsImperatively();
                InvalidateEdgeLayer();
                SceneChanged?.Invoke();
                break;
            }
            case InteractionMode.Connecting:
            {
                if (_draftConnection is not { } draft || Graph is not { } graph) return;
                var curWorld = ScreenToWorld(local);
                var (hoverNodeId, hoverPortId, valid) = FindSnapTargetPort(
                    graph,
                    draft.SourceNodeId,
                    draft.SourcePortId,
                    draft.SourceDirection,
                    draft.StartWorld,
                    curWorld);
                Point snapPos = curWorld;
                if (hoverNodeId is not null && hoverPortId is not null && graph.TryGetNode(hoverNodeId, out var hn))
                {
                    snapPos = hn.GetPortWorldPosition(hoverPortId);
                }
                bool hoverChanged = !string.Equals(draft.HoverTargetNodeId, hoverNodeId, StringComparison.Ordinal)
                    || !string.Equals(draft.HoverTargetPortId, hoverPortId, StringComparison.Ordinal)
                    || draft.IsTargetValid != valid;
                _draftConnection = draft with
                {
                    CurrentWorld = snapPos,
                    HoverTargetNodeId = hoverNodeId,
                    HoverTargetPortId = hoverPortId,
                    IsTargetValid = valid,
                };
                InvalidateEdgeLayer();
                if (hoverChanged)
                {
                    BumpScene();
                }
                break;
            }
            case InteractionMode.Reconnecting:
            {
                if (_draftConnection is not { } draft || _reconnectSession is not { } session || Graph is not { } graph)
                {
                    CancelActiveInteraction();
                    return;
                }
                if (!graph.TryGetEdge(session.EdgeId, out _) || !graph.TryGetNode(session.FixedNodeId, out _))
                {
                    CancelActiveInteraction();
                    return;
                }
                var curWorld = ScreenToWorld(local);
                var (hoverNodeId, hoverPortId, valid) = FindSnapTargetPort(
                    graph,
                    session.FixedNodeId,
                    session.FixedPortId,
                    session.FixedDirection,
                    draft.StartWorld,
                    curWorld,
                    ignoreEdgeId: session.EdgeId);
                Point snapPos = curWorld;
                if (hoverNodeId is not null && hoverPortId is not null && graph.TryGetNode(hoverNodeId, out var hn))
                {
                    snapPos = hn.GetPortWorldPosition(hoverPortId);
                }
                bool hoverChanged = !string.Equals(draft.HoverTargetNodeId, hoverNodeId, StringComparison.Ordinal)
                    || !string.Equals(draft.HoverTargetPortId, hoverPortId, StringComparison.Ordinal)
                    || draft.IsTargetValid != valid;
                _draftConnection = draft with
                {
                    CurrentWorld = snapPos,
                    HoverTargetNodeId = hoverNodeId,
                    HoverTargetPortId = hoverPortId,
                    IsTargetValid = valid,
                };
                InvalidateEdgeLayer();
                if (hoverChanged)
                {
                    BumpScene();
                }
                break;
            }
            case InteractionMode.Marquee:
            {
                float left = MathF.Min(_pointerDownScreen.X, local.X);
                float top = MathF.Min(_pointerDownScreen.Y, local.Y);
                float w = MathF.Abs(local.X - _pointerDownScreen.X);
                float h = MathF.Abs(local.Y - _pointerDownScreen.Y);
                _marqueeScreen = new Rect(left, top, w, h);
                InvalidateEdgeLayer();
                break;
            }
        }
    }

    private void HandleCanvasPointerUp(PointerEvent e)
    {
        if (_mode == InteractionMode.None || e.PointerId != _activePointerId) return;
        if ((_interactionGraph is not null && !ReferenceEquals(_interactionGraph, Graph))
            || (EffectiveLocked && IsEditingMode(_mode)))
        {
            CancelActiveInteraction();
            return;
        }

        var mode = _mode;
        bool needsRebuild = false;
        WorkflowEdge? connectedEdge = null;
        WorkflowEdge? reconnectedEdge = null;

        switch (mode)
        {
            case InteractionMode.Panning:
                if (!_dragMoved)
                {
                    Graph?.ClearSelection();
                }
                SetInteractionCursor(null);
                EndCapture();
                break;

            case InteractionMode.DraggingNodes:
                ClearDragNodeOverrides();
                if (_dragTransactionOpen)
                {
                    Graph?.History.Commit();
                    _dragTransactionOpen = false;
                    Graph?.NotifyChanged();
                }
                _dragStartPositions.Clear();
                SetInteractionCursor(null);
                EndCapture();
                break;

            case InteractionMode.Connecting:
            {
                var draft = _draftConnection;
                var graph = Graph;
                needsRebuild = draft is { HoverTargetNodeId: not null };
                _draftConnection = null;
                SetInteractionCursor(null);
                EndCapture();

                if (draft is { HoverTargetNodeId: { } targetNodeId, HoverTargetPortId: { } targetPortId, IsTargetValid: true } d
                    && graph is not null)
                {
                    connectedEdge = d.SourceDirection == WorkflowPortDirection.Output
                        ? graph.TryConnect(d.SourceNodeId, d.SourcePortId, targetNodeId, targetPortId, out _)
                        : graph.TryConnect(targetNodeId, targetPortId, d.SourceNodeId, d.SourcePortId, out _);
                }
                InvalidateEdgeLayer();
                break;
            }

            case InteractionMode.Reconnecting:
            {
                bool moved = _dragMoved;
                var session = _reconnectSession;
                var draft = _draftConnection;
                var graph = Graph;
                _draftConnection = null;
                _reconnectSession = null;
                _dragMoved = false;
                needsRebuild = true;
                SetInteractionCursor(null);
                EndCapture();

                if (moved
                    && session is { } s
                    && draft is { HoverTargetNodeId: { } targetNodeId, HoverTargetPortId: { } targetPortId, IsTargetValid: true }
                    && graph is not null
                    && graph.TryGetEdge(s.EdgeId, out _)
                    && graph.TryGetNode(s.FixedNodeId, out _))
                {
                    bool sameAsOriginal = string.Equals(targetNodeId, s.OriginalNodeId, StringComparison.Ordinal)
                        && string.Equals(targetPortId, s.OriginalPortId, StringComparison.Ordinal);

                    if (!sameAsOriginal)
                    {
                        string newSourceNodeId;
                        string? newSourcePortId;
                        string newTargetNodeId;
                        string? newTargetPortId;

                        if (s.DraggedEnd == EdgeEndpoint.Target)
                        {
                            newSourceNodeId = s.FixedNodeId;
                            newSourcePortId = s.FixedPortId;
                            newTargetNodeId = targetNodeId;
                            newTargetPortId = targetPortId;
                        }
                        else
                        {
                            newSourceNodeId = targetNodeId;
                            newSourcePortId = targetPortId;
                            newTargetNodeId = s.FixedNodeId;
                            newTargetPortId = s.FixedPortId;
                        }

                        if (graph.ReconnectEdge(
                                s.EdgeId,
                                newSourceNodeId,
                                newSourcePortId,
                                newTargetNodeId,
                                newTargetPortId,
                                out _)
                            && graph.TryGetEdge(s.EdgeId, out var updatedEdge))
                        {
                            reconnectedEdge = updatedEdge;
                            needsRebuild = false; // ReconnectEdge already triggered NotifyChanged -> BumpScene
                        }
                    }
                }
                InvalidateEdgeLayer();
                break;
            }

            case InteractionMode.Marquee:
                if (_marqueeScreen is { IsEmpty: false } m && Graph is { } g)
                {
                    var tl = ScreenToWorld(m.TopLeft);
                    var br = ScreenToWorld(m.BottomRight);
                    g.SelectInRect(Rect.FromLTRB(tl.X, tl.Y, br.X, br.Y), additive: _marqueeAdditive);
                }
                else if (!_dragMoved)
                {
                    Graph?.ClearSelection();
                }
                _marqueeScreen = null;
                SetInteractionCursor(null);
                EndCapture();
                InvalidateEdgeLayer();
                break;
        }

        if (needsRebuild)
        {
            BumpScene();
        }
        if (connectedEdge is not null)
        {
            OnEdgeConnected?.Invoke(connectedEdge);
        }
        if (reconnectedEdge is not null)
        {
            OnEdgeReconnected?.Invoke(reconnectedEdge);
        }
    }

    private void HandleCanvasPointerCancel(PointerEvent e)
    {
        if (_mode == InteractionMode.None) return;
        CancelActiveInteraction();
    }

    private void CancelActiveInteraction(bool triggerSceneBump = true)
    {
        ClearDragNodeOverrides();
        if (_dragTransactionOpen)
        {
            var dragGraph = _interactionGraph ?? _observedGraph ?? Graph;
            dragGraph?.History.Rollback();
            _dragTransactionOpen = false;
            dragGraph?.NotifyChanged();
        }
        _dragStartPositions.Clear();
        bool needsRebuild = _draftConnection is { HoverTargetNodeId: not null } || _reconnectSession is not null;
        _draftConnection = null;
        _reconnectSession = null;
        _marqueeScreen = null;
        _dragMoved = false;
        SetInteractionCursor(null);
        EndCapture();
        InvalidateEdgeLayer();
        if (triggerSceneBump && needsRebuild)
        {
            BumpScene();
        }
    }

    private void HandleKeyDown(KeyEvent e)
    {
        bool mod = ArcPlatformShortcuts.HasPrimaryModifier(e);
        bool shift = (e.Modifiers & KeyModifiers.Shift) != 0;
        string key = e.Key;

        if (mod)
        {
            if (string.Equals(key, "z", StringComparison.OrdinalIgnoreCase))
            {
                if (shift) Redo(); else Undo();
                e.PreventDefault();
                return;
            }
            if (string.Equals(key, "y", StringComparison.OrdinalIgnoreCase))
            {
                Redo();
                e.PreventDefault();
                return;
            }
            if (string.Equals(key, "c", StringComparison.OrdinalIgnoreCase))
            {
                CopySelection();
                e.PreventDefault();
                return;
            }
            if (string.Equals(key, "v", StringComparison.OrdinalIgnoreCase))
            {
                PasteSelection();
                e.PreventDefault();
                return;
            }
            if (string.Equals(key, "d", StringComparison.OrdinalIgnoreCase))
            {
                DuplicateSelection();
                e.PreventDefault();
                return;
            }
            if (string.Equals(key, "a", StringComparison.OrdinalIgnoreCase))
            {
                Graph?.SelectAll();
                e.PreventDefault();
                return;
            }
            if (string.Equals(key, "0", StringComparison.Ordinal))
            {
                FitToView();
                e.PreventDefault();
                return;
            }
        }

        if (string.Equals(key, "Delete", StringComparison.Ordinal) || string.Equals(key, "Backspace", StringComparison.Ordinal))
        {
            if (DeleteSelection() > 0)
            {
                e.PreventDefault();
            }
            return;
        }
        if (string.Equals(key, "+", StringComparison.Ordinal) || string.Equals(key, "=", StringComparison.Ordinal))
        {
            if (IsPanZoomEnabled)
            {
                ZoomIn();
                e.PreventDefault();
            }
            return;
        }
        if (string.Equals(key, "-", StringComparison.Ordinal) || string.Equals(key, "_", StringComparison.Ordinal))
        {
            if (IsPanZoomEnabled)
            {
                ZoomOut();
                e.PreventDefault();
            }
            return;
        }
        if (string.Equals(key, "Escape", StringComparison.Ordinal))
        {
            if (_mode != InteractionMode.None)
            {
                CancelActiveInteraction();
            }
            else
            {
                Graph?.ClearSelection();
            }
            e.PreventDefault();
        }
    }

    private static bool IsEditingMode(InteractionMode mode)
        => mode is InteractionMode.DraggingNodes or InteractionMode.Connecting or InteractionMode.Reconnecting;

    private void BeginCapture(InteractionMode mode, long pointerId)
    {
        _mode = mode;
        _activePointerId = pointerId;
        _interactionGraph = Graph;
        _rootRef.Current?.SetPointerCapture(pointerId);
    }

    private void EndCapture()
    {
        if (_activePointerId >= 0)
        {
            _rootRef.Current?.ReleasePointerCapture(_activePointerId);
        }
        _mode = InteractionMode.None;
        _activePointerId = -1;
        _interactionGraph = null;
    }

    private WorkflowEdge? HitTestEdge(WorkflowGraph graph, Point worldPoint)
    {
        float tolerance = (float)(EdgeHitToleranceScreen / Math.Max(0.25, _zoom));
        WorkflowEdge? best = null;
        float bestDist = tolerance;
        var layoutDir = LayoutDirection;
        var defaultStyle = EdgeStyle;

        for (int i = graph.Edges.Count - 1; i >= 0; i--)
        {
            var e = graph.Edges[i];
            if (!graph.TryGetNode(e.SourceNodeId, out var src) || !graph.TryGetNode(e.TargetNodeId, out var tgt))
            {
                continue;
            }
            var p0 = src.GetPortWorldPosition(e.SourcePortId, WorkflowPortDirection.Output, layoutDir);
            var p1 = tgt.GetPortWorldPosition(e.TargetPortId, WorkflowPortDirection.Input, layoutDir);
            var s0 = src.GetPortSide(e.SourcePortId, WorkflowPortDirection.Output, layoutDir);
            var s1 = tgt.GetPortSide(e.TargetPortId, WorkflowPortDirection.Input, layoutDir);
            float dist = WorkflowEdgeGeometry.DistanceToEdge(worldPoint, p0, s0, p1, s1, e.Style ?? defaultStyle);
            if (dist <= bestDist)
            {
                bestDist = dist;
                best = e;
            }
        }
        return best;
    }

    private (string? NodeId, string? PortId, bool IsValid) FindSnapTargetPort(
        WorkflowGraph graph,
        string fixedNodeId,
        string? fixedPortId,
        WorkflowPortDirection fixedDirection,
        Point fixedWorld,
        Point worldPoint,
        string? ignoreEdgeId = null)
    {
        float radius = (float)(PortSnapRadiusScreen / Math.Max(0.25, _zoom));
        string? bestNodeId = null;
        string? bestPortId = null;
        bool bestValid = false;
        float bestDist = radius;

        float fixedDx = worldPoint.X - fixedWorld.X;
        float fixedDy = worldPoint.Y - fixedWorld.Y;
        float distToFixed = MathF.Sqrt(fixedDx * fixedDx + fixedDy * fixedDy);

        for (int i = 0; i < graph.Nodes.Count; i++)
        {
            var node = graph.Nodes[i];
            bool sameNode = string.Equals(node.Id, fixedNodeId, StringComparison.Ordinal);
            for (int p = 0; p < node.Ports.Count; p++)
            {
                var port = node.Ports[p];
                if (sameNode && string.Equals(port.Id, fixedPortId, StringComparison.Ordinal))
                {
                    continue;
                }
                var pt = node.GetPortWorldPosition(port);
                float dx = worldPoint.X - pt.X;
                float dy = worldPoint.Y - pt.Y;
                float dist = MathF.Sqrt(dx * dx + dy * dy);
                if (dist > bestDist) continue;
                if (sameNode && dist >= distToFixed) continue;

                bool valid = fixedDirection == WorkflowPortDirection.Output
                    ? graph.CanConnect(fixedNodeId, fixedPortId, node.Id, port.Id, out _, ignoreEdgeId)
                    : graph.CanConnect(node.Id, port.Id, fixedNodeId, fixedPortId, out _, ignoreEdgeId);

                bestDist = dist;
                bestNodeId = node.Id;
                bestPortId = port.Id;
                bestValid = valid;
            }
        }

        return (bestNodeId, bestPortId, bestValid);
    }

    private enum EdgeEndpoint : byte
    {
        Source,
        Target,
    }

    private readonly record struct ReconnectSession(
        string EdgeId,
        EdgeEndpoint DraggedEnd,
        string FixedNodeId,
        string? FixedPortId,
        WorkflowPortDirection FixedDirection,
        WorkflowPortSide FixedSide,
        string OriginalNodeId,
        string? OriginalPortId,
        WorkflowEdgeStyle? EdgeStyle);

    private enum InteractionMode : byte
    {
        None,
        Panning,
        DraggingNodes,
        Connecting,
        Reconnecting,
        Marquee,
    }
}
