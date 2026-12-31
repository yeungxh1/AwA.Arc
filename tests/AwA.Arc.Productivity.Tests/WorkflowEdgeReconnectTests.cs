using AwA.Arc.Workflow;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Platform;
using AwAUI.UI;

namespace AwA.Arc.Productivity.Tests;

[Collection("ProductivityTheme")]
public sealed class WorkflowEdgeReconnectTests
{
    private static WorkflowGraph CreateReconnectGraph()
    {
        var graph = new WorkflowGraph();

        var srcA = new WorkflowNode("src-a", "Source A", 40, 80, 180, 80);
        srcA.AddInput("in", "In", WorkflowPortSide.Left, "json");
        srcA.AddOutput("out", "Out", WorkflowPortSide.Right, "json");

        var srcB = new WorkflowNode("src-b", "Source B", 40, 260, 180, 80);
        srcB.AddInput("in", "In", WorkflowPortSide.Left, "json");
        srcB.AddOutput("out", "Out", WorkflowPortSide.Right, "json");
        srcB.AddOutput("err", "Err", WorkflowPortSide.Right, "error");

        var tgtA = new WorkflowNode("tgt-a", "Target A", 420, 80, 180, 80);
        tgtA.AddInput("in", "In", WorkflowPortSide.Left, "json");
        tgtA.AddOutput("out", "Out", WorkflowPortSide.Right, "json");

        var tgtB = new WorkflowNode("tgt-b", "Target B", 420, 260, 180, 80);
        tgtB.AddInput("in", "In", WorkflowPortSide.Left, "json");
        tgtB.AddInput("err-in", "Err In", WorkflowPortSide.Left, "error");
        tgtB.AddOutput("out", "Out", WorkflowPortSide.Right, "json");

        var downstream = new WorkflowNode("down", "Downstream", 760, 160, 180, 80);
        downstream.AddInput("in", "In", WorkflowPortSide.Left, "json");
        downstream.AddOutput("out", "Out", WorkflowPortSide.Right, "json");

        graph.AddNode(srcA);
        graph.AddNode(srcB);
        graph.AddNode(tgtA);
        graph.AddNode(tgtB);
        graph.AddNode(downstream);

        var edge = new WorkflowEdge("src-a", "tgt-a", "out", "in", "edge-main", "Primary Flow")
        {
            Style = WorkflowEdgeStyle.Orthogonal,
            IsAnimated = true,
            State = WorkflowNodeState.Warning,
        };
        graph.AddEdge(edge);

        return graph;
    }

    private static Point PortClientPoint(ProductivityHost host, WorkflowCanvas canvas, WorkflowGraph graph, string nodeId, string portId)
    {
        var canvasEl = host.FindBySlot("arc-workflow-canvas")!;
        var canvasRect = canvasEl.GetBoundingClientRect();
        var node = graph.FindNode(nodeId)!;
        var port = node.FindPort(portId)!;
        var screen = canvas.WorldToScreen(node.GetPortWorldPosition(port));
        return new Point(canvasRect.Left + screen.X, canvasRect.Top + screen.Y);
    }

    private static Element FindEdgeHandle(ProductivityHost host, string edgeId, string end)
        => host.FindAllBySlot("arc-workflow-edge-handle")
            .Single(e => string.Equals(e.GetAttribute("data-edge-id"), edgeId, StringComparison.Ordinal)
                && string.Equals(e.GetAttribute("data-edge-end"), end, StringComparison.Ordinal));

    private static void DispatchDrag(
        ProductivityHost host,
        Point start,
        Point end,
        long pointerId = 10,
        bool release = true,
        Point? via = null)
    {
        var t = host.Clock.Now + TimeSpan.FromMilliseconds(16);
        host.Root.Input.DispatchPointer(new RawPointerEvent(
            RawPointerEventType.Move, PointerType.Mouse, pointerId, start,
            PointerButtons.None, PointerButtons.None, KeyModifiers.None, t));
        t += TimeSpan.FromMilliseconds(16);
        host.Root.Input.DispatchPointer(new RawPointerEvent(
            RawPointerEventType.Down, PointerType.Mouse, pointerId, start,
            PointerButtons.Left, PointerButtons.Left, KeyModifiers.None, t));
        host.Frame();

        if (via is { } mid)
        {
            t += TimeSpan.FromMilliseconds(16);
            host.Root.Input.DispatchPointer(new RawPointerEvent(
                RawPointerEventType.Move, PointerType.Mouse, pointerId, mid,
                PointerButtons.None, PointerButtons.Left, KeyModifiers.None, t));
            host.Frame();
        }

        t += TimeSpan.FromMilliseconds(16);
        host.Root.Input.DispatchPointer(new RawPointerEvent(
            RawPointerEventType.Move, PointerType.Mouse, pointerId, end,
            PointerButtons.None, PointerButtons.Left, KeyModifiers.None, t));
        host.Frame();

        if (release)
        {
            t += TimeSpan.FromMilliseconds(16);
            host.Root.Input.DispatchPointer(new RawPointerEvent(
                RawPointerEventType.Up, PointerType.Mouse, pointerId, end,
                PointerButtons.Left, PointerButtons.None, KeyModifiers.None, t));
            host.Frame();
        }
    }

    [Fact]
    public void SelectedEdge_RendersSourceAndTargetHandles_TargetEndDragCommitsAndPreservesMetadata()
    {
        using var host = new ProductivityHost(1100, 600);
        var graph = CreateReconnectGraph();
        var edge = graph.FindEdge("edge-main")!;

        WorkflowEdge? reconnected = null;
        WorkflowEdge? connected = null;
        var canvas = new WorkflowCanvas
        {
            Graph = graph,
            EdgeStyle = WorkflowEdgeStyle.Bezier,
            OnEdgeReconnected = e => reconnected = e,
            OnEdgeConnected = e => connected = e,
            Class = "w-full h-full",
        };
        host.Mount(new Div { Style = "width: 1100px; height: 600px; position: relative;", Children = [canvas] });

        // No handles while no edge is selected
        Assert.Empty(host.FindAllBySlot("arc-workflow-edge-handle"));

        // Selecting the edge renders both source and target endpoint handles
        graph.SelectEdge(edge.Id);
        host.Frame();
        var handles = host.FindAllBySlot("arc-workflow-edge-handle");
        Assert.Equal(2, handles.Count);

        var targetHandle = FindEdgeHandle(host, edge.Id, "target");
        var startPt = targetHandle.GetBoundingClientRect().Center;
        var destPt = PortClientPoint(host, canvas, graph, "tgt-b", "in");

        int undoBefore = graph.History.UndoCount;
        DispatchDrag(host, startPt, destPt, pointerId: 11);

        Assert.Same(edge, reconnected);
        Assert.Null(connected);
        Assert.Equal("src-a", edge.SourceNodeId);
        Assert.Equal("out", edge.SourcePortId);
        Assert.Equal("tgt-b", edge.TargetNodeId);
        Assert.Equal("in", edge.TargetPortId);
        Assert.Equal("edge-main", edge.Id);
        Assert.Equal("Primary Flow", edge.Label);
        Assert.Equal(WorkflowEdgeStyle.Orthogonal, edge.Style);
        Assert.True(edge.IsAnimated);
        Assert.Equal(WorkflowNodeState.Warning, edge.State);
        Assert.True(edge.IsSelected);
        Assert.Equal(undoBefore + 1, graph.History.UndoCount);
        Assert.Equal("Reconnect edge", graph.History.NextUndoLabel);
        Assert.False(canvas.IsReconnecting);
        Assert.False(canvas.HasActiveInteraction);
        Assert.Null(canvas.ActiveDraftConnection);
        Assert.Equal(-1, canvas.ActivePointerId);
    }

    [Fact]
    public void SourceEndDrag_CommitsOnlySourceEndpointAndPreservesFixedTargetAndMetadata()
    {
        using var host = new ProductivityHost(1100, 600);
        var graph = CreateReconnectGraph();
        var edge = graph.FindEdge("edge-main")!;

        WorkflowEdge? reconnected = null;
        var canvas = new WorkflowCanvas
        {
            Graph = graph,
            OnEdgeReconnected = e => reconnected = e,
            Class = "w-full h-full",
        };
        host.Mount(new Div { Style = "width: 1100px; height: 600px; position: relative;", Children = [canvas] });

        graph.SelectEdge(edge.Id);
        host.Frame();

        var sourceHandle = FindEdgeHandle(host, edge.Id, "source");
        var startPt = sourceHandle.GetBoundingClientRect().Center;
        var destPt = PortClientPoint(host, canvas, graph, "src-b", "out");

        int undoBefore = graph.History.UndoCount;
        DispatchDrag(host, startPt, destPt, pointerId: 12);

        Assert.Same(edge, reconnected);
        Assert.Equal("src-b", edge.SourceNodeId);
        Assert.Equal("out", edge.SourcePortId);
        Assert.Equal("tgt-a", edge.TargetNodeId);
        Assert.Equal("in", edge.TargetPortId);
        Assert.Equal("Primary Flow", edge.Label);
        Assert.Equal(WorkflowEdgeStyle.Orthogonal, edge.Style);
        Assert.True(edge.IsAnimated);
        Assert.Equal(WorkflowNodeState.Warning, edge.State);
        Assert.True(edge.IsSelected);
        Assert.Equal(undoBefore + 1, graph.History.UndoCount);
    }

    [Fact]
    public void InvalidTargets_ShowInvalidFeedbackAndRejectDirectionTypeSelfLoopDuplicateAndCycle()
    {
        using var host = new ProductivityHost(1100, 600);
        var graph = CreateReconnectGraph();
        // Add existing edges for duplicate & cycle checks:
        // src-a:out -> tgt-b:in (duplicate target for edge-main)
        // tgt-a:out -> down:in and down:out -> src-b:in (so connecting down -> src-a or tgt-a -> src-a creates cycle)
        graph.Connect("src-a", "tgt-b", "out", "in");
        graph.Connect("tgt-a", "down", "out", "in");
        var cycleEdge = graph.Connect("down", "src-b", "out", "in");

        var edge = graph.FindEdge("edge-main")!;
        int reconnectedCount = 0;
        var canvas = new WorkflowCanvas
        {
            Graph = graph,
            OnEdgeReconnected = _ => reconnectedCount++,
            Class = "w-full h-full",
        };
        host.Mount(new Div { Style = "width: 1100px; height: 600px; position: relative;", Children = [canvas] });

        graph.SelectEdge(edge.Id);
        host.Frame();

        void AssertInvalidTargetDrop(string handleEnd, string hoverNodeId, string hoverPortId, long pointerId)
        {
            var handle = FindEdgeHandle(host, edge.Id, handleEnd);
            var startPt = handle.GetBoundingClientRect().Center;
            var invalidPt = PortClientPoint(host, canvas, graph, hoverNodeId, hoverPortId);
            int undoBefore = graph.History.UndoCount;

            DispatchDrag(host, startPt, invalidPt, pointerId: pointerId, release: false);

            Assert.True(canvas.IsReconnecting);
            Assert.NotNull(canvas.ActiveDraftConnection);
            Assert.Equal(hoverNodeId, canvas.ActiveDraftConnection!.Value.HoverTargetNodeId);
            Assert.Equal(hoverPortId, canvas.ActiveDraftConnection!.Value.HoverTargetPortId);
            Assert.False(canvas.ActiveDraftConnection!.Value.IsTargetValid);

            // Release pointer over invalid target: must leave edge & history untouched
            var upTime = host.Clock.Now + TimeSpan.FromMilliseconds(80);
            host.Root.Input.DispatchPointer(new RawPointerEvent(
                RawPointerEventType.Up, PointerType.Mouse, pointerId, invalidPt,
                PointerButtons.Left, PointerButtons.None, KeyModifiers.None, upTime));
            host.Frame();

            Assert.False(canvas.IsReconnecting);
            Assert.Null(canvas.ActiveDraftConnection);
            Assert.Equal(0, reconnectedCount);
            Assert.Equal(undoBefore, graph.History.UndoCount);
            Assert.Equal("src-a", edge.SourceNodeId);
            Assert.Equal("out", edge.SourcePortId);
            Assert.Equal("tgt-a", edge.TargetNodeId);
            Assert.Equal("in", edge.TargetPortId);
            Assert.True(edge.IsSelected);
        }

        // 1. Invalid direction: dragging target handle onto an Output port (tgt-b:out)
        AssertInvalidTargetDrop("target", "tgt-b", "out", pointerId: 20);

        // 2. Incompatible data type: json -> error (tgt-b:err-in)
        AssertInvalidTargetDrop("target", "tgt-b", "err-in", pointerId: 21);

        // 3. Self-loop: dragging target handle of src-a -> tgt-a onto src-a:in
        AssertInvalidTargetDrop("target", "src-a", "in", pointerId: 22);

        // 4. Duplicate edge: src-a:out -> tgt-b:in already exists
        AssertInvalidTargetDrop("target", "tgt-b", "in", pointerId: 23);

        // 5. Cycle creation: src-a -> tgt-a -> down -> src-b; dragging source handle of edge-main
        //    to down:out would create down -> tgt-a -> down cycle
        AssertInvalidTargetDrop("source", "down", "out", pointerId: 24);

        // 6. Invalid direction on source handle: dragging source handle onto an Input port (src-b:in)
        AssertInvalidTargetDrop("source", "src-b", "in", pointerId: 25);

        Assert.NotNull(cycleEdge);
    }

    [Fact]
    public void DroppingOnOriginalEndpointOrWithoutMovement_IsNoOpWithNoHistoryEntry()
    {
        using var host = new ProductivityHost(1100, 600);
        var graph = CreateReconnectGraph();
        var edge = graph.FindEdge("edge-main")!;

        int reconnectedCount = 0;
        var canvas = new WorkflowCanvas
        {
            Graph = graph,
            OnEdgeReconnected = _ => reconnectedCount++,
            Class = "w-full h-full",
        };
        host.Mount(new Div { Style = "width: 1100px; height: 600px; position: relative;", Children = [canvas] });

        graph.SelectEdge(edge.Id);
        host.Frame();

        var targetHandle = FindEdgeHandle(host, edge.Id, "target");
        var origPt = targetHandle.GetBoundingClientRect().Center;

        // 1. Click with zero movement
        int undoBefore = graph.History.UndoCount;
        int versionBefore = graph.Version;
        DispatchDrag(host, origPt, origPt, pointerId: 30);

        Assert.Equal(0, reconnectedCount);
        Assert.Equal(undoBefore, graph.History.UndoCount);
        Assert.Equal(versionBefore, graph.Version);
        Assert.Equal("tgt-a", edge.TargetNodeId);
        Assert.Equal("in", edge.TargetPortId);
        Assert.True(edge.IsSelected);

        // 2. Drag far away and back onto the original target port
        var awayPt = new Point(origPt.X + 80f, origPt.Y + 90f);
        DispatchDrag(host, origPt, origPt, pointerId: 31, via: awayPt);

        Assert.Equal(0, reconnectedCount);
        Assert.Equal(undoBefore, graph.History.UndoCount);
        Assert.Equal(versionBefore, graph.Version);
        Assert.Equal("tgt-a", edge.TargetNodeId);
        Assert.Equal("in", edge.TargetPortId);
        Assert.False(canvas.IsReconnecting);
        Assert.Null(canvas.ActiveDraftConnection);
    }

    [Fact]
    public void EscapePointerCancelLockAndGraphSwapMidDrag_CancelCleanlyWithoutLeakedState()
    {
        using var host = new ProductivityHost(1100, 600);
        var graph = CreateReconnectGraph();
        var edge = graph.FindEdge("edge-main")!;

        int reconnectedCount = 0;
        var canvas = new WorkflowCanvas
        {
            Graph = graph,
            OnEdgeReconnected = _ => reconnectedCount++,
            Class = "w-full h-full",
        };
        host.Mount(new Div { Style = "width: 1100px; height: 600px; position: relative;", Children = [canvas] });

        graph.SelectEdge(edge.Id);
        host.Frame();

        var validDest = PortClientPoint(host, canvas, graph, "tgt-b", "in");
        int undoBefore = graph.History.UndoCount;

        // 1. Escape cancels mid-drag over a valid target port
        var startPt = FindEdgeHandle(host, edge.Id, "target").GetBoundingClientRect().Center;
        DispatchDrag(host, startPt, validDest, pointerId: 40, release: false);
        Assert.True(canvas.IsReconnecting);
        Assert.True(canvas.ActiveDraftConnection?.IsTargetValid ?? false);

        host.Root.Input.DispatchKey(new RawKeyEvent(
            RawKeyEventType.Down, PhysicalKey.Escape, KeyModifiers.None, false, 0,
            host.Clock.Now + TimeSpan.FromMilliseconds(100), "Escape"));
        host.Frame();

        Assert.False(canvas.IsReconnecting);
        Assert.False(canvas.HasActiveInteraction);
        Assert.Null(canvas.ActiveDraftConnection);
        Assert.Equal(-1, canvas.ActivePointerId);
        Assert.Equal("tgt-a", edge.TargetNodeId);
        Assert.Equal(undoBefore, graph.History.UndoCount);

        // 2. PointerCancel cancels mid-drag
        startPt = FindEdgeHandle(host, edge.Id, "target").GetBoundingClientRect().Center;
        DispatchDrag(host, startPt, validDest, pointerId: 41, release: false);
        Assert.True(canvas.IsReconnecting);

        host.Root.Input.DispatchPointer(new RawPointerEvent(
            RawPointerEventType.Cancel, PointerType.Mouse, 41, validDest,
            PointerButtons.None, PointerButtons.None, KeyModifiers.None,
            host.Clock.Now + TimeSpan.FromMilliseconds(120)));
        host.Frame();

        Assert.False(canvas.IsReconnecting);
        Assert.False(canvas.HasActiveInteraction);
        Assert.Null(canvas.ActiveDraftConnection);
        Assert.Equal(-1, canvas.ActivePointerId);
        Assert.Equal("tgt-a", edge.TargetNodeId);
        Assert.Equal(undoBefore, graph.History.UndoCount);

        // 3. Locking canvas mid-drag cancels cleanly and hides handles while locked
        startPt = FindEdgeHandle(host, edge.Id, "target").GetBoundingClientRect().Center;
        DispatchDrag(host, startPt, validDest, pointerId: 42, release: false);
        Assert.True(canvas.IsReconnecting);

        canvas.SetLocked(true);
        host.Frame();

        Assert.False(canvas.IsReconnecting);
        Assert.False(canvas.HasActiveInteraction);
        Assert.Null(canvas.ActiveDraftConnection);
        Assert.Equal(-1, canvas.ActivePointerId);
        Assert.Empty(host.FindAllBySlot("arc-workflow-edge-handle"));

        // PointerUp arriving after lock must remain a no-op
        host.Root.Input.DispatchPointer(new RawPointerEvent(
            RawPointerEventType.Up, PointerType.Mouse, 42, validDest,
            PointerButtons.Left, PointerButtons.None, KeyModifiers.None,
            host.Clock.Now + TimeSpan.FromMilliseconds(140)));
        host.Frame();
        Assert.Equal("tgt-a", edge.TargetNodeId);

        // Unlock restores handles
        canvas.SetLocked(false);
        host.Frame();
        Assert.Equal(2, host.FindAllBySlot("arc-workflow-edge-handle").Count);

        // 4. Replacing Graph mid-drag cancels cleanly without mutating old or new graph
        var replacementGraph = CreateReconnectGraph();
        var replacementEdge = replacementGraph.FindEdge("edge-main")!;
        int replacementUndoBefore = replacementGraph.History.UndoCount;

        startPt = FindEdgeHandle(host, edge.Id, "target").GetBoundingClientRect().Center;
        DispatchDrag(host, startPt, validDest, pointerId: 43, release: false);
        Assert.True(canvas.IsReconnecting);

        canvas.Graph = replacementGraph;
        // Dispatch pointer up immediately (even before a frame rebuild) to verify immediate guard
        host.Root.Input.DispatchPointer(new RawPointerEvent(
            RawPointerEventType.Up, PointerType.Mouse, 43, validDest,
            PointerButtons.Left, PointerButtons.None, KeyModifiers.None,
            host.Clock.Now + TimeSpan.FromMilliseconds(160)));
        host.Frame();

        Assert.False(canvas.IsReconnecting);
        Assert.False(canvas.HasActiveInteraction);
        Assert.Null(canvas.ActiveDraftConnection);
        Assert.Equal(-1, canvas.ActivePointerId);
        Assert.Equal(0, reconnectedCount);
        Assert.Equal("tgt-a", edge.TargetNodeId);
        Assert.Equal("tgt-a", replacementEdge.TargetNodeId);
        Assert.Equal(undoBefore, graph.History.UndoCount);
        Assert.Equal(replacementUndoBefore, replacementGraph.History.UndoCount);
    }

    [Fact]
    public void ZoomedAndPannedCanvas_PositionsHandlesAccuratelyAndSupportsReconnectWithZeroPanZoomRebuilds()
    {
        using var host = new ProductivityHost(1100, 650);
        var graph = CreateReconnectGraph();
        var edge = graph.FindEdge("edge-main")!;
        graph.SelectEdge(edge.Id);

        var canvas = new WorkflowCanvas
        {
            Graph = graph,
            Class = "w-full h-full",
        };
        host.Mount(new Div { Style = "width: 1100px; height: 650px; position: relative;", Children = [canvas] });

        int buildsBeforePanZoom = canvas.BuildCount;
        canvas.SetZoom(1.35);
        canvas.SetPan(95, -35);
        host.Frame();

        // Imperative pan/zoom handle update must not trigger extra VDOM rebuilds
        Assert.Equal(buildsBeforePanZoom, canvas.BuildCount);

        void AssertHandleGeometry()
        {
            var expectedSrc = PortClientPoint(host, canvas, graph, edge.SourceNodeId, edge.SourcePortId!);
            var expectedTgt = PortClientPoint(host, canvas, graph, edge.TargetNodeId, edge.TargetPortId!);
            var srcRect = FindEdgeHandle(host, edge.Id, "source").GetBoundingClientRect();
            var tgtRect = FindEdgeHandle(host, edge.Id, "target").GetBoundingClientRect();

            Assert.InRange(srcRect.Center.X, expectedSrc.X - 1.5f, expectedSrc.X + 1.5f);
            Assert.InRange(srcRect.Center.Y, expectedSrc.Y - 1.5f, expectedSrc.Y + 1.5f);
            Assert.InRange(tgtRect.Center.X, expectedTgt.X - 1.5f, expectedTgt.X + 1.5f);
            Assert.InRange(tgtRect.Center.Y, expectedTgt.Y - 1.5f, expectedTgt.Y + 1.5f);
        }

        AssertHandleGeometry();

        // Reconnect target handle while zoomed and panned
        var startPt = FindEdgeHandle(host, edge.Id, "target").GetBoundingClientRect().Center;
        var destPt = PortClientPoint(host, canvas, graph, "tgt-b", "in");
        DispatchDrag(host, startPt, destPt, pointerId: 50);

        Assert.Equal("tgt-b", edge.TargetNodeId);
        Assert.Equal("in", edge.TargetPortId);

        // After reconnect, handle must move accurately to tgt-b:in (no stale imperative pan/zoom override)
        AssertHandleGeometry();

        // Zoom out & pan again and verify handle geometry stays accurate
        canvas.SetZoom(0.65);
        canvas.SetPan(40, 60);
        host.Frame();
        AssertHandleGeometry();
    }

    [Fact]
    public void ReconnectEdge_UndoRedoAndJsonRoundTrip_RemainConsistent()
    {
        using var host = new ProductivityHost(1100, 600);
        var graph = CreateReconnectGraph();
        var edge = graph.FindEdge("edge-main")!;
        graph.SelectEdge(edge.Id);

        var canvas = new WorkflowCanvas
        {
            Graph = graph,
            Class = "w-full h-full",
        };
        host.Mount(new Div { Style = "width: 1100px; height: 600px; position: relative;", Children = [canvas] });

        string jsonBefore = graph.ExportJson();
        int undoBefore = graph.History.UndoCount;

        var startPt = FindEdgeHandle(host, edge.Id, "target").GetBoundingClientRect().Center;
        var destPt = PortClientPoint(host, canvas, graph, "tgt-b", "in");
        DispatchDrag(host, startPt, destPt, pointerId: 60);

        Assert.Equal(undoBefore + 1, graph.History.UndoCount);
        string jsonAfter = graph.ExportJson();
        Assert.NotEqual(jsonBefore, jsonAfter);

        // Import reconnected JSON and verify endpoints & properties
        var importedAfter = WorkflowGraph.ImportJson(jsonAfter);
        var importedEdge = importedAfter.FindEdge("edge-main")!;
        Assert.Equal("src-a", importedEdge.SourceNodeId);
        Assert.Equal("out", importedEdge.SourcePortId);
        Assert.Equal("tgt-b", importedEdge.TargetNodeId);
        Assert.Equal("in", importedEdge.TargetPortId);
        Assert.Equal("Primary Flow", importedEdge.Label);
        Assert.Equal(WorkflowEdgeStyle.Orthogonal, importedEdge.Style);
        Assert.True(importedEdge.IsAnimated);
        Assert.Equal(WorkflowNodeState.Warning, importedEdge.State);

        // Single atomic Undo restores original endpoints and JSON
        Assert.True(canvas.Undo());
        host.Frame();
        Assert.Equal("src-a", edge.SourceNodeId);
        Assert.Equal("tgt-a", edge.TargetNodeId);
        Assert.Equal(jsonBefore, graph.ExportJson());

        // Single atomic Redo reapplies reconnected endpoints and JSON
        Assert.True(canvas.Redo());
        host.Frame();
        Assert.Equal("src-a", edge.SourceNodeId);
        Assert.Equal("tgt-b", edge.TargetNodeId);
        Assert.Equal(jsonAfter, graph.ExportJson());
    }

    [Fact]
    public void Regression_NewEdgeCreationSelectionDeleteAndCustomEdgeRenderers_ContinueWorking()
    {
        using var host = new ProductivityHost(1100, 600);
        var graph = CreateReconnectGraph();
        var edge = graph.FindEdge("edge-main")!;

        WorkflowEdge? connected = null;
        WorkflowEdge? reconnected = null;
        WorkflowEdge? clicked = null;
        var seenColorsDuringReconnect = new List<Color>();

        var canvas = new WorkflowCanvas
        {
            Graph = graph,
            OnEdgeConnected = e => connected = e,
            OnEdgeReconnected = e => reconnected = e,
            OnEdgeClick = e => clicked = e,
            EdgeRenderer = ctx =>
            {
                if (ctx.IsWirePass && string.Equals(ctx.Edge.Id, edge.Id, StringComparison.Ordinal))
                {
                    seenColorsDuringReconnect.Add(ctx.Color);
                }
                return false;
            },
            EdgeLabelRenderer = ctx => new Span
            {
                Class = "text-[10px]",
                Children = [new Text($"Custom:{ctx.Edge.Id}")],
            },
            Class = "w-full h-full",
        };
        host.Mount(new Div { Style = "width: 1100px; height: 600px; position: relative;", Children = [canvas] });

        // 1. Creating a brand-new edge from unselected port src-b:out -> tgt-b:in still works
        var newStart = PortClientPoint(host, canvas, graph, "src-b", "out");
        var newEnd = PortClientPoint(host, canvas, graph, "tgt-b", "in");
        DispatchDrag(host, newStart, newEnd, pointerId: 70);

        Assert.NotNull(connected);
        Assert.Null(reconnected);
        Assert.Equal(2, graph.Edges.Count);
        Assert.Equal("src-b", connected!.SourceNodeId);
        Assert.Equal("tgt-b", connected.TargetNodeId);

        // 2. Clicking on edge-main's wire midpoint still selects it and fires OnEdgeClick
        var srcPos = PortClientPoint(host, canvas, graph, "src-a", "out");
        var tgtPos = PortClientPoint(host, canvas, graph, "tgt-a", "in");
        var midPt = new Point((srcPos.X + tgtPos.X) * 0.5f, (srcPos.Y + tgtPos.Y) * 0.5f);
        host.ClickPoint(midPt);

        Assert.Same(edge, clicked);
        Assert.True(edge.IsSelected);
        Assert.Equal(2, host.FindAllBySlot("arc-workflow-edge-handle").Count);

        // 3. Headless software render while actively reconnecting paints dimmed original + live draft wire
        seenColorsDuringReconnect.Clear();
        var handlePt = FindEdgeHandle(host, edge.Id, "target").GetBoundingClientRect().Center;
        var downPt = PortClientPoint(host, canvas, graph, "down", "in");
        DispatchDrag(host, handlePt, downPt, pointerId: 71, release: false);

        using var bmp = host.RenderBitmap(Color.White);
        Assert.True(ProductivityHost.CountNonColorPixels(bmp, Color.White) > 2000);
        Assert.Contains(seenColorsDuringReconnect, c => c.A < 0.5f);

        // Release to commit reconnect to downstream node
        host.Root.Input.DispatchPointer(new RawPointerEvent(
            RawPointerEventType.Up, PointerType.Mouse, 71, downPt,
            PointerButtons.Left, PointerButtons.None, KeyModifiers.None,
            host.Clock.Now + TimeSpan.FromMilliseconds(200)));
        host.Frame();
        Assert.Same(edge, reconnected);
        Assert.Equal("down", edge.TargetNodeId);

        // Custom edge label renderer still renders for all edges
        var labels = host.FindAllBySlot("arc-workflow-edge-label");
        Assert.Equal(2, labels.Count);

        // 4. Deleting selected edge removes edge and clears endpoint handles
        host.Root.Input.DispatchKey(new RawKeyEvent(
            RawKeyEventType.Down, PhysicalKey.Delete, KeyModifiers.None, false, 0,
            host.Clock.Now + TimeSpan.FromMilliseconds(220), "Delete"));
        host.Frame();

        Assert.Null(graph.FindEdge("edge-main"));
        Assert.Empty(host.FindAllBySlot("arc-workflow-edge-handle"));
    }
}
