using System;
using System.Collections.Generic;
using System.Linq;
using AwAUI;
using AwAUI.Platform;
using AwAUI.UI;
using Xunit;

namespace AwA.Arc.Tests;

[Collection("ArcTheme")]
public sealed partial class ParityTrack1Tests
{
    [Flags]
    private enum TestPermissions
    {
        None = 0,
        Read = 1,
        Write = 2,
        Execute = 4,
        All = Read | Write | Execute,
    }

    private enum TestThemeMode
    {
        LightMode,
        DarkMode,
        SystemDefault,
    }

    // ------------------------------------------------------------------
    // 1. Field & FieldFrame
    // ------------------------------------------------------------------

    [Fact]
    public void Field_And_FieldFrame_RenderSlots_ErrorMarksInvalid_And_Paints()
    {
        using var host = new ArcTestHost(width: 640f, height: 320f);
        host.Mount(new Field
        {
            Label = "API Key",
            Description = "Stored encrypted at rest.",
            ErrorMessage = "Key is required",
            Required = true,
            LabelPlacement = FieldLabelPlacement.Left,
            LabelWidth = 100,
            Children =
            [
                new FieldFrame
                {
                    Invalid = true,
                    Prefix = new Span("sk-"),
                    Suffix = new Span("live"),
                    Children = [new AwAUI.UI.Input { Placeholder = "token" }],
                },
            ],
        });

        var field = host.FindBySlot("arc-field");
        Assert.NotNull(field);
        Assert.Equal("true", field.GetAttribute("data-invalid"));
        Assert.Equal("left", field.GetAttribute("data-placement"));

        var frame = host.FindBySlot("arc-field-frame");
        Assert.NotNull(frame);
        Assert.Equal("true", frame.GetAttribute("data-invalid"));
        Assert.Contains("API Key", host.Root.RootElement.TextContent, StringComparison.Ordinal);
        Assert.Contains("Key is required", host.Root.RootElement.TextContent, StringComparison.Ordinal);

        using var bmp = host.RenderBitmap();
        Assert.True(ArcTestHost.CountNonColorPixels(bmp, Color.White) > 500);
    }

    // ------------------------------------------------------------------
    // 2. SearchBox
    // ------------------------------------------------------------------

    [Fact]
    public void SearchBox_OpensPopupOnFocus_EscapeClosesPopupThenClearsQuery()
    {
        using var host = new ArcTestHost(width: 640f, height: 420f);
        string latestQuery = "";
        bool isOpen = false;

        host.Mount(new SearchBox
        {
            OpenOnFocus = true,
            OpenOnInput = true,
            ValueChanged = v => latestQuery = v,
            OpenChanged = o => isOpen = o,
            PopupContent = new Div { Children = [new Text("Workspace hits")] },
        });

        var input = host.FindBySlot("arc-search-box-input");
        Assert.NotNull(input);

        host.Click(input);
        Assert.True(isOpen);
        Assert.NotNull(host.FindBySlot("arc-search-box-popup"));

        host.TypeText("arc");
        Assert.Equal("arc", latestQuery);

        // First Escape closes popup without clearing text
        host.KeyDown(input, PhysicalKey.Escape);
        Assert.False(isOpen);
        Assert.Equal("arc", latestQuery);

        // Second Escape clears query
        host.KeyDown(input, PhysicalKey.Escape);
        Assert.Equal("", latestQuery);

        using var bmp = host.RenderBitmap();
        Assert.True(ArcTestHost.CountNonColorPixels(bmp, Color.White) > 300);
    }

    // ------------------------------------------------------------------
    // 3. ExpandingSearch
    // ------------------------------------------------------------------

    [Fact]
    public void ExpandingSearch_Expands_RanksMatches_And_InvokesOnSelect()
    {
        using var host = new ArcTestHost(width: 640f, height: 480f);
        ExpandingSearchItem? picked = null;

        var items = new ExpandingSearchItem[]
        {
            new("a", "Select", "Dropdown picker", "Inputs"),
            new("b", "Button", "Primary action", "Core"),
            new("c", "Multi Select", "Multi-value picker", "Inputs"),
        };

        host.Mount(new ExpandingSearch
        {
            Label = "Search components",
            Items = items,
            Suggestions = [items[1]],
            OnSelect = item => picked = item,
        });

        var trigger = host.FindBySlot("arc-expanding-search-trigger");
        Assert.NotNull(trigger);
        host.Click(trigger);

        var input = host.FindBySlot("arc-expanding-search-input");
        Assert.NotNull(input);

        // Shows suggestions before typing
        Assert.Contains("Recent", host.Root.RootElement.TextContent, StringComparison.Ordinal);

        host.TypeText("sel");
        var rows = host.FindAllBySlot("arc-expanding-search-item");
        Assert.Equal(2, rows.Count);
        // Prefix match "Select" must rank before word-boundary match "Multi Select"
        Assert.Contains("Select", rows[0].TextContent, StringComparison.Ordinal);

        host.AdvanceClock(350);
        using var openBmp = host.RenderBitmap();
        Assert.True(ArcTestHost.CountNonColorPixels(openBmp, Color.White) > 500);

        host.KeyDown(input, PhysicalKey.Enter);
        Assert.NotNull(picked);
        Assert.Equal("a", picked.Id);
        // Collapsed back to trigger
        Assert.NotNull(host.FindBySlot("arc-expanding-search-trigger"));
    }

    // ------------------------------------------------------------------
    // 4. ToggleGroup
    // ------------------------------------------------------------------

    [Fact]
    public void ToggleGroup_SingleAndMultipleModes_ToggleAndRender()
    {
        using var host = new ArcTestHost(width: 640f, height: 320f);
        string singleVal = "list";
        IReadOnlyList<string> multiVals = ["bold"];

        host.Mount(new Div
        {
            Class = "flex flex-col gap-4 p-4",
            Children =
            [
                new ToggleGroup
                {
                    Mode = ToggleGroupMode.Single,
                    DefaultValue = "list",
                    ValueChanged = v => singleVal = v,
                    Options = [new("list", "List"), new("grid", "Grid")],
                },
                new ToggleGroup
                {
                    Mode = ToggleGroupMode.Multiple,
                    DefaultSelectedValues = ["bold"],
                    SelectedValuesChanged = v => multiVals = v,
                    Options = [new("bold", "B"), new("italic", "I"), new("underline", "U")],
                },
            ],
        });

        var items = host.FindAllBySlot("arc-toggle-group-item");
        Assert.Equal(5, items.Count);

        // Switch single mode from list -> grid
        host.Click(items[1]);
        Assert.Equal("grid", singleVal);

        // Add italic in multiple mode
        host.Click(items[3]);
        Assert.Contains("bold", multiVals);
        Assert.Contains("italic", multiVals);

        // Toggle bold off
        host.Click(items[2]);
        Assert.DoesNotContain("bold", multiVals);
        Assert.Contains("italic", multiVals);

        using var bmp = host.RenderBitmap();
        Assert.True(ArcTestHost.CountNonColorPixels(bmp, Color.White) > 400);
    }

    // ------------------------------------------------------------------
    // 5. EnumSelector
    // ------------------------------------------------------------------

    [Fact]
    public void EnumSelector_PlainRadio_And_FlagsBitmaskThreeState()
    {
        using var host = new ArcTestHost(width: 640f, height: 400f);
        TestThemeMode themeVal = TestThemeMode.LightMode;
        TestPermissions permVal = TestPermissions.Read;

        host.Mount(new Div
        {
            Class = "flex gap-8 p-4",
            Children =
            [
                new EnumSelector<TestThemeMode>
                {
                    Header = "Theme",
                    DefaultValue = TestThemeMode.LightMode,
                    ValueChanged = v => themeVal = v,
                },
                new EnumSelector<TestPermissions>
                {
                    Header = "Permissions",
                    DefaultValue = TestPermissions.Read,
                    ValueChanged = v => permVal = v,
                },
            ],
        });

        var radios = host.FindAllBySlot("arc-enum-selector-option");
        Assert.Equal(3, radios.Count);
        host.Click(radios[2]);
        Assert.Equal(TestThemeMode.SystemDefault, themeVal);

        var checkboxes = host.FindAllBySlot("arc-checkbox");
        Assert.Equal(5, checkboxes.Count);
        // "All" composite checkbox should be indeterminate when only Read is set
        Assert.Equal("indeterminate", checkboxes[4].GetAttribute("data-state"));

        // Click "All" -> checks Read | Write | Execute
        host.Click(checkboxes[4]);
        Assert.Equal(TestPermissions.All, permVal);

        // Click "None" -> clears all bits
        host.Click(checkboxes[0]);
        Assert.Equal(TestPermissions.None, permVal);

        using var bmp = host.RenderBitmap();
        Assert.True(ArcTestHost.CountNonColorPixels(bmp, Color.White) > 500);
    }

    // ------------------------------------------------------------------
    // 6. BillingPrice
    // ------------------------------------------------------------------

    [Fact]
    public void BillingPrice_ShowsWasAmountWhenDiscounted_And_Paints()
    {
        using var host = new ArcTestHost(width: 500f, height: 220f);
        host.Mount(new BillingPrice
        {
            Amount = 19m,
            WasAmount = 29m,
            Currency = "$",
            Period = "per month",
        });

        var root = host.FindBySlot("arc-billing-price");
        Assert.NotNull(root);
        Assert.NotNull(host.FindBySlot("arc-billing-price-was"));
        Assert.Contains("$29", host.Root.RootElement.TextContent, StringComparison.Ordinal);
        Assert.Contains("per month", host.Root.RootElement.TextContent, StringComparison.Ordinal);

        using var bmp = host.RenderBitmap();
        Assert.True(ArcTestHost.CountNonColorPixels(bmp, Color.White) > 200);
    }

    // ------------------------------------------------------------------
    // 7. DateRangePicker
    // ------------------------------------------------------------------

    [Fact]
    public void DateRangePicker_SelectsPresetAndAppliesDraft_CancelDiscards()
    {
        using var host = new ArcTestHost(width: 960f, height: 640f);
        DateRange? applied = null;

        host.Mount(new DateRangePicker
        {
            SelectedRangeChanged = r => applied = r,
        });

        var trigger = host.FindBySlot("arc-date-range-picker-trigger");
        Assert.NotNull(trigger);
        host.Click(trigger);

        var presets = host.FindAllBySlot("arc-date-range-preset");
        Assert.Equal(8, presets.Count);

        // Pick "Last 7 days" preset -> draft only until Apply
        host.Click(presets[2]);
        Assert.Null(applied);

        using var openBmp = host.RenderBitmap();
        Assert.True(ArcTestHost.CountNonColorPixels(openBmp, Color.White) > 2000);

        var applyBtn = host.FindBySlot("arc-date-range-apply");
        Assert.NotNull(applyBtn);
        host.Click(applyBtn);

        Assert.NotNull(applied);
        Assert.Equal(7, applied.Value.Days);
        Assert.Null(host.FindBySlot("arc-date-range-apply"));
    }

    // ------------------------------------------------------------------
    // 8. TimePicker
    // ------------------------------------------------------------------

    [Fact]
    public void TimePicker_ListAndColumnsModes_UpdateTimeAndRender()
    {
        using var host = new ArcTestHost(width: 640f, height: 520f);
        TimeOnly? pickedList = null;
        TimeOnly? pickedCols = null;

        host.Mount(new Div
        {
            Class = "flex gap-4 p-4",
            Children =
            [
                new TimePicker
                {
                    DefaultTime = new TimeOnly(9, 0),
                    MinuteStep = 30,
                    ClockFormat = TimePickerClockFormat.TwelveHour,
                    SelectedTimeChanged = t => pickedList = t,
                },
                new TimePicker
                {
                    DefaultTime = new TimeOnly(14, 15, 0),
                    Precision = TimePickerPrecision.Second,
                    SecondStep = 15,
                    ClockFormat = TimePickerClockFormat.TwentyFourHour,
                    SelectedTimeChanged = t => pickedCols = t,
                },
            ],
        });

        var triggers = host.FindAllBySlot("arc-time-picker-trigger");
        Assert.Equal(2, triggers.Count);
        Assert.Contains("9:00 AM", triggers[0].TextContent, StringComparison.Ordinal);
        Assert.Contains("14:15:00", triggers[1].TextContent, StringComparison.Ordinal);

        // Open list picker and select 1:00 AM (index 2 with 30m step: 00:00, 00:30, 01:00)
        host.Click(triggers[0]);
        var listOpts = host.FindAllBySlot("arc-time-picker-option");
        Assert.Equal(48, listOpts.Count);
        host.Click(listOpts[2]);
        Assert.Equal(new TimeOnly(1, 0), pickedList);

        // Open columns picker and pick second = 30
        host.Click(triggers[1]);
        var secCol = host.FindBySlot("arc-time-picker-column-second");
        Assert.NotNull(secCol);
        var sec30 = host.FindAll(e => e.GetAttribute("data-slot") == "arc-time-picker-cell" && secCol.IsInclusiveAncestorOf(e) && e.TextContent == "30").First();
        host.Click(sec30);
        Assert.Equal(new TimeOnly(14, 15, 30), pickedCols);

        using var bmp = host.RenderBitmap();
        Assert.True(ArcTestHost.CountNonColorPixels(bmp, Color.White) > 600);
    }

    [Fact]
    public void Issue59_DatePickerAndTimePicker_ControlledNullValue_DisplaysPlaceholderWithoutFallingBack()
    {
        // 1. Default TimePicker has null DefaultTime and shows its placeholder instead of 9:00 AM
        using (var host = new ArcTestHost(width: 480f, height: 320f))
        {
            host.Mount(new Div
            {
                Class = "p-4",
                Children = [new TimePicker { Placeholder = "Choose time" }],
            });
            var trigger = host.FindBySlot("arc-time-picker-trigger")!;
            Assert.Contains("Choose time", trigger.TextContent, StringComparison.Ordinal);
            Assert.DoesNotContain("9:00", trigger.TextContent, StringComparison.Ordinal);
        }

        // 2. Controlled DatePicker & TimePicker transitioning from a value to null stay controlled and show Placeholder
        using (var host = new ArcTestHost(width: 640f, height: 420f))
        {
            var dateState = new State<DateOnly?>(new DateOnly(2026, 5, 10));
            var timeState = new State<TimeOnly?>(new TimeOnly(14, 30));
            DateOnly? callbackDate = null;
            TimeOnly? callbackTime = null;

            host.Mount(new ControlledPickersShell(
                dateState,
                timeState,
                d => callbackDate = d,
                t => callbackTime = t));

            var dateTrigger = host.FindBySlot("arc-date-picker-trigger")!;
            var timeTrigger = host.FindBySlot("arc-time-picker-trigger")!;
            Assert.Contains("2026-05-10", dateTrigger.TextContent, StringComparison.Ordinal);
            Assert.Contains("2:30 PM", timeTrigger.TextContent, StringComparison.Ordinal);

            // Switch both controlled bindings to null (e.g. switching to a record with unset fields)
            dateState.Value = null;
            timeState.Value = null;
            host.Frame();

            dateTrigger = host.FindBySlot("arc-date-picker-trigger")!;
            timeTrigger = host.FindBySlot("arc-time-picker-trigger")!;
            Assert.Contains("Pick a date", dateTrigger.TextContent, StringComparison.Ordinal);
            Assert.DoesNotContain("2026-05-10", dateTrigger.TextContent, StringComparison.Ordinal);
            Assert.Contains("Select a time", timeTrigger.TextContent, StringComparison.Ordinal);
            Assert.DoesNotContain("2:30 PM", timeTrigger.TextContent, StringComparison.Ordinal);
            Assert.DoesNotContain("9:00", timeTrigger.TextContent, StringComparison.Ordinal);

            // Clicking an option while parent holds null still invokes callback without flipping to uncontrolled
            host.Click(timeTrigger);
            var listOpts = host.FindAllBySlot("arc-time-picker-option");
            Assert.NotEmpty(listOpts);
            host.Click(listOpts[4]);
            Assert.NotNull(callbackTime);
            Assert.Contains("Select a time", host.FindBySlot("arc-time-picker-trigger")!.TextContent, StringComparison.Ordinal);
            Assert.Null(callbackDate);
        }
    }

    private sealed partial class ControlledPickersShell(
        State<DateOnly?> dateState,
        State<TimeOnly?> timeState,
        Action<DateOnly> onDate,
        Action<TimeOnly> onTime) : Component
    {
        protected override Node Build() => new Div
        {
            Class = "flex gap-4 p-4",
            Children =
            [
                new DatePicker
                {
                    SelectedDate = dateState.Value,
                    SelectedDateChanged = onDate,
                },
                new TimePicker
                {
                    SelectedTime = timeState.Value,
                    SelectedTimeChanged = onTime,
                },
            ],
        };
    }

    // ------------------------------------------------------------------
    // 9. MultiSelect
    // ------------------------------------------------------------------

    [Fact]
    public void MultiSelect_FoldsOverflowChips_TogglesOptions_And_Clears()
    {
        using var host = new ArcTestHost(width: 640f, height: 480f);
        IReadOnlyList<string> values = ["a", "b", "c"];

        host.Mount(new MultiSelect
        {
            MaxVisibleChips = 2,
            IsSearchable = true,
            DefaultValues = ["a", "b", "c"],
            ValuesChanged = v => values = v,
            Options = [new("a", "Alpha"), new("b", "Beta"), new("c", "Gamma"), new("d", "Delta")],
        });

        Assert.Equal(2, host.FindAllBySlot("arc-multi-select-chip").Count);
        var overflow = host.FindBySlot("arc-multi-select-overflow");
        Assert.NotNull(overflow);
        Assert.Equal("+1", overflow.TextContent);

        // Open and toggle Delta on
        var trigger = host.FindBySlot("arc-multi-select-trigger");
        Assert.NotNull(trigger);
        host.Click(trigger);
        var opts = host.FindAllBySlot("arc-multi-select-option");
        Assert.Equal(4, opts.Count);
        host.Click(opts[3]);
        Assert.Equal(4, values.Count);

        using var openBmp = host.RenderBitmap();
        Assert.True(ArcTestHost.CountNonColorPixels(openBmp, Color.White) > 600);

        // Clear all
        var clearBtn = host.FindBySlot("arc-multi-select-clear");
        Assert.NotNull(clearBtn);
        host.Click(clearBtn);
        Assert.Empty(values);
    }

    // ------------------------------------------------------------------
    // 10. TreeSelect
    // ------------------------------------------------------------------

    [Fact]
    public void TreeSelect_CascadesParentCheckbox_And_ReportsLeaves()
    {
        using var host = new ArcTestHost(width: 640f, height: 480f);
        IReadOnlyList<string> selected = Array.Empty<string>();

        var nodes = new TreeSelectNode[]
        {
            new("eng", "Engineering", Children:
            [
                new("web", "Web"),
                new("api", "API"),
            ]),
            new("design", "Design"),
        };

        host.Mount(new TreeSelect
        {
            SelectionMode = TreeSelectMode.Multiple,
            CheckStrategy = TreeSelectCheckStrategy.Leaves,
            ExpandDepth = -1,
            Nodes = nodes,
            ValuesChanged = v => selected = v,
        });

        var trigger = host.FindBySlot("arc-tree-select-trigger");
        Assert.NotNull(trigger);
        host.Click(trigger);

        var rows = host.FindAllBySlot("arc-tree-select-row");
        Assert.Equal(4, rows.Count);

        // Clicking parent "Engineering" checks both leaves "web" and "api"
        host.Click(rows[0]);
        Assert.Equal(new[] { "web", "api" }, selected);

        // Unchecking "web" leaves "api" and marks parent indeterminate
        host.Click(rows[1]);
        Assert.Equal(new[] { "api" }, selected);
        var boxes = host.FindAllBySlot("arc-tree-select-checkbox");
        Assert.Equal("indeterminate", boxes[0].GetAttribute("data-state"));

        using var bmp = host.RenderBitmap();
        Assert.True(ArcTestHost.CountNonColorPixels(bmp, Color.White) > 600);
    }

    // ------------------------------------------------------------------
    // 11. Cascader
    // ------------------------------------------------------------------

    [Fact]
    public void Cascader_ExpandsColumnsLevelByLevel_And_CommitsLeafPath()
    {
        using var host = new ArcTestHost(width: 720f, height: 480f);
        string selectedVal = "";
        IReadOnlyList<CascaderOption> selectedPath = Array.Empty<CascaderOption>();

        var options = new CascaderOption[]
        {
            new("apac", "APAC", Children:
            [
                new("jp", "Japan", Children: [new("tokyo", "Tokyo"), new("osaka", "Osaka")]),
            ]),
            new("eu", "Europe", Children:
            [
                new("ch", "Switzerland", Children: [new("zurich", "Zurich")]),
            ]),
        };

        host.Mount(new Cascader
        {
            Options = options,
            ValueChanged = v => selectedVal = v,
            SelectedPathChanged = p => selectedPath = p,
        });

        var trigger = host.FindBySlot("arc-cascader-trigger");
        Assert.NotNull(trigger);
        host.Click(trigger);

        // Level 0 -> click APAC
        var col0Opts = host.FindAllBySlot("arc-cascader-option");
        host.Click(col0Opts[0]);
        Assert.Equal(2, host.FindAllBySlot("arc-cascader-column").Count);

        // Level 1 -> click Japan
        var japan = host.FindAll(e => e.GetAttribute("data-slot") == "arc-cascader-option" && e.TextContent == "Japan").First();
        host.Click(japan);
        Assert.Equal(3, host.FindAllBySlot("arc-cascader-column").Count);

        using var openBmp = host.RenderBitmap();
        Assert.True(ArcTestHost.CountNonColorPixels(openBmp, Color.White) > 800);

        // Level 2 -> click Tokyo -> commits leaf & closes
        var tokyo = host.FindAll(e => e.GetAttribute("data-slot") == "arc-cascader-option" && e.TextContent == "Tokyo").First();
        host.Click(tokyo);

        Assert.Equal("tokyo", selectedVal);
        Assert.Equal(3, selectedPath.Count);
        Assert.Contains("APAC / Japan / Tokyo", trigger.TextContent, StringComparison.Ordinal);
    }

    // ------------------------------------------------------------------
    // 12. MorphSelect
    // ------------------------------------------------------------------

    [Fact]
    public void MorphSelect_AutoEnablesSearchAboveEightOptions_And_Selects()
    {
        using var host = new ArcTestHost(width: 640f, height: 500f);
        string selected = "opt-1";

        var opts = Enumerable.Range(1, 10)
            .Select(i => new MorphSelectOption($"opt-{i}", $"Model {i}", i <= 5 ? "Cloud" : "Local", $"{i}x"))
            .ToArray();

        host.Mount(new MorphSelect
        {
            DefaultValue = "opt-1",
            Options = opts,
            ValueChanged = v => selected = v,
        });

        var trigger = host.FindBySlot("arc-morph-select-trigger");
        Assert.NotNull(trigger);
        host.Click(trigger);

        var search = host.FindBySlot("arc-morph-select-search");
        Assert.NotNull(search);

        host.TypeText("Model 10");
        var visibleOpts = host.FindAllBySlot("arc-morph-select-option");
        Assert.Single(visibleOpts);

        using var openBmp = host.RenderBitmap();
        Assert.True(ArcTestHost.CountNonColorPixels(openBmp, Color.White) > 600);

        host.Click(visibleOpts[0]);
        Assert.Equal("opt-10", selected);
    }

    // ------------------------------------------------------------------
    // 13. TransferBox
    // ------------------------------------------------------------------

    [Fact]
    public void TransferBox_MovesSelectedAndAllItemsBetweenPanes()
    {
        using var host = new ArcTestHost(width: 720f, height: 420f);
        IReadOnlyList<string> targetKeys = ["b"];
        TransferBoxDirection? lastDir = null;

        host.Mount(new TransferBox
        {
            IsSearchable = true,
            IsMoveAllVisible = true,
            DefaultTargetKeys = ["b"],
            TargetKeysChanged = k => targetKeys = k,
            OnTransfer = (dir, _) => lastDir = dir,
            Items = [new("a", "Alpha"), new("b", "Beta"), new("c", "Gamma")],
        });

        // Select Alpha in source pane and move right
        var srcItems = host.FindAllBySlot("arc-transfer-source-item");
        Assert.Equal(2, srcItems.Count);
        host.Click(srcItems[0]);

        var moveRight = host.FindBySlot("arc-transfer-move-right");
        Assert.NotNull(moveRight);
        host.Click(moveRight);

        Assert.Equal(TransferBoxDirection.ToTarget, lastDir);
        Assert.Contains("a", targetKeys);
        Assert.Contains("b", targetKeys);

        // Move all back to source
        var moveAllLeft = host.FindBySlot("arc-transfer-move-all-left");
        Assert.NotNull(moveAllLeft);
        host.Click(moveAllLeft);
        Assert.Equal(TransferBoxDirection.ToSource, lastDir);
        Assert.Empty(targetKeys);

        using var bmp = host.RenderBitmap();
        Assert.True(ArcTestHost.CountNonColorPixels(bmp, Color.White) > 1000);
    }

    // ------------------------------------------------------------------
    // 14. MoneyInput
    // ------------------------------------------------------------------

    [Fact]
    public void MoneyInput_QuickAdd_CurrencySwitch_And_MinorUnits()
    {
        using var host = new ArcTestHost(width: 640f, height: 320f);
        decimal? amount = 25m;
        string currency = "USD";

        host.Mount(new MoneyInput
        {
            Label = "Amount",
            DefaultValue = 25m,
            DefaultCurrency = "USD",
            Maximum = 500m,
            ValueChanged = v => amount = v,
            CurrencyChanged = c => currency = c,
        });

        Assert.Equal(2500L, MoneyCurrencies.ToMinorUnits(25m, "USD"));
        Assert.Equal(25L, MoneyCurrencies.ToMinorUnits(25m, "JPY"));

        // Click +$10 quick-add chip
        var chips = host.FindAllBySlot("arc-money-quick-add");
        Assert.Equal(3, chips.Count);
        host.Click(chips[0]);
        Assert.Equal(35m, amount);

        // Open currency menu and switch to JPY
        var currBtn = host.FindBySlot("arc-money-currency-trigger");
        Assert.NotNull(currBtn);
        host.Click(currBtn);

        var jpyOpt = host.FindAll(e => e.GetAttribute("data-slot") == "arc-money-currency-option" && e.TextContent.Contains("JPY", StringComparison.Ordinal)).First();
        host.Click(jpyOpt);
        Assert.Equal("JPY", currency);

        using var bmp = host.RenderBitmap();
        Assert.True(ArcTestHost.CountNonColorPixels(bmp, Color.White) > 500);
    }

    // ------------------------------------------------------------------
    // 15. PhoneInput
    // ------------------------------------------------------------------

    [Fact]
    public void PhoneInput_FormatsNational_EmitsE164_And_AutoDetectsInternational()
    {
        var us = PhoneNumbers.FindByIso("US");
        Assert.Equal("(415) 555-0132", PhoneNumbers.FormatNational("4155550132", us));
        Assert.Equal(PhoneNumberStatus.Valid, PhoneNumbers.GetStatus(us, "4155550132"));

        var caParsed = PhoneNumbers.TryParseInternational("+14165550148");
        Assert.NotNull(caParsed);
        Assert.Equal("CA", caParsed.Value.Country.Iso);

        using var host = new ArcTestHost(width: 640f, height: 360f);
        string e164 = "";
        string country = "US";

        host.Mount(new PhoneInput
        {
            Label = "Mobile",
            DefaultCountry = "US",
            ValueChanged = v => e164 = v,
            CountryChanged = c => country = c,
        });

        var input = host.FindBySlot("arc-phone-input-control");
        Assert.NotNull(input);
        host.Click(input);
        host.TypeText("4155550132");

        Assert.Equal("+14155550132", e164);
        Assert.NotNull(host.FindBySlot("arc-phone-valid"));

        // Switch country via picker to GB
        var trigger = host.FindBySlot("arc-phone-country-trigger");
        Assert.NotNull(trigger);
        host.Click(trigger);
        var gb = host.FindAll(e => e.GetAttribute("data-slot") == "arc-phone-country-option" && e.TextContent.Contains("United Kingdom", StringComparison.Ordinal)).First();
        host.Click(gb);
        Assert.Equal("GB", country);
        Assert.StartsWith("+44", e164, StringComparison.Ordinal);

        using var bmp = host.RenderBitmap();
        Assert.True(ArcTestHost.CountNonColorPixels(bmp, Color.White) > 400);
    }

    // ------------------------------------------------------------------
    // 16. TokenTextEditor
    // ------------------------------------------------------------------

    [Fact]
    public void TokenTextEditor_DetectsTriggers_InsertsAndRemovesAtomicTokens()
    {
        var triggers = new TokenTrigger[] { new('/', "Command"), new('@', "Person") };
        var state = TokenTextEditor.DetectTrigger("Hello @may", 10, triggers, Array.Empty<TokenSpan>());
        Assert.NotNull(state);
        Assert.Equal("Person", state.Trigger.Kind);
        Assert.Equal("may", state.Query);

        var (insertedText, insertedTokens) = TokenTextEditor.ApplyInsertToken("Hello @may", Array.Empty<TokenSpan>(), state, "u-1", "Maya");
        Assert.Equal("Hello @Maya ", insertedText);
        Assert.Single(insertedTokens);

        using var host = new ArcTestHost(width: 640f, height: 320f);
        IReadOnlyList<TokenSpan> currentTokens = insertedTokens;
        string currentText = "Hello @Maya";

        host.Mount(new TokenTextEditor
        {
            DefaultText = "Hello @Maya",
            DefaultTokens = [new TokenSpan("Person", "u-1", "Maya", 6, 11)],
            Triggers = triggers,
            TextChanged = t => currentText = t,
            TokensChanged = toks => currentTokens = toks,
        });

        Assert.Single(host.FindAllBySlot("arc-token-pill"));
        var editor = host.FindBySlot("arc-token-editor-input");
        Assert.NotNull(editor);

        // Backspace at token boundary removes the whole token atomically
        host.KeyDown(editor, PhysicalKey.Backspace);
        Assert.Empty(currentTokens);
        Assert.Equal("Hello ", currentText);

        using var bmp = host.RenderBitmap();
        Assert.True(ArcTestHost.CountNonColorPixels(bmp, Color.White) > 400);
    }

    // ------------------------------------------------------------------
    // 17. MentionInput
    // ------------------------------------------------------------------

    [Fact]
    public void MentionInput_ShowsSuggestionsOnAt_InsertsStructuredMention_And_Serializes()
    {
        using var host = new ArcTestHost(width: 640f, height: 420f);
        MentionValue latest = MentionValue.Empty;
        Mention? added = null;

        host.Mount(new MentionInput
        {
            People = [new("u-maya", "Maya Chen", "Design"), new("u-alex", "Alex Rivera", "Engineering")],
            Channels = [new("c-arc", "arc-design", "UI System")],
            ValueChanged = v => latest = v,
            OnMentionAdded = m => added = m,
        });

        var editor = host.FindBySlot("arc-token-editor-input");
        Assert.NotNull(editor);
        host.Click(editor);
        host.TypeText("Hi @May");

        var suggestions = host.FindAllBySlot("arc-mention-suggestion-item");
        Assert.Single(suggestions);
        Assert.Contains("Maya Chen", suggestions[0].TextContent, StringComparison.Ordinal);

        using var openBmp = host.RenderBitmap();
        Assert.True(ArcTestHost.CountNonColorPixels(openBmp, Color.White) > 500);

        host.Click(suggestions[0]);
        Assert.NotNull(added);
        Assert.Equal("u-maya", added.Id);
        Assert.Single(latest.Mentions);
        Assert.Equal("Hi @[Maya Chen](u-maya) ", MentionSerializer.Serialize(latest));
    }

    // ------------------------------------------------------------------
    // 18. ScrubInput
    // ------------------------------------------------------------------

    [Fact]
    public void ScrubInput_EvaluatesExpressions_CyclesUnits_And_StepsWithArrows()
    {
        var expr = ScrubExpression.Evaluate("(100 - 24) / 2", ["px", "%"]);
        Assert.NotNull(expr);
        Assert.Equal(38.0, expr.Value.Value);

        var unitExpr = ScrubExpression.Evaluate("50%", ["px", "%"]);
        Assert.NotNull(unitExpr);
        Assert.Equal(50.0, unitExpr.Value.Value);
        Assert.Equal("%", unitExpr.Value.Unit);

        using var host = new ArcTestHost(width: 500f, height: 220f);
        double value = 100;
        string unit = "px";

        host.Mount(new ScrubInput
        {
            Label = "W",
            DefaultValue = 100,
            Minimum = 0,
            Maximum = 500,
            Step = 10,
            DefaultUnit = "px",
            Units = ["px", "%", "rem"],
            ValueChanged = v => value = v,
            UnitChanged = u => unit = u,
        });

        var input = host.FindBySlot("arc-scrub-input-control");
        Assert.NotNull(input);
        host.KeyDown(input, PhysicalKey.ArrowUp);
        Assert.Equal(110.0, value);

        // Cycle unit px -> %
        var unitBtn = host.FindBySlot("arc-scrub-unit");
        Assert.NotNull(unitBtn);
        host.Click(unitBtn);
        Assert.Equal("%", unit);

        // Drag handle sideways (+20px with default 4px/step -> +5 steps * 10 = +50)
        var handle = host.FindBySlot("arc-scrub-handle");
        Assert.NotNull(handle);
        var center = handle.GetBoundingClientRect().Center;
        host.PointerDown(center);
        host.PointerMove(new Point(center.X + 20f, center.Y));
        host.PointerUp(new Point(center.X + 20f, center.Y));
        Assert.Equal(160.0, value);

        using var bmp = host.RenderBitmap();
        Assert.True(ArcTestHost.CountNonColorPixels(bmp, Color.White) > 300);
    }

    // ------------------------------------------------------------------
    // 19. OnScreenKeyboard
    // ------------------------------------------------------------------

    [Fact]
    public void OnScreenKeyboard_TypesIntoTarget_HandlesShiftAndPages_And_Paints()
    {
        using var host = new ArcTestHost(width: 720f, height: 420f);
        string typed = "";
        string? lastKeyText = null;
        bool hidden = false;
        var inputRef = new Ref<Element>();

        host.Mount(new Div
        {
            Class = "flex flex-col gap-3 p-4",
            Children =
            [
                new Input
                {
                    Ref = inputRef,
                    ValueChanged = v => typed = v,
                },
                new OnScreenKeyboard
                {
                    Preset = OnScreenKeyboardPreset.Qwerty,
                    Target = inputRef,
                    OnKeyInvoked = (_, text) => lastKeyText = text,
                    OnHideRequested = () => hidden = true,
                },
            ],
        });

        // Tap Shift, then 'a' -> types uppercase 'A' and resets Shift
        var shiftKey = host.FindAll(e => e.GetAttribute("data-slot") == "arc-osk-key" && e.GetAttribute("data-kind") == "shift").First();
        host.Click(shiftKey);
        var keyA = host.FindAll(e => e.GetAttribute("data-slot") == "arc-osk-key" && e.TextContent == "A").First();
        host.Click(keyA);
        Assert.Equal("A", lastKeyText);
        Assert.Equal("A", typed);

        // Next letter 'b' is lowercase
        var keyB = host.FindAll(e => e.GetAttribute("data-slot") == "arc-osk-key" && e.TextContent == "b").First();
        host.Click(keyB);
        Assert.Equal("Ab", typed);

        // Switch to symbols page ("123")
        var page123 = host.FindAll(e => e.GetAttribute("data-slot") == "arc-osk-key" && e.TextContent == "123").First();
        host.Click(page123);
        var root = host.FindBySlot("arc-on-screen-keyboard");
        Assert.Equal("symbols", root?.GetAttribute("data-page"));

        // Tap Hide key
        var hideKey = host.FindAll(e => e.GetAttribute("data-slot") == "arc-osk-key" && e.GetAttribute("data-kind") == "hide").First();
        host.Click(hideKey);
        Assert.True(hidden);

        using var bmp = host.RenderBitmap();
        Assert.True(ArcTestHost.CountNonColorPixels(bmp, Color.White) > 1500);
    }
}
