using AwA.Arc.Fonts;
using AwA.Arc.Gallery;
using AwA.Arc.Gallery.Catalog;
using AwA.Arc.Gallery.Demos.Components;
using AwA.Arc.Gallery.Docs;
using AwA.Arc.Special.Ai;
using AwA.Arc.Gallery.Shell;
using AwAUI;
using AwAUI.Platform;
using AwAUI.Text;
using AwAUI.UI;

namespace AwA.Arc.Tests;

[Collection("ArcTheme")]
public sealed class GalleryAiPreviewTests
{
    static GalleryAiPreviewTests() => new ArcGalleryApp().Initialize();

    private static TextEngine CreateGalleryTextEngine()
    {
        var fonts = new FontCollection();
        fonts.UseArcFonts();
        fonts.SetGenericFamily("sans-serif", "Geist");
        return new DefaultTextEngine(fonts);
    }

    private static GalleryEntry[] Entries => GalleryCatalog.AllComponents
        .Where(entry => entry.CategoryCode == "Special.Ai").ToArray();

    [Fact]
    public void EveryAiPageLinksToItsLiveExampleInBothLanguages()
    {
        var entries = Entries;
        Assert.Equal(51, entries.Length);
        foreach (var entry in entries)
        {
            var spec = ComponentDemoRegistry.Get(entry);
            Assert.True(spec.Examples[0].IsHero, entry.Slug);
            Assert.False(string.IsNullOrWhiteSpace(spec.Examples[0].Code), entry.Slug);
            foreach (string language in new[] { GalleryDocLanguages.EnUs, GalleryDocLanguages.ZhCn })
            {
                var doc = GalleryDocs.TryGet(entry, language);
                Assert.NotNull(doc);
                Assert.Equal(language, doc.ActualLanguage);
                var demos = doc.Blocks.OfType<DocDemoBlock>().ToArray();
                Assert.NotEmpty(demos);
                Assert.True(GalleryDocs.FindDemoIndex(spec, demos[0].Name) == 0,
                    $"{entry.Slug} ({language}) opens {demos[0].Name}");
                foreach (var demo in demos)
                    Assert.True(GalleryDocs.FindDemoIndex(spec, demo.Name) >= 0,
                        $"{entry.Slug} ({language}) missing {demo.Name}");
            }
        }
    }

    [Fact]
    public void EveryAiExampleHasSelfContainedMarkupAndPlaygroundChoices()
    {
        foreach (var entry in Entries)
        {
            var examples = ComponentDemoRegistry.Get(entry).Examples;
            foreach (var example in examples)
            {
                string markup = string.IsNullOrWhiteSpace(example.AwauiCode)
                    ? GalleryDemoView.BuildFallbackAwaui(example.Code, isAi: true)
                    : example.AwauiCode;
                Assert.Contains("@using AwA.Arc.Special.Ai", markup);
                Assert.False(string.IsNullOrWhiteSpace(example.Code), entry.Slug);
                if (example.Playground is not { } playground) continue;

                var values = playground.Knobs.ToDictionary(k => k.Name, k => k.DefaultValue);
                var defaults = (playground.BuildAwaui(values), playground.BuildCSharp(values));
                Assert.Contains("@using AwA.Arc.Special.Ai", defaults.Item1);
                foreach (var knob in playground.Knobs)
                {
                    if (knob.Choices is not { Count: > 0 } choices) continue;
                    Assert.Contains(choices, choice => choice.Value == knob.DefaultValue.ToString());
                    foreach (var choice in choices.Where(c => c.Value != knob.DefaultValue.ToString()))
                    {
                        values[knob.Name] = choice.Value;
                        string option = $"{entry.Slug} {knob.Name}={choice.Value}";
                        var awaui = playground.BuildAwaui(values);
                        var csharp = playground.BuildCSharp(values);
                        Assert.Contains("@using AwA.Arc.Special.Ai", awaui);
                        Assert.False(string.IsNullOrWhiteSpace(csharp), option);
                        Assert.True(awaui != defaults.Item1, option + " (.awaui)");
                        Assert.True(csharp != defaults.Item2, option + " (C#)");
                    }
                    values[knob.Name] = knob.DefaultValue;
                }
            }
        }
    }

    [Theory]
    [InlineData("Completed", "deploy", "completed")]
    [InlineData("Paused", "resume", "running")]
    [InlineData("Failed", "retry", "running")]
    public void TrainingPresetsOpenWithWorkingActions(string scenario, string action, string after)
    {
        using var host = new ArcTestHost(655, 1100, textEngine: CreateGalleryTextEngine());
        var playground = TrainingRunDemo.BuildSpec().Examples[0].Playground!;
        var values = playground.Knobs.ToDictionary(k => k.Name, k => k.DefaultValue);
        values["Scenario"] = scenario;
        values["Width"] = "Narrow";
        host.Mount(playground.CreatePreview(values, new ToastStore()));
        host.AdvanceClock(100);
        var root = host.FindBySlot("arc-training-run")!;
        Assert.Equal(scenario.ToLowerInvariant(), root.GetAttribute("data-status"));
        Assert.Equal(400, root.GetBoundingClientRect().Width);
        var button = host.FindBySlot("arc-training-run-" + action)!;
        Assert.True(button.GetBoundingClientRect().Width > 0);
        host.Click(button);
        host.AdvanceClock(120);
        Assert.Equal(after, root.GetAttribute("data-status"));
        if (action == "deploy")
            Assert.Equal("deploying", host.FindBySlot("arc-training-run-deploy")!.GetAttribute("data-deploy-state"));
        Assert.Contains("ContainerWidthOverride = 400", playground.BuildCSharp(values));
        Assert.Contains("AdvanceSimulation(", playground.BuildAwaui(values));
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void AllLiveExamplesMountWithoutTheEditorTakingSpace()
    {
        var engine = CreateGalleryTextEngine();
        int inset = 0;
        foreach (var entry in Entries)
        {
            using var host = new ArcTestHost(1380, 1400, textEngine: engine);
            host.Mount(new GalleryDemoView
            {
                Entry = entry,
                Section = ComponentDemoRegistry.Get(entry).Examples[0],
                Toasts = new ToastStore(),
            });
            host.AdvanceClock(160);
            var stage = host.FindBySlot("gallery-preview-stage")!;
            Assert.NotNull(host.FindBySlot("gallery-ai-toolbar"));
            Assert.Null(host.FindBySlot("gallery-playground-panel"));
            Assert.Equal("false", stage.GetAttribute("data-phone"));
            if (stage.GetAttribute("data-arc-preview") == "v2") inset++;
            else Assert.Equal("v1", stage.GetAttribute("data-arc-preview"));
            Assert.True(stage.GetBoundingClientRect().Height >= 520, entry.Slug);
            Assert.True(stage.Children[0].GetBoundingClientRect().Height > 0, entry.Slug);
            Assert.Empty(host.Diagnostics);
        }
        Assert.Equal(33, inset);
    }

    [Theory]
    [InlineData("llm-cost-calculator", "arc-segmented-control")]
    [InlineData("install-snippet", "arc-install-snippet-code")]
    public void HorizontalOverflowIsReachableWithATrackpadAtPhoneWidth(string slug, string slot)
    {
        using var host = new ArcTestHost(304, 1400, textEngine: CreateGalleryTextEngine());
        var entry = GalleryCatalog.FindBySlug(slug)!;
        host.Mount(ComponentDemoRegistry.Get(entry).Examples[0].CreatePreview(new ToastStore()));
        host.AdvanceClock(160);

        var strip = host.FindAllBySlot(slot).MaxBy(element => element.GetBoundingClientRect().Width)!;
        var box = strip.GetBoundingClientRect();
        var clip = strip.GetClippingRect();
        var scroll = strip.GetScrollContainer()!;
        Assert.True(box.Right > clip.Right && scroll.MaxOffset.X > 0);
        var point = box.Intersect(clip).Center;
        host.Root.Input.DispatchPointer(new RawPointerEvent(
            RawPointerEventType.Wheel, PointerType.Mouse, 1, point, PointerButtons.None, PointerButtons.None,
            KeyModifiers.None, host.Clock.Now, wheelDeltaX: -600, preciseWheel: true));
        host.Frame();
        host.AdvanceClock(300);

        Assert.True(strip.GetBoundingClientRect().Right <= clip.Right + 1);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void PhoneWorkloadKeysKeepPresetsSeparateFromTheCustomSliderState()
    {
        using var host = new ArcTestHost(304, 1400, textEngine: CreateGalleryTextEngine());
        var entry = GalleryCatalog.FindBySlug("llm-cost-calculator")!;
        host.Mount(ComponentDemoRegistry.Get(entry).Examples[0].CreatePreview(new ToastStore()));
        var segments = host.FindAllBySlot("arc-segmented-item");
        var custom = segments[4];
        var viewport = host.FindBySlot("ai-preview-tabs")!;
        Assert.True(segments[1].IsTabStop);
        host.KeyDown(segments[1], "ArrowRight");
        Assert.Equal("true", segments[2].GetAttribute("aria-checked"));
        host.KeyDown(null, "End");
        host.AdvanceClock(500);
        Assert.Same(custom, host.Focused);
        Assert.Equal("true", segments[2].GetAttribute("aria-checked"));
        Assert.Equal("false", custom.GetAttribute("aria-checked"));
        Assert.True(custom.GetBoundingClientRect().Right <= viewport.GetBoundingClientRect().Right + 1);
        host.KeyDown(null, "ArrowRight");
        Assert.Same(segments[3], host.Focused);
        host.KeyDown(null, "Home");
        host.AdvanceClock(500);
        Assert.Equal("true", segments[0].GetAttribute("aria-checked"));
        Assert.True(segments[0].GetBoundingClientRect().Left >= viewport.GetBoundingClientRect().Left - 1);
        host.KeyDown(host.FindBySlot("arc-llm-cost-calculator-slider-input"), "ArrowRight", KeyModifiers.Shift);
        host.AdvanceClock(500);
        Assert.Equal("true", custom.GetAttribute("aria-checked"));
        Assert.True(custom.GetBoundingClientRect().Right <= viewport.GetBoundingClientRect().Right + 1);
        Assert.Empty(host.Diagnostics);
    }

    [Theory]
    [InlineData("ai-mascot")]
    [InlineData("pixel-mascot")]
    [InlineData("ghost-mascot")]
    public void PhonePoseIndicatorFollowsSelectionAcrossRows(string slug)
    {
        using var host = new ArcTestHost(304, 860, textEngine: CreateGalleryTextEngine());
        var entry = GalleryCatalog.FindBySlug(slug)!;
        host.Mount(ComponentDemoRegistry.Get(entry).Examples[0].CreatePreview(new ToastStore()));
        host.AdvanceClock(500);

        var options = host.FindAllBySlot("arc-segmented-item");
        Assert.Equal(6, options.Count);
        Assert.True(options[3].GetBoundingClientRect().Top >= options[0].GetBoundingClientRect().Bottom);

        host.Click(options[3]);
        host.AdvanceClock(80);
        var sliding = host.FindBySlot("arc-segmented-thumb")!.GetBoundingClientRect();
        Assert.True(sliding.Top > options[0].GetBoundingClientRect().Top);
        Assert.True(sliding.Top < options[3].GetBoundingClientRect().Top);
        AssertIndicator(3);
        host.KeyDown(options[3], "ArrowRight");
        AssertIndicator(4);
        host.KeyDown(null, "Home");
        AssertIndicator(0);
        host.KeyDown(null, "End");
        AssertIndicator(5);
        Assert.Empty(host.Diagnostics);

        void AssertIndicator(int index)
        {
            host.AdvanceClock(800);
            Assert.Equal("true", options[index].GetAttribute("aria-checked"));
            var target = options[index].GetBoundingClientRect();
            var thumb = host.FindBySlot("arc-segmented-thumb")!.GetBoundingClientRect();
            Assert.InRange(Math.Abs(thumb.Left - target.Left), 0, 1);
            Assert.InRange(Math.Abs(thumb.Top - target.Top), 0, 1);
            Assert.InRange(Math.Abs(thumb.Right - target.Right), 0, 1);
            Assert.InRange(Math.Abs(thumb.Bottom - target.Bottom), 0, 1);
        }
    }

    [Fact]
    public void ReleaseReviewRetainsTheExpandedGitHubCallWhileWaitingForApproval()
    {
        using var host = new ArcTestHost(599, 900, textEngine: CreateGalleryTextEngine());
        var entry = GalleryCatalog.FindBySlug("tool-call")!;
        var preview = ComponentDemoRegistry.Get(entry).Examples[0].CreatePreview(new ToastStore());
        host.Mount(new Div { Class = "gallery-ai-inter", Children = [preview] });
        host.AdvanceClock(700);
        host.Click(host.FindBySlot("arc-tool-call-header")!);
        for (int i = 0; i < 46; i++) host.AdvanceClock(16);
        host.Click(host.FindBySlot("arc-tool-call-retry")!);
        for (int i = 0; i < 110; i++) host.AdvanceClock(16);
        Assert.NotNull(host.FindBySlot("arc-tool-call-approve"));
        Assert.Equal(100, host.FindBySlot("arc-tool-call-input")!.GetBoundingClientRect().Height);
        Assert.Equal(158, host.FindBySlot("arc-tool-call-output")!.GetBoundingClientRect().Height);
        Assert.Equal(276, host.FindBySlot("arc-tool-call-body")!.GetBoundingClientRect().Height);
        Assert.Equal(520, host.FindBySlot("arc-tool-call-group")!.GetBoundingClientRect().Height);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void UnavailableOrderSupportSummaryCollapsesToTheHeaderAndToggle()
    {
        using var host = new ArcTestHost(655, 900, textEngine: CreateGalleryTextEngine());
        var entry = GalleryCatalog.FindBySlug("agent-handoff")!;
        var preview = ComponentDemoRegistry.Get(entry).Examples[0].CreatePreview(new ToastStore());
        host.Mount(new Div { Class = "gallery-ai-inter", Children = [preview] });
        host.Click(host.FindAllBySlot("arc-segmented-item")[1]);
        for (int i = 0; i < 145; i++) host.AdvanceClock(16);
        host.Click(host.FindBySlot("arc-agent-handoff-transfer")!);
        for (int i = 0; i < 430; i++) host.AdvanceClock(16);
        Assert.NotNull(host.FindBySlot("arc-agent-handoff-retry"));
        Assert.Equal(200, host.FindBySlot("arc-agent-handoff-summary")!.GetBoundingClientRect().Height);
        host.Click(host.FindBySlot("arc-agent-handoff-summary-toggle")!);
        for (int i = 0; i < 60; i++) host.AdvanceClock(16);
        Assert.Equal(96, host.FindBySlot("arc-agent-handoff-summary")!.GetBoundingClientRect().Height);
        Assert.Empty(host.Diagnostics);
    }

    [Theory]
    [InlineData(304, 260, 116)]
    [InlineData(599, 202, 58)]
    public void ToolCallRetryFitsInsideTheFailedRow(int width, int groupHeight, int rowHeight)
    {
        using var host = new ArcTestHost(width, 860, textEngine: CreateGalleryTextEngine());
        var entry = GalleryCatalog.FindBySlug("tool-call")!;
        host.Mount(ComponentDemoRegistry.Get(entry).Examples[0].CreatePreview(new ToastStore()));
        host.AdvanceClock(800);
        var group = host.FindBySlot("arc-tool-call-group")!.GetBoundingClientRect();
        var header = host.FindAllBySlot("arc-tool-call-header")[2].GetBoundingClientRect();
        var retry = host.FindBySlot("arc-tool-call-retry")!.GetBoundingClientRect();
        Assert.Equal(width, group.Width);
        Assert.Equal(groupHeight, group.Height);
        Assert.Equal(rowHeight, header.Height);
        Assert.Equal(32, retry.Height);
        Assert.Equal(retry, retry.Intersect(header));
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void ShowingTheOriginalMessageDoesNotResizeTheRestoredReply()
    {
        using var host = new ArcTestHost(599, 820, textEngine: CreateGalleryTextEngine());
        var entry = GalleryCatalog.FindBySlug("pii-redaction")!;
        host.Mount(ComponentDemoRegistry.Get(entry).Examples[0].CreatePreview(new ToastStore()));
        for (int i = 0; i < 155; i++) host.AdvanceClock(16);
        var toggle = host.FindBySlot("arc-pii-redaction-toggle")!;
        host.Click(toggle);
        for (int i = 0; i < 240; i++) host.AdvanceClock(16);
        Assert.Equal("true", toggle.GetAttribute("aria-checked"));
        Assert.Equal("done", host.FindBySlot("arc-pii-redaction")!.GetAttribute("data-phase"));
        Assert.Equal(136, host.FindBySlot("arc-pii-redaction-reply")!.GetBoundingClientRect().Height);
        Assert.Equal(465, host.FindBySlot("arc-pii-redaction")!.GetBoundingClientRect().Height);
        Assert.Empty(host.Diagnostics);
    }

    [Theory]
    [InlineData("pii-redaction", 304, 721)]
    [InlineData("pii-redaction", 599, 465)]
    [InlineData("training-run", 304, 654)]
    [InlineData("training-run", 599, 548)]
    [InlineData("tone-tuner", 304, 716)]
    [InlineData("tone-tuner", 599, 526)]
    [InlineData("referral-card", 304, 640)]
    [InlineData("referral-card", 310, 620)]
    [InlineData("referral-card", 335, 620)]
    [InlineData("referral-card", 336, 572)]
    [InlineData("referral-card", 421, 576)]
    [InlineData("referral-card", 471, 516)]
    [InlineData("upgrade-prompt", 274, 475)]
    [InlineData("upgrade-prompt", 275, 429)]
    [InlineData("upgrade-prompt", 304, 429)]
    [InlineData("upgrade-prompt", 335, 437)]
    [InlineData("upgrade-prompt", 410, 387)]
    public void LiveCardsRespectThePreviewWidthInGeist(string slug, int width, int height)
    {
        using var host = new ArcTestHost(width, 980, textEngine: CreateGalleryTextEngine());
        var entry = GalleryCatalog.FindBySlug(slug)!;
        host.Mount(ComponentDemoRegistry.Get(entry).Examples[0].CreatePreview(new ToastStore()));
        host.AdvanceClock(800);
        var card = host.FindBySlot("arc-" + slug)!;
        Assert.Equal(width, card.GetBoundingClientRect().Width);
        Assert.Equal(height, card.GetBoundingClientRect().Height);
        Assert.Empty(host.Diagnostics);
    }

    [Theory]
    [InlineData(390, 320, 16)]
    [InlineData(480, 320, 16)]
    [InlineData(481, 308, 20)]
    [InlineData(768, 308, 20)]
    public void AgentRunStageKeepsTheOfficialSpaceForTheFloatingPanel(int width, int height, int padding)
    {
        using var host = new ArcTestHost(width, 910, textEngine: CreateGalleryTextEngine());
        var entry = GalleryCatalog.FindBySlug("agent-status")!;
        host.Mount(ComponentDemoRegistry.Get(entry).Examples[0].CreatePreview(new ToastStore()));
        host.AdvanceClock(260);
        var pill = host.FindBySlot("arc-agent-status")!;
        var stage = pill.Parent!.GetBoundingClientRect();
        Assert.Equal(height, stage.Height);
        Assert.Equal(padding, pill.GetBoundingClientRect().Top - stage.Top);
        Assert.Empty(host.Diagnostics);
    }

    [Theory]
    [InlineData(304, 512, 327, 384)]
    [InlineData(599, 418, 262, 290)]
    public void FeedbackPanelMeasuresTheFormAndTheThankYouMessage(int width, int negative, int thanks, int positive)
    {
        var text = CreateGalleryTextEngine();
        GalleryAiFonts.EnsureRegistered(text.Fonts);
        using var host = new ArcTestHost(width, 880, textEngine: text);
        var feedback = ResponseFeedback.CreateQueryExample();
        host.Mount(new Div { Class = "gallery-ai-inter", Children = [feedback] });
        float Height() => host.FindBySlot("arc-response-feedback")!.GetBoundingClientRect().Height;
        void WaitFrames(int count)
        {
            for (int i = 0; i < count; i++) host.AdvanceClock(16);
        }
        void Press(string slot) => host.Click(host.FindBySlot("arc-response-feedback-" + slot)!);

        Press("down");
        WaitFrames(8);
        Assert.InRange(Height(), negative - 110, negative - 24);
        WaitFrames(40);
        Assert.Equal(negative, Height(), 1f);
        Press("chip");
        Press("submit");
        WaitFrames(47);
        Assert.True(feedback.Actions!.IsShowingThanks);
        Assert.Equal(thanks, Height(), 1f);
        var exiting = host.FindBySlot("arc-response-feedback-form")!;
        Assert.True(exiting.GetBoundingClientRect().Height > 0);
        Assert.Equal("true", exiting.GetAttribute("aria-hidden"));
        Assert.True(host.FindBySlot("arc-response-feedback-thanks")!.GetBoundingClientRect().Height > 0);
        WaitFrames(49);
        Assert.Equal(0, exiting.GetBoundingClientRect().Height);
        Assert.Equal(thanks, Height(), 1f);
        WaitFrames(118);
        Assert.False(feedback.Actions.IsPanelOpen);
        Press("up");
        WaitFrames(51);
        Assert.Equal(positive, Height(), 1f);
        host.Layout(width == 599 ? 304 : 599, 880);
        WaitFrames(51);
        Assert.Equal(width == 599 ? 384 : 290, Height(), 1f);
        Assert.Empty(host.Diagnostics);
    }

    [Theory]
    [InlineData(304, 153, 52)]
    [InlineData(315, 153, 57.5f)]
    [InlineData(316, 153, 101)]
    [InlineData(420, 153, 205)]
    [InlineData(421, 133, 43)]
    [InlineData(600, 133, 43)]
    [InlineData(601, 57, 305)]
    [InlineData(744, 57, 448)]
    public void TrialBannerMatchesTheActionRowAtEachBreakpoint(int width, int height, float left)
    {
        var text = CreateGalleryTextEngine();
        GalleryAiFonts.EnsureRegistered(text.Fonts);
        using var host = new ArcTestHost(width, 740, textEngine: text);
        host.Mount(new Div { Class = "gallery-ai-inter", Children = [TrialBanner.CreateWorkspace()] });
        host.AdvanceClock(180);
        var banner = host.FindBySlot("arc-trial-banner-banner")!.GetBoundingClientRect();
        var compare = host.FindBySlot("arc-trial-banner-banner-compare")!.GetBoundingClientRect();
        var primary = host.FindBySlot("arc-trial-banner-banner-primary")!.GetBoundingClientRect();
        Assert.Equal(height, banner.Height, 1f);
        Assert.Equal(left, compare.Left - banner.Left, 1f);
        Assert.Equal(4, primary.Left - compare.Right, 1f);
        Assert.True(primary.Right < banner.Right);
        Assert.Empty(host.Diagnostics);
    }

    [Theory]
    [InlineData("ai-command-palette", 680)]
    [InlineData("starter-prompts", 720)]
    public void WideAiExamplesCenterTheCardAfterLayout(string slug, int expectedWidth)
    {
        using var host = new ArcTestHost(744, 980, textEngine: CreateGalleryTextEngine());
        var entry = GalleryCatalog.FindBySlug(slug)!;
        host.Mount(ComponentDemoRegistry.Get(entry).Examples[0].CreatePreview(new ToastStore()));
        host.AdvanceClock(120);
        var root = host.FindBySlot("arc-" + slug)!;
        var rect = root.GetBoundingClientRect();
        Assert.Equal(expectedWidth, rect.Width);
        Assert.Equal((744 - expectedWidth) / 2, rect.Left);
        host.Layout(304, 980);
        host.AdvanceClock(200);
        Assert.Equal(304, root.GetBoundingClientRect().Width);
        Assert.Empty(host.Diagnostics);
    }

    [Theory]
    [InlineData(304, 716)]
    [InlineData(655, 526)]
    [InlineData(744, 530)]
    public void FriendlyBillingRewriteKeepsTheOriginalLineCount(int width, int height)
    {
        using var host = new ArcTestHost(width, 980, textEngine: CreateGalleryTextEngine());
        ArcThemeManager.Apply(ArcThemeState.Default with { MotionLevel = ArcMotionLevel.Full });
        var entry = GalleryCatalog.FindBySlug("tone-tuner")!;
        var tuner = Assert.IsType<ToneTuner>(ComponentDemoRegistry.Get(entry).Examples[0].CreatePreview(new ToastStore()));
        host.Mount(tuner);
        host.AdvanceClock(80);
        var card = host.FindBySlot("arc-tone-tuner")!;
        Assert.Equal(height, card.GetBoundingClientRect().Height);
        var original = tuner.DisplayedText;
        for (var i = 0; i < 112; i++) host.AdvanceClock(32);
        Assert.NotEqual(original, tuner.DisplayedText);
        Assert.StartsWith("Hi Sofia,", tuner.DisplayedText);
        Assert.Equal(height, card.GetBoundingClientRect().Height);
        Assert.Empty(host.Diagnostics);
    }

    [Theory]
    [InlineData("reply-draft", "arc-reply-draft-insert")]
    [InlineData("trial-banner", "arc-trial-banner-primary")]
    [InlineData("provider-keys", "arc-provider-keys-remove")]
    [InlineData("ai-translate", "arc-ai-translate-status")]
    [InlineData("enrich-column", "arc-enrich-column-retry")]
    [InlineData("speech-player", "arc-speech-player-dock", "Variant", "Plain")]
    [InlineData("ghost-text", "arc-ghost-text-chip", "Motion", "Off")]
    public void PlaygroundActionsStayReachableAfterResize(
        string slug, string slot, string? knob = null, string? choice = null)
    {
        using var host = new ArcTestHost(655, 1200, textEngine: CreateGalleryTextEngine());
        var entry = GalleryCatalog.FindBySlug(slug)!;
        var playground = ComponentDemoRegistry.Get(entry).Examples[0].Playground!;
        var values = playground.Knobs.ToDictionary(k => k.Name, k => k.DefaultValue);
        if (knob is not null)
        {
            Assert.True(values.ContainsKey(knob));
            values[knob] = choice!;
        }
        host.Mount(playground.CreatePreview(values, new ToastStore()));
        host.AdvanceClock(80);
        foreach (var width in new[] { 304, 655, 304 })
        {
            host.Layout(width, 1200);
            for (var i = 0; i < 12; i++) host.AdvanceClock(32);
            var actions = host.FindAllBySlot(slot).Select(e => e.GetBoundingClientRect())
                .Where(rect => rect.Width > 0 && rect.Height > 0).ToArray();
            Assert.NotEmpty(actions);
            foreach (var rect in actions)
            {
                Assert.InRange(rect.Left, -1, width);
                Assert.InRange(rect.Right, 0, width + 1);
            }
        }
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void ArtworkLoadsFromTheGalleryAssemblyAndIsSharedBetweenExamples()
    {
        for (int i = 0; i < 4; i++)
        {
            var picture = PreviewPhotos.Picture(i);
            Assert.False(string.IsNullOrWhiteSpace(picture.AltText));
            Assert.NotNull(picture.Image);
            Assert.Equal((1024, 1024), (picture.Image.Width, picture.Image.Height));
            Assert.Same(picture.Image, PreviewPhotos.Picture(i).Image);
        }

        Node Example(string slug)
            => ComponentDemoRegistry.Get(GalleryCatalog.FindBySlug(slug)!).Examples[0].CreatePreview(new ToastStore());

        var sketch = Assert.IsType<SketchToImage>(Example("sketch-to-image"));
        Assert.Same(PreviewPhotos.Alpine, sketch.Image);
        Assert.Equal((1440, 960), (PreviewPhotos.Alpine.Width, PreviewPhotos.Alpine.Height));
        var blocks = Assert.IsType<BuildingBlocks>(Example("building-blocks"));
        Assert.Same(PreviewPhotos.Product, blocks.ProductImage);
        Assert.Equal((320, 320), (PreviewPhotos.Product.Width, PreviewPhotos.Product.Height));
        Assert.Same(PreviewPhotos.Portraits, blocks.Portraits);
        Assert.Equal(3, PreviewPhotos.Portraits.Length);
        Assert.All(PreviewPhotos.Portraits, image => Assert.Equal((96, 96), (image.Width, image.Height)));
    }

    [Theory]
    [InlineData("building-blocks", "data-phase", "layout,components,styling,ready", 304)]
    [InlineData("building-blocks", "data-phase", "layout,components,styling,ready", 655)]
    [InlineData("sketch-to-image", "data-stage", "sketching,blocking,refining,done", 304)]
    [InlineData("sketch-to-image", "data-stage", "sketching,blocking,refining,done", 655)]
    public void GalleryArtworkPlaysThroughTheFullCycleAndRestarts(string slug, string attribute, string stages, int width)
    {
        using var host = new ArcTestHost(width, 980, textEngine: CreateGalleryTextEngine());
        ArcThemeManager.Apply(ArcThemeState.Default with { MotionLevel = ArcMotionLevel.Full });
        var entry = GalleryCatalog.FindBySlug(slug)!;
        host.Mount(ComponentDemoRegistry.Get(entry).Examples[0].CreatePreview(new ToastStore()));
        var card = host.FindBySlot("arc-" + slug)!;
        var expected = stages.Split(',');
        var previous = string.Empty;
        var visited = new List<string>();
        for (int i = 0; i < 400 && visited.Count < expected.Length + 1; i++)
        {
            host.AdvanceClock(32);
            var value = card.GetAttribute(attribute);
            if (value is null or "idle" || value == previous) continue;
            previous = value;
            visited.Add(value);
            using var frame = host.RenderBitmap();
            Assert.Equal(width, frame.Width);
        }
        Assert.Equal(expected.Append(expected[0]), visited);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void MobileNavigationRevealsCurrentEntryAndCanChangeExamplesAfterEscape()
    {
        using var host = new ArcTestHost(390, 810, textEngine: CreateGalleryTextEngine());
        host.Mount(new GalleryShell { InitialPage = "smart-form-fill" });

        void Settle()
        {
            for (int i = 0; i < 32; i++) host.AdvanceClock(20);
        }
        Element VisibleButton(string name) => host.FindAll(e => e.Tag == "button"
            && (e.GetAttribute("aria-label") == name || e.TextContent == name)
            && e.GetBoundingClientRect() is { Width: > 0, Height: > 0, Top: >= 0, Bottom: <= 810 })
            .First();
        void Open(string title)
        {
            host.Click(VisibleButton("Browse components"));
            Settle();
            var row = VisibleButton(title);
            Assert.Equal("page", row.GetAttribute("aria-current"));
            Assert.InRange(row.GetBoundingClientRect().Center.Y, 80, 730);
        }

        Settle();
        Open("Smart form fill");
        host.KeyDown(null, "Escape");
        Settle();
        Assert.NotNull(host.FindBySlot("arc-smart-form-fill"));
        Open("Smart form fill");
        host.Click(VisibleButton("Enrich column"));
        Settle();
        Assert.NotNull(host.FindBySlot("arc-enrich-column"));
        Assert.Null(host.FindBySlot("arc-smart-form-fill"));
        Open("Enrich column");
        host.Click(VisibleButton("Smart form fill"));
        Settle();
        Assert.NotNull(host.FindBySlot("arc-smart-form-fill"));
        Assert.Null(host.FindBySlot("arc-enrich-column"));
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void ExampleSelectorMovesKeyboardFocusAndReplacesTheLivePreview()
    {
        using var host = new ArcTestHost(599, 1050, textEngine: CreateGalleryTextEngine());
        var entry = GalleryCatalog.FindBySlug("code-suggestion")!;
        host.Mount(ComponentDemoRegistry.Get(entry).Examples[0].CreatePreview(new ToastStore()));
        host.AdvanceClock(200);

        Element Selected(string label)
        {
            var options = host.FindAllBySlot("arc-segmented-item");
            Assert.Equal(3, options.Count);
            var selected = Assert.Single(options, e => e.IsTabStop);
            Assert.Equal(label, selected.TextContent);
            Assert.Equal("true", selected.GetAttribute("aria-checked"));
            return selected;
        }

        var suggestion = Selected("Suggestion");
        var first = host.FindBySlot("arc-code-suggestion");
        Assert.NotNull(first);
        host.KeyDown(suggestion, "ArrowRight");
        host.AdvanceClock(360);
        Assert.Same(Selected("No changes"), host.Focused);
        var second = host.FindBySlot("arc-code-suggestion");
        Assert.NotNull(second);
        Assert.NotSame(first, second);
        host.KeyDown(null, "End");
        host.AdvanceClock(360);
        Assert.Same(Selected("Error"), host.Focused);
        host.KeyDown(null, "ArrowRight");
        host.AdvanceClock(360);
        Assert.Same(Selected("Suggestion"), host.Focused);
        Assert.Empty(host.Diagnostics);
    }

    [Theory]
    [InlineData(1380, 705, 655)]
    [InlineData(390, 354, 304)]
    public void SmartFormFillUsesAvailableSpaceAndSupportsPhoneFullscreenAndCode(
        int windowWidth, int stageWidth, int contentWidth)
    {
        using var host = new ArcTestHost(windowWidth, 900, textEngine: CreateGalleryTextEngine());
        host.Mount(new GalleryShell { InitialPage = "smart-form-fill" });
        host.AdvanceClock(380);
        var stage = host.FindBySlot("gallery-preview-stage")!;
        var scroller = stage.GetScrollContainer()!;
        scroller.JumpTo(0, Math.Max(0, scroller.Offset.Y + stage.GetBoundingClientRect().Top - 133));
        host.Frame();
        Assert.Equal(stageWidth, stage.GetBoundingClientRect().Width, 1f);
        Assert.Equal(contentWidth, host.FindBySlot("arc-smart-form-fill")!.GetBoundingClientRect().Width, 1f);
        Assert.Null(host.FindBySlot("gallery-playground-panel"));
        var name = host.FindBySlot("arc-smart-form-fill-field-wrap-name")!.GetBoundingClientRect();
        var title = host.FindBySlot("arc-smart-form-fill-field-wrap-title")!.GetBoundingClientRect();
        if (windowWidth == 390) Assert.True(title.Top > name.Bottom);
        else Assert.True(name.Width >= 300 && title.Left > name.Right);

        Element Button(string label) => host.FindAll(e =>
            e.Tag == "button" && e.GetAttribute("aria-label") == label).First();
        void Press(string label)
        {
            host.Click(Button(label));
            host.AdvanceClock(800);
        }
        Press("Mobile");
        Assert.Equal("true", Button("Mobile").GetAttribute("aria-pressed"));
        Assert.NotNull(host.FindBySlot("gallery-phone-screen"));
        Press("Open fullscreen preview");
        Assert.NotNull(host.FindBySlot("gallery-fullscreen-preview"));
        Assert.Single(host.FindAllBySlot("gallery-phone-screen"));
        host.KeyDown(null, "Escape");
        host.AdvanceClock(480);
        Assert.Null(host.FindBySlot("gallery-fullscreen-preview"));
        Press("Fit");
        Assert.Null(host.FindBySlot("gallery-phone-screen"));
        Press("Open fullscreen preview");
        Press("Close fullscreen preview");
        Assert.Null(host.FindBySlot("gallery-fullscreen-preview"));

        Press("Playground");
        var panel = host.FindBySlot("gallery-playground-panel")!;
        var expanded = host.FindBySlot("gallery-preview-stage")!.GetBoundingClientRect();
        Assert.Equal(stageWidth, expanded.Width, 1f);
        Assert.True(panel.GetBoundingClientRect().Top >= expanded.Bottom);
        Press("Playground");
        Assert.Null(host.FindBySlot("gallery-playground-panel"));
        host.Click(host.FindAll(e => e.Tag == "button" && e.TextContent == "Code").First());
        host.AdvanceClock(300);
        Assert.Contains("Demo.awaui", host.Root.RootElement.TextContent, StringComparison.Ordinal);
        host.Click(host.FindAll(e => e.Tag == "button" && e.TextContent == "C#").First());
        host.AdvanceClock(300);
        Assert.Contains("Demo.cs", host.Root.RootElement.TextContent, StringComparison.Ordinal);
        Assert.Empty(host.Diagnostics);
    }
}
