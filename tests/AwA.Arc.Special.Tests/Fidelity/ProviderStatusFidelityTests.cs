using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AwA.Arc;
using AwA.Arc.Special.Ai;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Platform;
using AwAUI.UI;

namespace AwA.Arc.Special.Tests.Fidelity;

/// <summary>
/// 1:1 Fidelity and extreme performance tests for <see cref="ProviderStatus"/> against official
/// <c>TKCode.Arc.Special.Ai.ProviderStatus</c>:
/// <list type="bullet">
///   <item>Pure format rules (30/90-day window, padding, derived health, averages, counts, newest-first updates, latency/uptime/monogram).</item>
///   <item>Sample 11-step 6-provider simulation story, countdown ring drain, failing step 9 preserving results + retry, and 10 s max retry cap.</item>
///   <item>Custom <see cref="ProviderStatus.RefreshHandler"/>, cancellation of superseded checks, row reuse by id, and refresh control visibility.</item>
///   <item>Incident &amp; region drawer toggling (click, Enter/Space, <see cref="ProviderStatus.ExpandedId"/>), Status page link, and newest-first updates.</item>
///   <item>30/90-day segmented uptime bar: hover scrub, click isolation, full keyboard navigation, shared floating tooltip, and 240 ms OKLab tick recoloring.</item>
///   <item>Responsive wide (&gt;= 560 px) 7-column alignment vs narrow (&lt; 560 px) 2-line layout.</item>
///   <item>Loading skeleton, explicit <see cref="ProviderStatus.ErrorText"/>, empty state, custom labels, and 100% legacy AwA.Arc backward compatibility.</item>
///   <item>Extreme performance: 0 per-frame DOM rebuilds across 150+ animation/hover/scrub frames, zero idle timers when settled/Off/empty/unmounted, and Light/Dark software rasterization.</item>
/// </list>
/// </summary>
[Collection("SpecialTheme")]
public sealed partial class ProviderStatusFidelityTests
{
    private static readonly DateTimeOffset s_anchor = new(2026, 10, 30, 14, 30, 0, TimeSpan.Zero);

    private static (SpecialTestHost Host, ProviderStatus Card) MountCard(
        ArcMotionLevel level = ArcMotionLevel.Off,
        float hostWidth = 820f,
        float hostHeight = 960f,
        bool instantSample = true,
        Action<ProviderStatus>? setup = null)
    {
        var host = new SpecialTestHost(width: hostWidth, height: hostHeight);
        ArcThemeManager.Apply(ArcThemeState.Default with { MotionLevel = level });

        ProviderStatus? mounted = null;
        var card = new ProviderStatus
        {
            OnReady = c => mounted = c,
        };
        if (instantSample)
        {
            var sim = ProviderStatusSimulation.CreateDefault(ProviderStatusFormat.WindowDays, s_anchor);
            sim.CheckDelay = TimeSpan.Zero;
            card.Simulation = sim;
        }
        setup?.Invoke(card);

        host.Mount(new Div
        {
            Class = "w-full p-6 flex items-start justify-center bg-background",
            Children = [card],
        });
        Assert.NotNull(mounted);
        return (host, mounted!);
    }

    private static ProviderStatusItem MakeProvider(
        string id,
        ProviderStatusHealth health,
        ProviderStatusIncident? incident = null,
        double? latency = 300,
        int days = 30,
        string? region = "us-east-1")
    {
        var start = new DateOnly(2026, 10, 1);
        var list = new List<ProviderStatusDay>(days);
        for (int i = 0; i < days; i++)
        {
            list.Add(new ProviderStatusDay
            {
                Date = start.AddDays(i),
                Uptime = 100.0,
            });
        }
        return new ProviderStatusItem
        {
            Id = id,
            Name = id,
            Detail = "Atlas 3",
            Region = region,
            Health = health,
            LatencyMs = latency,
            Days = list,
            Incident = incident,
        };
    }

    // ---- 1. Pure Format Rules (1:1 TKCode.Arc ProviderStatusFormat) ----

    [Fact]
    public void Format_HealthOf_Window_Average_Counts_And_NewestOrdering_MatchOfficialRules()
    {
        Assert.Equal(ProviderStatusHealth.Outage, ProviderStatusFormat.HealthOf(new ProviderStatusDay { Uptime = 98.9 }));
        Assert.Equal(ProviderStatusHealth.Degraded, ProviderStatusFormat.HealthOf(new ProviderStatusDay { Uptime = 99.0 }));
        Assert.Equal(ProviderStatusHealth.Degraded, ProviderStatusFormat.HealthOf(new ProviderStatusDay { Uptime = 99.89 }));
        Assert.Equal(ProviderStatusHealth.Operational, ProviderStatusFormat.HealthOf(new ProviderStatusDay { Uptime = 99.9 }));
        Assert.Null(ProviderStatusFormat.HealthOf(new ProviderStatusDay { Uptime = null }));
        Assert.Null(ProviderStatusFormat.HealthOf(new ProviderStatusDay { Uptime = double.NaN }));
        Assert.Equal(ProviderStatusHealth.Outage, ProviderStatusFormat.HealthOf(new ProviderStatusDay { Uptime = 100.0, Health = ProviderStatusHealth.Outage }));

        // Window pads short & gappy history to 30 days
        var today = new DateOnly(2026, 10, 30);
        var sparse = new[]
        {
            new ProviderStatusDay { Date = today.AddDays(-2), Uptime = 99.5, Note = "Slow" },
            new ProviderStatusDay { Date = today, Uptime = 100.0 },
        };
        var window30 = ProviderStatusFormat.Window(sparse, today, 30);
        Assert.Equal(30, window30.Length);
        Assert.Equal(today.AddDays(-29), window30[0].Date);
        Assert.Equal(today, window30[29].Date);
        Assert.True(window30[0].IsEmpty);
        Assert.True(window30[28].IsEmpty);
        Assert.Equal(ProviderStatusHealth.Degraded, window30[27].Health);
        Assert.Equal(ProviderStatusHealth.Operational, window30[29].Health);

        // 90-day window
        var window90 = ProviderStatusFormat.Window(sparse, today, 90);
        Assert.Equal(90, window90.Length);
        Assert.Equal(today, window90[89].Date);
        Assert.Equal(99.75, ProviderStatusFormat.Average(window90)!.Value, precision: 4);
        Assert.Equal((1, 0), ProviderStatusFormat.Counts(window90));

        // Newest ordering (At descending, then Stage descending, then index descending)
        var t0 = s_anchor.AddMinutes(-20);
        var inc = new ProviderStatusIncident
        {
            Id = "i",
            Title = "Test",
            Updates =
            [
                new ProviderStatusUpdate { Stage = ProviderStatusStage.Investigating, At = t0, Message = "First" },
                new ProviderStatusUpdate { Stage = ProviderStatusStage.Resolved, At = t0.AddMinutes(10), Message = "Last" },
                new ProviderStatusUpdate { Stage = ProviderStatusStage.Identified, At = t0.AddMinutes(4), Message = "Middle" },
            ],
        };
        var ordered = ProviderStatusFormat.Newest(inc);
        Assert.Equal([ProviderStatusStage.Resolved, ProviderStatusStage.Identified, ProviderStatusStage.Investigating], ordered.Select(u => u.Stage).ToArray());
        Assert.True(ProviderStatusFormat.IsResolved(inc));

        // Latency, Uptime, Monogram formatting
        var labels = ProviderStatusLabels.Default;
        Assert.Equal("412 ms", ProviderStatusFormat.Latency(412.4, labels));
        Assert.Equal("1.92 s", ProviderStatusFormat.Latency(1920, labels));
        Assert.Equal("–", ProviderStatusFormat.Latency(null, labels));
        Assert.Equal("100%", ProviderStatusFormat.Uptime(100, labels));
        Assert.Equal("99.99%", ProviderStatusFormat.Uptime(99.999, labels));
        Assert.Equal("–", ProviderStatusFormat.Uptime(null, labels));
        Assert.Equal("F", ProviderStatusFormat.Monogram("Fabrikam Edge"));
        Assert.Equal("?", ProviderStatusFormat.Monogram("   "));
    }

    // ---- 2. Sample Story, Countdown & Failing Step 9 ----

    [Fact]
    public void CloudDashboard_TracksIncidentsAcrossRefreshesAndPreservesLastGoodResultsOnFailure()
    {
        var feed = ProviderStatus.CreateCloudDashboard();
        var simulation = feed.Simulation!;
        Assert.Equal(TimeSpan.FromMilliseconds(650), simulation.CheckDelay);
        simulation.CheckDelay = TimeSpan.Zero;
        var (host, card) = MountCard(hostWidth: 647f, setup: c =>
        {
            c.Simulation = simulation;
            c.ExpandedId = feed.ExpandedId;
            c.Labels = feed.Labels;
        });
        using (host)
        {
            Assert.Equal("Refresh in 8s", card.CountdownText);
            Assert.Equal("99.81%", card.Labels.Percent(ProviderStatusFormat.Average(card.WindowOf("mistral")!)!.Value));
            Assert.Equal("99.98%", card.Labels.Percent(ProviderStatusFormat.Average(card.WindowOf("xai")!)!.Value));
            Assert.Equal("GPT-6.1 Sol, GPT-6 Luna", card.HeadEngineOf("openai")!.DetailText);
            Assert.Equal("1 outage · 1 degraded · 4 operational", card.SummaryKey);
            Assert.True(card.IncidentEngineOf("openai")!.IsExpanded);
            for (int i = 1; i <= 12; i++)
            {
                var previous = card.EffectiveProviders;
                _ = card.CheckNow();
                host.Frame();
                Assert.Equal(i, simulation.Check);
                foreach (var header in host.FindAllBySlot("arc-provider-status-row"))
                {
                    string id = header.GetAttribute("data-provider-id")!;
                    Assert.Equal(card.ItemOf(id)!.Incident is not null, header.IsTabStop);
                }
                Assert.Equal(i == 6, card.DisplayedError is not null);
                switch (i)
                {
                    case 2:
                        Assert.Equal("2 degraded · 4 operational", card.SummaryKey);
                        Assert.Equal(3, card.ItemOf("openai")!.Incident!.Updates.Count);
                        break;
                    case 4:
                        Assert.Equal("All systems operational", card.SummaryKey);
                        Assert.Equal("google", card.ExpandedId);
                        break;
                    case 5:
                        Assert.Equal("mistral", card.ExpandedId);
                        Assert.True(card.IncidentEngineOf("mistral")!.IsExpanded);
                        break;
                    case 6:
                        Assert.Same(previous, card.EffectiveProviders);
                        Assert.Equal("Retry in 8s", card.CountdownText);
                        break;
                    case 10:
                        Assert.Equal("All systems operational", card.SummaryKey);
                        Assert.Equal(ProviderStatusHealth.Degraded, card.WindowOf("mistral")![^1].Health);
                        break;
                    case 11:
                        Assert.Null(card.ExpandedId);
                        break;
                    case 12:
                        Assert.Equal("openai", card.ExpandedId);
                        break;
                }
            }
        }
    }

    [Fact]
    public void CloudDashboard_DayDetailsAndKeyboardSelectionUseTheDisplayedProvider()
    {
        var feed = ProviderStatus.CreateCloudDashboard();
        var (host, card) = MountCard(hostWidth: 400f, setup: c =>
        {
            c.Simulation = feed.Simulation;
            c.ExpandedId = feed.ExpandedId;
            c.Labels = feed.Labels;
        });
        using (host)
        {
            var bars = host.FindAllBySlot("arc-provider-status-uptime");
            bars[1].Focus();
            host.Frame();
            Assert.Equal("96.94%", card.TooltipUptimeText);
            Assert.Equal("Elevated error rates on GPT-6.1 Sol", card.TooltipNoteText);
            host.KeyDown(bars[1], PhysicalKey.Home);
            Assert.Equal("Sep 28", card.TooltipDateText);
            Assert.Equal("No incidents", card.TooltipHealthText);
            var rows = host.FindAllBySlot("arc-provider-status-row");
            host.KeyDown(rows[2], PhysicalKey.Enter);
            host.Frame();
            Assert.False(card.IncidentEngineOf("openai")!.IsExpanded);
            Assert.True(card.IncidentEngineOf("google")!.IsExpanded);
        }
    }

    [Fact]
    public void OpensOnOfficialSampleStory_AndCountdownAdvancesThroughFailingStep9AndRecovers()
    {
        var (host, card) = MountCard(ArcMotionLevel.Off);
        using (host)
        {
            Assert.True(card.UsesSample);
            Assert.Equal(6, card.EffectiveProviders.Count);
            Assert.Equal("Outage", card.HeadEngineOf("northwind")!.HealthText);
            Assert.Equal("Elevated error rates on Atlas 3 Pro", card.HeadEngineOf("northwind")!.DetailText);
            Assert.Equal("Degraded", card.HeadEngineOf("contoso")!.HealthText);
            Assert.Equal("Operational", card.HeadEngineOf("northwind-eu")!.HealthText);
            Assert.Equal("1 outage · 1 degraded · 4 operational", card.SummaryKey);
            Assert.Equal(8.0, card.CountdownLength);
            Assert.Equal("Next check in 8s", card.CountdownText);
            Assert.NotNull(host.FindBySlot("arc-provider-status-refresh"));
            Assert.NotNull(host.FindBySlot("arc-provider-status-footnote"));

            // Batch provider has 6 padded No-data days
            var batchWindow = card.WindowOf("contoso-batch")!;
            Assert.All(batchWindow.Take(6), c => Assert.True(c.IsEmpty));

            // Countdown drains linearly and updates seconds
            Assert.True(card.IsCountingDown);
            card.AdvanceCountdown(2.5);
            Assert.Equal("Next check in 6s", card.CountdownText);
            Assert.Equal(card.SecondsLeft / 8.0, card.RingValue, precision: 5);

            // Crossing 0 runs check 1: Northwind incident gets Identified update
            card.AdvanceCountdown(5.6);
            host.Frame();
            Assert.Equal(1, card.Simulation!.Check);
            Assert.False(card.IsChecking);
            Assert.Equal(2, card.ItemOf("northwind")!.Incident!.Updates.Count);
            Assert.StartsWith("Checked.", card.LastAnnouncement, StringComparison.Ordinal);

            // Advance to failing step 9: keeps last results, shows error + Retry in 8s
            for (int step = 1; step < ProviderStatusSimulation.DefaultFailingStep - 1; step++)
            {
                card.AdvanceCountdown(card.SecondsLeft + 0.05);
                host.Frame();
            }
            Assert.Equal(8, card.Simulation.Check);
            var beforeFail = card.EffectiveProviders;

            card.AdvanceCountdown(card.SecondsLeft + 0.05);
            host.Frame();
            Assert.Equal(9, card.Simulation.Check);
            Assert.Same(beforeFail, card.EffectiveProviders);
            Assert.Equal(ProviderStatusLabels.Default.RefreshFailed, card.DisplayedError);
            Assert.Equal("!" + ProviderStatusLabels.Default.RefreshFailed, card.SummaryKey);
            Assert.Equal("true", host.FindBySlot("arc-provider-status")!.GetAttribute("data-error"));
            Assert.Equal("Retry in 8s", card.CountdownText);
            Assert.Equal("Retry", host.FindBySlot("arc-provider-status-refresh")!.GetAttribute("aria-label"));

            // Step 10 recovers cleanly
            card.AdvanceCountdown(card.SecondsLeft + 0.05);
            host.Frame();
            Assert.Null(card.DisplayedError);
            Assert.Equal("Next check in 8s", card.CountdownText);
            Assert.Empty(host.Diagnostics);
        }
    }

    // ---- 3. Custom RefreshHandler, 10s Retry Cap, Cancellation, & Refresh Control Visibility ----

    [Fact]
    public void RefreshHandler_ReplacesProviders_ReusesRows_CapsRetryAt10s_AndCancelsSupersededChecks()
    {
        // 3a. RefreshHandler replaces providers & reuses existing row engine
        {
            int calls = 0;
            var (host, card) = MountCard(ArcMotionLevel.Off, instantSample: false, setup: c =>
            {
                c.Providers = [MakeProvider("a", ProviderStatusHealth.Operational), MakeProvider("b", ProviderStatusHealth.Operational)];
                c.RefreshHandler = _ =>
                {
                    calls++;
                    return Task.FromResult<IReadOnlyList<ProviderStatusItem>?>([MakeProvider("b", ProviderStatusHealth.Degraded, latency: 1920)]);
                };
            });
            using (host)
            {
                Assert.False(card.UsesSample);
                Assert.Equal(30.0, card.CountdownLength);
                Assert.Null(host.FindBySlot("arc-provider-status-footnote"));
                var rowBHead = card.HeadEngineOf("b")!;

                host.Click(host.FindBySlot("arc-provider-status-refresh")!);
                Assert.Equal(1, calls);
                Assert.Single(card.EffectiveProviders);
                Assert.Same(rowBHead, card.HeadEngineOf("b"));
                Assert.Equal("Degraded", rowBHead.HealthText);
                Assert.Equal("1.92 s", rowBHead.LatencyText);
                Assert.Equal("1 degraded", card.SummaryKey);
            }
        }

        // 3b. Retry after failure waits at most 10s even with 60s interval
        {
            var (host, card) = MountCard(ArcMotionLevel.Off, instantSample: false, setup: c =>
            {
                c.Providers = [MakeProvider("a", ProviderStatusHealth.Operational)];
                c.RefreshInterval = TimeSpan.FromSeconds(60);
                c.RefreshHandler = _ => throw new InvalidOperationException("Feeds down");
            });
            using (host)
            {
                Assert.Equal(60.0, card.CountdownLength);
                card.AdvanceCountdown(60.1);
                host.Frame();
                Assert.Equal("Feeds down", card.DisplayedError);
                Assert.Equal(10.0, card.CountdownLength);
                Assert.Single(card.EffectiveProviders);
            }
        }

        // 3c. Newer CheckNow cancels older check token
        {
            var pending = new List<TaskCompletionSource<IReadOnlyList<ProviderStatusItem>?>>();
            var tokens = new List<CancellationToken>();
            var (host, card) = MountCard(ArcMotionLevel.Off, instantSample: false, setup: c =>
            {
                c.Providers = [MakeProvider("a", ProviderStatusHealth.Operational)];
                c.RefreshHandler = ct =>
                {
                    tokens.Add(ct);
                    var tcs = new TaskCompletionSource<IReadOnlyList<ProviderStatusItem>?>();
                    ct.Register(() => tcs.TrySetCanceled(ct));
                    pending.Add(tcs);
                    return tcs.Task;
                };
            });
            using (host)
            {
                _ = card.CheckNow();
                Assert.True(card.IsChecking);
                Assert.Equal("true", host.FindBySlot("arc-provider-status")!.GetAttribute("data-checking"));

                _ = card.CheckNow();
                Assert.True(tokens[0].IsCancellationRequested);
                Assert.True(card.IsChecking);

                pending[1].SetResult([MakeProvider("a", ProviderStatusHealth.Outage)]);
                host.Frame();
                Assert.False(card.IsChecking);
                Assert.Equal("Outage", card.HeadEngineOf("a")!.HealthText);
            }
        }

        // 3d. Without handler, refresh controls hide; with null interval, button stays and countdown hides
        {
            var (host1, card1) = MountCard(ArcMotionLevel.Off, instantSample: false, setup: c =>
            {
                c.Providers = [MakeProvider("a", ProviderStatusHealth.Operational)];
            });
            using (host1)
            {
                Assert.Null(host1.FindBySlot("arc-provider-status-refresh"));
                Assert.False(card1.IsCountingDown);
                Assert.Equal("Operational", card1.SummaryKey);
            }

            var (host2, card2) = MountCard(ArcMotionLevel.Off, instantSample: false, setup: c =>
            {
                c.Providers = [MakeProvider("a", ProviderStatusHealth.Operational)];
                c.RefreshInterval = null;
                c.RefreshHandler = _ => Task.FromResult<IReadOnlyList<ProviderStatusItem>?>(null);
            });
            using (host2)
            {
                Assert.NotNull(host2.FindBySlot("arc-provider-status-refresh"));
                Assert.False(card2.IsCountingDown);
            }
        }
    }

    // ---- 4. Incident Drawer, Regions, Keyboard & Status Page Link ----

    [Fact]
    public void IncidentRow_OpensUpdatesNewestFirst_WithRegions_KeyboardToggle_AndStatusPageLink()
    {
        var expandedEvents = new List<string?>();
        var (host, card) = MountCard(ArcMotionLevel.Off, setup: c =>
        {
            c.OnExpandedChanged = id => expandedEvents.Add(id);
        });
        using (host)
        {
            var nwInc = card.IncidentEngineOf("northwind")!;
            Assert.False(nwInc.IsExpanded);

            // Click row 0 (Northwind AI) -> opens incident drawer
            var rows = host.FindAllBySlot("arc-provider-status-row");
            Assert.Equal(6, rows.Count);
            host.Click(rows[0]);
            Assert.Equal("northwind", card.ExpandedId);
            Assert.Equal(["northwind"], expandedEvents);
            Assert.True(nwInc.IsExpanded);
            Assert.Single(nwInc.Entries);
            Assert.Equal("Investigating", nwInc.Entries[0].StageText);
            Assert.EndsWith(" UTC", nwInc.Entries[0].TimeText, StringComparison.Ordinal);
            Assert.Equal(["us-east-1", "us-west-2"], nwInc.Regions.ToArray());

            // Next check adds Identified update at top and reuses previous entry
            var firstEntry = nwInc.Entries[0];
            card.AdvanceCountdown(card.SecondsLeft + 0.05);
            host.Frame();
            Assert.Equal(2, nwInc.Entries.Count);
            Assert.Equal("Identified", nwInc.Entries[0].StageText);
            Assert.Same(firstEntry, nwInc.Entries[1]);

            // Click Status page link on sample story -> announces simulated message
            var linkBtn = host.FindAllBySlot("arc-provider-status-link")[0];
            host.Click(linkBtn);
            Assert.Equal(ProviderStatusLabels.Default.Simulated, card.LastAnnouncement);

            // Keyboard Space closes row
            host.KeyDown(rows[0], PhysicalKey.Space);
            Assert.Null(card.ExpandedId);
            Assert.False(nwInc.IsExpanded);
            Assert.Equal(["northwind", null], expandedEvents);

            // Keyboard Enter opens again
            host.KeyDown(rows[0], PhysicalKey.Enter);
            Assert.Equal("northwind", card.ExpandedId);
            Assert.True(nwInc.IsExpanded);
            Assert.Empty(host.Diagnostics);
        }
    }

    [Fact]
    public void StatusPageLink_RaisesIncidentOpened_WithProviderAndIncident()
    {
        var incident = new ProviderStatusIncident
        {
            Id = "inc-1",
            Title = "Elevated errors",
            Updates = [new ProviderStatusUpdate { Stage = ProviderStatusStage.Investigating, AtText = "09:12 UTC", Message = "Investigating." }],
        };
        ProviderStatusIncidentEventArgs? received = null;

        var (host, card) = MountCard(ArcMotionLevel.Off, instantSample: false, setup: c =>
        {
            c.Providers = [MakeProvider("a", ProviderStatusHealth.Outage, incident)];
            c.ExpandedId = "a";
            c.IncidentOpened += (_, e) =>
            {
                received = e;
                e.Handled = true;
            };
        });
        using (host)
        {
            var inc = card.IncidentEngineOf("a")!;
            Assert.True(inc.IsExpanded);
            Assert.Equal("09:12 UTC", inc.Entries[0].TimeText);

            var linkBtn = host.FindBySlot("arc-provider-status-link")!;
            host.Click(linkBtn);
            Assert.NotNull(received);
            Assert.Equal("a", received!.Provider.Id);
            Assert.Same(incident, received.Incident);
            Assert.Empty(host.Diagnostics);
        }
    }

    // ---- 5. 30/90-Day Uptime Bar, Shared Tooltip, Keyboard & OKLab Recoloring ----

    [Fact]
    public void UptimeBar_KeyboardNavigation_SharedTooltip_ClickIsolation_And90DaySupport()
    {
        var (host, card) = MountCard(ArcMotionLevel.Off);
        using (host)
        {
            var bars = host.FindAllBySlot("arc-provider-status-uptime");
            Assert.Equal(6, bars.Count);

            var nwBarEl = bars[0];
            var nwBar = card.BarEngineOf("northwind")!;
            var contosoBar = card.BarEngineOf("contoso")!;

            Assert.StartsWith("Northwind AI, last 30 days: ", nwBarEl.GetAttribute("aria-label") ?? "", StringComparison.Ordinal);

            // Focus bar -> activates Today (day 29), opens shared tooltip with date, health, uptime, incidents & note
            nwBarEl.Focus();
            host.Frame();
            Assert.Equal(29, nwBar.ActiveIndex);
            Assert.True(card.IsTooltipOpen);
            Assert.Equal("Today", card.TooltipDateText);
            Assert.Equal("Outage", card.TooltipHealthText);
            Assert.Equal("98.62% uptime", card.TooltipUptimeText);
            Assert.Equal("1 incident · 42 min", card.TooltipIncidentText);
            Assert.NotNull(card.TooltipNoteText);
            Assert.StartsWith("Today: Outage, 98.62% uptime.", card.LastAnnouncement, StringComparison.Ordinal);

            // ArrowLeft, Home, clamping at 0, End, Escape, ArrowRight
            host.KeyDown(nwBarEl, PhysicalKey.ArrowLeft);
            Assert.Equal(28, nwBar.ActiveIndex);
            Assert.NotEqual("Today", card.TooltipDateText);

            host.KeyDown(nwBarEl, PhysicalKey.Home);
            Assert.Equal(0, nwBar.ActiveIndex);
            host.KeyDown(nwBarEl, PhysicalKey.ArrowLeft);
            Assert.Equal(0, nwBar.ActiveIndex);

            host.KeyDown(nwBarEl, PhysicalKey.End);
            Assert.Equal(29, nwBar.ActiveIndex);

            host.KeyDown(nwBarEl, PhysicalKey.Escape);
            Assert.Equal(-1, nwBar.ActiveIndex);
            Assert.False(card.IsTooltipOpen);

            host.KeyDown(nwBarEl, PhysicalKey.ArrowRight);
            Assert.Equal(29, nwBar.ActiveIndex);
            Assert.True(card.IsTooltipOpen);

            // Shared tooltip moves to second bar and clears first
            contosoBar.SetActive(3, fromKeyboard: false);
            Assert.Equal(-1, nwBar.ActiveIndex);
            Assert.Equal(3, contosoBar.ActiveIndex);
            Assert.True(card.IsTooltipOpen);

            // Clicking the uptime bar shows the day and NEVER opens the row incident
            Assert.Null(card.ExpandedId);
            host.Click(nwBarEl);
            Assert.Null(card.ExpandedId);
            Assert.True(nwBar.ActiveIndex >= 0);

            // Pointer mapping across bar width
            var rect = nwBarEl.GetBoundingClientRect();
            Assert.True(rect.Width > 80f);
            Assert.Equal(0, nwBar.IndexAt(0, rect.Width));
            Assert.Equal(29, nwBar.IndexAt(rect.Width - 0.5, rect.Width));
            Assert.Equal(15, nwBar.IndexAt(rect.Width * 0.5 + 0.1, rect.Width));
            Assert.Equal(rect.Width, nwBar.TickRect(29, rect.Width).Right, precision: 1);
            Assert.Empty(host.Diagnostics);
        }

        // 90-day uptime bar mode
        var (host90, card90) = MountCard(ArcMotionLevel.Off, instantSample: false, setup: c =>
        {
            c.HistoryDays = 90;
            c.Simulation = ProviderStatusSimulation.CreateDefault(90, s_anchor);
        });
        using (host90)
        {
            var bar90 = card90.BarEngineOf("northwind")!;
            Assert.Equal(90, bar90.Count);
            Assert.Equal(89, bar90.KeyboardIndex);
            var barEl = host90.FindAllBySlot("arc-provider-status-uptime")[0];
            Assert.Contains("last 90 days", barEl.GetAttribute("aria-label") ?? "", StringComparison.Ordinal);
            Assert.Empty(host90.Diagnostics);
        }
    }

    [Fact]
    public void UptimeBar_RecolorsInOklabOver240ms_AndSnapsUnderOffMotion()
    {
        var tokens = ArcThemeManager.Tokens;
        var today = new DateOnly(2026, 10, 30);
        var okDay = new[] { new ProviderStatusDay { Date = today, Uptime = 100.0 } };
        var badDay = new[] { new ProviderStatusDay { Date = today, Uptime = 97.0 } };

        var barFull = new ProviderStatusUptimeBarEngine(30);
        barFull.SetDays(ProviderStatusFormat.Window(okDay, today, 30), tokens, ArcMotionLevel.Full, isMounted: true);
        Assert.False(barFull.IsRecoloring);
        Assert.Equal(tokens.Success, barFull.ColorAt(29, tokens));

        bool started = barFull.SetDays(ProviderStatusFormat.Window(badDay, today, 30), tokens, ArcMotionLevel.Full, isMounted: true);
        Assert.True(started);
        Assert.True(barFull.IsRecoloring);

        barFull.Advance(0.12);
        var mid = barFull.ColorAt(29, tokens);
        Assert.NotEqual(tokens.Success, mid);
        Assert.NotEqual(tokens.Danger, mid);

        barFull.Advance(0.15);
        Assert.False(barFull.IsRecoloring);
        Assert.Equal(tokens.Danger, barFull.ColorAt(29, tokens));

        // Motion Off snaps immediately
        var barOff = new ProviderStatusUptimeBarEngine(30);
        barOff.SetDays(ProviderStatusFormat.Window(okDay, today, 30), tokens, ArcMotionLevel.Off, isMounted: true);
        bool startedOff = barOff.SetDays(ProviderStatusFormat.Window(badDay, today, 30), tokens, ArcMotionLevel.Off, isMounted: true);
        Assert.False(startedOff);
        Assert.False(barOff.IsRecoloring);
        Assert.Equal(tokens.Danger, barOff.ColorAt(29, tokens));
    }

    // ---- 6. Responsive Wide Alignment & Narrow Two-Line Layout ----

    [Fact]
    public void WideColumnsAlignAcrossRows_AndNarrowCardsFoldIntoTwoLinesWithZeroRebuilds()
    {
        var (host, card) = MountCard(ArcMotionLevel.Off, hostWidth: 820f);
        using (host)
        {
            Assert.False(card.IsNarrow);
            var a = card.HeadEngineOf("northwind")!.LastCells.ToArray();
            var b = card.HeadEngineOf("contoso-batch")!.LastCells.ToArray();
            var header = card.ColumnHeaderCells.ToArray();
            for (int i = 0; i < 7; i++)
            {
                Assert.Equal(a[i].X, b[i].X, precision: 1);
                Assert.Equal(a[i].Width, b[i].Width, precision: 1);
                Assert.Equal(header[i].X, a[i].X, precision: 1);
            }

            int buildsBeforeResize = card.BuildCount;
            host.Layout(400f, 960f);
            Assert.True(card.IsNarrow);
            Assert.Equal("true", host.FindBySlot("arc-provider-status")!.GetAttribute("data-narrow"));
            Assert.StartsWith("p50 ", card.HeadEngineOf("northwind")!.LatencyText, StringComparison.Ordinal);
            Assert.Equal("8s", card.CountdownText);

            var narrowCells = card.HeadEngineOf("northwind")!.LastCells;
            Assert.True(narrowCells.Bar.Y >= narrowCells.Name.Bottom - 0.5f);
            Assert.True(narrowCells.Latency.Y >= narrowCells.Name.Bottom - 0.5f);

            // Resize back to wide — zero DOM rebuilds across resize!
            host.Layout(820f, 960f);
            Assert.False(card.IsNarrow);
            Assert.Equal(buildsBeforeResize, card.BuildCount);
            Assert.Empty(host.Diagnostics);
        }
    }

    // ---- 7. Loading Skeleton, ErrorText, Empty State, & Legacy AwA.Arc Compatibility ----

    [Fact]
    public void LoadingSkeleton_ErrorText_EmptyState_AndLegacyPositionalRecords_WorkCleanly()
    {
        // Loading skeleton
        {
            var (host, card) = MountCard(ArcMotionLevel.Full, instantSample: false, setup: c =>
            {
                c.IsLoading = true;
                c.Providers = [];
            });
            using (host)
            {
                Assert.NotNull(host.FindBySlot("arc-provider-status-skeleton"));
                Assert.Equal(4, card.SkeletonRowCount);
                Assert.Equal("Loading providers", card.SummaryKey);
                Assert.True(card.IsSkeletonPulsing);
                host.AdvanceClock(240);
                using var bmp = host.RenderBitmap(Color.White);
                Assert.True(SpecialTestHost.CountNonColorPixels(bmp, Color.White) > 200);
            }
        }

        // ErrorText & clear
        {
            var (host, card) = MountCard(ArcMotionLevel.Off, instantSample: false, setup: c =>
            {
                c.Providers = [MakeProvider("a", ProviderStatusHealth.Operational)];
                c.ErrorText = "Couldn’t load providers.";
            });
            using (host)
            {
                Assert.Equal("!Couldn’t load providers.", card.SummaryKey);
                card.ErrorText = null;
                Assert.Equal("Operational", card.SummaryKey);
            }
        }

        // Empty (Simulation = null)
        {
            var (host, card) = MountCard(ArcMotionLevel.Off, instantSample: false, setup: c => c.Simulation = null);
            using (host)
            {
                Assert.Equal("No providers", card.SummaryKey);
                Assert.False(card.HasActiveTimer);
            }
        }

        // 100% Legacy AwA.Arc positional records & OnRefresh callback compatibility
        {
            int legacyRefreshes = 0;
            string? legacyExpanded = null;
            var legacyDays = Enumerable.Range(0, 30)
                .Select(i => new ProviderStatusDay($"Day {i + 1}", i == 14 ? 98.4 : 100.0, i == 14 ? ProviderStatusHealth.Outage : ProviderStatusHealth.Operational))
                .ToList();
            var legacyUpdate = new ProviderStatusUpdate(ProviderStatusStage.Monitoring, "14:22 UTC", "Traffic shifted.");
            var legacyIncident = new ProviderStatusIncident("inc-legacy", "Streaming latency", [legacyUpdate]);
            var legacyItem = new ProviderStatusItem("openai", "OpenAI", "GPT-4.1", ProviderStatusHealth.Degraded, 1420, legacyDays, legacyIncident);

            var (host, card) = MountCard(ArcMotionLevel.Off, instantSample: false, setup: c =>
            {
                c.Title = "AI Provider Status";
                c.Providers = [legacyItem];
                c.ExpandedId = "openai";
                c.OnRefresh = () => legacyRefreshes++;
                c.OnExpandedChanged = id => legacyExpanded = id;
            });
            using (host)
            {
                Assert.True(card.IncidentEngineOf("openai")!.IsExpanded);
                host.Click(host.FindBySlot("arc-provider-status-refresh")!);
                Assert.Equal(1, legacyRefreshes);
                host.AdvanceClock(600);
                Assert.False(card.IsChecking);

                host.Click(host.FindAllBySlot("arc-provider-status-row")[0]);
                Assert.Null(legacyExpanded);
                Assert.Empty(host.Diagnostics);
            }
        }
    }

    // ---- 8. EXTREME PERFORMANCE: 0 Per-Frame DOM Rebuilds, Zero Idle Timers, Light & Dark Rendering ----

    [Fact]
    public void ExtremePerf_ZeroDomRebuildsAcross150FramesOfAnimationHoverAndRefresh_AndZeroIdleTimers()
    {
        var (host, card) = MountCard(ArcMotionLevel.Full, instantSample: false, setup: c =>
        {
            var sim = ProviderStatusSimulation.CreateDefault(30, s_anchor);
            sim.CheckDelay = TimeSpan.FromMilliseconds(300);
            c.Simulation = sim;
        });
        using (host)
        {
            int initialBuilds = card.BuildCount;
            Assert.True(initialBuilds >= 1);

            var barEl = host.FindAllBySlot("arc-provider-status-uptime")[0];
            var barRect = barEl.GetBoundingClientRect();
            var rowEl = host.FindAllBySlot("arc-provider-status-row")[0];

            // 1. Click row to open spring-animated incident drawer -> 0 DOM rebuilds!
            host.Click(rowEl);
            Assert.Equal(initialBuilds, card.BuildCount);

            // 2. Drive 150 frames (beacon pulse + countdown ring + spring expand + hover scrubbing across all 30 ticks + live check spinner/shimmer + tick recolor)
            for (int f = 0; f < 150; f++)
            {
                if (f == 25)
                {
                    // Trigger a live check (spinner + Checking shimmer + OKLab tick update)
                    _ = card.CheckNow();
                }
                if (f >= 40 && f < 100)
                {
                    float frac = (f - 40) / 60f;
                    host.MoveTo(new Point(barRect.X + barRect.Width * frac, barRect.Center.Y));
                }
                if (f == 100)
                {
                    // Leave bar
                    host.MoveTo(new Point(4f, 4f));
                }
                host.AdvanceClock(16);
            }

            // BuildCount MUST remain strictly constant (0 per-frame DOM rebuilds!)
            Assert.Equal(initialBuilds, card.BuildCount);
            Assert.Empty(host.Diagnostics);
        }

        // Zero idle timers when static providers + Off/Reduced motion, and on unmount
        {
            var (hostStatic, cardStatic) = MountCard(ArcMotionLevel.Off, instantSample: false, setup: c =>
            {
                c.Providers = [MakeProvider("a", ProviderStatusHealth.Operational)];
            });
            using (hostStatic)
            {
                Assert.False(cardStatic.HasActiveTimer);
            }
            Assert.False(cardStatic.HasActiveTimer);
        }

        // Zero idle timers when AutoPlay = false and Off motion
        {
            var (hostPaused, cardPaused) = MountCard(ArcMotionLevel.Off, setup: c => c.AutoPlay = false);
            using (hostPaused)
            {
                Assert.False(cardPaused.HasActiveTimer);
            }
        }

        // Clean unmount teardown stops active Full-motion clock immediately
        {
            var (hostLive, cardLive) = MountCard(ArcMotionLevel.Full);
            Assert.True(cardLive.HasActiveTimer);
            hostLive.Dispose();
            Assert.False(cardLive.HasActiveTimer);
        }
    }

    [Fact]
    public void SoftwareRendersCleanly_InLightAndDarkThemes_WithExpandedIncidentAndActiveTooltip()
    {
        foreach (var appearance in new[] { ArcAppearance.Light, ArcAppearance.Dark })
        {
            using var host = new SpecialTestHost(width: 860f, height: 760f);
            ArcThemeManager.Apply(ArcThemeState.Default with { Appearance = appearance, MotionLevel = ArcMotionLevel.Full });

            ProviderStatus? card = null;
            host.Mount(new Div
            {
                Class = "w-full p-6 flex items-start justify-center bg-background",
                Children =
                [
                    new ProviderStatus
                    {
                        ExpandedId = "northwind",
                        OnReady = c => card = c,
                    },
                ],
            });

            Assert.NotNull(card);
            // Activate day tooltip so tooltip overlay also renders in both Light & Dark
            card!.BarEngineOf("northwind")!.SetActive(29, fromKeyboard: false);
            host.AdvanceClock(320);

            Color clear = appearance == ArcAppearance.Dark ? Color.Parse("#0B0B0D") : Color.White;
            using var bmp = host.RenderBitmap(clear);
            int painted = SpecialTestHost.CountNonColorPixels(bmp, clear);
            Assert.True(painted > 1500, $"Expected rich painted pixels in {appearance} mode, got {painted}.");
            Assert.Empty(host.Diagnostics);
        }
    }
}
