using System;
using System.Collections.Generic;
using System.Globalization;
using System.Runtime.CompilerServices;
using AwA.Arc;
using AwA.Arc.Gallery.Catalog;
using AwA.Arc.Motion;
using AwA.Arc.Special;
using AwAUI;
using AwAUI.Tailwind;
using AwAUI.UI;
using ArcButton = AwA.Arc.Button;
using ArcSegmentedControl = AwA.Arc.SegmentedControl;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Gallery.Demos.Components;

internal static class WindowRangeDemoRegistration
{
#pragma warning disable CA2255
    [ModuleInitializer]
#pragma warning restore CA2255
    internal static void Register()
    {
        ComponentDemoRegistry.RegisterSpecialItem(
            "special-controls",
            "WindowRange",
            new SpecialDemoItem(
                "WindowRange",
                "A movable window over a live area chart that you resize by its edges or fling to pan, with dates that roll as it moves.",
                static () => new WindowRangeDemoShowcase()));
    }
}

/// <summary>
/// Official ArcGallery showcase for <see cref="WindowRange"/> featuring the 1:1 <c>Report</c> demo
/// plus interactive Accent &amp; limits and Motion &amp; states playgrounds.
/// </summary>
public sealed partial class WindowRangeDemoShowcase : Component
{
    private readonly State<int> _tabIndex = new(0);

    private static readonly (string Label, string Caption)[] Tabs =
    [
        ("Report", "Official Arc Report card: 182 days of daily sessions with live climbing visits, spring-animated total & trend comparison, quick 7d/30d/90d presets, odometer-rolling date readouts, momentum flick coast, and month axis ticks."),
        ("Accent & limits", "Custom Accent overrides both frame and series line; MinSpan/MaxSpan constrain resizing with rubber-band stretch past limits; scroll the wheel over the chart to zoom around the cursor."),
        ("Motion & states", "Compare Reduced motion (instant snaps without roll, coast, stretch, morph, or pulse), compact ShowSpan = false layout, and Disabled state."),
    ];

    protected override Node Build()
    {
        int active = _tabIndex.Value;

        var tabButtons = new NodeList(Tabs.Length);
        for (int i = 0; i < Tabs.Length; i++)
        {
            int idx = i;
            bool selected = active == idx;
            var btn = new UIButton
            {
                Class = TailwindMerge.Cn(
                    "inline-flex items-center justify-center rounded-pill px-3.5 py-1.5 text-xs font-medium transition-colors cursor-pointer select-none outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                    selected
                        ? "bg-foreground text-background shadow-resting"
                        : "bg-surface text-secondary border border-border hover:bg-surface-muted hover:text-foreground"),
                OnClick = _ => _tabIndex.Value = idx,
                Children = [new UIText(Tabs[i].Label)],
            };
            btn.Attributes["type"] = "button";
            btn.Attributes["data-slot"] = $"window-range-demo-tab-{idx}";
            tabButtons.Add(btn);
        }

        Node stage = active switch
        {
            1 => new WindowRangeAccentLimitsView { Key = "wr-tab-accent" },
            2 => new WindowRangeMotionStatesView { Key = "wr-tab-motion" },
            _ => new WindowRangeReportView { Key = "wr-tab-report" },
        };

        return new Div
        {
            Class = "flex w-full flex-col items-center gap-5 rounded-[16px] border border-border bg-background/60 p-6",
            Style = "min-height: 360px;",
            Children =
            [
                new Div
                {
                    Class = "flex flex-wrap items-center justify-center gap-1.5",
                    Children = tabButtons,
                },
                new Div
                {
                    Class = "flex w-full items-center justify-center py-2",
                    Children = [stage],
                },
                new UIText(Tabs[active].Caption)
                {
                    Class = "max-w-[600px] text-center text-xs text-muted",
                    Style = "line-height: 18px;",
                },
            ],
        };
    }
}

/// <summary>
/// Exact 1:1 port of official ArcGallery <c>Demos/Sliders/WindowRange/Report.axaml</c> and <c>Report.axaml.cs</c>.
/// </summary>
public sealed partial class WindowRangeReportView : Component
{
    private static readonly DateTime s_firstDay = new(2026, 3, 2);
    private static readonly CultureInfo s_culture = global::AwA.Arc.ArcCulture.Get("en-US");
    private static readonly TimeSpan s_liveInterval = TimeSpan.FromMilliseconds(2250);
    private static readonly SpringSpec s_totalSpring = SpringSpec.FromPhysical(150, 28);
    private static readonly SegmentedOption[] s_presetOptions =
    [
        new("7", "7d"),
        new("30", "30d"),
        new("90", "90d"),
    ];

    private readonly double[] _sessions;
    private readonly WindowRangeTick[] _ticks;
    private readonly Random _random = new(11);
    private readonly MotionValue _total;
    private readonly State<(int Start, int End, int LiveRev)> _window;
    private WindowRange? _range;
    private IDisposable? _liveTimer;
    private Ref<Element>? _demoRoot;
    private DemoViewport? _viewport;

    public bool EnableLiveUpdates { get; set; } = true;

    public WindowRangeReportView()
    {
        _sessions = SampleSessions();
        int last = _sessions.Length - 1;
        _ticks = MonthTicks(last);
        int start = last - 29;
        _window = new State<(int, int, int)>((start, last, 0));
        _total = new MotionValue(Sum(_sessions, start, last));
    }

    protected override void OnMount()
    {
        if (EnableLiveUpdates)
        {
            ScheduleLiveTick();
        }
    }

    protected override void OnUnmount()
    {
        _viewport?.Cancel();
        _liveTimer?.Dispose();
        _liveTimer = null;
        _total.Dispose();
    }

    private void ScheduleLiveTick()
    {
        if (!IsMounted || Root?.Clock is not { } clock || !EnableLiveUpdates)
        {
            return;
        }
        _liveTimer = clock.Schedule(s_liveInterval, OnLiveTick);
    }

    private void OnLiveTick()
    {
        _liveTimer = null;
        if (!IsMounted || !EnableLiveUpdates)
        {
            return;
        }

        if (DemoViewport.Enabled && _demoRoot is not null &&
            (_viewport ??= new(_demoRoot, ScheduleLiveTick)).WaitIfHidden(Root))
            return;

        _sessions[^1] += _random.Next(4, 46);
        _range?.SetData((double[])_sessions.Clone());
        var cur = _window.Peek();
        double total = Sum(_sessions, cur.Start, cur.End);
        _total.AnimateTo(Root?.Clock, total, s_totalSpring);
        _window.Value = (cur.Start, cur.End, cur.LiveRev + 1);
        ScheduleLiveTick();
    }

    private void OnRangeChanged(double start, double end)
    {
        int s = (int)Math.Round(start);
        int e = (int)Math.Round(end);
        var cur = _window.Peek();
        double total = Sum(_sessions, s, e);
        _total.AnimateTo(Root?.Clock, total, s_totalSpring);
        if (cur.Start != s || cur.End != e)
        {
            _window.Value = (s, e, cur.LiveRev);
        }
    }

    private void OnPresetSelected(string value)
    {
        if (!int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int length))
        {
            return;
        }
        int last = _sessions.Length - 1;
        _range?.SetRange(last - length + 1, last);
    }

    private void OnRangeReady(WindowRange range) => _range = range;

    private double RoundedTotal() => Math.Round(_total.Value);

    protected override Node Build()
    {
        var (start, end, _) = _window.Value;
        int last = _sessions.Length - 1;
        int length = end - start + 1;
        double total = Sum(_sessions, start, end);

        string matchedPreset = end == last && length is 7 or 30 or 90
            ? length.ToString(CultureInfo.InvariantCulture)
            : "";

        Node trendRow;
        if (start - length < 0)
        {
            trendRow = new Div
            {
                Class = "flex items-center gap-1",
                Style = "height:18.2px;",
                Children =
                [
                    new UIText("Nothing earlier to compare with")
                    {
                        Class = "text-[13px] text-muted truncate",
                    },
                ],
            };
        }
        else
        {
            double previous = Sum(_sessions, start - length, start - 1);
            double change = previous > 0.0 ? (total - previous) / previous : 0.0;
            bool up = change >= 0.0;
            string percent = Math.Abs(change).ToString("P1", s_culture).Replace(" ", "", StringComparison.Ordinal);
            string changeText = (up ? "+" : "−") + percent;
            string toneClass = up ? "text-success" : "text-danger";
            var glyph = new AwAUI.UI.Svg(up ? ArcIcons.TrendingUp : ArcIcons.TrendingDown)
            {
                Class = $"size-4 shrink-0 pointer-events-none {toneClass}",
            };
            glyph.Attributes["aria-hidden"] = "true";

            trendRow = new Div
            {
                Class = "flex items-center gap-1",
                Style = "height:18.2px;",
                Children =
                [
                    glyph,
                    new UIText(changeText)
                    {
                        Class = $"text-[13px] font-medium {toneClass}",
                        Style = "font-variant-numeric:tabular-nums;",
                    },
                    new UIText($"vs the previous {length:N0} days")
                    {
                        Class = "text-[13px] text-muted truncate",
                    },
                ],
            };
        }

        var presets = new ArcSegmentedControl
        {
            Options = s_presetOptions,
            Value = matchedPreset,
            ValueChanged = OnPresetSelected,
            Size = ControlSize.Small,
            Rest = new AttributeDictionary
            {
                ["aria-label"] = "Quick ranges",
                ["data-slot"] = "window-range-report-presets",
            },
        };

        var totalText = UIText.BindFormatted(RoundedTotal, "N0", s_culture);
        totalText.Class = "font-medium text-foreground";
        totalText.Style = "font-size:28px;line-height:30.8px;letter-spacing:-0.84px;font-variant-numeric:tabular-nums;";

        var header = new Div
        {
            Class = "flex flex-wrap items-start justify-between gap-4",
            Children =
            [
                new Div
                {
                    Class = "flex flex-col",
                    Style = "gap:2px;",
                    Children =
                    [
                        new UIText("Sessions")
                        {
                            Class = "text-[13px] text-secondary",
                            Style = "line-height:18.2px;",
                        },
                        totalText,
                        trendRow,
                    ],
                },
                presets,
            ],
        };

        var range = new WindowRange
        {
            Label = "Report range",
            Data = _sessions,
            Start = last - 29,
            End = last,
            MinSpan = 6,
            ChartHeight = 144f,
            IsLive = true,
            ValueFormatter = FormatDay,
            SpanFormatter = FormatDaysSpan,
            Ticks = _ticks,
            OnReady = OnRangeReady,
            OnValueChanged = OnRangeChanged,
        };

        var card = new Div
        {
            Ref = DemoViewport.Enabled ? _demoRoot ??= new() : null,
            Class = "flex w-full flex-col border border-border bg-surface",
            Style = "max-width:744px;padding:20px 18px 18px 18px;border-radius:24px;gap:18px;",
            Children = [header, range],
        };
        card.Attributes["data-slot"] = "window-range-report-card";
        return card;
    }

    public static string FormatDay(double index) => s_firstDay.AddDays(index).ToString("MMM d", s_culture);

    public static string FormatDaysSpan(double span) => $"{span + 1:N0} days";

    public static WindowRangeTick[] MonthTicks(int last)
    {
        var ticks = new List<WindowRangeTick>();
        for (int i = 1; i <= last; i++)
        {
            var day = s_firstDay.AddDays(i);
            if (day.Day == 1)
            {
                ticks.Add(new WindowRangeTick(i, day.ToString("MMM", s_culture)));
            }
        }
        return ticks.ToArray();
    }

    /// <summary>
    /// Exact 182-day daily sessions sample from official ArcGallery <c>Report.axaml.cs</c>:
    /// slow climb, quiet weekends, early June launch spike + plateau, partial today.
    /// </summary>
    public static double[] SampleSessions()
    {
        var random = new Random(23);
        var values = new double[182];
        const int launch = 97;
        for (int i = 0; i < values.Length; i++)
        {
            var day = s_firstDay.AddDays(i).DayOfWeek;
            double weekday = day switch
            {
                DayOfWeek.Saturday => 0.7,
                DayOfWeek.Sunday => 0.66,
                DayOfWeek.Monday => 1.04,
                DayOfWeek.Friday => 0.94,
                _ => 1.0,
            };
            double trend = 1500.0 + i * 4.2;
            double lift = i < launch ? 0.0 : 480.0 + 900.0 * Math.Exp(-(i - launch) / 2.2);
            double noise = 1.0 + (random.NextDouble() - 0.5) * 0.12;
            values[i] = Math.Round((trend + lift) * weekday * noise);
        }
        values[^1] = Math.Round(values[^1] * 0.34);
        return values;
    }

    private static double Sum(double[] values, int from, int to)
    {
        double sum = 0.0;
        int lo = Math.Max(0, from);
        int hi = Math.Min(values.Length - 1, to);
        for (int i = lo; i <= hi; i++)
        {
            sum += values[i];
        }
        return sum;
    }
}

/// <summary>Accent override + MinSpan/MaxSpan + fractional Step + wheel zoom playground.</summary>
internal sealed partial class WindowRangeAccentLimitsView : Component
{
    private static readonly double[] s_latency =
    [
        42, 46, 44, 51, 58, 63, 59, 54, 48, 45, 50, 62,
        78, 94, 112, 86, 72, 65, 61, 58, 64, 71, 68, 60,
        55, 52, 57, 66, 74, 69, 63, 59, 56, 62, 68, 64,
        58, 53, 49, 52, 56, 61, 58, 54, 51, 48, 46, 49,
    ];

    private static readonly WindowRangeTick[] s_hourTicks =
    [
        new(0, "00:00"),
        new(6, "06:00"),
        new(12, "12:00"),
        new(18, "18:00"),
        new(24, "24:00"),
    ];

    private static readonly (string Name, Color? Color)[] s_accents =
    [
        ("Theme", null),
        ("Cobalt", Color.FromRgb(0x2E, 0x6F, 0xE8)),
        ("Emerald", Color.FromRgb(0x0F, 0x9D, 0x7A)),
        ("Coral", Color.FromRgb(0xE0, 0x53, 0x3D)),
    ];

    private readonly State<int> _accentIdx = new(1);
    private WindowRange? _range;

    protected override Node Build()
    {
        int idx = _accentIdx.Value;
        var swatchButtons = new NodeList(s_accents.Length);
        for (int i = 0; i < s_accents.Length; i++)
        {
            int cur = i;
            swatchButtons.Add(new ArcButton
            {
                Variant = idx == cur ? ButtonVariant.Primary : ButtonVariant.Secondary,
                Size = ControlSize.Small,
                OnClick = _ => _accentIdx.Value = cur,
                Children = [new UIText(s_accents[i].Name)],
            });
        }

        return new Div
        {
            Class = "flex w-full flex-col border border-border bg-surface",
            Style = "max-width:744px;padding:20px 18px 18px 18px;border-radius:24px;gap:16px;",
            Children =
            [
                new Div
                {
                    Class = "flex flex-wrap items-center justify-between gap-3",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex flex-col gap-0.5",
                            Children =
                            [
                                new UIText("API p95 latency (24h)") { Class = "text-sm font-medium text-foreground" },
                                new UIText("Step 0.5h · MinSpan 3h · MaxSpan 12h") { Class = "text-xs text-muted" },
                            ],
                        },
                        new Div
                        {
                            Class = "flex flex-wrap items-center gap-1.5",
                            Children = swatchButtons,
                        },
                    ],
                },
                new WindowRange
                {
                    Label = "Latency window",
                    Data = s_latency,
                    Minimum = 0.0,
                    Maximum = 24.0,
                    Start = 6.0,
                    End = 14.0,
                    Step = 0.5,
                    LargeStep = 2.0,
                    MinSpan = 3.0,
                    MaxSpan = 12.0,
                    ChartHeight = 120f,
                    Accent = s_accents[idx].Color,
                    ValueFormatter = v => FormattableString.Invariant($"{v:0.#}h"),
                    SpanFormatter = s => FormattableString.Invariant($"{s:0.#} hrs"),
                    Ticks = s_hourTicks,
                    OnReady = r => _range = r,
                },
                new Div
                {
                    Class = "flex flex-wrap items-center gap-2",
                    Children =
                    [
                        new ArcButton
                        {
                            Variant = ButtonVariant.Secondary,
                            Size = ControlSize.Small,
                            OnClick = _ => _range?.SetRange(5.0, 9.5),
                            Children = [new UIText("Peak spike (5h–9.5h)")],
                        },
                        new ArcButton
                        {
                            Variant = ButtonVariant.Secondary,
                            Size = ControlSize.Small,
                            OnClick = _ => _range?.SetRange(12.0, 24.0),
                            Children = [new UIText("Max 12h window")],
                        },
                    ],
                },
            ],
        };
    }
}

/// <summary>Reduced motion, compact ShowSpan = false, and Disabled states.</summary>
internal sealed partial class WindowRangeMotionStatesView : Component
{
    private static readonly double[] s_data = WindowRangeReportView.SampleSessions();
    private WindowRange? _reducedRange;

    protected override Node Build()
    {
        int last = s_data.Length - 1;
        var ticks = WindowRangeReportView.MonthTicks(last);

        return new Div
        {
            Class = "flex w-full flex-col gap-5",
            Style = "max-width:744px;",
            Children =
            [
                new Div
                {
                    Class = "flex flex-col gap-3 rounded-[20px] border border-border bg-surface p-4",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex items-center justify-between gap-2",
                            Children =
                            [
                                new UIText("Reduced motion (immediate snaps, no coast/roll/pulse)") { Class = "text-xs font-medium text-secondary" },
                                new ArcButton
                                {
                                    Variant = ButtonVariant.Secondary,
                                    Size = ControlSize.Small,
                                    OnClick = _ => _reducedRange?.SetRange(last - 89, last),
                                    Children = [new UIText("Jump to 90d")],
                                },
                            ],
                        },
                        new WindowRange
                        {
                            Label = "Reduced motion range",
                            Data = s_data,
                            Start = last - 29,
                            End = last,
                            MinSpan = 6,
                            ChartHeight = 96f,
                            IsLive = true,
                            MotionLevelOverride = ArcMotionLevel.Reduced,
                            ValueFormatter = WindowRangeReportView.FormatDay,
                            SpanFormatter = WindowRangeReportView.FormatDaysSpan,
                            Ticks = ticks,
                            OnReady = r => _reducedRange = r,
                        },
                    ],
                },
                new Div
                {
                    Class = "grid grid-cols-1 gap-4 md:grid-cols-2",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex flex-col gap-2 rounded-[20px] border border-border bg-surface p-4",
                            Children =
                            [
                                new UIText("Compact (ShowSpan = false)") { Class = "text-xs font-medium text-secondary" },
                                new WindowRange
                                {
                                    Label = "Compact range",
                                    Data = s_data,
                                    Start = last - 45,
                                    End = last - 10,
                                    ShowSpan = false,
                                    ChartHeight = 84f,
                                    ValueFormatter = WindowRangeReportView.FormatDay,
                                },
                            ],
                        },
                        new Div
                        {
                            Class = "flex flex-col gap-2 rounded-[20px] border border-border bg-surface p-4",
                            Children =
                            [
                                new UIText("Disabled (opacity 0.5)") { Class = "text-xs font-medium text-secondary" },
                                new WindowRange
                                {
                                    Label = "Disabled range",
                                    Data = s_data,
                                    Start = last - 60,
                                    End = last - 15,
                                    ChartHeight = 84f,
                                    Disabled = true,
                                    ValueFormatter = WindowRangeReportView.FormatDay,
                                    SpanFormatter = WindowRangeReportView.FormatDaysSpan,
                                },
                            ],
                        },
                    ],
                },
            ],
        };
    }
}
