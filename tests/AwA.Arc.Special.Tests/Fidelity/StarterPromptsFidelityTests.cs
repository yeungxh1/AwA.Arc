using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AwA.Arc;
using AwA.Arc.Special.Ai;
using AwAUI;
using AwAUI.UI;

namespace AwA.Arc.Special.Tests.Fidelity;

/// <summary>
/// 1:1 Fidelity and extreme-performance verification suite for <see cref="StarterPrompts"/>
/// against official <c>TKCode.Arc.Special.Ai.StarterPrompts</c>.
/// </summary>
[Collection("SpecialTheme")]
public sealed partial class StarterPromptsFidelityTests
{
    [Theory]
    [InlineData(655, false)]
    [InlineData(360, true)]
    public void ConversationUsesThePickedAppAndPreservesTheDraftOnFailure(int width, bool fail)
    {
        using var host = new SpecialTestHost(width: width, height: 950);
        var deck = StarterPrompts.CreateConversation(failed: fail);
        host.Mount(deck);
        host.AdvanceClock(100);
        Assert.Equal(16, deck.Prompts!.Count);
        var send = host.FindBySlot("arc-starter-prompts-send")!;
        Assert.False(send.IsTabStop);
        Assert.Equal(["write", "code", "analyze", "plan"], deck.VisiblePrompts.Select(p => p!.Category));
        Assert.Equal(width == 360 ? 1 : 2, deck.GridColumns);
        host.Click(host.FindAllBySlot("arc-starter-prompts-card")[0]);
        host.AdvanceClock(250);
        Assert.True(send.IsTabStop);
        var prompt = deck.CurrentText;
        Assert.Contains("Halcyon", prompt);
        Assert.NotNull(host.FindBySlot("arc-starter-prompts-app"));

        var input = host.FindBySlot("arc-starter-prompts-input")!;
        Assert.True(input.IsFocused);
        host.KeyDown(input, "Enter");
        host.AdvanceClock(600);
        Assert.Equal(StarterPromptsSendStatus.Sending, deck.SendStatus);
        host.KeyDown(input, "Escape");
        Assert.Equal(StarterPromptsSendStatus.Stopped, deck.SendStatus);
        Assert.Equal(prompt, deck.CurrentText);

        host.Click(host.FindBySlot("arc-starter-prompts-send")!);
        host.AdvanceClock(1300);
        if (fail)
        {
            Assert.Equal(StarterPromptsSendStatus.Failed, deck.SendStatus);
            Assert.Equal(prompt, deck.CurrentText);
            host.Click(host.FindBySlot("arc-starter-prompts-retry")!);
            Assert.Equal(StarterPromptsSendStatus.Sending, deck.SendStatus);
            host.AdvanceClock(1500);
            Assert.Equal(StarterPromptsSendStatus.Failed, deck.SendStatus);
            Assert.Equal(prompt, deck.CurrentText);
        }
        else
        {
            Assert.Equal(StarterPromptsSendStatus.Sent, deck.SendStatus);
            Assert.Empty(deck.CurrentText);
            host.AdvanceClock(2700);
            Assert.Equal(StarterPromptsSendStatus.Idle, deck.SendStatus);
        }
        host.AdvanceClock(350);
        Assert.Equal(1, deck.BuildCount);
        Assert.False(deck.HasActiveLoop);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void LoadingSkipsUnavailableCardsAndActionsWhileKeepingComposerAndCategories()
    {
        using var host = new SpecialTestHost(655, 960);
        var deck = StarterPrompts.CreateConversation();
        host.Mount(deck);
        var tabs = host.FindAllBySlot("arc-starter-prompts-tab");
        var cards = host.FindAllBySlot("arc-starter-prompts-card");
        var shuffle = host.FindBySlot("arc-starter-prompts-shuffle")!;
        Assert.Equal(4, cards.Count);
        Assert.All(cards, card => Assert.True(card.IsTabStop));
        Assert.True(shuffle.IsTabStop);
        deck.SetLoading(true);
        host.Frame();
        Assert.Single(tabs, tab => tab.IsTabStop);
        Assert.All(cards, card => Assert.False(card.IsTabStop));
        Assert.False(shuffle.IsTabStop);
        Assert.True(host.FindBySlot("arc-starter-prompts-input")!.IsTabStop);
        deck.SetLoading(false);
        host.Frame();
        Assert.All(cards, card => Assert.True(card.IsTabStop));
        Assert.True(shuffle.IsTabStop);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void EmptyConversationStillAcceptsCustomText()
    {
        using var host = new SpecialTestHost(width: 655, height: 720);
        var deck = StarterPrompts.CreateConversation(empty: true);
        host.Mount(deck);
        Assert.NotNull(host.FindBySlot("arc-starter-prompts-empty"));
        Assert.Empty(host.FindAllBySlot("arc-starter-prompts-card"));
        Assert.Single(host.FindAllBySlot("arc-starter-prompts-tab"));
        deck.SetComposerText("A question");
        deck.Submit();
        host.AdvanceClock(1250);
        Assert.Equal(StarterPromptsSendStatus.Sent, deck.SendStatus);
        Assert.Empty(host.Diagnostics);
    }

    private readonly struct MountedPair(SpecialTestHost host, StarterPrompts control) : IDisposable
    {
        public SpecialTestHost Host { get; } = host;
        public StarterPrompts Control { get; } = control;

        public void Deconstruct(out SpecialTestHost host, out StarterPrompts control)
        {
            host = Host;
            control = Control;
        }

        public void Dispose() => Host.Dispose();
    }

    private static MountedPair MountStarterPrompts(
        ArcMotionLevel level = ArcMotionLevel.Full,
        ArcAppearance appearance = ArcAppearance.Light,
        float width = 760f,
        float height = 900f,
        int? seed = 7,
        Action<StarterPrompts>? setup = null)
    {
        var host = new SpecialTestHost(width: width, height: height);
        ArcThemeManager.Apply(ArcThemeState.Default with { Appearance = appearance, MotionLevel = level });
        StarterPrompts? mounted = null;
        var control = new StarterPrompts(seed)
        {
            Greeting = "What are we working on, Maya?",
            Placeholder = "Ask anything, or pick a starter above",
            ModelName = "Model X",
            OnReady = c => mounted = c,
        };
        setup?.Invoke(control);
        host.Mount(new Div
        {
            Class = "p-4 flex items-start justify-center bg-background",
            Children = [control],
        });
        Assert.NotNull(mounted);
        return new MountedPair(host, mounted!);
    }

    // ---- 1. Pure Deck & Labels Logic (1:1 TKCode.Arc.StarterPromptsDeck & Labels) ----

    [Fact]
    public void Deck_HidesEmptyTabs_InterleavesAll_And_ShuffleAlwaysBringsUnseen()
    {
        var deck = new StarterPromptsDeck(1);
        var prompts = new List<StarterPrompt>
        {
            new("w1", "write", "Write 1", "Prompt w1"),
            new("w2", "write", "Write 2", "Prompt w2"),
            new("c1", "code", "Code 1", "Prompt c1"),
            new("x1", "other", "Other 1", "Prompt x1"),
        };

        deck.Reset(prompts, StarterPromptsPresets.DefaultCategories);
        Assert.Equal(["write", "code"], deck.Tabs.Select(t => t.Id).ToArray());
        Assert.False(deck.HasTab("analyze"));
        Assert.True(deck.HasTab("all"));
        Assert.Equal(["w1", "c1", "w2", "x1"], deck.PoolOf("all").Select(p => p.Id).ToArray());
        Assert.Equal(["w1", "w2"], deck.Page("write", 4).Select(p => p.Id).ToArray());
        Assert.False(deck.CanShuffle("write", 4));

        // 24-starter reference fixture: shuffle always brings at least one unseen card
        var fullDeck = new StarterPromptsDeck(7);
        fullDeck.Reset(StarterPromptsPresets.DefaultPrompts, StarterPromptsPresets.DefaultCategories);
        Assert.Equal(24, StarterPromptsPresets.DefaultPrompts.Count);

        foreach (var tab in new[] { "all", "write", "code", "analyze", "plan" })
        {
            var pool = fullDeck.PoolOf(tab).ToHashSet();
            var page = fullDeck.Page(tab, 4);
            Assert.True(fullDeck.CanShuffle(tab, 4));
            for (int i = 0; i < 20; i++)
            {
                var next = fullDeck.Shuffle(tab, 4);
                Assert.Equal(4, next.Count);
                Assert.Equal(4, next.Distinct().Count());
                Assert.All(next, p => Assert.Contains(p, pool));
                Assert.NotEmpty(next.Except(page));
                page = next;
            }
        }
    }

    [Fact]
    public void Labels_BuildCardNames_And_Announcements_1To1()
    {
        var labels = StarterPromptsLabels.Default;
        Assert.Equal("Plan my week, uses Calendar, Plan", labels.CardName("Plan my week", "Calendar", "Plan"));
        Assert.Equal("Explain this, Code", labels.CardName("Explain this", null, "Code"));
        Assert.Equal("Showing 4 new starters", labels.Shuffled(4));
        Assert.Equal("Showing a new starter", labels.Shuffled(1));
        Assert.Equal("“Plan my week” added to the composer", labels.Picked("Plan my week"));
    }

    // ---- 2. Empty State & Fixed Slot Geometry ----

    [Fact]
    public void WithoutStarters_ShowsAllAlone_DisablesShuffleAndSend()
    {
        using var pair = MountStarterPrompts(
            level: ArcMotionLevel.Off,
            setup: c =>
            {
                c.Prompts = [];
                c.Greeting = null;
                c.Description = null;
                c.ModelName = null;
            });
        var (_, control) = pair;

        Assert.Equal(["all"], control.TabIds.ToArray());
        Assert.All(control.VisiblePrompts, p => Assert.Null(p));
        Assert.False(control.CanShuffleNow);
        Assert.False(control.CanSendNow);
        Assert.Equal(1, control.BuildCount);
    }

    // ---- 3. Category Filtering, Gliding Pill, Staggered Shuffle, Hover Lift & 0 Per-Frame DOM Rebuilds ----

    [Fact]
    public void CategorySwitch_Shuffle_Hover_And_120Frames_ZeroDomRebuilds()
    {
        var categoriesSeen = new List<string>();
        using var pair = MountStarterPrompts(
            level: ArcMotionLevel.Full,
            setup: c => c.OnCategoryChanged = cat => categoriesSeen.Add(cat));
        var (host, control) = pair;

        Assert.Equal(1, control.BuildCount);
        Assert.Equal(["all", "write", "code", "analyze", "plan"], control.TabIds.ToArray());

        // Initial All page interleaves all 4 categories
        var initialCats = control.VisiblePrompts.Select(p => p!.Category).ToArray();
        Assert.Equal(["write", "code", "analyze", "plan"], initialCats);

        // Switch to "code" tab -> glides pill + staggered crossfade
        control.SelectCategory("code");
        Assert.Equal("code", control.ActiveCategory);
        Assert.Equal(["code"], categoriesSeen);
        Assert.All(control.VisiblePrompts, p => Assert.Equal("code", p!.Category));
        Assert.True(control.HasActiveLoop);
        Assert.Equal(1, control.BuildCount);

        // Advance 40 frames (640ms) so staggered cards + gliding pill settle
        for (int f = 0; f < 40; f++)
        {
            host.AdvanceClock(16);
        }
        Assert.Equal(1, control.BuildCount);
        Assert.False(control.TabGlideEngine.IsAnimating);
        Assert.All(control.CardEngines, e =>
        {
            Assert.False(e.IsSwapping);
            Assert.Equal(1.0, e.ContentOpacity, precision: 2);
            Assert.Equal(0f, e.ContentRise, precision: 2);
        });

        // Shuffle -> spin kick + staggered crossfade with unseen prompts
        var beforeShuffle = control.VisiblePrompts.Select(p => p!.Id).ToArray();
        control.Shuffle();
        Assert.True(control.ShuffleEngine.IsAnimating);
        Assert.Contains(control.CardEngines, e => e.IsSwapping);
        Assert.Equal("Showing 4 new starters", control.LastAnnouncement);

        // Advance 50 frames across shuffle & card hover sweep
        for (int f = 0; f < 50; f++)
        {
            if (f == 10)
            {
                control.CardEngines[0].SetInteraction(hovered: true, pressed: false, focused: false, ArcMotionLevel.Full);
            }
            if (f == 30)
            {
                control.CardEngines[0].SetInteraction(hovered: false, pressed: false, focused: false, ArcMotionLevel.Full);
            }
            host.AdvanceClock(16);
        }

        var afterShuffle = control.VisiblePrompts.Select(p => p!.Id).ToArray();
        Assert.NotEmpty(afterShuffle.Except(beforeShuffle));

        // Switch back to "all" and advance another 40 frames -> total > 120 frames, strictly 0 DOM rebuilds!
        control.SelectCategory("all");
        for (int f = 0; f < 40; f++)
        {
            host.AdvanceClock(16);
        }

        Assert.Equal(1, control.BuildCount);
        Assert.False(control.HasActiveLoop);
        Assert.Empty(host.Diagnostics);
    }

    // ---- 4. Card Pick, Composer Fade-In, Send / Stop / Escape / Failed + Retry Lifecycle ----

    [Fact]
    public void CardPick_And_SimulatedSend_And_Stop_Lifecycle()
    {
        StarterPrompt? picked = null;
        string? submitted = null;
        var statuses = new List<StarterPromptsSendStatus>();

        using var pair = MountStarterPrompts(
            level: ArcMotionLevel.Full,
            setup: c =>
            {
                c.SimulatedSendDuration = TimeSpan.FromMilliseconds(200);
                c.OnPromptSelected = p => picked = p;
                c.OnSubmit = s => submitted = s;
                c.OnSendStatusChanged = st => statuses.Add(st);
            });
        var (host, control) = pair;

        // Click first card via DOM slot (same contract as SpecialAiInteractionsTests)
        var cards = host.FindAllBySlot("arc-starter-prompts-card");
        Assert.Equal(4, cards.Count);
        host.Click(cards[0]);

        Assert.NotNull(picked);
        Assert.Equal(picked!.Prompt, control.CurrentText);
        Assert.True(control.CanSendNow);
        Assert.Equal(StarterPromptsLabels.Default.Picked(picked.Title), control.LastAnnouncement);
        Assert.Equal(1, control.BuildCount);

        // Advance through 160ms text fade-in
        host.AdvanceClock(200);
        Assert.Equal(1.0, control.ComposerTextOpacity, precision: 2);

        // Click send button -> Sending -> completes simulated send -> Sent & clears composer
        var sendBtn = host.FindBySlot("arc-starter-prompts-send")!;
        host.Click(sendBtn);
        Assert.Equal(StarterPromptsSendStatus.Sending, control.SendStatus);
        Assert.Equal(picked.Prompt, submitted);
        Assert.True(control.HasActiveLoop);

        host.AdvanceClock(400);
        Assert.Equal(StarterPromptsSendStatus.Sent, control.SendStatus);
        Assert.Equal(string.Empty, control.CurrentText);
        Assert.Equal(StarterPromptsLabels.Default.SentSimulated, control.StatusEngine.Text);
        Assert.Contains(StarterPromptsSendStatus.Sending, statuses);
        Assert.Contains(StarterPromptsSendStatus.Sent, statuses);
        Assert.Equal(1, control.BuildCount);

        // Pick second card, start sending, then StopSending -> Stopped & keeps text
        host.Click(cards[1]);
        string keptText = control.CurrentText;
        Assert.NotEmpty(keptText);
        control.Submit();
        Assert.Equal(StarterPromptsSendStatus.Sending, control.SendStatus);

        control.StopSending();
        Assert.Equal(StarterPromptsSendStatus.Stopped, control.SendStatus);
        Assert.Equal(keptText, control.CurrentText);
        Assert.Equal(StarterPromptsLabels.Default.Stopped, control.StatusEngine.Text);
        Assert.Equal(1, control.BuildCount);
    }

    [Fact]
    public void CustomAsyncSend_Failure_ShowsRetry_And_RetrySucceeds()
    {
        bool shouldFail = true;
        using var pair = MountStarterPrompts(
            level: ArcMotionLevel.Off,
            setup: c =>
            {
                c.OnSubmitAsync = ctx =>
                {
                    if (shouldFail)
                    {
                        ctx.Sending = Task.FromException(new InvalidOperationException("Rate limit exceeded"));
                    }
                    else
                    {
                        ctx.Sending = Task.CompletedTask;
                    }
                };
            });
        var (host, control) = pair;

        control.SetComposerText("Hello world");
        control.Submit();
        Assert.Equal(StarterPromptsSendStatus.Failed, control.SendStatus);
        Assert.Equal("Rate limit exceeded", control.SendError);
        Assert.Equal("Hello world", control.CurrentText);

        // Flush layout so Retry button becomes visible & hit-testable, then click Retry
        host.AdvanceClock(16);
        shouldFail = false;
        var retryBtn = host.FindBySlot("arc-starter-prompts-retry")!;
        host.Click(retryBtn);
        Assert.Equal(StarterPromptsSendStatus.Sent, control.SendStatus);
        Assert.Equal(string.Empty, control.CurrentText);
        Assert.Equal(1, control.BuildCount);
    }

    // ---- 5. Keyboard Navigation (Tabs & 2D Card Grid) ----

    [Fact]
    public void KeyboardNavigation_TabsAndCardGrid_Works()
    {
        StarterPrompt? picked = null;
        using var pair = MountStarterPrompts(
            level: ArcMotionLevel.Off,
            setup: c => c.OnPromptSelected = p => picked = p);
        var (host, control) = pair;

        // Tab ArrowRight moves from "all" -> "write"
        var tabs = host.FindAllBySlot("arc-starter-prompts-tab");
        Assert.Equal(5, tabs.Count);
        Assert.Same(tabs[0], Assert.Single(tabs, el => el.IsTabStop));
        host.KeyDown(tabs[0], "ArrowRight");
        Assert.Same(tabs[1], Assert.Single(tabs, el => el.IsTabStop));
        Assert.Equal("write", control.ActiveCategory);

        // Tab End moves to "plan", Home moves back to "all"
        host.KeyDown(tabs[1], "End");
        Assert.Equal("plan", control.ActiveCategory);
        host.KeyDown(tabs[4], "Home");
        Assert.Equal("all", control.ActiveCategory);

        // Card grid 2D navigation (2 columns at 760px): 0 -> ArrowRight -> 1 -> ArrowDown -> 3 -> Enter picks card 3
        var cards = host.FindAllBySlot("arc-starter-prompts-card");
        host.KeyDown(cards[0], "ArrowRight");
        Assert.Equal(1, control.FocusedCardIndex);
        host.KeyDown(cards[1], "ArrowDown");
        Assert.Equal(3, control.FocusedCardIndex);
        host.KeyDown(cards[3], "Enter");
        Assert.NotNull(picked);
        Assert.Equal(control.VisiblePrompts[3]!.Id, picked!.Id);
        Assert.Equal(1, control.BuildCount);
    }

    // ---- 6. Loading Skeletons, Motion Compliance, Responsive Breakpoints & Light/Dark Rasterization ----

    [Fact]
    public void LoadingSkeleton_MotionLevels_ResponsiveBreakpoints_And_LightDarkRaster()
    {
        // Reduced motion snaps immediately without leaving timers running
        using (var pair = MountStarterPrompts(level: ArcMotionLevel.Reduced, setup: c => c.IsLoading = true))
        {
            var (host, control) = pair;
            Assert.False(control.CanShuffleNow);
            Assert.False(control.HasActiveLoop);

            // Loading -> Loaded snaps cards immediately under Reduced motion
            control.SetLoading(false);
            Assert.True(control.CanShuffleNow);
            Assert.All(control.CardEngines, e => Assert.False(e.IsSwapping));

            // Responsive breakpoints: >= 560 -> 2 cols, < 560 -> 1 col, < 480 -> Narrow, < 440 -> CompactShuffle
            control.ContainerWidthOverride = 620;
            Assert.Equal(2, control.GridColumns);
            Assert.False(control.IsNarrow);
            Assert.False(control.IsCompactShuffle);

            control.ContainerWidthOverride = 500;
            Assert.Equal(1, control.GridColumns);
            Assert.False(control.IsNarrow);

            control.ContainerWidthOverride = 460;
            Assert.True(control.IsNarrow);
            Assert.False(control.IsCompactShuffle);

            control.ContainerWidthOverride = 400;
            Assert.True(control.IsNarrow);
            Assert.True(control.IsCompactShuffle);
            Assert.Equal(1, control.BuildCount);
            Assert.Empty(host.Diagnostics);
        }

        // Light & Dark OKLCH rasterization verification
        foreach (var appearance in new[] { ArcAppearance.Light, ArcAppearance.Dark })
        {
            using var pair = MountStarterPrompts(level: ArcMotionLevel.Full, appearance: appearance);
            var (host, control) = pair;
            host.AdvanceClock(240);
            Color clear = appearance == ArcAppearance.Dark ? Color.Black : Color.White;
            using var bmp = host.RenderBitmap(clear);
            int painted = SpecialTestHost.CountNonColorPixels(bmp, clear);
            Assert.True(painted > 500, $"Expected rich painted pixels in {appearance} mode, got {painted}.");
            Assert.Empty(host.Diagnostics);
        }
    }

    [Fact]
    public void Unmount_DisposesFrameLoop_And_CancelsInFlightSend()
    {
        var cancelled = false;
        var tcs = new TaskCompletionSource();
        StarterPrompts? captured = null;

        using (var pair = MountStarterPrompts(
            level: ArcMotionLevel.Full,
            setup: c =>
            {
                c.OnSubmitAsync = ctx =>
                {
                    ctx.CancellationToken.Register(() => cancelled = true);
                    ctx.Sending = tcs.Task;
                };
            }))
        {
            var (_, control) = pair;
            captured = control;
            control.SetComposerText("Abort me on unmount");
            control.Submit();
            Assert.True(control.HasActiveLoop);
            Assert.Equal(StarterPromptsSendStatus.Sending, control.SendStatus);
        }

        Assert.True(cancelled);
        Assert.False(captured!.HasActiveLoop);
    }

    [Fact]
    public void Issue67_AppBadge_PreservesAccentSubtleAlpha_SoIconStaysVisible()
    {
        var tokens = ArcThemeManager.PeekTokens();
        Assert.True(tokens.AccentSubtle.A < 0.5f, $"Expected translucent AccentSubtle, got A={tokens.AccentSubtle.A:F3}");

        var scaledFull = ArcSpecialAiParts.ScaleAlpha(tokens.AccentSubtle, 1.0f);
        Assert.InRange(scaledFull.A, tokens.AccentSubtle.A - 0.002f, tokens.AccentSubtle.A + 0.002f);

        var scaledHalf = ArcSpecialAiParts.ScaleAlpha(tokens.AccentSubtle, 0.5f);
        Assert.InRange(scaledHalf.A, tokens.AccentSubtle.A * 0.5f - 0.002f, tokens.AccentSubtle.A * 0.5f + 0.002f);

        using var pair = MountStarterPrompts(
            level: ArcMotionLevel.Off,
            appearance: ArcAppearance.Light,
            setup: c =>
            {
                c.Greeting = "Ask AI Studio";
                c.Categories = [new StarterPromptCategory("build", "Build", ArcIcons.Sparkles)];
                c.Prompts =
                [
                    new StarterPrompt(
                        "guided",
                        "build",
                        "Guided build",
                        "Build a workflow step by step.",
                        "Interactive step-by-step workflow authoring",
                        App: new StarterPromptApp("Builder", ArcIcons.Sparkles)),
                ];
                c.VisibleCount = 1;
                c.ShowsComposer = false;
            });

        var (host, _) = pair;
        var cardEl = host.FindAllBySlot("arc-starter-prompts-card").First();
        var cardRect = cardEl.GetBoundingClientRect();
        using var bmp = host.RenderBitmap(Color.White);

        // Inspect the 26x26 app badge region (3px inset + 16px padX / 14px padY)
        int bx = Math.Clamp((int)(cardRect.X + 19), 0, bmp.Width - 1);
        int by = Math.Clamp((int)(cardRect.Y + 17), 0, bmp.Height - 1);
        int bw = Math.Min(26, bmp.Width - bx);
        int bh = Math.Min(26, bmp.Height - by);

        int subtleTintedPixels = 0;
        int saturatedAccentPixels = 0;
        for (int y = by; y < by + bh; y++)
        {
            var row = bmp.GetRow(y);
            for (int x = bx; x < bx + bw; x++)
            {
                int i = x * 4;
                int lum = (row[i] + row[i + 1] + row[i + 2]) / 3;
                // Over white surface: AccentSubtle (~13-21% alpha) stays light (lum > 185),
                // whereas the foreground Accent glyph drawn inside it is much darker / more saturated.
                if (lum > 185 && (row[i] < 252 || row[i + 1] < 252 || row[i + 2] < 252))
                {
                    subtleTintedPixels++;
                }
                else if (lum <= 185)
                {
                    saturatedAccentPixels++;
                }
            }
        }

        Assert.True(subtleTintedPixels > 100, $"Expected translucent AccentSubtle badge background pixels, got {subtleTintedPixels} (solid saturated={saturatedAccentPixels}).");
        Assert.True(saturatedAccentPixels > 15, $"Expected visible Accent icon pixels inside the badge, got {saturatedAccentPixels}.");
        Assert.Empty(host.Diagnostics);
    }
}
