using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Blocks;

/// <summary>Contributing customer account shown in the detail panel of <see cref="MrrWaterfall"/>.</summary>
public sealed record MrrWaterfallAccount(string Account, string Plan, double DeltaUsd, string Note);

/// <summary>Single step in the recurring revenue bridge of <see cref="MrrWaterfall"/>.</summary>
public sealed record MrrWaterfallStep(
    string Id,
    string Label,
    double AmountUsd,
    bool IsTotal,
    IReadOnlyList<MrrWaterfallAccount> Accounts);

/// <summary>
/// Recurring revenue bridge (Starting → New → Expansion → Reactivation → Contraction → Churn → Ending)
/// with period and unit ($ / %) switches, clickable floating bridge bars, and an accounts breakdown panel.
/// </summary>
public sealed partial class MrrWaterfall : Component
{
    private static readonly SegmentedOption[] PeriodOptions =
    [
        new("q2", "Q2 2026"),
        new("q1", "Q1 2026"),
        new("fy", "Trailing 12M"),
    ];

    private static readonly SegmentedOption[] UnitOptions =
    [
        new("usd", "$ USD"),
        new("pct", "% of Start"),
    ];

    private static readonly Stroke s_gridStroke = new(1f);
    private static readonly Stroke s_connStroke = new(1f, StrokeCap.Butt, StrokeJoin.Miter, dashes: [3f, 3f], dashOffset: 0f);
    private static readonly Stroke s_focusStroke = new(2f);
    private static readonly MrrWaterfallStep[] s_stepsQ2 = CreatePeriodSteps("q2");
    private static readonly MrrWaterfallStep[] s_stepsQ1 = CreatePeriodSteps("q1");
    private static readonly MrrWaterfallStep[] s_stepsFy = CreatePeriodSteps("fy");

    private readonly State<string> _period = new("q2");
    private readonly State<string> _unit = new("usd");
    private readonly State<string> _selectedStepId = new("expansion");
    private readonly State<string> _announcement = new("");
    private readonly Ref<Element> _surfaceRef = new();

    private string? _hoveredStepId;
    private Action<DrawingSurfacePaintContext>? _paintDelegate;
    private MrrWaterfallStep[] _paintSteps = s_stepsQ2;
    private (double Low, double High)[] _paintIntervals = [];
    private double _paintMaxCeiling = 1;
    private string _paintSelectedId = "expansion";
    private Color _paintTotalCol;
    private Color _paintPosCol;
    private Color _paintNegCol;
    private Color _paintGridCol;
    private Color _paintConnCol;
    private Color _paintFocusCol;

    public string Title { get; set; } = "MRR waterfall";
    public string Subtitle { get; set; } = "Bridge from starting MRR to ending MRR. Select any bar to inspect contributing accounts.";
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        var tokens = ArcThemeManager.Tokens;
        string period = _period.Value;
        string unit = _unit.Value;
        var steps = BuildPeriodSteps(period);
        string selId = _selectedStepId.Value;
        var selected = steps.FirstOrDefault(s => string.Equals(s.Id, selId, StringComparison.Ordinal)) ?? steps[1];

        double starting = steps[0].AmountUsd;
        double ending = steps[^1].AmountUsd;
        double netDelta = ending - starting;
        double netPct = starting > 0 ? (netDelta / starting) * 100.0 : 0;

        // Compute running cumulative intervals for floating waterfall bars
        var intervals = new (double Low, double High)[steps.Length];
        double running = 0;
        double maxCeiling = 0;
        for (int i = 0; i < steps.Length; i++)
        {
            var st = steps[i];
            if (st.IsTotal)
            {
                intervals[i] = (0, st.AmountUsd);
                running = st.AmountUsd;
            }
            else
            {
                double next = running + st.AmountUsd;
                intervals[i] = (Math.Min(running, next), Math.Max(running, next));
                running = next;
            }
            if (intervals[i].High > maxCeiling) maxCeiling = intervals[i].High;
        }
        maxCeiling *= 1.12;
        if (maxCeiling <= 0) maxCeiling = 1;

        var controls = new Div
        {
            Class = "flex items-center gap-2 flex-wrap",
            Children =
            [
                new SegmentedControl
                {
                    Options = PeriodOptions,
                    Value = period,
                    Size = ControlSize.Small,
                    OnValueChange = v =>
                    {
                        _period.Value = v;
                        _announcement.Value = "Switched MRR bridge period to " + v.ToUpperInvariant();
                    },
                },
                new SegmentedControl
                {
                    Options = UnitOptions,
                    Value = unit,
                    Size = ControlSize.Small,
                    OnValueChange = v => _unit.Value = v,
                },
            ],
        };

        // Waterfall chart surface (hover repaints via InvalidatePaint with ZERO Build() calls!)
        _paintSteps = steps;
        _paintIntervals = intervals;
        _paintMaxCeiling = maxCeiling;
        _paintSelectedId = selected.Id;
        _paintTotalCol = tokens.Series1;
        _paintPosCol = tokens.Success;
        _paintNegCol = tokens.Danger;
        _paintGridCol = tokens.BorderSubtle;
        _paintConnCol = tokens.BorderStrong;
        _paintFocusCol = tokens.Foreground;
        _paintDelegate ??= PaintWaterfallSurface;

        var surface = new DrawingSurface(_paintDelegate)
        {
            Ref = _surfaceRef,
            Width = 540f,
            Height = 230f,
            PaintVersion = HashCode.Combine(period, selected.Id, unit, steps.Length, tokens.IsDark),
            ClipToBounds = true,
            Style = "width: 100%; height: 230px;",
            Class = "block select-none cursor-pointer",
            OnPointerMove = e => HandleCanvasPointer(e, steps, starting, unit, select: false),
            OnPointerLeave = _ =>
            {
                if (_hoveredStepId is not null)
                {
                    _hoveredStepId = null;
                    (_surfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
                }
            },
            OnClick = e => HandleCanvasPointer(e, steps, starting, unit, select: true),
        };

        // Clickable step selector row directly under the bars
        var barButtons = new NodeList(steps.Length);
        for (int i = 0; i < steps.Length; i++)
        {
            var st = steps[i];
            bool active = string.Equals(st.Id, selected.Id, StringComparison.Ordinal);
            string formatted = FormatStepValue(st, starting, unit);

            var btn = new UIButton
            {
                Class = BlockParts.Cn(
                    "arc-analytics-surface flex flex-col items-center gap-0.5 rounded-control border px-2 py-2 cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                    active ? "border-accent bg-accent-subtle/40" : "border-border bg-surface hover:bg-surface-muted"),
                OnClick = _ =>
                {
                    _selectedStepId.Value = st.Id;
                    _announcement.Value = st.Label + ": " + formatted;
                },
                Children =
                [
                    new UIText(st.Label) { Class = "text-[11px] font-medium text-secondary truncate max-w-full" },
                    new UIText(formatted)
                    {
                        Class = BlockParts.Cn(
                            "text-xs font-semibold tabular-nums",
                            st.IsTotal ? "text-foreground" : (st.AmountUsd >= 0 ? "text-success" : "text-danger")),
                    },
                ],
            };
            btn.Attributes["type"] = "button";
            btn.Attributes["aria-pressed"] = active ? "true" : "false";
            barButtons.Add(btn);
        }

        // Side panel listing accounts for the selected bar
        var acctRows = new NodeList(selected.Accounts.Count);
        for (int i = 0; i < selected.Accounts.Count; i++)
        {
            var acc = selected.Accounts[i];
            acctRows.Add(new Div
            {
                Key = acc.Account,
                Class = "flex items-start justify-between gap-2 rounded-control border border-border bg-surface p-3",
                Children =
                [
                    new Div
                    {
                        Class = "flex flex-col gap-0.5 min-w-0",
                        Children =
                        [
                            new UIText(acc.Account) { Class = "text-xs font-semibold text-foreground truncate" },
                            new UIText(acc.Plan + " · " + acc.Note) { Class = "text-[11px] text-secondary leading-snug" },
                        ],
                    },
                    new Badge
                    {
                        Key = "badge-" + acc.Account,
                        Variant = acc.DeltaUsd >= 0 ? BadgeVariant.Success : BadgeVariant.Danger,
                        Children = [new UIText((acc.DeltaUsd >= 0 ? "+" : "") + BlockParts.FormatCurrency(acc.DeltaUsd))],
                    },
                ],
            });
        }

        var sidePanel = new Div
        {
            Class = "flex flex-col gap-3 w-full lg:w-[290px] shrink-0 rounded-panel border border-border bg-surface-raised p-4",
            Children =
            [
                new Div
                {
                    Class = "flex items-center justify-between gap-2 border-b border-border-subtle pb-2.5",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex flex-col gap-0.5",
                            Children =
                            [
                                new UIText(selected.Label) { Class = "text-sm font-semibold text-foreground" },
                                new UIText(selected.Accounts.Count.ToString(CultureInfo.InvariantCulture) + " contributing accounts") { Class = "text-[11px] text-muted" },
                            ],
                        },
                        new UIText(FormatStepValue(selected, starting, unit))
                        {
                            Class = BlockParts.Cn(
                                "text-sm font-semibold tabular-nums",
                                selected.IsTotal ? "text-foreground" : (selected.AmountUsd >= 0 ? "text-success" : "text-danger")),
                        },
                    ],
                },
                new Div { Class = "flex flex-col gap-2", Children = acctRows },
            ],
        };

        return BlockParts.Shell(
            "arc-block-mrr-waterfall",
            Class,
            Rest,
            [
                BlockParts.HeaderBar(Title, Subtitle, controls, ArcIcons.DollarSign),
                new Div
                {
                    Class = "flex flex-col gap-4 p-5",
                    Children =
                    [
                        new Div
                        {
                            Class = "grid grid-cols-1 sm:grid-cols-3 gap-3",
                            Children =
                            [
                                BlockParts.KpiTile("Starting MRR", BlockParts.FormatCurrency(starting), "Period open", null),
                                BlockParts.KpiTile("Net movement", (netDelta >= 0 ? "+" : "") + BlockParts.FormatCurrency(netDelta), BlockParts.FormatSignedPercent(netPct), netDelta >= 0),
                                BlockParts.KpiTile("Ending MRR", BlockParts.FormatCurrency(ending), "Period close", true),
                            ],
                        },
                        new Div
                        {
                            Class = "flex flex-col lg:flex-row gap-4",
                            Children =
                            [
                                new Div
                                {
                                    Class = "flex flex-1 flex-col gap-3 min-w-0 rounded-panel border border-border bg-surface-raised p-4",
                                    Children =
                                    [
                                        surface,
                                        new Div { Class = "grid grid-cols-2 sm:grid-cols-4 xl:grid-cols-7 gap-2", Children = barButtons },
                                    ],
                                },
                                sidePanel,
                            ],
                        },
                    ],
                },
                new BlockAnnouncer { Message = _announcement.Value },
            ]);
    }

    private void PaintWaterfallSurface(DrawingSurfacePaintContext ctx)
    {
        var dc = ctx.DrawingContext;
        var bounds = ctx.ContentBox;
        var steps = _paintSteps;
        var intervals = _paintIntervals;
        if (bounds.Width <= 10f || bounds.Height <= 10f || steps.Length == 0 || intervals.Length < steps.Length) return;
        float padX = 16f, padT = 16f, padB = 12f;
        float pw = MathF.Max(1f, bounds.Width - padX * 2f);
        float ph = MathF.Max(1f, bounds.Height - padT - padB);
        float left = bounds.Left + padX;
        float top = bounds.Top + padT;
        float bottom = top + ph;
        double maxCeiling = _paintMaxCeiling;
        string selectedId = _paintSelectedId;
        string? hoveredId = _hoveredStepId;

        for (int g = 0; g <= 4; g++)
        {
            float gy = top + ph * (g / 4f);
            dc.DrawLine(new Point(left, gy), new Point(left + pw, gy), _paintGridCol, s_gridStroke);
        }

        float slotW = pw / steps.Length;
        float barW = MathF.Max(18f, slotW * 0.56f);

        float prevEndY = bottom - (float)(intervals[0].High / maxCeiling) * ph;
        for (int i = 0; i < steps.Length; i++)
        {
            var st = steps[i];
            var (lo, hi) = intervals[i];
            float x = left + i * slotW + (slotW - barW) * 0.5f;
            float yTop = bottom - (float)(hi / maxCeiling) * ph;
            float yBot = bottom - (float)(lo / maxCeiling) * ph;
            float h = MathF.Max(4f, yBot - yTop);

            if (i > 0)
            {
                float prevRight = left + (i - 1) * slotW + (slotW + barW) * 0.5f;
                dc.DrawLine(new Point(prevRight, prevEndY), new Point(x, prevEndY), _paintConnCol, s_connStroke);
            }

            Color fill = st.IsTotal ? _paintTotalCol : (st.AmountUsd >= 0 ? _paintPosCol : _paintNegCol);
            bool isSel = string.Equals(st.Id, selectedId, StringComparison.Ordinal);
            bool isHov = string.Equals(st.Id, hoveredId, StringComparison.Ordinal);
            var rr = new RoundRect(new Rect(x, yTop, barW, h), 5f);
            dc.FillRoundRect(rr, isSel ? fill : ArcColor.WithOpacity(fill, isHov ? 0.90 : 0.72));
            if (isSel)
            {
                dc.StrokeRoundRect(rr, _paintFocusCol, s_focusStroke);
            }

            prevEndY = st.IsTotal ? yTop : (st.AmountUsd >= 0 ? yTop : yBot);
        }
    }

    private void HandleCanvasPointer(PointerEvent e, MrrWaterfallStep[] steps, double starting, string unit, bool select)
    {
        var el = _surfaceRef.Current;
        if (el is null || steps.Length == 0) return;
        var box = el.GetBoundingClientRect();
        if (!box.IsFinite || box.Width <= 1f) return;

        const float padX = 16f;
        float pw = MathF.Max(1f, box.Width - padX * 2f);
        float relX = e.Position.X - (box.Left + padX);
        int idx = Math.Clamp((int)MathF.Floor(relX / (pw / steps.Length)), 0, steps.Length - 1);
        var step = steps[idx];

        if (!string.Equals(_hoveredStepId, step.Id, StringComparison.Ordinal))
        {
            _hoveredStepId = step.Id;
            (el as DrawingSurfaceElement)?.InvalidatePaint();
        }

        if (select)
        {
            _selectedStepId.Value = step.Id;
            _announcement.Value = step.Label + ": " + FormatStepValue(step, starting, unit);
        }
    }

    private static string FormatStepValue(MrrWaterfallStep step, double starting, string unit)
    {
        if (unit == "pct")
        {
            double pct = starting > 0 ? (step.AmountUsd / starting) * 100.0 : 0;
            return step.IsTotal
                ? pct.ToString("0.0", CultureInfo.InvariantCulture) + "%"
                : BlockParts.FormatSignedPercent(pct);
        }

        string abs = BlockParts.FormatCurrency(Math.Abs(step.AmountUsd));
        if (step.IsTotal) return abs;
        return step.AmountUsd >= 0 ? "+" + abs : "-" + abs;
    }

    private static MrrWaterfallStep[] BuildPeriodSteps(string period) => period switch
    {
        "q1" => s_stepsQ1,
        "fy" => s_stepsFy,
        _ => s_stepsQ2,
    };

    private static MrrWaterfallStep[] CreatePeriodSteps(string period)
    {
        // Distinct per-period mixes so switching periods changes bar geometry rather than uniformly rescaling
        var (start, newBiz, expand, react, contract, churn, m) = period switch
        {
            "q1" => (310_000.0, 44_000.0, 26_500.0, 7_800.0, -19_200.0, -29_100.0, 0.85),
            "fy" => (890_000.0, 295_000.0, 218_000.0, 48_500.0, -52_000.0, -84_500.0, 3.4),
            _ => (340_000.0, 64_000.0, 42_500.0, 11_200.0, -14_800.0, -24_700.0, 1.0),
        };
        double end = start + newBiz + expand + react + contract + churn;

        return
        [
            new("start", "Starting", start, true,
            [
                new("Active customer base", "418 accounts", start, "Opening recurring run-rate"),
            ]),
            new("new", "New", newBiz, false,
            [
                new("Helios Robotics", "Enterprise", Math.Round(24_000 * m), "Annual 240 seats"),
                new("Meridian Health", "Enterprise", Math.Round(19_500 * m), "Multi-region rollout"),
                new("Cinder Studio", "Business", Math.Round(12_000 * m), "Self-serve upgrade"),
                new("6 SMB logos", "Pro", Math.Round(8_500 * m), "Inbound pipeline"),
            ]),
            new("expansion", "Expansion", expand, false,
            [
                new("Apex Cloud", "Enterprise", Math.Round(18_400 * m), "+110 seats & SSO add-on"),
                new("Vanguard Retail", "Enterprise", Math.Round(14_100 * m), "Analytics tier upgrade"),
                new("Kestrel Bio", "Business", Math.Round(10_000 * m), "API throughput pack"),
            ]),
            new("reactivation", "Reactivation", react, false,
            [
                new("Solstice Media", "Business", Math.Round(6_400 * m), "Returned after M&A"),
                new("Bluebird Labs", "Pro", Math.Round(4_800 * m), "Re-activated workspace"),
            ]),
            new("contraction", "Contraction", contract, false,
            [
                new("Harbor Freight Co", "Business", -Math.Round(8_600 * m), "Seasonal seat reduction"),
                new("Quarry AI", "Pro", -Math.Round(6_200 * m), "Moved to annual starter"),
            ]),
            new("churn", "Churn", churn, false,
            [
                new("Cobalt Systems", "Business", -Math.Round(13_500 * m), "Consolidated internal tool"),
                new("Driftwood Digital", "Pro", -Math.Round(6_800 * m), "Budget freeze"),
                new("3 Starter teams", "Starter", -Math.Round(4_400 * m), "Completed project"),
            ]),
            new("end", "Ending", end, true,
            [
                new("Closing active base", "432 accounts", end, "Net +14 logos this period"),
            ]),
        ];
    }
}
