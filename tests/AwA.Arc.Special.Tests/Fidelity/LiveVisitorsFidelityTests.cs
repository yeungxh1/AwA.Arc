using System;
using System.Collections.Generic;
using System.Linq;
using AwA.Arc;
using AwA.Arc.Special.Ai;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.UI;

namespace AwA.Arc.Special.Tests.Fidelity;

/// <summary>
/// 1:1 Fidelity and extreme performance test suite for <see cref="LiveVisitors"/> against official
/// <c>TKCode.Arc.Special.Ai/Ai/LiveVisitors</c>:
/// <list type="bullet">
///   <item>Natural Earth 90×34 land dot grid, projection &amp; pre-baked <see cref="DisplayList"/> cache.</item>
///   <item>Deterministic seeded <see cref="LiveVisitorsSimulation"/>, live arrival/departure pings, 2 s city conversion pill.</item>
///   <item>Exact 280 ms CSS <c>ease-out</c> rolling odometer digit counter.</item>
///   <item>Keyed row lists with bounce-free 0.28 s slide spring, 160 ms fade in/out, 280 ms eased width bars, live-aging relative times.</item>
///   <item>Connection states (Live/Connected, Connecting, Reconnecting, Offline), Empty/NoData state, Pause/Resume hold &amp; events, Narrow &lt; 520 px stacking, full localization.</item>
///   <item>Extreme performance: 0 per-frame DOM rebuilds across 180+ frames, single baked land DisplayList across frames, zero idle timers when paused/Off/empty/unmounted, Light &amp; Dark OKLCH rasterization, and 100% backward compatibility.</item>
/// </list>
/// </summary>
[Collection("SpecialTheme")]
public sealed partial class LiveVisitorsFidelityTests
{
    private static readonly DateTimeOffset s_now = new(2026, 10, 29, 12, 0, 0, TimeSpan.Zero);

    private static LiveVisitorsSimulation SampleSim(int seed = 7) => LiveVisitorsSimulation.CreateDefault(seed, () => s_now);

    private static LiveVisitorsPage[] SamplePages() =>
    [
        new("/docs", 12),
        new("/pricing", 30),
        new("/", 18),
        new("/blog", 3),
        new("/changelog", 7),
    ];

    private static void UseData(LiveVisitors card)
    {
        card.Count = 70;
        card.Pages = SamplePages();
        card.Visitors =
        [
            new LiveVisitorsPing("a", 52.5, 13.4) { City = "Berlin" },
            new LiveVisitorsPing("b", 40.7, -74.0) { City = "New York" },
        ];
        card.Events =
        [
            new LiveVisitorsEvent("e1", "Signed up", "Berlin", "DE", s_now.AddSeconds(-12)) { Latitude = 52.52, Longitude = 13.40 },
            new LiveVisitorsEvent("e2", "Upgraded to Pro", "London", "GB", s_now.AddMinutes(-3)),
        ];
    }

    private static (SpecialTestHost Host, LiveVisitors Card) MountCard(
        Action<LiveVisitors>? setup = null,
        ArcMotionLevel level = ArcMotionLevel.Off,
        ArcAppearance appearance = ArcAppearance.Light,
        float width = 760f,
        float height = 720f)
    {
        var host = new SpecialTestHost(width: width, height: height);
        ArcThemeManager.Apply(ArcThemeState.Default with { Appearance = appearance, MotionLevel = level });
        LiveVisitors? mounted = null;
        var card = new LiveVisitors
        {
            Now = () => s_now,
            Simulation = SampleSim(),
            OnReady = c => mounted = c,
        };
        setup?.Invoke(card);
        host.Mount(new Div
        {
            Class = "p-4 flex items-start justify-center bg-background",
            Children = [card],
        });
        Assert.NotNull(mounted);
        return (host, mounted!);
    }

    // ---- 1. Pure algorithm 1:1 parity tests ----

    [Fact]
    public void Land_Is_A_Coarse_Dot_Grid_With_A_Projection()
    {
        Assert.Equal(90, LiveVisitorsLand.Columns);
        Assert.Equal(34, LiveVisitorsLand.RowCount);
        Assert.InRange(LiveVisitorsLand.DotCount, 900, 1200);
        Assert.True(LiveVisitorsLand.IsLand(52.5, 13.4));
        Assert.True(LiveVisitorsLand.IsLand(-23.5, -46.6));
        Assert.False(LiveVisitorsLand.IsLand(30, -40));

        var (x0, y0) = LiveVisitorsLand.Project(80, -180);
        Assert.InRange(Math.Abs(x0), 0, 0.001);
        Assert.InRange(Math.Abs(y0), 0, 0.001);
        var (_, yBottom) = LiveVisitorsLand.Project(-90, 180);
        Assert.InRange(Math.Abs(yBottom - 34.0), 0, 0.001);
    }

    [Fact]
    public void Default_Labels_Format_Times_And_Countries()
    {
        var labels = LiveVisitorsLabels.Default;
        Assert.Equal("now", labels.Ago(TimeSpan.FromSeconds(2)));
        Assert.Equal("12s", labels.Ago(TimeSpan.FromSeconds(12)));
        Assert.Equal("3m", labels.Ago(TimeSpan.FromMinutes(3.5)));
        Assert.Equal("2h", labels.Ago(TimeSpan.FromHours(2)));
        Assert.Equal("4d", labels.Ago(TimeSpan.FromDays(4)));

        Assert.Equal("just now", labels.AgoSpoken(TimeSpan.FromSeconds(1)));
        Assert.Equal("12 seconds ago", labels.AgoSpoken(TimeSpan.FromSeconds(12)));
        Assert.Equal("1 minute ago", labels.AgoSpoken(TimeSpan.FromMinutes(1)));

        Assert.Equal("Germany", labels.CountryName("de"));
        Assert.Equal("United Kingdom", labels.CountryName("GB"));
        Assert.Equal("XX", labels.CountryName("XX"));

        Assert.Equal("person on the site now", labels.People(1));
        Assert.Equal("people on the site now", labels.People(2));
        Assert.Equal("Signed up, Germany, just now", labels.EventSentence("Signed up", "", "Germany", "just now"));
    }

    [Fact]
    public void Simulation_Plays_The_Same_Traffic_From_A_Seed()
    {
        var a = SampleSim(3);
        var b = SampleSim(3);
        Assert.Equal(128, a.Count);
        Assert.Equal(4, a.Events.Count);
        Assert.Equal(a.Count, a.Pages.Sum(p => p.Visitors));

        int changes = 0;
        a.Changed += (_, _) => changes++;
        for (int i = 0; i < 60; i++)
        {
            a.Advance(TimeSpan.FromSeconds(0.1));
            b.Advance(TimeSpan.FromSeconds(0.1));
        }

        Assert.True(changes > 0);
        Assert.Equal(b.Count, a.Count);
        Assert.Equal(b.Events.Select(e => e.Id), a.Events.Select(e => e.Id));
        Assert.Equal(6, a.Events.Count);
        Assert.InRange(a.Visitors.Count(v => v.Kind == LiveVisitorsPingKind.Visit), 8, 12);
        Assert.Equal(a.Count, a.Pages.Sum(p => p.Visitors));
        Assert.InRange(a.Count, 100, 160);
        Assert.False(a.Advance(TimeSpan.Zero));

        var empty = new LiveVisitorsSimulation();
        Assert.Equal(0, empty.Count);
        Assert.Empty(empty.Pages);
        Assert.Empty(empty.Events);
        Assert.Empty(empty.Visitors);
        Assert.False(empty.Advance(TimeSpan.FromSeconds(5)));
    }

    // ---- 2. Behavioral 1:1 parity tests (matching TKCode.Arc LiveVisitorsTests) ----

    [Fact]
    public void Plays_The_Simulated_Stream_Without_Data()
    {
        using var pair = DisposePair(MountCard());
        var (host, card) = pair.Value;

        Assert.True(card.IsSimulated);
        Assert.Equal("true", host.FindBySlot("arc-live-visitors")!.GetAttribute("data-simulated"));
        Assert.Equal(128, card.DisplayedCount);
        Assert.Equal(128, card.CountEngine.Value);
        Assert.Equal("128 people on the site now", host.FindBySlot("arc-live-visitors-count")!.GetAttribute("aria-label"));
        Assert.Equal("people on the site now", card.CountEngine.PeopleText);
        Assert.Equal(4, card.PagesEngine.Keys.Count);
        Assert.Equal(4, card.EventsEngine.Keys.Count);
        Assert.NotEmpty(card.MapEngine.PingIds);
        Assert.Equal("Live", card.DisplayedStatus);
        Assert.Contains("Showing a simulated stream of visitors", card.AnnouncementHistory);
        Assert.Equal("Live visitors", host.FindBySlot("arc-live-visitors")!.GetAttribute("aria-label"));
        Assert.True(card.IsClockActive);
        Assert.True(card.HeaderEngine.IsPulsing);

        string beforeTopEvent = card.EventsEngine.Keys[0];
        card.Advance(6.0);
        host.Frame();
        Assert.True(card.Simulation!.Time >= 6.0);
        Assert.NotEqual(beforeTopEvent, card.EventsEngine.Keys[0]);
        Assert.True(card.MapEngine.PingIds.Count > 5);

        // Reconnecting holds simulation while preserving data.
        card.Connection = LiveVisitorsConnection.Reconnecting;
        host.Frame();
        double held = card.Simulation.Time;
        card.Advance(3.0);
        Assert.Equal(held, card.Simulation.Time);

        card.Connection = LiveVisitorsConnection.Live;
        host.Frame();
        card.Advance(1.0);
        Assert.True(card.Simulation.Time > held);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void Shows_The_App_Data_Sorted_With_Bars_And_Sentences()
    {
        using var pair = DisposePair(MountCard(UseData));
        var (host, card) = pair.Value;

        Assert.False(card.IsSimulated);
        Assert.Equal(70, card.CountEngine.Value);
        Assert.Equal("70 people on the site now", host.FindBySlot("arc-live-visitors-count")!.GetAttribute("aria-label"));
        Assert.Equal(["/pricing", "/", "/docs", "/changelog"], card.PagesEngine.Keys);

        var topPage = card.PagesEngine.SlotOf("/pricing")!;
        Assert.Equal("/pricing", topPage.Path);
        Assert.Equal("30", topPage.CountText);
        Assert.InRange(Math.Abs(topPage.BarFraction - 1.0), 0, 0.001);
        Assert.InRange(Math.Abs(card.PagesEngine.BarFractionOf("/") - 18.0 / 30.0), 0, 0.001);

        Assert.Equal(["e1", "e2"], card.EventsEngine.Keys);
        var topEvent = card.EventsEngine.SlotOf("e1")!;
        Assert.Equal("Signed up", topEvent.Label);
        Assert.Equal("Berlin", topEvent.City);
        Assert.Equal("DE", topEvent.Code);
        Assert.Equal("12s", topEvent.TimeText);
        Assert.Equal("Signed up, Berlin, Germany, 12 seconds ago", topEvent.AccessibleSentence);
        Assert.Equal("3m", card.EventsEngine.TimeTextOf("e2"));

        Assert.Equal(["a", "b"], card.MapEngine.PingIds);

        card.MaxPages = 2;
        host.Frame();
        Assert.Equal(["/pricing", "/"], card.PagesEngine.Keys);

        card.Count = 1;
        host.Frame();
        Assert.Equal("person on the site now", card.CountEngine.PeopleText);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void New_Snapshots_Reorder_The_Rows_And_Update_In_Place()
    {
        using var pair = DisposePair(MountCard(UseData));
        var (host, card) = pair.Value;

        var pricingSlot = card.PagesEngine.SlotOf("/pricing");
        card.Pages = [new("/docs", 40), new("/pricing", 30), new("/", 18), new("/changelog", 7)];
        host.Frame();

        Assert.Equal(["/docs", "/pricing", "/", "/changelog"], card.PagesEngine.Keys);
        Assert.Same(pricingSlot, card.PagesEngine.SlotOf("/pricing"));
        Assert.Equal(32.0, card.PagesEngine.OffsetOf("/pricing"));
        Assert.Equal(0.0, card.PagesEngine.OffsetOf("/docs"));

        card.Events = [new LiveVisitorsEvent("e3", "Upgraded to Team", "Tokyo", "JP", s_now), .. card.Events!];
        host.Frame();
        Assert.Equal(["e3", "e1", "e2"], card.EventsEngine.Keys);
        Assert.Equal("now", card.EventsEngine.TimeTextOf("e3"));
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void Full_Motion_Slides_Rows_And_Fades_The_Leaving_One()
    {
        using var pair = DisposePair(MountCard(UseData, level: ArcMotionLevel.Full));
        var (host, card) = pair.Value;

        card.MaxEvents = 2;
        host.Frame();

        card.Events = [new LiveVisitorsEvent("e3", "Signed up", "Paris", "FR", s_now), .. card.Events!];
        Assert.Equal(["e3", "e1"], card.EventsEngine.Keys);
        Assert.Equal(["e2"], card.EventsEngine.LeavingKeys);
        Assert.True(card.EventsEngine.OpacityOf("e3") < 1.0);
        Assert.Equal(0.0, card.EventsEngine.OffsetOf("e3"));

        // Advance until spring & fade settle
        for (int f = 0; f < 40; f++)
        {
            host.AdvanceClock(16);
        }

        Assert.Empty(card.EventsEngine.LeavingKeys);
        Assert.InRange(Math.Abs(card.EventsEngine.OpacityOf("e3") - 1.0), 0, 0.001);
        Assert.InRange(Math.Abs(card.EventsEngine.OffsetOf("e1") - 32.0), 0, 0.5);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void Count_Rolls_Each_Digit_In_280ms_On_Css_EaseOut()
    {
        using var pair = DisposePair(MountCard(c => c.Count = 70, level: ArcMotionLevel.Full));
        var (host, card) = pair.Value;

        card.Count = 72;
        Assert.Equal(2.0, card.CountEngine.WheelTargets[^1]);

        const double dt = 1.0 / 60.0;
        for (int n = 1; n <= 16; n++)
        {
            card.CountEngine.Step(dt, ArcMotionLevel.Full);
            double expected = 2.0 * LiveVisitorsTokens.CssEaseOut((n * dt) / LiveVisitorsCountEngine.CountRollDuration);
            Assert.InRange(Math.Abs(card.CountEngine.WheelPositions[^1] - expected), 0, 1e-3);
        }

        card.CountEngine.Step(dt, ArcMotionLevel.Full);
        Assert.Equal(card.CountEngine.WheelTargets, card.CountEngine.WheelPositions);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void Pause_Button_Holds_The_Snapshot_And_Fires_Events()
    {
        using var pair = DisposePair(MountCard(UseData));
        var (host, card) = pair.Value;

        var raised = new List<bool>();
        var callbacks = new List<bool>();
        card.PausedChanged += (_, e) => raised.Add(e.IsPaused);
        card.OnPausedChanged = p => callbacks.Add(p);

        var pauseBtn = host.FindBySlot("arc-live-visitors-pause")!;
        Assert.Equal("Pause live updates", pauseBtn.GetAttribute("aria-label"));
        Assert.Equal("false", pauseBtn.GetAttribute("aria-pressed"));

        host.Click(pauseBtn);

        Assert.True(card.IsPaused);
        Assert.Equal([true], raised);
        Assert.Equal([true], callbacks);
        Assert.Equal("Paused", card.DisplayedStatus);
        Assert.Equal("true", host.FindBySlot("arc-live-visitors")!.GetAttribute("data-paused"));
        Assert.Equal("Resume live updates", host.FindBySlot("arc-live-visitors-pause")!.GetAttribute("aria-label"));
        Assert.Equal("Live updates paused", card.LastAnnouncement);
        Assert.False(card.HeaderEngine.IsPulsing);
        Assert.False(card.IsClockActive);

        // Snapshot is held while paused.
        card.Count = 99;
        card.Pages = [new("/new", 99)];
        host.Frame();
        Assert.Equal(70, card.CountEngine.Value);
        Assert.Equal("/pricing", card.PagesEngine.Keys[0]);

        // Resume catches up immediately.
        host.Click(host.FindBySlot("arc-live-visitors-pause")!);
        Assert.False(card.IsPaused);
        Assert.Equal([true, false], raised);
        Assert.Equal(99, card.CountEngine.Value);
        Assert.Equal(["/new"], card.PagesEngine.Keys);
        Assert.Equal("Live updates resumed", card.LastAnnouncement);

        // Setting IsPaused programmatically does NOT fire user PausedChanged event.
        card.IsPaused = true;
        host.Frame();
        Assert.Equal("true", host.FindBySlot("arc-live-visitors-pause")!.GetAttribute("aria-pressed"));
        Assert.Equal(2, raised.Count);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void Pause_Button_Can_Be_Hidden()
    {
        using var pair = DisposePair(MountCard(c =>
        {
            UseData(c);
            c.IsPauseVisible = false;
        }));
        var (host, _) = pair.Value;

        Assert.Null(host.FindBySlot("arc-live-visitors-pause"));
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void Connecting_Shows_Placeholders_Reconnecting_And_Offline_Keep_Data()
    {
        using var pair = DisposePair(MountCard(c =>
        {
            UseData(c);
            c.Connection = LiveVisitorsConnection.Connecting;
        }));
        var (host, card) = pair.Value;

        Assert.Equal("Connecting", card.DisplayedStatus);
        Assert.True(card.CountEngine.IsPlaceholder);
        Assert.True(card.PagesEngine.IsPlaceholder);
        Assert.True(card.EventsEngine.IsPlaceholder);
        Assert.Empty(card.MapEngine.PingIds);
        Assert.False(card.HeaderEngine.IsPulsing);

        card.Connection = LiveVisitorsConnection.Live;
        host.Frame();
        Assert.Equal("Live", card.DisplayedStatus);
        Assert.False(card.CountEngine.IsPlaceholder);
        Assert.False(card.PagesEngine.IsPlaceholder);
        Assert.Equal(2, card.MapEngine.PingIds.Count);

        card.Connection = LiveVisitorsConnection.Reconnecting;
        host.Frame();
        Assert.Equal("Reconnecting", card.DisplayedStatus);
        Assert.False(card.HeaderEngine.IsPulsing);
        Assert.Equal(4, card.PagesEngine.Keys.Count);
        Assert.Equal(70, card.CountEngine.Value);

        // Paused overrides Reconnecting dot color (TextMuted instead of Warning).
        var tokens = ArcThemeManager.PeekTokens();
        var reconnectingColor = LiveVisitorsTokens.ResolveStatusColor(tokens, card.Connection, card.IsPaused, card.IsEmpty);
        Assert.Equal(tokens.Warning, reconnectingColor);

        card.IsPaused = true;
        host.Frame();
        Assert.Equal("Paused", card.DisplayedStatus);
        var pausedColor = LiveVisitorsTokens.ResolveStatusColor(tokens, card.Connection, card.IsPaused, card.IsEmpty);
        Assert.Equal(tokens.TextMuted, pausedColor);

        // Offline retains data and shows Danger dot when unpaused.
        card.IsPaused = false;
        card.Connection = LiveVisitorsConnection.Offline;
        host.Frame();
        Assert.Equal("Offline", card.DisplayedStatus);
        Assert.Equal(tokens.Danger, LiveVisitorsTokens.ResolveStatusColor(tokens, card.Connection, card.IsPaused, card.IsEmpty));
        Assert.Equal(70, card.CountEngine.Value);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void Map_Pings_In_Fades_Out_And_Labels_The_Newest_Conversion()
    {
        using var pair = DisposePair(MountCard(UseData, level: ArcMotionLevel.Full));
        var (host, card) = pair.Value;

        Assert.Null(card.MapEngine.LabelText);

        card.Visitors = [new LiveVisitorsPing("b", 40.7, -74.0), new LiveVisitorsPing("c", 35.7, 139.7)];
        card.Events = [new LiveVisitorsEvent("e9", "Signed up", "Tokyo", "JP", s_now) { Latitude = 35.7, Longitude = 139.7 }];
        host.Frame();

        Assert.Contains("c", card.MapEngine.PingIds);
        Assert.Equal(["a"], card.MapEngine.LeavingIds);
        Assert.Equal("Tokyo", card.MapEngine.LabelText);

        card.MapEngine.Step(LiveVisitorsMapEngine.ExitDuration + 0.05);
        Assert.Equal(["b", "c"], card.MapEngine.PingIds);
        Assert.Equal("Tokyo", card.MapEngine.LabelText);

        card.MapEngine.Step(LiveVisitorsMapEngine.LabelDuration);
        Assert.Null(card.MapEngine.LabelText);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void Pushed_Arrivals_And_Conversions_Join_Data_And_Expire()
    {
        using var pair = DisposePair(MountCard(UseData));
        var (host, card) = pair.Value;

        card.PushVisitor(48.86, 2.35);
        host.Frame();
        Assert.Equal(3, card.MapEngine.PingIds.Count);

        card.PushEvent(new LiveVisitorsEvent("p1", "Signed up", "Paris", "FR", s_now) { Latitude = 48.86, Longitude = 2.35 });
        host.Frame();
        Assert.Equal("p1", card.EventsEngine.Keys[0]);
        Assert.Contains("p1", card.MapEngine.PingIds);
        Assert.Equal("Paris", card.MapEngine.LabelText);

        card.Advance(LiveVisitors.PushedVisitorLifetime + 0.5);
        host.Frame();
        Assert.Equal(["a", "b"], card.MapEngine.PingIds);
        Assert.Equal("p1", card.EventsEngine.Keys[0]);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void Ticker_Times_Age_Once_A_Second()
    {
        var now = s_now;
        using var pair = DisposePair(MountCard(c =>
        {
            UseData(c);
            c.Now = () => now;
        }));
        var (host, card) = pair.Value;

        Assert.Equal("12s", card.EventsEngine.TimeTextOf("e1"));
        now = now.AddSeconds(50);
        card.Advance(1.1);
        Assert.Equal("1m", card.EventsEngine.TimeTextOf("e1"));
        Assert.Equal("Signed up, Berlin, Germany, 1 minute ago", card.EventsEngine.SentenceOf("e1"));
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void Lists_Stack_Below_520px_And_Expand_Above()
    {
        using var pair = DisposePair(MountCard(UseData, width: 460f));
        var (host, card) = pair.Value;

        Assert.True(card.IsNarrow);
        Assert.Equal("true", host.FindBySlot("arc-live-visitors")!.GetAttribute("data-narrow"));

        host.Layout(900f, 720f);
        Assert.False(card.IsNarrow);
        Assert.Equal("false", host.FindBySlot("arc-live-visitors")!.GetAttribute("data-narrow"));
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void Labels_Reword_Everything()
    {
        using var pair = DisposePair(MountCard(c =>
        {
            UseData(c);
            c.Labels = new LiveVisitorsLabels
            {
                Title = "Im Moment",
                Live = "Live dabei",
                People = _ => "Personen in der App",
                Pause = "Anhalten",
            };
        }));
        var (host, card) = pair.Value;

        Assert.Equal("Im Moment", host.FindBySlot("arc-live-visitors")!.GetAttribute("aria-label"));
        Assert.Equal("Live dabei", card.DisplayedStatus);
        Assert.Equal("Personen in der App", card.CountEngine.PeopleText);
        Assert.Equal("Anhalten", host.FindBySlot("arc-live-visitors-pause")!.GetAttribute("aria-label"));
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void Without_Data_Or_Simulation_Holds_Placeholders_And_Says_No_Data()
    {
        using var pair = DisposePair(MountCard(c => c.Simulation = null));
        var (host, card) = pair.Value;

        Assert.False(card.IsSimulated);
        Assert.True(card.IsEmpty);
        Assert.Equal("true", host.FindBySlot("arc-live-visitors")!.GetAttribute("data-empty"));
        Assert.Equal("No data", card.DisplayedStatus);
        Assert.False(card.HeaderEngine.IsPulsing);
        Assert.False(card.IsClockActive);
        Assert.False(card.IsLoopActive);
        Assert.True(card.PagesEngine.IsPlaceholder);
        Assert.True(card.EventsEngine.IsPlaceholder);
        Assert.Empty(card.MapEngine.PingIds);
        Assert.Equal("No data", host.FindBySlot("arc-live-visitors-count")!.GetAttribute("aria-label"));
        Assert.DoesNotContain("Showing a simulated stream of visitors", card.AnnouncementHistory);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void App_Data_Wins_Over_Simulation_And_Clearing_Stops_It()
    {
        using var pair = DisposePair(MountCard());
        var (host, card) = pair.Value;

        Assert.True(card.IsSimulated);
        card.Advance(2.0);
        Assert.True(card.Simulation!.Time > 0);

        card.Simulation = null;
        host.Frame();
        Assert.True(card.IsEmpty);
        Assert.False(card.IsClockActive);
        Assert.Equal("No data", card.DisplayedStatus);
        Assert.True(card.PagesEngine.IsPlaceholder);

        var sim = SampleSim();
        card.Simulation = sim;
        UseData(card);
        host.Frame();
        Assert.False(card.IsSimulated);
        Assert.Equal(70, card.DisplayedCount);
        Assert.Equal(["/pricing", "/", "/docs", "/changelog"], card.PagesEngine.Keys);
        card.Advance(3.0);
        Assert.Equal(0.0, sim.Time);
        Assert.Empty(host.Diagnostics);
    }

    // ---- 3. 100% Backward compatibility tests ----

    [Fact]
    public void BackwardCompatibility_LegacyApiAndSlots_WorkCleanly()
    {
        var pg = new LiveVisitorsPage("/docs/components", 54);
        var pg2 = pg with { Visitors = 60 };
        var (path, visitors) = pg2;
        Assert.Equal("/docs/components", path);
        Assert.Equal(60, visitors);

        var legacyPing = new LiveVisitorsPing("p1", "Tokyo", 35.68, 139.69, LiveVisitorsPingKind.Upgrade, 0.25f);
        Assert.Equal(35.68, legacyPing.Lat);
        Assert.Equal(35.68, legacyPing.Latitude);
        Assert.Equal(139.69, legacyPing.Lon);
        Assert.Equal(139.69, legacyPing.Longitude);
        Assert.Equal("Tokyo", legacyPing.City);

        var legacyEvent = new LiveVisitorsEvent("ev-1", "Pro upgrade", "UK", "4s ago", LiveVisitorsPingKind.Upgrade);

        using var host = new SpecialTestHost(width: 800f, height: 720f);
        bool? pausedCallback = null;
        LiveVisitors? card = null;
        host.Mount(new LiveVisitors
        {
            Count = 148,
            Pages = [pg2],
            Visitors = [legacyPing],
            Events = [legacyEvent],
            Connection = LiveVisitorsConnection.Connected,
            IsPaused = false,
            IsPauseVisible = true,
            AutoPlay = false,
            OnPausedChanged = p => pausedCallback = p,
            OnReady = c => card = c,
        });

        Assert.NotNull(host.FindBySlot("arc-live-visitors"));
        Assert.NotNull(host.FindBySlot("arc-live-visitors-map"));
        var pauseEl = host.FindBySlot("arc-live-visitors-pause");
        Assert.NotNull(pauseEl);
        Assert.Equal("4s ago", card!.EventsEngine.TimeTextOf("ev-1"));

        host.Click(pauseEl!);
        Assert.True(pausedCallback);
        Assert.Empty(host.Diagnostics);
    }

    [Theory]
    [InlineData(599, false, 504)]
    [InlineData(372, true, 590)]
    public void Analytics_Uses_Responsive_Map_Rolling_Page_Totals_And_A_Pausable_Ticker(int width, bool narrow, int expectedHeight)
    {
        using var host = new SpecialTestHost(width: width, height: 760);
        ArcThemeManager.Apply(ArcThemeState.Default with { MotionLevel = ArcMotionLevel.Full });
        var dashboard = LiveVisitors.CreateAnalytics(18);
        host.Mount(dashboard);
        host.Frame();
        Assert.Equal(narrow, dashboard.IsNarrow);
        var bounds = host.FindBySlot("arc-live-visitors")!.GetBoundingClientRect();
        Assert.InRange(bounds.Height, expectedHeight - 1f, expectedHeight + 1f);
        var map = host.FindBySlot("arc-live-visitors-map")!.GetBoundingClientRect();
        Assert.InRange(map.Height, map.Width * .36f - 1f, map.Width * .36f + 1f);
        Assert.Equal("people online", dashboard.CountEngine.PeopleText);
        Assert.Equal(["/pricing", "/docs/quickstart", "/", "/changelog"], dashboard.PagesEngine.Keys);
        Assert.Equal(["berlin", "sf", "tokyo", "london"], dashboard.EventsEngine.Keys);
        Assert.Equal("17s", dashboard.EventsEngine.TimeTextOf("sf"));
        Assert.Equal(36, dashboard.EventsEngine.OffsetOf("sf"));
        Assert.Equal(31, dashboard.PagesEngine.SlotOf("/pricing")!.Counter!.Value);

        int builds = dashboard.BuildCount;
        for (int i = 0; i < 100; i++) host.AdvanceClock(16);
        Assert.NotNull(dashboard.MapEngine.LabelText);
        Assert.Equal("berlin", dashboard.EventsEngine.Keys[1]);
        Assert.Equal("18s", dashboard.EventsEngine.TimeTextOf("sf"));
        Assert.Contains("Germany", host.FindBySlot("arc-live-visitors-events")!.GetAttribute("aria-label"));
        Assert.Equal(builds, dashboard.BuildCount);
        using var frame = host.RenderBitmap(Color.White);
        Assert.True(SpecialTestHost.CountNonColorPixels(frame, Color.White) > 500);
        host.Click(host.FindBySlot("arc-live-visitors-pause")!);
        double time = dashboard.Simulation!.Time;
        for (int i = 0; i < 180; i++) host.AdvanceClock(16);
        Assert.Equal(time, dashboard.Simulation.Time);
        Assert.False(dashboard.IsLoopActive);
        host.Click(host.FindBySlot("arc-live-visitors-pause")!);
        for (int i = 0; i < 160; i++) host.AdvanceClock(16);
        Assert.True(dashboard.Simulation.Time > time + 2.4);
        Assert.Equal("berlin", dashboard.EventsEngine.Keys[2]);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void Analytics_Reduced_Motion_Updates_Without_Rolling_Or_Sliding()
    {
        using var host = new SpecialTestHost(width: 600, height: 700);
        ArcThemeManager.Apply(ArcThemeState.Default with { MotionLevel = ArcMotionLevel.Reduced });
        var card = LiveVisitors.CreateAnalytics(4);
        host.Mount(card);
        card.Advance(1.55);
        Assert.Equal(36, card.EventsEngine.OffsetOf("berlin"));
        Assert.False(card.CountEngine.IsAnimating);
        foreach (string key in card.PagesEngine.Keys) Assert.False(card.PagesEngine.SlotOf(key)!.Counter!.IsAnimating);
        card.AutoPlay = false;
        var time = card.Simulation!.Time;
        card.Advance(3.1);
        Assert.Equal(time, card.Simulation.Time);
    }

    // ---- 4. Extreme performance & zero-rebuild verification ----

    [Fact]
    public void ExtremePerformance_ZeroPerFrameDomRebuilds_And_CachedLandDisplayList()
    {
        using var pair = DisposePair(MountCard(level: ArcMotionLevel.Full));
        var (host, card) = pair.Value;

        // Initial rasterization bakes the static world-map dot matrix into a DisplayList once.
        using (var firstBmp = host.RenderBitmap(Color.White))
        {
            Assert.True(SpecialTestHost.CountNonColorPixels(firstBmp, Color.White) > 500);
        }

        int buildsBefore = card.BuildCount;
        int landBakesBefore = card.MapEngine.LandCacheBuildCount;
        Assert.Equal(1, landBakesBefore);

        // Drive 180 live streaming frames (~2.88 s: multiple arrivals, count drifts, page reorders, conversion pill, pulsing status dot).
        for (int frame = 0; frame < 180; frame++)
        {
            host.AdvanceClock(16);
            if (frame % 30 == 0)
            {
                using var frameBmp = host.RenderBitmap(Color.White);
                Assert.True(SpecialTestHost.CountNonColorPixels(frameBmp, Color.White) > 500);
            }
        }

        // Strict zero per-frame DOM rebuilds AND static land dot matrix DisplayList never rebuilt across 180 frames!
        Assert.Equal(buildsBefore, card.BuildCount);
        Assert.Equal(landBakesBefore, card.MapEngine.LandCacheBuildCount);

        // Theme switch (Light -> Dark) invalidates land color -> exactly 1 rebuild of the land DisplayList.
        ArcThemeManager.Apply(ArcThemeState.Default with { Appearance = ArcAppearance.Dark, MotionLevel = ArcMotionLevel.Full });
        host.Frame();
        using (var darkBmp = host.RenderBitmap(Color.Black))
        {
            Assert.True(SpecialTestHost.CountNonColorPixels(darkBmp, Color.Black) > 500);
        }
        Assert.Equal(landBakesBefore + 1, card.MapEngine.LandCacheBuildCount);

        // Resize invalidates map geometry -> exactly 1 rebuild of the land DisplayList.
        host.Layout(560f, 720f);
        using (var resizedBmp = host.RenderBitmap(Color.Black))
        {
            Assert.True(SpecialTestHost.CountNonColorPixels(resizedBmp, Color.Black) > 500);
        }
        Assert.Equal(landBakesBefore + 2, card.MapEngine.LandCacheBuildCount);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void ExtremePerformance_ZeroIdleTimers_WhenPaused_Off_Empty_Or_Unmounted()
    {
        // 1. Paused -> after brief 160ms status crossfade settles, timer stops completely.
        using (var pair = DisposePair(MountCard(level: ArcMotionLevel.Full)))
        {
            var (host, card) = pair.Value;
            Assert.True(card.IsLoopActive);

            card.IsPaused = true;
            host.Frame();
            for (int i = 0; i < 65; i++)
            {
                host.AdvanceClock(16);
            }
            Assert.False(card.IsLoopActive);
            Assert.Empty(host.Diagnostics);
        }

        // 2. Off motion with static app data (no live timestamps) -> zero idle timers immediately.
        using (var pair = DisposePair(MountCard(c =>
        {
            c.Count = 42;
            c.Pages = [new("/pricing", 42)];
            c.Visitors = [new("p1", 52.5, 13.4)];
            c.Events = [new("e1", "Signed up", "DE", "just now", LiveVisitorsPingKind.Signup)];
        }, level: ArcMotionLevel.Off)))
        {
            var (host, card) = pair.Value;
            Assert.False(card.IsLoopActive);
            Assert.Empty(host.Diagnostics);
        }

        // 3. Empty (Simulation = null) -> zero idle timers.
        using (var pair = DisposePair(MountCard(c => c.Simulation = null, level: ArcMotionLevel.Full)))
        {
            var (host, card) = pair.Value;
            Assert.False(card.IsLoopActive);
            Assert.Empty(host.Diagnostics);
        }

        // 4. Unmount stops active loop cleanly.
        using (var pair = DisposePair(MountCard(level: ArcMotionLevel.Full)))
        {
            var (host, card) = pair.Value;
            Assert.True(card.IsLoopActive);
            host.Mount(new Div());
            Assert.False(card.IsLoopActive);
            Assert.Empty(host.Diagnostics);
        }
    }

    // ---- 5. Light & Dark OKLCH rendering + hover interaction ----

    [Fact]
    public void Light_And_Dark_Oklch_Rendering_And_Hover_ZeroDomRebuilds()
    {
        using var pair = DisposePair(MountCard(UseData, level: ArcMotionLevel.Full, appearance: ArcAppearance.Light));
        var (host, card) = pair.Value;

        using var lightBmp = host.RenderBitmap(Color.White);
        int lightPixels = SpecialTestHost.CountNonColorPixels(lightBmp, Color.White);
        Assert.True(lightPixels > 800, $"Expected rich Light-theme rendering, got {lightPixels} pixels.");

        int buildsBeforeHover = card.BuildCount;
        var pagesEl = host.FindBySlot("arc-live-visitors-pages")!;
        var eventsEl = host.FindBySlot("arc-live-visitors-events")!;
        var mapEl = host.FindBySlot("arc-live-visitors-map")!;

        host.MoveTo(pagesEl.GetBoundingClientRect().TopLeft + new Point(24f, 16f));
        Assert.Equal("/pricing", card.PagesEngine.HoveredKey);

        host.MoveTo(eventsEl.GetBoundingClientRect().TopLeft + new Point(24f, 16f));
        Assert.Equal("e1", card.EventsEngine.HoveredKey);

        host.MoveTo(mapEl.GetBoundingClientRect().Center);
        Assert.Equal(buildsBeforeHover, card.BuildCount);

        // Dark theme OKLab land color differs from Light theme land color and renders cleanly.
        var lightLand = LiveVisitorsTokens.ResolveLandColor(ArcThemeManager.PeekTokens());
        ArcThemeManager.Apply(ArcThemeState.Default with { Appearance = ArcAppearance.Dark, MotionLevel = ArcMotionLevel.Full });
        host.Frame();
        var darkLand = LiveVisitorsTokens.ResolveLandColor(ArcThemeManager.PeekTokens());
        Assert.NotEqual(lightLand, darkLand);

        using var darkBmp = host.RenderBitmap(Color.Black);
        int darkPixels = SpecialTestHost.CountNonColorPixels(darkBmp, Color.Black);
        Assert.True(darkPixels > 800, $"Expected rich Dark-theme rendering, got {darkPixels} pixels.");
        Assert.Empty(host.Diagnostics);
    }

    private static PairScope DisposePair((SpecialTestHost Host, LiveVisitors Card) value) => new(value);

    private readonly struct PairScope((SpecialTestHost Host, LiveVisitors Card) value) : IDisposable
    {
        public (SpecialTestHost Host, LiveVisitors Card) Value { get; } = value;
        public void Dispose() => Value.Host.Dispose();
    }
}
