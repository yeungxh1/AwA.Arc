using System;
using System.Collections.Generic;
using System.Linq;
using AwAUI;
using AwAUI.Platform;
using AwAUI.UI;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Tests;

/// <summary>
/// Headless interaction, state, keyboard, and software-rendering verification for all Wave 1 Track 2
/// parity components across Tables, Editors, Progress, Sliders, Layout, Content, Cards, Expand,
/// Gestures, Media, Menus, Messages, Navigation, Overlays, TextEffects, and Illustrations.
/// </summary>
[Collection("ArcTheme")]
public sealed class ParityTrack2Tests
{
    private static void AssertRendersPixels(ArcTestHost host, int minPixels = 200)
    {
        using var bmp = host.RenderBitmap();
        int nonWhite = ArcTestHost.CountNonColorPixels(bmp, Color.White);
        Assert.True(nonWhite >= minPixels, $"Expected at least {minPixels} rendered pixels, got {nonWhite}.");
    }

    // =========================================================================
    // Tables (5 + FilterMenu)
    // =========================================================================

    [Fact]
    public void TreeTable_ExpandsCollapses_Sorts_And_SelectsRows()
    {
        using var host = new ArcTestHost(width: 720f, height: 480f);
        IReadOnlyList<string>? selected = null;
        string? sortedKey = null;
        TreeTableSortDirection sortedDir = TreeTableSortDirection.None;

        host.Mount(new TreeTable
        {
            Selectable = true,
            Columns =
            [
                new("name", "Name", Sortable: true),
                new("loc", "LOC", AlignRight: true, Sortable: true),
            ],
            Rows =
            [
                new("core", new Dictionary<string, string> { ["name"] = "Core", ["loc"] = "500" },
                    Children:
                    [
                        new("child-1", new Dictionary<string, string> { ["name"] = "Motion", ["loc"] = "200" }),
                    ]),
                new("alpha", new Dictionary<string, string> { ["name"] = "Alpha", ["loc"] = "100" }),
            ],
            SelectedIdsChanged = ids => selected = ids,
            SortChanged = (k, d) => { sortedKey = k; sortedDir = d; },
        });

        Assert.DoesNotContain("Motion", host.Root.RootElement.TextContent, StringComparison.Ordinal);

        // Expand parent row
        var toggle = host.FindBySlot("arc-tree-table-toggle");
        Assert.NotNull(toggle);
        host.Click(toggle);
        Assert.Contains("Motion", host.Root.RootElement.TextContent, StringComparison.Ordinal);

        // Sort by Name ascending
        var sortBtn = host.FindBySlot("arc-tree-table-sort");
        Assert.NotNull(sortBtn);
        host.Click(sortBtn);
        Assert.Equal("name", sortedKey);
        Assert.Equal(TreeTableSortDirection.Ascending, sortedDir);

        // Allow smooth FLIP sort glide to settle before clicking the first sorted row's checkbox
        host.AdvanceClock(550);

        // Select a row via checkbox
        var cb = host.FindBySlot("arc-tree-table-checkbox");
        Assert.NotNull(cb);
        host.Click(cb);
        Assert.NotNull(selected);
        Assert.Single(selected);

        AssertRendersPixels(host, 500);
    }

    [Fact]
    public void ReorderableList_MovesItemsViaButtonsAndKeyboard()
    {
        using var host = new ArcTestHost(width: 520f, height: 360f);
        (int From, int To)? lastMove = null;

        host.Mount(new ReorderableList
        {
            Items =
            [
                new("a", "First"),
                new("b", "Second"),
                new("c", "Third"),
            ],
            OnReorder = (f, t) => lastMove = (f, t),
        });

        var downBtns = host.FindAllBySlot("arc-reorder-down");
        Assert.Equal(3, downBtns.Count);
        host.Click(downBtns[0]);
        Assert.Equal((0, 1), lastMove);

        var rows = host.FindAllBySlot("arc-reorder-item");
        Assert.Equal("b", rows[0].GetAttribute("data-item-id"));
        Assert.Equal("a", rows[1].GetAttribute("data-item-id"));

        // Alt+ArrowUp moves item back up
        host.KeyDown(rows[1], PhysicalKey.ArrowUp, "ArrowUp", KeyModifiers.Alt);
        Assert.Equal((1, 0), lastMove);

        AssertRendersPixels(host, 400);
    }

    [Fact]
    public void FilterToolbar_And_FilterMenu_AddRemoveAndClearChips()
    {
        using var host = new ArcTestHost(width: 720f, height: 360f);
        IReadOnlyList<FilterChip>? latest = null;

        host.Mount(new FilterToolbar
        {
            DefaultActiveFilters = [new("status", "Status", "Open")],
            Fields =
            [
                new("status", "Status", [new("open", "Open"), new("closed", "Closed")]),
                new("priority", "Priority", [new("p0", "Urgent"), new("p1", "High")]),
            ],
            FiltersChanged = chips => latest = chips,
        });

        Assert.Single(host.FindAllBySlot("arc-filter-chip"));

        // Open FilterMenu -> pick Priority -> pick Urgent
        var menuTrigger = host.FindBySlot("arc-filter-menu-trigger");
        Assert.NotNull(menuTrigger);
        host.Click(menuTrigger);

        var fields = host.FindAllBySlot("arc-filter-menu-field");
        Assert.Equal(2, fields.Count);
        host.Click(fields[1]);

        var options = host.FindAllBySlot("arc-filter-menu-option");
        Assert.Equal(2, options.Count);
        host.Click(options[0]);

        Assert.NotNull(latest);
        Assert.Equal(2, latest.Count);
        Assert.Equal("p0", latest.Single(c => c.Id == "priority").Value);
        Assert.Contains("Urgent", host.Root.RootElement.TextContent, StringComparison.Ordinal);
        host.Click(host.FindBySlot("arc-filter-menu-trigger")!);
        host.Click(host.FindAllBySlot("arc-filter-menu-field")[1]);
        options = host.FindAllBySlot("arc-filter-menu-option");
        Assert.Equal("true", options[0].GetAttribute("data-applied"));
        Assert.Null(options[1].GetAttribute("data-applied"));
        host.Click(options[0]);

        // Clear all
        var clearAll = host.FindBySlot("arc-filter-toolbar-clear");
        Assert.NotNull(clearAll);
        host.Click(clearAll);
        Assert.Empty(host.FindAllBySlot("arc-filter-chip"));

        AssertRendersPixels(host, 300);
    }

    [Fact]
    public void TextFilterBox_CyclesOperators_And_MatchesCorrectly()
    {
        using var host = new ArcTestHost(width: 420f, height: 180f);
        TextFilterOperator? opChanged = null;
        string? textChanged = null;

        host.Mount(new TextFilterBox
        {
            Label = "Service",
            DefaultValue = "auth",
            OperatorChanged = op => opChanged = op,
            ValueChanged = v => textChanged = v,
        });

        var opBtn = host.FindBySlot("arc-text-filter-operator");
        Assert.NotNull(opBtn);
        host.Click(opBtn);
        Assert.Equal(TextFilterOperator.Equals, opChanged);

        var clearBtn = host.FindBySlot("arc-text-filter-clear");
        Assert.NotNull(clearBtn);
        host.Click(clearBtn);
        Assert.Equal("", textChanged);

        Assert.True(TextFilterBox.Matches("auth-service", "auth", TextFilterOperator.StartsWith));
        Assert.False(TextFilterBox.Matches("auth-service", "auth", TextFilterOperator.EndsWith));
        Assert.True(TextFilterBox.Matches("auth-service", "billing", TextFilterOperator.NotContains));

        AssertRendersPixels(host, 200);
    }

    [Fact]
    public void NumberFilterBox_CyclesToBetween_And_MatchesBounds()
    {
        using var host = new ArcTestHost(width: 420f, height: 180f);
        NumberFilterOperator? lastOp = null;

        host.Mount(new NumberFilterBox
        {
            Label = "Latency",
            DefaultOperator = NumberFilterOperator.Between,
            Value = 10,
            UpperValue = 50,
            Unit = "ms",
            OperatorChanged = op => lastOp = op,
        });

        Assert.NotNull(host.FindBySlot("arc-number-filter-input"));
        Assert.Empty(host.Diagnostics);
        Assert.NotNull(host.FindBySlot("arc-number-filter-upper"));

        var opBtn = host.FindBySlot("arc-number-filter-operator");
        Assert.NotNull(opBtn);
        host.Click(opBtn);
        Assert.Equal(NumberFilterOperator.NotEquals, lastOp);

        Assert.True(NumberFilterBox.Matches(25, NumberFilterOperator.Between, 10, 50));
        Assert.False(NumberFilterBox.Matches(60, NumberFilterOperator.Between, 10, 50));
        Assert.True(NumberFilterBox.Matches(50, NumberFilterOperator.GreaterThanOrEqual, 50));

        AssertRendersPixels(host, 200);
    }

    // =========================================================================
    // Editors (1)
    // =========================================================================

    [Fact]
    public void PropertyGrid_TogglesCategories_EditsValues_And_ResetsToDefault()
    {
        using var host = new ArcTestHost(width: 520f, height: 480f);
        var changes = new List<(string Key, object? Value)>();

        host.Mount(new PropertyGrid
        {
            Title = "Inspector",
            Items =
            [
                new("enabled", "Enabled", PropertyGridKind.Boolean, true, "General", "Enables feature.", DefaultValue: true),
                new("mode", "Mode", PropertyGridKind.Choice, "Fast", "General", "Execution mode.", DefaultValue: "Fast", Choices: ["Fast", "Balanced"]),
                new("size", "Size", PropertyGridKind.Number, 16.0, "Layout", "Pixel size.", DefaultValue: 16.0, Min: 8, Max: 64, Step: 4, Unit: "px"),
                new("tint", "Tint", PropertyGridKind.Color, "#3B82F6", "Appearance", "Hex color."),
            ],
            PropertyChanged = (k, v) => changes.Add((k, v)),
        });

        // Toggle boolean switch
        var boolEditor = host.FindBySlot("arc-property-editor-bool");
        Assert.NotNull(boolEditor);
        host.Click(boolEditor);
        Assert.Contains(changes, c => c.Key == "enabled" && c.Value is false);

        // Reset button should appear now that enabled != DefaultValue
        var resetBtn = host.FindBySlot("arc-property-grid-reset");
        Assert.NotNull(resetBtn);
        host.Click(resetBtn);
        Assert.Equal(true, changes[^1].Value);

        // Collapse category
        var catBtn = host.FindBySlot("arc-property-grid-category");
        Assert.NotNull(catBtn);
        host.Click(catBtn);
        Assert.Equal("false", catBtn.GetAttribute("aria-expanded"));

        AssertRendersPixels(host, 500);
    }

    // =========================================================================
    // Progress (2)
    // =========================================================================

    [Fact]
    public void ProgressRing_RendersDeterminateAndIndeterminateModes()
    {
        using var host = new ArcTestHost(width: 420f, height: 220f);
        host.Mount(new Div
        {
            Class = "flex gap-6 p-4",
            Children =
            [
                new ProgressRing { Value = 65, Label = "Upload", Tone = ProgressRingTone.Accent },
                new ProgressRing { Indeterminate = true, Label = "Loading", Tone = ProgressRingTone.Success },
            ],
        });

        var rings = host.FindAllBySlot("arc-progress-ring");
        Assert.Equal(2, rings.Count);
        Assert.Equal("65", rings[0].GetAttribute("aria-valuenow"));
        Assert.Equal("true", rings[1].GetAttribute("data-indeterminate"));

        host.AdvanceClock(120);
        AssertRendersPixels(host, 300);
    }

    [Fact]
    public void OnboardingChecklist_TogglesSteps_InvokesAction_And_Collapses()
    {
        using var host = new ArcTestHost(width: 520f, height: 480f);
        string? toggledId = null;
        bool? toggledDone = null;
        string? actionStepId = null;

        host.Mount(new OnboardingChecklist
        {
            Title = "Setup",
            Dismissible = true,
            Steps =
            [
                new("s1", "Create project", "Initialize workspace", Completed: false, ActionLabel: "Create"),
                new("s2", "Run tests", "Verify suite", Completed: false),
            ],
            StepToggled = (id, done) => { toggledId = id; toggledDone = done; },
            StepAction = step => actionStepId = step.Id,
        });

        var actionBtn = host.FindBySlot("arc-onboarding-step-action");
        Assert.NotNull(actionBtn);
        host.Click(actionBtn);
        Assert.Equal("s1", actionStepId);

        var checkBtns = host.FindAllBySlot("arc-onboarding-step-check");
        Assert.Equal(2, checkBtns.Count);
        host.Click(checkBtns[0]);
        Assert.Equal("s1", toggledId);
        Assert.True(toggledDone);

        // Collapse
        var toggle = host.FindBySlot("arc-onboarding-toggle");
        Assert.NotNull(toggle);
        host.Click(toggle);
        Assert.Equal("true", host.FindBySlot("arc-onboarding-checklist")?.GetAttribute("data-collapsed"));

        AssertRendersPixels(host, 400);
    }

    // =========================================================================
    // Sliders (3)
    // =========================================================================

    [Fact]
    public void LensRange_SupportsPresets_KeyboardStepping_And_BubbleFusion()
    {
        using var host = new ArcTestHost(width: 560f, height: 240f);
        (double Start, double End)? range = null;

        host.Mount(new LensRange
        {
            Label = "Budget",
            Min = 0,
            Max = 100,
            Step = 5,
            DefaultStart = 20,
            DefaultEnd = 80,
            Presets = [new("Narrow", 45, 55), new("Wide", 10, 90)],
            RangeChanged = (s, e) => range = (s, e),
        });

        Assert.Equal("false", host.FindBySlot("arc-lens-range")?.GetAttribute("data-fused"));

        // Click Narrow preset -> bubbles fuse because (55-45)/100 = 0.10 < 0.16
        var presets = host.FindAllBySlot("arc-lens-range-preset");
        Assert.Equal(2, presets.Count);
        host.Click(presets[0]);
        Assert.Equal((45.0, 55.0), range);
        Assert.Equal("true", host.FindBySlot("arc-lens-range")?.GetAttribute("data-fused"));

        // Keyboard step on end thumb
        var endThumb = host.FindBySlot("arc-lens-range-end-thumb");
        Assert.NotNull(endThumb);
        host.KeyDown(endThumb, PhysicalKey.ArrowRight, "ArrowRight");
        Assert.Equal((45.0, 60.0), range);

        AssertRendersPixels(host, 400);
    }

    [Fact]
    public void RangeHistogramSlider_CountsSelectedObservations_And_StepsWithKeyboard()
    {
        using var host = new ArcTestHost(width: 560f, height: 260f);
        (double Lo, double Hi)? last = null;

        host.Mount(new RangeHistogramSlider
        {
            Label = "Scores",
            Data = [10, 20, 30, 40, 50, 60, 70, 80, 90, 100],
            Min = 0,
            Max = 100,
            Step = 10,
            DefaultLowerValue = 20,
            DefaultUpperValue = 80,
            Bins = 10,
            RangeChanged = (lo, hi) => last = (lo, hi),
        });

        Assert.Equal("7", host.FindBySlot("arc-range-histogram-slider")?.GetAttribute("data-selected-count"));

        var loThumb = host.FindBySlot("arc-range-histogram-lower");
        Assert.NotNull(loThumb);
        host.KeyDown(loThumb, PhysicalKey.ArrowRight, "ArrowRight");
        Assert.Equal((30.0, 80.0), last);
        Assert.Equal("6", host.FindBySlot("arc-range-histogram-slider")?.GetAttribute("data-selected-count"));

        AssertRendersPixels(host, 400);
    }

    [Fact]
    public void RulerSlider_StepsWithButtonsAndKeyboard_And_RendersTicks()
    {
        using var host = new ArcTestHost(width: 520f, height: 180f);
        double? lastVal = null;

        host.Mount(new RulerSlider
        {
            Label = "Rotation",
            Min = -45,
            Max = 45,
            Step = 5,
            DefaultValue = 0,
            Unit = "deg",
            ValueChanged = v => lastVal = v,
        });

        var inc = host.FindBySlot("arc-ruler-inc");
        Assert.NotNull(inc);
        host.Click(inc);
        Assert.Equal(5.0, lastVal);

        var control = host.FindBySlot("arc-ruler-control");
        Assert.NotNull(control);
        host.KeyDown(control, PhysicalKey.ArrowLeft, "ArrowLeft");
        Assert.Equal(0.0, lastVal);

        AssertRendersPixels(host, 300);
    }

    // =========================================================================
    // Layout (6)
    // =========================================================================

    [Fact]
    public void LayoutComponents_AllSixRenderAndRespondToInteraction()
    {
        using var host = new ArcTestHost(width: 820f, height: 640f);
        bool backClicked = false;
        int cyclicOffset = 0;
        bool fullScreen = false;

        host.Mount(new Div
        {
            Class = "flex flex-col gap-4 p-4",
            Children =
            [
                new Sticky
                {
                    Offset = 8,
                    IsStuck = true,
                    Children = [new UIText("Sticky header")],
                },
                new CyclicPanel
                {
                    VisibleItemCount = 2,
                    Items = [new UIText("One"), new UIText("Two"), new UIText("Three")],
                    OffsetChanged = o => cyclicOffset = o,
                },
                new FullScreenPanel
                {
                    Title = "Expandable",
                    FullScreenChanged = f => fullScreen = f,
                    Children = [new UIText("Panel body")],
                },
                new TilePanel
                {
                    Columns = 3,
                    RowHeight = 48f,
                    Tiles =
                    [
                        new("t1", new UIText("Tile A"), ColumnSpan: 2),
                        new("t2", new UIText("Tile B")),
                    ],
                },
                new WaterfallPanel
                {
                    Columns = 2,
                    Items =
                    [
                        new("w1", new UIText("Fall 1"), 120),
                        new("w2", new UIText("Fall 2"), 60),
                        new("w3", new UIText("Fall 3"), 80),
                    ],
                },
                new Div
                {
                    Class = "relative h-16 w-full",
                    Children =
                    [
                        new BackToTop { ScrollOffset = 300, Threshold = 150, Label = "Top", OnScrollToTop = () => backClicked = true },
                    ],
                },
            ],
        });

        Assert.Equal("true", host.FindBySlot("arc-sticky")?.GetAttribute("data-stuck"));
        Assert.Equal("3", host.FindBySlot("arc-tile-panel")?.GetAttribute("data-columns"));
        Assert.Equal("2", host.FindBySlot("arc-waterfall-panel")?.GetAttribute("data-columns"));

        var cyclicNext = host.FindBySlot("arc-cyclic-next");
        Assert.NotNull(cyclicNext);
        host.Click(cyclicNext);
        Assert.Equal(1, cyclicOffset);

        var backBtn = host.FindBySlot("arc-back-to-top");
        Assert.NotNull(backBtn);
        host.Click(backBtn);
        Assert.True(backClicked);

        var fsToggle = host.FindBySlot("arc-fullscreen-toggle");
        Assert.NotNull(fsToggle);
        host.Click(fsToggle);
        Assert.True(fullScreen);

        AssertRendersPixels(host, 600);
    }

    // =========================================================================
    // Content (3: ArcWindow, TitleBar, WindowCaptionButtons)
    // =========================================================================

    [Fact]
    public void ArcWindow_TitleBar_And_WindowCaptionButtons_TransitionWindowStates()
    {
        using var host = new ArcTestHost(width: 720f, height: 420f);
        var states = new List<ArcWindowState>();

        host.Mount(new ArcWindow
        {
            Title = "Arc IDE",
            Subtitle = "main.cs",
            CaptionStyle = WindowCaptionStyle.MacOS,
            Sidebar = new UIText("Files"),
            StatusBar = new UIText("Ln 1, Col 1"),
            WindowStateChanged = s => states.Add(s),
            Children = [new UIText("Editor content")],
        });

        Assert.NotNull(host.FindBySlot("arc-title-bar"));
        Assert.NotNull(host.FindBySlot("arc-window-caption-buttons"));

        var maxBtn = host.FindBySlot("arc-caption-maximize");
        Assert.NotNull(maxBtn);
        host.Click(maxBtn);
        Assert.Equal(ArcWindowState.Maximized, states[^1]);

        var minBtn = host.FindBySlot("arc-caption-minimize");
        Assert.NotNull(minBtn);
        host.Click(minBtn);
        Assert.Equal(ArcWindowState.Minimized, states[^1]);

        AssertRendersPixels(host, 400);

        var closeBtn = host.FindBySlot("arc-caption-close");
        Assert.NotNull(closeBtn);
        host.Click(closeBtn);
        Assert.Equal(ArcWindowState.Closed, states[^1]);
        Assert.Null(host.FindBySlot("arc-window"));
    }

    // =========================================================================
    // Cards (1), Expand (1), Gestures (1)
    // =========================================================================

    [Fact]
    public void MetricTicker_RendersMetrics_RotatesOnClock_And_HandlesClicks()
    {
        using var host = new ArcTestHost(width: 680f, height: 140f);
        string? clickedId = null;

        host.Mount(new MetricTicker
        {
            AutoRotate = true,
            IntervalMs = 500,
            Items =
            [
                new("cpu", "CPU", "42%", +3.2),
                new("mem", "RAM", "6.4 GB", -1.5),
                new("rps", "RPS", "12.8k", +9.0),
            ],
            OnItemClick = item => clickedId = item.Id,
        });

        var firstCell = host.FindBySlot("arc-metric-ticker-cell");
        Assert.NotNull(firstCell);
        host.Click(firstCell);
        Assert.Equal("cpu", clickedId);

        // Move pointer off the ticker so PauseOnHover resumes auto-rotation
        host.MoveTo(new Point(670f, 135f));
        host.AdvanceClock(550);
        Assert.Equal("1", host.FindBySlot("arc-metric-ticker")?.GetAttribute("data-offset"));

        AssertRendersPixels(host, 300);
    }

    [Fact]
    public void ExpandableContent_And_ExpandableClamp_ToggleOpenAndClosed()
    {
        using var host = new ArcTestHost(width: 520f, height: 320f);
        bool? expandedState = null;

        host.Mount(new ExpandableContent
        {
            Lines = 2,
            ExpandedChanged = v => expandedState = v,
            Content = new Div
            {
                Children =
                [
                    new UIText("Paragraph one of clamped content."),
                    new UIText("Paragraph two of clamped content."),
                    new UIText("Paragraph three of clamped content."),
                ],
            },
        });

        Assert.Equal("closed", host.FindBySlot("arc-expandable-content")?.GetAttribute("data-state"));

        var toggle = host.FindBySlot("arc-expandable-content-toggle");
        Assert.NotNull(toggle);
        host.Click(toggle);
        Assert.True(expandedState);
        Assert.Equal("open", host.FindBySlot("arc-expandable-content")?.GetAttribute("data-state"));

        AssertRendersPixels(host, 250);
    }

    [Fact]
    public void SwipeActions_And_SwipeActionsRow_RevealActionsAndCoordinateSingleOpenRow()
    {
        using var host = new ArcTestHost(width: 520f, height: 320f);
        (string RowId, string ActionId)? invoked = null;

        host.Mount(new SwipeActions
        {
            TrailingActions =
            [
                new("archive", "Archive", ArcIcons.Archive, SwipeActionTone.Accent),
                new("delete", "Delete", ArcIcons.Trash2, SwipeActionTone.Danger),
            ],
            Items =
            [
                new("r1", "First row", new UIText("Row one")),
                new("r2", "Second row", new UIText("Row two")),
            ],
            OnActionInvoked = (rowId, act) => invoked = (rowId, act.Id),
        });

        var moreBtns = host.FindAllBySlot("arc-swipe-more");
        Assert.Equal(2, moreBtns.Count);
        host.Click(moreBtns[0]);
        Assert.Equal("r1", host.FindBySlot("arc-swipe-actions")?.GetAttribute("data-open-row"));

        // Opening second row closes first row automatically
        host.Click(moreBtns[1]);
        Assert.Equal("r2", host.FindBySlot("arc-swipe-actions")?.GetAttribute("data-open-row"));

        // Invoke action button on open row
        var actionBtns = host.FindAllBySlot("arc-swipe-action");
        Assert.True(actionBtns.Count >= 2);
        host.Click(actionBtns[2]);
        Assert.Equal(("r2", "archive"), invoked);

        AssertRendersPixels(host, 300);
    }

    // =========================================================================
    // Media (2)
    // =========================================================================

    [Fact]
    public void CardStack_DecidesCards_Undoes_And_Resets()
    {
        using var host = new ArcTestHost(width: 480f, height: 360f);
        var decisions = new List<(string Id, CardDecision Decision)>();

        host.Mount(new CardStack
        {
            Items =
            [
                new("c1", "Card One", "First card"),
                new("c2", "Card Two", "Second card"),
            ],
            OnDecided = (card, d) => decisions.Add((card.Id, d)),
        });

        host.Click(host.FindBySlot("arc-card-stack-right")!);
        Assert.Single(decisions);
        Assert.Equal(("c1", CardDecision.Right), decisions[0]);

        host.Click(host.FindBySlot("arc-card-stack-undo")!);
        Assert.Equal("0", host.FindBySlot("arc-card-stack")?.GetAttribute("data-index"));

        host.Click(host.FindBySlot("arc-card-stack-left")!);
        host.Click(host.FindBySlot("arc-card-stack-right")!);
        Assert.NotNull(host.FindBySlot("arc-card-stack-empty"));

        host.Click(host.FindBySlot("arc-card-stack-reset")!);
        Assert.Equal("0", host.FindBySlot("arc-card-stack")?.GetAttribute("data-index"));

        AssertRendersPixels(host, 400);
    }

    [Fact]
    public void PageViewer_NavigatesPages_Zooms_And_TogglesLayout()
    {
        using var host = new ArcTestHost(width: 680f, height: 480f);
        int lastPage = 0;
        double lastZoom = 1.0;

        host.Mount(new PageViewer
        {
            ViewportHeight = 300f,
            Pages =
            [
                new("p1", "Page One", Width: 260f, Height: 200f),
                new("p2", "Page Two", Width: 260f, Height: 200f),
            ],
            CurrentPageChanged = p => lastPage = p,
            ZoomChanged = z => lastZoom = z,
        });

        host.Click(host.FindBySlot("arc-page-viewer-next")!);
        Assert.Equal(1, lastPage);
        Assert.Contains("Page Two", host.Root.RootElement.TextContent, StringComparison.Ordinal);

        host.Click(host.FindBySlot("arc-page-viewer-zoom-in")!);
        Assert.Equal(1.25, lastZoom);

        host.Click(host.FindBySlot("arc-page-viewer-layout")!);
        Assert.Equal("continuous", host.FindBySlot("arc-page-viewer")?.GetAttribute("data-layout"));
        Assert.Equal(2, host.FindAllBySlot("arc-page-viewer-page").Count);

        AssertRendersPixels(host, 600);
    }

    // =========================================================================
    // Menus (1), Messages (2), Navigation (1)
    // =========================================================================

    [Fact]
    public void RadialMenu_SelectsSlices_And_TogglesOpenState()
    {
        using var host = new ArcTestHost(width: 360f, height: 360f);
        string? picked = null;

        host.Mount(new RadialMenu
        {
            CenterLabel = "Actions",
            Items =
            [
                new("copy", "Copy", ArcIcons.Copy),
                new("share", "Share", ArcIcons.Share2),
                new("delete", "Delete", ArcIcons.Trash2, Danger: true),
            ],
            OnItemSelected = item => picked = item.Id,
        });

        var items = host.FindAllBySlot("arc-radial-menu-item");
        Assert.Equal(3, items.Count);
        host.Click(items[1]);
        Assert.Equal("share", picked);

        AssertRendersPixels(host, 400);

        host.Click(host.FindBySlot("arc-radial-menu-hub")!);
        Assert.Equal("false", host.FindBySlot("arc-radial-menu")?.GetAttribute("data-open"));
    }

    [Fact]
    public void CookieConsent_And_StandaloneToast_HandlePreferencesAndDismissal()
    {
        using var host = new ArcTestHost(width: 640f, height: 480f);
        IReadOnlyDictionary<string, bool>? saved = null;
        bool toastActioned = false;
        bool toastDismissed = false;

        host.Mount(new Div
        {
            Class = "flex flex-col gap-4 p-4",
            Children =
            [
                new CookieConsent { OnConsentSaved = map => saved = map },
                new Toast
                {
                    Title = "Saved",
                    Description = "Preferences updated.",
                    Tone = ToastTone.Success,
                    ActionLabel = "Undo",
                    OnAction = () => toastActioned = true,
                    OnDismiss = () => toastDismissed = true,
                },
            ],
        });

        // Customize cookie consent and save
        host.Click(host.FindBySlot("arc-cookie-customize")!);
        Assert.NotNull(host.FindBySlot("arc-cookie-preferences"));
        host.Click(host.FindBySlot("arc-cookie-save")!);
        Assert.NotNull(saved);
        Assert.True(saved["necessary"]);

        // Toast action & dismiss
        host.Click(host.FindBySlot("arc-toast-action")!);
        Assert.True(toastActioned);

        AssertRendersPixels(host, 300);

        host.Click(host.FindBySlot("arc-toast-dismiss")!);
        Assert.True(toastDismissed);
        Assert.Null(host.FindBySlot("arc-toast-card"));
    }

    [Fact]
    public void FluidTabControl_SwitchesTabsViaClickAndKeyboard()
    {
        using var host = new ArcTestHost(width: 560f, height: 280f);
        string? active = null;

        host.Mount(new FluidTabControl
        {
            Items =
            [
                new("one", "First", new UIText("First body")),
                new("two", "Second", new UIText("Second body")),
                new("three", "Third", new UIText("Third body")),
            ],
            ActiveIdChanged = id => active = id,
        });

        Assert.Contains("First body", host.Root.RootElement.TextContent, StringComparison.Ordinal);

        var tabs = host.FindAllBySlot("arc-fluid-tab");
        Assert.Equal(3, tabs.Count);
        host.Click(tabs[1]);
        Assert.Equal("two", active);
        Assert.Contains("Second body", host.Root.RootElement.TextContent, StringComparison.Ordinal);

        host.KeyDown(tabs[1], PhysicalKey.ArrowRight, "ArrowRight");
        Assert.Equal("three", active);

        AssertRendersPixels(host, 300);
    }

    // =========================================================================
    // Overlays (2)
    // =========================================================================

    [Fact]
    public void SplashScreen_And_HoverCardProfile_RenderAndInteract()
    {
        using var host = new ArcTestHost(width: 640f, height: 520f);
        bool? following = null;
        bool? splashOpen = true;

        host.Mount(new Div
        {
            Class = "flex flex-col gap-4 p-4",
            Children =
            [
                new SplashScreen
                {
                    Title = "Arc Boot",
                    StatusMessage = "Warming shaders",
                    Progress = 75,
                    Dismissible = true,
                    OpenChanged = o => splashOpen = o,
                },
                new HoverCardProfile
                {
                    Name = "Grace Hopper",
                    Handle = "@grace",
                    RoleBadge = "Compiler",
                    Bio = "Pioneer of machine-independent programming languages.",
                    ActionLabel = "Follow",
                    Stats = [new("Commits", "1.2k")],
                    FollowingChanged = f => following = f,
                },
            ],
        });

        Assert.Contains("75%", host.Root.RootElement.TextContent, StringComparison.Ordinal);
        host.Click(host.FindBySlot("arc-hover-profile-action")!);
        Assert.True(following);

        AssertRendersPixels(host, 500);

        host.Click(host.FindBySlot("arc-splash-dismiss")!);
        Assert.False(splashOpen);
    }

    // =========================================================================
    // TextEffects (3)
    // =========================================================================

    [Fact]
    public void TextEffects_InViewTitle_SlotText_And_WaveText_AnimateOnClock()
    {
        using var host = new ArcTestHost(width: 640f, height: 320f);
        var slotValue = new State<string>("1024");

        host.Mount(() => new Div
        {
            Class = "flex flex-col gap-4 p-4",
            Children =
            [
                new InViewTitle { Text = "Physical spring motion", Level = 1, StaggerMs = 40 },
                new SlotText { Text = slotValue.Value, RollSteps = 3, StepDurationMs = 30 },
                new WaveText { Text = "Kinetic wave", Amplitude = 6.0 },
            ],
        });

        host.AdvanceClock(250);
        Assert.Equal("3", host.FindBySlot("arc-in-view-title")?.GetAttribute("data-revealed-count"));
        Assert.Equal("true", host.FindBySlot("arc-slot-text")?.GetAttribute("data-settled"));
        Assert.Equal("true", host.FindBySlot("arc-wave-text")?.GetAttribute("data-animated"));

        // Update SlotText to verify roll transition settles cleanly
        slotValue.Value = "2048";
        host.Frame();
        host.AdvanceClock(200);
        Assert.Equal("2048", host.FindBySlot("arc-slot-text")?.GetAttribute("data-text"));
        Assert.Equal("true", host.FindBySlot("arc-slot-text")?.GetAttribute("data-settled"));

        AssertRendersPixels(host, 400);
    }

    // =========================================================================
    // Illustrations (5)
    // =========================================================================

    [Fact]
    public void Illustrations_AllFiveRenderInteractiveScenesAndAdvanceOnClock()
    {
        using var host = new ArcTestHost(width: 720f, height: 1800f);
        string? promotedRegion = null;
        PaymentOutcome? paymentOutcome = null;
        IReadOnlyList<VectorSearchResult>? searchResults = null;

        var failover = new MultiRegionFailover { CanvasHeight = 160f, PrimaryRegionChanged = r => promotedRegion = r };
        var payment = new PaymentFlow { Amount = 99m, CanvasHeight = 150f, OnPaymentCompleted = (o, _) => paymentOutcome = o };
        var search = new VectorSearch { TopK = 3, CanvasHeight = 160f, OnResultsChanged = (_, r) => searchResults = r };

        host.Mount(new Div
        {
            Class = "flex flex-col gap-4 p-4",
            Children =
            [
                new Illustration { Title = "Base Diagram", CanvasHeight = 150f },
                new DataFlow { EventsPerSecond = 24, CanvasHeight = 160f },
                failover,
                payment,
                search,
            ],
        });

        // Advance animation clock across all 5 diagrams
        host.AdvanceClock(200);

        // Trigger failover to secondary region
        failover.GoToStep(3);
        Assert.Equal("eu-west-1", promotedRegion);

        // Advance payment past issuer authorization decision
        payment.Advance(4.5);
        Assert.Equal(PaymentOutcome.Approved, paymentOutcome);

        // Jump vector search to Rank stage
        search.GoToStep(3);
        Assert.NotNull(searchResults);
        Assert.Equal(3, searchResults.Count);

        // Pause base illustration
        host.Click(host.FindBySlot("arc-illustration-play-toggle")!);
        Assert.Equal("false", host.FindBySlot("arc-illustration")?.GetAttribute("data-playing"));

        AssertRendersPixels(host, 1500);
    }
}
