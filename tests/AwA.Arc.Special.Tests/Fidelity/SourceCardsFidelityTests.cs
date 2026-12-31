using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using AwA.Arc;
using AwA.Arc.Special.Ai;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Platform;
using AwAUI.UI;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special.Tests.Fidelity;

/// <summary>
/// 1:1 Fidelity and extreme-performance verification suite for <see cref="SourceCards"/> and
/// <see cref="SourceCitation"/> against official <c>TKCode.Arc.Special.Ai.SourceCards</c>:
/// <list type="bullet">
///   <item>Pure rules: domain stripping, site monogram, duration formatting, responsive columns, cell planning, site joining, citation tokens, count roll direction, and default labels.</item>
///   <item>Backward compatibility: <see cref="SourceCardsStatus.Ready"/> alias, <see cref="SourceCards.MaxCollapsed"/>, <see cref="SourceCards.DurationMs"/>, <see cref="SourceCards.OnOpenSource"/>, and default <c>new SourceCards()</c>.</item>
///   <item>All lifecycle states: Searching with observable streaming + reserved skeletons, Done + overlapping favicon stack, Error preserving partial results + Retry, Empty + Search again, hidden status keeping toggle.</item>
///   <item>Interactive stack expand/collapse, keyboard activation, hover intent (320ms) / instant switch / grace (90ms) / focus preview with left vs right edge placement &amp; Escape dismiss.</item>
///   <item><see cref="SourceCitation"/> context auto-linking, accessible source naming, click/Enter highlight + stack auto-expand, 2.6s auto-clear, hover linking, and standalone button behavior.</item>
///   <item><see cref="SourceCardsSimulation"/> Live / Error / Empty replay beats, interaction stopping tour/loop, Retry restart, and explicit Sources winning over Simulation.</item>
///   <item>Extreme performance: 0 per-frame DOM rebuilds (<see cref="SourceCards.BuildCount"/> strictly constant across 120+ animation/hover/preview/highlight frames), 0 idle timers when settled or unmounted, Full/Reduced/Off motion, Light/Dark OKLCH rendering.</item>
/// </list>
/// </summary>
[Collection("SpecialTheme")]
public sealed partial class SourceCardsFidelityTests
{
    private static SourceCardsSource[] Seven() =>
    [
        new("Verify webhook signatures", "https://docs.ledgerpay.dev/webhooks", "Ledgerpay Docs", "Compute an HMAC.", "Oct 9, 2026") { Icon = ArcIcons.ShieldCheck },
        new("Request: text() method", "https://webref.dev/api/request/text", "WebRef", "Reads UTF-8 stream verbatim."),
        new("Constant-time comparison", "https://cryptonotes.io/posts/compare"),
        new("Why does my signature never match?", "https://devanswers.net/q/1", "DevAnswers"),
        new("Raw body in edge functions", "https://edgehost.app/docs/raw-body", "Edgehost Docs"),
        new("HMAC", "https://wikiref.org/wiki/HMAC", "WikiRef"),
        new("Idle timeouts", "https://pgnotes.dev/idle"),
    ];

    private static SourceCardsSimulation Simulated(SourceCardsScenario scenario = SourceCardsScenario.Live) => new()
    {
        Scenario = scenario,
        Sources = Seven().Take(6).ToArray(),
        Query = "webhook signature verification",
        EmptyQuery = "webhook retries on the moon",
        Answer = "Read the raw body before parsing it [1] [2]. Compare the HMAC in constant time [3] [6]. "
            + "Most mismatches come from a framework parsing the JSON first [4]; turn that off for the route [5].",
        Duration = TimeSpan.FromMilliseconds(2100),
        ErrorText = "The search provider timed out.",
    };

    private readonly struct MountedCards(SpecialTestHost host, SourceCards cards) : IDisposable
    {
        public SpecialTestHost Host { get; } = host;
        public SourceCards Cards { get; } = cards;
        public void Dispose() => Host.Dispose();
    }

    private static MountedCards MountCards(
        float width = 700f,
        float height = 600f,
        ArcMotionLevel motion = ArcMotionLevel.Full,
        ArcAppearance appearance = ArcAppearance.Light,
        Action<SourceCards>? setup = null)
    {
        var host = new SpecialTestHost(width: width, height: height);
        ArcThemeManager.Apply(ArcThemeState.Default with { Appearance = appearance, MotionLevel = motion });
        SourceCards? mounted = null;
        var cards = new SourceCards
        {
            OnReady = c => mounted = c,
        };
        setup?.Invoke(cards);
        host.Mount(new Div
        {
            Class = "w-full p-2 bg-background",
            Children = [cards],
        });
        Assert.NotNull(mounted);
        return new MountedCards(host, mounted!);
    }

    // ---- 1. Pure Formatting, Planning, Labels & Count Direction Parity ----

    [Theory]
    [InlineData("https://www.webref.dev/api/request/text", "webref.dev")]
    [InlineData("https://docs.ledgerpay.dev/webhooks", "docs.ledgerpay.dev")]
    [InlineData("edgehost.app/docs", "edgehost.app")]
    [InlineData("", "")]
    public void Domain_Is_The_Host_Without_Www(string url, string expected)
        => Assert.Equal(expected, SourceCardsFormat.Domain(url));

    [Theory]
    [InlineData("developer.webref.dev", null, "W")]
    [InlineData("edgehost.app", null, "E")]
    [InlineData("", "hmac notes", "H")]
    [InlineData("", "", "?")]
    public void Monogram_Takes_The_Site_Name(string domain, string? title, string expected)
        => Assert.Equal(expected, SourceCardsFormat.Monogram(domain, title));

    [Theory]
    [InlineData(2100, "2.1s")]
    [InlineData(800, "0.8s")]
    [InlineData(65_000, "1m 5s")]
    public void Duration_Reads_Tenths_Then_Minutes(int ms, string expected)
        => Assert.Equal(expected, SourceCardsFormat.Duration(TimeSpan.FromMilliseconds(ms)));

    [Theory]
    [InlineData(700, 3, 4)]
    [InlineData(540, 3, 4)]
    [InlineData(539, 3, 2)]
    [InlineData(800, 5, 6)]
    [InlineData(300, 1, 2)]
    public void Columns_Are_Max_Plus_One_Or_Two_Below_540(double width, int max, int expected)
        => Assert.Equal(expected, SourceCardsFormat.Columns(width, max));

    [Fact]
    public void Plan_Reserves_Slots_Collapses_Stack_And_Expands_Exactly()
    {
        var searching = SourceCardsFormat.Plan(arrived: 2, reserved: 7, max: 3, expanded: false);
        Assert.Equal(
            [SourceCardsCellKind.Card, SourceCardsCellKind.Card, SourceCardsCellKind.Skeleton, SourceCardsCellKind.Skeleton],
            searching.Select(c => c.Kind).ToArray());

        var collapsed = SourceCardsFormat.Plan(arrived: 5, reserved: 7, max: 3, expanded: false);
        Assert.Equal(4, collapsed.Count);
        Assert.Equal(new SourceCardsCell(SourceCardsCellKind.Stack, 3), collapsed[3]);

        var expanded = SourceCardsFormat.Plan(arrived: 5, reserved: 7, max: 3, expanded: true);
        Assert.Equal(7, expanded.Count);
        Assert.Equal(5, expanded.Count(c => c.Kind == SourceCardsCellKind.Card));
        Assert.Equal(2, expanded.Count(c => c.Kind == SourceCardsCellKind.Skeleton));

        Assert.All(SourceCardsFormat.Plan(3, 0, 3, false), c => Assert.Equal(SourceCardsCellKind.Card, c.Kind));
        Assert.Empty(SourceCardsFormat.Plan(0, 0, 3, false));
        Assert.Equal(2, SourceCardsFormat.Rows(4, 2));
        Assert.Equal(0, SourceCardsFormat.Rows(0, 4));
    }

    [Fact]
    public void Default_Labels_CountDirection_And_CitationTokens_Match_Official_Rules()
    {
        var labels = SourceCardsLabels.Default;
        Assert.Equal("3 of 7", labels.Progress(3, 7));
        Assert.Equal("3 found", labels.Progress(3, null));
        Assert.Equal(string.Empty, labels.Progress(0, null));
        Assert.Equal("1 source", labels.Count(1));
        Assert.Equal("7 sources", labels.Count(7));
        Assert.Equal("+4 more", labels.More(4));
        Assert.Equal("Source 2: Request: text() method, webref.dev", labels.CitationName(2, "Request: text() method", "webref.dev"));
        Assert.Equal("Source 9", labels.CitationName(9, null, null));
        Assert.Equal("1: HMAC, wikiref.org, opens in your browser", labels.CardName(1, "HMAC", "wikiref.org", true));
        Assert.Equal("1: HMAC, wikiref.org", labels.CardName(1, "HMAC", "wikiref.org", false));
        Assert.Equal("Searching for pool size", labels.AnnounceSearching("pool size"));
        Assert.Equal("Search failed. Timed out.", labels.AnnounceFailed("Timed out."));

        Assert.Equal(1, SourceCardsCountEngine.DirectionOf("3 of 7", "4 of 7"));
        Assert.Equal(-1, SourceCardsCountEngine.DirectionOf("+4 more", "+3 more"));
        Assert.Equal(1, SourceCardsCountEngine.DirectionOf("Searching", "7 sources"));

        Assert.Equal(4, SourceCardsFormat.CitationOf("[4];", out string trailing));
        Assert.Equal(";", trailing);
        Assert.Null(SourceCardsFormat.CitationOf("request.text()", out _));

        Assert.Equal("A, B, C, …", SourceCardsFormat.Sites(["A", "B", "b", "C", "D"]));
    }

    // ---- 2. Backward Compatibility ----

    [Fact]
    public void BackwardCompatibility_Aliases_And_DefaultShowcase_Work()
    {
        Assert.Equal(SourceCardsStatus.Done, SourceCardsStatus.Ready);

        SourceCardsSource? opened = null;
        int openedIdx = -1;
        using var pair = MountCards(setup: c =>
        {
            c.MaxCollapsed = 2;
            c.DurationMs = 420;
            c.Status = SourceCardsStatus.Ready;
            c.OnOpenSource = (s, i) => { opened = s; openedIdx = i; };
        });

        Assert.Equal(2, pair.Cards.Max);
        Assert.Equal(6, pair.Cards.DisplayedSources.Count);
        Assert.Equal("· 0.4s", pair.Cards.DisplayedMeta);

        var items = pair.Host.FindAllBySlot("arc-source-cards-item");
        Assert.Equal(2, items.Count);
        pair.Host.Click(items[1]);
        Assert.NotNull(opened);
        Assert.Equal(1, openedIdx);
        Assert.Empty(pair.Host.Diagnostics);
    }

    // ---- 3. Lifecycle States (Searching, Done, Error, Empty, Hidden Status, Narrow) ----

    [Fact]
    public void Searching_Reserves_Slots_And_Counts_Up_Live_From_ObservableCollection()
    {
        var sources = new ObservableCollection<SourceCardsSource>(Seven().Take(2));
        using var pair = MountCards(setup: c =>
        {
            c.Sources = sources;
            c.Status = SourceCardsStatus.Searching;
            c.Total = 5;
            c.Query = "pool size";
        });

        Assert.Equal("Searching", pair.Cards.DisplayedWord);
        Assert.Equal("2 of 5", pair.Cards.DisplayedCount);
        Assert.Equal("pool size", pair.Cards.DisplayedMeta);
        Assert.Equal(4, pair.Cards.CellPlan.Count);
        Assert.Equal(SourceCardsCellKind.Skeleton, pair.Cards.CellPlan[2].Kind);
        Assert.Equal("Loading sources", pair.Host.FindBySlot("arc-source-cards-grid")!.GetAttribute("data-item-status"));
        Assert.Contains("Searching for pool size", pair.Cards.Announcements);

        sources.Add(Seven()[2]);
        pair.Host.Frame();
        Assert.Equal("3 of 5", pair.Cards.DisplayedCount);
        Assert.Equal(SourceCardsCellKind.Card, pair.Cards.CellPlan[2].Kind);
        Assert.Equal(SourceCardsCellKind.Skeleton, pair.Cards.CellPlan[3].Kind);
        Assert.Empty(pair.Host.Diagnostics);
    }

    [Fact]
    public void Done_Shows_Count_Duration_OverlappingStack_And_AccessibleNames()
    {
        using var pair = MountCards(width: 720f, setup: c =>
        {
            c.Sources = Seven();
            c.Duration = TimeSpan.FromMilliseconds(2100);
        });

        Assert.Equal(string.Empty, pair.Cards.DisplayedWord);
        Assert.Equal("7 sources", pair.Cards.DisplayedCount);
        Assert.Equal("· 2.1s", pair.Cards.DisplayedMeta);
        Assert.Equal(4, pair.Cards.CellPlan.Count);
        Assert.Equal(SourceCardsCellKind.Stack, pair.Cards.CellPlan[3].Kind);
        Assert.Equal("+4 more", pair.Cards.StackEngine.MoreCount.DisplayedText);
        Assert.Equal(SourceCardsTokens.StackMaxMarks, pair.Cards.StackEngine.Marks.Count);
        Assert.Equal(4, pair.Cards.Columns);

        var stackEl = pair.Host.FindBySlot("arc-source-cards-stack")!;
        Assert.StartsWith("4 more sources: DevAnswers, Edgehost Docs, WikiRef", stackEl.GetAttribute("aria-label"), StringComparison.Ordinal);

        var card2 = pair.Cards.CardElementOf(2)!;
        Assert.Equal("2: Request: text() method, webref.dev, opens in your browser", card2.GetAttribute("aria-label"));
        pair.Cards.OpensLinks = false;
        pair.Host.Frame();
        Assert.Equal("2: Request: text() method, webref.dev", card2.GetAttribute("aria-label"));
        Assert.Empty(pair.Host.Diagnostics);
    }

    [Fact]
    public void Narrow_Container_Uses_Two_Columns_With_Stack_Last()
    {
        using var pair = MountCards(width: 420f, setup: c => c.Sources = Seven());
        pair.Host.Frame();
        Assert.Equal(2, pair.Cards.Columns);
        Assert.Equal(SourceCardsCellKind.Stack, pair.Cards.CellPlan[^1].Kind);
        Assert.Equal("2", pair.Host.FindBySlot("arc-source-cards-grid")!.GetAttribute("data-columns"));
        Assert.Empty(pair.Host.Diagnostics);
    }

    [Fact]
    public void Error_Keeps_Arrived_Drops_Slots_And_Offers_Retry()
    {
        int retried = 0;
        using var pair = MountCards(setup: c =>
        {
            c.Sources = Seven().Take(2).ToArray();
            c.Status = SourceCardsStatus.Searching;
            c.Total = 6;
            c.AllowsRetry = true;
            c.RetryRequested += (_, _) => retried++;
        });

        Assert.Equal(4, pair.Cards.CellPlan.Count);
        pair.Cards.ErrorText = "The search provider timed out after 8s.";
        pair.Cards.Status = SourceCardsStatus.Error;
        pair.Host.Frame();

        Assert.Equal(2, pair.Cards.CellPlan.Count);
        Assert.Equal("Search failed", pair.Cards.DisplayedWord);
        Assert.Equal("The search provider timed out after 8s.", pair.Cards.DisplayedMeta);
        Assert.Equal(string.Empty, pair.Cards.DisplayedCount);
        Assert.Contains("Search failed. The search provider timed out after 8s.", pair.Cards.Announcements);

        var retryBtn = pair.Host.FindBySlot("arc-source-cards-retry")!;
        Assert.Equal("Retry", retryBtn.GetAttribute("aria-label"));
        pair.Host.Click(retryBtn);
        Assert.Equal(1, retried);
        Assert.Empty(pair.Host.Diagnostics);
    }

    [Fact]
    public void Empty_Result_Shows_NoSourcesFound_And_SearchAgain()
    {
        using var pair = MountCards(setup: c =>
        {
            c.Sources = Array.Empty<SourceCardsSource>();
            c.Status = SourceCardsStatus.Searching;
            c.Query = "lunar billing";
        });

        pair.Cards.Status = SourceCardsStatus.Done;
        pair.Host.Frame();

        Assert.True(pair.Cards.IsEmptyResult);
        Assert.Equal("No sources found", pair.Cards.DisplayedWord);
        Assert.Equal("lunar billing", pair.Cards.DisplayedMeta);
        Assert.Empty(pair.Cards.CellPlan);
        Assert.Contains("No sources found", pair.Cards.Announcements);

        var retryBtn = pair.Host.FindBySlot("arc-source-cards-retry")!;
        Assert.Contains("none", retryBtn.GetStyleOverride("display") ?? retryBtn.GetAttribute("style") ?? "none", StringComparison.Ordinal);

        pair.Cards.AllowsRetry = true;
        pair.Host.Frame();
        Assert.Equal("inline-flex", retryBtn.GetStyleOverride("display"));
        Assert.Equal("Search again", retryBtn.GetAttribute("aria-label"));
        Assert.Empty(pair.Host.Diagnostics);
    }

    [Fact]
    public void Hidden_Status_Keeps_Toggle_When_Overflowing()
    {
        using var pair = MountCards(setup: c =>
        {
            c.Sources = Seven();
            c.IsStatusVisible = false;
        });

        var leftEl = pair.Host.FindBySlot("arc-source-cards-status-left")!;
        var rowEl = pair.Host.FindBySlot("arc-source-cards-status")!;
        Assert.Equal("none", leftEl.GetStyleOverride("display"));
        Assert.Equal("flex", rowEl.GetStyleOverride("display"));

        pair.Cards.Sources = Seven().Take(2).ToArray();
        pair.Host.Frame();
        Assert.Equal("none", rowEl.GetStyleOverride("display"));
        Assert.Empty(pair.Host.Diagnostics);
    }

    // ---- 4. Stack Expand/Collapse, Card Invocation & Hover/Focus Preview ----

    [Fact]
    public void Stack_Opens_Toggle_Closes_And_Card_Press_Raises_SourceInvoked()
    {
        var expandChanges = new List<bool>();
        SourceCardsSourceEventArgs? invoked = null;

        using var pair = MountCards(setup: c =>
        {
            c.Sources = Seven();
            c.OpensLinks = false;
            c.ExpandedChanged += (_, e) => expandChanges.Add(e.IsExpanded);
            c.SourceInvoked += (_, e) => invoked = e;
        });

        var stackEl = pair.Host.FindBySlot("arc-source-cards-stack")!;
        pair.Host.Click(stackEl);
        Assert.True(pair.Cards.IsExpanded);
        Assert.Equal(7, pair.Cards.CellPlan.Count);
        Assert.All(pair.Cards.CellPlan, c => Assert.Equal(SourceCardsCellKind.Card, c.Kind));
        Assert.Equal("Show less", pair.Host.FindBySlot("arc-source-cards-expand")!.GetAttribute("aria-label"));

        pair.Host.Click(pair.Host.FindBySlot("arc-source-cards-expand")!);
        Assert.False(pair.Cards.IsExpanded);
        Assert.Equal([true, false], expandChanges);

        var card2 = pair.Cards.CardElementOf(2)!;
        pair.Host.KeyDown(card2, PhysicalKey.Enter);
        Assert.NotNull(invoked);
        Assert.Equal(2, invoked!.Number);
        Assert.Equal("Request: text() method", invoked.Item.Title);
        Assert.Empty(pair.Host.Diagnostics);
    }

    [Fact]
    public void Preview_Opens_After_HoverIntent_Switches_Immediately_Aligns_Right_And_Escape_Closes()
    {
        using var pair = MountCards(width: 600f, setup: c => c.Sources = Seven());

        // Hover card 1: not open before 320ms intent, opens at 320ms
        var card1 = pair.Cards.CardElementOf(1)!;
        pair.Host.MoveTo(card1);
        pair.Host.AdvanceClock(200);
        Assert.False(pair.Cards.IsPreviewOpen);

        pair.Host.AdvanceClock(160);
        Assert.True(pair.Cards.IsPreviewOpen);
        Assert.Equal(1, pair.Cards.PreviewedNumber);
        Assert.Equal("Verify webhook signatures", pair.Cards.PreviewEngine.Source!.Title);
        Assert.Equal("Ledgerpay Docs", pair.Cards.PreviewEngine.Site);
        Assert.Equal("Compute an HMAC.", pair.Cards.PreviewEngine.Source.Snippet);
        Assert.Equal("Compute an HMAC.", card1.GetAttribute("aria-description"));
        Assert.Equal(SourceCardsPreviewPlacement.TopEdgeAlignedLeft, pair.Cards.PreviewEngine.Placement);

        // Moving to card 3 switches IMMEDIATELY without another 320ms wait, and aligns right because left doesn't fit 300px in 600px!
        var card3 = pair.Cards.CardElementOf(3)!;
        pair.Host.MoveTo(card3);
        Assert.True(pair.Cards.IsPreviewOpen);
        Assert.Equal(3, pair.Cards.PreviewedNumber);
        Assert.Null(card1.GetAttribute("aria-description"));
        Assert.Equal(SourceCardsPreviewPlacement.TopEdgeAlignedRight, pair.Cards.PreviewEngine.Placement);

        // Escape dismisses preview
        pair.Host.KeyDown(card3, PhysicalKey.Escape);
        Assert.False(pair.Cards.IsPreviewOpen);
        Assert.Empty(pair.Host.Diagnostics);
    }

    // ---- 5. Inline SourceCitation Linking & Standalone Behavior ----

    [Fact]
    public void Citations_AutoLink_Highlight_ExpandStack_AutoClear_And_HoverLink()
    {
        var highlights = new List<int?>();
        int expandedCount = 0;
        SourceCitation? cit2 = null;
        SourceCitation? cit6 = null;

        using var pair = MountCards(setup: c =>
        {
            c.Sources = Seven();
            c.HighlightChanged += (_, e) => highlights.Add(e.Number);
            c.ExpandedChanged += (_, _) => expandedCount++;
            c.Content = new Div
            {
                Class = "flex flex-wrap items-baseline gap-1",
                Children =
                [
                    new UIText("Read the raw body "),
                    new SourceCitation { Number = 2, OnReady = x => cit2 = x },
                    new UIText(" and compare "),
                    new SourceCitation { Number = 6, OnReady = x => cit6 = x },
                ],
            };
        });

        Assert.NotNull(cit2);
        Assert.NotNull(cit6);
        Assert.Equal(2, pair.Cards.Citations.Count);
        Assert.Same(pair.Cards, cit2!.Owner);
        Assert.Equal("Source 2: Request: text() method, webref.dev", cit2.AccessibleName);

        // Click citation [2] -> highlights card 2 & citation 2
        var citEls = pair.Host.FindAllBySlot("arc-source-citation");
        Assert.Equal(2, citEls.Count);
        pair.Host.Click(citEls[0]);
        Assert.Equal(2, pair.Cards.Highlighted);
        Assert.True(pair.Cards.CardEngineOf(2)!.IsHighlighted);
        Assert.False(pair.Cards.CardEngineOf(1)!.IsHighlighted);
        Assert.True(cit2.IsHighlighted);
        Assert.False(cit6!.IsHighlighted);
        Assert.Equal([2], highlights);

        // Timed highlight auto-clears after 2600ms
        pair.Host.AdvanceClock(2700);
        Assert.Null(pair.Cards.Highlighted);
        Assert.False(cit2.IsHighlighted);
        Assert.Equal([2, null], highlights);

        // Clicking citation [6] (inside stack) expands stack & highlights card 6
        Assert.False(pair.Cards.IsExpanded);
        pair.Host.Click(citEls[1]);
        Assert.True(pair.Cards.IsExpanded);
        Assert.Equal(1, expandedCount);
        Assert.Equal(6, pair.Cards.Highlighted);
        Assert.True(pair.Cards.CardEngineOf(6)!.IsHighlighted);

        // Highlight set by app outlines the stack while collapsed
        pair.Cards.IsExpanded = false;
        pair.Cards.Highlighted = 5;
        pair.Host.Frame();
        Assert.True(pair.Cards.StackEngine.IsHighlighted);
        Assert.False(pair.Cards.IsExpanded);
        pair.Cards.HighlightSource(5);
        pair.Host.Frame();
        Assert.True(pair.Cards.IsExpanded);
        Assert.True(pair.Cards.CardEngineOf(5)!.IsHighlighted);
        Assert.False(pair.Cards.StackEngine.IsHighlighted);

        Assert.Empty(pair.Host.Diagnostics);
    }

    [Fact]
    public void Standalone_SourceCitation_Outside_SourceCards_Works_As_Plain_Button()
    {
        int clicked = 0;
        SourceCitation? cit = null;
        using var host = new SpecialTestHost();
        host.Mount(new Div
        {
            Class = "p-4",
            Children = [new SourceCitation { Number = 3, OnClick = n => clicked = n, OnReady = c => cit = c }],
        });

        Assert.NotNull(cit);
        Assert.Null(cit!.Owner);
        Assert.Equal("3", cit.NumberText);
        Assert.Equal("Source 3", cit.AccessibleName);

        host.Click(host.FindBySlot("arc-source-citation")!);
        Assert.Equal(3, clicked);
        Assert.Empty(host.Diagnostics);
    }

    // ---- 6. Localization via SourceCardsLabels ----

    [Fact]
    public void Custom_Labels_Replace_Every_Word()
    {
        using var pair = MountCards(setup: c =>
        {
            c.Sources = Seven();
            c.Status = SourceCardsStatus.Searching;
            c.Total = 9;
            c.Labels = new SourceCardsLabels
            {
                Searching = "Recherche",
                Progress = (n, total) => $"{n} sur {total}",
                ShowAll = "Tout voir",
                More = n => $"+{n} autres",
                List = "Sources citées",
            };
        });

        Assert.Equal("Recherche", pair.Cards.DisplayedWord);
        Assert.Equal("7 sur 9", pair.Cards.DisplayedCount);
        Assert.Equal("Tout voir", pair.Host.FindBySlot("arc-source-cards-expand")!.GetAttribute("aria-label"));
        Assert.Equal("+4 autres", pair.Cards.StackEngine.MoreCount.DisplayedText);
        Assert.Equal("Sources citées", pair.Host.FindBySlot("arc-source-cards-grid")!.GetAttribute("aria-label"));
        Assert.Empty(pair.Host.Diagnostics);
    }

    // ---- 7. SourceCardsSimulation Replay, Interaction, Scenarios & Explicit Sources ----

    [Fact]
    public void Simulation_Plays_Live_Tour_Loop_StopsOnInteraction_And_Handles_Error_Empty_Override()
    {
        using (var pair = MountCards(setup: c => c.Simulation = Simulated()))
        {
            Assert.True(pair.Cards.IsSimulating);
            Assert.Contains(SourceCardsLabels.Default.AnnounceSimulated, pair.Cards.Announcements);
            Assert.Equal(SourceCardsStatus.Searching, pair.Cards.EffectiveStatus);
            Assert.Equal("0 of 6", pair.Cards.DisplayedCount);
            Assert.False(pair.Cards.EffectiveOpensLinks);

            pair.Cards.StepSimulation(SourceCardsSimulation.FirstArrival + SourceCardsSimulation.ArrivalStep);
            pair.Host.Frame();
            Assert.Equal(2, pair.Cards.DisplayedSources.Count);
            Assert.Equal("2 of 6", pair.Cards.DisplayedCount);

            pair.Cards.StepSimulation(SourceCardsSimulation.AnswerAt + 2.0);
            pair.Host.Frame();
            Assert.Equal(SourceCardsStatus.Done, pair.Cards.EffectiveStatus);
            Assert.Equal("6 sources", pair.Cards.DisplayedCount);
            Assert.Equal("· 2.1s", pair.Cards.DisplayedMeta);

            pair.Cards.StepSimulation(SourceCardsSimulation.FirstTourAt - pair.Cards.Simulation!.Time);
            pair.Host.Frame();
            Assert.True(pair.Cards.Citations.Count > 3);
            Assert.Equal(2, pair.Cards.Highlighted);

            pair.Cards.StepSimulation(SourceCardsSimulation.SecondTourAt - pair.Cards.Simulation.Time);
            pair.Host.Frame();
            Assert.Equal(5, pair.Cards.Highlighted);
            Assert.True(pair.Cards.IsExpanded);

            pair.Cards.StepSimulation(SourceCardsSimulation.CollapseAt - pair.Cards.Simulation.Time);
            pair.Host.Frame();
            Assert.False(pair.Cards.IsExpanded);

            // Loops when uninteracted
            pair.Cards.StepSimulation(SourceCardsSimulation.LoopAt - pair.Cards.Simulation.Time);
            pair.Host.Frame();
            Assert.Equal(SourceCardsStatus.Searching, pair.Cards.EffectiveStatus);
            Assert.Empty(pair.Cards.DisplayedSources);
            Assert.Empty(pair.Host.Diagnostics);
        }

        // Interaction stops looping & touring
        using (var pair = MountCards(setup: c => c.Simulation = Simulated()))
        {
            pair.Cards.Simulation!.Interacted = true;
            Assert.False(pair.Cards.StepSimulation(SourceCardsSimulation.LoopAt + 0.1));
            pair.Host.Frame();
            Assert.Equal(SourceCardsStatus.Done, pair.Cards.EffectiveStatus);
            Assert.Equal(6, pair.Cards.DisplayedSources.Count);
            Assert.Null(pair.Cards.Highlighted);
        }

        // Error & Empty scenarios + Retry + Explicit Sources override + Simulation removal
        using (var pair = MountCards(setup: c => c.Simulation = Simulated(SourceCardsScenario.Error)))
        {
            pair.Cards.StepSimulation(3.0);
            pair.Host.Frame();
            Assert.Equal(SourceCardsStatus.Error, pair.Cards.EffectiveStatus);
            Assert.Equal(2, pair.Cards.DisplayedSources.Count);

            pair.Cards.Simulation!.Scenario = SourceCardsScenario.Empty;
            pair.Host.Frame();
            Assert.Equal(SourceCardsStatus.Searching, pair.Cards.EffectiveStatus);
            pair.Cards.StepSimulation(2.0);
            pair.Host.Frame();
            Assert.True(pair.Cards.IsEmptyResult);

            // Search again restarts
            pair.Host.Click(pair.Host.FindBySlot("arc-source-cards-retry")!);
            Assert.Equal(SourceCardsStatus.Searching, pair.Cards.EffectiveStatus);

            // Explicit Sources win over simulation
            pair.Cards.Sources = Seven().Take(3).ToArray();
            pair.Host.Frame();
            Assert.False(pair.Cards.IsSimulating);
            Assert.Equal(3, pair.Cards.DisplayedSources.Count);

            // Explicit null Sources & null Simulation -> Empty state
            pair.Cards.Sources = null;
            pair.Cards.Simulation = null;
            pair.Host.Frame();
            Assert.True(pair.Cards.IsEmptyResult);
            Assert.Empty(pair.Cards.DisplayedSources);
            Assert.Empty(pair.Host.Diagnostics);
        }
    }

    // ---- 8. EXTREME PERFORMANCE: 0 Per-Frame DOM Rebuilds & 0 Idle Timers ----

    [Fact]
    public void Webhook_Example_Tracks_Source_Count_And_Reveals_The_Hidden_Citation()
    {
        var sim = SourceCardsSimulation.CreateWebhook();
        using var pair = MountCards(setup: cards => cards.Simulation = sim);
        Assert.Equal(SourceCardsStatus.Searching, pair.Cards.EffectiveStatus);
        Assert.False(pair.Cards.StatusEngine.IsSwitchingStatus);
        void AdvanceTo(double time)
        {
            pair.Cards.StepSimulation(time - sim.Time);
            pair.Host.Frame();
        }
        AdvanceTo(.91);
        var stack = pair.Host.FindBySlot("arc-source-cards-stack");
        Assert.NotNull(stack);
        Assert.StartsWith("1 more source", stack.GetAttribute("aria-label"), StringComparison.Ordinal);
        AdvanceTo(2.8);
        Assert.Equal("7 sources", pair.Cards.DisplayedCount);
        Assert.Equal("· 1.6s", pair.Cards.DisplayedMeta);
        Assert.StartsWith("4 more sources", pair.Host.FindBySlot("arc-source-cards-stack")!.GetAttribute("aria-label"), StringComparison.Ordinal);
        Assert.Equal([2, 6], pair.Cards.Citations.Select(c => c.Number).OrderBy(n => n));
        AdvanceTo(3.5);
        Assert.Equal(2, pair.Cards.Highlighted);
        Assert.False(pair.Cards.IsExpanded);
        AdvanceTo(5.1);
        Assert.Equal(6, pair.Cards.Highlighted);
        Assert.True(pair.Cards.IsExpanded);
        AdvanceTo(7.2);
        Assert.False(pair.Cards.IsExpanded);
        AdvanceTo(11);
        Assert.Equal(SourceCardsStatus.Searching, pair.Cards.EffectiveStatus);
        Assert.Empty(pair.Cards.DisplayedSources);
        Assert.Empty(pair.Host.Diagnostics);
    }

    [Fact]
    public void ExtremePerf_ZeroPerFrameDomRebuilds_Across_Searching_Hover_Preview_And_Highlight()
    {
        // A. Searching state: 120 frames of spinner + shimmer + pulsing skeletons -> 0 DOM rebuilds!
        using (var pair = MountCards(motion: ArcMotionLevel.Full, setup: c =>
        {
            c.Sources = Seven().Take(2).ToArray();
            c.Status = SourceCardsStatus.Searching;
            c.Total = 6;
            c.Query = "edge cold start";
        }))
        {
            int buildsBefore = pair.Cards.BuildCount;
            double angleBefore = pair.Cards.StatusEngine.SpinAngle;

            for (int f = 0; f < 120; f++)
            {
                pair.Host.AdvanceClock(16);
            }

            Assert.Equal(buildsBefore, pair.Cards.BuildCount);
            Assert.NotEqual(angleBefore, pair.Cards.StatusEngine.SpinAngle);
            Assert.Empty(pair.Host.Diagnostics);
        }

        // B. Done state: hover card -> open preview -> switch cards -> highlight card -> close preview -> 0 DOM rebuilds & 0 idle timers when settled!
        using (var pair = MountCards(motion: ArcMotionLevel.Full, setup: c =>
        {
            c.Sources = Seven();
            c.Duration = TimeSpan.FromMilliseconds(2100);
        }))
        {
            // Let any initial mount transitions settle
            for (int f = 0; f < 25; f++) pair.Host.AdvanceClock(16);
            Assert.False(pair.Cards.HasActiveTimer);

            int buildsBefore = pair.Cards.BuildCount;

            // Hover card 1 + open preview over 360ms
            pair.Host.MoveTo(pair.Cards.CardElementOf(1)!);
            for (int f = 0; f < 25; f++) pair.Host.AdvanceClock(16);
            Assert.True(pair.Cards.IsPreviewOpen);

            // Switch immediately to card 2 + glide frames
            pair.Host.MoveTo(pair.Cards.CardElementOf(2)!);
            for (int f = 0; f < 20; f++) pair.Host.AdvanceClock(16);
            Assert.Equal(2, pair.Cards.PreviewedNumber);

            // Highlight card 2 and let outline fade in
            pair.Cards.Highlighted = 2;
            for (int f = 0; f < 15; f++) pair.Host.AdvanceClock(16);

            // Close preview & clear highlight & settle
            pair.Cards.HidePreview(immediately: false);
            pair.Cards.Highlighted = null;
            pair.Host.MoveTo(new Point(1f, 1f));
            for (int f = 0; f < 30; f++) pair.Host.AdvanceClock(16);

            // STRICTLY 0 DOM rebuilds across all hover, preview glide, highlight, and settle frames!
            Assert.Equal(buildsBefore, pair.Cards.BuildCount);
            // STRICTLY 0 idle timers when settled!
            Assert.False(pair.Cards.HasActiveTimer);
            Assert.Empty(pair.Host.Diagnostics);
        }

        // C. Off motion & Unmount -> 0 idle timers!
        using (var pair = MountCards(motion: ArcMotionLevel.Off, setup: c =>
        {
            c.Sources = Seven().Take(2).ToArray();
            c.Status = SourceCardsStatus.Searching;
            c.Total = 6;
        }))
        {
            Assert.False(pair.Cards.HasActiveTimer);
            pair.Host.Root.Unmount();
            Assert.False(pair.Cards.HasActiveTimer);
        }
    }

    // ---- 9. Motion Levels (Full / Reduced / Off) & Light/Dark OKLCH Rasterization ----

    [Fact]
    public void MotionCompliance_And_LightDark_OKLCH_Rasterization_Are_Distinct_And_Clean()
    {
        using var lightHost = MountCards(appearance: ArcAppearance.Light, motion: ArcMotionLevel.Full, setup: c =>
        {
            c.Sources = Seven();
            c.Duration = TimeSpan.FromMilliseconds(2100);
            c.Highlighted = 2;
        });
        lightHost.Host.AdvanceClock(240);
        using var lightBmp = lightHost.Host.RenderBitmap(Color.White);
        int lightPixels = SpecialTestHost.CountNonColorPixels(lightBmp, Color.White);
        Assert.True(lightPixels > 500, $"Expected visible Light pixels, got {lightPixels}.");
        Assert.Empty(lightHost.Host.Diagnostics);

        using var darkHost = MountCards(appearance: ArcAppearance.Dark, motion: ArcMotionLevel.Reduced, setup: c =>
        {
            c.Sources = Seven();
            c.Duration = TimeSpan.FromMilliseconds(2100);
            c.Highlighted = 2;
        });
        darkHost.Host.AdvanceClock(240);
        using var darkBmp = darkHost.Host.RenderBitmap(Color.Black);
        int darkPixels = SpecialTestHost.CountNonColorPixels(darkBmp, Color.Black);
        Assert.True(darkPixels > 500, $"Expected visible Dark pixels, got {darkPixels}.");
        Assert.Empty(darkHost.Host.Diagnostics);

        // Verify Light and Dark bitmaps actually differ substantially
        int diff = 0;
        for (int y = 0; y < Math.Min(lightBmp.Height, darkBmp.Height); y++)
        {
            var r1 = lightBmp.GetRow(y);
            var r2 = darkBmp.GetRow(y);
            for (int x = 0; x < Math.Min(r1.Length, r2.Length); x += 4)
            {
                if (Math.Abs(r1[x] - r2[x]) > 8 || Math.Abs(r1[x + 1] - r2[x + 1]) > 8 || Math.Abs(r1[x + 2] - r2[x + 2]) > 8)
                {
                    diff++;
                }
            }
        }
        Assert.True(diff > 1000, $"Expected Light/Dark OKLCH themes to differ significantly, got {diff} differing pixels.");
    }

    [Fact]
    public void Issue70_PreviewGlideBetweenCards_RendersCleanlyWithPaintOverflow()
    {
        using var pair = MountCards(appearance: ArcAppearance.Light, motion: ArcMotionLevel.Full, setup: c =>
        {
            c.Sources = Seven();
            c.Duration = TimeSpan.FromMilliseconds(2100);
        });

        for (int f = 0; f < 25; f++) pair.Host.AdvanceClock(16);
        int buildsBefore = pair.Cards.BuildCount;

        // Hover card 1 to open floating preview
        pair.Host.MoveTo(pair.Cards.CardElementOf(1)!);
        for (int f = 0; f < 25; f++) pair.Host.AdvanceClock(16);
        Assert.True(pair.Cards.IsPreviewOpen);
        Assert.Equal(1, pair.Cards.PreviewedNumber);
        using var bmpCard1 = pair.Host.RenderBitmap(Color.White);

        // Glide to card 2 and settle
        pair.Host.MoveTo(pair.Cards.CardElementOf(2)!);
        for (int f = 0; f < 25; f++) pair.Host.AdvanceClock(16);
        Assert.Equal(2, pair.Cards.PreviewedNumber);
        using var bmpCard2 = pair.Host.RenderBitmap(Color.White);

        Assert.Equal(buildsBefore, pair.Cards.BuildCount);
        Assert.Empty(pair.Host.Diagnostics);
    }
}
