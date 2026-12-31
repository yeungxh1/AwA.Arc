using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Blocks;

/// <summary>One origin city streaming payments toward headquarters in <see cref="RevenueGlobe"/>.</summary>
public sealed record RevenueCityFlow(string City, string Region, double LatDeg, double LonDeg, double DayUsd, double SharePct);

/// <summary>
/// Live global revenue globe matching official <c>uiarc.dev/components/blocks/revenue-globe</c>:
/// Natural Earth 1:110m Fibonacci-dotted orthographic globe with 4-tier lifted great-circle payment arcs,
/// geodesic launch &amp; HQ arrival rings, great-circle Slerp flights on city/region selection, ±65° pitch rubber-banding
/// returning to 22° home tilt, ×0.987 release inertia, optional idle drift, 24-hour UTC replay scrubber,
/// region breakdown cards with forecast bars, and top cities list synced with globe rings.
/// </summary>
public sealed partial class RevenueGlobe : Component
{
    private static readonly string[] s_regions = ["Americas", "EMEA", "APAC"];
    private static readonly TimeSpan s_frameStep = TimeSpan.FromMilliseconds(16);

    private readonly State<string> _region = new("All");
    private readonly State<double> _hourFloat = new(14.5);
    private readonly State<bool> _playing = new(false);
    private readonly State<string?> _selectedCity = new((string?)null);
    private readonly State<double> _liveBonusTotal = new(0);
    private readonly State<int> _liveBonusOrders = new(0);
    private readonly State<string> _announcement = new("");

    private RevenueGlobeEngine? _engine;
    private RevenueGlobeEngine EngineInstance => _engine ??= new RevenueGlobeEngine();
    private readonly Ref<Element> _surfaceRef = new();
    private Action<DrawingSurfacePaintContext>? _paintDelegate;
    private IDisposable? _frameSchedule;
    private DemoViewport? _viewport;
    private Action? _tickAction;
    private bool _readyFired;
    private bool _dragging;
    private bool _dragMoved;
    private Point _downPos;
    private double _lastUiClockSync;
    private double _replayHour;

    // ---- Diagnostics ----
    internal int BuildCount { get; private set; }
    internal int PaintCount { get; private set; }
    internal int FrameTickCount { get; private set; }
    internal bool IsAnimationLoopActive => _frameSchedule is not null;
    internal RevenueGlobeEngine Engine => EngineInstance;

    public string Title { get; set; } = "Live revenue";
    public string Subtitle { get; set; } = "Global payment arcs settling into Denver HQ across 24 UTC hours.";
    public string HeadquartersName { get; set; } = "Denver";
    public double HeadquartersLat { get; set; } = 39.74;
    public double HeadquartersLon { get; set; } = -104.99;
    public string CurrencySymbol { get; set; } = "$";
    public IReadOnlyList<RevenueCityFlow> Cities { get; set; } = DefaultCities;
    public bool AutoDrift { get; set; }
    public bool AutoPlay { get; set; }
    public bool CompactLayout { get; set; }
    public string? InitialSelectedCity { get; set; }
    public string? InitialSelectedRegion { get; set; }
    public double InitialHour { get; set; } = 14.5;
    public ArcMotionLevel? MotionLevel { get; set; }
    public Action<RevenueGlobe>? OnReady { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    public string ActiveRegion => _region.Peek();
    public string? ActiveCity => _selectedCity.Peek();
    public int ActiveHour => (int)Math.Floor(_hourFloat.Peek());
    public bool IsPlaying => _playing.Peek();

    private ArcMotionLevel EffectiveMotionLevel => MotionLevel ?? ArcThemeManager.Peek().MotionLevel;

    /// <summary>Selects a city (or clears selection when clicked again) and flies along a great circle to it.</summary>
    public void SelectCity(string? cityName)
    {
        var engine = EngineInstance;
        string? next = string.Equals(_selectedCity.Peek(), cityName, StringComparison.OrdinalIgnoreCase) ? null : cityName;
        _selectedCity.Value = next;
        engine.SelectedCity = next;
        engine.MotionLevel = EffectiveMotionLevel;

        if (!string.IsNullOrEmpty(next))
        {
            engine.FlyToCity(next, instant: EffectiveMotionLevel != ArcMotionLevel.Full);
            if (EffectiveMotionLevel == ArcMotionLevel.Full)
                engine.LaunchPulseForCity(next, amount: 360);
            _announcement.Value = $"Focused payment origin {next}.";
        }
        else
        {
            engine.ReleaseSelection();
            engine.EnableIdleDrift = AutoDrift;
            _announcement.Value = "Cleared city selection.";
        }

        EnsureAnimationLoopIfNeeded();
        InvalidateSurface();
    }

    /// <summary>Filters the globe to a region (<c>"All"</c>, <c>"Americas"</c>, <c>"EMEA"</c>, <c>"APAC"</c>) and flies to its weighted centroid.</summary>
    public void SelectRegion(string region)
    {
        var engine = EngineInstance;
        if (string.IsNullOrWhiteSpace(region)) region = "All";
        if (string.Equals(_region.Peek(), region, StringComparison.OrdinalIgnoreCase) && region != "All")
            region = "All";

        _region.Value = region;
        _selectedCity.Value = null;
        engine.SelectedCity = null;
        engine.ActiveRegion = region;
        engine.MotionLevel = EffectiveMotionLevel;
        SyncEngineData();
        engine.FlyToRegion(region, instant: EffectiveMotionLevel != ArcMotionLevel.Full);
        if (region == "All") engine.EnableIdleDrift = AutoDrift;
        _announcement.Value = $"Filtered revenue globe to {region}.";
        EnsureAnimationLoopIfNeeded();
        InvalidateSurface();
    }

    /// <summary>Toggles 24-hour UTC payment stream replay (1500× speed = ~41s per day).</summary>
    public void TogglePlayback()
    {
        if (EffectiveMotionLevel != ArcMotionLevel.Full) return;
        var engine = EngineInstance;
        bool next = !_playing.Peek();
        if (next && _hourFloat.Peek() >= 23.95) _hourFloat.Value = 0.0;
        _replayHour = _hourFloat.Peek();
        _playing.Value = next;
        engine.IsReplaying = next;
        _announcement.Value = next ? "Replaying 24-hour global payment stream." : "Paused payment stream replay.";
        if (next) EnsureAnimationLoop();
        else EnsureAnimationLoopIfNeeded();
    }

    /// <summary>Jumps the UTC clock to a specific hour (<c>0..24</c>).</summary>
    public void SetHour(int hour)
    {
        var engine = EngineInstance;
        double clamped = Math.Clamp(hour, 0.0, 24.0);
        _playing.Value = false;
        engine.IsReplaying = false;
        _hourFloat.Value = clamped;
        SyncEngineData();
        _announcement.Value = string.Format(CultureInfo.InvariantCulture, "Scrubbed timeline to {0:00}:00 UTC.", (int)clamped);
        InvalidateSurface();
    }

    /// <summary>Injects a live payment from a city, launching a glowing arc to HQ and updating live totals.</summary>
    public void AddPayment(string cityName, double amount)
    {
        var engine = EngineInstance;
        engine.MotionLevel = EffectiveMotionLevel;
        engine.LaunchPulseForCity(cityName, amount);
        _liveBonusTotal.Value = _liveBonusTotal.Peek() + amount;
        _liveBonusOrders.Value = _liveBonusOrders.Peek() + 1;
        EnsureAnimationLoopIfNeeded();
        InvalidateSurface();
    }

    protected override void OnMount()
    {
        base.OnMount();
        var engine = EngineInstance;
        engine.SetHeadquarters(HeadquartersName, HeadquartersLat, HeadquartersLon);
        engine.MotionLevel = EffectiveMotionLevel;
        _hourFloat.Value = Math.Clamp(InitialHour, 0.0, 24.0);
        SyncEngineData();

        if (!string.IsNullOrEmpty(InitialSelectedRegion))
        {
            SelectRegion(InitialSelectedRegion);
        }
        else if (!string.IsNullOrEmpty(InitialSelectedCity))
        {
            SelectCity(InitialSelectedCity);
        }
        else if (AutoDrift && EffectiveMotionLevel == ArcMotionLevel.Full)
        {
            engine.EnableIdleDrift = true;
            EnsureAnimationLoop();
        }

        if (AutoPlay && EffectiveMotionLevel == ArcMotionLevel.Full)
        {
            _replayHour = _hourFloat.Peek();
            _playing.Value = true;
            engine.IsReplaying = true;
            EnsureAnimationLoop();
        }

        if (!_readyFired && OnReady is not null)
        {
            _readyFired = true;
            OnReady(this);
        }
    }

    protected override void OnUnmount()
    {
        StopAnimationLoop();
        base.OnUnmount();
    }

    private void SyncEngineData()
    {
        var allCities = Cities is { Count: > 0 } ? Cities : DefaultCities;
        EngineInstance.SetData(allCities, _hourFloat.Peek() / 24.0, _region.Peek());
    }

    private void EnsureAnimationLoopIfNeeded()
    {
        if (EffectiveMotionLevel != ArcMotionLevel.Full)
        {
            StopAnimationLoop();
            return;
        }
        if (_playing.Peek() || (_engine?.HasActiveMotion ?? false))
            EnsureAnimationLoop();
        else
            StopAnimationLoop();
    }

    private void EnsureAnimationLoop()
    {
        if (_frameSchedule is not null || !IsMounted) return;
        var clock = Root?.Clock;
        if (clock is null)
        {
            InvalidateSurface();
            return;
        }
        _tickAction ??= OnAnimationTick;
        _frameSchedule = clock.Schedule(s_frameStep, _tickAction);
    }

    private void StopAnimationLoop()
    {
        _viewport?.Cancel();
        _frameSchedule?.Dispose();
        _frameSchedule = null;
    }

    private void OnAnimationTick()
    {
        _frameSchedule = null;
        if (!IsMounted) return;

        if (DemoViewport.Enabled && !_dragging && (AutoPlay || AutoDrift) &&
            (_viewport ??= new(_surfaceRef, EnsureAnimationLoopIfNeeded)).WaitIfHidden(Root))
            return;

        FrameTickCount++;
        const double dt = 1.0 / 60.0;
        var engine = EngineInstance;
        engine.MotionLevel = EffectiveMotionLevel;

        bool playing = _playing.Peek();
        if (playing)
        {
            // Official 1500x speed: 24h in ~57.6s (~0.42 hr/sec)
            // Advances every tick; the bound UI state only takes a sample every 120ms.
            double nextHour = _replayHour + dt * 0.42;
            if (nextHour >= 24.0) nextHour = 0.0;
            _replayHour = nextHour;
            _lastUiClockSync += dt;
            if (_lastUiClockSync >= 0.12)
            {
                _lastUiClockSync = 0;
                _hourFloat.Value = nextHour;
            }
            engine.SetData(Cities is { Count: > 0 } ? Cities : DefaultCities, nextHour / 24.0, _region.Peek());
        }

        bool spawnStream = playing || (AutoDrift && EffectiveMotionLevel == ArcMotionLevel.Full);
        bool keepRunning = engine.Tick(dt, spawnStream);
        InvalidateSurface();
        if (keepRunning || playing) EnsureAnimationLoop();
    }

    private void InvalidateSurface() => (_surfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();

    private void PaintSurface(DrawingSurfacePaintContext ctx)
    {
        PaintCount++;
        var engine = EngineInstance;
        engine.MotionLevel = EffectiveMotionLevel;
        engine.Paint(ctx.DrawingContext, ctx.TextEngine, ctx.ContentBox, ArcThemeManager.PeekTokens());
    }

    private Point ToLocal(Point clientPos)
    {
        var el = _surfaceRef.Current;
        if (el is null) return clientPos;
        var r = el.GetBoundingClientRect();
        return new Point(clientPos.X - r.Left, clientPos.Y - r.Top);
    }

    private void OnStagePointerDown(PointerEvent e)
    {
        _dragging = true;
        _dragMoved = false;
        _downPos = e.Position;
        EngineInstance.BeginDrag(e.Position);
        _surfaceRef.Current?.Focus();
    }

    private void OnStagePointerMove(PointerEvent e)
    {
        var engine = EngineInstance;
        if (_dragging)
        {
            if (!_dragMoved && ShowpieceHelpers.Hypot(e.Position.X - _downPos.X, e.Position.Y - _downPos.Y) > 5.0)
                _dragMoved = true;
            if (_dragMoved)
            {
                engine.DragTo(e.Position);
                InvalidateSurface();
            }
            return;
        }
        var prev = engine.HoveredCity;
        var hit = engine.HitTestCity(ToLocal(e.Position));
        if (!string.Equals(prev, hit, StringComparison.Ordinal)) InvalidateSurface();
    }

    private void OnStagePointerUp(PointerEvent e)
    {
        if (!_dragging) return;
        _dragging = false;
        var engine = EngineInstance;
        if (_dragMoved)
        {
            engine.EndDrag();
            EnsureAnimationLoopIfNeeded();
            return;
        }
        var hit = engine.HitTestCity(ToLocal(e.Position));
        if (hit is not null) SelectCity(hit);
        else if (_selectedCity.Peek() is not null || _region.Peek() != "All")
        {
            _selectedCity.Value = null;
            _region.Value = "All";
            engine.SelectedCity = null;
            engine.ActiveRegion = "All";
            engine.ReleaseSelection();
            engine.EnableIdleDrift = AutoDrift;
            EnsureAnimationLoopIfNeeded();
            InvalidateSurface();
        }
    }

    private void OnStagePointerLeave(PointerEvent e)
    {
        if (_dragging) return;
        if (_engine?.HoveredCity is not null)
        {
            _engine.ClearHover();
            InvalidateSurface();
        }
    }

    private void OnStageKeyDown(KeyEvent e)
    {
        switch (e.Key)
        {
            case "ArrowLeft": EngineInstance.Impulse(55); EnsureAnimationLoopIfNeeded(); e.PreventDefault(); break;
            case "ArrowRight": EngineInstance.Impulse(-55); EnsureAnimationLoopIfNeeded(); e.PreventDefault(); break;
            case "ArrowUp": EngineInstance.Impulse(0, -45); EnsureAnimationLoopIfNeeded(); e.PreventDefault(); break;
            case "ArrowDown": EngineInstance.Impulse(0, 45); EnsureAnimationLoopIfNeeded(); e.PreventDefault(); break;
            case "Escape":
                if (_selectedCity.Peek() is not null) SelectCity(null);
                else if (_region.Peek() != "All") SelectRegion("All");
                e.PreventDefault();
                break;
            case " ":
                TogglePlayback();
                e.PreventDefault();
                break;
        }
    }

    private static readonly int[] s_scrubberMarks = [0, 6, 12, 18, 24];

    protected override Node Build()
    {
        BuildCount++;
        var allCities = Cities is { Count: > 0 } ? Cities : DefaultCities;
        string region = _region.Value;
        bool playing = _playing.Value;
        string? selCity = _selectedCity.Value;
        string currencySymbol = CurrencySymbol;

        var engine = EngineInstance;
        engine.SetHeadquarters(HeadquartersName, HeadquartersLat, HeadquartersLon);
        engine.SelectedCity = selCity;
        engine.ActiveRegion = region;
        engine.SetData(allCities, Math.Clamp(_hourFloat.Peek(), 0.0, 24.0) / 24.0, region);

        // Precompute static region day-totals & top 6 visible cities without LINQ;
        // live hour/bonus updates flow through fine-grained Text.Bind & BindStyle (0 DOM Build() calls!).
        double visibleDayUsd = 0;
        Span<double> regDayTotals = stackalloc double[3];
        var visibleList = new List<RevenueCityFlow>(allCities.Count);
        for (int i = 0; i < allCities.Count; i++)
        {
            var c = allCities[i];
            for (int rIdx = 0; rIdx < 3; rIdx++)
            {
                if (string.Equals(c.Region, s_regions[rIdx], StringComparison.OrdinalIgnoreCase))
                {
                    regDayTotals[rIdx] += c.DayUsd;
                    break;
                }
            }
            if (region == "All" || string.Equals(c.Region, region, StringComparison.OrdinalIgnoreCase))
            {
                visibleDayUsd += c.DayUsd;
                visibleList.Add(c);
            }
        }

        // Region breakdown cards (fine-grained Text.Bind + BindStyle for 0-rebuild replay!)
        var regionCards = new NodeList();
        for (int rIdx = 0; rIdx < s_regions.Length; rIdx++)
        {
            string rName = s_regions[rIdx];
            double regDay = regDayTotals[rIdx];
            double regForecast = Math.Max(1.0, regDay * 1.08);
            string forecastStr = ShowpieceFormat.CompactCurrency(regForecast, currencySymbol);
            bool active = string.Equals(region, rName, StringComparison.OrdinalIgnoreCase);

            var revText = UIText.Bind(() =>
                ShowpieceFormat.CompactCurrency(regDay * (Math.Clamp(_hourFloat.Value, 0.0, 24.0) / 24.0), currencySymbol));
            revText.Class = "text-[13px] font-medium tabular-nums text-foreground";

            var pctText = UIText.Bind(() =>
            {
                double pct = Math.Clamp(regDay * (Math.Clamp(_hourFloat.Value, 0.0, 24.0) / 24.0) / regForecast * 100.0, 0, 100);
                return $"{pct:0}% of {forecastStr} forecast";
            });
            pctText.Class = "w-full text-left text-[11px] text-muted tabular-nums";

            var card = new UIButton
            {
                Class = active
                    ? "w-full items-stretch text-left rounded-xl border border-foreground/30 bg-surface-muted px-3 py-2.5 flex flex-col gap-1.5 cursor-pointer transition-colors"
                    : "w-full items-stretch text-left rounded-xl border border-border bg-surface hover:bg-surface-muted px-3 py-2.5 flex flex-col gap-1.5 cursor-pointer transition-colors",
                OnClick = _ => SelectRegion(rName),
                Children =
                [
                    new Div
                    {
                        Class = "w-full flex items-center justify-between gap-2",
                        Children =
                        [
                            new UIText(rName) { Class = "text-[13px] font-medium text-foreground" },
                            revText,
                        ],
                    },
                    new Div
                    {
                        Class = "w-full h-1 rounded-full bg-border overflow-hidden",
                        Children =
                        [
                            new Div
                            {
                                Class = "h-full rounded-full bg-accent",
                                BindStyle = () =>
                                {
                                    double pct = Math.Clamp(regDay * (Math.Clamp(_hourFloat.Value, 0.0, 24.0) / 24.0) / regForecast * 100.0, 0, 100);
                                    return $"width: {pct:0.0}%;";
                                },
                            },
                        ],
                    },
                    pctText,
                ],
            };
            card.Attributes["type"] = "button";
            regionCards.Add(card);
        }

        // Top 6 cities list
        visibleList.Sort(static (a, b) => b.DayUsd.CompareTo(a.DayUsd));
        int topCount = Math.Min(6, visibleList.Count);
        var cityNodes = new NodeList();
        for (int ci = 0; ci < topCount; ci++)
        {
            var city = visibleList[ci];
            string cityName = city.City;
            double cityDayUsd = city.DayUsd;
            bool isSel = string.Equals(selCity, cityName, StringComparison.OrdinalIgnoreCase);

            var cityRevText = UIText.Bind(() =>
                ShowpieceFormat.CompactCurrency(cityDayUsd * (Math.Clamp(_hourFloat.Value, 0.0, 24.0) / 24.0), currencySymbol));
            cityRevText.Class = "text-[13px] text-secondary tabular-nums shrink-0";

            var btn = new UIButton
            {
                Class = isSel
                    ? "w-full flex items-center justify-between px-2.5 py-1.5 rounded-lg bg-surface-muted text-[13px] cursor-pointer transition-colors"
                    : "w-full flex items-center justify-between px-2.5 py-1.5 rounded-lg hover:bg-surface-muted text-[13px] cursor-pointer transition-colors",
                OnClick = _ => SelectCity(cityName),
                OnPointerEnter = _ => { EngineInstance.ListHoveredCity = cityName; InvalidateSurface(); },
                OnPointerLeave = _ => { if (_engine?.ListHoveredCity == cityName) { _engine.ListHoveredCity = null; InvalidateSurface(); } },
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center gap-2 min-w-0",
                        Children =
                        [
                            new Div { Class = isSel ? "size-1.5 rounded-full bg-accent shrink-0" : "size-1.5 rounded-full bg-foreground/40 shrink-0" },
                            new UIText(cityName) { Class = "text-[13px] text-foreground truncate" },
                            new UIText(city.Region) { Class = "text-[11px] text-muted" },
                        ],
                    },
                    cityRevText,
                ],
            };
            btn.Attributes["type"] = "button";
            cityNodes.Add(btn);
        }

        // Stage
        _paintDelegate ??= PaintSurface;
        var surface = new DrawingSurface(_paintDelegate)
        {
            Ref = _surfaceRef,
            ClipToBounds = true,
            Class = "w-full h-full block cursor-grab active:cursor-grabbing select-none outline-none",
            OnPointerDown = OnStagePointerDown,
            OnPointerMove = OnStagePointerMove,
            OnPointerUp = OnStagePointerUp,
            OnPointerLeave = OnStagePointerLeave,
            OnKeyDown = OnStageKeyDown,
        };
        surface.Attributes["tabindex"] = "0";

        // Scrubber timeline controls
        var playBtn = new UIButton
        {
            Class = "inline-flex items-center justify-center h-7 px-2.5 rounded-lg border border-border bg-surface hover:bg-surface-muted text-xs font-medium text-foreground cursor-pointer transition-colors",
            OnClick = _ => TogglePlayback(),
            Children = [new UIText(playing ? "⏸ Pause" : "▶ Replay")],
        };
        playBtn.Attributes["type"] = "button";

        var scrubberTicks = new NodeList();
        foreach (int mark in s_scrubberMarks)
        {
            int hMark = mark;
            var tickBtn = new UIButton
            {
                Class = "text-[11px] text-muted hover:text-foreground tabular-nums cursor-pointer px-1",
                OnClick = _ => SetHour(hMark),
                Children = [new UIText($"{hMark:00}:00")],
            };
            tickBtn.Attributes["type"] = "button";
            scrubberTicks.Add(tickBtn);
        }

        var utcClockText = UIText.Bind(() =>
        {
            double hf = Math.Clamp(_hourFloat.Value, 0.0, 24.0);
            int hh = (int)Math.Floor(hf) % 24;
            int mm = (int)Math.Floor((hf - Math.Floor(hf)) * 60.0);
            return string.Format(CultureInfo.InvariantCulture, "{0:00}:{1:00} UTC", hh, mm);
        });

        var timelineBar = new Div
        {
            Class = "flex flex-col gap-2 pt-3 border-t border-border",
            Children =
            [
                new Div
                {
                    Class = "flex items-center justify-between gap-3",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex items-center gap-2",
                            Children =
                            [
                                // Replay is motion only, so it is not offered when motion is reduced.
                                EffectiveMotionLevel == ArcMotionLevel.Full ? playBtn : new Fragment(),
                                new Div
                                {
                                    Class = "inline-flex items-center gap-1.5 text-xs text-secondary tabular-nums",
                                    Children =
                                    [
                                        new Div { Class = playing ? "size-2 rounded-full bg-success" : "size-2 rounded-full bg-accent" },
                                        utcClockText,
                                    ],
                                },
                            ],
                        },
                        new Div { Class = "flex items-center gap-1", Children = scrubberTicks },
                    ],
                },
                new Div
                {
                    Class = "w-full h-1.5 rounded-full bg-surface-muted border border-border overflow-hidden",
                    Children =
                    [
                        new Div
                        {
                            Class = "h-full rounded-full bg-accent",
                            BindStyle = () => $"width: {Math.Clamp(_hourFloat.Value, 0.0, 24.0) / 24.0 * 100.0:0.0}%;",
                        },
                    ],
                },
            ],
        };

        var totalRevText = UIText.Bind(() =>
        {
            double totalRev = visibleDayUsd * (Math.Clamp(_hourFloat.Value, 0.0, 24.0) / 24.0) + _liveBonusTotal.Value;
            return ShowpieceFormat.Currency(totalRev, 0, currencySymbol);
        });
        totalRevText.Class = "text-[26px] leading-[30px] font-medium tracking-tight text-foreground tabular-nums";

        var ordersAvgText = UIText.Bind(() =>
        {
            double totalRev = visibleDayUsd * (Math.Clamp(_hourFloat.Value, 0.0, 24.0) / 24.0) + _liveBonusTotal.Value;
            int orders = (int)Math.Round(totalRev / 31.0) + _liveBonusOrders.Value;
            double avgOrder = orders > 0 ? totalRev / orders : 0;
            return $"{ShowpieceFormat.Grouped(orders)} orders · {ShowpieceFormat.Currency(avgOrder, 0, currencySymbol)} avg";
        });
        ordersAvgText.Class = "text-xs text-muted tabular-nums";

        var panel = new Div
        {
            Class = CompactLayout
                ? "flex flex-col gap-4 pt-4 border-t border-border"
                : "flex flex-col gap-4 w-[264px] shrink-0 pl-5 border-l border-border",
            Children =
            [
                new Div
                {
                    Class = "flex flex-col gap-0.5",
                    Children =
                    [
                        new UIText(region == "All" ? "Today's revenue" : $"{region} revenue") { Class = "text-xs text-secondary" },
                        totalRevText,
                        ordersAvgText,
                    ],
                },
                new Div
                {
                    Class = "flex flex-col gap-2",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex items-center justify-between",
                            Children =
                            [
                                new UIText("Regions") { Class = "text-xs font-medium text-secondary" },
                                region != "All"
                                    ? new UIButton { Class = "text-xs text-accent hover:underline cursor-pointer", OnClick = _ => SelectRegion("All"), Children = [new UIText("All regions")] }
                                    : new UIText("Click to filter") { Class = "text-[11px] text-muted" },
                            ],
                        },
                        new Div { Class = "flex flex-col gap-1.5", Children = regionCards },
                    ],
                },
                new Div
                {
                    Class = "flex flex-col gap-1",
                    Children =
                    [
                        new UIText("Top cities") { Class = "text-xs font-medium text-secondary mb-0.5" },
                        new Div { Class = "flex flex-col gap-0.5 -mx-2", Children = cityNodes },
                    ],
                },
            ],
        };

        var root = new Div
        {
            Class = BlockParts.Cn("rounded-2xl border border-border bg-surface p-5 flex flex-col gap-4", Class),
            Children =
            [
                new Div
                {
                    Class = "flex flex-col gap-0.5",
                    Children =
                    [
                        new UIText(Title) { Class = "text-[16px] leading-[18px] font-medium tracking-tight text-foreground" },
                        new UIText(Subtitle) { Class = "text-[13px] leading-[18px] text-secondary" },
                    ],
                },
                new Div
                {
                    Class = CompactLayout ? "flex flex-col gap-4" : "flex flex-row gap-5 items-stretch",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex-1 min-w-0 flex flex-col gap-3",
                            Children =
                            [
                                new Div
                                {
                                    Class = CompactLayout
                                        ? "relative w-full h-[300px] rounded-xl overflow-hidden bg-surface"
                                        : "relative w-full h-[410px] rounded-xl overflow-hidden bg-surface",
                                    Children = [surface],
                                },
                                timelineBar,
                            ],
                        },
                        panel,
                    ],
                },
            ],
        };
        root.Attributes["data-slot"] = "arc-block-revenue-globe";
        root.Children.Add(new BlockAnnouncer { Message = _announcement.Value });
        ShowpieceHelpers.ApplyRest(root, Rest);
        return root;
    }

    public static IReadOnlyList<RevenueCityFlow> DefaultCities { get; } = RevenueGlobeMath.CreateSampleDayCities();
}
