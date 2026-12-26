using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using AwA.Arc;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Localization;
using AwAUI.Platform;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Tests;

/// <summary>
/// Regression tests for upstream AwA.Arc issues #57, #58, #59, #60, and #71
/// (plus sibling bugs in Calendar/DateRangePicker/DatePeriodPicker/IllustrationRendererPalette/PropertyGridToken).
/// </summary>
[Collection("ArcTheme")]
public sealed partial class UpstreamIssueRegressionTests
{
    // ---- Issue #57: Table Classic scrollbars, axis locks, FillHeight, and inner wrapper min-width ----

    [Fact]
    public void Issue57_Table_LocksScrollAxes_SupportsFillHeight_AndSyncsResizedMinWidth_UnderClassicScrollbars()
    {
        using var host = new ArcTestHost(width: 520f, height: 320f);
        host.Pipeline.ScrollbarStyle = ScrollbarStyle.Classic;

        var columns = new[]
        {
            new TableColumn("Name", "name", Width: "220px", Resizable: true),
            new TableColumn("Owner", "owner", Width: "220px", Resizable: true),
            new TableColumn("Status", "status", Width: "220px", Resizable: true),
        };
        var rows = Enumerable.Range(1, 20)
            .Select(i => new TableRow(
                $"r{i}",
                new Dictionary<string, string>
                {
                    ["name"] = $"Row {i}",
                    ["owner"] = $"Owner {i}",
                    ["status"] = "Active",
                }))
            .ToArray();

        host.Mount(new Div
        {
            Class = "flex flex-col",
            Style = "height: 240px; width: 420px;",
            Children =
            [
                new Table
                {
                    Columns = columns,
                    Rows = rows,
                    FillHeight = true,
                },
            ],
        });

        var scroller = host.FindBySlot("arc-table-scroller")!;
        var body = host.FindBySlot("arc-table-body")!;
        var inner = scroller.Children[0];

        // Scroller locks Y hidden so horizontal scrollbar never causes spurious vertical overflow
        Assert.Contains("overflow-x-auto", scroller.GetAttribute("class") ?? "", StringComparison.Ordinal);
        Assert.Contains("overflow-y-hidden", scroller.GetAttribute("class") ?? "", StringComparison.Ordinal);
        // Body locks X hidden so Classic vertical gutter / wide columns never spawn a duplicate horizontal scrollbar
        Assert.Contains("overflow-x-hidden", body.GetAttribute("class") ?? "", StringComparison.Ordinal);
        Assert.Contains("overflow-y-auto", body.GetAttribute("class") ?? "", StringComparison.Ordinal);

        // Inner wrapper expands to cover explicit fixed widths + Classic gutter allowance (> 660px)
        Assert.True(inner.BoundingRect.Width >= 660f, $"Expected inner wrapper >= 660px, got {inner.BoundingRect.Width:F1}px");
        // Body stays strictly inside its container height (FillHeight flex-1 min-h-0) with zero spurious vertical scroll on scroller
        Assert.Equal(0, scroller.ScrollController.MaxOffset.Y, 1);
        Assert.True(body.ScrollController.MaxOffset.Y > 0, "Expected table body to scroll vertically");
        Assert.Equal(0, body.ScrollController.MaxOffset.X, 1);

        // Resizing column wider updates inner wrapper min-width imperatively
        var handle = host.FindBySlot("arc-table-resize-handle")!;
        var center = handle.BoundingRect.Center;
        host.PointerDown(center);
        host.PointerMove(new Point(center.X + 120f, center.Y));
        host.PointerUp(new Point(center.X + 120f, center.Y));
        Assert.True(inner.BoundingRect.Width >= 780f, $"Expected resized inner wrapper >= 780px, got {inner.BoundingRect.Width:F1}px");
    }

    // ---- Issue #58: Translucent sorted column tint, OnDoubleClick activation, ExternalSort & custom Comparer ----

    [Fact]
    public void Issue58_Table_SortedColumnUsesTranslucentOverlay_FiresDoubleClick_AndSupportsExternalSortAndNullsFirst()
    {
        using var host = new ArcTestHost(width: 720f, height: 420f);
        var activated = new List<(string Id, int OriginalIndex)>();
        var btnClicks = 0;

        var rows = new[]
        {
            new TableRow(
                "r-empty",
                new Dictionary<string, string> { ["name"] = "", ["score"] = "" },
                new Dictionary<string, Node>
                {
                    ["name"] = new UIButton
                    {
                        Class = "px-2 py-1 text-xs",
                        OnClick = _ => btnClicks++,
                        Children = [new UIText("Action")],
                    },
                }),
            new TableRow("r-b", new Dictionary<string, string> { ["name"] = "Beta", ["score"] = "20" }),
            new TableRow("r-a", new Dictionary<string, string> { ["name"] = "Alpha", ["score"] = "10" }),
        };

        // 1. Custom Comparer receives empty strings directly (enabling NULLS FIRST)
        static int NullsFirstComparer(string a, string b)
        {
            bool ae = string.IsNullOrEmpty(a);
            bool be = string.IsNullOrEmpty(b);
            if (ae != be) return ae ? -1 : 1;
            return string.Compare(a, b, StringComparison.Ordinal);
        }

        Assert.True(TableValues.CompareForSort("", "Alpha", 0, 1, descending: false, NullsFirstComparer) < 0);
        // Default comparer (null) still places empty values last in both directions
        Assert.True(TableValues.CompareForSort("", "Alpha", 0, 1, descending: false) > 0);
        Assert.True(TableValues.CompareForSort("", "Alpha", 0, 1, descending: true) > 0);

        // 2. Translucent sorted column overlay + OnDoubleClick (ignoring interactive children) + ExternalSort
        var sortEvents = new List<(string? Key, TableSortDirection Dir)>();
        host.Mount(new Table
        {
            Columns =
            [
                new TableColumn("Name", "name", Sortable: true),
                new TableColumn("Score", "score", Sortable: true, AlignRight: true),
            ],
            Rows = rows,
            SortKey = "score",
            SortDirection = TableSortDirection.Ascending,
            ExternalSort = true,
            SortChanged = (k, d) => sortEvents.Add((k, d)),
            OnRowActivated = (row, idx) => activated.Add((row.Id, idx)),
        });

        // ExternalSort preserves exact input row order despite SortKey = "score" Ascending
        var renderedRows = host.FindAllBySlot("arc-table-row");
        Assert.Equal(["r-empty", "r-b", "r-a"], renderedRows.Select(r => r.GetAttribute("data-row-id") ?? "").ToArray());

        // Sorted data cell uses translucent #rrggbbaa tint (alpha < 1) rather than opaque background
        var sortedCell = host.FindAll(e => renderedRows[0].IsInclusiveAncestorOf(e) && e.GetAttribute("data-sorted") == "true").First();
        string sortedStyle = sortedCell.GetAttribute("style") ?? "";
        Assert.Contains("background-color: #", sortedStyle, StringComparison.Ordinal);
        // 8-digit hex (#rrggbbaa) carries translucency so row inset focus ring & hover remain visible
        Assert.Matches(@"background-color:\s*#[0-9a-fA-F]{8};", sortedStyle);

        // Clicking header still notifies SortChanged even in ExternalSort mode
        var scoreSortBtn = host.FindAll(e => e.GetAttribute("role") == "columnheader" && e.GetAttribute("data-col-key") == "score").Single();
        host.Click(scoreSortBtn);
        Assert.Single(sortEvents);
        Assert.Equal(("score", TableSortDirection.Descending), sortEvents[0]);

        // Double-clicking a normal row activates OnRowActivated
        var rowB = renderedRows[1];
        host.Click(rowB);
        host.Click(rowB);
        Assert.Single(activated);
        Assert.Equal(("r-b", 1), activated[0]);

        // Double-clicking an interactive child button inside a row must NOT trigger OnRowActivated
        var childBtn = host.FindAll(e => renderedRows[0].IsInclusiveAncestorOf(e) && string.Equals(e.Tag, "button", StringComparison.OrdinalIgnoreCase)).First();
        host.Click(childBtn);
        host.Click(childBtn);
        Assert.Single(activated);
        Assert.True(btnClicks >= 2);
    }

    // ---- Issue #59: Controlled null values on DatePicker / TimePicker / Calendar / DateRangePicker / DatePeriodPicker ----

    [Fact]
    public void Issue59_DatePicker_And_TimePicker_ControlledNull_ClearsDisplay_And_TimePickerDefaultTimeIsNull()
    {
        // TimePicker.DefaultTime defaults to null so empty pickers display Placeholder instead of 9:00 AM
        var freshTimePicker = new TimePicker();
        Assert.Null(freshTimePicker.DefaultTime);

        using var host = new ArcTestHost(width: 640f, height: 420f);
        var dateState = new State<DateOnly?>(new DateOnly(2026, 5, 10));
        var timeState = new State<TimeOnly?>(new TimeOnly(14, 30));
        var rangeState = new State<DateRange?>(new DateRange(new DateOnly(2026, 5, 1), new DateOnly(2026, 5, 5)));
        var periodState = new State<DatePeriod?>(DatePeriodMath.ResolveMonth(2026, 5));

        host.Mount(() => new Div
        {
            Class = "flex flex-col gap-3 p-4",
            Children =
            [
                new DatePicker
                {
                    SelectedDate = dateState.Value,
                    SelectedDateChanged = d => dateState.Value = d,
                    Placeholder = "No date",
                },
                new TimePicker
                {
                    SelectedTime = timeState.Value,
                    SelectedTimeChanged = t => timeState.Value = t,
                    Placeholder = "No time",
                },
                new DateRangePicker
                {
                    SelectedRange = rangeState.Value,
                    SelectedRangeChanged = r => rangeState.Value = r,
                    Placeholder = "No range",
                },
                new DatePeriodPicker
                {
                    SelectedPeriod = periodState.Value,
                    SelectedPeriodChanged = p => periodState.Value = p,
                    Placeholder = "No period",
                },
                new TimePicker
                {
                    Placeholder = "Uncontrolled empty",
                },
            ],
        });

        Assert.Contains("2026-05-10", host.FindBySlot("arc-date-picker-trigger")!.TextContent, StringComparison.Ordinal);
        var timeTriggers = host.FindAllBySlot("arc-time-picker-trigger");
        Assert.Contains("2:30 PM", timeTriggers[0].TextContent, StringComparison.Ordinal);
        Assert.Contains("Uncontrolled empty", timeTriggers[1].TextContent, StringComparison.Ordinal);

        // Transition all controlled values to null -> must stay controlled and display placeholders (not stale values or 9:00 AM!)
        dateState.Value = null;
        timeState.Value = null;
        rangeState.Value = null;
        periodState.Value = null;
        host.Frame();

        Assert.Contains("No date", host.FindBySlot("arc-date-picker-trigger")!.TextContent, StringComparison.Ordinal);
        Assert.Contains("No time", host.FindAllBySlot("arc-time-picker-trigger")[0].TextContent, StringComparison.Ordinal);
        Assert.Contains("No range", host.FindBySlot("arc-date-range-picker-trigger")!.TextContent, StringComparison.Ordinal);
        Assert.Contains("No period", host.FindBySlot("arc-date-period-picker-trigger")!.TextContent, StringComparison.Ordinal);
    }

    // ---- Issue #60: Lazy Dialog/Drawer RenderBody & CopyButton.IconOnly + ArcLocalization ----

    [Fact]
    public void Issue60_DialogAndDrawer_RenderBodyIsLazyWhileClosed_And_CopyButtonSupportsIconOnlyAndLocalization()
    {
        using var manager = new LocalizationManager(ArcLocalization.GetCulture("en"));
        manager.AddArcLocalization(typeof(CopyButton).Assembly);
        using var host = new ArcTestHost(width: 640f, height: 420f);
        var tick = new State<int>(0);
        var dialogOpen = new State<bool>(false);
        var drawerOpen = new State<bool>(false);
        int dialogBodyCalls = 0;
        int drawerBodyCalls = 0;

        host.Mount(() =>
        {
            int t = tick.Value;
            return new LocalizationProvider
            {
                Manager = manager,
                Child = new Div
                {
                    Class = "p-4 flex gap-3",
                    Children =
                    [
                        new Dialog
                        {
                            Open = dialogOpen.Value,
                            OpenChanged = v => dialogOpen.Value = v,
                            Children =
                            [
                                new DialogContent
                                {
                                    RenderBody = () =>
                                    {
                                        dialogBodyCalls++;
                                        return new UIText($"Lazy Dialog {t}");
                                    },
                                },
                            ],
                        },
                        new Drawer
                        {
                            Open = drawerOpen.Value,
                            OpenChanged = v => drawerOpen.Value = v,
                            Children =
                            [
                                new DrawerContent
                                {
                                    RenderBody = () =>
                                    {
                                        drawerBodyCalls++;
                                        return new UIText($"Lazy Drawer {t}");
                                    },
                                },
                            ],
                        },
                        new CopyButton
                        {
                            Text = "secret",
                            IconOnly = true,
                            CopiedLabel = "Done!",
                            Class = "size-6",
                        },
                        new CopyButton
                        {
                            Text = "localized",
                            IconOnly = false,
                        },
                    ],
                },
            };
        });

        // Multiple parent rebuilds while closed -> RenderBody must NEVER be called
        tick.Value = 1;
        host.Frame();
        tick.Value = 2;
        host.Frame();
        Assert.Equal(0, dialogBodyCalls);
        Assert.Equal(0, drawerBodyCalls);

        // Opening invokes RenderBody lazily with latest state
        dialogOpen.Value = true;
        host.Frame();
        Assert.Equal(1, dialogBodyCalls);
        Assert.Contains("Lazy Dialog 2", host.FindBySlot("arc-dialog-content")!.TextContent, StringComparison.Ordinal);

        drawerOpen.Value = true;
        host.Frame();
        Assert.Equal(1, drawerBodyCalls);
        Assert.Contains("Lazy Drawer 2", host.FindBySlot("arc-drawer-content")!.TextContent, StringComparison.Ordinal);

        // CopyButton with IconOnly = true + CopiedLabel must NOT inject arc-copy-label
        var copyButtons = host.FindAllBySlot("arc-button");
        Assert.Equal(2, copyButtons.Count);
        Assert.Empty(host.FindAll(e => copyButtons[0].IsInclusiveAncestorOf(e) && e.GetAttribute("data-slot") == "arc-copy-label"));
        Assert.Equal("Copy", copyButtons[0].GetAttribute("aria-label"));

        // CopyButton with IconOnly = false renders localized default "Copy" -> "Copied"
        Assert.NotEmpty(host.FindAll(e => copyButtons[1].IsInclusiveAncestorOf(e) && e.GetAttribute("data-slot") == "arc-copy-label"));
        Assert.Contains("Copy", copyButtons[1].TextContent, StringComparison.Ordinal);
        host.Click(copyButtons[1]);
        host.AdvanceClock(50);
        Assert.Contains("Copied", copyButtons[1].TextContent, StringComparison.Ordinal);

        // Switch culture to zh-Hans -> localized "复制" / "已复制"
        manager.SetCulture(ArcLocalization.GetCulture("zh-Hans"));
        tick.Value = 3;
        host.Frame();
        var zhButtons = host.FindAllBySlot("arc-button");
        Assert.Equal("复制", zhButtons[0].GetAttribute("aria-label"));
        Assert.Contains("已复制", zhButtons[1].TextContent, StringComparison.Ordinal);
    }

    // ---- Issue #71: Float [0..1] Color channels in DonutChart, WaffleChart, IllustrationRendererPalette, PropertyGridToken ----

    [Fact]
    public void Issue71_DonutAndWaffleCharts_AndSiblings_TreatColorChannelsAsFloat0To1()
    {
        var a = Color.FromRgb(200, 40, 120);
        var b = Color.FromRgb(20, 180, 60);

        // DonutChartMath.LerpColor must interpolate in [0, 1] float space (not cast 0..1 to byte 0..1!)
        var midDonut = DonutChartMath.LerpColor(a, b, 0.5);
        Assert.InRange(midDonut.R, 0.40f, 0.46f);
        Assert.InRange(midDonut.G, 0.40f, 0.46f);
        Assert.InRange(midDonut.B, 0.32f, 0.38f);
        Assert.InRange(midDonut.A, 0.99f, 1.0f);

        // WaffleChartMath.WithAlpha & LerpSrgb must keep float [0, 1] alpha and channels
        var waffleHalf = WaffleChartMath.WithAlpha(a, 0.5);
        Assert.InRange(waffleHalf.A, 0.49f, 0.51f);
        var midWaffle = WaffleChartMath.LerpSrgb(a, b, 0.5);
        Assert.InRange(midWaffle.A, 0.99f, 1.0f);
        Assert.InRange(midWaffle.R, 0.40f, 0.46f);

        // Bonus sibling check: PropertyGridTokens.ResolvePalette uses FormatCss with valid 0..255 byte channels (not 0..1 floats)
        var pgPalette = PropertyGridTokens.ResolvePalette(ArcThemeManager.Tokens, PropertyGridDensity.Regular);
        Assert.Matches(@"^rgba?\(\d{1,3},\d{1,3},\d{1,3}(,0?\.\d+|,1)?\)$", pgPalette.SurfaceBgCss);
        Assert.Matches(@"^rgba?\(\d{1,3},\d{1,3},\d{1,3}(,0?\.\d+|,1)?\)$", pgPalette.SelectedRowBgCss);
        Assert.DoesNotContain("0.004", pgPalette.SurfaceBgCss, StringComparison.Ordinal);

        // Render DonutChart with legend and verify legend pixels are actually visible (not ~0.4% ghost opacity)
        using var host = new ArcTestHost(width: 560f, height: 240f);
        host.Mount(new DonutChart
        {
            Data =
            [
                new ChartDatum("Failed", 7, Color.FromRgb(186, 37, 125)),
                new ChartDatum("Succeeded", 7, Color.FromRgb(0, 100, 50)),
                new ChartDatum("Cancelled", 1, Color.FromRgb(124, 146, 165)),
            ],
            ShowLegend = true,
            Diameter = 152,
            AnimateOnMount = false,
        });

        var legendEl = host.FindBySlot("arc-donut-legend")!;
        using var bmp = host.RenderBitmap(Color.White);
        var rect = legendEl.BoundingRect;
        int visibleLegendPixels = 0;
        int x0 = Math.Clamp((int)rect.X, 0, bmp.Width - 1);
        int y0 = Math.Clamp((int)rect.Y, 0, bmp.Height - 1);
        int x1 = Math.Clamp((int)rect.Right, 0, bmp.Width);
        int y1 = Math.Clamp((int)rect.Bottom, 0, bmp.Height);
        for (int y = y0; y < y1; y++)
        {
            for (int x = x0; x < x1; x++)
            {
                var px = bmp.GetPixel(x, y);
                // Distinctly darker than white background (proving swatch dots & legend text aren't 1/255 ghost pixels)
                if (px.R < 0.85f || px.G < 0.85f || px.B < 0.85f)
                {
                    visibleLegendPixels++;
                }
            }
        }
        Assert.True(visibleLegendPixels > 120, $"Expected visible legend swatch dots and text pixels, got only {visibleLegendPixels}");
    }

    [Fact]
    public void WindowCaptionButtons_EmitsWindowRegionsByDefault_AndSupportsOptOutAndCustomClasses()
    {
        using var host = new ArcTestHost(width: 480f, height: 120f);
        host.Mount(new Div
        {
            Class = "flex items-center gap-4 p-4",
            Children =
            [
                new WindowCaptionButtons
                {
                    IsMaximized = true,
                    MaximizeIcon = ArcIcons.Square,
                    RestoreIcon = ArcIcons.Copy,
                    ButtonClass = "h-12 w-11 rounded-none",
                    CloseButtonClass = "h-12 w-11 rounded-none hover:bg-[#c42b1c]",
                },
                new WindowCaptionButtons
                {
                    EmitWindowRegions = false,
                },
            ],
        });

        var minBtns = host.FindAllBySlot("arc-caption-minimize");
        var maxBtns = host.FindAllBySlot("arc-caption-maximize");
        var closeBtns = host.FindAllBySlot("arc-caption-close");
        Assert.Equal(2, minBtns.Count);
        Assert.Equal(2, maxBtns.Count);
        Assert.Equal(2, closeBtns.Count);

        Assert.Equal("minimize", minBtns[0].GetAttribute("data-window-region"));
        Assert.Equal("maximize", maxBtns[0].GetAttribute("data-window-region"));
        Assert.Equal("close", closeBtns[0].GetAttribute("data-window-region"));

        Assert.Null(minBtns[1].GetAttribute("data-window-region"));
        Assert.Null(maxBtns[1].GetAttribute("data-window-region"));
        Assert.Null(closeBtns[1].GetAttribute("data-window-region"));
    }

    [Fact]
    public void PasswordField_ForwardsLeadingAndOnSubmit_AndDatePickersStayNarrowSafe()
    {
        using var host = new ArcTestHost(width: 320f, height: 240f);
        int submitted = 0;

        host.Mount(new Div
        {
            Style = "width: 140px;",
            Class = "flex flex-col gap-2 p-2",
            Children =
            [
                new PasswordField
                {
                    Id = "pw-leading",
                    Value = "secret",
                    Leading = new UIText("LOCK"),
                    OnSubmit = _ => submitted++,
                },
                new DatePicker { Placeholder = "Pick" },
                new DateRangePicker { Placeholder = "Range" },
            ],
        });

        Assert.NotNull(host.FindBySlot("arc-input-leading"));
        var inputEl = host.FindById("pw-leading")!;
        host.Click(inputEl);
        host.KeyDown(inputEl, PhysicalKey.Enter, "Enter");
        Assert.Equal(1, submitted);

        var dpTrigger = host.FindBySlot("arc-date-picker-trigger")!;
        var drTrigger = host.FindBySlot("arc-date-range-picker-trigger")!;
        Assert.True(dpTrigger.BoundingRect.Width <= 140f, $"DatePicker overflowed narrow container: {dpTrigger.BoundingRect.Width}");
        Assert.True(drTrigger.BoundingRect.Width <= 140f, $"DateRangePicker overflowed narrow container: {drTrigger.BoundingRect.Width}");
    }

    private sealed partial class MethodGroupRenderBodyHost : Component
    {
        public readonly State<bool> DialogOpen = new(false);
        public readonly State<bool> DrawerOpen = new(false);
        public readonly State<int> ParentRev = new(0);
        public string MutableDraft = "initial";
        public int DialogCalls;
        public int DrawerCalls;

        private Node BuildDialogBody()
        {
            DialogCalls++;
            return new UIText($"DialogDraft:{MutableDraft}");
        }

        protected override Node Build()
        {
            _ = ParentRev.Value;
            return new Div
            {
                Children =
                [
                    new Dialog
                    {
                        Open = DialogOpen.Value,
                        OpenChanged = v => DialogOpen.Value = v,
                        Children = [new DialogContent { RenderBody = BuildDialogBody }],
                    },
                    new Drawer
                    {
                        Open = DrawerOpen.Value,
                        OpenChanged = v => DrawerOpen.Value = v,
                        Children = [new DrawerContent { RenderBody = () => { DrawerCalls++; return new UIText($"DrawerDraft:{MutableDraft}"); } }],
                    },
                ],
            };
        }
    }

    [Fact]
    public void DialogAndDrawer_RenderBody_MethodGroupAndThisOnlyLambda_RefreshOnParentRebuildWhileOpen()
    {
        using var host = new ArcTestHost(width: 640f, height: 420f);
        var comp = new MethodGroupRenderBodyHost();
        host.Mount(comp);

        // Closed rebuilds must never invoke RenderBody
        comp.MutableDraft = "closed-edit";
        comp.ParentRev.Value++;
        host.Frame();
        Assert.Equal(0, comp.DialogCalls);
        Assert.Equal(0, comp.DrawerCalls);

        // Open both overlays -> RenderBody renders current non-state field
        comp.DialogOpen.Value = true;
        comp.DrawerOpen.Value = true;
        host.Frame();
        Assert.Contains("DialogDraft:closed-edit", host.FindBySlot("arc-dialog-content")!.TextContent, StringComparison.Ordinal);
        Assert.Contains("DrawerDraft:closed-edit", host.FindBySlot("arc-drawer-content")!.TextContent, StringComparison.Ordinal);

        // Mutate non-State field + bump parent State<int> -> both method-group and this-only lambda RenderBody MUST refresh!
        comp.MutableDraft = "live-updated";
        comp.ParentRev.Value++;
        host.Frame();
        Assert.Contains("DialogDraft:live-updated", host.FindBySlot("arc-dialog-content")!.TextContent, StringComparison.Ordinal);
        Assert.Contains("DrawerDraft:live-updated", host.FindBySlot("arc-drawer-content")!.TextContent, StringComparison.Ordinal);
    }

    [Fact]
    public void ScrollArea_DoesNotClipCornersByDefault_AndSupportsViewportClassPadding()
    {
        using var host = new ArcTestHost(width: 480f, height: 360f);

        host.Mount(new Div
        {
            Class = "flex flex-col gap-4 p-4 bg-surface",
            Children =
            [
                // 1. Default ScrollArea (e.g., dialog/drawer body with ViewportClass padding)
                new ScrollArea
                {
                    Rest = new AttributeDictionary { ["id"] = "sa-default" },
                    Class = "w-[360px] h-[140px]",
                    ViewportClass = "px-4 py-3",
                    ShowFadeMask = false,
                    Children =
                    [
                        new Div
                        {
                            Id = "sa-default-box",
                            Style = "width: 100%; height: 116px; background-color: #111111;",
                        },
                    ],
                },
                // 2. Explicitly rounded bordered ScrollArea with ViewportClass padding
                new ScrollArea
                {
                    Rest = new AttributeDictionary { ["id"] = "sa-rounded" },
                    Class = "w-[360px] h-[100px] rounded-panel border border-border",
                    ViewportClass = "p-3",
                    ShowFadeMask = false,
                    Children =
                    [
                        new Div { Style = "width: 100%; height: 60px;" },
                    ],
                },
            ],
        });

        var defaultRoot = host.FindById("sa-default")!;
        var defaultViewport = host.FindAllBySlot("arc-scroll-area-viewport").First(e => defaultRoot.IsInclusiveAncestorOf(e));
        var defaultBox = host.FindById("sa-default-box")!;

        // Default ScrollArea must not impose rounded-panel (26px) clipping on root or viewport
        Assert.Equal(0f, defaultRoot.ComputedStyle!.BorderTopLeftRadius.Horizontal.Resolve(100f));
        Assert.Equal(0f, defaultRoot.ComputedStyle.BorderBottomRightRadius.Horizontal.Resolve(100f));
        Assert.Equal(0f, defaultViewport.ComputedStyle!.BorderTopLeftRadius.Horizontal.Resolve(100f));
        Assert.Equal(0f, defaultViewport.ComputedStyle.BorderBottomLeftRadius.Horizontal.Resolve(100f));
        Assert.Equal(0f, defaultViewport.ComputedStyle.BorderBottomRightRadius.Horizontal.Resolve(100f));

        // ViewportClass padding must be border-box so viewport fits cleanly inside root with zero horizontal overflow
        Assert.InRange(MathF.Abs(defaultViewport.BoundingRect.Width - defaultRoot.BoundingRect.Width), 0f, 1f);
        Assert.Equal(0, defaultViewport.ScrollController.MaxOffset.X, 1);
        Assert.InRange(defaultBox.BoundingRect.Left - defaultRoot.BoundingRect.Left, 15f, 17f);
        Assert.InRange(defaultBox.BoundingRect.Top - defaultRoot.BoundingRect.Top, 11f, 13f);

        // Verify actual rendered corners of the child box are completely unclipped (dark pixels, not white surface)
        using var bmp = host.RenderBitmap(Color.White);
        var boxRect = defaultBox.BoundingRect;
        var tl = bmp.GetPixel((int)boxRect.Left + 2, (int)boxRect.Top + 2);
        var bl = bmp.GetPixel((int)boxRect.Left + 2, (int)boxRect.Bottom - 2);
        var br = bmp.GetPixel((int)boxRect.Right - 2, (int)boxRect.Bottom - 2);
        Assert.True(tl.R < 0.2f && tl.G < 0.2f && tl.B < 0.2f, $"Top-left corner clipped: {tl}");
        Assert.True(bl.R < 0.2f && bl.G < 0.2f && bl.B < 0.2f, $"Bottom-left corner clipped: {bl}");
        Assert.True(br.R < 0.2f && br.G < 0.2f && br.B < 0.2f, $"Bottom-right corner clipped: {br}");

        // Explicitly rounded ScrollArea keeps radius on root without forcing rounded-[inherit] onto padded viewport
        var roundedRoot = host.FindById("sa-rounded")!;
        var roundedViewport = host.FindAllBySlot("arc-scroll-area-viewport").First(e => roundedRoot.IsInclusiveAncestorOf(e));
        Assert.True(roundedRoot.ComputedStyle!.BorderTopLeftRadius.Horizontal.Resolve(100f) > 0f);
        Assert.Equal(0f, roundedViewport.ComputedStyle!.BorderTopLeftRadius.Horizontal.Resolve(100f));
    }
}
