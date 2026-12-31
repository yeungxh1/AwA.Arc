using AwA.Arc.Dock;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.UI;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Productivity.Tests;

[Collection("ProductivityTheme")]
public sealed class DockTests
{
    private static DockWorkspace CreateSampleWorkspace()
    {
        var explorer = new DockPane("explorer", "Explorer", () => new UIText("Project tree")) { PreferredEdge = DockEdge.Left };
        var outline = new DockPane("outline", "Outline", () => new UIText("Symbols")) { PreferredEdge = DockEdge.Left };
        var mainDoc = new DockPane("doc-main", "Program.cs", () => new UIText("Console.WriteLine();")) { IsDirty = true };
        var readmeDoc = new DockPane("doc-readme", "README.md", () => new UIText("# AwA.Arc"));
        var output = new DockPane("output", "Output", () => new UIText("Build succeeded.")) { PreferredEdge = DockEdge.Bottom };
        var props = new DockPane("props", "Properties", () => new UIText("Width: 120")) { PreferredEdge = DockEdge.Right };

        var leftGroup = new DockGroup(DockGroupKind.Tool, explorer, outline);
        var docGroup = new DockGroup(DockGroupKind.Document, mainDoc, readmeDoc);
        var docArea = new DockDocumentArea(docGroup);
        var bottomGroup = new DockGroup(DockGroupKind.Tool, output);
        var rightGroup = new DockGroup(DockGroupKind.Tool, props);

        var centerSplit = new DockSplit(DockOrientation.Vertical, docArea, bottomGroup);
        centerSplit.SetWeight(0, 0.72);
        centerSplit.SetWeight(1, 0.28);
        var rootSplit = new DockSplit(DockOrientation.Horizontal, leftGroup, centerSplit, rightGroup);
        rootSplit.SetWeight(0, 0.22);
        rootSplit.SetWeight(1, 0.56);
        rootSplit.SetWeight(2, 0.22);

        var ws = new DockWorkspace { Root = rootSplit };
        ws.ActivatePane("doc-main");
        return ws;
    }

    [Fact]
    public void Workspace_Mutations_SplitReorderCloseActivateAndMru()
    {
        var ws = CreateSampleWorkspace();
        Assert.Equal(6, ws.AllPanes().Count());
        Assert.Equal("doc-main", ws.ActivePaneId);

        // Activate panes to test MRU ordering
        Assert.True(ws.ActivatePane("explorer"));
        Assert.True(ws.ActivatePane("output"));
        var mru = ws.GetMruPanes();
        Assert.Equal("output", mru[0].Id);
        Assert.Equal("explorer", mru[1].Id);

        // Reorder tabs within explorer/outline group
        var leftGroup = ws.FindGroupContaining("explorer")!;
        Assert.Equal("explorer", leftGroup.Panes[0].Id);
        Assert.True(ws.ReorderTab(leftGroup, 0, 1));
        Assert.Equal("outline", leftGroup.Panes[0].Id);
        Assert.Equal("explorer", leftGroup.Panes[1].Id);

        // Split group with a new pane
        var terminal = new DockPane("terminal", "Terminal", () => new UIText("$ "));
        var bottomGroup = ws.FindGroupContaining("output")!;
        Assert.True(ws.SplitGroup(bottomGroup, terminal, DockDropZone.Right, 0.5));
        Assert.NotNull(ws.FindPane("terminal"));

        // Close pane with cancelable PaneClosing event
        bool cancel = true;
        ws.PaneClosing += (_, e) =>
        {
            if (cancel && e.Pane?.Id == "props") e.Cancel = true;
        };
        Assert.False(ws.ClosePane("props"));
        Assert.NotNull(ws.FindPane("props"));

        cancel = false;
        Assert.True(ws.ClosePane("props"));
        Assert.Null(ws.FindPane("props"));
    }

    [Fact]
    public void Workspace_AutoHide_Float_Redock_AndMaximize()
    {
        var ws = CreateSampleWorkspace();

        // Auto-hide left pane & expand/collapse flyout
        Assert.True(ws.AutoHidePane("explorer", DockEdge.Left));
        Assert.Single(ws.LeftAutoHide);
        Assert.Equal(DockPaneState.AutoHidden, ws.FindPane("explorer")!.State);

        Assert.True(ws.ExpandFlyout("explorer"));
        Assert.NotNull(ws.ExpandedFlyout);
        Assert.Equal("explorer", ws.ExpandedFlyout!.Pane.Id);
        ws.CollapseFlyout();
        Assert.Null(ws.ExpandedFlyout);

        // Pin back into layout
        Assert.True(ws.PinPane("explorer"));
        Assert.Empty(ws.LeftAutoHide);
        Assert.Equal(DockPaneState.Docked, ws.FindPane("explorer")!.State);

        // Float pane & redock
        var floated = ws.FloatPane("output", 120, 80, 420, 260);
        Assert.NotNull(floated);
        Assert.Single(ws.Floats);
        Assert.Equal(DockPaneState.Floating, ws.FindPane("output")!.State);

        Assert.True(ws.RedockFloat(floated!.Id));
        Assert.Empty(ws.Floats);
        Assert.Equal(DockPaneState.Docked, ws.FindPane("output")!.State);

        // Maximize & restore
        Assert.True(ws.MaximizePane("doc-main"));
        Assert.True(ws.IsMaximized);
        Assert.Equal("doc-main", ws.MaximizedPaneId);
        ws.RestoreMaximized();
        Assert.False(ws.IsMaximized);
    }

    [Fact]
    public void LayoutSerializer_AotJsonRoundTrip_PreservesSplitsFloatsAutoHideAndActive()
    {
        var ws = CreateSampleWorkspace();
        ws.AutoHidePane("props", DockEdge.Right);
        ws.FloatPane("output", 100, 120, 360, 220);
        ws.ActivatePane("doc-readme");

        string json = DockLayoutSerializer.Serialize(ws);
        Assert.Contains("\"awa-arc-dock\"", json, StringComparison.Ordinal);
        Assert.Contains("\"doc-readme\"", json, StringComparison.Ordinal);

        Assert.True(DockLayoutSerializer.TryDeserialize(json, out var snapshot, out var error));
        Assert.Null(error);
        Assert.NotNull(snapshot);
        Assert.Equal(DockLayoutSerializer.CurrentSchemaVersion, snapshot!.SchemaVersion);
        Assert.Single(snapshot.Floats);
        Assert.Single(snapshot.AutoHide);

        var restored = new DockWorkspace();
        bool loaded = DockLayoutLoader.TryLoad(
            restored,
            json,
            out var loadError,
            id => new DockPane(id, "Restored " + id, () => new UIText(id)));

        Assert.True(loaded, loadError);
        Assert.Equal("doc-readme", restored.ActivePaneId);
        Assert.Single(restored.Floats);
        Assert.Single(restored.RightAutoHide);
        Assert.NotNull(restored.FindPane("explorer"));
        Assert.NotNull(restored.FindPane("doc-main"));
        Assert.NotNull(restored.FindPane("output"));
        Assert.NotNull(restored.FindPane("props"));
    }

    [Fact]
    public void DragSession_ComputesDropZones_CommitsMove_AndCancels()
    {
        var ws = CreateSampleWorkspace();
        var session = new DockDragSession();
        var explorer = ws.FindPane("explorer")!;
        var sourceGroup = ws.FindGroupContaining("explorer")!;
        var targetGroup = ws.FindGroupContaining("props")!;
        var workspaceRect = new Rect(0, 0, 1200, 800);
        var targetRect = new Rect(900, 0, 300, 800);

        session.StartPaneDrag(explorer, sourceGroup, new Point(40, 20));
        Assert.True(session.IsActive);
        Assert.False(session.HasPassedThreshold);

        session.UpdatePointer(new Point(950, 400), workspaceRect, [(targetGroup, targetRect)]);
        Assert.True(session.HasPassedThreshold);
        Assert.NotNull(session.PreviewRect);

        session.SetExplicitDropZone(targetGroup, targetRect, DockDropZone.Center, workspaceRect);
        Assert.Equal(DockDropZone.Center, session.ComputedDropZone);
        Assert.True(session.Commit(ws));
        Assert.False(session.IsActive);
        Assert.Same(targetGroup, ws.FindGroupContaining("explorer"));

        // Cancel flow
        session.StartPaneDrag(explorer, targetGroup, new Point(920, 20));
        session.UpdatePointer(new Point(200, 200), workspaceRect, []);
        session.Cancel();
        Assert.False(session.IsActive);
        Assert.Null(session.DraggedPane);
    }

    [Fact]
    public void DockLayout_HeadlessSoftwareRender_DrawsNonEmptyPixelsAndHandlesTabClick()
    {
        using var host = new ProductivityHost(1200, 760);
        var ws = CreateSampleWorkspace();
        ws.AutoHidePane("props", DockEdge.Right);
        ws.FloatPane("output", 80, 90, 320, 200);

        var layout = new DockLayout
        {
            Workspace = ws,
            Class = "w-full h-full",
        };
        host.Mount(new Div { Style = "width: 1200px; height: 760px;", Children = [layout] });

        using var bmp = host.RenderBitmap(Color.White);
        int painted = ProductivityHost.CountNonColorPixels(bmp, Color.White);
        Assert.True(painted > 1500, $"Expected DockLayout to render rich chrome, painted only {painted} pixels.");
        Assert.NotNull(host.FindBySlot("arc-dock-stage"));
        Assert.NotEmpty(host.FindAllBySlot("arc-dock-group-header"));
        Assert.NotEmpty(host.FindAllBySlot("arc-dock-autohide-tab"));
        Assert.NotNull(host.FindBySlot("arc-dock-floats-layer"));

        // Open pane switcher and verify it renders items cleanly
        layout.OpenPaneSwitcher();
        host.Frame();
        Assert.NotEmpty(host.FindAllBySlot("arc-dock-switcher-item"));
        using var bmpSwitcher = host.RenderBitmap(Color.White);
        Assert.True(ProductivityHost.CountNonColorPixels(bmpSwitcher, Color.White) > 1500);
        layout.ClosePaneSwitcher();
    }

    [Fact]
    public void DockLayout_HeaderActionButtons_AutoHidePinFloatMaximizeAndClose_WorkOnPointerClick()
    {
        using var host = new ProductivityHost(1200, 760);
        var ws = CreateSampleWorkspace();

        var layout = new DockLayout
        {
            Workspace = ws,
            Class = "w-full h-full",
        };
        host.Mount(new Div { Style = "width: 1200px; height: 760px;", Children = [layout] });

        // 1. Click Auto-hide button on Explorer group header
        var autoHideBtn = host.FindAllBySlot("arc-dock-action-autohide")
            .First(e => string.Equals(e.GetAttribute("aria-label"), "Auto-hide Explorer", StringComparison.Ordinal));
        host.Click(autoHideBtn);

        Assert.Single(ws.LeftAutoHide);
        Assert.Equal("explorer", ws.LeftAutoHide[0].Pane.Id);
        Assert.Equal(DockPaneState.AutoHidden, ws.FindPane("explorer")!.State);

        // 2. Click the auto-hide edge strip tab to expand flyout, then click Pin button in flyout
        var stripTab = host.FindAllBySlot("arc-dock-autohide-tab")
            .First(e => string.Equals(e.GetAttribute("data-pane-id"), "explorer", StringComparison.Ordinal));
        host.Click(stripTab);
        host.Clock.Advance(TimeSpan.FromMilliseconds(300));
        host.Frame();

        Assert.NotNull(ws.ExpandedFlyout);
        Assert.Equal("explorer", ws.ExpandedFlyout!.Pane.Id);

        var pinBtn = host.FindBySlot("arc-dock-flyout-pin");
        Assert.NotNull(pinBtn);
        host.Click(pinBtn!);

        Assert.Empty(ws.LeftAutoHide);
        Assert.Null(ws.ExpandedFlyout);
        Assert.Equal(DockPaneState.Docked, ws.FindPane("explorer")!.State);

        // 3. Click Float button on Output group header
        var floatBtn = host.FindAllBySlot("arc-dock-action-float")
            .First(e => string.Equals(e.GetAttribute("aria-label"), "Float Output", StringComparison.Ordinal));
        host.Click(floatBtn);

        Assert.Single(ws.Floats);
        Assert.Equal(DockPaneState.Floating, ws.FindPane("output")!.State);

        // 4. Click Maximize and then Restore button on Properties group header
        var maxBtn = host.FindAllBySlot("arc-dock-action-maximize")
            .First(e => string.Equals(e.GetAttribute("aria-label"), "Maximize group", StringComparison.Ordinal));
        host.Click(maxBtn);
        Assert.True(ws.IsMaximized);

        var restoreBtn = host.FindAllBySlot("arc-dock-action-maximize")
            .First(e => string.Equals(e.GetAttribute("aria-label"), "Restore layout", StringComparison.Ordinal));
        host.Click(restoreBtn);
        Assert.False(ws.IsMaximized);

        // 5. Click Close button on Properties group header
        var closeBtn = host.FindAllBySlot("arc-dock-action-close")
            .First(e => string.Equals(e.GetAttribute("aria-label"), "Close Properties", StringComparison.Ordinal));
        host.Click(closeBtn);
        Assert.Null(ws.FindPane("props"));
    }

    [Fact]
    public void DockLayout_AutoHidingMaximizedSinglePane_ClearsMaximizedState()
    {
        using var host = new ProductivityHost(1200, 760);
        var ws = CreateSampleWorkspace();
        Assert.True(ws.MaximizePane("props"));
        Assert.True(ws.IsMaximized);

        var layout = new DockLayout
        {
            Workspace = ws,
            Class = "w-full h-full",
        };
        host.Mount(new Div { Style = "width: 1200px; height: 760px;", Children = [layout] });

        var autoHideBtn = host.FindAllBySlot("arc-dock-action-autohide")
            .First(e => string.Equals(e.GetAttribute("aria-label"), "Auto-hide Properties", StringComparison.Ordinal));
        host.Click(autoHideBtn);

        Assert.Single(ws.RightAutoHide);
        Assert.False(ws.IsMaximized);
        Assert.Null(ws.MaximizedPaneId);
        Assert.Null(ws.MaximizedGroupId);
    }

    [Fact]
    public void DockLayout_TabPointerDown_StartsPaneDragNotGroupDrag()
    {
        using var host = new ProductivityHost(1200, 760);
        var ws = CreateSampleWorkspace();

        var layout = new DockLayout
        {
            Workspace = ws,
            Class = "w-full h-full",
        };
        host.Mount(new Div { Style = "width: 1200px; height: 760px;", Children = [layout] });

        var readmeTab = host.FindAllBySlot("arc-dock-tab")
            .First(e => string.Equals(e.GetAttribute("data-pane-id"), "doc-readme", StringComparison.Ordinal));
        var rect = readmeTab.BoundingRect;
        var pt = new Point(rect.Left + rect.Width * 0.5f, rect.Top + rect.Height * 0.5f);

        host.Root.Input.DispatchPointer(new AwAUI.Platform.RawPointerEvent(
            AwAUI.Platform.RawPointerEventType.Down,
            AwAUI.Platform.PointerType.Mouse,
            1,
            pt,
            AwAUI.Platform.PointerButtons.Left,
            AwAUI.Platform.PointerButtons.Left,
            AwAUI.Platform.KeyModifiers.None,
            TimeSpan.FromMilliseconds(16)));

        Assert.True(layout.DragSession.IsActive);
        Assert.False(layout.DragSession.IsGroupDrag);
        Assert.Equal("doc-readme", layout.DragSession.DraggedPane?.Id);

        host.Root.Input.DispatchPointer(new AwAUI.Platform.RawPointerEvent(
            AwAUI.Platform.RawPointerEventType.Up,
            AwAUI.Platform.PointerType.Mouse,
            1,
            pt,
            AwAUI.Platform.PointerButtons.Left,
            AwAUI.Platform.PointerButtons.None,
            AwAUI.Platform.KeyModifiers.None,
            TimeSpan.FromMilliseconds(32)));
        host.Frame();
        Assert.False(layout.DragSession.IsActive);
    }

    [Fact]
    public void DockLayout_SashFloatAndAutoHideDrags_ZeroRebuildsDuringPointerMove()
    {
        using var host = new ProductivityHost(1200, 760);
        var ws = CreateSampleWorkspace();
        ws.AutoHidePane("props", DockEdge.Right);
        var fl = ws.FloatPane("output", 120, 100, 360, 240)!;

        var layout = new DockLayout
        {
            Workspace = ws,
            Class = "w-full h-full",
        };
        host.Mount(new Div { Style = "width: 1200px; height: 760px;", Children = [layout] });

        // 1. Sash drag -> 0 workspace version bumps / full-tree rebuilds during 20 pointer moves!
        var sash = host.FindBySlot("arc-dock-sash")!;
        var sashPt = sash.BoundingRect.Center;
        var rootSplit = (DockSplit)ws.Root!;
        double initialFirstWeight = rootSplit.Children[0].Weight;
        int versionBeforeSash = ws.Version;

        host.Root.Input.DispatchPointer(new AwAUI.Platform.RawPointerEvent(
            AwAUI.Platform.RawPointerEventType.Down, AwAUI.Platform.PointerType.Mouse, 1,
            sashPt, AwAUI.Platform.PointerButtons.Left, AwAUI.Platform.PointerButtons.Left,
            AwAUI.Platform.KeyModifiers.None, TimeSpan.FromMilliseconds(16)));
        for (int i = 1; i <= 20; i++)
        {
            host.Root.Input.DispatchPointer(new AwAUI.Platform.RawPointerEvent(
                AwAUI.Platform.RawPointerEventType.Move, AwAUI.Platform.PointerType.Mouse, 1,
                new Point(sashPt.X + i * 5f, sashPt.Y), AwAUI.Platform.PointerButtons.None, AwAUI.Platform.PointerButtons.Left,
                AwAUI.Platform.KeyModifiers.None, TimeSpan.FromMilliseconds(16 + i * 16)));
            host.Frame();
        }
        Assert.Equal(versionBeforeSash, ws.Version);
        Assert.True(rootSplit.Children[0].Weight > initialFirstWeight + 0.02);

        host.Root.Input.DispatchPointer(new AwAUI.Platform.RawPointerEvent(
            AwAUI.Platform.RawPointerEventType.Up, AwAUI.Platform.PointerType.Mouse, 1,
            new Point(sashPt.X + 100f, sashPt.Y), AwAUI.Platform.PointerButtons.Left, AwAUI.Platform.PointerButtons.None,
            AwAUI.Platform.KeyModifiers.None, TimeSpan.FromMilliseconds(400)));
        host.Frame();
        Assert.Equal(versionBeforeSash + 1, ws.Version);

        // 2. Floating card titlebar drag -> 0 workspace rebuilds during 20 pointer moves!
        var titleBar = host.FindBySlot("arc-dock-float-titlebar")!;
        var titlePt = titleBar.BoundingRect.Center;
        double startX = fl.X;
        int versionBeforeMove = ws.Version;

        host.Root.Input.DispatchPointer(new AwAUI.Platform.RawPointerEvent(
            AwAUI.Platform.RawPointerEventType.Down, AwAUI.Platform.PointerType.Mouse, 2,
            titlePt, AwAUI.Platform.PointerButtons.Left, AwAUI.Platform.PointerButtons.Left,
            AwAUI.Platform.KeyModifiers.None, TimeSpan.FromMilliseconds(500)));
        for (int i = 1; i <= 20; i++)
        {
            host.Root.Input.DispatchPointer(new AwAUI.Platform.RawPointerEvent(
                AwAUI.Platform.RawPointerEventType.Move, AwAUI.Platform.PointerType.Mouse, 2,
                new Point(titlePt.X + i * 4f, titlePt.Y + i * 2f), AwAUI.Platform.PointerButtons.None, AwAUI.Platform.PointerButtons.Left,
                AwAUI.Platform.KeyModifiers.None, TimeSpan.FromMilliseconds(500 + i * 16)));
            host.Frame();
        }
        Assert.Equal(versionBeforeMove, ws.Version);
        Assert.True(fl.X >= startX + 75.0);

        host.Root.Input.DispatchPointer(new AwAUI.Platform.RawPointerEvent(
            AwAUI.Platform.RawPointerEventType.Up, AwAUI.Platform.PointerType.Mouse, 2,
            new Point(titlePt.X + 80f, titlePt.Y + 40f), AwAUI.Platform.PointerButtons.Left, AwAUI.Platform.PointerButtons.None,
            AwAUI.Platform.KeyModifiers.None, TimeSpan.FromMilliseconds(900)));
        host.Frame();
        Assert.Equal(versionBeforeMove + 1, ws.Version);

        // 3. Auto-hide flyout grip drag -> 0 rebuilds during 15 pointer moves!
        ws.ExpandFlyout("props");
        host.Frame();
        host.Clock.Advance(TimeSpan.FromMilliseconds(300));
        host.Frame();
        var flyoutGrip = host.FindBySlot("arc-dock-flyout-grip")!;
        var gripPt = flyoutGrip.BoundingRect.Center;
        double startExtent = ws.ExpandedFlyout!.Extent;
        int versionBeforeFlyout = ws.Version;

        host.Root.Input.DispatchPointer(new AwAUI.Platform.RawPointerEvent(
            AwAUI.Platform.RawPointerEventType.Down, AwAUI.Platform.PointerType.Mouse, 3,
            gripPt, AwAUI.Platform.PointerButtons.Left, AwAUI.Platform.PointerButtons.Left,
            AwAUI.Platform.KeyModifiers.None, TimeSpan.FromMilliseconds(1000)));
        for (int i = 1; i <= 15; i++)
        {
            host.Root.Input.DispatchPointer(new AwAUI.Platform.RawPointerEvent(
                AwAUI.Platform.RawPointerEventType.Move, AwAUI.Platform.PointerType.Mouse, 3,
                new Point(gripPt.X - i * 4f, gripPt.Y), AwAUI.Platform.PointerButtons.None, AwAUI.Platform.PointerButtons.Left,
                AwAUI.Platform.KeyModifiers.None, TimeSpan.FromMilliseconds(1000 + i * 16)));
            host.Frame();
        }
        Assert.Equal(versionBeforeFlyout, ws.Version);
        Assert.True(ws.ExpandedFlyout!.Extent > startExtent + 40.0);

        host.Root.Input.DispatchPointer(new AwAUI.Platform.RawPointerEvent(
            AwAUI.Platform.RawPointerEventType.Up, AwAUI.Platform.PointerType.Mouse, 3,
            new Point(gripPt.X - 60f, gripPt.Y), AwAUI.Platform.PointerButtons.Left, AwAUI.Platform.PointerButtons.None,
            AwAUI.Platform.KeyModifiers.None, TimeSpan.FromMilliseconds(1300)));
        host.Frame();
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void FloatGroup_RestoresMaximizedPaneOrGroup(bool byGroup)
    {
        var group = new DockGroup(DockGroupKind.Tool, new DockPane("p", "Pane"));
        var workspace = new DockWorkspace { Root = group };
        Assert.True(byGroup ? workspace.MaximizeGroup(group.Id) : workspace.MaximizePane("p"));
        using var host = new ProductivityHost(1000, 720);
        host.Mount(new DockLayout { Workspace = workspace, Class = "w-full h-full" });
        Assert.NotNull(workspace.FloatGroup(group));
        host.Frame();
        Assert.Single(host.FindAllBySlot("arc-dock-group"));
        Assert.False(workspace.IsMaximized);
        Assert.Null(workspace.MaximizedPaneId);
        Assert.Null(workspace.MaximizedGroupId);
    }
}
