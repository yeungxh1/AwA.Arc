using AwA.Arc.Workflow;
using AwAUI;
using AwAUI.Platform;
using AwAUI.UI;

namespace AwA.Arc.Productivity.Tests;

[Collection("ProductivityTheme")]
public sealed class WorkflowTests
{
    private static WorkflowGraph CreateSamplePipeline()
    {
        var graph = new WorkflowGraph();

        var trigger = new WorkflowNode
        {
            Id = "trigger",
            Title = "Webhook Trigger",
            Category = "Input",
            X = 40,
            Y = 120,
            State = WorkflowNodeState.Succeeded,
            Ports = [new WorkflowPort { Id = "out", Label = "Payload", Direction = WorkflowPortDirection.Output, Side = WorkflowPortSide.Right, DataType = "json" }],
        };
        var transform = new WorkflowNode
        {
            Id = "transform",
            Title = "Parse JSON",
            Category = "Transform",
            X = 320,
            Y = 80,
            State = WorkflowNodeState.Running,
            Ports =
            [
                new WorkflowPort { Id = "in", Label = "In", Direction = WorkflowPortDirection.Input, Side = WorkflowPortSide.Left, DataType = "json" },
                new WorkflowPort { Id = "ok", Label = "Valid", Direction = WorkflowPortDirection.Output, Side = WorkflowPortSide.Right, DataType = "record" },
                new WorkflowPort { Id = "err", Label = "Error", Direction = WorkflowPortDirection.Output, Side = WorkflowPortSide.Right, DataType = "error" },
            ],
        };
        var notify = new WorkflowNode
        {
            Id = "notify",
            Title = "Send Alert",
            Category = "Action",
            X = 640,
            Y = 180,
            State = WorkflowNodeState.Idle,
            Ports = [new WorkflowPort { Id = "in", Label = "In", Direction = WorkflowPortDirection.Input, Side = WorkflowPortSide.Left, DataType = "record" }],
        };

        graph.AddNode(trigger);
        graph.AddNode(transform);
        graph.AddNode(notify);
        graph.Connect("trigger", "transform", "out", "in");
        graph.Connect("transform", "notify", "ok", "in");
        return graph;
    }

    [Fact]
    public void WorkflowGraph_ValidatesConnections_RejectsSelfLoopDuplicatesAndCycles()
    {
        var graph = CreateSamplePipeline();
        Assert.Equal(3, graph.Nodes.Count);
        Assert.Equal(2, graph.Edges.Count);

        // Self-loop rejected
        Assert.False(graph.CanConnect("transform", "ok", "transform", "in", out _));

        // Duplicate connection rejected
        Assert.False(graph.CanConnect("trigger", "out", "transform", "in", out _));

        // Type mismatch rejected ("error" -> "record")
        Assert.False(graph.CanConnect("transform", "err", "notify", "in", out _));

        // Cycle rejected when AllowCycles == false
        var triggerNode = graph.FindNode("trigger")!;
        triggerNode.AddPort(new WorkflowPort { Id = "loop-in", Direction = WorkflowPortDirection.Input, Side = WorkflowPortSide.Left, DataType = "any" });
        var notifyNode = graph.FindNode("notify")!;
        notifyNode.AddPort(new WorkflowPort { Id = "loop-out", Direction = WorkflowPortDirection.Output, Side = WorkflowPortSide.Right, DataType = "any" });

        Assert.False(graph.AllowCycles);
        Assert.False(graph.CanConnect("notify", "loop-out", "trigger", "loop-in", out _));

        // Allowed when AllowCycles == true
        graph.AllowCycles = true;
        Assert.True(graph.CanConnect("notify", "loop-out", "trigger", "loop-in", out _));
    }

    [Fact]
    public void WorkflowHistory_UndoRedoAndBatchedTransactions()
    {
        var graph = CreateSamplePipeline();
        Assert.True(graph.History.CanUndo);

        var extra = new WorkflowNode
        {
            Id = "audit",
            Title = "Audit Log",
            X = 640,
            Y = 40,
            Ports = [new WorkflowPort { Id = "in", Direction = WorkflowPortDirection.Input, Side = WorkflowPortSide.Left }],
        };
        graph.AddNode(extra);
        Assert.Equal(4, graph.Nodes.Count);

        Assert.True(graph.History.Undo());
        Assert.Equal(3, graph.Nodes.Count);
        Assert.Null(graph.FindNode("audit"));

        Assert.True(graph.History.Redo());
        Assert.Equal(4, graph.Nodes.Count);
        Assert.NotNull(graph.FindNode("audit"));

        // Batched move transaction collapses into 1 undo step
        double origX = graph.FindNode("trigger")!.X;
        graph.History.BeginTransaction("Move nodes");
        graph.MoveNode("trigger", origX + 120, 200);
        graph.MoveNode("transform", 500, 240);
        graph.History.Commit();

        Assert.Equal(origX + 120, graph.FindNode("trigger")!.X);
        Assert.True(graph.History.Undo());
        Assert.Equal(origX, graph.FindNode("trigger")!.X);
    }

    [Fact]
    public void WorkflowAutoLayout_ArrangesLeftToRightAndTopToBottom()
    {
        var graph = CreateSamplePipeline();
        // Scramble initial positions
        graph.MoveNode("trigger", 500, 500, recordHistory: false);
        graph.MoveNode("transform", 10, 10, recordHistory: false);
        graph.MoveNode("notify", 50, 300, recordHistory: false);

        var ltr = WorkflowAutoLayout.Apply(graph, new WorkflowAutoLayoutOptions
        {
            Direction = WorkflowLayoutDirection.LeftToRight,
            SnapToGrid = true,
            GridSize = 20,
        });
        Assert.Equal(3, ltr.RankCount);
        Assert.True(graph.FindNode("trigger")!.X < graph.FindNode("transform")!.X);
        Assert.True(graph.FindNode("transform")!.X < graph.FindNode("notify")!.X);

        var ttb = WorkflowAutoLayout.Apply(graph, new WorkflowAutoLayoutOptions
        {
            Direction = WorkflowLayoutDirection.TopToBottom,
        });
        Assert.Equal(3, ttb.RankCount);
        Assert.True(graph.FindNode("trigger")!.Y < graph.FindNode("transform")!.Y);
        Assert.True(graph.FindNode("transform")!.Y < graph.FindNode("notify")!.Y);
    }

    [Fact]
    public void WorkflowGraph_ClipboardAndAotJsonRoundTrip()
    {
        var graph = CreateSamplePipeline();
        graph.SelectNode("trigger");
        graph.SelectNode("transform", additive: true);
        var copied = graph.CopySelection();
        var pasted = graph.Paste(copied, 40, 40);
        Assert.Equal(2, pasted.Count);
        Assert.Equal(5, graph.Nodes.Count);
        Assert.Equal(3, graph.Edges.Count); // internal edge between trigger & transform cloned

        string json = graph.ExportJson(indented: true);
        Assert.True(WorkflowGraph.TryImportJson(json, out var imported));
        Assert.NotNull(imported);
        Assert.Equal(graph.Nodes.Count, imported!.Nodes.Count);
        Assert.Equal(graph.Edges.Count, imported.Edges.Count);
    }

    [Fact]
    public void WorkflowCanvas_MinimapAndZoomControls_HeadlessSoftwareRender()
    {
        using var host = new ProductivityHost(1200, 720);
        var graph = CreateSamplePipeline();
        var canvas = new WorkflowCanvas
        {
            Graph = graph,
            GridStyle = WorkflowGridStyle.Dots,
            EdgeStyle = WorkflowEdgeStyle.Bezier,
            Class = "w-full h-full",
        };
        var minimap = new WorkflowMinimap { Target = canvas };
        var zoomControls = new WorkflowZoomControls { Target = canvas };

        canvas.Overlay =
        [
            new Div
            {
                Class = "absolute bottom-4 left-4",
                Children = [zoomControls],
            },
            new Div
            {
                Class = "absolute bottom-4 right-4",
                Children = [minimap],
            },
        ];

        host.Mount(new Div { Style = "width: 1200px; height: 720px; position: relative;", Children = [canvas] });

        // Test coordinate conversion round-trip & zoom controls
        var worldPt = new Point(250f, 180f);
        var screenPt = canvas.WorldToScreen(worldPt);
        var backToWorld = canvas.ScreenToWorld(screenPt);
        Assert.InRange(Math.Abs(backToWorld.X - worldPt.X), 0f, 0.1f);
        Assert.InRange(Math.Abs(backToWorld.Y - worldPt.Y), 0f, 0.1f);

        using var bmp = host.RenderBitmap(Color.White);
        int painted = ProductivityHost.CountNonColorPixels(bmp, Color.White);
        Assert.True(painted > 4000, $"Expected WorkflowCanvas + Minimap + ZoomControls to paint, got {painted} pixels.");
    }

    [Fact]
    public void WorkflowCanvas_OffscreenEdgesAndRunningBadgesWaitForLayout()
    {
        const string name = "AwA.Arc.PauseOffscreenDemos";
        bool previous = AppContext.TryGetSwitch(name, out bool value) && value;
        AppContext.SetSwitch(name, true);
        try
        {
            using var host = new ProductivityHost(1200, 360);
            var chart = new WorkflowCanvas { Graph = CreateSamplePipeline(), Class = "w-full h-full" };
            host.Mount(new Div
            {
                Style = "position: absolute; top: 550px; width: 1150px; height: 670px;",
                Children = [chart],
            });
            void Advance()
            {
                host.Clock.Advance(TimeSpan.FromMilliseconds(150));
                host.Frame();
            }
            Advance();
            Assert.Equal(0, host.Clock.PendingCount);
            host.Resize(1200, 1300);
            Advance();
            Assert.True(host.Clock.PendingCount >= 2); // Both edge pulses and the running node's icon.
            host.Resize(1200, 360);
            Advance();
            Assert.Equal(0, host.Clock.PendingCount);
            host.Root.Mount(new Div());
            host.Resize(1200, 1300);
            Advance();
            Assert.Equal(0, host.Clock.PendingCount);
        }
        finally
        {
            AppContext.SetSwitch(name, previous);
        }
    }

    [Fact]
    public void WorkflowCanvas_RunningEdgeAnimationPanZoomNodeDragAndMarquee_ZeroRebuilds()
    {
        using var host = new ProductivityHost(1200, 720);
        var graph = CreateSamplePipeline(); // 'transform' node is Running -> 30fps animated edge dots active
        graph.SelectNode("trigger"); // pre-select so drag doesn't change selection
        var canvas = new WorkflowCanvas
        {
            Graph = graph,
            GridStyle = WorkflowGridStyle.Dots,
            EdgeStyle = WorkflowEdgeStyle.Bezier,
            Class = "w-full h-full",
        };
        host.Mount(new Div { Style = "width: 1200px; height: 720px; position: relative;", Children = [canvas] });

        var canvasEl = host.FindBySlot("arc-workflow-canvas")!;
        var canvasRect = canvasEl.GetBoundingClientRect();
        int baseBuilds = canvas.BuildCount;

        // 1. 30fps running-edge animation ticks (10 ticks = ~330ms): ZERO VDOM rebuilds!
        for (int i = 0; i < 10; i++)
        {
            host.Clock.Advance(TimeSpan.FromMilliseconds(34));
            host.Frame();
        }
        Assert.Equal(baseBuilds, canvas.BuildCount);

        // 2. Canvas panning (20 pointer moves on empty canvas area): ZERO VDOM rebuilds!
        double startPanX = canvas.PanX;
        double startPanY = canvas.PanY;
        var emptyPt = new Point(canvasRect.Left + 1000f, canvasRect.Top + 600f);
        TimeSpan t = TimeSpan.FromMilliseconds(400);
        host.Root.Input.DispatchPointer(new RawPointerEvent(
            RawPointerEventType.Down, PointerType.Mouse, 1, emptyPt,
            PointerButtons.Left, PointerButtons.Left, KeyModifiers.None, t));
        host.Frame();
        for (int i = 1; i <= 20; i++)
        {
            t += TimeSpan.FromMilliseconds(16);
            host.Root.Input.DispatchPointer(new RawPointerEvent(
                RawPointerEventType.Move, PointerType.Mouse, 1, new Point(emptyPt.X - i * 4f, emptyPt.Y - i * 2f),
                PointerButtons.None, PointerButtons.Left, KeyModifiers.None, t));
            host.Frame();
        }
        t += TimeSpan.FromMilliseconds(16);
        host.Root.Input.DispatchPointer(new RawPointerEvent(
            RawPointerEventType.Up, PointerType.Mouse, 1, new Point(emptyPt.X - 80f, emptyPt.Y - 40f),
            PointerButtons.Left, PointerButtons.None, KeyModifiers.None, t));
        host.Frame();

        Assert.Equal(baseBuilds, canvas.BuildCount);
        Assert.True(Math.Abs(canvas.PanX - (startPanX - 80.0)) < 2.0, $"Expected PanX ~ {startPanX - 80.0}, got {canvas.PanX}");
        Assert.True(Math.Abs(canvas.PanY - (startPanY - 40.0)) < 2.0, $"Expected PanY ~ {startPanY - 40.0}, got {canvas.PanY}");

        // 3. Wheel zoom (5 steps): ZERO VDOM rebuilds!
        double zoomBefore = canvas.Zoom;
        for (int i = 0; i < 5; i++)
        {
            t += TimeSpan.FromMilliseconds(16);
            host.Root.Input.DispatchPointer(new RawPointerEvent(
                RawPointerEventType.Wheel, PointerType.Mouse, 1, canvasRect.Center,
                PointerButtons.None, PointerButtons.None, KeyModifiers.None, t,
                wheelDeltaY: 120f, preciseWheel: false));
            host.Frame();
        }
        Assert.Equal(baseBuilds, canvas.BuildCount);
        Assert.True(canvas.Zoom > zoomBefore + 0.1, $"Expected wheel zoom to increase from {zoomBefore:0.##}, got {canvas.Zoom:0.##}");

        // 4. Node dragging (20 moves): ZERO VDOM rebuilds during drag, commits once on pointer up!
        canvas.ResetZoom();
        canvas.SetPan(0, 0);
        host.Frame();
        var triggerNode = graph.FindNode("trigger")!;
        double origNodeX = triggerNode.X;
        double origNodeY = triggerNode.Y;
        var triggerEl = host.FindAll(e => e.GetAttribute("data-node-id") == "trigger").First();
        var origRect = triggerEl.GetBoundingClientRect();
        var nodePt = origRect.Center;

        t += TimeSpan.FromMilliseconds(16);
        host.Root.Input.DispatchPointer(new RawPointerEvent(
            RawPointerEventType.Down, PointerType.Mouse, 2, nodePt,
            PointerButtons.Left, PointerButtons.Left, KeyModifiers.None, t));
        host.Frame();
        int buildsAfterNodeDown = canvas.BuildCount;
        for (int i = 1; i <= 20; i++)
        {
            t += TimeSpan.FromMilliseconds(16);
            host.Root.Input.DispatchPointer(new RawPointerEvent(
                RawPointerEventType.Move, PointerType.Mouse, 2, new Point(nodePt.X + i * 3f, nodePt.Y + i * 2f),
                PointerButtons.None, PointerButtons.Left, KeyModifiers.None, t));
            host.Frame();
        }
        Assert.Equal(buildsAfterNodeDown, canvas.BuildCount);
        Assert.True(triggerNode.X > origNodeX + 20.0, $"Expected live dragged node X > {origNodeX + 20.0}, got {triggerNode.X}");

        t += TimeSpan.FromMilliseconds(16);
        host.Root.Input.DispatchPointer(new RawPointerEvent(
            RawPointerEventType.Up, PointerType.Mouse, 2, new Point(nodePt.X + 60f, nodePt.Y + 40f),
            PointerButtons.Left, PointerButtons.None, KeyModifiers.None, t));
        host.Frame();

        // Rendered card must remain at the dropped coordinates instead of snapping back when drag overrides clear (issue #28)
        var droppedEl = host.FindAll(e => e.GetAttribute("data-node-id") == "trigger").First();
        var droppedRect = droppedEl.GetBoundingClientRect();
        double expectedDeltaX = triggerNode.X - origNodeX;
        double expectedDeltaY = triggerNode.Y - origNodeY;
        Assert.InRange(droppedRect.Left - origRect.Left, expectedDeltaX - 1.5, expectedDeltaX + 1.5);
        Assert.InRange(droppedRect.Top - origRect.Top, expectedDeltaY - 1.5, expectedDeltaY + 1.5);

        // Undo reverts both the model and rendered card position cleanly
        Assert.True(graph.History.Undo());
        host.Frame();
        Assert.Equal(origNodeX, triggerNode.X, 1);
        Assert.Equal(origNodeY, triggerNode.Y, 1);
        var undoneRect = host.FindAll(e => e.GetAttribute("data-node-id") == "trigger").First().GetBoundingClientRect();
        Assert.InRange(undoneRect.Left, origRect.Left - 1.5, origRect.Left + 1.5);
        Assert.InRange(undoneRect.Top, origRect.Top - 1.5, origRect.Top + 1.5);

        // Programmatic in-place node mutation + NotifyChanged refreshes card coordinates, text, and state
        triggerNode.X = origNodeX + 90.0;
        triggerNode.Y = origNodeY + 45.0;
        triggerNode.Title = "Updated Trigger";
        triggerNode.State = WorkflowNodeState.Succeeded;
        graph.NotifyChanged();
        host.Frame();
        var updatedEl = host.FindAll(e => e.GetAttribute("data-node-id") == "trigger").First();
        var updatedRect = updatedEl.GetBoundingClientRect();
        Assert.InRange(updatedRect.Left - origRect.Left, 88.5, 91.5);
        Assert.InRange(updatedRect.Top - origRect.Top, 43.5, 46.5);
        Assert.Equal("succeeded", updatedEl.GetAttribute("data-state"));
        Assert.Contains("Updated Trigger", updatedEl.TextContent, StringComparison.Ordinal);

        // 5. Shift+drag marquee box (20 moves): ZERO VDOM rebuilds during drag!
        int buildsBeforeMarquee = canvas.BuildCount;
        var marqueeStart = new Point(canvasRect.Left + 950f, canvasRect.Top + 520f);
        t += TimeSpan.FromMilliseconds(16);
        host.Root.Input.DispatchPointer(new RawPointerEvent(
            RawPointerEventType.Down, PointerType.Mouse, 3, marqueeStart,
            PointerButtons.Left, PointerButtons.Left, KeyModifiers.Shift, t));
        host.Frame();
        for (int i = 1; i <= 20; i++)
        {
            t += TimeSpan.FromMilliseconds(16);
            host.Root.Input.DispatchPointer(new RawPointerEvent(
                RawPointerEventType.Move, PointerType.Mouse, 3, new Point(marqueeStart.X + i * 4f, marqueeStart.Y + i * 3f),
                PointerButtons.None, PointerButtons.Left, KeyModifiers.Shift, t));
            host.Frame();
        }
        Assert.Equal(buildsBeforeMarquee, canvas.BuildCount);
        t += TimeSpan.FromMilliseconds(16);
        host.Root.Input.DispatchPointer(new RawPointerEvent(
            RawPointerEventType.Up, PointerType.Mouse, 3, new Point(marqueeStart.X + 80f, marqueeStart.Y + 60f),
            PointerButtons.Left, PointerButtons.None, KeyModifiers.Shift, t));
        host.Frame();
    }

    [Fact]
    public void Issue42_WorkflowCanvas_CustomEdgeRendererAndLabelRenderer_DrawMarkersAndBadgesWithoutBreakingSelectionOrSerialization()
    {
        using var host = new ProductivityHost(1000, 640);
        var graph = CreateSamplePipeline();
        int wirePassCalls = 0;
        int markerPassCalls = 0;
        var seenEdgeIds = new HashSet<string>(StringComparer.Ordinal);

        var canvas = new WorkflowCanvas
        {
            Graph = graph,
            EdgeStyle = WorkflowEdgeStyle.Bezier,
            EdgeRenderer = ctx =>
            {
                seenEdgeIds.Add(ctx.Edge.Id);
                if (ctx.IsWirePass)
                {
                    wirePassCalls++;
                    return false; // keep built-in wire
                }
                if (ctx.IsMarkerPass && ctx.DrawingContext is { } dc)
                {
                    markerPassCalls++;
                    // Draw a custom crow's-foot / circle end cap instead of default arrowhead
                    dc.FillCircle(ctx.End, 4.5f * ctx.Scale, ctx.Color);
                    return true; // replace default arrowhead
                }
                return false;
            },
            EdgeLabelRenderer = ctx => new Span
            {
                Class = "rounded bg-surface-raised border border-border px-1.5 py-0.5 text-[10px]",
                Children = [new Text($"1:N ({ctx.Edge.Id})")],
            },
            Class = "w-full h-full",
        };

        host.Mount(new Div { Style = "width: 1000px; height: 640px; position: relative;", Children = [canvas] });
        using var bmp = host.RenderBitmap(Color.White);
        Assert.True(ProductivityHost.CountNonColorPixels(bmp, Color.White) > 1000);

        Assert.True(wirePassCalls >= graph.Edges.Count);
        Assert.True(markerPassCalls >= graph.Edges.Count);
        Assert.Equal(graph.Edges.Count, seenEdgeIds.Count);

        // Custom edge label overlays exist for every edge (including edges without a default Label)
        var labels = host.FindAllBySlot("arc-workflow-edge-label");
        Assert.Equal(graph.Edges.Count, labels.Count);
        Assert.All(labels, l => Assert.Contains("1:N (", l.TextContent, StringComparison.Ordinal));

        // Selection and JSON serialization remain intact
        var firstEdge = graph.Edges[0];
        graph.SelectEdge(firstEdge.Id);
        host.Frame();
        Assert.True(firstEdge.IsSelected);
        string json = graph.ExportJson();
        var restored = WorkflowGraph.ImportJson(json);
        Assert.Equal(graph.Edges.Count, restored.Edges.Count);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void NodeDesignChanges_RoundTripInOneHistoryEntry(bool changeTitle)
    {
        var graph = new WorkflowGraph();
        graph.AddNode(new WorkflowNode("n", "Original") { Kind = "action", Category = "Approval", IconKey = "check" });
        var before = graph.ExportJson();
        int depth = graph.History.UndoCount;
        graph.UpdateNode("n", n => n.Kind = "action");
        Assert.Equal(depth, graph.History.UndoCount);
        graph.UpdateNode("n", n =>
        {
            if (changeTitle) n.Title = "Changed";
            n.Kind = "trigger";
            n.Category = "Input";
            n.IconKey = "zap";
        });
        var after = graph.ExportJson();
        Assert.Equal(depth + 1, graph.History.UndoCount);
        Assert.True(graph.History.Undo());
        Assert.Equal(before, graph.ExportJson());
        Assert.True(graph.History.Redo());
        Assert.Equal(after, graph.ExportJson());
    }

    [Theory]
    [InlineData("{\"nodes\":null}")]
    [InlineData("{\"edges\":null}")]
    [InlineData("{\"edges\":[null]}")]
    [InlineData("{\"nodes\":[{\"ports\":[null]}]}")]
    [InlineData("{\"nodes\":false}")]
    public void TryImportJson_RejectsMalformedCollections(string json)
    {
        Assert.False(WorkflowGraph.TryImportJson(json, out var graph));
        Assert.Null(graph);
    }
}
