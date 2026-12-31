using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using AwA.Arc;
using AwA.Arc.Special.Ai;
using AwAUI;
using AwAUI.UI;

namespace AwA.Arc.Special.Tests.Fidelity;

/// <summary>
/// 1:1 Fidelity and extreme-performance verification suite for <see cref="AskYourData"/>
/// against official <c>TKCode.Arc.Special.Ai.AskYourData</c>:
/// <list type="bullet">
///   <item>Pure format, scale, stride, readout, token-cut, word-cut, and SQL syntax tokenizer parity.</item>
///   <item>Full lifecycle: Idle → Writing (streaming SQL + breathing skeleton) → Running (auto-fold SQL + rolling rows scanned) → Done (chart rise/draw + streaming insight) → Empty / Error / Stopped / Retry.</item>
///   <item>Interactive Bar / Line / Table switching, hover spotlight &amp; tooltip left/right flip, keyboard navigation, Copy → Check 1.9 s morph, and KeepSqlOpen / user-toggle precedence.</item>
///   <item>Extreme performance: strictly 0 per-frame DOM rebuilds (<c>BuildCount</c> constant) across 150+ frames of query simulation, SQL reveal, rolling rows, chart rise, hover scrubbing, and insight reveal; 0 idle timers when settled or unmounted.</item>
///   <item>Full / Reduced / Off motion compliance and Light / Dark OKLCH software rendering parity.</item>
/// </list>
/// </summary>
[Collection("SpecialTheme")]
public sealed partial class AskYourDataFidelityTests
{
    private readonly struct MountedPair(SpecialTestHost host, AskYourData card) : IDisposable
    {
        public SpecialTestHost Host { get; } = host;
        public AskYourData Card { get; } = card;

        public void Deconstruct(out SpecialTestHost host, out AskYourData card)
        {
            host = Host;
            card = Card;
        }

        public void Dispose() => Host.Dispose();
    }

    private static MountedPair MountCard(
        ArcMotionLevel level = ArcMotionLevel.Full,
        ArcAppearance appearance = ArcAppearance.Light,
        float width = 760f,
        float height = 760f,
        Action<AskYourData>? setup = null)
    {
        var host = new SpecialTestHost(width: width, height: height);
        ArcThemeManager.Apply(ArcThemeState.Default with { Appearance = appearance, MotionLevel = level });
        AskYourData? mounted = null;
        var card = new AskYourData
        {
            OnReady = c => mounted = c,
        };
        setup?.Invoke(card);
        host.Mount(new Div
        {
            Class = "p-4 flex items-start justify-center bg-background",
            Children = [card],
        });
        Assert.NotNull(mounted);
        return new MountedPair(host, mounted!);
    }

    // ---- 1. Pure Formatting, Scale, Readout, Tokenization & SQL Highlighter Parity ----

    [Fact]
    public void Format_Numbers_Duration_Meta_And_Scale_Match_Official_1To1()
    {
        Assert.Equal("18,342", AskYourDataFormat.Grouped(18342));
        Assert.Equal("1,284", AskYourDataFormat.Value(1284));
        Assert.Equal("3.95", AskYourDataFormat.Value(3.95));
        Assert.Equal("–", AskYourDataFormat.Value(double.NaN));

        Assert.Equal("214ms", AskYourDataFormat.Duration(214));
        Assert.Equal("1.2s", AskYourDataFormat.Duration(1240));

        var labels = AskYourDataLabels.Default;
        Assert.Equal("1 row", labels.Rows(1));
        Assert.Equal("48 rows", labels.Rows(48));

        var res = new AskYourDataResult { RowCount = 48, DurationMs = 214 };
        Assert.Equal("PostgreSQL · 48 rows · 214ms", AskYourDataFormat.Meta("PostgreSQL", null, res, labels));
        Assert.Equal("PostgreSQL · writing", AskYourDataFormat.Meta("PostgreSQL", "writing", null, labels));

        var (top, step) = AskYourDataFormat.NiceScale(94, 4);
        Assert.Equal(100.0, top);
        Assert.Equal(25.0, step);

        Assert.Equal(1, AskYourDataFormat.LabelStride(60, 46));
        Assert.Equal(2, AskYourDataFormat.LabelStride(30, 46));
        Assert.Equal(3, AskYourDataFormat.LabelStride(18, 46));
    }

    [Fact]
    public void Format_Readout_TokenEnds_WordEnds_And_SqlHighlighter_Work_Accurately()
    {
        var result = new AskYourDataResult(
            "Signups",
            null,
            ["W1", "W2"],
            [new("pro", "Pro", [60, 80]), new("team", "Team", [20, 30])],
            "SELECT count(*) FROM users WHERE active = true;",
            "Pro leads overall.")
        { Stacked = true };

        string readout = AskYourDataFormat.Readout(result, 0, AskYourDataFormat.Value, AskYourDataLabels.Default);
        Assert.Equal("W1: Pro 60, Team 20, total 80", readout);

        var tokenEnds = AskYourDataFormat.TokenEnds("SELECT count(*) FROM 'users'");
        Assert.True(tokenEnds.Count >= 5);
        Assert.Equal("SELECT count(*) FROM 'users'".Length, tokenEnds[^1]);

        var wordEnds = AskYourDataFormat.WordEnds("One two three");
        Assert.Equal([3, 7, 13], wordEnds);

        var spans = AskYourDataSqlHighlighter.TokenizeLine("SELECT count(*) FROM workspaces WHERE id >= 10 -- note".AsSpan());
        Assert.Contains(spans, s => s.Kind == AskYourDataSqlTokenKind.Keyword);
        Assert.Contains(spans, s => s.Kind == AskYourDataSqlTokenKind.Function);
        Assert.Contains(spans, s => s.Kind == AskYourDataSqlTokenKind.Number);
        Assert.Contains(spans, s => s.Kind == AskYourDataSqlTokenKind.Comment);
    }

    // ---- 2. Simulation Lifecycle, Auto-Fold, Stop, Empty, Error & Retry ----

    private static void SetupWeeklyQuestion(AskYourData card)
    {
        card.Simulation = AskYourDataSimulation.CreateWeeklySignups();
        card.AutoRun = true;
    }

    [Theory]
    [InlineData(304, 556)]
    [InlineData(372, 556)]
    [InlineData(522, 556)]
    [InlineData(523, 508)]
    [InlineData(599, 508)]
    public void Analytics_WritesAndFoldsSqlBeforeCountingWithoutMovingTheResult(int width, int height)
    {
        using var pair = MountCard(width: width + 32, height: 1200, setup: SetupWeeklyQuestion);
        var (host, card) = pair;
        var surface = host.FindBySlot("arc-ask-your-data")!;
        var toggle = host.FindBySlot("arc-ask-your-data-sql-toggle")!;
        for (int tick = 1; tick <= 235; tick++)
        {
            host.AdvanceClock(16);
            if (tick == 30)
            {
                Assert.Equal(AskYourDataStage.Writing, card.Stage);
                Assert.False(card.IsSqlOpen);
                Assert.Equal(height, surface.GetBoundingClientRect().Height);
            }
            if (tick == 70)
            {
                Assert.True(card.IsSqlOpen);
                Assert.Equal("true", toggle.GetAttribute("aria-expanded"));
                Assert.Equal("true", surface.GetAttribute("data-sql-open"));
                Assert.InRange(card.SqlRevealedLength, 1, card.Sql.Length - 1);
                Assert.Equal(height + 274, surface.GetBoundingClientRect().Height);
            }
            if (tick == 127)
            {
                Assert.Equal(AskYourDataStage.Running, card.Stage);
                Assert.False(card.IsSqlOpen);
                Assert.True(card.RowsScanned > 1000);
                Assert.Equal(height, surface.GetBoundingClientRect().Height);
                Assert.Contains("12 lines", card.SqlMetaText);
            }
        }

        Assert.Equal(AskYourDataStage.Done, card.Stage);
        Assert.Equal(height, surface.GetBoundingClientRect().Height);
        Assert.Contains("PostgreSQL · 48 rows · 214ms", toggle.GetAttribute("aria-label"));
        Assert.Equal(width <= 522 ? "48 rows" : "PostgreSQL · 48 rows · 214ms", card.SqlMetaText);
        Assert.Equal(width <= 522, card.IsCompact);
        Assert.False(card.HasActiveTimer);
        Assert.Equal(1, card.BuildCount);
        Assert.Empty(host.Diagnostics);
    }

    [Theory]
    [InlineData(336, "-compact")]
    [InlineData(631, "")]
    public void Analytics_ChartSelectionUsesOneTabStopAndMovesFocusWithTheResult(int width, string suffix)
    {
        using var pair = MountCard(width: width, height: 1160, setup: SetupWeeklyQuestion);
        var (host, card) = pair;
        for (int tick = 0; tick < 236; tick++) host.AdvanceClock(16);
        var tabs = new[] { "bar", "line", "table" }
            .Select(mode => host.FindBySlot("arc-ask-your-data-" + mode + suffix)!).ToArray();
        Assert.Same(tabs[0], Assert.Single(tabs, tab => tab.IsTabStop));
        tabs[0].Focus();
        foreach (var (key, view) in new[]
        {
            ("ArrowRight", AskYourDataChartKind.Line), ("ArrowDown", AskYourDataChartKind.Table),
            ("ArrowRight", AskYourDataChartKind.Bar), ("End", AskYourDataChartKind.Table),
            ("ArrowUp", AskYourDataChartKind.Line), ("Home", AskYourDataChartKind.Bar),
        })
        {
            host.KeyDown(null, key);
            Assert.Equal(view, card.DisplayedChart);
            var tab = Assert.Single(tabs, tab => tab.IsTabStop);
            Assert.Same(tabs[(int)view], tab);
            Assert.Equal("true", tab.GetAttribute("aria-pressed"));
            Assert.True(tab.IsFocused);
        }
        Assert.Equal(1, card.BuildCount);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void Analytics_CompactTableAndSqlCanScrollAllTheWayToTheRight()
    {
        using var pair = MountCard(width: 336, height: 1160, setup: SetupWeeklyQuestion);
        var (host, card) = pair;
        for (int i = 0; i < 230; i++) host.AdvanceClock(16);
        host.Click(host.FindBySlot("arc-ask-your-data-table-compact")!);
        host.Click(host.FindBySlot("arc-ask-your-data-sql-toggle")!);
        for (int i = 0; i < 40; i++) host.AdvanceClock(16);
        var numbers = host.FindBySlot("arc-ask-your-data-sql-numbers")!;
        var gutter = numbers.GetBoundingClientRect();
        Assert.InRange(gutter.Width, 24, 40);
        Assert.Equal(260, gutter.Height);
        Assert.Equal(gutter.Right, host.FindBySlot("arc-ask-your-data-sql-viewport")!.GetBoundingClientRect().Left);
        foreach (var part in new[] { "table", "sql" })
        {
            var clip = host.FindBySlot("arc-ask-your-data-" + part + "-viewport")!;
            var content = host.FindBySlot("arc-ask-your-data-" + part + "-view")!;
            var start = content.GetBoundingClientRect();
            Assert.True(start.Width > clip.GetBoundingClientRect().Width);
            for (int i = 0; i < 20; i++) host.KeyDown(clip, "ArrowRight");
            for (int i = 0; i < 30; i++) host.AdvanceClock(16);
            var end = content.GetBoundingClientRect();
            Assert.True(clip.IsFocused, part);
            Assert.True(end.Left < start.Left);
            Assert.Equal(clip.ScrollController.MaxOffset.X, clip.ScrollController.OffsetX);
            Assert.Equal(gutter, numbers.GetBoundingClientRect());
            Assert.True(end.Right <= clip.GetBoundingClientRect().Right + 1);
        }
        Assert.True(card.IsSqlOpen);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void Analytics_Uses_The_Same_Series_For_The_Chart_Table_And_Weekly_Totals()
    {
        using var pair = MountCard(width: 631, setup: c =>
        {
            c.Simulation = AskYourDataSimulation.CreateWeeklySignups();
            c.AutoRun = true;
        });
        var (host, card) = pair;
        Assert.False(card.IsSqlOpen);
        for (int i = 0; i < 240; i++) host.AdvanceClock(16);
        Assert.Equal(AskYourDataStage.Done, card.Stage);
        var result = Assert.IsType<AskYourDataResult>(card.Result);
        Assert.Equal(12, result.Categories.Count);
        Assert.Equal(48L, result.RowCount);
        Assert.Equal(1284L, card.RowsScanned);
        Assert.Equal(85d, AskYourDataFormat.TotalAt(result, 4));
        double[] counts = [701, 378, 165, 40];
        Assert.Equal(4, result.Series.Count);
        for (int i = 0; i < counts.Length; i++)
            Assert.Equal(counts[i], AskYourDataFormat.LegendNumber(result, result.Series[i]));
        Assert.False(card.HasActiveTimer);
        host.Click(host.FindBySlot("arc-ask-your-data-line")!);
        Assert.Equal(AskYourDataChartKind.Line, card.DisplayedChart);
        host.Click(host.FindBySlot("arc-ask-your-data-table")!);
        Assert.Equal(AskYourDataChartKind.Table, card.DisplayedChart);
        host.Click(host.FindBySlot("arc-ask-your-data-sql-toggle")!);
        Assert.True(card.IsSqlOpen);
        card.Ask("Monthly expansion MRR by region");
        for (int i = 0; i < 230; i++) host.AdvanceClock(16);
        Assert.True(card.IsSqlOpen);
        Assert.Equal(18402L, card.RowsScanned);
        Assert.Equal(475d, AskYourDataFormat.TotalAt(card.Result!, 8));
        Assert.Equal(AskYourDataChartKind.Line, card.DisplayedChart);
        Assert.Equal(1, card.BuildCount);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void Analytics_UnknownQuery_Offers_Three_Suggestions_And_Stopped_Run_Can_Restart()
    {
        using var pair = MountCard(width: 392, setup: c =>
        {
            c.Simulation = AskYourDataSimulation.CreateWeeklySignups();
            c.Question = "What is the weather?";
            c.AutoRun = true;
        });
        var (host, card) = pair;
        for (int i = 0; i < 60; i++) host.AdvanceClock(16);
        Assert.Equal(AskYourDataStage.Error, card.Stage);
        Assert.Contains("No matching data", card.Announcement);
        var suggestions = host.FindAllBySlot("arc-ask-your-data-suggestion");
        Assert.Equal(3, suggestions.Count);
        host.Click(suggestions[2]);
        Assert.Equal(AskYourDataStage.Writing, card.Stage);
        Assert.Equal("Monthly churn rate by plan since May", card.EffectiveQuestion);
        card.Stop();
        Assert.Equal(AskYourDataStage.Stopped, card.Stage);
        for (int i = 0; i < 22; i++) host.AdvanceClock(16);
        host.Click(host.FindBySlot("arc-ask-your-data-retry")!);
        Assert.Equal(AskYourDataStage.Writing, card.Stage);
        for (int i = 0; i < 250; i++) host.AdvanceClock(16);
        Assert.Equal("Monthly churn rate by plan", card.Result?.Title);
        Assert.False(card.Result!.Stacked);
        Assert.Equal(3912L, card.RowsScanned);
        Assert.False(card.HasActiveTimer);
        Assert.Equal(1, card.BuildCount);
    }

    [Fact]
    public void Simulation_Lifecycle_Runs_Writing_Running_Done_With_Zero_Dom_Rebuilds_And_Zero_Idle_Timers()
    {
        AskYourDataResult? readyResult = null;
        var stages = new List<AskYourDataStage>();

        using var pair = MountCard(
            level: ArcMotionLevel.Full,
            setup: c =>
            {
                c.Simulation = AskYourDataSimulation.CreateDefault();
                c.AutoRun = true;
                c.OnStageChanged = s => stages.Add(s);
                c.OnResultReady = r => readyResult = r;
            });

        var (host, card) = pair;
        int initialBuilds = card.BuildCount;
        Assert.Equal(AskYourDataStage.Writing, card.Stage);
        Assert.True(card.IsSqlOpen);
        Assert.True(card.HasActiveTimer);

        // Step 180+ frames (~2.88s) covering Think (420ms) -> SQL reveal -> Running (10x110ms) -> Chart rise -> Insight reveal
        for (int f = 0; f < 190; f++)
        {
            host.AdvanceClock(16);
            if (f % 15 == 0)
            {
                using var _ = host.RenderBitmap(Color.White);
            }
        }

        // Verify stages progressed cleanly
        Assert.Contains(AskYourDataStage.Writing, stages);
        Assert.Contains(AskYourDataStage.Running, stages);
        Assert.Contains(AskYourDataStage.Done, stages);
        Assert.Equal(AskYourDataStage.Done, card.Stage);
        Assert.NotNull(readyResult);
        Assert.False(card.IsSqlOpen); // Auto-folded when Running started
        Assert.Equal(card.Sql.Length, card.SqlRevealedLength);
        Assert.Equal(readyResult!.Insight.Length, card.InsightRevealedLength);
        Assert.Equal(1.0, card.ChartBuildProgress, 3);

        // Extreme performance: strictly 0 per-frame DOM rebuilds across 190 frames!
        Assert.Equal(initialBuilds, card.BuildCount);

        // Zero idle timers once settled!
        Assert.False(card.HasActiveTimer);
        Assert.False(card.IsAnimating);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void Stop_Mid_Run_Cancels_And_Freezes_To_Stopped_State()
    {
        using var pair = MountCard(setup: c =>
        {
            c.Simulation = AskYourDataSimulation.CreateDefault();
            c.AutoRun = true;
        });

        var (host, card) = pair;
        Assert.Equal(AskYourDataStage.Writing, card.Stage);
        host.AdvanceClock(460); // Mid SQL reveal
        card.Stop();

        Assert.Equal(AskYourDataStage.Stopped, card.Stage);
        Assert.Contains("Stopped", card.Announcement, StringComparison.OrdinalIgnoreCase);

        // Settle any label swap fade
        host.AdvanceClock(300);
        Assert.False(card.HasActiveTimer);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void Unmatched_Simulation_Question_Enters_Empty_State_With_Fallback_Sql()
    {
        using var pair = MountCard(setup: c =>
        {
            c.Simulation = AskYourDataSimulation.CreateDefault();
            c.AutoRun = false;
        });

        var (host, card) = pair;
        Assert.Equal(AskYourDataStage.Idle, card.Stage);

        card.Ask("Show quantum flux telemetry");
        for (int f = 0; f < 160; f++) host.AdvanceClock(16);

        Assert.Equal(AskYourDataStage.Empty, card.Stage);
        Assert.Contains("telemetry", card.Sql, StringComparison.OrdinalIgnoreCase);
        Assert.False(card.HasActiveTimer);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public async Task Custom_Async_Delegates_Handle_Sql_Error_And_Query_Error()
    {
        AskYourDataErrorStage? failedStage = null;
        string? failedMsg = null;

        using var pair = MountCard(setup: c =>
        {
            c.GenerateSql = _ => Task.FromResult("SELECT 1;");
            c.RunQuery = _ => Task.FromException<AskYourDataResult>(new InvalidOperationException("permission denied for relation secrets"));
            c.OnFailed = (ex, _, stage) =>
            {
                failedMsg = ex.Message;
                failedStage = stage;
            };
        });

        var (host, card) = pair;
        card.Ask("Show secrets");
        await Task.Delay(30);
        host.AdvanceClock(32);

        Assert.Equal(AskYourDataStage.Error, card.Stage);
        Assert.Equal(AskYourDataErrorStage.Query, failedStage);
        Assert.Equal("permission denied for relation secrets", failedMsg);
        Assert.Empty(host.Diagnostics);
    }

    // ---- 3. Interactive Chart Switching, Hover Spotlight, Tooltip Flip & Copy Morph ----

    [Fact]
    public void Interactive_Chart_Switch_Hover_Scrub_And_Copy_Morph_Have_Zero_Dom_Rebuilds()
    {
        AskYourDataChartKind? lastChart = null;
        string? copiedSql = null;

        using var pair = MountCard(setup: c =>
        {
            c.OnChartChanged = k => lastChart = k;
            c.OnCopySql = s => copiedSql = s;
        });

        var (host, card) = pair;
        int buildsBefore = card.BuildCount;

        // Initial render to establish chart layout
        using (var _ = host.RenderBitmap(Color.White)) { }

        // Scrub across every category on Bar chart -> 0 DOM rebuilds
        for (int i = 0; i < 6; i++)
        {
            card.SetActiveCategory(i);
            using var _ = host.RenderBitmap(Color.White);
            Assert.Equal(i, card.ChartActiveIndex);
        }
        // Last category flips tooltip to the left side
        Assert.False(card.ChartTooltipOnRight);

        // First category keeps tooltip on the right side
        card.SetActiveCategory(0);
        using (var _ = host.RenderBitmap(Color.White)) { }
        Assert.True(card.ChartTooltipOnRight);

        // Switch to Line -> animate draw -> hover
        host.Click(host.FindBySlot("arc-ask-your-data-line")!);
        Assert.Equal(AskYourDataChartKind.Line, lastChart);
        for (int f = 0; f < 35; f++) host.AdvanceClock(16);
        Assert.Equal(1.0, card.ChartBuildProgress, 3);
        card.SetActiveCategory(3);
        using (var _ = host.RenderBitmap(Color.White)) { }

        // Switch to Table
        host.Click(host.FindBySlot("arc-ask-your-data-table")!);
        Assert.Equal(AskYourDataChartKind.Table, lastChart);
        using (var _ = host.RenderBitmap(Color.White)) { }

        // Toggle SQL open & Copy SQL -> Check morph (1.9s hold)
        host.Click(host.FindBySlot("arc-ask-your-data-sql-toggle")!);
        Assert.True(card.IsSqlOpen);
        var clipboard = new AiTestClipboard();
        host.Root.Input.Clipboard = clipboard;
        host.Click(host.FindBySlot("arc-ask-your-data-sql-copy")!);
        Assert.Equal(copiedSql, clipboard.Text);
        Assert.NotNull(copiedSql);
        Assert.True(card.IsCopyConfirmed);

        // Advance past 1.9s hold + morph -> settles back with 0 idle timers
        for (int f = 0; f < 150; f++) host.AdvanceClock(16);
        Assert.False(card.IsCopyConfirmed);
        Assert.False(card.HasActiveTimer);

        // Zero DOM rebuilds across all switches, hovers, SQL fold, and copy morph!
        Assert.Equal(buildsBefore, card.BuildCount);
        Assert.Empty(host.Diagnostics);
    }

    // ---- 4. Motion Compliance (Reduced & Off) & Light/Dark OKLCH Rendering ----

    [Theory]
    [InlineData(ArcMotionLevel.Reduced)]
    [InlineData(ArcMotionLevel.Off)]
    public void Reduced_And_Off_Motion_Snap_Immediately_With_Zero_Fades(ArcMotionLevel level)
    {
        using var pair = MountCard(
            level: level,
            setup: c =>
            {
                c.Simulation = AskYourDataSimulation.CreateDefault();
                c.AutoRun = true;
            });

        var (host, card) = pair;
        for (int f = 0; f < 90; f++) host.AdvanceClock(16);

        Assert.Equal(AskYourDataStage.Done, card.Stage);
        Assert.Equal(1.0, card.ChartBuildProgress, 3);
        Assert.Equal(0, card.SqlFadingCount);
        Assert.Equal(0, card.InsightFadingCount);
        Assert.False(card.HasActiveTimer);
        Assert.Empty(host.Diagnostics);
    }

    [Theory]
    [InlineData(ArcAppearance.Light)]
    [InlineData(ArcAppearance.Dark)]
    public void Light_And_Dark_Themes_Render_Visible_Chart_And_Sql_Cleanly(ArcAppearance appearance)
    {
        using var pair = MountCard(
            level: ArcMotionLevel.Off,
            appearance: appearance,
            setup: c =>
            {
                c.KeepSqlOpen = true;
            });

        var (host, card) = pair;
        card.SetActiveCategory(2);

        var clear = appearance == ArcAppearance.Dark ? Color.FromRgb(10, 10, 12) : Color.White;
        using var bmp = host.RenderBitmap(clear);
        int painted = SpecialTestHost.CountNonColorPixels(bmp, clear);
        Assert.True(painted > 1500, $"Expected rich rendered pixels in {appearance}, got {painted}.");
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void Unmount_Disposes_Active_Clock_Timer_Cleanly()
    {
        using var pair = MountCard(setup: c =>
        {
            c.Simulation = AskYourDataSimulation.CreateDefault();
            c.AutoRun = true;
        });

        var (host, card) = pair;
        Assert.True(card.HasActiveTimer);

        // Replace root to trigger OnUnmount
        host.Mount(new Div());
        Assert.False(card.HasActiveTimer);
        Assert.Empty(host.Diagnostics);
    }
}
