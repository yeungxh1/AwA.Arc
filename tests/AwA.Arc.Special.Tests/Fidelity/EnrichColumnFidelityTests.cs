using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using AwA.Arc;
using AwA.Arc.Special.Ai;
using AwAUI;
using AwAUI.Platform;
using AwAUI.UI;

namespace AwA.Arc.Special.Tests.Fidelity;

/// <summary>
/// 1:1 Fidelity and extreme-performance verification suite for <see cref="EnrichColumn"/>
/// against official <c>TKCode.Arc.Special.Ai.EnrichColumn</c>:
/// <list type="bullet">
///   <item>Pure formatting, density breakpoints, monogram, source resolution, and retained engine parity.</item>
///   <item>100% backward compatibility with existing <c>EnrichColumn</c> public API, records/enums, callbacks, and <c>data-slot</c> attributes.</item>
///   <item>Full staggered multi-worker enrichment run (Queued → Running spinner + shimmer → Done check draw-in + value fade → Failed + Retry) with strictly 0 per-frame DOM rebuilds (<c>BuildCount</c> constant across 180+ frames).</item>
///   <item>Stop (restores queued/running cells to prior state), Reset, Retry single row, Retry failed, Source link click, and inline Column Editor (BeginEdit / CancelEdit / SaveEdit) with 0 DOM rebuilds.</item>
///   <item>Async <c>EnrichAsync</c> delegate with <c>SetActivity</c>, cancellation, and exception handling, plus <c>InitialCells</c> seeding &amp; empty frame.</item>
///   <item>Light/Dark OKLCH rendering, Full/Reduced/Off motion compliance, and strictly 0 idle timers when settled or unmounted.</item>
/// </list>
/// </summary>
[Collection("SpecialTheme")]
public sealed partial class EnrichColumnFidelityTests
{
    private readonly struct MountedPair(SpecialTestHost host, EnrichColumn table) : IDisposable
    {
        public SpecialTestHost Host { get; } = host;
        public EnrichColumn Table { get; } = table;
        public void Deconstruct(out SpecialTestHost host, out EnrichColumn table)
        {
            host = Host;
            table = Table;
        }
        public void Dispose() => Host.Dispose();
    }

    private static MountedPair MountTable(
        ArcMotionLevel level = ArcMotionLevel.Full,
        ArcAppearance appearance = ArcAppearance.Light,
        float width = 760f,
        float height = 560f,
        Action<EnrichColumn>? setup = null)
    {
        var host = new SpecialTestHost(width: width, height: height);
        ArcThemeManager.Apply(ArcThemeState.Default with { Appearance = appearance, MotionLevel = level });
        EnrichColumn? mounted = null;
        var table = new EnrichColumn
        {
            OnReady = c => mounted = c,
        };
        setup?.Invoke(table);
        host.Mount(new Div
        {
            Class = "p-4 flex items-start justify-center bg-background",
            Children = [table],
        });
        Assert.NotNull(mounted);
        return new MountedPair(host, mounted!);
    }

    // ---- 1. Pure Unit Parity ----

    [Theory]
    [InlineData(640, EnrichColumnDensity.Regular)]
    [InlineData(560, EnrichColumnDensity.Regular)]
    [InlineData(559, EnrichColumnDensity.Compact)]
    [InlineData(440, EnrichColumnDensity.Compact)]
    [InlineData(439, EnrichColumnDensity.Narrow)]
    [InlineData(320, EnrichColumnDensity.Narrow)]
    public void Density_Breakpoints_Match_Official(double width, EnrichColumnDensity expected)
    {
        Assert.Equal(expected, EnrichColumnTokens.DensityFor(width));
    }

    [Fact]
    public void Monogram_Labels_And_SourceResolution_Match_Official()
    {
        Assert.Equal("L", EnrichColumnLogoEngine.Monogram("Linear"));
        Assert.Equal("A", EnrichColumnLogoEngine.Monogram("  acme"));
        Assert.Equal("3", EnrichColumnLogoEngine.Monogram("37signals"));
        Assert.Equal("?", EnrichColumnLogoEngine.Monogram("   "));

        var labels = EnrichColumnLabels.Default;
        Assert.Equal("1 row", labels.Rows(1));
        Assert.Equal("7 rows", labels.Rows(7));
        Assert.Equal("4 of 5 enriched", labels.Progress(4, 5));
        Assert.Equal("1 failed", labels.FailedCount(1));
        Assert.Equal("Enriching 5 rows.", labels.AnnounceRun(5));
        Assert.Equal("Stopped. 3 of 5 rows enriched.", labels.AnnounceStopped(3, 5));
        Assert.Equal("Done. 4 of 5 rows enriched, 1 failed.", labels.AnnounceFinished(4, 1, 5));
        Assert.Equal("Done. 5 of 5 rows enriched.", labels.AnnounceFinished(5, 0, 5));

        var res = new EnrichColumnResult("Free", "linear.app/pricing");
        var src = res.ResolveSource();
        Assert.NotNull(src);
        Assert.Equal("linear.app/pricing", src!.Label);
        Assert.Equal("https://linear.app/pricing", src.Href);
    }

    [Fact]
    public void StatusGlyph_Engine_Crossfades_Spins_DrawsCheck_And_Respects_MotionLevel()
    {
        var glyph = new EnrichColumnStatusGlyphEngine();
        Assert.Equal(EnrichColumnCellStatus.Idle, glyph.Status);
        Assert.False(glyph.IsAnimating(ArcMotionLevel.Full));

        // Transition to Running in Full motion: 2 overlapping layers + spinner turns at 360/0.8 = 450 deg/s
        glyph.TransitionTo(EnrichColumnCellStatus.Running, ArcMotionLevel.Full);
        Assert.Equal(2, glyph.LayerCount);
        Assert.True(glyph.IsAnimating(ArcMotionLevel.Full));

        glyph.Step(0.4, ArcMotionLevel.Full);
        Assert.Equal(1, glyph.LayerCount);
        Assert.InRange(glyph.SpinAngleDegrees, 175.0, 185.0);

        // Reduced motion turns spinner at half speed (225 deg/s)
        double before = glyph.SpinAngleDegrees;
        glyph.Step(0.4, ArcMotionLevel.Reduced);
        double delta = (glyph.SpinAngleDegrees - before + 360.0) % 360.0;
        Assert.InRange(delta, 85.0, 95.0);

        // Transition to Done in Full motion draws checkmark over 240 ms then settles completely
        glyph.TransitionTo(EnrichColumnCellStatus.Done, ArcMotionLevel.Full);
        Assert.True(glyph.IsAnimating(ArcMotionLevel.Full));
        glyph.Step(0.30, ArcMotionLevel.Full);
        Assert.Equal(1, glyph.LayerCount);
        Assert.False(glyph.IsAnimating(ArcMotionLevel.Full));

        // Off motion snaps immediately with 0 animation frames
        glyph.TransitionTo(EnrichColumnCellStatus.Failed, ArcMotionLevel.Off);
        Assert.Equal(1, glyph.LayerCount);
        Assert.Equal(EnrichColumnCellStatus.Failed, glyph.Status);
        Assert.False(glyph.IsAnimating(ArcMotionLevel.Off));
    }

    [Theory]
    [InlineData(304, true)]
    [InlineData(372, true)]
    [InlineData(599, false)]
    [InlineData(760, false)]
    public void Accounts_Stack_Results_Below_Company_Only_On_Compact_Cards(int width, bool stacked)
    {
        using var pair = MountTable(width: width + 32, height: 980, setup: table =>
        {
            table.Simulation = EnrichColumnSimulation.CreateAccounts();
            table.AutoRun = false;
        });
        var host = pair.Host;
        var card = host.FindBySlot("arc-enrich-column")!.GetBoundingClientRect();
        var row = host.FindBySlot("arc-enrich-column-row")!.GetBoundingClientRect();
        var cell = host.FindBySlot("arc-enrich-column-cell")!.GetBoundingClientRect();
        Assert.Equal(width, card.Width);
        Assert.Equal(stacked ? 79 : 45, row.Height);
        Assert.True(stacked ? cell.Y >= row.Y + 30 : cell.X >= row.X + row.Width * 0.3f);
        Assert.True(cell.Right <= row.Right && cell.Bottom <= row.Bottom);
        var edit = host.FindBySlot("arc-enrich-column-edit")!;
        host.Click(edit);
        for (int i = 0; i < 22; i++) host.AdvanceClock(16);
        Assert.True(pair.Table.IsEditing);
        var save = host.FindBySlot("arc-enrich-column-save")!.GetBoundingClientRect();
        Assert.True(save.X >= card.X && save.Right <= card.Right);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void Accounts_ManualRun_Citation_Retry_And_Edit()
    {
        EnrichColumnSource? opened = null;
        using var pair = MountTable(width: 631, setup: t =>
        {
            t.Simulation = EnrichColumnSimulation.CreateAccounts();
            t.AutoRun = false;
            t.OnSourceRequested = (_, source) => opened = source;
        });
        var (host, table) = pair;
        Assert.Equal("Accounts", table.DisplayedTitle);
        Assert.Equal(EnrichColumnCellStatus.Idle, table.GetCell("linear").Status);
        Assert.False(table.HasActiveTimers);
        host.Click(host.FindBySlot("arc-enrich-column-run")!);
        for (int i = 0; i < 16; i++) host.AdvanceClock(16);
        Assert.Equal(EnrichColumnCellStatus.Running, table.GetCell("vercel").Status);
        Assert.Equal(EnrichColumnCellStatus.Queued, table.GetCell("notion").Status);
        for (int i = 0; i < 300; i++) host.AdvanceClock(16);
        Assert.Equal((4, 1, 5), table.Counts());
        Assert.Equal("No dated source found", table.GetCell("retool").Error);
        host.Click(host.FindAllBySlot("arc-enrich-column-source")[0]);
        Assert.Equal("linear.app/now", opened?.Label);
        host.Click(host.FindAllBySlot("arc-enrich-column-retry")[4]);
        for (int i = 0; i < 135; i++) host.AdvanceClock(16);
        Assert.Equal((5, 0, 5), table.Counts());
        Assert.Equal("techcrunch.com", table.GetCell("retool").Source?.Label);
        Assert.False(table.HasActiveTimers);
        Assert.False(table.HasActiveAnimationLoop);
        host.Click(host.FindBySlot("arc-enrich-column-edit")!);
        for (int i = 0; i < 25; i++) host.AdvanceClock(16);
        table.SaveEdit("Funding", "Find the most recent funding round");
        Assert.True(table.IsRunning);
        Assert.Equal("Funding", table.EffectiveColumn.Name);
        Assert.Equal(1, table.BuildCount);
    }

    [Theory]
    [InlineData(KeyModifiers.Control)]
    [InlineData(KeyModifiers.Meta)]
    public void Accounts_Editor_Focus_Cancel_And_Save_Shortcuts(KeyModifiers modifier)
    {
        using var pair = MountTable(width: 631, height: 800, setup: t =>
        {
            t.Simulation = EnrichColumnSimulation.CreateAccounts();
            t.AutoRun = false;
        });
        var (host, table) = pair;
        var edit = host.FindBySlot("arc-enrich-column-edit")!;
        host.Click(edit);
        host.AdvanceClock(350);
        Assert.Same(host.FindBySlot("arc-enrich-column-prompt-input"), host.Focused);
        host.KeyDown(host.FindBySlot("arc-enrich-column-save")!, PhysicalKey.Escape);
        Assert.False(table.IsEditing);
        Assert.False(table.IsRunning);
        Assert.Same(edit, host.Focused);
        host.AdvanceClock(350);
        host.Click(edit);
        host.AdvanceClock(350);
        var prompt = host.FindBySlot("arc-enrich-column-prompt-input")!;
        Assert.Same(prompt, host.Focused);
        host.KeyDown(prompt, PhysicalKey.Enter, mods: modifier);
        Assert.False(table.IsEditing);
        Assert.True(table.IsRunning);
        Assert.Same(edit, host.Focused);
        Assert.Equal(1, table.BuildCount);
        Assert.Empty(host.Diagnostics);
    }

    // ---- 2. Backward-Compatible Slots & Zero Idle Timers on Idle Mount ----

    [Fact]
    public void Idle_Mount_Renders_All_Slots_With_Zero_Idle_Timers()
    {
        using var pair = MountTable(setup: t => t.AutoRun = false);
        var (host, table) = pair;

        Assert.NotNull(host.FindBySlot("arc-enrich-column"));
        Assert.NotNull(host.FindBySlot("arc-enrich-column-run"));
        Assert.NotNull(host.FindBySlot("arc-enrich-column-edit"));
        Assert.NotNull(host.FindBySlot("arc-enrich-column-editor"));
        Assert.NotNull(host.FindBySlot("arc-enrich-column-progress-bar"));
        Assert.NotNull(host.FindBySlot("arc-enrich-column-counter"));
        Assert.NotNull(host.FindBySlot("arc-enrich-column-announcer"));
        Assert.Equal(5, host.FindAllBySlot("arc-enrich-column-row").Count);
        Assert.Equal(5, host.FindAllBySlot("arc-enrich-column-status").Count);
        Assert.Equal(5, host.FindAllBySlot("arc-enrich-column-cell").Count);
        Assert.Equal(5, host.FindAllBySlot("arc-enrich-column-retry").Count);

        Assert.False(table.IsRunning);
        Assert.Equal(0, table.DoneCount);
        Assert.Equal(0, table.FailedCount);
        Assert.Equal(5, table.TotalCount);
        Assert.Equal(1, table.BuildCount);
        Assert.False(table.HasActiveAnimationLoop);
        Assert.False(table.HasActiveTimers);
        Assert.Empty(host.Diagnostics);
    }

    // ---- 3. EXTREME PERF: Full Enrichment Run = Strictly 0 Per-Frame DOM Rebuilds across 180+ Frames ----

    [Fact]
    public void Full_Enrichment_Run_Zero_Dom_Rebuilds_Across_180_Frames_And_Zero_Idle_Timers_When_Settled()
    {
        int cellEvents = 0;
        int completedDone = -1;
        int completedFailed = -1;

        using var pair = MountTable(level: ArcMotionLevel.Full, setup: t =>
        {
            t.AutoRun = true;
            t.Concurrency = 2;
            t.OnCellChanged = (_, _, _) => cellEvents++;
            t.OnRunCompleted = (d, f) => { completedDone = d; completedFailed = f; };
        });
        var (host, table) = pair;

        Assert.Equal(1, table.BuildCount);
        Assert.True(table.IsRunning);
        Assert.True(table.HasActiveAnimationLoop);

        // Step 180 frames (16 ms each = 2.88 s) — covers all 5 staggered rows + check draw-in + counter roll + progress settle
        for (int frame = 0; frame < 180; frame++)
        {
            host.AdvanceClock(16);
        }

        // Strictly ZERO DOM rebuilds across the entire 180-frame enrichment lifecycle!
        Assert.Equal(1, table.BuildCount);

        // Default simulation: 4 done (Linear, Vercel, Raycast, Supabase) + 1 failed on attempt 1 (Stripe)
        Assert.False(table.IsRunning);
        Assert.Equal(4, table.DoneCount);
        Assert.Equal(1, table.FailedCount);
        Assert.Equal(4, completedDone);
        Assert.Equal(1, completedFailed);
        Assert.True(cellEvents >= 10);
        Assert.Equal(EnrichColumnCellStatus.Done, table.GetCell("linear").Status);
        Assert.Equal("Free · $8/seat", table.GetCell("linear").Value);
        Assert.Equal(EnrichColumnCellStatus.Failed, table.GetCell("stripe").Status);
        Assert.Equal("Rate limit (429)", table.GetCell("stripe").Error);

        // Zero idle timers once settled!
        Assert.False(table.HasActiveAnimationLoop);
        Assert.False(table.HasActiveTimers);
        Assert.NotEmpty(table.AnnouncementHistory);
        Assert.Empty(host.Diagnostics);
    }

    // ---- 4. Retry Failed, Retry Single Row, Stop (State Restore), Reset, Source Click ----

    [Fact]
    public void RetryFailed_Stop_Reset_And_SourceClick_Work_With_Zero_Dom_Rebuilds()
    {
        EnrichColumnSource? openedSource = null;

        using var pair = MountTable(setup: t =>
        {
            t.AutoRun = true;
            t.OnSourceRequested = (_, src) => openedSource = src;
        });
        var (host, table) = pair;

        // Complete initial run (4 done, 1 failed: stripe)
        for (int i = 0; i < 160; i++) host.AdvanceClock(16);
        Assert.Equal(4, table.DoneCount);
        Assert.Equal(1, table.FailedCount);
        Assert.Equal(1, table.BuildCount);

        // Click "Retry failed" button -> retries Stripe (attempt 2 succeeds!)
        host.Click(host.FindBySlot("arc-enrich-column-retry-failed")!);
        Assert.True(table.IsRunning);
        for (int i = 0; i < 60; i++) host.AdvanceClock(16);
        Assert.False(table.IsRunning);
        Assert.Equal(5, table.DoneCount);
        Assert.Equal(0, table.FailedCount);
        Assert.Equal(EnrichColumnCellStatus.Done, table.GetCell("stripe").Status);
        Assert.Equal("2.9% + 30¢ / txn", table.GetCell("stripe").Value);
        Assert.Equal(1, table.BuildCount);

        // Click source citation link on first row
        var sourceBtns = host.FindAllBySlot("arc-enrich-column-source");
        Assert.NotEmpty(sourceBtns);
        host.Click(sourceBtns[0]);
        Assert.NotNull(openedSource);
        Assert.Equal("linear.app/pricing", openedSource!.Label);

        // Re-run and Stop mid-flight: queued/running cells restore their previous Done values!
        host.Click(host.FindBySlot("arc-enrich-column-run")!);
        Assert.True(table.IsRunning);
        host.AdvanceClock(80);
        host.Click(host.FindBySlot("arc-enrich-column-run")!); // Stop
        Assert.False(table.IsRunning);
        Assert.Equal(5, table.DoneCount);
        Assert.Equal(1, table.BuildCount);

        // Reset clears all cells back to Idle
        host.Click(host.FindBySlot("arc-enrich-column-reset")!);
        for (int i = 0; i < 30; i++) host.AdvanceClock(16);
        Assert.Equal(0, table.DoneCount);
        Assert.Equal(0, table.FailedCount);
        Assert.Equal(EnrichColumnCellStatus.Idle, table.GetCell("linear").Status);
        Assert.Equal(1, table.BuildCount);
        Assert.False(table.HasActiveAnimationLoop);
        Assert.False(table.HasActiveTimers);
    }

    // ---- 5. Inline Column Editor (BeginEdit / CancelEdit / SaveEdit -> Re-run, 0 DOM Rebuilds) ----

    [Fact]
    public void Inline_Column_Editor_Opens_Cancels_Saves_And_Reruns_With_Zero_Dom_Rebuilds()
    {
        string? lastPrompt = null;
        EnrichColumnDefinition? lastCol = null;

        using var pair = MountTable(setup: t =>
        {
            t.AutoRun = false;
            t.OnPromptChanged = p => lastPrompt = p;
            t.OnColumnChanged = c => lastCol = c;
        });
        var (host, table) = pair;

        Assert.False(table.IsEditing);
        host.Click(host.FindBySlot("arc-enrich-column-edit")!);
        Assert.True(table.IsEditing);
        for (int i = 0; i < 25; i++) host.AdvanceClock(16);
        Assert.Equal(1, table.BuildCount);

        host.Click(host.FindBySlot("arc-enrich-column-cancel")!);
        Assert.False(table.IsEditing);
        for (int i = 0; i < 25; i++) host.AdvanceClock(16);
        Assert.Equal(1, table.BuildCount);

        table.BeginEdit();
        table.SaveEdit("Enterprise SLA", "Find uptime SLA and support response time");
        Assert.False(table.IsEditing);
        Assert.Equal("Enterprise SLA", lastCol?.Name);
        Assert.Equal("Find uptime SLA and support response time", lastPrompt);
        Assert.True(table.IsRunning);
        for (int i = 0; i < 160; i++) host.AdvanceClock(16);
        Assert.False(table.IsRunning);
        Assert.Equal(4, table.DoneCount);
        Assert.Equal(1, table.BuildCount);
    }

    // ---- 6. Custom Sync Enrich, Async EnrichAsync, InitialCells & Empty Frame ----

    [Fact]
    public void Custom_Sync_And_Async_Delegates_And_InitialCells_Work()
    {
        // Backward-compatible sync Enrich delegate
        using (var pair = MountTable(setup: t =>
        {
            t.Rows = [new EnrichColumnRow("a", "Alpha", "alpha.dev"), new EnrichColumnRow("b", "Beta", "beta.dev")];
            t.Enrich = (row, prompt, attempt) =>
                row.Id == "b" && attempt == 1
                    ? new EnrichColumnResult("", null, "Timeout")
                    : new EnrichColumnResult("OK:" + row.Primary, row.Secondary);
            t.AutoRun = true;
        }))
        {
            var (host, table) = pair;
            for (int i = 0; i < 60; i++) host.AdvanceClock(16);
            Assert.Equal(1, table.DoneCount);
            Assert.Equal(1, table.FailedCount);
            Assert.Equal("OK:Alpha", table.GetCell("a").Value);
            Assert.Equal("Timeout", table.GetCell("b").Error);
            Assert.Equal(1, table.BuildCount);
        }

        // Async EnrichAsync with SetActivity + InitialCells seeding
        using (var pair = MountTable(setup: t =>
        {
            t.Rows = [new EnrichColumnRow("r1", "Row One", "one.dev")];
            t.InitialCells = new Dictionary<string, EnrichColumnCell>
            {
                ["r1"] = EnrichColumnCell.Done("Cached value", new EnrichColumnSource("cache", "https://one.dev")),
            };
            t.AutoRun = true; // Should NOT auto-run because InitialCells already has a value
            t.EnrichAsync = (row, ctx) =>
            {
                ctx.SetActivity("Custom async lookup...");
                return Task.FromResult(new EnrichColumnResult("Fresh value", "one.dev"));
            };
        }))
        {
            var (host, table) = pair;
            Assert.False(table.IsRunning);
            Assert.Equal("Cached value", table.GetCell("r1").Value);
            table.Run();
            for (int i = 0; i < 20; i++) host.AdvanceClock(16);
            Assert.Equal("Fresh value", table.GetCell("r1").Value);
            Assert.Equal(1, table.BuildCount);
        }

        // Empty frame (Simulation = null, Rows = null)
        using (var pair = MountTable(setup: t =>
        {
            t.Simulation = null;
            t.Rows = null;
            t.AutoRun = true;
        }))
        {
            var (_, table) = pair;
            Assert.Equal(0, table.TotalCount);
            Assert.False(table.CanRun);
            Assert.False(table.IsRunning);
            Assert.False(table.HasActiveAnimationLoop);
        }
    }

    // ---- 7. Light & Dark OKLCH Rendering + Unmount Cleanup ----

    [Fact]
    public void Light_And_Dark_Oklch_Render_Cleanly_And_Unmount_Leaves_Zero_Timers()
    {
        using var lightPair = MountTable(appearance: ArcAppearance.Light, setup: t => t.AutoRun = true);
        for (int i = 0; i < 40; i++) lightPair.Host.AdvanceClock(16);
        using var lightBmp = lightPair.Host.RenderBitmap(Color.White);
        Assert.True(SpecialTestHost.CountNonColorPixels(lightBmp, Color.White) > 500);
        Assert.Empty(lightPair.Host.Diagnostics);

        using var darkPair = MountTable(appearance: ArcAppearance.Dark, setup: t => t.AutoRun = true);
        for (int i = 0; i < 40; i++) darkPair.Host.AdvanceClock(16);
        using var darkBmp = darkPair.Host.RenderBitmap(Color.Black);
        Assert.True(SpecialTestHost.CountNonColorPixels(darkBmp, Color.Black) > 500);
        Assert.Empty(darkPair.Host.Diagnostics);

        // Unmounting mid-run immediately cancels runner & stops animation loop
        var table = darkPair.Table;
        darkPair.Host.Dispose();
        Assert.False(table.IsRunning);
        Assert.False(table.HasActiveAnimationLoop);
        Assert.False(table.HasActiveTimers);
    }
}
