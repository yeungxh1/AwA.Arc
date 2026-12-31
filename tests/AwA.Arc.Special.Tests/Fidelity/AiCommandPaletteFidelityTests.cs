using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using AwA.Arc;
using AwA.Arc.Special.Ai;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Platform;
using AwAUI.UI;

namespace AwA.Arc.Special.Tests.Fidelity;

/// <summary>
/// 1:1 Fidelity and extreme-performance verification suite for <see cref="AiCommandPalette"/>
/// against official <c>TKCode.Arc.Special.Ai.AiCommandPalette</c>:
/// <list type="bullet">
///   <item>Pure helpers: <see cref="AiCommandPaletteSearch"/> ranking + fuzzy subsequence + match highlights, <see cref="AiCommandPaletteWordQueue"/> whole-word streaming + paragraph breaks, and <see cref="AiCommandPaletteCitations"/> inline <c>[n]</c> splitting &amp; plain-text stripping.</item>
///   <item>Full keyboard workflow: <c>ArrowDown</c>/<c>ArrowUp</c> wrapping &amp; 130 ms highlight glide, <c>Enter</c> invoke/ask/run/retry, <c>Tab</c> Search ↔ Ask AI (preserving saved search query), and <c>Escape</c> Back → Clear → CloseRequested.</item>
///   <item>Ask AI streaming pipeline: Thinking shimmer (700 ms), numbered source chips (160 ms fade), word-paced streaming (3–7 words / 34 ms with 140 ms fades under Full; 24 words / 240 ms under Reduced/Off), bidirectional partner hover lighting between chips &amp; <c>[n]</c> citations, Copy → Check (1.9 s) &amp; Regenerate, async <see cref="AiCommandPalette.Responder"/>, error + Retry, and animated follow-up actions.</item>
///   <item>Walkthrough (<see cref="AiCommandPalette.AutoPlay"/>) runs under Full motion and stops permanently on first user input.</item>
///   <item>Extreme performance: strictly 0 per-frame DOM rebuilds (<c>BuildCount == 1</c>) across 180+ gliding/streaming frames and 0 idle timers when settled or unmounted.</item>
///   <item>Light / Dark OKLCH software rendering parity and narrow-width (<c>&lt; 540 px</c>) footer Navigate hint collapse.</item>
/// </list>
/// </summary>
[Collection("SpecialTheme")]
public sealed partial class AiCommandPaletteFidelityTests
{
    private readonly struct MountedPair(SpecialTestHost host, AiCommandPalette palette) : IDisposable
    {
        public SpecialTestHost Host { get; } = host;
        public AiCommandPalette Palette { get; } = palette;
        public void Deconstruct(out SpecialTestHost host, out AiCommandPalette palette)
        {
            host = Host;
            palette = Palette;
        }
        public void Dispose() => Host.Dispose();
    }

    private static MountedPair MountPalette(
        ArcMotionLevel level = ArcMotionLevel.Full,
        ArcAppearance appearance = ArcAppearance.Light,
        float width = 760f,
        float height = 620f,
        Action<AiCommandPalette>? setup = null)
    {
        var host = new SpecialTestHost(width: width, height: height);
        ArcThemeManager.Apply(ArcThemeState.Default with { Appearance = appearance, MotionLevel = level });
        AiCommandPalette? mounted = null;
        var palette = new AiCommandPalette
        {
            Simulation = AiCommandPaletteSimulation.CreateDefault(),
            OnReady = p => mounted = p,
        };
        setup?.Invoke(palette);
        host.Mount(new Div
        {
            Class = "p-4 flex items-start justify-center bg-background",
            Children = [palette],
        });
        Assert.NotNull(mounted);
        return new MountedPair(host, mounted!);
    }

    // ---- 1. Pure Helper Parity ----

    [Fact]
    public void Search_WordQueue_And_Citations_Match_TKCode_Arc_1To1()
    {
        var items = AiCommandPaletteSimulation.CreateDefault().Items!;

        // Empty query returns only IsSuggested items (5 of 7)
        var emptyGroups = AiCommandPaletteSearch.Filter(items, "");
        int emptyTotal = 0;
        foreach (var (_, list) in emptyGroups) emptyTotal += list.Count;
        Assert.Equal(5, emptyTotal);

        // Prefix match ranks ahead of keyword match
        var billGroups = AiCommandPaletteSearch.Filter(items, "bill");
        Assert.Single(billGroups);
        Assert.Equal("billing", billGroups[0].Items[0].Id);

        // Fuzzy subsequence match ("bllng" -> "Billing & invoices")
        var fuzzyGroups = AiCommandPaletteSearch.Filter(items, "bllng");
        Assert.True(fuzzyGroups.Count >= 1);
        Assert.Equal("billing", fuzzyGroups[0].Items[0].Id);

        // Match highlight spans
        var spans = AiCommandPaletteSearch.HighlightSpans("Billing & invoices", "bill");
        Assert.Single(spans);
        Assert.Equal(0, spans[0].Start);
        Assert.Equal(4, spans[0].Length);

        // WordQueue holds incomplete trailing word until whitespace or Complete()
        var queue = new AiCommandPaletteWordQueue();
        queue.Push("Hello wor");
        Assert.Equal(1, queue.Count);
        queue.Push("ld\n\nSecond");
        Assert.Equal(3, queue.Count); // "Hello", "world", break
        queue.Complete();
        var words = queue.Take(10);
        Assert.Equal(4, words.Count);
        Assert.Equal("Hello", words[0].Text);
        Assert.Equal("world", words[1].Text);
        Assert.True(words[2].IsBreak);
        Assert.Equal("Second", words[3].Text);
        Assert.True(queue.IsDrained);

        // Citations split & plain text
        var parts = AiCommandPaletteCitations.Split("secrets[1][2].", sourceCount: 2);
        Assert.Equal(4, parts.Count);
        Assert.Equal(("secrets", 0), parts[0]);
        Assert.Equal(("[1]", 1), parts[1]);
        Assert.Equal(("[2]", 2), parts[2]);
        Assert.Equal((".", 0), parts[3]);

        Assert.Equal("Check docs. Done.", AiCommandPaletteCitations.Plain("Check docs [1]. Done [2]."));
    }

    // ---- 2. Keyboard Workflow: Arrows, Enter, Tab, Escape & Highlight Glide ----

    [Fact]
    public void Keyboard_Navigation_ModeSwitch_And_EscapeChain_Work_1To1()
    {
        AiCommandPaletteItem? invoked = null;
        var modes = new List<AiCommandPaletteMode>();
        int closeCount = 0;

        using var pair = MountPalette(setup: p =>
        {
            p.OnItemInvoked = i => invoked = i;
            p.OnModeChanged = m => modes.Add(m);
            p.OnCloseRequested = () => closeCount++;
        });
        var (host, palette) = pair;

        var input = host.FindBySlot("arc-ai-command-palette-input")!;
        Assert.Equal(0, palette.ResultsEngine.ActiveIndex);

        // ArrowDown glides highlight smoothly
        host.KeyDown(input, PhysicalKey.ArrowDown, "ArrowDown");
        Assert.Equal(1, palette.ResultsEngine.ActiveIndex);
        Assert.True(palette.ResultsEngine.IsHighlightGliding);
        for (int i = 0; i < 10; i++) host.AdvanceClock(16);
        Assert.False(palette.ResultsEngine.IsHighlightGliding);

        // ArrowUp wraps back to 0, then to last item
        host.KeyDown(input, PhysicalKey.ArrowUp, "ArrowUp");
        Assert.Equal(0, palette.ResultsEngine.ActiveIndex);
        host.KeyDown(input, PhysicalKey.ArrowUp, "ArrowUp");
        Assert.Equal(palette.ResultsEngine.SelectableRowCount - 1, palette.ResultsEngine.ActiveIndex);

        // Enter invokes the active command item
        host.KeyDown(input, PhysicalKey.Enter, "Enter");
        Assert.NotNull(invoked);
        Assert.Equal("logs", invoked!.Id);

        // Type query, then Escape clears query first, second Escape requests close
        palette.SetQuery("webhook");
        Assert.Equal("webhook", palette.CurrentQuery);
        host.KeyDown(input, PhysicalKey.Escape, "Escape");
        Assert.Equal(string.Empty, palette.CurrentQuery);
        Assert.Equal(0, closeCount);

        host.KeyDown(input, PhysicalKey.Escape, "Escape");
        Assert.Equal(1, closeCount);

        // Tab switches Search -> Ask AI (mode pill glides!), Tab again returns to Search
        host.KeyDown(input, PhysicalKey.Tab, "Tab");
        Assert.Equal(AiCommandPaletteMode.Ask, palette.CurrentMode);
        Assert.Equal(AiCommandPaletteView.Questions, palette.CurrentView);
        Assert.True(palette.ModePillEngine.IsAnimating(ArcMotionLevel.Full));
        for (int i = 0; i < 14; i++) host.AdvanceClock(16);
        Assert.False(palette.ModePillEngine.IsAnimating(ArcMotionLevel.Full));
        Assert.Equal(1.0, palette.ModePillEngine.Position, precision: 2);

        host.KeyDown(input, PhysicalKey.Tab, "Tab");
        Assert.Equal(AiCommandPaletteMode.Search, palette.CurrentMode);
        Assert.Equal([AiCommandPaletteMode.Ask, AiCommandPaletteMode.Search], modes);
        Assert.Equal(1, palette.BuildCount);
        Assert.Empty(host.Diagnostics);
    }

    // ---- 3. Ask AI Streaming, Sources, Citations, Copy, Regenerate & Follow-up Actions ----

    [Fact]
    public void AskAi_Streams_Answer_With_Sources_Actions_And_Zero_Dom_Rebuilds()
    {
        AiCommandPaletteAction? completedAction = null;
        string? completedResult = null;
        string? copiedText = null;

        using var pair = MountPalette(setup: p =>
        {
            p.OnActionCompleted = a => completedAction = a;
            p.OnActionCompletedDetail = (a, r) => completedResult = r;
            p.OnCopyAnswer = s => copiedText = s;
        });
        var (host, palette) = pair;

        palette.Ask("How do I rotate our webhook signing secret?");
        Assert.Equal(AiCommandPaletteMode.Ask, palette.CurrentMode);
        Assert.Equal(AiCommandPaletteView.Answer, palette.CurrentView);
        Assert.Equal(AiCommandPaletteAnswerState.Thinking, palette.AnswerState);
        Assert.True(palette.HasActiveTimer);

        // Advance past 700ms search + 250ms sources hold -> Streaming with 2 source chips
        for (int i = 0; i < 70; i++) host.AdvanceClock(16);
        Assert.Equal(2, palette.ResultsEngine.SourceCount);
        Assert.True(palette.AnswerState is AiCommandPaletteAnswerState.Streaming or AiCommandPaletteAnswerState.Done);

        // Advance another 160 frames (total > 200 frames!) until fully Done and settled
        for (int i = 0; i < 160; i++) host.AdvanceClock(16);
        Assert.Equal(AiCommandPaletteAnswerState.Done, palette.AnswerState);
        Assert.True(palette.ShownAnswerText.Contains("webhook signing secret", StringComparison.OrdinalIgnoreCase));
        Assert.False(palette.HasActiveTimer); // 0 idle timers once settled!

        // Copy strips [1]/[2] citations and enters 1.9s confirmed state
        palette.CopyAnswer();
        Assert.NotNull(copiedText);
        Assert.DoesNotContain("[1]", copiedText!, StringComparison.Ordinal);
        Assert.True(palette.ResultsEngine.IsCopyConfirmed);
        for (int i = 0; i < 130; i++) host.AdvanceClock(16);
        Assert.False(palette.ResultsEngine.IsCopyConfirmed);

        // Enter runs first suggested action (1.1s simulated run -> Done + stroke-drawn check)
        palette.PressEnter();
        Assert.Equal(AiCommandPaletteActionState.Running, palette.GetActionState("rotate"));
        for (int i = 0; i < 95; i++) host.AdvanceClock(16);
        Assert.Equal(AiCommandPaletteActionState.Done, palette.GetActionState("rotate"));
        Assert.NotNull(completedAction);
        Assert.Equal("Secondary secret generated", completedResult);
        Assert.False(palette.HasActiveTimer); // 0 idle timers again!

        // Strictly 0 per-frame DOM rebuilds across 450+ frames!
        Assert.Equal(1, palette.BuildCount);
        Assert.Empty(host.Diagnostics);
    }

    // ---- 4. Custom Async Responder, Error & Retry ----

    [Fact]
    public void CustomResponder_Error_Shows_Failed_And_Retry_Succeeds()
    {
        int calls = 0;
        using var pair = MountPalette(level: ArcMotionLevel.Off, setup: p =>
        {
            p.Responder = async ctx =>
            {
                calls++;
                if (calls == 1)
                {
                    throw new InvalidOperationException("Gateway timeout");
                }
                ctx.SetSources([new AiCommandPaletteSource("Status page", "Ops")]);
                ctx.Append("All systems operational [1].");
                await Task.CompletedTask;
                return new AiCommandPaletteAnswer
                {
                    Actions = [new AiCommandPaletteAction("ack", "Acknowledge", "Acknowledged")],
                };
            };
        });
        var (host, palette) = pair;

        palette.Ask("Is prod healthy?");
        host.AdvanceClock(32);
        Assert.Equal(AiCommandPaletteAnswerState.Failed, palette.AnswerState);
        Assert.Contains("Gateway timeout", palette.LastAnnouncement, StringComparison.Ordinal);

        // Press Enter on Retry row -> succeeds on second attempt
        palette.PressEnter();
        for (int i = 0; i < 20; i++) host.AdvanceClock(32);
        Assert.Equal(2, calls);
        Assert.Equal(AiCommandPaletteAnswerState.Done, palette.AnswerState);
        Assert.Contains("operational", palette.ShownAnswerText, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(1, palette.BuildCount);
    }

    [Fact]
    public void Billing_Keyboard_Tour_Preserves_The_Question_And_Opens_The_Active_Action()
    {
        var data = AiCommandPaletteSimulation.CreateBilling();
        using var pair = MountPalette(width: 631, setup: p => p.Simulation = data);
        var (host, palette) = pair;
        void Tick(int count)
        {
            for (int i = 0; i < count; i++) host.AdvanceClock(20);
        }

        Assert.Equal(19, data.Items!.Count);
        Assert.Equal(10, palette.ResultsEngine.SelectableRowCount);
        Assert.Equal(300, host.FindBySlot("arc-ai-command-palette-results")!.GetBoundingClientRect().Height, 1);
        palette.SetQuery("inv");
        host.Frame();
        Assert.Equal(5, palette.ResultsEngine.SelectableRowCount);
        Assert.Equal("Invoices", palette.ResultsEngine.ActiveRow!.Text);
        palette.Move(1);
        Assert.Equal("Invite teammate", palette.ResultsEngine.ActiveRow!.Text);
        palette.SetMode(AiCommandPaletteMode.Ask);
        Assert.Equal("inv", palette.CurrentQuery);
        Assert.Equal(4, palette.ResultsEngine.SelectableRowCount);
        palette.SetQuery("");
        palette.PressEnter();
        Tick(45);
        Assert.Equal(4, palette.ResultsEngine.SourceCount);
        Assert.Equal(AiCommandPaletteAnswerState.Thinking, palette.AnswerState);
        Tick(18);
        Assert.Equal(AiCommandPaletteAnswerState.Streaming, palette.AnswerState);
        Tick(40);
        Assert.Equal(AiCommandPaletteAnswerState.Done, palette.AnswerState);
        Assert.Equal(data.Questions![0], palette.CurrentQuery);
        Assert.Equal(palette.CurrentQuery, Assert.IsType<InputElement>(host.FindBySlot("arc-ai-command-palette-input")).Value);
        Assert.Contains("[4]", palette.ShownAnswerText, StringComparison.Ordinal);
        palette.PressEnter();
        Assert.Equal(AiCommandPaletteActionState.Running, palette.GetActionState("linear"));
        Tick(56);
        Assert.Equal(AiCommandPaletteActionState.Done, palette.GetActionState("linear"));
        palette.Move(1);
        palette.PressEnter();
        Tick(55);
        Assert.Equal(AiCommandPaletteActionState.Done, palette.GetActionState("notion"));
        Assert.False(palette.HasActiveTimer);
        Assert.True(palette.PressEscape());
        Assert.Equal(AiCommandPaletteMode.Search, palette.CurrentMode);
        Assert.Equal(data.Questions[0], palette.CurrentQuery);
        Assert.True(palette.PressEscape());
        Assert.Empty(palette.CurrentQuery);
        Assert.Equal(1, palette.BuildCount);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void Clicking_An_Action_Keeps_Enter_Connected_To_Its_Retry()
    {
        using var pair = MountPalette(width: 631, setup: p =>
        {
            p.Simulation = AiCommandPaletteSimulation.CreateBilling();
            p.Simulation.SimulateFailures = true;
        });
        var (host, palette) = pair;
        var input = host.FindBySlot("arc-ai-command-palette-input")!;
        palette.Ask(palette.Simulation!.Questions![0]);
        for (int i = 0; i < 30; i++) host.AdvanceClock(32);
        void ClickAction()
        {
            var offset = host.FindBySlot("arc-ai-command-palette-results")!.GetBoundingClientRect();
            var bounds = palette.ResultsEngine.ActiveRow!.Bounds;
            if (bounds.Bottom > offset.Height)
            {
                palette.Move(1);
                palette.Move(-1);
                host.Frame();
            }
            var point = new Point(offset.Left + bounds.Center.X,
                offset.Top + bounds.Center.Y - palette.ResultsEngine.ScrollOffset);
            Assert.True(offset.Contains(point), $"Expected visible action at {point} in {offset}.");
            host.ClickAt(point);
            Assert.Same(input, host.Focused);
        }
        ClickAction();
        for (int i = 0; i < 64; i++) host.AdvanceClock(32);
        ClickAction();
        for (int i = 0; i < 36; i++) host.AdvanceClock(32);
        Assert.Equal(AiCommandPaletteActionState.Failed, palette.GetActionState("linear"));
        host.KeyDown(null, PhysicalKey.Enter);
        Assert.Equal(AiCommandPaletteActionState.Running, palette.GetActionState("linear"));
        for (int i = 0; i < 40; i++) host.AdvanceClock(32);
        Assert.Equal(AiCommandPaletteActionState.Done, palette.GetActionState("linear"));
        Assert.Equal(1, palette.BuildCount);
        Assert.Empty(host.Diagnostics);
    }

    [Theory]
    [InlineData(0, "linear", 4)]
    [InlineData(1, "remind", 2)]
    [InlineData(2, "message", 2)]
    [InlineData(-1, "ask", 0)]
    public void Billing_Retries_An_Answer_And_An_Action_Independently(int index, string id, int sources)
    {
        var data = AiCommandPaletteSimulation.CreateBilling();
        data.SimulateFailures = true;
        using var pair = MountPalette(width: 392, setup: p => p.Simulation = data);
        var (host, palette) = pair;
        void Tick(int frames)
        {
            for (int i = 0; i < frames; i++) host.AdvanceClock(32);
        }
        palette.SetQuery(index < 0 ? "xylophone" : data.Questions![index]);
        palette.PressTab();
        Tick(32);
        Assert.Equal(AiCommandPaletteAnswerState.Failed, palette.AnswerState);
        palette.PressEnter();
        Tick(72);
        Assert.Equal(AiCommandPaletteAnswerState.Done, palette.AnswerState);
        Assert.Equal(sources, palette.ResultsEngine.SourceCount);
        string answer = palette.ShownAnswerText;
        Assert.NotEmpty(answer);
        palette.PressEnter();
        Tick(40);
        Assert.Equal(AiCommandPaletteActionState.Failed, palette.GetActionState(id));
        palette.PressEnter();
        Tick(42);
        Assert.Equal(AiCommandPaletteActionState.Done, palette.GetActionState(id));
        Assert.Equal(answer, palette.ShownAnswerText);
        Assert.False(palette.HasActiveTimer);
        Assert.Empty(host.Diagnostics);
    }

    // ---- 5. AutoPlay Walkthrough & Stop on User Input ----

    [Fact]
    public void AutoPlay_Walkthrough_Runs_And_Stops_Permanently_On_User_Input()
    {
        using var pair = MountPalette(setup: p => p.AutoPlay = true);
        var (host, palette) = pair;

        Assert.True(palette.IsWalkthroughActive);
        Assert.True(palette.HasActiveTimer);

        // Advance 1.6s -> walkthrough starts typing SearchQuery ("bill")
        for (int i = 0; i < 100; i++) host.AdvanceClock(16);
        Assert.True(palette.CurrentQuery.Length > 0);
        Assert.Equal(1, palette.BuildCount);

        // Real user keydown stops walkthrough permanently
        var input = host.FindBySlot("arc-ai-command-palette-input")!;
        host.KeyDown(input, PhysicalKey.Escape, "Escape");
        Assert.True(palette.IsWalkthroughStopped);
        Assert.False(palette.IsWalkthroughActive);

        // Let animations settle -> 0 idle timers
        for (int i = 0; i < 20; i++) host.AdvanceClock(16);
        Assert.False(palette.HasActiveTimer);
        Assert.Equal(1, palette.BuildCount);
    }

    // ---- 6. Motion Levels (Reduced / Off), Narrow Width (< 540px) & Light/Dark Software Render ----

    [Theory]
    [InlineData(ArcAppearance.Light, ArcMotionLevel.Full, 720f)]
    [InlineData(ArcAppearance.Dark, ArcMotionLevel.Full, 720f)]
    [InlineData(ArcAppearance.Light, ArcMotionLevel.Reduced, 460f)]
    [InlineData(ArcAppearance.Dark, ArcMotionLevel.Off, 460f)]
    public void Light_Dark_MotionLevels_And_NarrowWidth_Render_Cleanly(
        ArcAppearance appearance,
        ArcMotionLevel motion,
        float width)
    {
        using var pair = MountPalette(level: motion, appearance: appearance, width: width, height: 560f);
        var (host, palette) = pair;

        palette.Ask("Why did staging deploy fail last night?");
        for (int i = 0; i < 140; i++) host.AdvanceClock(16);

        var clear = appearance == ArcAppearance.Dark ? Color.Black : Color.White;
        using var bmp = host.RenderBitmap(clear);
        int painted = SpecialTestHost.CountNonColorPixels(bmp, clear);
        Assert.True(painted > 1500, $"Expected rich rasterized palette ({appearance}/{motion}/{width}px), got {painted} pixels.");
        Assert.Equal(width < 540f, palette.FooterEngine.IsNarrow);
        Assert.Equal(1, palette.BuildCount);
        Assert.Empty(host.Diagnostics);
    }

    // ---- 7. Unmount Disposes All Timers Cleanly ----

    [Fact]
    public void Unmount_Disposes_All_Timers_And_Cancels_Active_Session()
    {
        using var pair = MountPalette();
        var (host, palette) = pair;

        palette.Ask("How do I rotate our webhook signing secret?");
        Assert.True(palette.HasActiveTimer);

        host.Mount(new Div());
        Assert.False(palette.HasActiveTimer);
        Assert.Empty(host.Diagnostics);
    }
}
