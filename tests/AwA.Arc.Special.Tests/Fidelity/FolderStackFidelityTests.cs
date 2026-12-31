using System;
using System.Collections.Generic;
using System.IO;
using AwA.Arc;
using AwA.Arc.Special;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Platform;
using AwAUI.Render;
using AwAUI.Text;
using AwAUI.Text.Testing;
using AwAUI.UI;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special.Tests.Fidelity;

[Collection("SpecialTheme")]
public sealed class FolderStackFidelityTests
{
    private static readonly string ShotDir = Path.Combine(Path.GetTempPath(), "awa-arc-fidelity-shots");

    [Fact]
    public void OnlyStaticOpaqueStagesWithinThePixelBudgetCanBeRetained()
    {
        var item = new FolderStackItem { Id = "test", SceneIndex = 0 };
        var folder = new FolderStack();
        Assert.Null(folder.StageBackground);
        Assert.False(FolderStack.CanRetainClosedStage(null, 520, 400, 2, [item]));
        Assert.False(FolderStack.CanRetainClosedStage(new Color(1, 1, 1, 0.5f), 520, 400, 2, [item]));
        Assert.True(FolderStack.CanRetainClosedStage(Color.White, 520, 400, 2, [item]));
        Assert.False(FolderStack.CanRetainClosedStage(Color.White, 520, 400, 3, [item]));
        Assert.False(FolderStack.CanRetainClosedStage(Color.White, 0, 400, 2, [item]));
        Assert.False(FolderStack.CanRetainClosedStage(Color.White, 4097, 24, 1, [item]));
        Assert.False(FolderStack.CanRetainClosedStage(Color.White, 520, 400, float.NaN, [item]));

        item.Painter = (_, _) => { };
        Assert.False(FolderStack.CanRetainClosedStage(Color.White, 520, 400, 2, [item]));
        item.Painter = null;
        using var bitmap = new Bitmap(new PixelSize(4, 4));
        item.Image = bitmap;
        Assert.False(FolderStack.CanRetainClosedStage(Color.White, 520, 400, 2, [item]));
    }

    [Fact]
    public void CaptureWaitsForTheWholeFolderTriggerToEnterTheViewport()
    {
        var clip = new Rect(280, 80, 960, 776);
        Assert.False(FolderStack.IsFolderInView(new Rect(718, 810, 200, 126), clip));
        Assert.False(FolderStack.IsFolderInView(new Rect(718, 79, 200, 126), clip));
        Assert.False(FolderStack.IsFolderInView(new Rect(279, 180, 200, 126), clip));
        Assert.False(FolderStack.IsFolderInView(Rect.Empty, clip));
        Assert.True(FolderStack.IsFolderInView(new Rect(718, 730, 200, 126), clip));
        Assert.True(FolderStack.IsFolderInView(new Rect(718, 427.5f, 200, 126), clip));
    }

    [Fact]
    public void Geometry_PosesStaggerAndFlapPerspective_MatchOfficialArcFormulas()
    {
        // Responsive fan scale: 1.0 at >= 460px, clamped to 0.55 on narrow stages
        Assert.Equal(1.0, FolderStackGeometry.FanScale(520), 6);
        Assert.Equal(1.0, FolderStackGeometry.FanScale(460), 6);
        Assert.Equal(0.55, FolderStackGeometry.FanScale(200), 6);
        Assert.Equal(368.0 / 460.0, FolderStackGeometry.FanScale(368), 6);

        // AnchorY = stageH - 52 - 108 = 240 at default 400px height
        Assert.Equal(240.0, FolderStackGeometry.AnchorY(400), 6);

        // PreviewScale = min(1, min((400-96)/250, (480-40)/200)) = 1.0
        Assert.Equal(1.0, FolderStackGeometry.PreviewScale(480, 400), 6);
        Assert.Equal(325.0, FolderStackGeometry.PreviewTitleTop(400, 1.0), 6);

        // Closed tucked pose for 5 cards: center card (index 2, offset 0) lifts 20px -> y = 35, scale = 0.44
        var closedCenter = FolderStackGeometry.ComputeCardPose(2, 5, isOpen: false, activeIndex: -1, previewIndex: -1, 480, 400);
        Assert.Equal(0.0, closedCenter.X, 6);
        Assert.Equal(35.0, closedCenter.Y, 6);
        Assert.Equal(0.0, closedCenter.RotateDegrees, 6);
        Assert.Equal(0.44, closedCenter.Scale, 6);

        // Closed outer card (index 0, offset -2): lift = 12 -> y = 43, x = -24, rot = -8
        var closedLeft = FolderStackGeometry.ComputeCardPose(0, 5, isOpen: false, activeIndex: -1, previewIndex: -1, 480, 400);
        Assert.Equal(-24.0, closedLeft.X, 6);
        Assert.Equal(43.0, closedLeft.Y, 6);
        Assert.Equal(-8.0, closedLeft.RotateDegrees, 6);
        Assert.Equal(0.44, closedLeft.Scale, 6);

        // Open fanned pose (5 cards, 480px wide -> fanScale 1.0, stepDeg 13, radius 320):
        // Center card (index 2): angle 0, x = 0, y = -146, scale = 0.50
        var openCenter = FolderStackGeometry.ComputeCardPose(2, 5, isOpen: true, activeIndex: -1, previewIndex: -1, 480, 400);
        Assert.Equal(0.0, openCenter.X, 6);
        Assert.Equal(-146.0, openCenter.Y, 6);
        Assert.Equal(0.0, openCenter.RotateDegrees, 6);
        Assert.Equal(0.50, openCenter.Scale, 6);

        // Hovering center card lifts it -16px and scales by 1.06x, while nudging neighbors by +-3.5deg
        var hoveredCenter = FolderStackGeometry.ComputeCardPose(2, 5, isOpen: true, activeIndex: 2, previewIndex: -1, 480, 400);
        Assert.Equal(-162.0, hoveredCenter.Y, 6);
        Assert.Equal(0.53, hoveredCenter.Scale, 6);

        var nudgedRight = FolderStackGeometry.ComputeCardPose(3, 5, isOpen: true, activeIndex: 2, previewIndex: -1, 480, 400);
        var nudgedLeft = FolderStackGeometry.ComputeCardPose(1, 5, isOpen: true, activeIndex: 2, previewIndex: -1, 480, 400);
        Assert.Equal(16.5, nudgedRight.RotateDegrees, 6);  // +13 + 3.5
        Assert.Equal(-16.5, nudgedLeft.RotateDegrees, 6);  // -13 - 3.5

        // Stagger delays: opening outward (0ms center, 35ms neighbors, 70ms edges), closing inward
        Assert.Equal(0.0, FolderStackGeometry.StaggerDelaySeconds(2, 5, fanningOpen: true), 6);
        Assert.Equal(0.035, FolderStackGeometry.StaggerDelaySeconds(1, 5, fanningOpen: true), 6);
        Assert.Equal(0.070, FolderStackGeometry.StaggerDelaySeconds(0, 5, fanningOpen: true), 6);
        Assert.True(FolderStackGeometry.StaggerDelaySeconds(2, 5, fanningOpen: false) > FolderStackGeometry.StaggerDelaySeconds(0, 5, fanningOpen: false));

        // Exact 3D perspective bottom-hinged flap matrix at -34deg:
        // Bottom edge stays pinned at (anchorX +- 98, anchorY + 108); top rim flares wider than 196px!
        const double anchorX = 240;
        const double anchorY = 240;
        var mFlap = FolderStackGeometry.FlapPerspectiveMatrix4x4(anchorX, anchorY, 196, 108, -34, 520);
        var bl = FolderStackGeometry.ApplyPerspective(in mFlap, new Point(0f, 108f));
        var br = FolderStackGeometry.ApplyPerspective(in mFlap, new Point(196f, 108f));
        var tl = FolderStackGeometry.ApplyPerspective(in mFlap, new Point(0f, 0f));
        var tr = FolderStackGeometry.ApplyPerspective(in mFlap, new Point(196f, 0f));

        Assert.InRange(MathF.Abs(bl.X - 142f), 0f, 0.05f);
        Assert.InRange(MathF.Abs(br.X - 338f), 0f, 0.05f);
        Assert.InRange(MathF.Abs(bl.Y - 348f), 0f, 0.05f);
        Assert.InRange(MathF.Abs(br.Y - 348f), 0f, 0.05f);

        float topWidth = tr.X - tl.X;
        float bottomWidth = br.X - bl.X;
        Assert.True(topWidth > bottomWidth + 18f, $"Expected tilted top rim ({topWidth:F2}px) to flare wider than bottom hinge ({bottomWidth:F2}px).");
        Assert.True(tl.Y > (float)anchorY + 4f, $"Expected top rim ({tl.Y:F2}) to foreshorten downward below {anchorY}.");

        // Exact 2D card affine matrix + unprojection roundtrip
        var mCard = FolderStackGeometry.CardMatrix(anchorX, anchorY, openCenter.X + 80, openCenter.Y + 18, 16.5, 0.50);
        Point[] pts = [new(0f, 0f), new(100f, 125f), new(182.5f, 41.25f), new(200f, 250f)];
        foreach (var p in pts)
        {
            var stagePt = FolderStackGeometry.ApplyAffine(in mCard, p);
            Assert.True(FolderStackGeometry.TryUnprojectCard(in mCard, stagePt, out var recovered));
            Assert.InRange(MathF.Abs(recovered.X - p.X), 0f, 0.02f);
            Assert.InRange(MathF.Abs(recovered.Y - p.Y), 0f, 0.02f);
        }
    }

    [Fact]
    public void FolderStack_OpenHoverPreviewAndClose_AnimateWithZeroPerFrameDomRebuilds()
    {
        using var host = new SpecialTestHost(width: 560f, height: 460f);
        bool? lastOpen = null;
        string? invokedTitle = null;
        FolderStackItem? selectedItem = null;

        var folder = new FolderStack
        {
            Label = "Moodboard",
            MaxVisible = 5,
            OpenOnHover = true,
            OnOpenChange = o => lastOpen = o,
            OnItemInvoked = (item, _) => invokedTitle = item.Title,
            OnSelectionChanged = (_, next) => selectedItem = next,
        };
        host.Mount(folder);

        var rootBefore = host.FindBySlot("arc-folder-stack")!;
        var stageBefore = host.FindBySlot("arc-folder-stack-stage")!;
        var surfaceBefore = host.FindAll(static e => e is DrawingSurfaceElement)[0];
        var triggerBefore = host.FindBySlot("arc-folder-stack-trigger")!;

        Assert.Equal("closed", rootBefore.GetAttribute("data-state"));
        Assert.Equal(7, folder.VisibleItems.Count);
        Assert.Equal(5, folder.FannedItems.Count);
        Assert.Equal(0.0, folder.CurrentFlapAngle, 3);
        Assert.Equal(1.0, folder.CurrentBackScaleY, 3);

        // 1. Click trigger -> opens & pins folder; springs animate with ZERO DOM rebuilds
        host.Click(triggerBefore);
        Assert.True(folder.CurrentIsOpen);
        Assert.True(lastOpen);
        Assert.Equal("open", rootBefore.GetAttribute("data-state"));
        Assert.True(folder.IsMotionActive);

        for (int i = 0; i < 45; i++)
        {
            host.AdvanceClock(16);
            Assert.Same(rootBefore, host.FindBySlot("arc-folder-stack"));
            Assert.Same(stageBefore, host.FindBySlot("arc-folder-stack-stage"));
            Assert.Same(surfaceBefore, host.FindAll(static e => e is DrawingSurfaceElement)[0]);
        }

        Assert.InRange(Math.Abs(folder.CurrentFlapAngle - (-34.0)), 0.0, 0.25);
        Assert.InRange(Math.Abs(folder.CurrentBackScaleY - 1.04), 0.0, 0.005);
        Assert.False(folder.IsMotionActive);

        // 2. Hover center fanned card (index 2) -> lifts card & nudges neighbors with ZERO DOM rebuilds
        var stageRect = stageBefore.GetBoundingClientRect();
        var centerPose = folder.CurrentCardPose(2);
        var centerCardPt = new Point(
            stageRect.Left + stageRect.Width * 0.5f + (float)centerPose.X,
            stageRect.Top + (float)FolderStackGeometry.AnchorY(stageRect.Height) + (float)centerPose.Y);

        host.MoveTo(centerCardPt);
        Assert.Equal(2, folder.ActiveCardIndex);
        for (int i = 0; i < 30; i++)
        {
            host.AdvanceClock(16);
            Assert.Same(surfaceBefore, host.FindAll(static e => e is DrawingSurfaceElement)[0]);
        }

        var liftedPose = folder.CurrentCardPose(2);
        Assert.True(liftedPose.Y < centerPose.Y - 12.0, $"Expected hovered card to lift by ~16px, went from {centerPose.Y:F1} to {liftedPose.Y:F1}.");
        Assert.True(liftedPose.Scale > centerPose.Scale * 1.04, $"Expected hovered card scale to grow ~1.06x, got {liftedPose.Scale:F3} vs {centerPose.Scale:F3}.");

        // 3. Click hovered card -> invokes callback and flies card into preview over blurred scrim
        DispatchClick(host, centerCardPt);
        Assert.Equal("terracotta-waves.jpg", invokedTitle);
        Assert.NotNull(selectedItem);
        Assert.Equal(2, folder.PreviewCardIndex);
        Assert.Equal("true", rootBefore.GetAttribute("data-preview"));

        for (int i = 0; i < 40; i++)
        {
            host.AdvanceClock(16);
        }

        Assert.InRange(folder.CurrentScrimOpacity, 0.99, 1.0);
        Assert.InRange(folder.CurrentChromeOpacity, 0.99, 1.0);
        var previewPose = folder.CurrentCardPose(2);
        Assert.InRange(Math.Abs(previewPose.X), 0.0, 0.5);
        Assert.InRange(Math.Abs(previewPose.RotateDegrees), 0.0, 0.2);
        Assert.InRange(Math.Abs(previewPose.Scale - 1.0), 0.0, 0.02);

        // Non-previewed card 0 tucked back down behind flap
        var tuckedPose = folder.CurrentCardPose(0);
        Assert.True(tuckedPose.Y > 30.0, $"Expected non-previewed card to tuck back into folder (y ~43), got {tuckedPose.Y:F1}.");

        // 4. Click close button -> exits preview and re-fans cards
        var closeBtn = host.FindBySlot("arc-folder-stack-close")!;
        host.Click(closeBtn);
        Assert.Null(selectedItem);
        Assert.Equal(-1, folder.PreviewCardIndex);
        Assert.Equal("false", rootBefore.GetAttribute("data-preview"));

        for (int i = 0; i < 40; i++)
        {
            host.AdvanceClock(16);
        }
        Assert.InRange(folder.CurrentScrimOpacity, 0.0, 0.01);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void FolderStack_KeyboardNavigation_SkipsDisabledCardsAndHandlesEscape()
    {
        using var host = new SpecialTestHost(width: 560f, height: 460f);
        var items = new List<FolderStackItem>
        {
            new() { Id = "a", Title = "First.jpg", SceneIndex = 0, IsEnabled = true },
            new() { Id = "b", Title = "Locked.jpg", SceneIndex = 1, IsEnabled = false },
            new() { Id = "c", Title = "Third.jpg", SceneIndex = 2, IsEnabled = true },
        };

        var folder = new FolderStack { Label = "Docs", Items = items };
        host.Mount(folder);

        var stage = host.FindBySlot("arc-folder-stack-stage")!;
        var trigger = host.FindBySlot("arc-folder-stack-trigger")!;

        // Enter on trigger opens folder
        host.KeyDown(trigger, "Enter");
        Assert.True(folder.CurrentIsOpen);

        // ArrowRight selects first enabled card (0), next ArrowRight skips disabled card (1) -> card (2)
        host.KeyDown(stage, "ArrowRight");
        Assert.Equal(0, folder.ActiveCardIndex);

        host.KeyDown(stage, "ArrowRight");
        Assert.Equal(2, folder.ActiveCardIndex);

        // Enter opens preview for focused card (2)
        host.KeyDown(stage, "Enter");
        Assert.Equal(2, folder.PreviewCardIndex);

        // First Escape closes preview (keeps folder open)
        host.KeyDown(stage, "Escape");
        Assert.Equal(-1, folder.PreviewCardIndex);
        Assert.True(folder.CurrentIsOpen);

        // Second Escape closes folder
        host.KeyDown(stage, "Escape");
        Assert.False(folder.CurrentIsOpen);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void FolderStack_HoverOpenPinAndLeave_MatchesOfficialInputMachine()
    {
        using var host = new SpecialTestHost(width: 560f, height: 460f);
        var folder = new FolderStack { Label = "HoverTest", OpenOnHover = true };
        host.Mount(folder);

        var trigger = host.FindBySlot("arc-folder-stack-trigger")!;
        var triggerRect = trigger.GetBoundingClientRect();
        var triggerCenter = new Point(triggerRect.Left + triggerRect.Width * 0.5f, triggerRect.Top + triggerRect.Height * 0.5f);

        // Hover enters trigger -> opens folder (not pinned)
        host.MoveTo(triggerCenter);
        Assert.True(folder.CurrentIsOpen);

        // Leaving stage (moving below the 400px stage) closes unpinned hover-opened folder
        host.MoveTo(new Point(2f, 440f));
        Assert.False(folder.CurrentIsOpen);

        // Hover opens again, then clicking trigger PINS it open
        host.MoveTo(triggerCenter);
        Assert.True(folder.CurrentIsOpen);
        host.Click(trigger);
        Assert.True(folder.CurrentIsOpen);

        // Leaving stage now keeps pinned folder open
        host.MoveTo(new Point(2f, 440f));
        Assert.True(folder.CurrentIsOpen);

        // Clicking trigger while pinned closes it
        host.Click(trigger);
        Assert.False(folder.CurrentIsOpen);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void FolderStack_ReducedMotionAndReduceTransparency_BehaveCorrectly()
    {
        using var host = new SpecialTestHost(width: 560f, height: 460f);
        ArcThemeManager.Apply(ArcThemeState.Default with { MotionLevel = ArcMotionLevel.Reduced });

        var folder = new FolderStack { Label = "Reduced", ReduceTransparency = true };
        host.Mount(folder);

        folder.Open();
        // In Reduced motion, poses snap immediately without spring frames
        Assert.Equal(-34.0, folder.CurrentFlapAngle, 3);
        Assert.Equal(1.04, folder.CurrentBackScaleY, 3);

        folder.OpenPreview(folder.FannedItems[2]);
        // In Reduced motion, preview card snaps immediately while scrim fade runs over 0.10s
        Assert.Equal(1.0, folder.CurrentCardPose(2).Scale, 3);
        for (int i = 0; i < 10; i++) host.AdvanceClock(16);
        Assert.InRange(folder.CurrentScrimOpacity, 0.99, 1.0);

        using var bmp = host.RenderBitmap();
        Assert.True(SpecialTestHost.CountNonColorPixels(bmp, Color.White) > 5000);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void FolderStack_RenderVisualVerificationScreenshots()
    {
        Directory.CreateDirectory(ShotDir);

        // 1. Default Light state: Closed resting folder + Open fanned folder side-by-side
        RenderVisualShot(
            Path.Combine(ShotDir, "FolderStack_default.png"),
            width: 980f,
            height: 490f,
            appearance: ArcAppearance.Light,
            rootNode: new Div
            {
                Class = "flex w-full items-start justify-center gap-5 bg-background p-5",
                Children =
                [
                    BuildCardFrame(
                        "Resting — Peeking Photos Over Frosted Rim",
                        new FolderStack
                        {
                            Key = "shot-default-closed",
                            Label = "Moodboard",
                            StageHeight = 400f,
                            DefaultIsOpen = false,
                        }),
                    BuildCardFrame(
                        "Open — 3D Hinged Flap (-34°) & Fanned Arc",
                        new FolderStack
                        {
                            Key = "shot-default-open",
                            Label = "Moodboard",
                            StageHeight = 400f,
                            DefaultIsOpen = true,
                        }),
                ],
            });

        // 2. Interactive state: Hovered/lifted card with neighbor nudge + Full fly-out preview with blurred scrim
        FolderStack? leftHoverFolder = null;
        var previewItems = FolderStackArt.DefaultMoodboard;
        RenderVisualShot(
            Path.Combine(ShotDir, "FolderStack_interactive.png"),
            width: 980f,
            height: 490f,
            appearance: ArcAppearance.Light,
            rootNode: new Div
            {
                Class = "flex w-full items-start justify-center gap-5 bg-background p-5",
                Children =
                [
                    BuildCardFrame(
                        "Hover Lift (-16px · 1.06×) & Neighbor Nudge (±3.5°)",
                        leftHoverFolder = new FolderStack
                        {
                            Key = "shot-interactive-hover",
                            Label = "Moodboard",
                            StageHeight = 400f,
                            DefaultIsOpen = true,
                        }),
                    BuildCardFrame(
                        "Fly-Out Preview — Blurred Scrim & Caption Chrome",
                        new FolderStack
                        {
                            Key = "shot-interactive-preview",
                            Label = "Moodboard",
                            StageHeight = 400f,
                            DefaultIsOpen = true,
                            Items = previewItems,
                            SelectedItem = previewItems[2],
                        }),
                ],
            },
            interact: (root, clock, runFrame) =>
            {
                var stages = FindAllBySlot(root.RootElement, "arc-folder-stack-stage");
                if (stages.Count > 0 && leftHoverFolder is not null)
                {
                    var stageRect = stages[0].GetBoundingClientRect();
                    var pose = leftHoverFolder.CurrentCardPose(2);
                    var pt = new Point(
                        stageRect.Left + stageRect.Width * 0.5f + (float)pose.X,
                        stageRect.Top + (float)FolderStackGeometry.AnchorY(stageRect.Height) + (float)pose.Y);
                    root.Input.DispatchPointer(new RawPointerEvent(
                        RawPointerEventType.Move, PointerType.Mouse, 1, pt,
                        PointerButtons.None, PointerButtons.None, KeyModifiers.None, TimeSpan.FromMilliseconds(16)));
                    runFrame();
                    for (int i = 0; i < 32; i++)
                    {
                        clock.Advance(TimeSpan.FromMilliseconds(16));
                        runFrame();
                    }
                }
            });

        // 3. Dark theme state: Resting + Open fanned folder + Preview in Dark mode
        RenderVisualShot(
            Path.Combine(ShotDir, "FolderStack_dark.png"),
            width: 980f,
            height: 490f,
            appearance: ArcAppearance.Dark,
            rootNode: new Div
            {
                Class = "flex w-full items-start justify-center gap-5 bg-background p-5",
                Children =
                [
                    BuildCardFrame(
                        "Dark Resting — OKLab Accent Back & Frosted Flap",
                        new FolderStack
                        {
                            Key = "shot-dark-closed",
                            Label = "Moodboard",
                            StageHeight = 400f,
                            DefaultIsOpen = false,
                        }),
                    BuildCardFrame(
                        "Dark Open — 3D Flap Tilt & Layered Landscape Fan",
                        new FolderStack
                        {
                            Key = "shot-dark-open",
                            Label = "Moodboard",
                            StageHeight = 400f,
                            DefaultIsOpen = true,
                        }),
                ],
            });

        Assert.True(File.Exists(Path.Combine(ShotDir, "FolderStack_default.png")));
        Assert.True(File.Exists(Path.Combine(ShotDir, "FolderStack_interactive.png")));
        Assert.True(File.Exists(Path.Combine(ShotDir, "FolderStack_dark.png")));
    }

    private static Node BuildCardFrame(string heading, Node content) =>
        new Div
        {
            Style = "width: 460px;",
            Class = "flex flex-col gap-2 rounded-panel border border-border-subtle bg-surface p-3",
            Children =
            [
                new UIText(heading) { Class = "text-xs font-medium text-secondary px-1" },
                content,
            ],
        };

    private static void DispatchClick(SpecialTestHost host, Point pt)
    {
        host.Root.Input.DispatchPointer(new RawPointerEvent(
            RawPointerEventType.Move, PointerType.Mouse, 1, pt,
            PointerButtons.None, PointerButtons.None, KeyModifiers.None, TimeSpan.FromMilliseconds(16)));
        host.Frame();
        host.Root.Input.DispatchPointer(new RawPointerEvent(
            RawPointerEventType.Down, PointerType.Mouse, 1, pt,
            PointerButtons.Left, PointerButtons.Left, KeyModifiers.None, TimeSpan.FromMilliseconds(32)));
        host.Frame();
        host.Root.Input.DispatchPointer(new RawPointerEvent(
            RawPointerEventType.Up, PointerType.Mouse, 1, pt,
            PointerButtons.None, PointerButtons.Left, KeyModifiers.None, TimeSpan.FromMilliseconds(48)));
        host.Frame();
    }

    private static void RenderVisualShot(
        string outputPath,
        float width,
        float height,
        ArcAppearance appearance,
        Node rootNode,
        Action<UIRoot, ManualUIClock, Action>? interact = null)
    {
        ArcControls.Register();
        ArcTheme.Register();
        ArcSpecialControls.Register();
        ArcThemeManager.Apply(ArcThemeState.Default with { Appearance = appearance });

        const float scale = 2f;
        var textEngine = CreateShotTextEngine();
        var pipeline = new RenderPipeline(textEngine) { IncludeAppStyleSheets = true };
        pipeline.SetViewport(new Size(width, height), scale);
        var clock = new ManualUIClock();
        using var backend = new SoftwareRenderBackend();
        var root = new UIRoot { Pipeline = pipeline, Clock = clock };
        var diagnostics = new List<UIDiagnostic>();
        root.Diagnostic += diagnostics.Add;
        ArcTheme.Attach(root);

        void RunFrames()
        {
            for (int i = 0; i < 20; i++)
            {
                root.RunFrame();
                if (!root.NeedsFrame) return;
            }
        }

        try
        {
            root.Mount(rootNode);
            RunFrames();
            interact?.Invoke(root, clock, RunFrames);
            RunFrames();

            var px = PixelSize.FromSize(pipeline.Viewport, scale);
            using var target = (BitmapRenderTarget)backend.CreateOffscreenTarget(px, scale);
            target.Render(pipeline.Frame, new RenderOptions(ArcThemeManager.PeekTokens().Background));
            File.WriteAllBytes(outputPath, AwAUI.Imaging.PngCodec.Encode(target.Bitmap));
            Assert.Empty(diagnostics);
        }
        finally
        {
            root.Unmount();
        }
    }

    private static TextEngine CreateShotTextEngine()
    {
        string[] candidates =
        [
            "/System/Library/Fonts/SFNS.ttf",
            "/System/Library/Fonts/Helvetica.ttc",
            "/System/Library/Fonts/Supplemental/Arial.ttf",
        ];
        foreach (string path in candidates)
        {
            if (!File.Exists(path)) continue;
            try
            {
                var fc = new FontCollection();
                fc.Register(File.ReadAllBytes(path));
                if (fc.FamilyNames.Count > 0)
                {
                    string[] families = [.. fc.FamilyNames];
                    fc.SetGenericFamily("sans-serif", families);
                    fc.SetGenericFamily("system-ui", families);
                    fc.SetGenericFamily("ui-sans-serif", families);
                    fc.SetGenericFamily("monospace", families);
                    return new DefaultTextEngine(fc, defaultFontFamilies: families);
                }
            }
            catch
            {
                // Fall back to next candidate or TestTextEngine
            }
        }
        return new TestTextEngine();
    }

    private static List<Element> FindAllBySlot(Element root, string slot)
    {
        var result = new List<Element>();
        var stack = new Stack<Element>();
        stack.Push(root);
        while (stack.Count > 0)
        {
            var e = stack.Pop();
            if (string.Equals(e.GetAttribute("data-slot"), slot, StringComparison.Ordinal))
            {
                result.Add(e);
            }
            for (int i = e.Children.Count - 1; i >= 0; i--)
            {
                stack.Push(e.Children[i]);
            }
        }
        return result;
    }
}
