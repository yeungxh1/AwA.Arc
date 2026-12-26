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

/// <summary>Sub-region (county/district) entry revealed when drilling down inside <see cref="ChoroplethExplorer"/>.</summary>
public sealed record ChoroplethSubRegion(string Code, string Name, double RevenueK, double GrowthPct, double AdoptionPct);

/// <summary>Top-level region polygon and metrics rendered in <see cref="ChoroplethExplorer"/>.</summary>
public sealed record ChoroplethRegion(
    string Code,
    string Name,
    double RevenueK,
    double GrowthPct,
    double AdoptionPct,
    IReadOnlyList<(float X, float Y)> Polygon,
    IReadOnlyList<ChoroplethSubRegion> SubRegions);

/// <summary>
/// Interactive choropleth map shaded by quantile steps with country &amp; metric switches,
/// a linked ranked list, and click-to-drill-down into sub-regions/counties.
/// </summary>
public sealed partial class ChoroplethExplorer : Component
{
    private static readonly SegmentedOption[] CountryOptions =
    [
        new("us", "United States"),
        new("eu", "Europe"),
    ];

    private static readonly SegmentedOption[] MetricOptions =
    [
        new("revenue", "Revenue"),
        new("growth", "YoY Growth"),
        new("adoption", "Adoption"),
    ];

    private static readonly Stroke s_topHoverStroke = new(2.4f, StrokeCap.Round, StrokeJoin.Round);
    private static readonly Stroke s_topRestStroke = new(1.5f, StrokeCap.Round, StrokeJoin.Round);
    private static readonly Stroke s_subHoverStroke = new(2.2f);
    private static readonly Stroke s_subRestStroke = new(1.4f);

    private const string OverlayHoverClass = "pointer-events-none absolute -translate-x-1/2 -translate-y-1/2 rounded-pill px-1.5 py-0.5 text-[10px] font-semibold bg-foreground text-background";
    private const string OverlayRestClass = "pointer-events-none absolute -translate-x-1/2 -translate-y-1/2 rounded-pill px-1.5 py-0.5 text-[10px] font-semibold bg-surface/85 text-foreground";
    private const string RankRowHoverClass = "arc-analytics-surface flex flex-col gap-1.5 rounded-control border px-3 py-2 text-left cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring border-accent bg-accent-subtle/40";
    private const string RankRowRestClass = "arc-analytics-surface flex flex-col gap-1.5 rounded-control border px-3 py-2 text-left cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring border-border bg-surface hover:bg-surface-muted";

    private readonly State<string> _country = new("us");
    private readonly State<string> _metric = new("revenue");
    private readonly State<string?> _drillRegion = new((string?)null);
    private readonly State<string> _announcement = new("");
    private readonly Ref<Element> _mapRef = new();

    private string? _hoveredCode;
    private Dictionary<string, State<bool>>? _hoverStates;
    private PathBuilder? _mapPb;
    private VectorPath[]? _cachedTopPaths;
    private IReadOnlyList<ChoroplethRegion>? _cachedTopPathRegions;
    private float _cachedTopPathLeft;
    private float _cachedTopPathTop;
    private float _cachedTopPathW;
    private float _cachedTopPathH;

    private Action<DrawingSurfacePaintContext>? _paintMapDelegate;
    private IReadOnlyList<ChoroplethRegion> _paintRegions = UsRegions;
    private ChoroplethRegion? _paintActiveRegion;
    private string _paintMetric = "revenue";
    private double _paintMinVal;
    private double _paintMaxVal = 1;
    private Color _paintBaseAccent;
    private Color _paintSurfaceBg;
    private Color _paintSurfaceColor;
    private Color _paintBorderColor;
    private Color _paintHighlightBorder;

    private State<bool> GetHoverState(string code)
    {
        var map = _hoverStates ??= new Dictionary<string, State<bool>>(StringComparer.Ordinal);
        if (!map.TryGetValue(code, out var st))
        {
            st = new State<bool>(string.Equals(_hoveredCode, code, StringComparison.Ordinal));
            map[code] = st;
        }
        return st;
    }

    private void SetHoveredCode(string? code)
    {
        string? prev = _hoveredCode;
        if (string.Equals(prev, code, StringComparison.Ordinal)) return;
        _hoveredCode = code;
        if (_hoverStates is not null)
        {
            if (prev is not null && _hoverStates.TryGetValue(prev, out var prevState)) prevState.Value = false;
            if (code is not null && _hoverStates.TryGetValue(code, out var nextState)) nextState.Value = true;
        }
        (_mapRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
    }

    public string Title { get; set; } = "Regional market choropleth";
    public string Subtitle { get; set; } = "Quantile-shaded regions linked to a live rank list. Click any region to drill into sub-regions.";
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        var tokens = ArcThemeManager.Tokens;
        string country = _country.Value;
        string metric = _metric.Value;
        string? drillCode = _drillRegion.Value;

        var regions = GetRegions(country);
        var activeRegion = drillCode is not null
            ? regions.FirstOrDefault(r => string.Equals(r.Code, drillCode, StringComparison.Ordinal))
            : null;

        Color baseAccent = metric switch
        {
            "growth" => tokens.Success,
            "adoption" => tokens.Series2,
            _ => tokens.Series1,
        };

        // Compute quantile breaks across current level
        double[] values = activeRegion is not null
            ? activeRegion.SubRegions.Select(s => SelectMetric(s.RevenueK, s.GrowthPct, s.AdoptionPct, metric)).ToArray()
            : regions.Select(r => SelectMetric(r.RevenueK, r.GrowthPct, r.AdoptionPct, metric)).ToArray();

        double minVal = values.Length > 0 ? values.Min() : 0;
        double maxVal = values.Length > 0 ? values.Max() : 1;
        if (Math.Abs(maxVal - minVal) < 1e-6) maxVal = minVal + 1;

        var controls = new Div
        {
            Class = "flex items-center gap-2 flex-wrap",
            Children =
            [
                new SegmentedControl
                {
                    Options = CountryOptions,
                    Value = country,
                    Size = ControlSize.Small,
                    OnValueChange = v =>
                    {
                        _country.Value = v;
                        _drillRegion.Value = null;
                        SetHoveredCode(null);
                        _announcement.Value = "Switched map to " + (v == "eu" ? "Europe" : "United States");
                    },
                },
                new SegmentedControl
                {
                    Options = MetricOptions,
                    Value = metric,
                    Size = ControlSize.Small,
                    OnValueChange = v =>
                    {
                        _metric.Value = v;
                        _announcement.Value = "Shaded map by " + v;
                    },
                },
            ],
        };

        // Map PaintSurface (hover updates via InvalidatePaint + BindClass with ZERO ChoroplethExplorer rebuilds!)
        const float mapW = 500f;
        const float mapH = 300f;
        _paintRegions = regions;
        _paintActiveRegion = activeRegion;
        _paintMetric = metric;
        _paintMinVal = minVal;
        _paintMaxVal = maxVal;
        _paintBaseAccent = baseAccent;
        _paintSurfaceBg = tokens.SurfaceMuted;
        _paintSurfaceColor = tokens.Surface;
        _paintBorderColor = tokens.Surface;
        _paintHighlightBorder = tokens.Foreground;
        _paintMapDelegate ??= PaintMapSurface;

        var surface = new DrawingSurface(_paintMapDelegate)
        {
            Ref = _mapRef,
            Width = mapW,
            Height = mapH,
            PaintVersion = HashCode.Combine(country, metric, activeRegion?.Code, tokens.IsDark),
            ClipToBounds = true,
            Style = "width: 100%; height: 300px;",
            Class = "block cursor-pointer rounded-panel select-none",
            OnPointerMove = e => HandleMapPointer(e, regions, activeRegion, click: false),
            OnPointerLeave = _ => SetHoveredCode(null),
            OnClick = e => HandleMapPointer(e, regions, activeRegion, click: true),
        };

        // Quantile legend strip
        var legendSwatches = new NodeList(5);
        for (int q = 0; q < 5; q++)
        {
            double t = 0.16 + q * 0.21;
            var swatchColor = ArcColor.LerpOklab(tokens.Surface, baseAccent, t);
            double qVal = minVal + (maxVal - minVal) * (q / 4.0);
            legendSwatches.Add(new Div
            {
                Class = "flex flex-col items-center gap-1 flex-1",
                Children =
                [
                    new Div { Class = "h-2.5 w-full rounded-sm", Style = "background-color: " + Oklch.ToCssHex(swatchColor) + ";" },
                    new UIText(FormatMetric(qVal, metric)) { Class = "text-[10px] text-muted tabular-nums" },
                ],
            });
        }

        // Breadcrumb bar when drilled in
        var mapHeaderChildren = new NodeList();
        if (activeRegion is not null)
        {
            mapHeaderChildren.Add(BlockParts.PillButton("← All " + (country == "eu" ? "Europe" : "US") + " regions", false, () =>
            {
                _drillRegion.Value = null;
                SetHoveredCode(null);
                _announcement.Value = "Returned to overview map.";
            }));
            mapHeaderChildren.Add(new Badge
            {
                Variant = BadgeVariant.Secondary,
                Children = [new UIText(activeRegion.Name + " · " + activeRegion.SubRegions.Count.ToString(CultureInfo.InvariantCulture) + " sub-regions")],
            });
        }
        else
        {
            mapHeaderChildren.Add(new UIText("Click any region on the map or ranked list to drill down") { Class = "text-xs text-muted" });
        }

        // Map overlays for region codes
        var overlayLabels = new NodeList();
        if (activeRegion is null)
        {
            for (int i = 0; i < regions.Count; i++)
            {
                var r = regions[i];
                var hoverState = GetHoverState(r.Code);
                var centroid = ComputeCentroid(r.Polygon);
                overlayLabels.Add(new Div
                {
                    BindClass = () => hoverState.Value ? OverlayHoverClass : OverlayRestClass,
                    Style = string.Format(
                        CultureInfo.InvariantCulture,
                        "left: {0:0.##}%; top: {1:0.##}%;",
                        centroid.X * 100f,
                        centroid.Y * 100f),
                    Children = [new UIText(r.Code)],
                });
            }
        }
        else
        {
            int count = activeRegion.SubRegions.Count;
            int cols = 2;
            int rows = (count + 1) / 2;
            for (int i = 0; i < count; i++)
            {
                var sub = activeRegion.SubRegions[i];
                int col = i % cols;
                int row = i / cols;
                float cx = 14f + (col + 0.5f) * (72f / cols);
                float cy = 14f + (row + 0.5f) * (72f / Math.Max(1, rows));
                overlayLabels.Add(new Div
                {
                    Class = "pointer-events-none absolute -translate-x-1/2 -translate-y-1/2 rounded-pill bg-surface/90 px-2 py-0.5 text-[10px] font-semibold text-foreground",
                    Style = string.Format(CultureInfo.InvariantCulture, "left: {0:0.##}%; top: {1:0.##}%;", cx, cy),
                    Children = [new UIText(sub.Name)],
                });
            }
        }

        var mapPane = new Div
        {
            Class = "flex flex-col gap-3 flex-1 min-w-0",
            Children =
            [
                new Div { Class = "flex items-center justify-between gap-2 flex-wrap min-h-[32px]", Children = mapHeaderChildren },
                new Div
                {
                    Class = "relative w-full overflow-hidden rounded-panel border border-border",
                    Style = "height: 300px;",
                    Children = [surface, .. overlayLabels],
                },
                new Div
                {
                    Class = "flex items-center gap-2 pt-1",
                    Children =
                    [
                        new UIText("Quantiles") { Class = "text-[11px] font-medium text-secondary shrink-0" },
                        new Div { Class = "flex flex-1 items-center gap-1.5", Children = legendSwatches },
                    ],
                },
            ],
        };

        // Ranked list sidebar
        var rankRows = new NodeList();
        if (activeRegion is null)
        {
            var sorted = regions
                .OrderByDescending(r => SelectMetric(r.RevenueK, r.GrowthPct, r.AdoptionPct, metric))
                .ToArray();
            for (int i = 0; i < sorted.Length; i++)
            {
                var r = sorted[i];
                string code = r.Code;
                var hoverState = GetHoverState(code);
                double val = SelectMetric(r.RevenueK, r.GrowthPct, r.AdoptionPct, metric);
                double frac = Math.Clamp((val - minVal) / (maxVal - minVal), 0.08, 1.0);

                var rowBtn = new UIButton
                {
                    BindClass = () => hoverState.Value ? RankRowHoverClass : RankRowRestClass,
                    OnPointerEnter = _ => SetHoveredCode(code),
                    OnPointerLeave = _ => SetHoveredCode(null),
                    OnClick = _ =>
                    {
                        _drillRegion.Value = r.Code;
                        SetHoveredCode(null);
                        _announcement.Value = "Drilled into " + r.Name;
                    },
                    Children =
                    [
                        new Div
                        {
                            Class = "flex items-center justify-between gap-2 text-xs",
                            Children =
                            [
                                new Div
                                {
                                    Class = "flex items-center gap-2 min-w-0",
                                    Children =
                                    [
                                        new Span((i + 1).ToString(CultureInfo.InvariantCulture)) { Class = "text-[11px] font-semibold text-muted w-4 tabular-nums" },
                                        new UIText(r.Name) { Class = "font-medium text-foreground truncate" },
                                    ],
                                },
                                new UIText(FormatMetric(val, metric)) { Class = "font-semibold text-foreground tabular-nums shrink-0" },
                            ],
                        },
                        BlockParts.ProgressBar(frac, metric == "growth" ? "bg-success" : "bg-accent", "h-1.5"),
                    ],
                };
                rowBtn.Attributes["type"] = "button";
                rankRows.Add(rowBtn);
            }
        }
        else
        {
            var sortedSubs = activeRegion.SubRegions
                .OrderByDescending(s => SelectMetric(s.RevenueK, s.GrowthPct, s.AdoptionPct, metric))
                .ToArray();
            for (int i = 0; i < sortedSubs.Length; i++)
            {
                var sub = sortedSubs[i];
                string code = sub.Code;
                var hoverState = GetHoverState(code);
                double val = SelectMetric(sub.RevenueK, sub.GrowthPct, sub.AdoptionPct, metric);
                double frac = Math.Clamp((val - minVal) / (maxVal - minVal), 0.1, 1.0);

                var rowBtn = new UIButton
                {
                    BindClass = () => hoverState.Value ? RankRowHoverClass : RankRowRestClass,
                    OnPointerEnter = _ => SetHoveredCode(code),
                    OnPointerLeave = _ => SetHoveredCode(null),
                    OnClick = _ => SetHoveredCode(code),
                    Children =
                    [
                        new Div
                        {
                            Class = "flex items-center justify-between gap-2 text-xs",
                            Children =
                            [
                                new Div
                                {
                                    Class = "flex items-center gap-2 min-w-0",
                                    Children =
                                    [
                                        new Span((i + 1).ToString(CultureInfo.InvariantCulture)) { Class = "text-[11px] font-semibold text-muted w-4 tabular-nums" },
                                        new UIText(sub.Name) { Class = "font-medium text-foreground truncate" },
                                    ],
                                },
                                new UIText(FormatMetric(val, metric)) { Class = "font-semibold text-foreground tabular-nums shrink-0" },
                            ],
                        },
                        BlockParts.ProgressBar(frac, metric == "growth" ? "bg-success" : "bg-accent", "h-1.5"),
                    ],
                };
                rowBtn.Attributes["type"] = "button";
                rankRows.Add(rowBtn);
            }
        }

        var rankPane = new Div
        {
            Class = "flex flex-col gap-2 w-full lg:w-[272px] shrink-0 rounded-panel border border-border bg-surface-raised p-3.5",
            Children =
            [
                new Div
                {
                    Class = "flex items-center justify-between pb-1 border-b border-border-subtle",
                    Children =
                    [
                        new UIText(activeRegion is null ? "Ranked regions" : activeRegion.Name + " counties") { Class = "text-xs font-semibold text-foreground" },
                        new UIText(MetricLabel(metric)) { Class = "text-[11px] text-muted" },
                    ],
                },
                new Div { Class = "flex flex-col gap-1.5", Children = rankRows },
            ],
        };

        return BlockParts.Shell(
            "arc-block-choropleth-explorer",
            Class,
            Rest,
            [
                BlockParts.HeaderBar(Title, Subtitle, controls, ArcIcons.Globe),
                new Div
                {
                    Class = "flex flex-col lg:flex-row gap-4 p-5",
                    Children = [mapPane, rankPane],
                },
                new BlockAnnouncer { Message = _announcement.Value },
            ]);
    }

    private void PaintMapSurface(DrawingSurfacePaintContext ctx)
    {
        var dc = ctx.DrawingContext;
        var bounds = ctx.ContentBox;
        if (bounds.Width <= 8f || bounds.Height <= 8f) return;
        dc.FillRoundRect(new RoundRect(bounds, 12f), _paintSurfaceBg);
        string? hoveredCode = _hoveredCode;

        if (_paintActiveRegion is not null)
        {
            DrawSubRegionsMap(dc, bounds, _paintActiveRegion, _paintMetric, _paintMinVal, _paintMaxVal, _paintBaseAccent, _paintSurfaceColor, _paintBorderColor, _paintHighlightBorder, hoveredCode);
        }
        else
        {
            DrawTopLevelMap(dc, bounds, _paintRegions, _paintMetric, _paintMinVal, _paintMaxVal, _paintBaseAccent, _paintSurfaceColor, _paintBorderColor, _paintHighlightBorder, hoveredCode);
        }
    }

    private void HandleMapPointer(PointerEvent e, IReadOnlyList<ChoroplethRegion> regions, ChoroplethRegion? activeRegion, bool click)
    {
        var el = _mapRef.Current;
        if (el is null) return;
        var box = el.BoundingRect;
        if (!box.IsFinite || box.Width <= 1f || box.Height <= 1f) box = el.GetBoundingClientRect();
        if (!box.IsFinite || box.Width <= 1f || box.Height <= 1f) return;
        float nx = Math.Clamp((e.Position.X - box.Left) / box.Width, 0f, 1f);
        float ny = Math.Clamp((e.Position.Y - box.Top) / box.Height, 0f, 1f);

        if (activeRegion is not null)
        {
            int count = activeRegion.SubRegions.Count;
            int cols = 2;
            int rows = Math.Max(1, (count + 1) / 2);
            int c = Math.Clamp((int)((nx - 0.14f) / (0.72f / cols)), 0, cols - 1);
            int r = Math.Clamp((int)((ny - 0.14f) / (0.72f / rows)), 0, rows - 1);
            int idx = r * cols + c;
            if (idx >= 0 && idx < count)
            {
                SetHoveredCode(activeRegion.SubRegions[idx].Code);
            }
            return;
        }

        string? hit = null;
        float bestDist = float.MaxValue;
        for (int i = 0; i < regions.Count; i++)
        {
            if (PointInPolygon(nx, ny, regions[i].Polygon))
            {
                hit = regions[i].Code;
                break;
            }
            var c = ComputeCentroid(regions[i].Polygon);
            float d = (c.X - nx) * (c.X - nx) + (c.Y - ny) * (c.Y - ny);
            if (d < bestDist && d < 0.04f)
            {
                bestDist = d;
                hit = regions[i].Code;
            }
        }

        SetHoveredCode(hit);
        if (click && hit is not null)
        {
            var chosen = regions.FirstOrDefault(r => string.Equals(r.Code, hit, StringComparison.Ordinal));
            if (chosen is not null)
            {
                _drillRegion.Value = chosen.Code;
                SetHoveredCode(null);
                _announcement.Value = "Drilled into " + chosen.Name;
            }
        }
    }

    private void DrawTopLevelMap(
        DrawingContext dc,
        Rect bounds,
        IReadOnlyList<ChoroplethRegion> regions,
        string metric,
        double minVal,
        double maxVal,
        Color baseAccent,
        Color surfaceColor,
        Color borderColor,
        Color highlightBorder,
        string? hoveredCode)
    {
        if (_cachedTopPaths is null
            || !ReferenceEquals(_cachedTopPathRegions, regions)
            || _cachedTopPathLeft != bounds.Left
            || _cachedTopPathTop != bounds.Top
            || _cachedTopPathW != bounds.Width
            || _cachedTopPathH != bounds.Height)
        {
            var pb = _mapPb ??= new PathBuilder();
            var paths = new VectorPath[regions.Count];
            for (int i = 0; i < regions.Count; i++)
            {
                var poly = regions[i].Polygon;
                pb.Clear();
                for (int p = 0; p < poly.Count; p++)
                {
                    float px = bounds.Left + poly[p].X * bounds.Width;
                    float py = bounds.Top + poly[p].Y * bounds.Height;
                    if (p == 0) pb.MoveTo(px, py);
                    else pb.LineTo(px, py);
                }
                pb.Close();
                paths[i] = pb.ToPath();
            }
            _cachedTopPaths = paths;
            _cachedTopPathRegions = regions;
            _cachedTopPathLeft = bounds.Left;
            _cachedTopPathTop = bounds.Top;
            _cachedTopPathW = bounds.Width;
            _cachedTopPathH = bounds.Height;
        }

        for (int i = 0; i < regions.Count; i++)
        {
            var r = regions[i];
            double val = SelectMetric(r.RevenueK, r.GrowthPct, r.AdoptionPct, metric);
            double q = QuantileStep((val - minVal) / (maxVal - minVal));
            var fill = ArcColor.LerpOklab(surfaceColor, baseAccent, 0.18 + q * 0.78);
            bool isHover = string.Equals(hoveredCode, r.Code, StringComparison.Ordinal);

            var path = _cachedTopPaths[i];
            dc.FillPath(path, fill);
            dc.StrokePath(path, isHover ? highlightBorder : borderColor, isHover ? s_topHoverStroke : s_topRestStroke);
        }
    }

    private static void DrawSubRegionsMap(
        DrawingContext dc,
        Rect bounds,
        ChoroplethRegion region,
        string metric,
        double minVal,
        double maxVal,
        Color baseAccent,
        Color surfaceColor,
        Color borderColor,
        Color highlightBorder,
        string? hoveredCode)
    {
        int count = region.SubRegions.Count;
        int cols = 2;
        int rows = Math.Max(1, (count + 1) / 2);
        float padX = bounds.Width * 0.14f;
        float padY = bounds.Height * 0.14f;
        float cellW = (bounds.Width - padX * 2f) / cols;
        float cellH = (bounds.Height - padY * 2f) / rows;
        float gap = 8f;

        for (int i = 0; i < count; i++)
        {
            var sub = region.SubRegions[i];
            int c = i % cols;
            int r = i / cols;
            double val = SelectMetric(sub.RevenueK, sub.GrowthPct, sub.AdoptionPct, metric);
            double q = QuantileStep((val - minVal) / (maxVal - minVal));
            var fill = ArcColor.LerpOklab(surfaceColor, baseAccent, 0.18 + q * 0.78);
            bool isHover = string.Equals(hoveredCode, sub.Code, StringComparison.Ordinal);

            var rect = new Rect(
                bounds.Left + padX + c * cellW + gap * 0.5f,
                bounds.Top + padY + r * cellH + gap * 0.5f,
                MathF.Max(12f, cellW - gap),
                MathF.Max(12f, cellH - gap));
            var rr = new RoundRect(rect, 10f);
            dc.FillRoundRect(rr, fill);
            dc.StrokeRoundRect(rr, isHover ? highlightBorder : borderColor, isHover ? s_subHoverStroke : s_subRestStroke);
        }
    }

    private static double QuantileStep(double normalized)
    {
        double c = Math.Clamp(normalized, 0, 1);
        int bucket = Math.Min(4, (int)Math.Floor(c * 5.0));
        return bucket / 4.0;
    }

    private static double SelectMetric(double revenueK, double growthPct, double adoptionPct, string metric) => metric switch
    {
        "growth" => growthPct,
        "adoption" => adoptionPct,
        _ => revenueK,
    };

    private static string MetricLabel(string metric) => metric switch
    {
        "growth" => "YoY growth",
        "adoption" => "Adoption",
        _ => "ARR ($K)",
    };

    private static string FormatMetric(double val, string metric) => metric switch
    {
        "growth" => BlockParts.FormatSignedPercent(val),
        "adoption" => val.ToString("0.0", CultureInfo.InvariantCulture) + "%",
        _ => "$" + val.ToString("0", CultureInfo.InvariantCulture) + "K",
    };

    private static (float X, float Y) ComputeCentroid(IReadOnlyList<(float X, float Y)> pts)
    {
        if (pts.Count == 0) return (0.5f, 0.5f);
        float sx = 0f;
        float sy = 0f;
        for (int i = 0; i < pts.Count; i++)
        {
            sx += pts[i].X;
            sy += pts[i].Y;
        }
        return (sx / pts.Count, sy / pts.Count);
    }

    private static bool PointInPolygon(float x, float y, IReadOnlyList<(float X, float Y)> poly)
    {
        bool inside = false;
        for (int i = 0, j = poly.Count - 1; i < poly.Count; j = i++)
        {
            float xi = poly[i].X, yi = poly[i].Y;
            float xj = poly[j].X, yj = poly[j].Y;
            bool intersect = ((yi > y) != (yj > y)) && (x < (xj - xi) * (y - yi) / ((yj - yi) + 1e-6f) + xi);
            if (intersect) inside = !inside;
        }
        return inside;
    }

    private static IReadOnlyList<ChoroplethRegion> GetRegions(string country) => country == "eu" ? EuRegions : UsRegions;

    private static readonly ChoroplethRegion[] UsRegions =
    [
        new("WEST", "Pacific West", 842, 28.4, 74.2,
            [(0.08f, 0.14f), (0.24f, 0.12f), (0.26f, 0.54f), (0.18f, 0.78f), (0.09f, 0.64f)],
            [
                new("SF", "San Francisco Bay", 390, 34.2, 86.1),
                new("SEA", "King County (Seattle)", 215, 29.8, 79.4),
                new("LA", "Los Angeles Basin", 148, 21.5, 65.2),
                new("PDX", "Multnomah (Portland)", 89, 18.6, 61.8),
            ]),
        new("MTN", "Mountain", 418, 31.6, 61.5,
            [(0.24f, 0.12f), (0.43f, 0.15f), (0.44f, 0.68f), (0.26f, 0.54f)],
            [
                new("DEN", "Denver Metro", 174, 36.1, 71.2),
                new("SLC", "Salt Lake County", 112, 33.4, 66.8),
                new("PHX", "Maricopa (Phoenix)", 86, 25.0, 54.1),
                new("BOI", "Ada County (Boise)", 46, 22.8, 49.0),
            ]),
        new("MW", "Midwest", 526, 16.2, 58.9,
            [(0.43f, 0.15f), (0.68f, 0.18f), (0.66f, 0.52f), (0.44f, 0.48f)],
            [
                new("CHI", "Cook County (Chicago)", 242, 19.4, 68.5),
                new("MSP", "Hennepin (Minneapolis)", 118, 17.8, 61.3),
                new("DTW", "Wayne County (Detroit)", 94, 12.1, 51.2),
                new("CMH", "Franklin (Columbus)", 72, 14.5, 53.7),
            ]),
        new("SOUTH", "South Central", 614, 24.9, 64.0,
            [(0.26f, 0.54f), (0.44f, 0.48f), (0.66f, 0.52f), (0.62f, 0.86f), (0.34f, 0.84f)],
            [
                new("AUS", "Travis County (Austin)", 228, 35.4, 78.2),
                new("DFW", "Dallas-Fort Worth", 196, 22.7, 63.4),
                new("HOU", "Harris (Houston)", 112, 17.3, 55.9),
                new("BNA", "Davidson (Nashville)", 78, 24.2, 58.6),
            ]),
        new("NE", "Northeast", 918, 22.1, 81.4,
            [(0.68f, 0.18f), (0.91f, 0.12f), (0.89f, 0.48f), (0.66f, 0.52f)],
            [
                new("NYC", "New York Metro", 456, 24.8, 88.0),
                new("BOS", "Suffolk (Boston)", 248, 23.6, 83.2),
                new("DC", "DMV Corridor", 132, 19.2, 76.5),
                new("PHL", "Philadelphia", 82, 14.8, 69.1),
            ]),
        new("SE", "Southeast", 482, 26.8, 59.3,
            [(0.66f, 0.52f), (0.89f, 0.48f), (0.84f, 0.88f), (0.62f, 0.86f)],
            [
                new("ATL", "Fulton (Atlanta)", 188, 28.9, 67.4),
                new("MIA", "Miami-Dade", 146, 30.2, 62.1),
                new("RDU", "Wake (Raleigh)", 94, 26.4, 61.5),
                new("CLT", "Mecklenburg", 54, 19.5, 48.8),
            ]),
    ];

    private static readonly ChoroplethRegion[] EuRegions =
    [
        new("UK", "United Kingdom", 712, 21.8, 79.6,
            [(0.12f, 0.18f), (0.28f, 0.16f), (0.30f, 0.48f), (0.14f, 0.50f)],
            [
                new("LON", "Greater London", 428, 24.1, 86.2),
                new("MAN", "Manchester", 122, 19.6, 74.1),
                new("EDI", "Edinburgh", 96, 20.8, 76.8),
                new("BRS", "Bristol", 66, 17.5, 70.4),
            ]),
        new("DACH", "DACH", 826, 25.4, 74.8,
            [(0.46f, 0.24f), (0.68f, 0.22f), (0.70f, 0.62f), (0.45f, 0.60f)],
            [
                new("BER", "Berlin", 268, 31.2, 81.4),
                new("MUC", "Munich", 244, 24.8, 78.2),
                new("ZRH", "Zurich", 198, 23.1, 76.5),
                new("VIE", "Vienna", 116, 18.4, 63.1),
            ]),
        new("NORD", "Nordics", 494, 29.7, 84.1,
            [(0.44f, 0.06f), (0.74f, 0.06f), (0.72f, 0.22f), (0.46f, 0.24f)],
            [
                new("STO", "Stockholm", 214, 32.5, 89.0),
                new("CPH", "Copenhagen", 128, 28.4, 84.2),
                new("HEL", "Helsinki", 88, 29.1, 82.6),
                new("OSL", "Oslo", 64, 25.0, 78.3),
            ]),
        new("FR", "France & Benelux", 638, 19.3, 68.5,
            [(0.28f, 0.36f), (0.46f, 0.34f), (0.45f, 0.72f), (0.24f, 0.68f)],
            [
                new("PAR", "Île-de-France", 336, 21.4, 75.0),
                new("AMS", "Randstad (AMS)", 168, 22.8, 77.6),
                new("LYO", "Lyon", 76, 15.6, 61.2),
                new("BRU", "Brussels", 58, 13.9, 59.8),
            ]),
        new("SOUTH", "Southern Europe", 384, 27.6, 56.2,
            [(0.24f, 0.68f), (0.70f, 0.62f), (0.76f, 0.90f), (0.18f, 0.90f)],
            [
                new("MAD", "Madrid", 132, 29.4, 62.5),
                new("BCN", "Barcelona", 114, 31.8, 65.1),
                new("MIL", "Milan", 88, 24.2, 54.0),
                new("LIS", "Lisbon", 50, 26.5, 51.8),
            ]),
    ];
}
