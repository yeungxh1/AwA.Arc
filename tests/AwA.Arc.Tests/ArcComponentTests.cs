using AwA.Arc.Themes.Corners;
using AwAUI;
using AwAUI.Css.Values;
using AwAUI.Platform;
using AwAUI.UI;
using Button = AwA.Arc.Button;
using Input = AwA.Arc.Input;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Tests;

[Collection("ArcTheme")]
public sealed class ArcComponentTests
{
    private static readonly SegmentedOption[] s_segmentedOptions =
    [
        new("day", "Day"),
        new("week", "Week"),
        new("month", "Month"),
    ];

    private static readonly RadioCardOption[] s_radioCardOptions =
    [
        new("starter", "Starter", "For personal projects"),
        new("pro", "Pro", "For growing teams", Badge: "Popular"),
    ];

    private static readonly SelectOption[] s_fruitOptions =
    [
        new("apple", "Apple", "Crisp orchard fruit"),
        new("banana", "Banana", "Sweet tropical fruit"),
        new("cherry", "Cherry", "Tart summer fruit"),
    ];

    private static readonly ChipOption[] s_chipOptions =
    [
        new("design", "Design"),
        new("engineering", "Engineering"),
        new("motion", "Motion"),
    ];

    private static readonly StepItem[] s_steps =
    [
        new("Account", "Create profile"),
        new("Workspace", "Configure defaults"),
        new("Launch", "Go live"),
    ];

    private static readonly (string Name, string? Src)[] s_avatarItems =
    [
        ("Ada Lovelace", null),
        ("Grace Hopper", null),
        ("Alan Turing", null),
        ("Margaret Hamilton", null),
        ("Donald Knuth", null),
    ];

    private static readonly double[] s_sparkValues = [12, 19, 15, 28, 24, 36, 42];

    private static readonly ChartDatum[] s_chartData =
    [
        new("Q1", 42),
        new("Q2", 68),
        new("Q3", 55),
        new("Q4", 91),
    ];

    private static readonly LineSeries[] s_lineSeries =
    [
        new("Revenue", [20, 35, 30, 52, 64]),
        new("Costs", [15, 22, 24, 28, 31]),
    ];

    private static readonly string[] s_lineLabels = ["Jan", "Feb", "Mar", "Apr", "May"];

    private static readonly TableColumn[] s_tableColumns =
    [
        new("Name", "name"),
        new("Score", "score", AlignRight: true),
    ];

    private static readonly TableRow[] s_tableRows =
    [
        new("r1", new Dictionary<string, string>(StringComparer.Ordinal) { ["name"] = "Charlie", ["score"] = "30" }),
        new("r2", new Dictionary<string, string>(StringComparer.Ordinal) { ["name"] = "Alice", ["score"] = "10" }),
        new("r3", new Dictionary<string, string>(StringComparer.Ordinal) { ["name"] = "Bob", ["score"] = "20" }),
    ];

    private static readonly TreeNodeItem[] s_treeItems =
    [
        new("src", "src", Children:
        [
            new("ui", "Button.cs"),
            new("theme", "ArcTheme.cs"),
        ]),
        new("readme", "README.md"),
    ];

    private static readonly TimelineItem[] s_timelineItems =
    [
        new("Created", "Initial commit pushed", "10:00", TimelineTone.Accent),
        new("Verified", "All headless checks passed", "10:15", TimelineTone.Success),
        new("Warning", "Bundle size near threshold", "10:30", TimelineTone.Warning),
    ];

    // -------------------------------------------------------------------------
    // Buttons
    // -------------------------------------------------------------------------

    [Fact]
    public void Button_RendersAllVariants_InvokesOnClick_AndSwallowsClickWhenLoading()
    {
        using var host = new ArcTestHost();
        int primaryClicks = 0;
        int loadingClicks = 0;

        host.Mount(new Div
        {
            Class = "flex flex-wrap gap-3 p-6",
            Children =
            [
                new Button { Variant = ButtonVariant.Primary, OnClick = _ => primaryClicks++, Children = ["Primary"] },
                new Button { Variant = ButtonVariant.Secondary, Children = ["Secondary"] },
                new Button { Variant = ButtonVariant.Ghost, Children = ["Ghost"] },
                new Button { Variant = ButtonVariant.Danger, Children = ["Danger"] },
                new Button { Variant = ButtonVariant.Text, Children = ["Text"] },
                new Button { Variant = ButtonVariant.Primary, IsLoading = true, OnClick = _ => loadingClicks++, Children = ["Saving"] },
            ],
        });

        var buttons = host.FindAllBySlot("arc-button");
        Assert.Equal(6, buttons.Count);
        Assert.Equal("primary", buttons[0].GetAttribute("data-variant"));
        Assert.Equal("secondary", buttons[1].GetAttribute("data-variant"));
        Assert.Equal("ghost", buttons[2].GetAttribute("data-variant"));
        Assert.Equal("danger", buttons[3].GetAttribute("data-variant"));
        Assert.Equal("text", buttons[4].GetAttribute("data-variant"));
        Assert.Equal("true", buttons[5].GetAttribute("data-loading"));
        Assert.Equal("true", buttons[5].GetAttribute("aria-busy"));

        host.Click(buttons[0]);
        Assert.Equal(1, primaryClicks);

        host.Click(buttons[5]);
        Assert.Equal(0, loadingClicks);
    }

    // -------------------------------------------------------------------------
    // Toggles, SegmentedControl, RadioCards, Tabs
    // -------------------------------------------------------------------------

    [Fact]
    public void Switch_TogglesStateOnClick_AndInvokesCheckedChanged()
    {
        using var host = new ArcTestHost();
        var history = new List<bool>();

        host.Mount(new Div
        {
            Class = "p-6",
            Children =
            [
                new Switch
                {
                    Id = "sw-notifications",
                    Label = "Notifications",
                    CheckedChanged = value => history.Add(value),
                },
            ],
        });

        var sw = host.FindById("sw-notifications");
        Assert.NotNull(sw);
        Assert.Equal("unchecked", sw.GetAttribute("data-state"));
        Assert.Equal("false", sw.GetAttribute("aria-checked"));

        host.Click(sw);
        Assert.Equal("checked", sw.GetAttribute("data-state"));
        Assert.Equal("true", sw.GetAttribute("aria-checked"));

        host.Click(sw);
        Assert.Equal("unchecked", sw.GetAttribute("data-state"));
        Assert.Equal("false", sw.GetAttribute("aria-checked"));
        Assert.Equal<bool>(new[] { true, false }, history);
    }

    [Fact]
    public void Checkbox_TogglesChecked_AndClearsIndeterminateOnClick()
    {
        using var host = new ArcTestHost();
        var isChecked = new State<bool>(false);
        var isIndeterminate = new State<bool>(true);
        var checkedEvents = new List<bool>();
        var indeterminateEvents = new List<bool>();

        host.Mount(() => new Div
        {
            Class = "p-6",
            Children =
            [
                new Checkbox
                {
                    Id = "chk-select-all",
                    Label = "Select all",
                    Checked = isChecked.Value,
                    Indeterminate = isIndeterminate.Value,
                    CheckedChanged = v =>
                    {
                        checkedEvents.Add(v);
                        isChecked.Value = v;
                    },
                    IndeterminateChanged = v =>
                    {
                        indeterminateEvents.Add(v);
                        isIndeterminate.Value = v;
                    },
                },
            ],
        });

        var chk = host.FindById("chk-select-all");
        Assert.NotNull(chk);
        Assert.Equal("indeterminate", chk.GetAttribute("data-state"));
        Assert.Equal("mixed", chk.GetAttribute("aria-checked"));

        host.Click(chk);
        Assert.Equal("checked", chk.GetAttribute("data-state"));
        Assert.Equal("true", chk.GetAttribute("aria-checked"));
        Assert.Equal<bool>(new[] { false }, indeterminateEvents);
        Assert.Equal<bool>(new[] { true }, checkedEvents);

        host.Click(chk);
        Assert.Equal("unchecked", chk.GetAttribute("data-state"));
        Assert.Equal("false", chk.GetAttribute("aria-checked"));
        Assert.Equal<bool>(new[] { true, false }, checkedEvents);
    }

    [Fact]
    public void SegmentedControl_SwitchesActiveSegmentOnClick()
    {
        using var host = new ArcTestHost();
        string? latest = null;

        host.Mount(new Div
        {
            Class = "p-6",
            Children =
            [
                new SegmentedControl
                {
                    Options = s_segmentedOptions,
                    DefaultValue = "day",
                    ValueChanged = v => latest = v,
                },
            ],
        });

        var items = host.FindAllBySlot("arc-segmented-item");
        Assert.Equal(3, items.Count);
        Assert.Equal("active", items[0].GetAttribute("data-state"));
        Assert.Equal("inactive", items[1].GetAttribute("data-state"));

        host.Click(items[1]);
        items = host.FindAllBySlot("arc-segmented-item");
        Assert.Equal("week", latest);
        Assert.Equal("inactive", items[0].GetAttribute("data-state"));
        Assert.Equal("active", items[1].GetAttribute("data-state"));
        Assert.Equal("true", items[1].GetAttribute("aria-checked"));
    }

    [Fact]
    public void RadioCards_UpdatesSelectionOnClick()
    {
        using var host = new ArcTestHost();
        string? selected = null;

        host.Mount(new Div
        {
            Class = "p-6 w-[600px]",
            Children =
            [
                new RadioCards
                {
                    Options = s_radioCardOptions,
                    DefaultValue = "starter",
                    ValueChanged = v => selected = v,
                },
            ],
        });

        var cards = host.FindAllBySlot("arc-radio-card");
        Assert.Equal(2, cards.Count);
        Assert.Equal("checked", cards[0].GetAttribute("data-state"));
        Assert.Equal("unchecked", cards[1].GetAttribute("data-state"));

        host.Click(cards[1]);
        cards = host.FindAllBySlot("arc-radio-card");
        Assert.Equal("pro", selected);
        Assert.Equal("unchecked", cards[0].GetAttribute("data-state"));
        Assert.Equal("checked", cards[1].GetAttribute("data-state"));
        Assert.Equal("true", cards[1].GetAttribute("aria-checked"));
    }

    [Fact]
    public void Tabs_SwitchingActiveTabUpdatesTriggerStateAndContent()
    {
        using var host = new ArcTestHost();
        string? activeTab = null;

        host.Mount(new Div
        {
            Class = "p-6",
            Children =
            [
                new Tabs
                {
                    DefaultValue = "overview",
                    ValueChanged = v => activeTab = v,
                    Children =
                    [
                        new TabsList
                        {
                            Children =
                            [
                                new TabsTrigger { Value = "overview", Children = ["Overview"] },
                                new TabsTrigger { Value = "billing", Children = ["Billing"] },
                            ],
                        },
                        new TabsContent { Value = "overview", Children = [new UIText("Overview panel body")] },
                        new TabsContent { Value = "billing", Children = [new UIText("Billing panel body")] },
                    ],
                },
            ],
        });

        var triggers = host.FindAllBySlot("arc-tabs-trigger");
        Assert.Equal(2, triggers.Count);
        Assert.Equal("active", triggers[0].GetAttribute("data-state"));
        Assert.Contains("Overview panel body", host.FindBySlot("arc-tabs-content")?.TextContent ?? "", StringComparison.Ordinal);

        host.Click(triggers[1]);
        triggers = host.FindAllBySlot("arc-tabs-trigger");
        Assert.Equal("billing", activeTab);
        Assert.Equal("inactive", triggers[0].GetAttribute("data-state"));
        Assert.Equal("active", triggers[1].GetAttribute("data-state"));

        var content = host.FindBySlot("arc-tabs-content");
        Assert.NotNull(content);
        Assert.Contains("Billing panel body", content.TextContent, StringComparison.Ordinal);
        Assert.DoesNotContain("Overview panel body", content.TextContent, StringComparison.Ordinal);
    }

    // -------------------------------------------------------------------------
    // Accordion
    // -------------------------------------------------------------------------

    [Fact]
    public void Accordion_SingleMode_ExpandsSwitchesAndCollapsesItems()
    {
        using var host = new ArcTestHost();

        host.Mount(new Div
        {
            Class = "p-6 w-[500px]",
            Children =
            [
                new Accordion
                {
                    Multiple = false,
                    Collapsible = true,
                    Children =
                    [
                        new AccordionItem { Value = "a", Title = "First", Children = [new UIText("Body A")] },
                        new AccordionItem { Value = "b", Title = "Second", Children = [new UIText("Body B")] },
                    ],
                },
            ],
        });

        Assert.Empty(host.FindAllBySlot("arc-accordion-content"));

        var triggers = host.FindAllBySlot("arc-accordion-trigger");
        host.Click(triggers[0]);
        var contents = host.FindAllBySlot("arc-accordion-content");
        Assert.Single(contents);
        Assert.Contains("Body A", contents[0].TextContent, StringComparison.Ordinal);

        triggers = host.FindAllBySlot("arc-accordion-trigger");
        host.Click(triggers[1]);
        contents = host.FindAllBySlot("arc-accordion-content");
        Assert.Single(contents);
        Assert.Contains("Body B", contents[0].TextContent, StringComparison.Ordinal);

        triggers = host.FindAllBySlot("arc-accordion-trigger");
        host.Click(triggers[1]);
        Assert.Empty(host.FindAllBySlot("arc-accordion-content"));
    }

    [Fact]
    public void Accordion_MultipleMode_AllowsMultipleOpenItemsSimultaneously()
    {
        using var host = new ArcTestHost();

        host.Mount(new Div
        {
            Class = "p-6 w-[500px]",
            Children =
            [
                new Accordion
                {
                    Multiple = true,
                    Children =
                    [
                        new AccordionItem { Value = "a", Title = "First", Children = [new UIText("Body A")] },
                        new AccordionItem { Value = "b", Title = "Second", Children = [new UIText("Body B")] },
                    ],
                },
            ],
        });

        var triggers = host.FindAllBySlot("arc-accordion-trigger");
        host.Click(triggers[0]);
        triggers = host.FindAllBySlot("arc-accordion-trigger");
        host.Click(triggers[1]);

        var contents = host.FindAllBySlot("arc-accordion-content");
        Assert.Equal(2, contents.Count);

        triggers = host.FindAllBySlot("arc-accordion-trigger");
        host.Click(triggers[0]);
        contents = host.FindAllBySlot("arc-accordion-content");
        Assert.Single(contents);
        Assert.Contains("Body B", contents[0].TextContent, StringComparison.Ordinal);
    }

    // -------------------------------------------------------------------------
    // Text & Special Inputs
    // -------------------------------------------------------------------------

    [Fact]
    public void Input_TypingUpdatesValueChanged()
    {
        using var host = new ArcTestHost();
        var value = new State<string>("");

        host.Mount(() => new Div
        {
            Class = "p-6 w-[320px]",
            Children =
            [
                new Input
                {
                    Id = "name-input",
                    Placeholder = "Your name",
                    Value = value.Value,
                    ValueChanged = v => value.Value = v,
                },
            ],
        });

        var inputEl = Assert.IsType<InputElement>(host.FindById("name-input"));
        host.Click(inputEl);
        host.TypeText("Arc UI");

        Assert.Equal("Arc UI", value.Peek());
        Assert.Equal("Arc UI", inputEl.Value);
    }

    [Fact]
    public void PasswordField_TogglesRevealInputTypeOnClick()
    {
        using var host = new ArcTestHost();

        host.Mount(new Div
        {
            Class = "p-6 w-[320px]",
            Children =
            [
                new PasswordField { Id = "pwd-field", Value = "s3cr3t" },
            ],
        });

        var inputEl = Assert.IsType<InputElement>(host.FindById("pwd-field"));
        var toggle = host.FindBySlot("arc-password-toggle");
        Assert.NotNull(toggle);
        Assert.Equal("password", inputEl.InputType);
        Assert.True(inputEl.IsPassword);
        Assert.Equal("false", toggle.GetAttribute("aria-pressed"));

        host.Click(toggle);
        Assert.Equal("text", inputEl.InputType);
        Assert.False(inputEl.IsPassword);
        Assert.Equal("true", toggle.GetAttribute("aria-pressed"));

        host.Click(toggle);
        Assert.Equal("password", inputEl.InputType);
    }

    [Fact]
    public void SearchField_ClearButtonResetsValue()
    {
        using var host = new ArcTestHost();
        string? latest = null;

        host.Mount(new Div
        {
            Class = "p-6 w-[320px]",
            Children =
            [
                new SearchField
                {
                    ValueChanged = v => latest = v,
                    ShortcutHint = "⌘K",
                },
            ],
        });

        Assert.Null(host.FindBySlot("arc-search-clear"));

        var inputEl = Assert.IsType<InputElement>(host.FindBySlot("arc-search-field"));
        host.Click(inputEl);
        host.TypeText("buttons");
        Assert.Equal("buttons", latest);

        var clearBtn = host.FindBySlot("arc-search-clear");
        Assert.NotNull(clearBtn);
        host.Click(clearBtn);

        Assert.Equal("", latest);
        Assert.Null(host.FindBySlot("arc-search-clear"));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void SearchField_And_SearchBox_EllipsizeOnlyThePlaceholder(bool useSearchBox)
    {
        using var host = new ArcTestHost(width: 480f, height: 160f);
        const string hint = "Mention step, variable, component, or sample";
        Node search = useSearchBox
            ? new SearchBox { Size = ControlSize.Small, Placeholder = hint }
            : new SearchField { Size = ControlSize.Small, Placeholder = hint };
        host.Mount(new Div
        {
            Style = "padding: 16px; background-color: white;",
            Children = [new Div { Style = "width: 220px;", Children = [search] }],
        });

        var wrapper = host.FindBySlot(useSearchBox ? "arc-field-frame" : "arc-input");
        Assert.NotNull(wrapper);
        var box = wrapper.BoundingRect;
        Assert.Equal(220f, box.Width, 0.5f);
        var input = Assert.IsType<InputElement>(host.FindBySlot(useSearchBox ? "arc-search-box-input" : "arc-search-field"));

        void AssertPlaceholder()
        {
            Assert.True(input.States.HasFlag(PseudoStates.PlaceholderShown));
            Assert.Equal(CssOverflow.Hidden, input.ComputedStyle!.OverflowX);
            Assert.Equal(CssTextOverflow.Ellipsis, input.ComputedStyle.TextOverflow);
        }

        AssertPlaceholder();
        using var bmp = host.RenderBitmap(Color.White);
        int y = (int)input.BoundingRect.Center.Y;
        for (int x = (int)MathF.Ceiling(box.Right); x < bmp.Width; x++)
            Assert.Equal(Color.White, bmp.GetPixel(x, y));

        host.Click(input);
        var query = new string('m', 40);
        host.TypeText(query);
        Assert.Equal(query, input.Value);
        Assert.Equal(CssOverflow.Visible, input.ComputedStyle!.OverflowX);
        Assert.Equal(CssTextOverflow.Clip, input.ComputedStyle.TextOverflow);
        host.KeyDown(input, PhysicalKey.ArrowLeft);
        Assert.Equal(query.Length - 1, input.SelectionFocus);

        var clear = host.FindBySlot(useSearchBox ? "arc-search-box-clear" : "arc-search-clear");
        Assert.NotNull(clear);
        host.Click(clear);
        Assert.Empty(input.Value);
        AssertPlaceholder();
    }

    [Fact]
    public void NumberField_ControlledNullable_DistinguishesEmptyFromZeroAndReplacesPendingDraft()
    {
        using var host = new ArcTestHost();
        var value = new State<double?>((double?)null);
        host.Mount(() => new NumberField
        {
            Value = value.Value,
            NullableValueChanged = next => value.Value = next,
            Invalid = value.Value is null,
            ShowSteppers = false,
        });
        var input = Assert.IsType<InputElement>(host.FindBySlot("arc-number-input"));
        Assert.Equal("", input.Value);
        Assert.Null(input.GetAttribute("aria-valuenow"));
        Assert.Equal("true", input.GetAttribute("aria-invalid"));
        host.Click(input);
        host.TypeText("0");
        Assert.Equal(0d, value.Peek());
        Assert.Equal("0", input.Value);
        host.KeyDown(input, PhysicalKey.Backspace);
        Assert.Null(value.Peek());
        host.TypeText("1.");
        Assert.Equal("1.", input.Value);
        Assert.Equal(1d, value.Peek());
        value.Value = 42d;
        host.Frame();
        Assert.Equal("42", input.Value);
        host.KeyDown(input, PhysicalKey.Enter);
        Assert.Equal(42d, value.Peek());
        value.Value = null;
        host.Frame();
        Assert.Equal("", input.Value);
        host.KeyDown(input, PhysicalKey.ArrowUp);
        Assert.Equal(1d, value.Peek());
    }

    [Fact]
    public void NumberField_StepsAndClampsWithinMinMax()
    {
        using var host = new ArcTestHost();
        double latest = 5;

        host.Mount(new Div
        {
            Class = "p-6 w-[240px]",
            Children =
            [
                new NumberField
                {
                    DefaultValue = 5,
                    Min = 0,
                    Max = 10,
                    Step = 3,
                    ValueChanged = v => latest = v,
                },
            ],
        });

        var inc = host.FindBySlot("arc-number-increment")!;
        var dec = host.FindBySlot("arc-number-decrement")!;
        var input = host.FindBySlot("arc-number-input")!;
        Assert.Equal("5", input.GetAttribute("aria-valuenow"));

        host.Click(inc);
        Assert.Equal(8, latest);
        Assert.Equal("8", input.GetAttribute("aria-valuenow"));

        host.Click(inc);
        Assert.Equal(10, latest);
        Assert.Equal("10", input.GetAttribute("aria-valuenow"));
        Assert.True(inc.IsDisabled);

        host.Click(dec);
        Assert.Equal(7, latest);
        host.KeyDown(input, PhysicalKey.Home);
        Assert.Equal(0, latest);
        Assert.True(dec.IsDisabled);
    }

    [Fact]
    public void NumberField_CanHideSteppersForCompactInputsAndStillStepByKeyboard()
    {
        using var host = new ArcTestHost();
        double latest = 192;

        host.Mount(new Div
        {
            Class = "flex items-center gap-1 w-[260px]",
            Children =
            [
                new NumberField
                {
                    Class = "w-14 shrink-0",
                    Size = ControlSize.Small,
                    ShowSteppers = false,
                    DefaultValue = 192,
                    Min = 0,
                    Max = 255,
                    Step = 1,
                    Format = "0",
                    ValueChanged = v => latest = v,
                },
            ],
        });

        var root = host.FindBySlot("arc-number-field")!;
        Assert.Equal("false", root.GetAttribute("data-steppers"));
        Assert.Null(host.FindBySlot("arc-number-decrement"));
        Assert.Null(host.FindBySlot("arc-number-increment"));

        var input = host.FindBySlot("arc-number-input")!;
        Assert.Equal("192", input.GetAttribute("aria-valuenow"));
        Assert.True(input.HasClass("w-full"));
        Assert.True(input.HasClass("py-0"));

        host.KeyDown(input, PhysicalKey.ArrowUp);
        Assert.Equal(193, latest);
        Assert.Equal("193", input.GetAttribute("aria-valuenow"));
    }

    [Fact]
    public void TagInput_AddsAndRemovesTags()
    {
        using var host = new ArcTestHost();
        IReadOnlyList<string> latest = ["alpha"];

        host.Mount(new Div
        {
            Class = "p-6 w-[400px]",
            Children =
            [
                new TagInput
                {
                    DefaultTags = ["alpha"],
                    TagsChanged = tags => latest = tags,
                },
            ],
        });

        Assert.Single(host.FindAllBySlot("arc-tag-pill"));

        var input = host.FindBySlot("arc-tag-input-control")!;
        host.Click(input);
        host.TypeText("beta");
        host.KeyDown(input, PhysicalKey.Enter);

        Assert.Equal<string>(new[] { "alpha", "beta" }, latest);
        Assert.Equal(2, host.FindAllBySlot("arc-tag-pill").Count);

        var removeAlpha = Assert.Single(host.FindAll(e => string.Equals(e.GetAttribute("aria-label"), "Remove alpha", StringComparison.Ordinal)));
        host.Click(removeAlpha);
        Assert.Equal<string>(new[] { "beta" }, latest);

        input = host.FindBySlot("arc-tag-input-control")!;
        host.KeyDown(input, PhysicalKey.Backspace);
        Assert.Empty(latest);
        Assert.Empty(host.FindAllBySlot("arc-tag-pill"));
    }

    // -------------------------------------------------------------------------
    // Selects, Combobox, ChipGroup
    // -------------------------------------------------------------------------

    [Fact]
    public void Select_OpensPortalAndSelectsOption()
    {
        using var host = new ArcTestHost();
        string? selected = null;

        host.Mount(new Div
        {
            Class = "p-10 w-[320px]",
            Children =
            [
                new Select
                {
                    Options = s_fruitOptions,
                    Placeholder = "Choose fruit",
                    ValueChanged = v => selected = v,
                },
            ],
        });

        var trigger = host.FindBySlot("arc-select-trigger")!;
        Assert.Contains("Choose fruit", trigger.TextContent, StringComparison.Ordinal);

        host.Click(trigger);
        var options = host.FindAllBySlot("arc-select-item");
        Assert.Equal(3, options.Count);

        host.Click(options[1]);
        host.AdvanceClock(400);

        Assert.Equal("banana", selected);
        Assert.Contains("Banana", host.FindBySlot("arc-select-trigger")!.TextContent, StringComparison.Ordinal);
        Assert.Empty(host.FindAllBySlot("arc-select-item"));
    }

    [Fact]
    public void Select_ReopenHighlight_MatchesSelectedWidthAndPosition_AndClearsStaleHighlightedAttr()
    {
        using var host = new ArcTestHost(width: 380f, height: 720f);
        var state = new State<string>("3");
        SelectOption[] opts =
        [
            new("1", "Alpine 3.20", "alpine:3.20"),
            new("2", "Debian 11", "debian:11-slim"),
            new("3", "Ubuntu 20.04", "ubuntu:20.04"),
            new("4", "Ubuntu 22.04", "ubuntu:22.04"),
            new("5", "Ubuntu 24.04", "ubuntu:24.04"),
        ];

        host.Mount(() => new Div
        {
            Class = "flex shrink-0 flex-col gap-2.5 overflow-x-hidden overflow-y-auto p-3",
            Children =
            [
                new Select
                {
                    Options = opts,
                    Value = state.Value,
                    ValueChanged = v => state.Value = v,
                    Size = ControlSize.Small,
                },
            ],
        });

        void AssertStableHighlightOnSelected(int expectedIndex)
        {
            var list = host.FindBySlot("arc-select-list")!;
            var items = host.FindAllBySlot("arc-select-item");
            var glider = host.FindBySlot("arc-list-highlight")!;
            Assert.Equal(5, items.Count);

            var listRect = list.BoundingRect;
            var itemRect = items[expectedIndex].BoundingRect;
            var gliderRect = glider.BoundingRect;

            // First-frame width must match the widened listbox row (not pre-Popper intrinsic width).
            Assert.InRange(Math.Abs(gliderRect.Width - itemRect.Width), 0f, 1.5f);
            Assert.InRange(Math.Abs(gliderRect.Height - itemRect.Height), 0f, 1.5f);
            Assert.True(itemRect.Width > 300f, $"Expected widened item width > 300px, got {itemRect.Width}");

            // InlineStyle must contain a single transform pointing directly to the selected item (no duplicate declarations, no glide jump).
            float expectedTop = itemRect.Top - listRect.Top;
            string inlineStyle = glider.InlineStyle ?? string.Empty;
            int firstTransform = inlineStyle.IndexOf("transform:", StringComparison.Ordinal);
            int lastTransform = inlineStyle.LastIndexOf("transform:", StringComparison.Ordinal);
            Assert.True(firstTransform >= 0 && firstTransform == lastTransform,
                $"Expected single transform declaration in glider.InlineStyle, got: {inlineStyle}");
            Assert.Equal("1", glider.GetStyleOverride("opacity"));
            Assert.Null(glider.GetAttribute("data-glide"));
            string expectedTranslate = FormattableString.Invariant($"translate(0px, {expectedTop:0.##}px)");
            Assert.Equal(expectedTranslate, glider.GetStyleOverride("transform"));

            // After arc-menu-in finishes, visual bounding rects of glider and selected item must align 1:1.
            host.AdvanceClock(650);
            host.Frame();
            var settledItemRect = items[expectedIndex].GetBoundingClientRect();
            var settledGliderRect = glider.GetBoundingClientRect();
            Assert.InRange(Math.Abs(settledGliderRect.Left - settledItemRect.Left), 0f, 1.5f);
            Assert.InRange(Math.Abs(settledGliderRect.Top - settledItemRect.Top), 0f, 1.5f);
            Assert.InRange(Math.Abs(settledGliderRect.Width - settledItemRect.Width), 0f, 1.5f);
            Assert.InRange(Math.Abs(settledGliderRect.Height - settledItemRect.Height), 0f, 1.5f);
        }

        // First open with Value="3" (index 2)
        host.Click(host.FindBySlot("arc-select-trigger")!);
        host.Frame();
        AssertStableHighlightOnSelected(expectedIndex: 2);

        // Hover item 0: only item 0 must have data-highlighted="true"; item 2 must be cleared to "false"
        var itemsOpen1 = host.FindAllBySlot("arc-select-item");
        host.MoveTo(itemsOpen1[0]);
        host.Frame();
        Assert.Equal("true", itemsOpen1[0].GetAttribute("data-highlighted"));
        Assert.Equal("false", itemsOpen1[2].GetAttribute("data-highlighted"));
        Assert.Equal(1, itemsOpen1.Count(el => el.GetAttribute("data-highlighted") == "true"));

        // Close with Escape
        host.KeyDown(host.FindBySlot("arc-select-list")!, PhysicalKey.Escape, "Escape");
        host.AdvanceClock(200);
        host.Frame();
        Assert.Empty(host.FindAllBySlot("arc-select-item"));

        // Reopen: highlight must snap directly to selected item 2 with full row width and no flicker/glide
        host.Click(host.FindBySlot("arc-select-trigger")!);
        host.Frame();
        AssertStableHighlightOnSelected(expectedIndex: 2);
        var itemsOpen2 = host.FindAllBySlot("arc-select-item");
        Assert.Equal("true", itemsOpen2[2].GetAttribute("data-highlighted"));
        Assert.Equal(1, itemsOpen2.Count(el => el.GetAttribute("data-highlighted") == "true"));
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void Combobox_FiltersOptionsAndSelectsMatch()
    {
        using var host = new ArcTestHost();
        string? selected = null;

        host.Mount(new Div
        {
            Class = "p-10 w-[320px]",
            Children =
            [
                new Combobox
                {
                    Options = s_fruitOptions,
                    ValueChanged = v => selected = v,
                },
            ],
        });

        var trigger = host.FindBySlot("arc-combobox-trigger")!;
        host.Click(trigger);

        var search = host.FindBySlot("arc-combobox-search")!;
        host.Click(search);
        host.TypeText("ban");

        var items = host.FindAllBySlot("arc-combobox-item");
        Assert.Single(items);
        Assert.Contains("Banana", items[0].TextContent, StringComparison.Ordinal);

        host.Click(items[0]);
        host.AdvanceClock(400);

        Assert.Equal("banana", selected);
        Assert.Contains("Banana", host.FindBySlot("arc-combobox-trigger")!.TextContent, StringComparison.Ordinal);
    }

    [Fact]
    public void ChipGroup_UpdatesSingleAndMultipleSelection()
    {
        using var host = new ArcTestHost();
        string? singleValue = null;
        IReadOnlyList<string> multiValues = Array.Empty<string>();

        host.Mount(new Div
        {
            Class = "flex flex-col gap-4 p-6",
            Children =
            [
                new ChipGroup
                {
                    Options = s_chipOptions,
                    ValueChanged = v => singleValue = v,
                },
                new ChipGroup
                {
                    Options = s_chipOptions,
                    Multiple = true,
                    ValuesChanged = vs => multiValues = vs,
                },
            ],
        });

        var groups = host.FindAllBySlot("arc-chip-group");
        Assert.Equal(2, groups.Count);

        var singleChips = groups[0].Children;
        host.Click(singleChips[1]);
        Assert.Equal("engineering", singleValue);
        Assert.Equal("on", groups[0].Children[1].GetAttribute("data-state"));

        var multiChips = groups[1].Children;
        host.Click(multiChips[0]);
        host.Click(multiChips[2]);
        Assert.Equal<string>(new[] { "design", "motion" }, multiValues);

        host.Click(groups[1].Children[0]);
        Assert.Equal<string>(new[] { "motion" }, multiValues);
    }

    // -------------------------------------------------------------------------
    // Sliders
    // -------------------------------------------------------------------------

    [Fact]
    public void Slider_MountsUpdatesAndRespondsToKeyboardArrows()
    {
        using var host = new ArcTestHost();
        double latest = 20;

        host.Mount(new Div
        {
            Class = "p-6 w-[360px]",
            Children =
            [
                new Slider
                {
                    DefaultValue = 20,
                    Min = 0,
                    Max = 100,
                    Step = 5,
                    ShowValue = true,
                    ValueChanged = v => latest = v,
                },
            ],
        });

        var control = host.FindBySlot("arc-slider-control")!;
        Assert.Equal("20", control.GetAttribute("aria-valuenow"));
        Assert.Equal("20", host.FindBySlot("arc-slider-value")!.TextContent);

        host.KeyDown(control, PhysicalKey.ArrowRight);
        Assert.Equal(25, latest);
        Assert.Equal("25", control.GetAttribute("aria-valuenow"));

        host.KeyDown(control, PhysicalKey.ArrowLeft);
        Assert.Equal(20, latest);

        host.KeyDown(control, PhysicalKey.End);
        Assert.Equal(100, latest);

        host.KeyDown(control, PhysicalKey.Home);
        Assert.Equal(0, latest);
    }

    [Fact]
    public void ElasticSlider_MountsUpdatesAndRespondsToKeyboardArrows()
    {
        using var host = new ArcTestHost();
        double latest = 40;

        host.Mount(new Div
        {
            Class = "p-6 w-[360px]",
            Children =
            [
                new ElasticSlider
                {
                    DefaultValue = 40,
                    Min = 0,
                    Max = 100,
                    Step = 10,
                    LeadingIcon = ArcIcons.Minus,
                    TrailingIcon = ArcIcons.Volume2,
                    ValueChanged = v => latest = v,
                },
            ],
        });

        Assert.NotNull(host.FindBySlot("arc-elastic-slider"));
        Assert.NotNull(host.FindBySlot("arc-elastic-slider-leading"));
        Assert.NotNull(host.FindBySlot("arc-elastic-slider-trailing"));

        var control = host.FindBySlot("arc-elastic-slider-control")!;
        Assert.Equal("40", control.GetAttribute("aria-valuenow"));

        host.KeyDown(control, PhysicalKey.ArrowRight);
        Assert.Equal(50, latest);
        Assert.Equal("50", control.GetAttribute("aria-valuenow"));

        host.KeyDown(control, PhysicalKey.ArrowDown);
        Assert.Equal(40, latest);
    }

    // -------------------------------------------------------------------------
    // Overlays & Menus
    // -------------------------------------------------------------------------

    [Fact]
    public void Dialog_OpensAndClosesViaPortal()
    {
        using var host = new ArcTestHost();
        var states = new List<bool>();

        host.Mount(new Div
        {
            Class = "p-10",
            Children =
            [
                new Dialog
                {
                    OpenChanged = open => states.Add(open),
                    Children =
                    [
                        new DialogTrigger { Children = ["Open Dialog"] },
                        new DialogContent
                        {
                            Children =
                            [
                                new DialogHeader
                                {
                                    Children =
                                    [
                                        new DialogTitle { Children = ["Confirm Action"] },
                                        new DialogDescription { Children = ["Proceed with deployment?"] },
                                    ],
                                },
                                new DialogFooter { Children = [new Button { Children = ["Confirm"] }] },
                            ],
                        },
                    ],
                },
            ],
        });

        Assert.Null(host.FindBySlot("arc-dialog-content"));

        host.Click(host.FindBySlot("arc-dialog-trigger")!);
        var content = host.FindBySlot("arc-dialog-content");
        Assert.NotNull(content);
        Assert.NotNull(host.Root.Overlay.LayerOf(content));
        Assert.Contains("Confirm Action", content.TextContent, StringComparison.Ordinal);

        host.Click(host.FindBySlot("arc-dialog-close")!);
        host.AdvanceClock(400);

        Assert.Null(host.FindBySlot("arc-dialog-content"));
        Assert.Equal<bool>(new[] { true, false }, states);
    }

    [Fact]
    public void Drawer_OpensInPortalAndClosesOnEscape()
    {
        using var host = new ArcTestHost();

        host.Mount(new Div
        {
            Class = "p-10",
            Children =
            [
                new Drawer
                {
                    Children =
                    [
                        new DrawerTrigger { Children = ["Open Drawer"] },
                        new DrawerContent
                        {
                            Side = DrawerSide.Left,
                            Children =
                            [
                                new DrawerHeader
                                {
                                    Children =
                                    [
                                        new DrawerTitle { Children = ["Inspector"] },
                                        new DrawerDescription { Children = ["Side panel details"] },
                                    ],
                                },
                                new DrawerFooter { Children = [new UIText("Footer")] },
                            ],
                        },
                    ],
                },
            ],
        });

        Assert.Null(host.FindBySlot("arc-drawer-content"));

        host.Click(host.FindBySlot("arc-drawer-trigger")!);
        var content = host.FindBySlot("arc-drawer-content");
        Assert.NotNull(content);
        Assert.Equal("left", content.GetAttribute("data-side"));
        Assert.NotNull(host.Root.Overlay.LayerOf(content));

        host.KeyDown(null, PhysicalKey.Escape);
        host.AdvanceClock(400);
        Assert.Null(host.FindBySlot("arc-drawer-content"));
    }

    [Fact]
    public void BottomSheet_OpensInPortalAndDismissesOnEscape()
    {
        using var host = new ArcTestHost();

        host.Mount(new Div
        {
            Class = "p-10",
            Children =
            [
                new BottomSheet
                {
                    Title = "Share Options",
                    Description = "Send link to collaborators",
                    Trigger = new Button { Children = ["Open Sheet"] },
                    Children = [new UIText("Sheet content")],
                },
            ],
        });

        Assert.Null(host.FindBySlot("arc-bottom-sheet"));

        var openSheetBtn = Assert.Single(host.FindAll(e => e.Tag == "button" && string.Equals(e.TextContent, "Open Sheet", StringComparison.Ordinal)));
        host.Click(openSheetBtn);
        var sheet = host.FindBySlot("arc-bottom-sheet");
        Assert.NotNull(sheet);
        Assert.NotNull(host.FindBySlot("arc-bottom-sheet-handle"));
        Assert.NotNull(host.Root.Overlay.LayerOf(sheet));
        Assert.Contains("Share Options", sheet.TextContent, StringComparison.Ordinal);

        host.KeyDown(null, PhysicalKey.Escape);
        host.AdvanceClock(400);
        Assert.Null(host.FindBySlot("arc-bottom-sheet"));
    }

    [Fact]
    public void Popover_TogglesPortalContentOnTriggerClick()
    {
        using var host = new ArcTestHost();

        host.Mount(new Div
        {
            Class = "p-16",
            Children =
            [
                new Popover
                {
                    Children =
                    [
                        new PopoverTrigger { Children = ["Details"] },
                        new PopoverContent { Children = [new UIText("Anchored popover body")] },
                    ],
                },
            ],
        });

        Assert.Null(host.FindBySlot("arc-popover-content"));

        var trigger = host.FindBySlot("arc-popover-trigger")!;
        host.Click(trigger);
        var content = host.FindBySlot("arc-popover-content");
        Assert.NotNull(content);
        Assert.NotNull(host.Root.Overlay.LayerOf(content));
        Assert.Contains("Anchored popover body", content.TextContent, StringComparison.Ordinal);

        host.Click(trigger);
        host.AdvanceClock(400);
        Assert.Null(host.FindBySlot("arc-popover-content"));
    }

    [Fact]
    public void Tooltip_OpensOnHoverDelayAndClosesOnPointerLeave()
    {
        using var host = new ArcTestHost();

        host.Mount(new Div
        {
            Class = "p-20",
            Children =
            [
                new Tooltip
                {
                    Content = "Helpful hint",
                    DelayMs = 200,
                    CloseDelayMs = 100,
                    Children = [new Button { Children = ["Hover me"] }],
                },
            ],
        });

        Assert.Null(host.FindBySlot("arc-tooltip-content"));

        var trigger = host.FindBySlot("arc-tooltip-trigger")!;
        host.MoveTo(trigger);
        host.AdvanceClock(250);

        var tip = host.FindBySlot("arc-tooltip-content");
        Assert.NotNull(tip);
        Assert.NotNull(host.Root.Overlay.LayerOf(tip));
        Assert.Contains("Helpful hint", tip.TextContent, StringComparison.Ordinal);

        host.MoveTo(new Point(900f, 680f));
        host.AdvanceClock(150);
        host.AdvanceClock(250);
        Assert.Null(host.FindBySlot("arc-tooltip-content"));
    }

    [Fact]
    public void DropdownMenu_OpensInvokesActionAndCloses()
    {
        using var host = new ArcTestHost();
        int duplicateCalls = 0;

        host.Mount(new Div
        {
            Class = "p-12",
            Children =
            [
                new DropdownMenu
                {
                    Trigger = new Button { Children = ["Actions"] },
                    Items =
                    [
                        new ArcMenuItem(Id: "dup", Label: "Duplicate", Shortcut: "⌘D", OnClick: () => duplicateCalls++),
                        ArcMenuItem.Separator("sep"),
                        new ArcMenuItem(Id: "del", Label: "Delete", Danger: true),
                    ],
                },
            ],
        });

        Assert.Null(host.FindBySlot("arc-menu-content"));

        var actionsBtn = Assert.Single(host.FindAll(e => e.Tag == "button" && string.Equals(e.TextContent, "Actions", StringComparison.Ordinal)));
        host.Click(actionsBtn);
        var menu = host.FindBySlot("arc-menu-content");
        Assert.NotNull(menu);
        Assert.NotNull(host.Root.Overlay.LayerOf(menu));

        var items = host.FindAllBySlot("arc-menu-item");
        Assert.Equal(2, items.Count);
        host.Click(items[0]);
        host.AdvanceClock(400);

        Assert.Equal(1, duplicateCalls);
        Assert.Null(host.FindBySlot("arc-menu-content"));
    }

    // -------------------------------------------------------------------------
    // Messages: Alert, ToastStore + ToastStack, AnnouncementBar
    // -------------------------------------------------------------------------

    [Fact]
    public void Alert_RendersToneAndDismissesOnClick()
    {
        using var host = new ArcTestHost();
        bool dismissed = false;

        host.Mount(new Div
        {
            Class = "p-6 w-[480px]",
            Children =
            [
                new Alert
                {
                    Tone = AlertTone.Warning,
                    Title = "Disk almost full",
                    Description = "Free up space before deploying.",
                    Dismissible = true,
                    OnDismiss = () => dismissed = true,
                },
            ],
        });

        var alert = host.FindBySlot("arc-alert");
        Assert.NotNull(alert);
        Assert.Equal("warning", alert.GetAttribute("data-tone"));
        Assert.Contains("Disk almost full", alert.TextContent, StringComparison.Ordinal);

        var dismissBtn = host.FindAll(e => string.Equals(e.GetAttribute("aria-label"), "Dismiss alert", StringComparison.Ordinal)).Single();
        host.Click(dismissBtn);

        Assert.True(dismissed);
        Assert.Null(host.FindBySlot("arc-alert"));
    }

    [Fact]
    public void ToastStore_And_ToastStack_ShowManualDismissAndAutoDismissViaClock()
    {
        using var host = new ArcTestHost();
        var store = new ToastStore();

        host.Mount(new Div
        {
            Class = "p-6",
            Children = [new ToastStack { Store = store, Position = ToastPosition.BottomRight }],
        });

        Assert.Null(host.FindBySlot("arc-toast-stack"));

        store.Show("Saved", "Changes persisted", ToastTone.Success, durationMs: 2500);
        string stickyId = store.Show("Pinned", "Stays until dismissed", ToastTone.Info, durationMs: 0);
        host.Frame();

        Assert.NotNull(host.FindBySlot("arc-toast-stack"));
        Assert.Equal(2, host.FindAllBySlot("arc-toast").Count);

        store.Dismiss(stickyId);
        host.Frame();
        var remaining = host.FindAllBySlot("arc-toast");
        Assert.Single(remaining);
        Assert.Contains("Saved", remaining[0].TextContent, StringComparison.Ordinal);

        host.AdvanceClock(2500);
        Assert.Empty(store.Peek());
        Assert.Null(host.FindBySlot("arc-toast-stack"));
    }

    [Fact]
    public void AnnouncementBar_InvokesActionAndDismisses()
    {
        using var host = new ArcTestHost();
        bool actionClicked = false;
        bool dismissed = false;

        host.Mount(new AnnouncementBar
        {
            Badge = "New",
            Message = "AwA.Arc v0.1 is live",
            ActionLabel = "Read notes",
            OnAction = () => actionClicked = true,
            OnDismiss = () => dismissed = true,
        });

        var bar = host.FindBySlot("arc-announcement-bar");
        Assert.NotNull(bar);
        Assert.Contains("AwA.Arc v0.1 is live", bar.TextContent, StringComparison.Ordinal);

        var actionBtn = host.FindAll(e => e.Tag == "button" && e.TextContent.Contains("Read notes", StringComparison.Ordinal)).Single();
        host.Click(actionBtn);
        Assert.True(actionClicked);

        var dismissBtn = host.FindAll(e => string.Equals(e.GetAttribute("aria-label"), "Dismiss announcement", StringComparison.Ordinal)).Single();
        host.Click(dismissBtn);
        Assert.True(dismissed);
        Assert.Null(host.FindBySlot("arc-announcement-bar"));
    }

    // -------------------------------------------------------------------------
    // Progress, Skeleton, Stepper, Countdown, UsageMeter, Avatars, Badge, Cards
    // -------------------------------------------------------------------------

    [Fact]
    public void Progress_Skeleton_Stepper_And_UsageMeter_RenderAndInteract()
    {
        using var host = new ArcTestHost();
        int clickedStep = -1;

        host.Mount(new Div
        {
            Class = "flex flex-col gap-4 p-6 w-[600px]",
            Children =
            [
                new Progress { Value = 65, Max = 100, Label = "Upload", ShowLabel = true, Tone = ProgressTone.Success },
                new Progress { Indeterminate = true },
                new Skeleton { Shape = SkeletonShape.Text, Lines = 3 },
                new Skeleton { Shape = SkeletonShape.Circle, Width = "40px" },
                new Stepper { Steps = s_steps, ActiveIndex = 1, OnStepClick = idx => clickedStep = idx },
                new UsageMeter { Label = "Storage", Used = 95, Total = 100, Unit = "GB" },
                new UsageMeter { Label = "Bandwidth", Used = 800, Total = 1000, FormatBytes = true },
            ],
        });

        var progressBars = host.FindAllBySlot("arc-progress");
        Assert.Equal(4, progressBars.Count); // 2 standalone + 2 embedded inside UsageMeter
        Assert.Contains("65%", progressBars[0].TextContent, StringComparison.Ordinal);
        Assert.Equal("true", progressBars[1].GetAttribute("data-indeterminate"));

        var tracks = host.FindAllBySlot("arc-progress-track");
        Assert.Equal("65", tracks[0].GetAttribute("aria-valuenow"));

        Assert.Equal(2, host.FindAllBySlot("arc-skeleton").Count);

        var stepButtons = host.FindAll(e => e.Tag == "button" && e.GetAttribute("data-status") is not null);
        Assert.Equal(3, stepButtons.Count);
        Assert.Equal("completed", stepButtons[0].GetAttribute("data-status"));
        Assert.Equal("active", stepButtons[1].GetAttribute("data-status"));
        Assert.Equal("pending", stepButtons[2].GetAttribute("data-status"));
        host.Click(stepButtons[2]);
        Assert.Equal(2, clickedStep);

        var meters = host.FindAllBySlot("arc-usage-meter");
        Assert.Equal(2, meters.Count);
        Assert.Equal("danger", meters[0].GetAttribute("data-tone"));
        Assert.Equal("warning", meters[1].GetAttribute("data-tone"));
    }

    [Fact]
    public void Countdown_TicksDownAndCompletesWithManualUIClock()
    {
        using var host = new ArcTestHost();
        bool completed = false;

        host.Mount(new Div
        {
            Class = "p-6",
            Children =
            [
                new Countdown
                {
                    Duration = TimeSpan.FromSeconds(5),
                    AutoStart = true,
                    ShowControls = true,
                    OnCompleted = () => completed = true,
                },
            ],
        });

        var countdown = host.FindBySlot("arc-countdown")!;
        Assert.Equal("true", countdown.GetAttribute("data-running"));
        var segments = host.FindAllBySlot("arc-countdown-segment");
        Assert.Equal(2, segments.Count);
        Assert.Contains("05", segments[1].TextContent, StringComparison.Ordinal);

        host.AdvanceClock(2000);
        segments = host.FindAllBySlot("arc-countdown-segment");
        Assert.Contains("03", segments[1].TextContent, StringComparison.Ordinal);
        Assert.False(completed);

        host.AdvanceClock(3500);
        segments = host.FindAllBySlot("arc-countdown-segment");
        Assert.Contains("00", segments[1].TextContent, StringComparison.Ordinal);
        Assert.Equal("false", host.FindBySlot("arc-countdown")!.GetAttribute("data-running"));
        Assert.True(completed);
    }

    [Fact]
    public void Avatar_AvatarGroup_Badge_Card_MetricCard_And_EmptyState_RenderProperly()
    {
        using var host = new ArcTestHost(height: 1200f);
        int cardClicks = 0;
        int emptyActions = 0;

        host.Mount(new Div
        {
            Class = "flex flex-col gap-4 p-6 w-[600px]",
            Children =
            [
                new Avatar { Name = "Ada Lovelace", Status = PresenceStatus.Online },
                new AvatarGroup { Items = s_avatarItems, Max = 3 },
                new Badge { Variant = BadgeVariant.Success, ShowDot = true, Children = ["Healthy"] },
                new Card
                {
                    Elevated = true,
                    OnClick = _ => cardClicks++,
                    Children =
                    [
                        new CardHeader
                        {
                            Children =
                            [
                                new CardTitle { Children = ["Release Summary"] },
                                new CardDescription { Children = ["Latest build status"] },
                            ],
                        },
                        new CardContent { Children = [new UIText("All green")] },
                        new CardFooter { Children = [new UIText("Updated just now")] },
                    ],
                },
                new MetricCard
                {
                    Label = "Active Users",
                    Value = "12,480",
                    Delta = "+14.2%",
                    DeltaPositive = true,
                    Subtext = "vs last 30 days",
                },
                new EmptyState
                {
                    Title = "No deployments",
                    Description = "Create your first deployment to get started.",
                    ActionLabel = "New Deployment",
                    OnAction = () => emptyActions++,
                },
            ],
        });

        var avatars = host.FindAllBySlot("arc-avatar");
        Assert.Equal(4, avatars.Count); // 1 standalone + 3 visible inside AvatarGroup
        Assert.Contains("AL", avatars[0].TextContent, StringComparison.Ordinal);
        Assert.Equal("online", host.FindBySlot("arc-avatar-status")!.GetAttribute("data-status"));
        Assert.Equal("+2", host.FindBySlot("arc-avatar-overflow")!.TextContent);

        var badge = host.FindBySlot("arc-badge")!;
        Assert.Equal("success", badge.GetAttribute("data-variant"));
        Assert.Contains("Healthy", badge.TextContent, StringComparison.Ordinal);

        var card = host.FindBySlot("arc-card")!;
        Assert.Equal("true", card.GetAttribute("data-interactive"));
        host.Click(card);
        Assert.Equal(1, cardClicks);

        var metric = host.FindBySlot("arc-metric-card")!;
        Assert.Contains("12,480", metric.TextContent, StringComparison.Ordinal);
        Assert.Contains("+14.2%", host.FindBySlot("arc-metric-delta")!.TextContent, StringComparison.Ordinal);

        var emptyState = host.FindBySlot("arc-empty-state")!;
        Assert.Contains("No deployments", emptyState.TextContent, StringComparison.Ordinal);
        var cta = host.FindAll(e => e.Tag == "button" && e.TextContent.Contains("New Deployment", StringComparison.Ordinal)).Single();
        host.Click(cta);
        Assert.Equal(1, emptyActions);
    }

    // -------------------------------------------------------------------------
    // Pickers & Editors
    // -------------------------------------------------------------------------

    [Fact]
    public void Calendar_SelectsDateAndNavigatesMonths()
    {
        using var host = new ArcTestHost();
        DateOnly? picked = null;

        host.Mount(new Div
        {
            Class = "p-6",
            Children =
            [
                new Calendar
                {
                    DisplayMonth = new DateOnly(2025, 6, 1),
                    SelectedDateChanged = d => picked = d,
                },
            ],
        });

        var day15 = host.FindAllBySlot("arc-calendar-day")
            .Single(e => e.GetAttribute("data-outside-month") is null && string.Equals(e.TextContent, "15", StringComparison.Ordinal));
        host.Click(day15);

        Assert.Equal(new DateOnly(2025, 6, 15), picked);

        var selectedDay = host.FindAllBySlot("arc-calendar-day")
            .Single(e => string.Equals(e.GetAttribute("data-selected"), "true", StringComparison.Ordinal));
        Assert.Equal("15", selectedDay.TextContent);

        var nextMonth = host.FindAll(e => string.Equals(e.GetAttribute("aria-label"), "Next month", StringComparison.Ordinal)).Single();
        host.Click(nextMonth);
        Assert.Contains("2025", host.FindBySlot("arc-calendar")!.GetAttribute("aria-label") ?? "", StringComparison.Ordinal);
    }

    [Fact]
    public void DatePicker_OpensPopoverAndSelectsDate()
    {
        using var host = new ArcTestHost();
        DateOnly? picked = null;

        host.Mount(new Div
        {
            Class = "p-10 w-[300px]",
            Children =
            [
                new DatePicker
                {
                    DefaultDate = new DateOnly(2025, 6, 10),
                    SelectedDateChanged = d => picked = d,
                },
            ],
        });

        var trigger = host.FindBySlot("arc-date-picker-trigger")!;
        Assert.Contains("2025-06-10", trigger.TextContent, StringComparison.Ordinal);

        host.Click(trigger);
        var day18 = host.FindAllBySlot("arc-calendar-day")
            .Single(e => e.GetAttribute("data-outside-month") is null && string.Equals(e.TextContent, "18", StringComparison.Ordinal));
        host.Click(day18);
        host.AdvanceClock(400);

        Assert.Equal(new DateOnly(2025, 6, 18), picked);
        Assert.Contains("2025-06-18", host.FindBySlot("arc-date-picker-trigger")!.TextContent, StringComparison.Ordinal);
    }

    [Fact]
    public void ColorPicker_SelectsSwatchAndShowsOklchInfo()
    {
        using var host = new ArcTestHost();
        Color? selectedColor = null;

        host.Mount(new Div
        {
            Class = "p-6",
            Children =
            [
                new ColorPicker
                {
                    DefaultColor = ArcPalette.GetSeed(ArcAccentPreset.Blue),
                    ColorChanged = c => selectedColor = c,
                },
            ],
        });

        var picker = host.FindBySlot("arc-color-picker")!;
        Assert.Contains("OKLCH", picker.TextContent, StringComparison.Ordinal);

        var swatches = host.FindAllBySlot("arc-color-swatch");
        Assert.Equal(8, swatches.Count);

        host.Click(swatches[1]); // Violet
        Assert.Equal(ArcPalette.GetSeed(ArcAccentPreset.Violet), selectedColor);

        swatches = host.FindAllBySlot("arc-color-swatch");
        Assert.Equal("true", swatches[1].GetAttribute("data-selected"));
    }

    [Fact]
    public void FileDropzone_DisplaysFilesRemovesItemAndInvokesBrowse()
    {
        using var host = new ArcTestHost();
        var files = new State<IReadOnlyList<DroppedFileInfo>>(new DroppedFileInfo[]
        {
            new("report.pdf", 2048, "application/pdf"),
            new("logo.png", 4096, "image/png"),
        });
        int browseClicks = 0;

        host.Mount(() => new Div
        {
            Class = "p-6 w-[480px]",
            Children =
            [
                new FileDropzone
                {
                    Files = files.Value,
                    FilesChanged = next => files.Value = next,
                    OnBrowseClick = () => browseClicks++,
                },
            ],
        });

        Assert.Equal(2, host.FindAllBySlot("arc-file-dropzone-item").Count);

        var removeReport = host.FindAll(e => string.Equals(e.GetAttribute("aria-label"), "Remove report.pdf", StringComparison.Ordinal)).Single();
        host.Click(removeReport);

        Assert.Single(files.Peek());
        Assert.Equal("logo.png", files.Peek()[0].Name);
        Assert.Single(host.FindAllBySlot("arc-file-dropzone-item"));

        host.Click(host.FindBySlot("arc-file-dropzone-area")!);
        Assert.Equal(1, browseClicks);
    }

    [Fact]
    public void SignaturePad_CapturesStrokeUndoesAndRendersPixels()
    {
        using var host = new ArcTestHost(600, 320);
        int changeCount = 0;

        host.Mount(new Div
        {
            Class = "p-6",
            Children =
            [
                new SignaturePad
                {
                    Width = 360,
                    Height = 140,
                    OnChanged = () => changeCount++,
                },
            ],
        });

        var pad = host.FindBySlot("arc-signature-pad")!;
        Assert.Contains("Sign here", pad.TextContent, StringComparison.Ordinal);

        var surface = host.FindAll(e => string.Equals(e.GetAttribute("aria-label"), "Signature canvas", StringComparison.Ordinal)).Single();
        var rect = surface.GetBoundingClientRect();

        host.PointerDown(new Point(rect.Left + 24f, rect.Top + 40f));
        host.PointerMove(new Point(rect.Left + 90f, rect.Top + 75f));
        host.PointerMove(new Point(rect.Left + 160f, rect.Top + 45f));
        host.PointerUp(new Point(rect.Left + 160f, rect.Top + 45f));

        Assert.Equal(1, changeCount);
        Assert.Contains("1 stroke", host.FindBySlot("arc-signature-pad")!.TextContent, StringComparison.Ordinal);

        using (var bmp = host.RenderBitmap(Color.White))
        {
            Assert.True(ArcTestHost.CountNonColorPixels(bmp, Color.White) > 0);
        }

        var undoBtn = host.FindAll(e => e.Tag == "button" && string.Equals(e.TextContent, "Undo", StringComparison.Ordinal)).Single();
        host.Click(undoBtn);
        Assert.Equal(2, changeCount);
        Assert.Contains("Sign here", host.FindBySlot("arc-signature-pad")!.TextContent, StringComparison.Ordinal);
    }

    // -------------------------------------------------------------------------
    // Charts (SoftwareRenderBackend pixel verification)
    // -------------------------------------------------------------------------

    [Fact]
    public void Charts_RenderViaSoftwareBackendWithoutThrowingAndProduceNonEmptyPixels()
    {
        var chartCases = new (string Name, Func<Node> Build)[]
        {
            ("AnimatedCounter", () => new AnimatedCounter { Value = 4280, Prefix = "$", Suffix = " USD" }),
            ("Sparkline", () => new Sparkline { Values = s_sparkValues, Width = 180, Height = 48 }),
            ("BarChart", () => new BarChart { Data = s_chartData, Width = 360, Height = 180 }),
            ("LineChart", () => new LineChart { Series = s_lineSeries, Labels = s_lineLabels, Width = 380, Height = 180 }),
            ("DonutChart", () => new DonutChart { Data = s_chartData, Size = 160, CenterLabel = "Total" }),
            ("Gauge", () => new Gauge { Value = 74, Min = 0, Max = 100, Unit = "%", Label = "CPU", Size = 160 }),
        };

        foreach (var (_, build) in chartCases)
        {
            using var host = new ArcTestHost(640, 360);
            host.Mount(new Div
            {
                Class = "p-6 bg-background",
                Children = [build()],
            });

            using var bmp = host.RenderBitmap(Color.White);
            Assert.True(ArcTestHost.CountNonColorPixels(bmp, Color.White) > 0);
        }
    }

    // -------------------------------------------------------------------------
    // Tables, CodeBlock, JsonViewer, TreeView, Timeline, CommentThread
    // -------------------------------------------------------------------------

    [Fact]
    public void Table_SortsColumnsAndSelectsRows()
    {
        using var host = new ArcTestHost();
        int selectedRow = -1;

        host.Mount(new Div
        {
            Class = "p-6 w-[560px]",
            Children =
            [
                new Table
                {
                    Columns = s_tableColumns,
                    Rows = s_tableRows,
                    SelectedIndexChanged = idx => selectedRow = idx,
                },
            ],
        });

        var headerButtons = host.FindBySlot("arc-table-header")!.Children;
        Assert.Equal(2, headerButtons.Count);

        // First click: sort Name ascending (Alice, Bob, Charlie)
        host.Click(headerButtons[0]);
        var rows = host.FindAllBySlot("arc-table-row");
        Assert.Equal(3, rows.Count);
        Assert.Contains("Alice", rows[0].TextContent, StringComparison.Ordinal);
        Assert.Contains("Bob", rows[1].TextContent, StringComparison.Ordinal);
        Assert.Contains("Charlie", rows[2].TextContent, StringComparison.Ordinal);

        // Second click: sort Name descending (Charlie, Bob, Alice)
        host.Click(host.FindBySlot("arc-table-header")!.Children[0]);
        rows = host.FindAllBySlot("arc-table-row");
        Assert.Contains("Charlie", rows[0].TextContent, StringComparison.Ordinal);
        Assert.Contains("Alice", rows[2].TextContent, StringComparison.Ordinal);

        // Click first visible row ("Charlie", originalIndex 0)
        host.Click(rows[0]);
        Assert.Equal(0, selectedRow);
    }

    private sealed class RecordingClipboard : Clipboard
    {
        public string? Text { get; private set; }

        public override ClipboardFormats SupportedFormats => ClipboardFormats.Text;

        public override Task<string?> GetTextAsync() => Task.FromResult(Text);

        public override Task<bool> SetTextAsync(string text)
        {
            Text = text;
            return Task.FromResult(true);
        }
    }

    [Fact]
    public void CodeBlock_RendersLinesAndCopyFeedbackResetsWithClock()
    {
        using var host = new ArcTestHost();
        string? copiedPayload = null;

        host.Mount(new Div
        {
            Class = "p-6 w-[520px]",
            Children =
            [
                new CodeBlock
                {
                    FileName = "Program.cs",
                    Language = "csharp",
                    Code = "var x = 1;\nConsole.WriteLine(x);",
                    OnCopy = code => copiedPayload = code,
                },
            ],
        });

        var block = host.FindBySlot("arc-code-block")!;
        Assert.Contains("Program.cs", block.TextContent, StringComparison.Ordinal);
        Assert.Contains("Console.WriteLine(x);", block.TextContent, StringComparison.Ordinal);

        var copyBtn = host.FindAll(e => string.Equals(e.GetAttribute("aria-label"), "Copy code", StringComparison.Ordinal)).Single();
        var clipboard = new RecordingClipboard();
        host.Root.Input.Clipboard = clipboard;
        host.Click(copyBtn);
        Assert.Equal("var x = 1;\nConsole.WriteLine(x);", clipboard.Text);
        Assert.Equal("var x = 1;\nConsole.WriteLine(x);", copiedPayload);
        Assert.Contains("Copied", host.FindBySlot("arc-code-block-header")!.TextContent, StringComparison.Ordinal);

        host.AdvanceClock(2000);
        Assert.Contains("Copy", host.FindBySlot("arc-code-block-header")!.TextContent, StringComparison.Ordinal);
        Assert.DoesNotContain("Copied", host.FindBySlot("arc-code-block-header")!.TextContent, StringComparison.Ordinal);
    }

    [Fact]
    public void JsonViewer_ParsesJsonAndExpandsCollapsesBranches()
    {
        using var host = new ArcTestHost();

        host.Mount(new Div
        {
            Class = "p-6 w-[520px]",
            Children =
            [
                new JsonViewer
                {
                    Json = """{"name":"Arc","meta":{"version":1,"tags":["ui","motion"]}}""",
                    InitialExpandDepth = 2,
                },
            ],
        });

        var viewer = host.FindBySlot("arc-json-viewer")!;
        Assert.Contains("\"name\"", viewer.TextContent, StringComparison.Ordinal);
        Assert.Contains("\"version\"", viewer.TextContent, StringComparison.Ordinal);
        Assert.DoesNotContain("\"motion\"", viewer.TextContent, StringComparison.Ordinal);

        // Expand nested "tags" array (collapsed at depth 2)
        var tagsToggle = host.FindAll(e => e.Tag == "button" && e.TextContent.Contains("\"tags\"", StringComparison.Ordinal)).Single();
        Assert.Equal("false", tagsToggle.GetAttribute("aria-expanded"));
        host.Click(tagsToggle);

        Assert.Contains("\"motion\"", host.FindBySlot("arc-json-viewer")!.TextContent, StringComparison.Ordinal);

        // Collapse "meta" object and wait for smooth accordion height collapse to settle
        var metaToggle = host.FindAll(e => e.Tag == "button" && e.TextContent.Contains("\"meta\"", StringComparison.Ordinal)).Single();
        host.Click(metaToggle);
        host.AdvanceClock(650);

        Assert.DoesNotContain("\"version\"", host.FindBySlot("arc-json-viewer")!.TextContent, StringComparison.Ordinal);
    }

    [Fact]
    public void TreeView_SelectsAndTogglesNestedNodes()
    {
        using var host = new ArcTestHost();
        string? selectedId = null;

        host.Mount(new Div
        {
            Class = "p-6 w-[360px]",
            Children =
            [
                new TreeView
                {
                    Items = s_treeItems,
                    SelectedIdChanged = id => selectedId = id,
                },
            ],
        });

        var items = host.FindAllBySlot("arc-tree-item");
        Assert.Equal(2, items.Count);
        Assert.Equal("false", items[0].GetAttribute("aria-expanded"));

        host.Click(items[0]);
        Assert.Equal("src", selectedId);

        items = host.FindAllBySlot("arc-tree-item");
        Assert.Equal(4, items.Count);
        Assert.Equal("true", items[0].GetAttribute("aria-expanded"));

        host.Click(items[0]);
        Assert.Equal(2, host.FindAllBySlot("arc-tree-item").Count);
    }

    [Fact]
    public void Timeline_And_CommentThread_RenderAndSubmitReply()
    {
        using var host = new ArcTestHost();
        (string ParentId, string Text)? submittedReply = null;

        var comments = new CommentItem[]
        {
            new("c1", "Ada Lovelace", "2m ago", "Looks super clean!",
                Replies: [new CommentItem("c2", "Grace Hopper", "1m ago", "Agreed.")]),
        };

        host.Mount(new Div
        {
            Class = "flex flex-col gap-6 p-6 w-[560px]",
            Children =
            [
                new Timeline { Items = s_timelineItems },
                new CommentThread
                {
                    Comments = comments,
                    OnReply = (id, text) => submittedReply = (id, text),
                },
            ],
        });

        Assert.Equal(3, host.FindAllBySlot("arc-timeline-item").Count);
        Assert.Equal(2, host.FindAllBySlot("arc-comment-item").Count);

        var replyButtons = host.FindAll(e => e.Tag == "button" && string.Equals(e.TextContent, "Reply", StringComparison.Ordinal));
        Assert.NotEmpty(replyButtons);
        host.Click(replyButtons[0]);

        var replyInput = Assert.Single(host.FindAll(e => e is InputElement));
        host.Click(replyInput);
        host.TypeText("Ship it!");

        var sendBtn = Assert.Single(host.FindAll(e => e.Tag == "button" && string.Equals(e.TextContent, "Send", StringComparison.Ordinal)));
        host.Click(sendBtn);

        Assert.Equal(("c1", "Ship it!"), submittedReply);
    }

    // -------------------------------------------------------------------------
    // Media & Text Effects
    // -------------------------------------------------------------------------

    [Fact]
    public void Carousel_NavigatesWithArrowsAndKeyboard()
    {
        using var host = new ArcTestHost();
        int latestIndex = 0;

        host.Mount(new Div
        {
            Class = "p-6 w-[480px]",
            Children =
            [
                new Carousel
                {
                    Slides =
                    [
                        new Div { Class = "p-8", Children = [new UIText("Slide One")] },
                        new Div { Class = "p-8", Children = [new UIText("Slide Two")] },
                        new Div { Class = "p-8", Children = [new UIText("Slide Three")] },
                    ],
                    CurrentIndexChanged = i => latestIndex = i,
                },
            ],
        });

        Assert.Contains("Slide One", host.FindBySlot("arc-carousel-slide")!.TextContent, StringComparison.Ordinal);

        var nextBtn = host.FindAll(e => string.Equals(e.GetAttribute("aria-label"), "Next slide", StringComparison.Ordinal)).Single();
        host.Click(nextBtn);
        Assert.Equal(1, latestIndex);
        Assert.Contains("Slide Two", host.FindBySlot("arc-carousel-slide")!.TextContent, StringComparison.Ordinal);

        var carousel = host.FindBySlot("arc-carousel")!;
        host.KeyDown(carousel, PhysicalKey.ArrowLeft);
        Assert.Equal(0, latestIndex);
        Assert.Contains("Slide One", host.FindBySlot("arc-carousel-slide")!.TextContent, StringComparison.Ordinal);
    }

    [Fact]
    public void ImageCompare_AdjustsSplitPositionViaKeyboard()
    {
        using var host = new ArcTestHost();

        host.Mount(new Div
        {
            Class = "p-6 w-[480px]",
            Children =
            [
                new ImageCompare
                {
                    InitialPosition = 0.5,
                    Before = new Div { Class = "w-full h-full bg-surface-muted" },
                    After = new Div { Class = "w-full h-full bg-accent-subtle" },
                },
            ],
        });

        var compare = host.FindBySlot("arc-image-compare")!;
        Assert.Equal("50", compare.GetAttribute("aria-valuenow"));

        host.KeyDown(compare, PhysicalKey.ArrowRight);
        Assert.Equal("55", compare.GetAttribute("aria-valuenow"));

        host.KeyDown(compare, PhysicalKey.Home);
        Assert.Equal("0", compare.GetAttribute("aria-valuenow"));

        host.KeyDown(compare, PhysicalKey.End);
        Assert.Equal("100", compare.GetAttribute("aria-valuenow"));
    }

    [Fact]
    public void TextShimmer_TextReveal_And_TextMorph_AnimateWithClock()
    {
        using var host = new ArcTestHost();
        var morphText = new State<string>("Hello old world");

        host.Mount(() => new Div
        {
            Class = "flex flex-col gap-4 p-6",
            Children =
            [
                new TextShimmer { Text = "Thinking..." },
                new TextReveal { Text = "One Two Three", StaggerMs = 50 },
                new TextMorph { Text = morphText.Value },
            ],
        });

        var shimmer = host.FindBySlot("arc-text-shimmer")!;
        Assert.Equal("Thinking...", shimmer.TextContent);
        Assert.True(shimmer.HasClass("animate-arc-shimmer"));

        // TextReveal starts hidden at 0 words, then reveals all 3 words as clock advances
        var reveal = host.FindBySlot("arc-text-reveal")!;
        Assert.Contains(reveal.Children, c => c.HasClass("opacity-0"));
        host.AdvanceClock(250);
        reveal = host.FindBySlot("arc-text-reveal")!;
        Assert.DoesNotContain(reveal.Children, c => c.HasClass("opacity-0"));

        // TextMorph highlights inserted word then settles after 360ms + 260ms
        morphText.Value = "Hello new world";
        host.Frame();
        var inserted = host.FindAll(e => string.Equals(e.GetAttribute("data-diff"), "insert", StringComparison.Ordinal));
        Assert.NotEmpty(inserted);
        Assert.Contains("new", inserted[0].TextContent, StringComparison.Ordinal);

        host.AdvanceClock(700);
        Assert.Empty(host.FindAll(e => string.Equals(e.GetAttribute("data-diff"), "insert", StringComparison.Ordinal)));
        Assert.Equal("Hello new world", host.FindBySlot("arc-text-morph")!.TextContent);
    }

    // -------------------------------------------------------------------------
    // Runtime Theme Switching (CSS custom properties + pixel diff)
    // -------------------------------------------------------------------------

    [Fact]
    public void ArcThemeManager_RuntimeSwitch_UpdatesRootCssVariablesAndRenderedPixels()
    {
        using var host = new ArcTestHost(480, 320);

        host.Mount(new Div
        {
            Class = "w-full h-full bg-background text-foreground p-6 flex flex-col gap-4",
            Children =
            [
                new Card
                {
                    Children =
                    [
                        new CardHeader
                        {
                            Children =
                            [
                                new CardTitle { Children = ["Theme Check"] },
                                new CardDescription { Children = ["Light vs Dark raster verification"] },
                            ],
                        },
                        new CardContent
                        {
                            Children =
                            [
                                new Div
                                {
                                    Class = "flex items-center gap-3",
                                    Children =
                                    [
                                        new Badge { Variant = BadgeVariant.Accent, Children = ["Accent"] },
                                        new Button { Variant = ButtonVariant.Primary, Children = ["Action"] },
                                    ],
                                },
                            ],
                        },
                    ],
                },
            ],
        });

        string? lightBg = host.Root.RootElement.GetStyleOverride("--arc-background");
        string? lightAccent = host.Root.RootElement.GetStyleOverride("--arc-accent");
        Assert.Equal("#ffffff", lightBg, ignoreCase: true);
        Assert.Equal("#353535", lightAccent, ignoreCase: true);
        Assert.Equal("light", host.Root.RootElement.GetAttribute("data-arc-theme"));
        Assert.Equal("neutral", host.Root.RootElement.GetAttribute("data-arc-accent"));

        using var lightBitmap = host.RenderBitmap(Color.White);

        ArcThemeManager.Apply(t => t.Dark().Accent(ArcAccentPreset.Violet).SquareCorners());
        host.Frame();

        string? darkBg = host.Root.RootElement.GetStyleOverride("--arc-background");
        string? darkAccent = host.Root.RootElement.GetStyleOverride("--arc-accent");
        string? squareRadius = host.Root.RootElement.GetStyleOverride("--arc-radius-control");
        Assert.Equal("#141414", darkBg, ignoreCase: true);
        Assert.Equal("#a78bff", darkAccent, ignoreCase: true);
        Assert.Equal("0px", squareRadius);
        Assert.Equal("dark", host.Root.RootElement.GetAttribute("data-arc-theme"));
        Assert.Equal("violet", host.Root.RootElement.GetAttribute("data-arc-accent"));

        using var darkBitmap = host.RenderBitmap(Color.White);
        Assert.True(ArcTestHost.CountDifferentPixels(lightBitmap, darkBitmap) > 1000);
    }

    [Fact]
    public void ResizablePanels_FixedFirstPanePreservesSecondPaneAndRestoresTheResizedRatio()
    {
        using var host = new ArcTestHost(width: 800f, height: 360f);
        var fixedSize = new State<double?>((double?)null);
        host.Mount(() => new ResizablePanels
        {
            InitialRatio = 0.25,
            MinFirstSize = 180,
            MaxFirstSize = 300,
            FixedFirstSize = fixedSize.Value,
            First = new Div { Children = [new UIText("Navigation")] },
            Second = new Input { Id = "editor" },
        });
        var editor = host.FindById("editor");
        Assert.NotNull(editor);
        float Width() => host.FindAllBySlot("arc-resizable-pane")[0].GetBoundingClientRect().Width;
        var handle = host.FindBySlot("arc-resizable-handle");
        host.KeyDown(handle, PhysicalKey.Home);
        Assert.InRange(Width(), 179f, 181f);
        host.KeyDown(handle, PhysicalKey.ArrowRight);
        Assert.InRange(Width(), 194f, 198f);
        host.KeyDown(handle, PhysicalKey.End);
        Assert.InRange(Width(), 299f, 301f);
        host.KeyDown(handle, PhysicalKey.ArrowLeft);
        var resized = Width();
        Assert.InRange(resized, 282f, 286f);

        foreach (double size in new[] { 56d, 0d })
        {
            fixedSize.Value = size;
            host.Frame();
            Assert.Null(host.FindBySlot("arc-resizable-handle"));
            Assert.InRange(Width(), size - 1, size + 1);
            Assert.Same(editor, host.FindById("editor"));
        }
        fixedSize.Value = null;
        host.Frame();
        Assert.NotNull(host.FindBySlot("arc-resizable-handle"));
        Assert.Same(editor, host.FindById("editor"));
        Assert.InRange(Width(), resized - 1, resized + 1);
    }

    [Fact]
    public void ResizablePanels_GripCentersOnDividerSeam_AndDragsSmoothly()
    {
        using var host = new ArcTestHost(width: 640f, height: 320f);
        double latest = 0.36;

        host.Mount(new Div
        {
            Class = "p-6 w-[560px]",
            Children =
            [
                new ResizablePanels
                {
                    InitialRatio = 0.36,
                    MinRatio = 0.2,
                    MaxRatio = 0.8,
                    RatioChanged = r => latest = r,
                    Class = "h-48 w-full",
                    First = new Div { Class = "size-full bg-surface-muted/50", Children = [new UIText("Left")] },
                    Second = new Div { Class = "size-full bg-surface", Children = [new UIText("Right")] },
                },
            ],
        });

        var panes = host.FindAllBySlot("arc-resizable-pane");
        Assert.Equal(2, panes.Count);
        var handle = host.FindBySlot("arc-resizable-handle")!;
        var grip = host.FindBySlot("arc-resizable-grip")!;

        var firstRect = panes[0].GetBoundingClientRect();
        var handleRect = handle.GetBoundingClientRect();
        var secondRect = panes[1].GetBoundingClientRect();
        var gripRect = grip.GetBoundingClientRect();

        // 1px hairline divider directly separates first and second panes with zero gap
        Assert.InRange(handleRect.Width, 0.5f, 1.5f);
        Assert.InRange(MathF.Abs(firstRect.Right - handleRect.Left), 0f, 1f);
        Assert.InRange(MathF.Abs(handleRect.Right - secondRect.Left), 0f, 1f);

        // Grip pill straddles the seam symmetrically (centered on handle horizontally and vertically)
        Assert.InRange(MathF.Abs(gripRect.Center.X - handleRect.Center.X), 0f, 1f);
        Assert.InRange(MathF.Abs(gripRect.Center.Y - handleRect.Center.Y), 0f, 1f);
        Assert.True(gripRect.Left < firstRect.Right, "Grip pill should extend onto the left pane");
        Assert.True(gripRect.Right > secondRect.Left, "Grip pill should extend onto the right pane");

        // Dragging from the grip pill resizes the panes
        var start = gripRect.Center;
        host.PointerDown(start);
        host.PointerMove(new Point(start.X + 80f, start.Y));
        host.PointerUp(new Point(start.X + 80f, start.Y));
        Assert.True(latest > 0.45, $"Expected ratio to increase after rightward drag, got {latest}");
    }

    [Fact]
    public void ResizablePanels_VerticalGripCentersOnHorizontalSeam()
    {
        using var host = new ArcTestHost(width: 640f, height: 400f);

        host.Mount(new Div
        {
            Class = "p-6 w-[560px]",
            Children =
            [
                new ResizablePanels
                {
                    Vertical = true,
                    InitialRatio = 0.55,
                    Class = "h-64 w-full",
                    First = new Div { Class = "size-full bg-surface", Children = [new UIText("Top")] },
                    Second = new Div { Class = "size-full bg-surface-muted/60", Children = [new UIText("Bottom")] },
                },
            ],
        });

        var panes = host.FindAllBySlot("arc-resizable-pane");
        Assert.Equal(2, panes.Count);
        var handle = host.FindBySlot("arc-resizable-handle")!;
        var grip = host.FindBySlot("arc-resizable-grip")!;

        var firstRect = panes[0].GetBoundingClientRect();
        var handleRect = handle.GetBoundingClientRect();
        var secondRect = panes[1].GetBoundingClientRect();
        var gripRect = grip.GetBoundingClientRect();

        Assert.InRange(handleRect.Height, 0.5f, 1.5f);
        Assert.InRange(MathF.Abs(firstRect.Bottom - handleRect.Top), 0f, 1f);
        Assert.InRange(MathF.Abs(handleRect.Bottom - secondRect.Top), 0f, 1f);
        Assert.InRange(MathF.Abs(gripRect.Center.X - handleRect.Center.X), 0f, 1f);
        Assert.InRange(MathF.Abs(gripRect.Center.Y - handleRect.Center.Y), 0f, 1f);
        Assert.True(gripRect.Top < firstRect.Bottom, "Grip pill should extend onto the top pane");
        Assert.True(gripRect.Bottom > secondRect.Top, "Grip pill should extend onto the bottom pane");
    }

    [Fact]
    public void ResizablePanels_ControlledDrag_KeepsGripCenteredDuringAndAfterDrag()
    {
        using var host = new ArcTestHost(width: 640f, height: 320f);
        var ratioState = new State<double>(0.36);

        host.Mount(() => new Div
        {
            Class = "p-6 w-[560px]",
            Children =
            [
                new ResizablePanels
                {
                    InitialRatio = 0.36,
                    MinRatio = 0.2,
                    MaxRatio = 0.8,
                    Ratio = ratioState.Value,
                    RatioChanged = r => ratioState.Value = r,
                    Class = "h-48 w-full",
                    First = new Div { Class = "size-full bg-surface-muted/50", Children = [new UIText("Left")] },
                    Second = new Div { Class = "size-full bg-surface", Children = [new UIText("Right")] },
                },
            ],
        });

        var handle = host.FindBySlot("arc-resizable-handle")!;
        var grip = host.FindBySlot("arc-resizable-grip")!;
        var start = grip.GetBoundingClientRect().Center;

        // Start dragging and move right (triggers controlled rebuild while dragging)
        host.PointerDown(start);
        var mid = new Point(start.X + 44f, start.Y);
        host.PointerMove(mid);

        handle = host.FindBySlot("arc-resizable-handle")!;
        grip = host.FindBySlot("arc-resizable-grip")!;
        Assert.Equal("true", handle.GetAttribute("data-dragging"));

        var handleMid = handle.GetBoundingClientRect();
        var gripMid = grip.GetBoundingClientRect();
        Assert.InRange(MathF.Abs(gripMid.Center.X - handleMid.Center.X), 0f, 1f);
        Assert.InRange(MathF.Abs(gripMid.Center.Y - handleMid.Center.Y), 0f, 1f);

        // Release drag: data-dragging must clear to "false" even when controlled Ratio already matches committed value
        host.PointerUp(mid);

        handle = host.FindBySlot("arc-resizable-handle")!;
        grip = host.FindBySlot("arc-resizable-grip")!;
        Assert.Equal("false", handle.GetAttribute("data-dragging"));

        var handleAfter = handle.GetBoundingClientRect();
        var gripAfter = grip.GetBoundingClientRect();
        Assert.InRange(MathF.Abs(gripAfter.Center.X - handleAfter.Center.X), 0f, 1f);
        Assert.InRange(MathF.Abs(gripAfter.Center.Y - handleAfter.Center.Y), 0f, 1f);
    }
}
