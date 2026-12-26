using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using AwA.Arc;
using AwA.Arc.Motion;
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
public sealed class GravityWellFidelityTests
{
    private static readonly string ShotDir = Path.Combine(Path.GetTempPath(), "awa-arc-fidelity-shots");

    private static GravityWellSimulation CreateSevenBySixField()
    {
        var xs = new double[42];
        var ys = new double[42];
        for (int i = 0; i < 42; i++)
        {
            xs[i] = 32 + (i % 7) * 72;
            ys[i] = 32 + (i / 7) * 72;
        }
        var sim = new GravityWellSimulation();
        sim.SetTiles(xs, ys);
        return sim;
    }

    private static bool RunSim(GravityWellSimulation sim, double seconds)
    {
        bool moving = false;
        for (double t = 0.0; t < seconds; t += 1.0 / 60.0)
        {
            moving = sim.Step(1.0 / 60.0);
        }
        return moving;
    }

    [Fact]
    public void Simulation_TilesNearWell_LeanInShrinkDimAndSinkUnderNeighbors()
    {
        var sim = CreateSevenBySixField();
        // Well placed between tile 9 (176, 104) and tile 10 (248, 104).
        sim.Aim(212, 104, snap: true);
        RunSim(sim, 1.5);

        Assert.Equal(1.0, sim.Presence, precision: 3);
        Assert.True(sim.OffsetX(9) > 5.0, $"Expected tile 9 to lean right toward well, got {sim.OffsetX(9):F2}");
        Assert.True(sim.OffsetX(10) < -5.0, $"Expected tile 10 to lean left toward well, got {sim.OffsetX(10):F2}");
        Assert.True(sim.Scale(9) < 0.75, $"Expected tile 9 to shrink < 0.75, got {sim.Scale(9):F3}");
        Assert.True(sim.Opacity(9) < 0.80, $"Expected tile 9 to dim < 0.80, got {sim.Opacity(9):F3}");
        Assert.True(sim.ZIndex(9) < sim.ZIndex(41), $"Expected deeper tile 9 (z={sim.ZIndex(9)}) under corner tile 41 (z={sim.ZIndex(41)})");
        Assert.True(sim.Scale(41) > 0.98, $"Expected far corner tile 41 barely affected, scale={sim.Scale(41):F3}");
        Assert.Equal(10, sim.ZIndex(41));
    }

    [Fact]
    public void Simulation_WellTrailsPointerWithoutOvershooting()
    {
        var sim = CreateSevenBySixField();
        sim.Aim(32, 32, snap: true);
        RunSim(sim, 0.5);
        sim.Aim(392, 32, snap: false);

        double furthest = 0.0;
        for (int i = 0; i < 90; i++)
        {
            sim.Step(1.0 / 60.0);
            furthest = Math.Max(furthest, sim.WellX);
        }

        Assert.True(furthest <= 392.5, $"Critically damped well should not overshoot, max={furthest:F2}");
        Assert.InRange(sim.WellX, 391.0, 393.0);
    }

    [Fact]
    public void Simulation_ComesToRestAfterRelease()
    {
        var sim = CreateSevenBySixField();
        sim.Aim(212, 104, snap: true);
        RunSim(sim, 1.0);
        sim.Release();

        bool moving = true;
        for (int i = 0; i < 900 && moving; i++)
        {
            moving = sim.Step(1.0 / 60.0);
        }

        Assert.False(moving);
        Assert.InRange(sim.Scale(9), 0.999, 1.001);
        Assert.InRange(sim.OffsetX(9), -0.05, 0.05);
    }

    [Fact]
    public void Simulation_ShockwaveTravelsAt900PxPerSec_KicksOutward_AndRingsOnce()
    {
        var sim = CreateSevenBySixField();
        sim.Pulse(32, 32);

        // After 0.1s the front is 90px out: tile 1 (72px away) is hit, tile 3 (216px away) is not yet.
        RunSim(sim, 0.1);
        Assert.True(sim.Ring(1) > 0.5, $"Expected tile 1 ring > 0.5, got {sim.Ring(1):F3}");
        Assert.Equal(0.0, sim.Ring(3));
        Assert.True(sim.OffsetX(1) > 1.0, $"Expected shockwave to kick tile 1 outward, got {sim.OffsetX(1):F2}");

        RunSim(sim, 0.25);
        Assert.True(sim.Ring(3) > 0.0, $"Expected tile 3 to be ringed by 0.35s, got {sim.Ring(3):F3}");

        RunSim(sim, 1.0);
        Assert.Equal(0, sim.WaveCount);

        RunSim(sim, 2.0);
        Assert.Equal(0.0, sim.Ring(1));
    }

    [Fact]
    public void Simulation_ReducedMotion_KeepsTilesStillAndFlashesRings()
    {
        var sim = CreateSevenBySixField();
        sim.CanMove = false;
        sim.Aim(212, 104, snap: true);
        sim.Pulse(212, 104);
        sim.Step(1.0 / 60.0);

        Assert.Equal(0, sim.WaveCount);
        Assert.True(sim.Ring(41) > 0.0);
        Assert.Equal(1.0, sim.Scale(9));
        Assert.Equal(0.0, sim.OffsetX(9));
    }

    [Fact]
    public void Simulation_BarelyReachedTiles_StayFullyOpaque()
    {
        var sim = CreateSevenBySixField();
        sim.Aim(32, 32, snap: true);
        for (int i = 0; i < 60; i++)
        {
            sim.Step(1.0 / 60.0);
        }
        Assert.True(sim.Opacity(0) < 0.8);
        Assert.Equal(1.0, sim.Opacity(41));
    }

    [Theory]
    [InlineData(600, 0, 56, 8, 9)]
    [InlineData(600, 7, 56, 8, 7)]
    [InlineData(100, 0, 56, 8, 1)]
    [InlineData(64, 0, 56, 8, 1)]
    public void Layout_ColumnsFor_MatchesAutoFillMinmax(double width, int columns, double minTile, double gap, int expected)
    {
        Assert.Equal(expected, GravityWellSimulation.ColumnsFor(width, columns, minTile, gap));
    }

    [Fact]
    public void RichGrid_LaysOutSquareTiles_InFixedAndAutoFillColumns()
    {
        using var host = new SpecialTestHost(width: 720f, height: 720f);
        var well = new GravityWell
        {
            Width = 560f,
            Columns = 7,
            Gap = 8.0,
            Children = BuildMoodboardTiles(42),
        };
        host.Mount(new Div { Class = "p-4", Children = [well] });

        var tiles = host.FindAllBySlot("arc-gravity-well-tile");
        Assert.Equal(42, tiles.Count);

        // (560 - 6 * 8) / 7 = 73.1428...
        var first = tiles[0].BoundingRect;
        Assert.InRange(first.Width, 72.5f, 73.8f);
        Assert.InRange(first.Height, first.Width - 0.5f, first.Width + 0.5f);

        // Verify auto-fill mode (Columns = 0, MinTileSize = 64, Gap = 10, Width = 560 => floor((560+10)/(64+10)) = 7 cols)
        using var autoHost = new SpecialTestHost(width: 720f, height: 720f);
        var autoWell = new GravityWell
        {
            Width = 560f,
            MinTileSize = 64.0,
            Gap = 10.0,
            Radius = 120.0,
            Children = BuildTeamTiles(),
        };
        autoHost.Mount(new Div { Class = "p-4", Children = [autoWell] });

        var teamTiles = autoHost.FindAllBySlot("arc-gravity-well-tile");
        Assert.Equal(24, teamTiles.Count);
        var teamFirst = teamTiles[0].BoundingRect;
        Assert.InRange(teamFirst.Width, 70.5f, 72.2f);
        Assert.InRange(teamFirst.Height, teamFirst.Width - 0.5f, teamFirst.Width + 0.5f);
        Assert.Empty(host.Diagnostics);
        Assert.Empty(autoHost.Diagnostics);
    }

    [Fact]
    public void Accessibility_NamedFocusableGroup_WithRoleDescription()
    {
        using var host = new SpecialTestHost(width: 640f, height: 640f);
        host.Mount(new GravityWell
        {
            Width = 560f,
            Columns = 7,
            Label = "Team",
            Children = BuildTeamTiles(),
        });

        var root = host.FindBySlot("arc-gravity-well")!;
        Assert.Equal("group", root.GetAttribute("role"));
        Assert.Equal("Team", root.GetAttribute("aria-label"));
        Assert.Equal("gravity well", root.GetAttribute("aria-roledescription"));
        Assert.Equal("0", root.GetAttribute("tabindex"));
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void PointerMoveAndClick_BendsTiles_FiresPulsed_WithZeroDomRebuilds()
    {
        using var host = new SpecialTestHost(width: 680f, height: 640f);
        var pulses = new List<Point>();
        var well = new GravityWell
        {
            Width = 560f,
            Columns = 7,
            OnPulsed = p => pulses.Add(p),
            Children = BuildMoodboardTiles(42),
        };
        host.Mount(new Div { Class = "p-4", Children = [well] });

        var rootBefore = host.FindBySlot("arc-gravity-well")!;
        var overlayBefore = host.FindBySlot("arc-gravity-well-overlay") as DrawingSurfaceElement;
        var tilesBefore = host.FindAllBySlot("arc-gravity-well-tile");
        var ringsBefore = host.FindAllBySlot("arc-gravity-well-ring");
        Assert.NotNull(overlayBefore);
        Assert.Equal(42, tilesBefore.Count);
        Assert.Equal(42, ringsBefore.Count);

        // Move pointer over tile 17 (row 2, col 3) and step frames
        var targetCenter = tilesBefore[17].BoundingRect.Center;
        host.MoveTo(targetCenter);
        for (int i = 0; i < 45; i++)
        {
            host.AdvanceClock(16);
        }

        // Zero DOM rebuilds: exact same element references!
        Assert.Same(rootBefore, host.FindBySlot("arc-gravity-well"));
        Assert.Same(overlayBefore, host.FindBySlot("arc-gravity-well-overlay"));
        var tilesMid = host.FindAllBySlot("arc-gravity-well-tile");
        Assert.Same(tilesBefore[17], tilesMid[17]);

        Assert.True(tilesMid[17].HasVisualOverride, "Expected visual override on tile 17");
        Assert.Null(tilesMid[17].GetStyleOverride("transform"));
        Assert.Null(tilesMid[17].GetStyleOverride("opacity"));
        Assert.True(tilesMid[17].VisualOverride.ScaleX < 0.85f, $"Expected shrunken tile 17, got scale={tilesMid[17].VisualOverride.ScaleX}");
        Assert.True(tilesMid[17].VisualOverride.Opacity < 0.80f, $"Expected dimmed tile 17, got opacity={tilesMid[17].VisualOverride.Opacity}");
        string? z = tilesMid[17].GetStyleOverride("z-index");
        Assert.NotNull(z);
        Assert.True(int.Parse(z!, CultureInfo.InvariantCulture) < 10, $"Expected sunken tile 17 z-index < 10, got z={z}");

        // Click to send a shockwave
        host.ClickAt(targetCenter);
        Assert.Single(pulses);
        host.AdvanceClock(16);
        host.AdvanceClock(16);

        string? ringOp = ringsBefore[17].GetStyleOverride("opacity");
        Assert.NotNull(ringOp);
        Assert.True(double.Parse(ringOp!, CultureInfo.InvariantCulture) > 0.3, $"Expected active shockwave ring on tile 17, got opacity={ringOp}");
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void KeyboardNavigation_MovesWellAndPulsesWithSpaceAndEnter()
    {
        using var host = new SpecialTestHost(width: 680f, height: 640f);
        var pulses = new List<Point>();
        var well = new GravityWell
        {
            Width = 560f,
            Columns = 7,
            OnPulsed = p => pulses.Add(p),
            Children = BuildMoodboardTiles(42),
        };
        host.Mount(new Div { Class = "p-4", Children = [well] });

        var root = host.FindBySlot("arc-gravity-well")!;
        root.Focus(new FocusOptions { Origin = FocusOrigin.Keyboard, FocusVisible = true });
        host.Frame();
        Assert.Equal(0, well.CurrentIndex);

        host.KeyDown(root, PhysicalKey.ArrowRight);
        host.KeyDown(root, PhysicalKey.ArrowDown);
        Assert.Equal(8, well.CurrentIndex);

        host.KeyDown(root, PhysicalKey.ArrowLeft);
        Assert.Equal(7, well.CurrentIndex);

        host.KeyDown(root, PhysicalKey.End);
        Assert.Equal(41, well.CurrentIndex);

        host.KeyDown(root, PhysicalKey.ArrowDown);
        Assert.Equal(41, well.CurrentIndex);

        host.KeyDown(root, PhysicalKey.Home);
        Assert.Equal(0, well.CurrentIndex);

        host.KeyDown(root, PhysicalKey.Space, " ");
        host.KeyDown(root, PhysicalKey.Enter, "Enter");
        Assert.Equal(2, pulses.Count);

        var gridRect = host.FindBySlot("arc-gravity-well-grid")!.BoundingRect;
        var tile0 = host.FindAllBySlot("arc-gravity-well-tile")[0].BoundingRect;
        var expectedCenter = new Point(
            (tile0.Left - gridRect.Left) + tile0.Width * 0.5f,
            (tile0.Top - gridRect.Top) + tile0.Height * 0.5f);
        Assert.InRange(pulses[0].X, expectedCenter.X - 1f, expectedCenter.X + 1f);
        Assert.InRange(pulses[0].Y, expectedCenter.Y - 1f, expectedCenter.Y + 1f);

        for (int i = 0; i < 30; i++)
        {
            host.AdvanceClock(16);
        }
        Assert.True(well.Simulation.Presence > 0.9);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void ReducedAndOffMotion_RespectsMotionMatrix()
    {
        // Reduced motion: tiles never move/scale, shockwave flashes rings
        using (var host = new SpecialTestHost(width: 640f, height: 560f))
        {
            var well = new GravityWell
            {
                Width = 520f,
                Columns = 6,
                MotionLevelOverride = ArcMotionLevel.Reduced,
                Children = BuildTeamTiles(),
            };
            host.Mount(new Div { Class = "p-4", Children = [well] });
            var tile = host.FindAllBySlot("arc-gravity-well-tile")[8];
            var ring = host.FindAllBySlot("arc-gravity-well-ring")[8];
            host.ClickAt(tile.BoundingRect.Center);
            host.AdvanceClock(16);

            Assert.False(tile.HasVisualOverride);
            Assert.Null(tile.GetStyleOverride("transform"));
            string? ringOp = ring.GetStyleOverride("opacity");
            Assert.NotNull(ringOp);
            Assert.True(double.Parse(ringOp!, CultureInfo.InvariantCulture) > 0.5);
            Assert.Empty(host.Diagnostics);
        }

        // Off motion: tiles never move, rings stay 0, callback still fires
        using (var host = new SpecialTestHost(width: 640f, height: 560f))
        {
            int count = 0;
            var well = new GravityWell
            {
                Width = 520f,
                Columns = 6,
                MotionLevelOverride = ArcMotionLevel.Off,
                OnPulsed = _ => count++,
                Children = BuildTeamTiles(),
            };
            host.Mount(new Div { Class = "p-4", Children = [well] });
            var tile = host.FindAllBySlot("arc-gravity-well-tile")[8];
            var ring = host.FindAllBySlot("arc-gravity-well-ring")[8];
            host.ClickAt(tile.BoundingRect.Center);
            host.AdvanceClock(16);

            Assert.Equal(1, count);
            Assert.False(tile.HasVisualOverride);
            Assert.Null(tile.GetStyleOverride("transform"));
            Assert.True(ring.GetStyleOverride("opacity") is null or "0");
            Assert.Empty(host.Diagnostics);
        }
    }

    [Fact]
    public void VisualShots_RenderDefaultInteractiveAndDarkAt2xRetina()
    {
        Directory.CreateDirectory(ShotDir);

        string defaultPath = Path.Combine(ShotDir, "GravityWell_default.png");
        string interactivePath = Path.Combine(ShotDir, "GravityWell_interactive.png");
        string darkPath = Path.Combine(ShotDir, "GravityWell_dark.png");

        // 1. Default resting state (Light theme): official Studio Moodboard (42 tiles, 7 cols) + Team (24 tiles, auto-fill)
        RenderVisualShot(
            defaultPath,
            width: 1120f,
            height: 620f,
            appearance: ArcAppearance.Light,
            rootNode: BuildVisualShowcaseScene("GravityWell · Default", "7-column Studio Moodboard (42 tiles) & auto-fill Team grid (24 tiles, MinTileSize 64)"),
            interact: null);

        // 2. Interactive state (Light theme): deep gravitational well warping the moodboard + live shockwave rings rolling across Team
        RenderVisualShot(
            interactivePath,
            width: 1120f,
            height: 620f,
            appearance: ArcAppearance.Light,
            rootNode: BuildVisualShowcaseScene("GravityWell · Interactive Warp & Shockwave", "Pointer bending the moodboard (Strength 1.2) · expanding 900 px/s shockwave rings on Team"),
            interact: (root, clock, runFrames) =>
            {
                var wells = FindAllBySlot(root.RootElement, "arc-gravity-well");
                Assert.True(wells.Count >= 2);

                // Hover deeply over tile #17 of the moodboard (left well)
                var moodTiles = FindAllBySlot(wells[0], "arc-gravity-well-tile");
                var p1 = moodTiles[17].BoundingRect.Center;
                var now = TimeSpan.FromMilliseconds(16);
                root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Move, PointerType.Mouse, 1, p1, PointerButtons.None, PointerButtons.None, KeyModifiers.None, now));
                runFrames();
                for (int i = 0; i < 42; i++)
                {
                    clock.Advance(TimeSpan.FromMilliseconds(16));
                    runFrames();
                }

                // Trigger a fresh shockwave + well on tile #10 of Team (right well)
                var teamTiles = FindAllBySlot(wells[1], "arc-gravity-well-tile");
                var p2 = teamTiles[10].BoundingRect.Center;
                now += TimeSpan.FromMilliseconds(16);
                root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Move, PointerType.Mouse, 1, p2, PointerButtons.None, PointerButtons.None, KeyModifiers.None, now));
                root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Down, PointerType.Mouse, 1, p2, PointerButtons.Left, PointerButtons.Left, KeyModifiers.None, now));
                root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Up, PointerType.Mouse, 1, p2, PointerButtons.Left, PointerButtons.None, KeyModifiers.None, now));
                runFrames();

                // Advance ~115ms so shockwave front has expanded ~104px, flashing a clear ring halo around the origin while moodboard remains bent!
                for (int i = 0; i < 7; i++)
                {
                    clock.Advance(TimeSpan.FromMilliseconds(16));
                    runFrames();
                }
            });

        // 3. Dark theme state: Studio Moodboard + Team grid in dark mode with active well + shockwave rings
        RenderVisualShot(
            darkPath,
            width: 1120f,
            height: 620f,
            appearance: ArcAppearance.Dark,
            rootNode: BuildVisualShowcaseScene("GravityWell · Dark Theme", "Dark surface tokens · live gravitational well on Moodboard & shockwave on Team"),
            interact: (root, clock, runFrames) =>
            {
                var wells = FindAllBySlot(root.RootElement, "arc-gravity-well");
                Assert.True(wells.Count >= 2);

                var moodTiles = FindAllBySlot(wells[0], "arc-gravity-well-tile");
                var p1 = moodTiles[17].BoundingRect.Center;
                var now = TimeSpan.FromMilliseconds(16);
                root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Move, PointerType.Mouse, 1, p1, PointerButtons.None, PointerButtons.None, KeyModifiers.None, now));
                runFrames();
                for (int i = 0; i < 36; i++)
                {
                    clock.Advance(TimeSpan.FromMilliseconds(16));
                    runFrames();
                }

                // Trigger a shockwave on Team (right well) while Moodboard stays deeply bent
                var teamTiles = FindAllBySlot(wells[1], "arc-gravity-well-tile");
                var p2 = teamTiles[10].BoundingRect.Center;
                now += TimeSpan.FromMilliseconds(16);
                root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Move, PointerType.Mouse, 1, p2, PointerButtons.None, PointerButtons.None, KeyModifiers.None, now));
                root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Down, PointerType.Mouse, 1, p2, PointerButtons.Left, PointerButtons.Left, KeyModifiers.None, now));
                root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Up, PointerType.Mouse, 1, p2, PointerButtons.Left, PointerButtons.None, KeyModifiers.None, now));
                runFrames();

                for (int i = 0; i < 7; i++)
                {
                    clock.Advance(TimeSpan.FromMilliseconds(16));
                    runFrames();
                }
            });

        Assert.True(File.Exists(defaultPath));
        Assert.True(File.Exists(interactivePath));
        Assert.True(File.Exists(darkPath));
    }

    private static Node BuildVisualShowcaseScene(string title, string subtitle)
    {
        return new Div
        {
            Class = "flex w-full h-full flex-col bg-background text-foreground",
            Style = "padding: 28px 32px; gap: 20px;",
            Children =
            [
                new Div
                {
                    Class = "flex flex-col",
                    Style = "gap: 4px;",
                    Children =
                    [
                        new UIText(title) { Class = "text-lg font-semibold text-foreground" },
                        new UIText(subtitle) { Class = "text-xs text-muted" },
                    ],
                },
                new Div
                {
                    Class = "flex w-full items-start",
                    Style = "gap: 28px;",
                    Children =
                    [
                        // Left: Preview moodboard (42 tiles in 7 columns)
                        new Div
                        {
                            Class = "flex flex-col",
                            Style = "width: 540px; gap: 8px;",
                            Children =
                            [
                                new UIText("Preview · Studio moodboard (7 columns · 42 tiles)") { Class = "text-xs font-medium text-secondary" },
                                new Div
                                {
                                    Class = "w-full overflow-hidden rounded-surface border border-border bg-surface",
                                    Style = "padding: 18px;",
                                    Children =
                                    [
                                        new GravityWell
                                        {
                                            Label = "Studio moodboard",
                                            Columns = 7,
                                            Strength = 1.2,
                                            Children = BuildMoodboardTiles(42),
                                        },
                                    ],
                                },
                            ],
                        },
                        // Right: Team (24 teammates, auto-fill MinTileSize=64, Gap=10, Radius=120)
                        new Div
                        {
                            Class = "flex flex-col",
                            Style = "width: 480px; gap: 8px;",
                            Children =
                            [
                                new UIText("Team · Auto-fill grid (MinTileSize 64 · Gap 10 · Radius 120)") { Class = "text-xs font-medium text-secondary" },
                                new Div
                                {
                                    Class = "w-full rounded-surface border border-border bg-surface",
                                    Style = "padding: 18px;",
                                    Children =
                                    [
                                        new GravityWell
                                        {
                                            Label = "Team",
                                            MinTileSize = 64.0,
                                            Gap = 10.0,
                                            Radius = 120.0,
                                            Strength = 1.35,
                                            Children = BuildTeamTiles(),
                                        },
                                    ],
                                },
                            ],
                        },
                    ],
                },
            ],
        };
    }

    private static NodeList BuildMoodboardTiles(int count)
    {
        (string Top, string Bottom, string Acc, string Acc2)[] palettes =
        [
            ("#2b3a4a", "#d9b48f", "#f3dec0", "#1e2731"),
            ("#d8cfc2", "#9e8f7c", "#52463a", "#efeae1"),
            ("#3a5a56", "#88ab9d", "#dce7df", "#203431"),
            ("#b86b4b", "#e6b895", "#f8e2ce", "#6e3824"),
            ("#1f2638", "#4e6487", "#c6d8ec", "#f2b880"),
            ("#c9b99f", "#8a7254", "#3d2f20", "#f4ede1"),
            ("#5c6b73", "#c2cad0", "#eef2f4", "#2e3940"),
            ("#6d4c5b", "#c99793", "#f4dcd6", "#3d2531"),
            ("#384c3c", "#95a882", "#e5ead9", "#1f2b21"),
            ("#a8763e", "#e3c58e", "#faf0d7", "#5c3e1b"),
            ("#2e4756", "#6f92a3", "#d7e6ec", "#e29578"),
            ("#8c6252", "#cfa995", "#f5e6dc", "#472c22"),
            ("#43425d", "#8d86a8", "#e4e0ef", "#d4a373"),
            ("#7e8d72", "#cbd3be", "#f2f4ec", "#3c4735"),
        ];

        var list = new NodeList(count);
        for (int i = 0; i < count; i++)
        {
            var p = palettes[(i * 3 + i / 7) % palettes.Length];
            int motif = i % 6;
            var layers = new NodeList(4);
            layers.Add(new Div { Style = $"position:absolute;left:0;right:0;bottom:0;height:54%;background:{p.Bottom};opacity:0.72;" });
            switch (motif)
            {
                case 0:
                    layers.Add(new Div { Style = $"position:absolute;left:0;right:0;bottom:0;height:38%;background:{p.Acc2};opacity:0.86;" });
                    layers.Add(new Div { Style = $"position:absolute;right:18%;top:16%;width:32%;height:32%;border-radius:9999px;background:{p.Acc};opacity:0.95;" });
                    break;
                case 1:
                    layers.Add(new Div { Style = $"position:absolute;left:20%;right:20%;bottom:0;height:68%;border-top-left-radius:999px;border-top-right-radius:999px;background:{p.Acc2};opacity:0.88;" });
                    layers.Add(new Div { Style = $"position:absolute;left:33%;right:33%;bottom:0;height:46%;border-top-left-radius:999px;border-top-right-radius:999px;background:{p.Acc};opacity:0.62;" });
                    break;
                case 2:
                    layers.Add(new Div { Style = $"position:absolute;left:12%;bottom:12%;width:54%;height:54%;border-radius:9999px;background:{p.Acc2};opacity:0.86;" });
                    layers.Add(new Div { Style = $"position:absolute;right:12%;top:16%;width:38%;height:38%;border-radius:9999px;background:{p.Acc};opacity:0.92;" });
                    break;
                case 3:
                    layers.Add(new Div { Style = $"position:absolute;left:-12%;top:10%;width:74%;height:74%;border-radius:14px;background:{p.Acc};opacity:0.34;transform:rotate(-18deg);" });
                    layers.Add(new Div { Style = $"position:absolute;right:14%;bottom:12%;width:38%;height:48%;border-radius:6px;background:{p.Acc2};opacity:0.84;" });
                    break;
                case 4:
                    layers.Add(new Div { Style = $"position:absolute;left:16%;top:16%;right:16%;bottom:16%;border-radius:6px;background:{p.Acc};opacity:0.90;" });
                    layers.Add(new Div { Style = $"position:absolute;left:28%;top:28%;right:28%;bottom:30%;border-radius:9999px;background:{p.Acc2};opacity:0.80;" });
                    break;
                default:
                    layers.Add(new Div { Style = $"position:absolute;left:12%;bottom:0;width:44%;height:64%;border-top-left-radius:8px;border-top-right-radius:8px;background:{p.Acc2};opacity:0.86;" });
                    layers.Add(new Div { Style = $"position:absolute;right:12%;bottom:0;width:42%;height:42%;border-top-left-radius:8px;border-top-right-radius:8px;background:{p.Acc};opacity:0.88;" });
                    break;
            }
            layers.Add(new Div { Style = "position:absolute;left:0;right:0;top:0;height:22%;background:rgba(255,255,255,0.12);" });
            list.Add(new Div
            {
                Class = "relative w-full h-full overflow-hidden",
                Style = $"background:{p.Top};",
                Children = layers,
            });
        }
        return list;
    }

    private static NodeList BuildTeamTiles()
    {
        string[] names =
        [
            "Ines Moreau", "Kofi Mensah", "Lena Fischer", "Arjun Patel", "Mira Holm", "Tomás Ruiz", "Yuki Sato", "Noor Haddad",
            "Owen Price", "Sana Iqbal", "Elias Berg", "Priya Nair", "Hugo Lambert", "Zara Okafor", "Felix Wagner", "Ana Costa",
            "Rhys Morgan", "Lea Novak", "Omar Farouk", "Ivy Chen", "Jonas Keller", "Maya Levi", "Theo Laurent", "Aiko Mori",
        ];
        string[] tints = ["#d9c2a5", "#b8c7a3", "#a9bcd6", "#d7a99a", "#c9b6d8", "#e2d3a4", "#a7cfc9", "#cfcfcf"];

        var list = new NodeList(names.Length);
        for (int i = 0; i < names.Length; i++)
        {
            string initials = string.Concat(names[i].Split(' ').Select(part => part[0]));
            string tint = tints[i * 5 % tints.Length];
            list.Add(new Div
            {
                Class = "flex w-full h-full items-center justify-center select-none",
                Style = $"background:{tint};",
                AriaLabel = names[i],
                Children =
                [
                    new UIText(initials)
                    {
                        Class = "text-sm font-medium",
                        Style = "color:#1f1f1f;",
                    },
                ],
            });
        }
        return list;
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
