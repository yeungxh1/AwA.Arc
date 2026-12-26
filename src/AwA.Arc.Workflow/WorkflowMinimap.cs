using System;
using System.Collections.Generic;
using System.Globalization;
using System.Runtime.InteropServices;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Platform;
using AwAUI.UI;

namespace AwA.Arc.Workflow;

/// <summary>
/// Scaled-down interactive overview map of a <see cref="WorkflowCanvas"/> rendered with a native
/// <see cref="DrawingSurface"/>. Displays edges, state-colored node blocks, and a live viewport
/// rectangle that pans the target canvas when clicked or dragged.
/// </summary>
public sealed partial class WorkflowMinimap : Component
{
    private const float MapPadding = 8f;

    private readonly Ref<Element> _surfaceRef = new();
    private readonly State<int> _revision = new(0);
    [ThreadStatic]
    private static List<LineSegment>? t_edgeBatch;
    [ThreadStatic]
    private static List<Rect>? t_nodeRectBatch;

    private WorkflowCanvas? _observed;
    private Action<DrawingSurfacePaintContext>? _paintDelegate;
    private bool _dragging;
    private long _dragPointerId = -1;
    private MinimapTransform? _frozenTransform;
    private Point _dragGrabOffsetWorld;

    /// <summary>The <see cref="WorkflowCanvas"/> observed and panned by this minimap.</summary>
    public WorkflowCanvas? Target { get; set; }

    /// <summary>Width of the minimap in logical pixels (default 200).</summary>
    public float Width { get; set; } = 200f;

    /// <summary>Height of the minimap in logical pixels (default 132).</summary>
    public float Height { get; set; } = 132f;

    /// <summary>Whether to render scaled-down edge wires beneath node blocks (default true).</summary>
    public bool ShowEdges { get; set; } = true;

    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override void OnMount() => Observe(Target);

    protected override void OnUnmount() => Observe(null);

    private void Observe(WorkflowCanvas? canvas)
    {
        if (ReferenceEquals(_observed, canvas)) return;
        if (_observed is not null)
        {
            _observed.SceneChanged -= OnTargetChanged;
        }
        _observed = canvas;
        if (_observed is not null)
        {
            _observed.SceneChanged += OnTargetChanged;
        }
    }

    private void OnTargetChanged()
    {
        if (IsMounted)
        {
            _revision.Value = _revision.Peek() + 1;
        }
    }

    protected override Node Build()
    {
        var target = Target;
        UseEffect(() =>
        {
            Observe(target);
            return null;
        }, target);

        int rev = _revision.Value;
        var tokens = ArcThemeManager.Tokens;
        float width = MathF.Max(80f, Width);
        float height = MathF.Max(56f, Height);
        bool showEdges = ShowEdges;

        var hc = new HashCode();
        hc.Add(rev);
        hc.Add(tokens.IsDark);
        hc.Add(width);
        hc.Add(height);
        hc.Add(showEdges);
        hc.Add(target?.Zoom ?? 1.0);
        hc.Add(target?.PanX ?? 0.0);
        hc.Add(target?.PanY ?? 0.0);
        hc.Add(target?.Graph?.Version ?? 0);
        int paintVersion = hc.ToHashCode();

        _paintDelegate ??= ctx => DrawMinimap(
            ctx.DrawingContext,
            ctx.ContentBox,
            Target,
            ArcThemeManager.PeekTokens(),
            ShowEdges,
            _frozenTransform);

        var surface = new DrawingSurface(_paintDelegate)
        {
            Ref = _surfaceRef,
            Width = width,
            Height = height,
            PaintVersion = paintVersion,
            Style = string.Format(CultureInfo.InvariantCulture, "width: {0:0.##}px; height: {1:0.##}px;", width, height),
            Class = "block cursor-pointer",
            OnPointerDown = OnPointerDown,
            OnPointerMove = OnPointerMove,
            OnPointerUp = OnPointerUp,
            OnPointerCancel = OnPointerCancel,
        };

        var container = new Div
        {
            Role = Role.Presentation,
            AriaLabel = "Workflow minimap",
            Children = [surface],
        };

        return WorkflowParts.Style(
            container,
            "arc-workflow-minimap",
            "inline-block overflow-hidden rounded-panel border border-border bg-surface/95 shadow-floating select-none",
            Class,
            Rest);
    }

    private void OnPointerDown(PointerEvent e)
    {
        if (e.Button != PointerButtons.Left || Target is not { } canvas) return;
        e.StopPropagation();
        var (local, box, ok) = GetLocalPoint(e.Position);
        if (!ok) return;

        var xform = ComputeTransform(canvas, box);
        if (xform is not { } m) return;

        var visibleMap = m.ToMap(canvas.GetVisibleWorldRect());
        var clickWorld = m.ToWorld(local);
        if (visibleMap.Contains(local))
        {
            var vpCenter = canvas.GetVisibleWorldRect().Center;
            _dragGrabOffsetWorld = new Point(vpCenter.X - clickWorld.X, vpCenter.Y - clickWorld.Y);
        }
        else
        {
            _dragGrabOffsetWorld = default;
            canvas.CenterOn(clickWorld);
        }

        _frozenTransform = m;
        _dragging = true;
        _dragPointerId = e.PointerId;
        _surfaceRef.Current?.SetPointerCapture(e.PointerId);
    }

    private void OnPointerMove(PointerEvent e)
    {
        if (!_dragging || e.PointerId != _dragPointerId || Target is not { } canvas || _frozenTransform is not { } m)
        {
            return;
        }
        e.StopPropagation();
        var (local, _, ok) = GetLocalPoint(e.Position);
        if (!ok) return;
        var world = m.ToWorld(local);
        canvas.CenterOn(new Point(world.X + _dragGrabOffsetWorld.X, world.Y + _dragGrabOffsetWorld.Y));
    }

    private void OnPointerUp(PointerEvent e)
    {
        if (!_dragging || e.PointerId != _dragPointerId) return;
        e.StopPropagation();
        EndDrag();
    }

    private void OnPointerCancel(PointerEvent e)
    {
        if (!_dragging) return;
        EndDrag();
    }

    private void EndDrag()
    {
        if (_dragPointerId >= 0)
        {
            _surfaceRef.Current?.ReleasePointerCapture(_dragPointerId);
        }
        _dragging = false;
        _dragPointerId = -1;
        _frozenTransform = null;
        if (IsMounted)
        {
            _revision.Value = _revision.Peek() + 1;
        }
    }

    private (Point Local, Rect Box, bool Ok) GetLocalPoint(Point clientPosition)
    {
        if (_surfaceRef.Current is not { } el) return (default, default, false);
        var rect = el.BoundingRect;
        if (!rect.IsFinite || rect.Width <= 0f) rect = el.GetBoundingClientRect();
        if (!rect.IsFinite || rect.Width <= 0f || rect.Height <= 0f) return (default, default, false);
        var local = new Point(clientPosition.X - rect.Left, clientPosition.Y - rect.Top);
        return (local, new Rect(0, 0, rect.Width, rect.Height), true);
    }

    private static MinimapTransform? ComputeTransform(WorkflowCanvas canvas, Rect box)
    {
        float innerW = box.Width - MapPadding * 2f;
        float innerH = box.Height - MapPadding * 2f;
        if (innerW <= 4f || innerH <= 4f) return null;

        var visible = canvas.GetVisibleWorldRect();
        var world = visible;
        if (canvas.Graph is { } graph)
        {
            var graphBounds = graph.GetBoundingBox(24.0);
            if (!graphBounds.IsEmpty)
            {
                world = world.IsEmpty ? graphBounds : world.Union(graphBounds);
            }
        }
        if (world.IsEmpty) return null;

        float scale = MathF.Min(innerW / world.Width, innerH / world.Height);
        if (scale <= 1e-6f || !float.IsFinite(scale)) return null;

        float offX = box.Left + MapPadding + (innerW - world.Width * scale) * 0.5f;
        float offY = box.Top + MapPadding + (innerH - world.Height * scale) * 0.5f;
        return new MinimapTransform(world, scale, new Point(offX, offY));
    }

    private static void DrawMinimap(
        DrawingContext dc,
        Rect bounds,
        WorkflowCanvas? canvas,
        ArcDesignTokens tokens,
        bool showEdges,
        MinimapTransform? frozen)
    {
        if (canvas is null || bounds.Width <= 0 || bounds.Height <= 0) return;

        var xform = frozen ?? ComputeTransform(canvas, bounds);
        if (xform is not { } m) return;

        var graph = canvas.Graph;
        if (graph is not null)
        {
            if (showEdges && graph.Edges.Count > 0)
            {
                Color edgeColor = WorkflowParts.WithAlpha(tokens.BorderStrong, 0.55f);
                var edgeStroke = new Stroke(1f);
                var layoutDir = canvas.LayoutDirection;
                var edgeBatch = t_edgeBatch ??= new List<LineSegment>(128);
                edgeBatch.Clear();
                for (int i = 0; i < graph.Edges.Count; i++)
                {
                    var e = graph.Edges[i];
                    if (!graph.TryGetNode(e.SourceNodeId, out var src) || !graph.TryGetNode(e.TargetNodeId, out var tgt))
                    {
                        continue;
                    }
                    var p0 = m.ToMap(src.GetPortWorldPosition(e.SourcePortId, WorkflowPortDirection.Output, layoutDir));
                    var p1 = m.ToMap(tgt.GetPortWorldPosition(e.TargetPortId, WorkflowPortDirection.Input, layoutDir));
                    edgeBatch.Add(new LineSegment(p0, p1));
                }
                if (edgeBatch.Count > 0)
                {
                    dc.DrawLines(CollectionsMarshal.AsSpan(edgeBatch), edgeColor, edgeStroke);
                }
            }

            var nodeRectBatch = t_nodeRectBatch ??= new List<Rect>(64);
            nodeRectBatch.Clear();
            Color batchFill = default;
            for (int i = 0; i < graph.Nodes.Count; i++)
            {
                var node = graph.Nodes[i];
                var r = m.ToMap(node.Bounds);
                r = new Rect(r.X, r.Y, MathF.Max(3f, r.Width), MathF.Max(2.5f, r.Height));

                Color fill = node.IsSelected
                    ? tokens.Accent
                    : node.State switch
                    {
                        WorkflowNodeState.Running => tokens.Accent,
                        WorkflowNodeState.Succeeded => tokens.Success,
                        WorkflowNodeState.Failed => tokens.Danger,
                        WorkflowNodeState.Warning => tokens.Warning,
                        WorkflowNodeState.Skipped => WorkflowParts.WithAlpha(tokens.TextMuted, 0.45f),
                        _ => WorkflowParts.WithAlpha(tokens.Foreground, tokens.IsDark ? 0.34f : 0.28f),
                    };

                if (nodeRectBatch.Count > 0 && fill != batchFill)
                {
                    dc.FillRoundRects(CollectionsMarshal.AsSpan(nodeRectBatch), 2f, batchFill);
                    nodeRectBatch.Clear();
                }
                batchFill = fill;
                nodeRectBatch.Add(r);
            }
            if (nodeRectBatch.Count > 0)
            {
                dc.FillRoundRects(CollectionsMarshal.AsSpan(nodeRectBatch), 2f, batchFill);
            }
        }

        // Interactive viewport rectangle
        var vpRect = m.ToMap(canvas.GetVisibleWorldRect());
        if (!vpRect.IsEmpty)
        {
            dc.FillRoundRect(new RoundRect(vpRect, 3f), WorkflowParts.WithAlpha(tokens.Accent, 0.12f));
            dc.StrokeRoundRect(new RoundRect(vpRect, 3f), WorkflowParts.WithAlpha(tokens.Accent, 0.85f), new Stroke(1.25f));
        }
    }

    internal readonly record struct MinimapTransform(Rect World, float Scale, Point Offset)
    {
        public Point ToMap(Point world)
            => new(Offset.X + (world.X - World.X) * Scale, Offset.Y + (world.Y - World.Y) * Scale);

        public Rect ToMap(Rect world)
            => new(ToMap(world.TopLeft), new Size(world.Width * Scale, world.Height * Scale));

        public Point ToWorld(Point map)
            => new(World.X + (map.X - Offset.X) / Scale, World.Y + (map.Y - Offset.Y) / Scale);
    }
}
