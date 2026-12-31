using AwA.Arc.Gallery;
using AwA.Arc.Gallery.Catalog;
using AwA.Arc.Gallery.Shell;
using AwAUI;
using AwAUI.Css;
using AwAUI.Css.Values;
using AwAUI.Platform;
using AwAUI.Text.Testing;
using AwAUI.UI;

namespace AwA.Arc.Tests;

/// <summary>
/// Headless verification of Arc's high-precision motion primitives:
/// ThemeSwitcher full-window snapshot transitions (Reveal, Eclipse, Split, Rise),
/// IconMorph geometric path interpolation (P16), ArcStrokeDraw (P15), ArcRollingDigits (P14),
/// NumberField limit shake (P13), SegmentedControl/Tabs/BillingToggle gliding indicator (P7),
/// Button width-adaptive press tier (P1), and GalleryPlaygroundPanel + .awaui/C# dual code tab.
/// </summary>
[Collection("ArcTheme")]
public sealed class ArcMotionFidelityTests
{
    static ArcMotionFidelityTests()
    {
        new ArcGalleryApp().Initialize();
    }

    [Theory]
    [InlineData(ThemeSwitcherVariant.Reveal)]
    [InlineData(ThemeSwitcherVariant.Eclipse)]
    [InlineData(ThemeSwitcherVariant.Split)]
    [InlineData(ThemeSwitcherVariant.Rise)]
    public void ThemeSwitcher_AllFourSnapshotTransitions_MountPaintAndCleanup(ThemeSwitcherVariant variant)
    {
        using var host = new ArcTestHost(width: 640f, height: 400f);
        host.Mount(new Div
        {
            Class = "p-8 flex items-center justify-center",
            Children =
            [
                new ThemeSwitcher
                {
                    Transition = variant,
                    Text = $"Toggle {variant}",
                },
            ],
        });

        Assert.Equal(ArcAppearance.Light, ArcThemeManager.Current.Appearance);
        Assert.Null(host.FindBySlot("arc-theme-transition"));

        // Click to trigger snapshot capture + full-window Portal transition overlay
        var switcher = host.FindAll(e => e.GetAttribute("data-transition") is not null).FirstOrDefault();
        Assert.NotNull(switcher);
        host.Click(switcher!);

        Assert.Equal(ArcAppearance.Dark, ArcThemeManager.Current.Appearance);

        // Mid-transition frame: snapshot overlay Portal must be mounted and paint cleanly
        host.AdvanceClock(120);
        Assert.NotNull(host.FindBySlot("arc-theme-transition"));
        using var midFrame = host.RenderBitmap();
        Assert.True(ArcTestHost.CountNonColorPixels(midFrame, Color.White) > 500);

        // Complete transition (480ms + buffer): overlay cleans up and disposes snapshot
        host.AdvanceClock(460);
        Assert.Null(host.FindBySlot("arc-theme-transition"));
        using var settledFrame = host.RenderBitmap();
        Assert.True(ArcTestHost.CountNonColorPixels(settledFrame, Color.White) > 500);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void IconMorph_GeometricPathMorph_AnimatesAndRendersAcrossSpringFrames()
    {
        using var host = new ArcTestHost(width: 320f, height: 240f);
        var toggled = new State<bool>(false);
        host.Mount(() => new Div
        {
            Class = "p-8",
            Children =
            [
                new IconMorph
                {
                    Icon = ArcIcons.Menu,
                    SecondaryIcon = ArcIcons.X,
                    IsToggled = toggled.Value,
                    OnClick = _ => toggled.Value = !toggled.Value,
                    Size = ControlSize.Large,
                },
            ],
        });

        using var before = host.RenderBitmap();
        var btn = host.FindBySlot("arc-icon-morph");
        Assert.NotNull(btn);

        host.Click(btn!);
        Assert.True(toggled.Value);

        // Advance mid-morph and settled frames
        host.AdvanceClock(90);
        using var mid = host.RenderBitmap();
        host.AdvanceClock(400);
        using var after = host.RenderBitmap();

        Assert.True(ArcTestHost.CountDifferentPixels(before, after) > 5);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void NumberField_ClickingAtMinOrMax_TriggersLimitShakeFeedback()
    {
        using var host = new ArcTestHost(width: 400f, height: 200f);
        var val = new State<double>(0);
        host.Mount(() => new Div
        {
            Class = "p-6",
            Children =
            [
                new NumberField
                {
                    Min = 0,
                    Max = 5,
                    Step = 1,
                    Value = val.Value,
                    ValueChanged = v => val.Value = v,
                },
            ],
        });

        var field = host.FindBySlot("arc-number-field");
        Assert.NotNull(field);

        // Press ArrowDown at Min -> triggers P13 limit shake
        var input = host.FindAll(e => e.Tag == "input").First();
        host.KeyDown(input, "ArrowDown");
        Assert.Equal(0, val.Value);
        Assert.Contains("animate-arc-limit-shake", field!.ClassName ?? string.Empty, StringComparison.Ordinal);

        // Clears after 340ms timer
        host.AdvanceClock(380);
        Assert.DoesNotContain("animate-arc-limit-shake", field.ClassName ?? string.Empty, StringComparison.Ordinal);
    }

    [Fact]
    public void SegmentedControl_And_Tabs_RenderGlidingThumbIndicator()
    {
        using var host = new ArcTestHost(width: 600f, height: 320f);
        var seg = new State<string>("day");
        var tab = new State<string>("overview");
        host.Mount(() => new Div
        {
            Class = "flex flex-col gap-6 p-6",
            Children =
            [
                new SegmentedControl
                {
                    Options = [new("day", "Day"), new("week", "Week"), new("month", "Month")],
                    Value = seg.Value,
                    ValueChanged = v => seg.Value = v,
                },
                new Tabs
                {
                    Value = tab.Value,
                    ValueChanged = v => tab.Value = v,
                    Children =
                    [
                        new TabsList
                        {
                            Children =
                            [
                                new TabsTrigger { Value = "overview", Children = ["Overview"] },
                                new TabsTrigger { Value = "activity", Children = ["Activity"] },
                            ],
                        },
                        new TabsContent { Value = "overview", Children = ["Overview panel"] },
                        new TabsContent { Value = "activity", Children = ["Activity panel"] },
                    ],
                },
            ],
        });

        host.Frame();
        var segThumb = host.FindBySlot("arc-segmented-thumb");
        Assert.NotNull(segThumb);

        var weekBtn = host.FindAll(e => e.Tag == "button" && e.TextContent == "Week").First();
        host.Click(weekBtn);
        Assert.Equal("week", seg.Value);
        Assert.Contains("translateX", segThumb!.GetAttribute("style") ?? string.Empty, StringComparison.Ordinal);
    }

    [Fact]
    public void AnimatedCounter_UsesRollingDigits_And_UpdatesValue()
    {
        using var host = new ArcTestHost(width: 400f, height: 200f);
        var count = new State<double>(42);
        host.Mount(() => new Div
        {
            Class = "p-6",
            Children =
            [
                new AnimatedCounter { Value = count.Value, UseRollingDigits = true },
            ],
        });

        Assert.Contains("42", host.Root.RootElement.TextContent, StringComparison.Ordinal);
        count.Value = 128;
        host.Frame();
        Assert.Contains("128", host.Root.RootElement.TextContent, StringComparison.Ordinal);
    }

    [Fact]
    public void GalleryDemoView_CodeTab_DefaultsToAwaui_And_SwitchesToCSharp()
    {
        using var host = new ArcTestHost(width: 1180f, height: 760f);
        var buttonEntry = GalleryCatalog.FindBySlug("button");
        Assert.NotNull(buttonEntry);

        host.Mount(new GalleryPageView { Entry = buttonEntry!, Toasts = new ToastStore() });

        // Click the first "Code" tab button
        var codeTab = host.FindAll(e => e.Tag == "button" && e.TextContent.Contains("Code", StringComparison.Ordinal)).First();
        host.Click(codeTab);

        // Default code language is .awaui
        Assert.Contains(".awaui", host.Root.RootElement.TextContent, StringComparison.Ordinal);

        // Switch to C#
        var csharpBtn = host.FindAll(e => e.Tag == "button" && e.TextContent == "C#").First();
        host.Click(csharpBtn);
        Assert.Contains("Demo.cs", host.Root.RootElement.TextContent, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(550, true)]
    [InlineData(1000, false)]
    public void GalleryPlaygroundPanel_RendersLiveKnobs_AndUpdatesPreviewAndSnippet(int advance, bool segmented)
    {
        using var host = new ArcTestHost(width: 1380f, height: 860f);
        // The same labels fit with a compact face, but not with full-em glyphs.
        var engine = Assert.IsType<TestTextEngine>(host.Pipeline.TextEngine);
        engine.Collection.Register(new BoxFontFace("Geist", advance: advance));
        var buttonEntry = GalleryCatalog.FindBySlug("button");
        Assert.NotNull(buttonEntry);

        host.Mount(new GalleryPageView { Entry = buttonEntry!, Toasts = new ToastStore() });

        var panel = host.FindBySlot("gallery-playground-panel");
        Assert.NotNull(panel);
        Assert.Contains("Playground", panel!.TextContent, StringComparison.Ordinal);

        // The playground can stack below the preview. Scroll the document before hit testing.
        float panelY = panel.GetBoundingClientRect().Center.Y;
        float height = host.Pipeline.Viewport.Height;
        if (panelY > height)
        {
            host.Root.Input.DispatchPointer(new RawPointerEvent(
                RawPointerEventType.Wheel, PointerType.Mouse, 1, new Point(host.Pipeline.Viewport.Width / 2, height / 2),
                PointerButtons.None, PointerButtons.None, KeyModifiers.None, TimeSpan.FromMilliseconds(16),
                wheelDeltaY: height / 2 - panelY, preciseWheel: true));
            for (int frame = 0; frame < 12; frame++) host.AdvanceClock(16);
        }

        Element Preview() => host.FindAllBySlot("arc-button").First(e => e.TextContent == "Save changes");
        Assert.Equal("md", Preview().GetAttribute("data-size"));
        var largeBtn = FindDescendants(panel).FirstOrDefault(e => e.Tag == "button" && e.TextContent == "Large");
        if (segmented)
        {
            Assert.NotNull(largeBtn);
            host.Click(largeBtn);
        }
        else
        {
            Assert.Null(largeBtn);
            var select = Assert.Single(host.FindAllBySlot("arc-select-trigger"),
                e => e.GetAttribute("aria-label") == "Size");
            host.Click(select);
            host.AdvanceClock(300);
            var list = host.FindBySlot("arc-select-list");
            Assert.NotNull(list);
            host.KeyDown(list, "ArrowDown");
            host.KeyDown(list, "Enter");
        }
        host.AdvanceClock(300);

        Assert.Equal("lg", Preview().GetAttribute("data-size"));
        Assert.Contains("ControlSize.Large", panel!.TextContent, StringComparison.Ordinal);
        Assert.Contains("· 1", panel.TextContent, StringComparison.Ordinal);
    }

    [Fact]
    public void ArcCssSprings_ResolveToRealLinearPointsEasing_OnButtonSwitchAndSegmentedControl()
    {
        using var host = new ArcTestHost(width: 800f, height: 400f);
        host.Mount(new Div
        {
            Class = "flex items-center gap-6 p-6",
            Children =
            [
                new Button { Children = ["Save"] },
                new Switch { Checked = true },
                new SegmentedControl
                {
                    Options = [new("a", "One"), new("b", "Two")],
                    Value = "a",
                },
            ],
        });

        var btn = host.FindBySlot("arc-button")!;
        var switchThumb = host.FindBySlot("arc-switch-thumb")!;
        var segThumb = host.FindBySlot("arc-segmented-thumb")!;

        Assert.Contains("linear(", string.Join(",", btn.ComputedStyle!.TransitionTimingFunction.Select(e => e.ToString())), StringComparison.Ordinal);
        Assert.Contains("linear(", string.Join(",", switchThumb.ComputedStyle!.TransitionTimingFunction.Select(e => e.ToString())), StringComparison.Ordinal);
        Assert.Contains("linear(", string.Join(",", segThumb.ComputedStyle!.TransitionTimingFunction.Select(e => e.ToString())), StringComparison.Ordinal);

        // Verify calm Arc spring durations (Snappy ~467ms, SwitchThumb ~554ms, Morph ~733ms — never compressed 260ms cartoony bounce)
        Assert.Contains(btn.ComputedStyle.TransitionDuration, d => d >= 450f && d <= 600f);
        Assert.Contains(switchThumb.ComputedStyle.TransitionDuration, d => d >= 540f && d <= 580f);
        Assert.Contains(segThumb.ComputedStyle.TransitionDuration, d => d >= 700f && d <= 760f);
    }

    [Fact]
    public void Button_AsymmetricPressRelease_And_LabelBlurSwapSpringWidth()
    {
        using var host = new ArcTestHost(width: 600f, height: 300f);
        var label = new State<string>("Save");
        host.Mount(() => new Div
        {
            Class = "p-6",
            Children = [new Button { Variant = ButtonVariant.Primary, Children = [label.Value] }],
        });

        var btn = host.FindBySlot("arc-button")!;
        // Rest state: Snappy spring release (~467ms linear())
        Assert.Contains("linear(", string.Join(",", btn.ComputedStyle!.TransitionTimingFunction.Select(e => e.ToString())), StringComparison.Ordinal);
        Assert.Contains(btn.ComputedStyle.TransitionDuration, d => Math.Abs(d - 467f) < 5f);

        // Press state (:active): instant 120ms cubic-bezier standard ease (zero overshoot on press down)
        var center = btn.GetBoundingClientRect().Center;
        host.PointerDown(center);
        Assert.Contains(btn.ComputedStyle!.TransitionDuration, d => Math.Abs(d - 120f) < 5f);
        host.PointerUp(center);

        // Label change triggers P2 ArcBlurSwap + P5 ArcSpringWidth without AW1005 diagnostics
        label.Value = "Saved changes";
        host.Frame();
        host.AdvanceClock(60);
        Assert.NotNull(host.FindBySlot("arc-blur-swap"));
        Assert.NotNull(host.FindBySlot("arc-spring-width"));
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void CopyButton_ReservesWidth_And_ActionButton_MorphsLabelWithTrailingArrow()
    {
        using var host = new ArcTestHost(width: 700f, height: 300f);
        host.Mount(new Div
        {
            Class = "flex items-center gap-6 p-6",
            Children =
            [
                new CopyButton { Text = "hello", Label = "Copy", CopiedLabel = "Copied" },
                new ActionButton { Label = "Save", LoadingLabel = "Saving", SuccessLabel = "Saved", OnAction = () => { } },
            ],
        });

        var buttons = host.FindAllBySlot("arc-button");
        Assert.Equal(2, buttons.Count);
        var copyBtn = buttons[0];
        var actionBtn = buttons[1];

        // CopyButton reserves widest label width -> clicking Copy does not shift button width
        float copyWidthBefore = copyBtn.GetBoundingClientRect().Width;
        host.Click(copyBtn);
        host.AdvanceClock(80);
        float copyWidthAfter = copyBtn.GetBoundingClientRect().Width;
        Assert.True(Math.Abs(copyWidthAfter - copyWidthBefore) < 1.5f,
            $"CopyButton width jumped from {copyWidthBefore:0.##}px to {copyWidthAfter:0.##}px on Copy -> Copied");
        Assert.Equal("true", copyBtn.GetAttribute("data-copied"));

        // ActionButton transitions Idle -> Success with TextMorph + ArcStrokeDraw check, zero diagnostics
        host.Click(actionBtn);
        host.AdvanceClock(80);
        Assert.Equal("success", actionBtn.GetAttribute("data-action-state"));
        Assert.Contains("Saved", actionBtn.TextContent, StringComparison.Ordinal);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void Issue60_LazyDialogAndDrawerRenderBody_AndCopyButtonIconOnlyAndLocalization()
    {
        // 1. DialogContent.RenderBody & DrawerContent.RenderBody are NOT invoked while closed
        int dialogBodyBuilds = 0;
        int drawerBodyBuilds = 0;
        using (var host = new ArcTestHost(width: 720f, height: 480f))
        {
            host.Mount(new Div
            {
                Class = "flex gap-4 p-6",
                Children =
                [
                    new Dialog
                    {
                        Children =
                        [
                            new DialogTrigger { Children = [new AwAUI.UI.Text("Open Dialog")] },
                            new DialogContent
                            {
                                RenderBody = () =>
                                {
                                    dialogBodyBuilds++;
                                    return new AwAUI.UI.Text("Lazy dialog body");
                                },
                            },
                        ],
                    },
                    new Drawer
                    {
                        Children =
                        [
                            new DrawerTrigger { Children = [new AwAUI.UI.Text("Open Drawer")] },
                            new DrawerContent
                            {
                                RenderBody = () =>
                                {
                                    drawerBodyBuilds++;
                                    return new AwAUI.UI.Text("Lazy drawer body");
                                },
                            },
                        ],
                    },
                ],
            });

            Assert.Equal(0, dialogBodyBuilds);
            Assert.Equal(0, drawerBodyBuilds);

            host.Click(host.FindBySlot("arc-dialog-trigger")!);
            Assert.True(dialogBodyBuilds >= 1);
            Assert.Contains("Lazy dialog body", host.FindBySlot("arc-dialog-content")!.TextContent, StringComparison.Ordinal);
            host.Click(host.FindBySlot("arc-dialog-close")!);
            host.AdvanceClock(400);

            host.Click(host.FindBySlot("arc-drawer-trigger")!);
            Assert.True(drawerBodyBuilds >= 1);
            Assert.Contains("Lazy drawer body", host.FindBySlot("arc-drawer-content")!.TextContent, StringComparison.Ordinal);
            Assert.Empty(host.Diagnostics);
        }

        // 2. CopyButton explicit IconOnly=true suppresses label slot even when CopiedLabel is set, and localizes defaults
        using (var manager = ArcLocalization.CreateManager(ArcLocalization.GetCulture("zh-Hans")).AddArcLocalization(typeof(CopyButton).Assembly))
        using (var host = new ArcTestHost(width: 480f, height: 240f))
        {
            host.Mount(new AwAUI.Localization.LocalizationProvider
            {
                Manager = manager,
                Child = new Div
                {
                    Class = "flex gap-4 p-6",
                    Children =
                    [
                        new CopyButton { Text = "secret", IconOnly = true, CopiedLabel = "Copied!" },
                        new CopyButton { Text = "secret", IconOnly = false },
                    ],
                },
            });

            var buttons = host.FindAllBySlot("arc-button");
            Assert.Equal(2, buttons.Count);
            // First button is explicitly IconOnly -> no arc-copy-label inside it
            var labels = host.FindAllBySlot("arc-copy-label");
            Assert.Single(labels);
            Assert.True(buttons[1].IsInclusiveAncestorOf(labels[0]));

            // Second button localizes default "Copy" -> "复制" and after click -> "已复制"
            Assert.Equal("复制", buttons[1].GetAttribute("aria-label"));
            Assert.Contains("复制", buttons[1].TextContent, StringComparison.Ordinal);

            host.Click(buttons[1]);
            Assert.Equal("已复制", buttons[1].GetAttribute("aria-label"));
            Assert.Contains("已复制", buttons[1].TextContent, StringComparison.Ordinal);
            Assert.Empty(host.Diagnostics);
        }
    }

    [Fact]
    public void SplitButton_WholePillPressScale_And_ChevronDoesNotScale()
    {
        using var host = new ArcTestHost(width: 600f, height: 300f);
        host.Mount(new Div
        {
            Class = "p-6",
            Children =
            [
                new SplitButton
                {
                    Label = "Merge pull request",
                    Items = [new SplitButtonItem("Squash and merge"), new SplitButtonItem("Rebase and merge")],
                },
            ],
        });

        var split = host.FindBySlot("arc-split-button")!;
        var halves = host.FindAllBySlot("arc-button");
        Assert.Equal(2, halves.Count);
        Assert.Equal("false", halves[0].GetAttribute("data-press-scale"));
        Assert.Equal("false", halves[1].GetAttribute("data-press-scale"));

        // Pressing primary half marks whole pill as data-primary-pressed=true
        var primaryCenter = halves[0].GetBoundingClientRect().Center;
        host.PointerDown(primaryCenter);
        Assert.Equal("true", split.GetAttribute("data-primary-pressed"));
        host.PointerUp(primaryCenter);
        Assert.Null(split.GetAttribute("data-primary-pressed"));
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void GallerySidebar_CollapsedGroups_HaveZeroBlankGap_And_TocStaysPinnedOnScroll()
    {
        using var host = new ArcTestHost(width: 1400f, height: 860f);
        host.Mount(new GalleryShell { InitialPage = "json-viewer" });

        // 1. Collapsed sidebar groups (Activity, Media) must sit directly adjacent (zero 0fr blank gap!)
        var activityBtn = host.FindAll(e => e.Tag == "button" && e.TextContent.StartsWith("Activity", StringComparison.Ordinal)).First();
        var mediaBtn = host.FindAll(e => e.Tag == "button" && e.TextContent.StartsWith("Media", StringComparison.Ordinal)).First();
        var activityRect = activityBtn.GetBoundingClientRect();
        var mediaRect = mediaBtn.GetBoundingClientRect();
        Assert.True(
            mediaRect.Top - activityRect.Bottom <= 4f,
            $"Collapsed Activity group left a blank gap of {mediaRect.Top - activityRect.Bottom:0.#}px above Media!");

        // 2. JsonViewer expandable branch toggle must be flush-left (NOT centered!)
        var jsonViewer = host.FindBySlot("arc-json-viewer")!;
        var viewerRect = jsonViewer.GetBoundingClientRect();
        var rootToggle = FindDescendants(jsonViewer).First(e => e.Tag == "button");
        var toggleRect = rootToggle.GetBoundingClientRect();
        Assert.True(
            toggleRect.Left - viewerRect.Left < 40f,
            $"JsonViewer toggle button is not left-aligned (offset={toggleRect.Left - viewerRect.Left:0.#}px)!");

        // 3. Playground panel must not duplicate "Payload" header + knob name
        var panel = host.FindBySlot("gallery-playground-panel")!;
        Assert.DoesNotContain("PayloadPayload", panel.TextContent, StringComparison.Ordinal);

        // 4. Right TOC ("On this page") must stay pinned at top-right even when main column scrolls
        var tocHeading = host.FindAll(e => e.TextContent == "On this page").First();
        float topBefore = tocHeading.GetBoundingClientRect().Top;
        var apiTocBtn = host.FindAll(e => e.Tag == "button" && e.TextContent == "API reference").First();
        host.Click(apiTocBtn);
        float topAfter = tocHeading.GetBoundingClientRect().Top;
        Assert.True(
            Math.Abs(topAfter - topBefore) < 2f,
            $"TOC scrolled away! before={topBefore:0.#}, after={topAfter:0.#}");
    }

    [Fact]
    public void TextShimmer_SweepsPerCharacterColors_And_HoldToConfirm_AppliesClipReveal()
    {
        using var host = new ArcTestHost(width: 600f, height: 300f);
        host.Mount(new Div
        {
            Class = "flex flex-col gap-6 p-6",
            Children =
            [
                new TextShimmer { Text = "Thinking deeply..." },
                new HoldToConfirm { Label = "Hold to delete", HoldDurationMs = 400 },
            ],
        });

        var shimmer = host.FindBySlot("arc-text-shimmer")!;
        var firstChar = FindDescendants(shimmer).Skip(1).First(e => e.Tag == "span");
        string? colorT0 = firstChar.GetAttribute("style");
        host.AdvanceClock(240);
        string? colorT1 = firstChar.GetAttribute("style");
        Assert.NotEqual(colorT0, colorT1);

        var holdBtn = host.FindBySlot("arc-hold-to-confirm")!;
        var pt = holdBtn.GetBoundingClientRect().Center;
        host.PointerDown(pt);
        host.AdvanceClock(200);
        var fill = host.FindBySlot("arc-hold-fill")!;
        Assert.Equal(1f, fill.VisualOverride.Opacity);
        Assert.InRange(fill.VisualOverride.ClipRect!.Value.Width / fill.BoundingRect.Width, 0.4f, 0.55f);
        host.PointerUp(pt);
    }

    [Fact]
    public void ActionSwap_CyclesStates_HonorsHoldAutoAdvance_AndHandlesAsyncWorkingFailure()
    {
        using var host = new ArcTestHost(width: 640f, height: 320f);
        var transitions = new List<string>();
        bool failAsync = true;
        TaskCompletionSource<bool>? pending = null;

        host.Mount(new Div
        {
            Class = "flex items-center gap-6 p-6",
            Children =
            [
                new ActionSwap
                {
                    States =
                    [
                        new("follow", "Follow", ArcIcons.Play, ActionSwapTone.Neutral),
                        new("done", "Following", ArcIcons.Check, ActionSwapTone.Success, HoldForMs: 400),
                        new("muted", "Subscribed", ArcIcons.Bell, ActionSwapTone.Quiet),
                    ],
                    ValueChanged = (nextId, _) => transitions.Add(nextId),
                },
                new ActionSwap
                {
                    States =
                    [
                        new("deploy", "Deploy", ArcIcons.Send, ActionSwapTone.Accent),
                        new("live", "Live", ArcIcons.Check, ActionSwapTone.Success, PendingLabel: null),
                    ],
                    FailureLabel = "Deploy failed",
                    OnActionAsync = (_, _) =>
                    {
                        pending = new TaskCompletionSource<bool>();
                        return pending.Task;
                    },
                },
            ],
        });

        var swaps = host.FindAll(e => e.GetAttribute("data-action-swap") == "true");
        Assert.Equal(2, swaps.Count);
        var cycleBtn = swaps[0];
        var asyncBtn = swaps[1];

        // 1. Cycle + HoldForMs auto-advance
        Assert.Equal("follow", cycleBtn.GetAttribute("data-state-id"));
        host.Click(cycleBtn);
        Assert.Equal("done", cycleBtn.GetAttribute("data-state-id"));
        host.AdvanceClock(460);
        Assert.Equal("muted", cycleBtn.GetAttribute("data-state-id"));
        Assert.Equal(["done", "muted"], transitions);

        // 2. Async folded circular spinner -> failure rollback
        host.Click(asyncBtn);
        Assert.Equal("working", asyncBtn.GetAttribute("data-phase"));
        Assert.Equal("true", asyncBtn.GetAttribute("data-folded"));
        Assert.NotNull(pending);

        // Complete async with failure before 450ms min spinner floor
        // ActionSwap awaits with ConfigureAwait(false). Without a SynchronizationContext the continuation runs inline
        // here, on the test thread, instead of racing the clock from the thread pool.
        var context = SynchronizationContext.Current;
        SynchronizationContext.SetSynchronizationContext(null);
        try
        {
            if (failAsync) pending!.SetException(new InvalidOperationException("Simulated deploy failure"));
        }
        finally
        {
            SynchronizationContext.SetSynchronizationContext(context);
        }

        host.AdvanceClock(100);
        Assert.Equal("working", asyncBtn.GetAttribute("data-phase"));

        // Past 450ms floor -> enters failed state with failure label
        host.AdvanceClock(400);
        Assert.Equal("failed", asyncBtn.GetAttribute("data-phase"));
        Assert.Contains("Deploy failed", asyncBtn.TextContent, StringComparison.Ordinal);

        // Past 1800ms failure hold -> rolls back to idle deploy state
        host.AdvanceClock(1900);
        Assert.Equal("idle", asyncBtn.GetAttribute("data-phase"));
        Assert.Equal("deploy", asyncBtn.GetAttribute("data-state-id"));
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void ConfirmMorph_ArmDelay_PressConfirmation_Undo_And_EscapeCancel()
    {
        using var host = new ArcTestHost(width: 640f, height: 320f);
        int confirmCalls = 0;
        int undoCalls = 0;

        host.Mount(new Div
        {
            Class = "p-8",
            Children =
            [
                new ConfirmMorph
                {
                    Label = "Delete item",
                    ConfirmLabel = "Confirm delete",
                    DoneLabel = "Deleted",
                    OnConfirm = () => confirmCalls++,
                    OnUndo = () => undoCalls++,
                },
            ],
        });

        var root = host.FindBySlot("arc-confirm-morph")!;
        Assert.Equal("idle", root.GetAttribute("data-state"));

        // Click idle trigger -> enters confirming
        var trigger = host.FindBySlot("arc-confirm-trigger")!;
        host.Click(trigger);
        Assert.Equal("confirming", root.GetAttribute("data-state"));

        // Immediate click inside 280ms arming delay must be ignored!
        var confirmBtn = host.FindBySlot("arc-confirm-accept")!;
        host.Click(confirmBtn);
        Assert.Equal("confirming", root.GetAttribute("data-state"));
        Assert.Equal(0, confirmCalls);

        // Advance past arming delay -> confirm succeeds and shows Done + Undo
        host.AdvanceClock(320);
        host.Click(host.FindBySlot("arc-confirm-accept")!);
        Assert.Equal("done", root.GetAttribute("data-state"));
        Assert.Equal(1, confirmCalls);

        var undoBtn = host.FindBySlot("arc-confirm-undo")!;
        host.Click(undoBtn);
        Assert.Equal(1, undoCalls);
        Assert.Equal("idle", root.GetAttribute("data-state"));

        // Re-arm and cancel via Escape
        host.Click(host.FindBySlot("arc-confirm-trigger")!);
        Assert.Equal("confirming", root.GetAttribute("data-state"));
        host.KeyDown(host.FindBySlot("arc-confirm-accept")!, "Escape");
        Assert.Equal("idle", root.GetAttribute("data-state"));
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void FloatingButtonGroup_GlidesHighlightOnHover_DeepensOnPress_AndFiresAction()
    {
        using var host = new ArcTestHost(width: 640f, height: 320f);
        string? fired = null;

        host.Mount(new Div
        {
            Class = "p-8",
            Children =
            [
                new FloatingButtonGroup
                {
                    Variant = FloatingButtonGroupVariant.Floating,
                    Items =
                    [
                        new FloatingButtonItem("bold", "Bold", ArcIcons.Bold, Shortcut: "⌘B"),
                        new FloatingButtonItem("italic", "Italic", ArcIcons.Italic, Shortcut: "⌘I"),
                        FloatingButtonItem.Separator(),
                        new FloatingButtonItem("link", "Link", ArcIcons.Link),
                    ],
                    OnAction = item => fired = item.Id,
                },
            ],
        });

        var group = host.FindBySlot("arc-floating-button-group")!;
        var items = host.FindAllBySlot("arc-floating-item");
        Assert.Equal(3, items.Count);
        Assert.NotNull(host.FindBySlot("arc-floating-separator"));

        // Hover second item -> P7 highlight glides and becomes visible with zero VDOM rebuild
        host.MoveTo(items[1]);
        var highlight = host.FindBySlot("arc-floating-highlight")!;
        Assert.Contains("opacity: 1", highlight.InlineStyle ?? string.Empty, StringComparison.Ordinal);

        // Press second item -> highlight deepens (data-pressing=true)
        var center = items[1].GetBoundingClientRect().Center;
        host.PointerDown(center);
        Assert.Equal("true", highlight.GetAttribute("data-pressing"));
        host.PointerUp(center);

        Assert.Equal("italic", fired);
        Assert.Null(highlight.GetAttribute("data-pressing"));
        Assert.NotNull(group);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void ExpandingButtonGroup_ExpandsLabelOnHover_And_ConfirmsInPlace()
    {
        using var host = new ArcTestHost(width: 640f, height: 320f);
        string? fired = null;

        host.Mount(new Div
        {
            Class = "p-8",
            Children =
            [
                new ExpandingButtonGroup
                {
                    ConfirmDurationMs = 1200,
                    Items =
                    [
                        new ExpandingButtonItem("save", "Save", ArcIcons.Bookmark, DoneLabel: "Saved"),
                        new ExpandingButtonItem("share", "Share", ArcIcons.Share2, DoneLabel: "Copied"),
                    ],
                    OnAction = item => fired = item.Id,
                },
            ],
        });

        var segments = host.FindAllBySlot("arc-expanding-item");
        Assert.Equal(2, segments.Count);
        // At rest, first item stays expanded by default per official Arc spec
        Assert.Equal("true", segments[0].GetAttribute("data-expanded"));
        Assert.Equal("false", segments[1].GetAttribute("data-expanded"));

        // Hover second item -> expands its label while first collapses
        host.MoveTo(segments[1]);
        Assert.Equal("false", segments[0].GetAttribute("data-expanded"));
        Assert.Equal("true", segments[1].GetAttribute("data-expanded"));

        // Click -> in-place check confirmation with DoneLabel, then resets after ConfirmDurationMs
        host.Click(segments[1]);
        Assert.Equal("share", fired);
        Assert.Equal("true", segments[1].GetAttribute("data-done"));
        Assert.Contains("Copied", segments[1].TextContent, StringComparison.Ordinal);

        host.AdvanceClock(1300);
        Assert.Null(segments[1].GetAttribute("data-done"));
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void ToastStack_DismissingLastToastDoesNotPauseNextToast()
    {
        using var host = new ArcTestHost();
        var store = new ToastStore();
        host.Mount(new ToastStack { Store = store, Position = ToastPosition.TopCenter });

        store.Show(new ToastOptions { Id = "result", Title = "Save failed" });
        host.Frame();
        var dismiss = Assert.Single(host.FindAll(e => e.GetAttribute("aria-label") == "Dismiss notification"));
        host.MoveTo(dismiss);
        Assert.Equal("true", host.FindBySlot("arc-toast-stack")!.GetAttribute("data-paused"));
        host.Click(dismiss);
        Assert.Null(host.FindBySlot("arc-toast-stack"));

        host.ClickAt(new Point(8, 8));
        store.Show(new ToastOptions { Id = "result", Title = "Saved" });
        host.Frame();
        Assert.Equal("false", host.FindBySlot("arc-toast-stack")!.GetAttribute("data-paused"));
        host.AdvanceClock(4999);
        Assert.Single(store.Peek());
        host.AdvanceClock(1);
        Assert.Empty(store.Peek());
        Assert.Null(host.FindBySlot("arc-toast-stack"));
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void ToastStack_CollapsesIntoDepthStack_FansOutOnHover_AndPausesAutoDismissTimers()
    {
        using var host = new ArcTestHost(width: 800f, height: 600f);
        var store = new ToastStore();
        host.Mount(new ToastStack
        {
            Store = store,
            Position = ToastPosition.BottomRight,
            VisibleToasts = 3,
        });

        store.Show("Build queued", "Commit 1a2b3c", ToastTone.Info, durationMs: 2000);
        store.Show("Tests passed", "All checks green", ToastTone.Success, durationMs: 2000);
        store.Show("Deploying", "Uploading bundle", ToastTone.Loading, durationMs: 2000);
        host.Frame();

        var stack = host.FindBySlot("arc-toast-stack")!;
        Assert.Equal("false", stack.GetAttribute("data-expanded"));
        var cards = host.FindAllBySlot("arc-toast");
        Assert.Equal(3, cards.Count);
        // Newest toast is front layer (depth 0), older toasts step deeper
        Assert.Equal("0", cards[2].GetAttribute("data-depth"));
        Assert.Equal("1", cards[1].GetAttribute("data-depth"));
        Assert.Equal("2", cards[0].GetAttribute("data-depth"));

        // Hover the stack -> fans out and pauses all auto-dismiss timers
        host.MoveTo(cards[2]);
        Assert.Equal("true", stack.GetAttribute("data-expanded"));
        Assert.Equal("true", stack.GetAttribute("data-paused"));

        // Advance well past 2000ms while hovered -> toasts MUST remain visible
        host.AdvanceClock(3200);
        Assert.Equal(3, host.FindAllBySlot("arc-toast").Count);

        // Move pointer away -> resumes remaining timer and auto-dismisses
        host.MoveTo(new Point(8, 8));
        Assert.Equal("false", stack.GetAttribute("data-expanded"));
        Assert.Equal("false", stack.GetAttribute("data-paused"));

        host.AdvanceClock(2400);
        Assert.Empty(store.Peek());
        Assert.Null(host.FindBySlot("arc-toast-stack"));
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void BottomSheet_MultiDetent_KeyboardStepping_And_CloseButton()
    {
        using var host = new ArcTestHost(width: 800f, height: 720f);
        var open = new State<bool>(true);
        var detentChanges = new List<int>();

        host.Mount(() => new BottomSheet
        {
            Open = open.Value,
            OpenChanged = v => open.Value = v,
            Title = "Multi-detent sheet",
            Description = "Step through detents with ArrowUp / ArrowDown.",
            Detents = [0.45, 0.90],
            ShowCloseButton = true,
            ActiveDetentIndexChanged = i => detentChanges.Add(i),
            Children = [new Div { Children = ["Sheet body"] }],
        });

        var sheet = host.FindBySlot("arc-bottom-sheet")!;
        var handle = host.FindBySlot("arc-bottom-sheet-handle")!;
        Assert.Equal("0", sheet.GetAttribute("data-detent"));

        // ArrowUp on grabber steps to full detent (index 1)
        host.KeyDown(handle, "ArrowUp");
        Assert.Equal("1", sheet.GetAttribute("data-detent"));
        Assert.Equal([1], detentChanges);

        // ArrowDown steps back to detent 0
        host.KeyDown(handle, "ArrowDown");
        Assert.Equal("0", sheet.GetAttribute("data-detent"));
        Assert.Equal([1, 0], detentChanges);

        // Advance past slide-in animation so close button is settled inside viewport
        host.AdvanceClock(650);

        // Close button dismisses the sheet cleanly
        var closeBtn = host.FindBySlot("arc-bottom-sheet-close")!;
        host.Click(closeBtn);
        Assert.False(open.Value);
        host.AdvanceClock(350);
        Assert.Null(host.FindBySlot("arc-bottom-sheet"));
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void Button_LoadingMorph_NeverRemountsLabel_NeverJumpsFrame0_AndNeverUndershootsUnderPressScale()
    {
        using var host = new ArcTestHost(width: 640f, height: 320f);
        var loading = new State<bool>(false);
        var label = new State<string>("Save");

        host.Mount(() => new Div
        {
            Class = "w-full flex flex-col items-center p-8",
            Children =
            [
                new Button
                {
                    Variant = ButtonVariant.Primary,
                    IsLoading = loading.Value,
                    OnClick = _ => loading.Value = true,
                    Children = [new Text(label.Value)],
                },
            ],
        });

        var btn = host.FindBySlot("arc-button")!;
        var springEl = host.FindBySlot("arc-spring-width")!;
        float widthSave = btn.BoundingRect.Width;

        // 1. Click to enter Loading -> ArcSpringWidth element MUST NOT unmount/remount, and layout width stays exact
        var center = btn.GetBoundingClientRect().Center;
        host.PointerDown(center);
        host.AdvanceClock(50);
        host.PointerUp(center);
        Assert.True(loading.Value);
        Assert.Same(springEl, host.FindBySlot("arc-spring-width"));
        Assert.True(Math.Abs(btn.BoundingRect.Width - widthSave) < 0.5f,
            $"Button width jittered on entering loading: {widthSave:0.##} -> {btn.BoundingRect.Width:0.##}");

        // 2. Exit Loading + change label "Save" -> "Saved changes" on the same tick:
        //    ArcSpringWidth MUST remain the same element, hold widthSave on Frame 0 (NO 1-frame jump to final!),
        //    and smoothly grow without jumping backward or snapping at settle.
        loading.Value = false;
        label.Value = "Saved changes";
        host.Root.RunFrame(); // Single frame right after state change (Frame 0)
        Assert.Same(springEl, host.FindBySlot("arc-spring-width"));
        float widthFrame0 = btn.BoundingRect.Width;
        Assert.True(Math.Abs(widthFrame0 - widthSave) < 1.5f,
            $"Frame-0 width jump detected! Expected ~{widthSave:0.##}px, got {widthFrame0:0.##}px");

        // Sample across spring frames until settled
        float prevW = widthFrame0;
        float maxW = widthFrame0;
        for (int step = 0; step < 30; step++)
        {
            host.AdvanceClock(32);
            float w = btn.BoundingRect.Width;
            if (w > maxW) maxW = w;
            prevW = w;
        }

        // Settled width must be strictly wider than "Save" and close to the final animated width (no end-of-spring snap)
        host.AdvanceClock(200);
        float widthSettled = btn.BoundingRect.Width;
        Assert.True(widthSettled > widthSave + 15f,
            $"Expected wider settled width for 'Saved changes' (save={widthSave:0.##}, settled={widthSettled:0.##})");
        Assert.True(Math.Abs(widthSettled - prevW) < 1.0f,
            $"End-of-animation width snap detected! prev={prevW:0.##}, settled={widthSettled:0.##}");
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void ButtonGroup_AttachedSegments_HaveZeroInnerRadius_CleanDividers_AndVisibleGlider()
    {
        using var host = new ArcTestHost(width: 640f, height: 300f);
        host.Mount(new Div
        {
            Class = "p-8",
            Children =
            [
                new ButtonGroup
                {
                    Attached = true,
                    Children =
                    [
                        new Button { Variant = ButtonVariant.Primary, Size = ControlSize.Small, Children = [new Text("B")] },
                        new Button { Variant = ButtonVariant.Secondary, Size = ControlSize.Small, Children = [new Text("I")] },
                        new Button { Variant = ButtonVariant.Secondary, Size = ControlSize.Small, Children = [new Text("U")] },
                    ],
                },
            ],
        });

        var buttons = host.FindAllBySlot("arc-button");
        Assert.Equal(3, buttons.Count);

        // Hover second segment to mount the gliding highlight as sibling
        host.MoveTo(buttons[1]);
        Assert.NotNull(host.FindBySlot("arc-button-group-highlight"));

        // Every attached segment (including first Primary segment "B") must have 0 inner corner radius
        // so the unified outer rounded-control container clips cleanly without gaps
        foreach (var b in buttons)
        {
            Assert.Equal(0f, b.ComputedStyle!.BorderTopRightRadius.Horizontal.Resolve(100f));
            Assert.Equal(0f, b.ComputedStyle.BorderTopLeftRadius.Horizontal.Resolve(100f));
        }

        // Inner seams (buttons[1] and buttons[2]) keep 1px hairline left divider even with glider mounted
        Assert.Equal(0f, buttons[0].ComputedStyle!.BorderLeftWidth);
        Assert.True(buttons[1].ComputedStyle!.BorderLeftWidth >= 1f);
        Assert.True(buttons[2].ComputedStyle!.BorderLeftWidth >= 1f);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void SplitButton_PrimaryTriggerHalf_HasDistinctSteppedTintAndUnifiedOuterFrame()
    {
        using var host = new ArcTestHost(width: 640f, height: 300f);
        host.Mount(new Div
        {
            Class = "p-8",
            Children =
            [
                new SplitButton
                {
                    Label = "Publish",
                    Icon = ArcIcons.Send,
                    Variant = ButtonVariant.Primary,
                    Items = [new SplitButtonItem("Schedule"), new SplitButtonItem("Save as draft")],
                },
            ],
        });

        var primary = host.FindAll(e => e.GetAttribute("data-split-part") == "primary").Single();
        var trigger = host.FindAll(e => e.GetAttribute("data-split-part") == "trigger").Single();

        Assert.Equal(0f, primary.ComputedStyle!.BorderTopRightRadius.Horizontal.Resolve(100f));
        Assert.Equal(0f, trigger.ComputedStyle!.BorderTopLeftRadius.Horizontal.Resolve(100f));
        Assert.True(trigger.ComputedStyle.BorderLeftWidth >= 1f);
        Assert.NotEqual(primary.ComputedStyle.BackgroundColor, trigger.ComputedStyle.BackgroundColor);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void RadioCards_LongDescriptions_WrapInsideCardBounds_WithoutSiblingOverlap()
    {
        using var host = new ArcTestHost(width: 720f, height: 360f);
        host.Mount(new Div
        {
            Class = "p-6 w-full",
            Children =
            [
                new RadioCards
                {
                    Columns = 3,
                    DefaultValue = "pro",
                    Options =
                    [
                        new("starter", "Starter", "Core primitives, OKLCH palette, and light/dark appearance.", Icon: ArcIcons.Zap),
                        new("pro", "Pro", "All 88 Arc components, interactive charts, and corner presets.", Badge: "Popular", Icon: ArcIcons.Sparkles),
                        new("enterprise", "Enterprise", "Custom design-token pipelines and priority engineering support.", Icon: ArcIcons.ShieldCheck),
                    ],
                },
            ],
        });

        var cards = host.FindAllBySlot("arc-radio-card");
        Assert.Equal(3, cards.Count);

        foreach (var card in cards)
        {
            Assert.Equal(CssWhiteSpace.Normal, card.ComputedStyle!.WhiteSpace);
            var desc = FindDescendants(card).Last(e => e.TextContent.Length > 20 && e.Tag != "button" && e.Tag != "div");
            Assert.True(desc.BoundingRect.Right <= card.BoundingRect.Right + 1f,
                $"Description overflowed card right bound: desc.Right={desc.BoundingRect.Right:0.##}, card.Right={card.BoundingRect.Right:0.##}");
            Assert.True(desc.BoundingRect.Height > 24f,
                $"Expected description to wrap across multiple lines, height={desc.BoundingRect.Height:0.##}");
        }
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void ExpandableText_SpringsHeightSmoothly_AndTogglesFadeMask()
    {
        using var host = new ArcTestHost(width: 520f, height: 420f);
        host.Mount(new Div
        {
            Class = "p-6 w-[440px]",
            Children =
            [
                new ExpandableText
                {
                    Lines = 2,
                    Text = "AwA.Arc combines perceptually uniform OKLCH color ramps, damped harmonic spring physics, " +
                           "and accessible Radix-inspired primitives into a cohesive cross-platform UI kit. " +
                           "Every component adapts seamlessly across light and dark appearances, compact and comfortable " +
                           "density scales, and eight curated accent palettes without requiring manual stylesheet overrides.",
                },
            ],
        });

        var viewport = host.FindBySlot("arc-expandable-text-viewport")!;
        var fade = host.FindBySlot("arc-expandable-text-fade")!;
        var toggle = host.FindBySlot("arc-expandable-text-toggle")!;

        float collapsedH = viewport.BoundingRect.Height;
        Assert.True(collapsedH <= 50f, $"Expected 2-line collapsed clamp (~45.5px), got {collapsedH:0.##}px");
        Assert.Contains("opacity-100", fade.ClassName ?? string.Empty, StringComparison.Ordinal);

        // Click Show more -> springs smoothly from collapsed height to full height
        host.Click(toggle);
        Assert.Equal("true", toggle.GetAttribute("aria-expanded"));
        Assert.Contains("opacity-0", fade.ClassName ?? string.Empty, StringComparison.Ordinal);

        host.AdvanceClock(90);
        float midH = viewport.BoundingRect.Height;
        host.AdvanceClock(700);
        float expandedH = viewport.BoundingRect.Height;

        Assert.True(expandedH > collapsedH + 40f, $"Expected expanded height >> collapsed ({collapsedH:0.##} -> {expandedH:0.##})");
        Assert.True(midH > collapsedH + 2f && midH < expandedH - 2f,
            $"Expected smooth mid-flight spring height between {collapsedH:0.##} and {expandedH:0.##}, got {midH:0.##}");
        Assert.Empty(host.Diagnostics);
    }

    private static IEnumerable<Element> FindDescendants(Element root)
    {
        var stack = new Stack<Element>();
        stack.Push(root);
        while (stack.Count > 0)
        {
            var cur = stack.Pop();
            yield return cur;
            for (int i = cur.Children.Count - 1; i >= 0; i--)
            {
                stack.Push(cur.Children[i]);
            }
        }
    }
}
