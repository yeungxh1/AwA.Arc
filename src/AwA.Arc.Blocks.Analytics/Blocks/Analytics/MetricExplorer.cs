using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using AwAUI;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Blocks;

/// <summary>
/// Interactive metric explorer with selectable KPI cards, metric tab switcher,
/// range window presets (7D / 30D / 90D / 1Y), prior-period comparison toggle,
/// and interactive <see cref="LineChart"/> with day scrubber readout.
/// </summary>
public sealed partial class MetricExplorer : Component
{
    private static readonly SegmentedOption[] RangeOptions =
    [
        new("7d", "7D"),
        new("30d", "30D"),
        new("90d", "90D"),
        new("1y", "1Y"),
    ];

    private static readonly SegmentedOption[] MetricTabs =
    [
        new("sessions", "Sessions"),
        new("signups", "Signups"),
        new("revenue", "Revenue"),
        new("latency", "p95 Latency"),
    ];

    private readonly State<string> _metric = new("sessions");
    private readonly State<string> _range = new("30d");
    private readonly State<bool> _comparePrior = new(true);
    private readonly State<int> _scrubIndex = new(11);
    private readonly State<string> _announcement = new("");
    private int _currentMaxIdx = 11;
    private Action<int?>? _onLineActiveIndexChanged;

    private static readonly Dictionary<(string Metric, string Range), (string[] Labels, double[] Current, double[] Prior, string Prefix, string Suffix, string Headline, double DeltaPct, bool PositiveGood)> s_seriesCache = new();

    private void OnLineActiveIndexChanged(int? idx)
    {
        if (idx.HasValue)
        {
            int clamped = Math.Clamp(idx.Value, 0, _currentMaxIdx);
            if (_scrubIndex.Peek() != clamped) _scrubIndex.Value = clamped;
        }
    }

    public string Title { get; set; } = "Metric explorer";
    public string Subtitle { get; set; } = "Switch metrics, move the range window, and compare against the preceding period.";
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        var tokens = ArcThemeManager.Tokens;
        string metric = _metric.Value;
        string range = _range.Value;
        bool comparePrior = _comparePrior.Value;

        var (labels, current, prior, unitPrefix, unitSuffix, headline, deltaPct, positiveGood) = GenerateSeries(metric, range);
        int maxIdx = Math.Max(0, current.Length - 1);
        _currentMaxIdx = maxIdx;
        _onLineActiveIndexChanged ??= OnLineActiveIndexChanged;

        var headerTrailing = new SegmentedControl
        {
            Options = RangeOptions,
            Value = range,
            Size = ControlSize.Small,
            OnValueChange = v =>
            {
                _range.Value = v;
                _scrubIndex.Value = Math.Max(0, GenerateSeries(metric, v).Current.Length - 1);
                _announcement.Value = "Range window switched to " + v.ToUpperInvariant();
            },
        };

        // Selectable KPI cards strip (real buttons for keyboard accessibility)
        var kpiCards = new NodeList(MetricTabs.Length);
        for (int i = 0; i < MetricTabs.Length; i++)
        {
            var tab = MetricTabs[i];
            var summary = GenerateSeries(tab.Value, range);
            bool active = string.Equals(metric, tab.Value, StringComparison.Ordinal);
            bool isGood = summary.PositiveGood ? summary.DeltaPct >= 0 : summary.DeltaPct <= 0;

            var cardBtn = new UIButton
            {
                Key = tab.Value,
                Class = BlockParts.Cn(
                    "flex flex-col items-stretch gap-1 rounded-panel border px-4 py-3 text-left transition-colors cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                    active ? "border-accent bg-accent-subtle/40" : "border-border bg-surface-raised hover:border-border-strong"),
                OnClick = _ =>
                {
                    _metric.Value = tab.Value;
                    _announcement.Value = "Switched metric explorer to " + tab.Label;
                },
                Children =
                [
                    new Div { Class = "text-xs font-medium text-secondary", Children = [new UIText(tab.Label)] },
                    new Div { Class = "text-xl font-semibold tracking-tight text-foreground tabular-nums", Children = [new UIText(summary.Headline)] },
                    new Div
                    {
                        Class = BlockParts.Cn("text-xs font-medium tabular-nums", isGood ? "text-success" : "text-danger"),
                        Children = [new UIText(BlockParts.FormatSignedPercent(summary.DeltaPct) + " vs prior")],
                    },
                ],
            };
            cardBtn.Attributes["type"] = "button";
            cardBtn.Attributes["aria-pressed"] = active ? "true" : "false";
            kpiCards.Add(cardBtn);
        }

        // Chart series
        var series = new List<LineSeries>
        {
            new(MetricLabel(metric), current, tokens.Series1),
        };
        if (comparePrior)
        {
            series.Add(new("Prior " + range.ToUpperInvariant(), prior, tokens.Series3));
        }

        var toolbar = new Div
        {
            Class = "flex items-center justify-between gap-3 flex-wrap",
            Children =
            [
                new SegmentedControl
                {
                    Options = MetricTabs,
                    Value = metric,
                    Size = ControlSize.Small,
                    OnValueChange = v =>
                    {
                        _metric.Value = v;
                        _announcement.Value = "Focused " + MetricLabel(v);
                    },
                },
                new Switch
                {
                    Checked = comparePrior,
                    Label = "Compare previous period",
                    OnCheckedChange = v => _comparePrior.Value = v,
                },
            ],
        };

        var scrubberRow = new MetricExplorerScrubber
        {
            ScrubIndex = _scrubIndex,
            Labels = labels,
            Current = current,
            Prior = prior,
            UnitPrefix = unitPrefix,
            UnitSuffix = unitSuffix,
        };

        return BlockParts.Shell(
            "arc-block-metric-explorer",
            Class,
            Rest,
            [
                BlockParts.HeaderBar(Title, Subtitle, headerTrailing, ArcIcons.ChartLine),
                new Div
                {
                    Class = "flex flex-col gap-4 p-5",
                    Children =
                    [
                        new Div { Class = "grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 gap-3", Children = kpiCards },
                        new Div
                        {
                            Class = "flex flex-col gap-3 rounded-panel border border-border bg-surface-raised p-4",
                            Children =
                            [
                                toolbar,
                                new Div
                                {
                                    Class = "overflow-x-auto",
                                    Children =
                                    [
                                        new LineChart
                                        {
                                            Series = series,
                                            Labels = labels,
                                            Width = 640f,
                                            Height = 230f,
                                            ShowArea = true,
                                            ShowDots = true,
                                            ShowLegend = true,
                                            OnActiveIndexChanged = _onLineActiveIndexChanged,
                                        },
                                    ],
                                },
                                scrubberRow,
                            ],
                        },
                    ],
                },
                new BlockAnnouncer { Message = _announcement.Value },
            ]);
    }

    private static string MetricLabel(string metric) => metric switch
    {
        "signups" => "Signups",
        "revenue" => "Revenue",
        "latency" => "p95 Latency",
        _ => "Sessions",
    };

    private static (string[] Labels, double[] Current, double[] Prior, string Prefix, string Suffix, string Headline, double DeltaPct, bool PositiveGood)
        GenerateSeries(string metric, string range)
    {
        var key = (metric, range);
        if (s_seriesCache.TryGetValue(key, out var cached))
        {
            return cached;
        }
        int count = range switch
        {
            "7d" => 7,
            "90d" => 12,
            "1y" => 12,
            _ => 12,
        };

        string[] labels = range switch
        {
            "7d" => ["Mon", "Tue", "Wed", "Thu", "Fri", "Sat", "Sun"],
            "90d" => ["W1", "W2", "W3", "W4", "W5", "W6", "W7", "W8", "W9", "W10", "W11", "W12"],
            "1y" => ["Aug", "Sep", "Oct", "Nov", "Dec", "Jan", "Feb", "Mar", "Apr", "May", "Jun", "Jul"],
            _ => ["D1", "D4", "D7", "D10", "D13", "D16", "D19", "D22", "D25", "D27", "D29", "D30"],
        };

        double scale = range switch { "7d" => 0.32, "90d" => 2.6, "1y" => 9.8, _ => 1.0 };

        double[] cur = new double[count];
        double[] prev = new double[count];

        for (int i = 0; i < count; i++)
        {
            double wave = Math.Sin(i * 0.72) * 0.10 + Math.Cos(i * 0.35) * 0.05;
            double growth = 1.0 + i * 0.028;

            switch (metric)
            {
                case "signups":
                    cur[i] = Math.Round((420 * scale) * growth * (1.0 + wave), 1);
                    prev[i] = Math.Round(cur[i] * 0.88, 1);
                    break;
                case "revenue":
                    cur[i] = Math.Round((14.2 * scale) * growth * (1.0 + wave * 0.8), 1);
                    prev[i] = Math.Round(cur[i] * 0.86, 1);
                    break;
                case "latency":
                    cur[i] = Math.Round(132.0 - i * 2.1 + Math.Sin(i * 0.9) * 8.0, 1);
                    prev[i] = Math.Round(cur[i] + 18.0 + Math.Cos(i * 0.6) * 5.0, 1);
                    break;
                default:
                    cur[i] = Math.Round((18.5 * scale) * growth * (1.0 + wave), 1);
                    prev[i] = Math.Round(cur[i] * 0.91, 1);
                    break;
            }
        }

        double totalCur = cur.Sum();
        double totalPrev = prev.Sum();
        double avgCur = cur.Average();
        double avgPrev = prev.Average();

        var result = metric switch
        {
            "signups" => (labels, cur, prev, "", "", BlockParts.FormatCompact(totalCur), ((totalCur - totalPrev) / totalPrev) * 100.0, true),
            "revenue" => (labels, cur, prev, "$", "K", "$" + totalCur.ToString("0.#", CultureInfo.InvariantCulture) + "K", ((totalCur - totalPrev) / totalPrev) * 100.0, true),
            "latency" => (labels, cur, prev, "", " ms", avgCur.ToString("0", CultureInfo.InvariantCulture) + " ms", ((avgCur - avgPrev) / avgPrev) * 100.0, false),
            _ => (labels, cur, prev, "", "K", totalCur.ToString("0.#", CultureInfo.InvariantCulture) + "K", ((totalCur - totalPrev) / totalPrev) * 100.0, true),
        };
        s_seriesCache[key] = result;
        return result;
    }

    private sealed partial class MetricExplorerScrubber : Component
    {
        public required State<int> ScrubIndex { get; set; }
        public required string[] Labels { get; set; }
        public required double[] Current { get; set; }
        public required double[] Prior { get; set; }
        public required string UnitPrefix { get; set; }
        public required string UnitSuffix { get; set; }

        protected override Node Build()
        {
            int maxIdx = Math.Max(0, Current.Length - 1);
            int scrub = Math.Clamp(ScrubIndex.Value, 0, maxIdx);
            double curVal = Current[scrub];
            double priorVal = Prior[scrub];
            double diffPct = Math.Abs(priorVal) > 1e-6 ? ((curVal - priorVal) / priorVal) * 100.0 : 0;

            return new Div
            {
                Class = "flex items-center justify-between gap-3 flex-wrap rounded-control border border-border bg-surface px-3.5 py-2.5",
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center gap-2 flex-wrap text-xs",
                        Children =
                        [
                            new Badge
                            {
                                Variant = BadgeVariant.Secondary,
                                Children = [new UIText(Labels[scrub])],
                            },
                            new UIText(string.Format(
                                CultureInfo.InvariantCulture,
                                "{0}{1:N1}{2}",
                                UnitPrefix,
                                curVal,
                                UnitSuffix))
                            { Class = "font-semibold text-foreground tabular-nums" },
                            new UIText(string.Format(
                                CultureInfo.InvariantCulture,
                                "prior {0}{1:N1}{2} ({3})",
                                UnitPrefix,
                                priorVal,
                                UnitSuffix,
                                BlockParts.FormatSignedPercent(diffPct)))
                            { Class = "text-secondary tabular-nums" },
                        ],
                    },
                    new Div
                    {
                        Class = "flex items-center gap-2 min-w-[180px] flex-1 max-w-[280px]",
                        Children =
                        [
                            new Slider
                            {
                                Min = 0,
                                Max = maxIdx,
                                Step = 1,
                                Value = scrub,
                                ValueChanged = v => ScrubIndex.Value = Math.Clamp((int)Math.Round(v), 0, maxIdx),
                            },
                        ],
                    },
                ],
            };
        }
    }
}
