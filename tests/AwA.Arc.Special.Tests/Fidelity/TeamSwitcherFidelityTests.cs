using System;
using System.Collections.Generic;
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
/// 1:1 Fidelity and extreme-performance verification suite for <see cref="TeamSwitcher"/> and
/// <see cref="TeamSwitcherTile"/> against official <c>TKCode.Arc.Special.Ai.TeamSwitcher</c>:
/// <list type="bullet">
///   <item>Default 6-workspace simulation, explicit <c>Simulation = null</c> empty state, <see cref="TeamSwitcherTile"/> monogram/brand/WCAG contrast.</item>
///   <item>Pure logic: <see cref="TeamSwitcherLogic"/> filter (name/plan/role), monogram, FNV-1a tint determinism, slug deduplication, invite link parsing, create/join validation.</item>
///   <item>Keyboard workflow: ArrowDown on trigger opens, ArrowUp/ArrowDown wrap-around through rows &amp; actions, Home/End, Enter activation, Escape clears search then closes, Tab closes, Cmd/Ctrl+1..9 shortcuts.</item>
///   <item>Inline Create workspace &amp; Join with invite forms (validation, sample invite <c>ADATUM-4821</c>, custom async handlers, Escape back).</item>
///   <item>Async <see cref="TeamSwitcher.SwitchHandler"/> &amp; deterministic <see cref="UIClock"/> <see cref="TeamSwitcher.SimulatedDelay"/>: shimmering <c>Switching…</c>, spinner, failure rollback + 4 s error recovery, cancellation on supersede &amp; unmount.</item>
///   <item>Extreme performance: strictly 0 per-frame DOM rebuilds (<c>BuildCount == 1</c> across 120+ open/glide/filter/view-swap/switch/close frames), 0 idle timers when settled/unmounted, Full/Reduced/Off motion, Light/Dark OKLCH software rasterization.</item>
/// </list>
/// </summary>
[Collection("SpecialTheme")]
public sealed partial class TeamSwitcherFidelityTests
{
    [Fact]
    public void Directory_FiltersInPlaceGlidesSwitchesAndCancelsTheOlderChoice()
    {
        using var host = new SpecialTestHost(375, 720);
        ArcThemeManager.Apply(ArcThemeState.Default with { MotionLevel = ArcMotionLevel.Full });
        var picker = TeamSwitcher.CreateWorkspaces();
        host.Mount(picker);
        host.AdvanceClock(500);
        Assert.True(picker.IsOpen);
        Assert.Equal("Linear", picker.CurrentWorkspace!.Name);
        var menu = host.FindBySlot("arc-team-switcher-menu")!;
        Assert.Equal(434f, menu.GetBoundingClientRect().Height, 1f);
        var field = host.FindBySlot("arc-team-switcher-search")!;
        host.Click(field);
        host.TypeText("Stripe");
        Assert.Equal(3, picker.NavItemCount);
        Assert.Equal("Stripe", picker.HighlightedLabel);
        host.KeyDown(field, PhysicalKey.Escape);
        Assert.Empty(Assert.IsType<InputElement>(field).Value);
        Assert.True(picker.IsOpen);
        Assert.Equal(8, picker.NavItemCount);
        host.KeyDown(field, PhysicalKey.ArrowDown);
        host.AdvanceClock(300);
        Assert.Equal("Vercel", picker.HighlightedLabel);
        host.KeyDown(field, PhysicalKey.Enter);
        host.AdvanceClock(260);
        Assert.False(picker.IsOpen);
        Assert.Equal("Switching workspace", picker.FaceEngine.LineText);
        Assert.Equal("Vercel", picker.PendingWorkspace!.Name);
        host.KeyDown(host.FindBySlot("arc-team-switcher-trigger")!, PhysicalKey.Digit3, "3", KeyModifiers.Meta);
        host.AdvanceClock(850);
        Assert.Equal("Stripe", picker.CurrentWorkspace!.Name);
        Assert.Equal("Enterprise · 1,240 members", picker.FaceEngine.LineText);
        Assert.Equal(1, picker.BuildCount);
        host.AdvanceClock(640);
        Assert.False(picker.HasActiveLoop);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void Directory_InlineFormsKeepTheirSizeAndInsertNewMemberships()
    {
        using var host = new SpecialTestHost(599, 820);
        var picker = TeamSwitcher.CreateWorkspaces();
        host.Mount(picker);
        host.AdvanceClock(340);
        host.Click(host.FindBySlot("arc-team-switcher-create")!);
        host.AdvanceClock(350);
        Assert.Equal(TeamSwitcherView.Create, picker.CurrentView);
        host.Click(host.FindBySlot("arc-team-switcher-create-submit")!);
        host.AdvanceClock(120);
        Assert.NotNull(host.FindBySlot("arc-team-switcher-create-error"));
        host.Click(host.FindBySlot("arc-team-switcher-create-input")!);
        host.TypeText("Northwind");
        host.AdvanceClock(100);
        host.Click(host.FindBySlot("arc-team-switcher-create-submit")!);
        host.AdvanceClock(250);
        Assert.True(picker.IsSubmitting);
        host.AdvanceClock(430);
        Assert.True(picker.IsSwitching);
        Assert.False(picker.IsOpen);
        host.AdvanceClock(850);
        Assert.Equal("Northwind", picker.CurrentWorkspace!.Name);
        Assert.Equal(7, picker.EffectiveWorkspaces.Count);

        picker.Open();
        host.AdvanceClock(470);
        host.Click(host.FindBySlot("arc-team-switcher-join")!);
        host.AdvanceClock(300);
        Assert.Equal(434f, host.FindBySlot("arc-team-switcher-menu")!.GetBoundingClientRect().Height, 1f);
        host.Click(host.FindBySlot("arc-team-switcher-sample")!);
        host.AdvanceClock(120);
        host.Click(host.FindBySlot("arc-team-switcher-join-submit")!);
        host.AdvanceClock(1680);
        Assert.Equal("Resend", picker.CurrentWorkspace!.Name);
        Assert.Equal(8, picker.EffectiveWorkspaces.Count);
        picker.Open();
        host.AdvanceClock(400);
        Assert.Equal(240, picker.HighlightEngine.CurrentY, 1);
        Assert.Equal("Resend", picker.HighlightedLabel);
        host.ClickAt(new Point(12, 44));
        host.AdvanceClock(610);
        Assert.False(picker.IsOpen);
        Assert.False(picker.HasActiveLoop);
        Assert.Empty(host.Diagnostics);
    }

    private static (SpecialTestHost Host, TeamSwitcher Switcher) MountSwitcher(
        ArcMotionLevel level = ArcMotionLevel.Full,
        ArcAppearance appearance = ArcAppearance.Light,
        float width = 520f,
        float height = 720f,
        Action<TeamSwitcher>? setup = null)
    {
        var host = new SpecialTestHost(width: width, height: height);
        ArcThemeManager.Apply(ArcThemeState.Default with { Appearance = appearance, MotionLevel = level });
        TeamSwitcher? mounted = null;
        var switcher = new TeamSwitcher
        {
            OnReady = s => mounted = s,
        };
        setup?.Invoke(switcher);
        host.Mount(new Div
        {
            Class = "p-4 flex items-start justify-center bg-background",
            Children = [switcher],
        });
        Assert.NotNull(mounted);
        return (host, mounted!);
    }

    private sealed class DisposablePair((SpecialTestHost Host, TeamSwitcher Switcher) pair) : IDisposable
    {
        public SpecialTestHost Host { get; } = pair.Host;
        public TeamSwitcher Switcher { get; } = pair.Switcher;
        public void Dispose() => Host.Dispose();
    }

    // ---- 1. Default Simulation & Empty State ----

    [Fact]
    public void Opens_On_Default_Simulation_With_1to1_Trigger_Face()
    {
        using var pair = new DisposablePair(MountSwitcher(ArcMotionLevel.Off));
        var s = pair.Switcher;

        Assert.True(s.UsesSimulation);
        Assert.Equal(6, s.EffectiveWorkspaces.Count);
        Assert.Equal("ws-arc", s.CurrentWorkspace!.Id);
        Assert.Equal("Arc Studio", s.FaceEngine.Workspace!.Name);
        Assert.Equal(TeamSwitcherFaceLine.Plan, s.FaceEngine.Line);
        Assert.Equal("Enterprise · 214 members", s.FaceEngine.LineText);
        Assert.False(s.IsOpen);
        Assert.False(s.HasActiveLoop);
        Assert.Empty(pair.Host.Diagnostics);
    }

    [Fact]
    public void Explicit_Null_Simulation_Shows_NoWorkspace_Empty_State()
    {
        using var pair = new DisposablePair(MountSwitcher(ArcMotionLevel.Off, setup: s => s.Simulation = null));
        var s = pair.Switcher;

        Assert.False(s.UsesSimulation);
        Assert.Empty(s.EffectiveWorkspaces);
        Assert.Null(s.CurrentWorkspace);
        Assert.Equal("No workspace", s.FaceEngine.NameText);
        Assert.Equal(string.Empty, s.FaceEngine.LineText);
        Assert.Empty(pair.Host.Diagnostics);
    }

    // ---- 2. Pure Logic & Tile Contrast ----

    [Fact]
    public void Logic_Helpers_Match_Official_Rules()
    {
        var list = TeamSwitcherSimulation.CreateDefault().Workspaces;

        // Filter matches name, plan, or role
        var proMatches = TeamSwitcherLogic.Filter(list, "pro");
        Assert.Equal([1, 3, 5], proMatches); // Northwind Core (Pro), Fabrikam Cloud (Pro), Proseware Global (name)

        var guestMatches = TeamSwitcherLogic.Filter(list, "guest");
        Assert.Equal([5], guestMatches);

        // Monogram & deterministic tint
        Assert.Equal("A", TeamSwitcherLogic.Monogram("  arc studio "));
        Assert.Equal("?", TeamSwitcherLogic.Monogram("   "));
        Assert.Equal("?", TeamSwitcherLogic.Monogram("---"));
        int t1 = TeamSwitcherLogic.TintIndex("Northwind");
        int t2 = TeamSwitcherLogic.TintIndex("northwind");
        Assert.Equal(t1, t2);
        Assert.InRange(t1, 0, 4);

        // Slug deduplication
        Assert.Equal("arc-studio", TeamSwitcherLogic.Slug("Arc Studio", []));
        Assert.Equal("ws-arc-2", TeamSwitcherLogic.Slug("ws-arc", list));

        // Invite code parsing
        Assert.Equal("ADATUM-4821", TeamSwitcherLogic.InviteCode("https://example.com/invite/adatum-4821/?ref=email#top"));
        Assert.Equal("TAILSPIN-0917", TeamSwitcherLogic.InviteCode("  tailspin-0917  "));

        // WCAG contrast ink
        Assert.Equal(TeamSwitcherTokens.TileInkLight, TeamSwitcherLogic.InkOn(Color.FromRgb(0x18, 0x18, 0x1B)));
        Assert.Equal(TeamSwitcherTokens.TileInkDark, TeamSwitcherLogic.InkOn(Color.FromRgb(0xFB, 0xBF, 0x24)));
    }

    // ---- 3. Keyboard Navigation, Search Filtering & Cmd/Ctrl+1..9 Shortcuts ----

    [Fact]
    public void Keyboard_Navigation_Search_Filter_And_Shortcuts_Work_With_Zero_DOM_Rebuilds()
    {
        TeamSwitcherWorkspace? switched = null;
        using var pair = new DisposablePair(MountSwitcher(ArcMotionLevel.Full, setup: s =>
        {
            s.SelectedId = "ws-kestrel";
            s.OnSwitch = w => switched = w;
        }));
        var s = pair.Switcher;
        int buildsBefore = s.BuildCount;

        // Open highlights active workspace ("Kestrel Research", index 2)
        s.Open();
        Assert.True(s.IsOpen);
        Assert.Equal("Kestrel Research", s.HighlightedLabel);
        Assert.Equal(8, s.NavItemCount); // 6 workspaces + Create + Join

        // Wrap-around movement
        s.MoveHighlight(-3); // 2 -> -1 -> wraps to 7 ("Join with invite")
        Assert.Equal("Join with invite", s.HighlightedLabel);
        s.MoveHighlight(-1);
        Assert.Equal("Create workspace", s.HighlightedLabel);
        s.MoveHighlight(2);
        Assert.Equal("Arc Studio", s.HighlightedLabel);

        // Zero-DOM-rebuild search filter by plan/role
        s.SetSearchQuery("guest");
        Assert.Equal(3, s.NavItemCount); // Proseware Global + Create + Join
        Assert.Equal("Proseware Global", s.HighlightedLabel);

        // Search with no matches -> Enter opens Create pre-filled with search text
        s.SetSearchQuery("Quantum Labs");
        Assert.Equal(2, s.NavItemCount); // Create + Join
        Assert.Equal("Create workspace", s.HighlightedLabel);
        s.ActivateHighlighted();
        Assert.Equal(TeamSwitcherView.Create, s.CurrentView);

        // Back to list
        s.BackToList();
        Assert.Equal(TeamSwitcherView.List, s.CurrentView);

        // Clear search and activate second item via keyboard
        s.SetSearchQuery("");
        s.MoveHighlight(1); // index 1 = Northwind Core
        s.ActivateHighlighted();
        Assert.NotNull(switched);
        Assert.Equal("ws-northwind", switched!.Id);
        Assert.False(s.IsOpen);

        // Real end-to-end Cmd+3 keyboard shortcut switches to 3rd workspace (ws-kestrel)
        var triggerEl = pair.Host.FindBySlot("arc-team-switcher-trigger")!;
        pair.Host.KeyDown(triggerEl, PhysicalKey.Digit3, "3", KeyModifiers.Meta);
        Assert.Equal("ws-kestrel", s.CurrentWorkspace!.Id);

        // Ctrl+Shift+1 is ignored (Shift modifier disallowed)
        pair.Host.KeyDown(triggerEl, PhysicalKey.Digit1, "1", KeyModifiers.Control | KeyModifiers.Shift);
        Assert.Equal("ws-kestrel", s.CurrentWorkspace!.Id);

        // Advance clock to let all animations settle
        pair.Host.AdvanceClock(500);
        Assert.Equal(buildsBefore, s.BuildCount);
        Assert.False(s.HasActiveLoop);
        Assert.Empty(pair.Host.Diagnostics);
    }

    // ---- 4. Inline Create & Join Forms (Simulated & Validation) ----

    [Fact]
    public async Task Create_And_Join_Forms_Validate_And_Add_Workspaces()
    {
        var addedEvents = new List<TeamSwitcherWorkspaceAddedEventArgs>();
        TeamSwitcherWorkspace? createdCb = null;

        using var pair = new DisposablePair(MountSwitcher(ArcMotionLevel.Off, setup: s =>
        {
            s.OnWorkspaceCreated = w => createdCb = w;
            s.OnWorkspaceAdded = e => addedEvents.Add(e);
        }));
        var s = pair.Switcher;

        s.Open();
        s.OpenForm(TeamSwitcherView.Create);

        // Empty name -> validation error
        await s.SubmitFormAsync();
        Assert.Equal(TeamSwitcherLabels.Default.NameRequired, s.FormError);

        // Duplicate name -> validation error
        s.SetCreateName("Arc Studio");
        await s.SubmitFormAsync();
        Assert.Contains("Arc Studio", s.FormError!);

        // Valid name -> creates, adds, switches, fires callbacks
        s.SetCreateName("Nebula Labs");
        await s.SubmitFormAsync();
        pair.Host.Frame();
        Assert.NotNull(createdCb);
        Assert.Equal("Nebula Labs", createdCb!.Name);
        Assert.Equal("nebula-labs", s.CurrentWorkspace!.Id);
        Assert.Single(addedEvents);
        Assert.Equal(TeamSwitcherAddKind.Created, addedEvents[0].Kind);
        Assert.True(addedEvents[0].IsSimulated);

        // Join with sample invite link
        s.Open();
        s.OpenForm(TeamSwitcherView.Join);
        s.SetJoinInvite("invalid-code");
        await s.SubmitFormAsync();
        Assert.Equal(TeamSwitcherLabels.Default.InviteInvalid, s.FormError);

        s.SetJoinInvite("https://awaui.com/invite/adatum-4821?src=demo");
        await s.SubmitFormAsync();
        pair.Host.Frame();
        Assert.Equal("adatum", s.CurrentWorkspace!.Id);
        Assert.Equal(2, addedEvents.Count);
        Assert.Equal(TeamSwitcherAddKind.Joined, addedEvents[1].Kind);
        Assert.Empty(pair.Host.Diagnostics);
    }

    // ---- 5. Async SwitchHandler, SimulatedDelay Shimmer, Failure & Cancellation ----

    [Fact]
    public void SimulatedDelay_Shows_Switching_Shimmer_And_Commits_Deterministically_On_Clock()
    {
        TeamSwitcherValueChangedEventArgs? changed = null;
        using var pair = new DisposablePair(MountSwitcher(ArcMotionLevel.Full, setup: s =>
        {
            s.SimulatedDelay = TimeSpan.FromMilliseconds(320);
            s.OnValueChanged = e => changed = e;
        }));
        var s = pair.Switcher;
        int builds = s.BuildCount;

        var task = s.SwitchToAsync("ws-northwind");
        Assert.False(task.IsCompleted);
        Assert.True(s.IsSwitching);
        Assert.Equal("Northwind Core", s.PendingWorkspace!.Name);
        Assert.Equal(TeamSwitcherFaceLine.Switching, s.FaceEngine.Line);
        Assert.Equal("Switching…", s.FaceEngine.LineText);
        Assert.True(s.HasActiveLoop);

        // Mid-flight clock tick: still switching, 0 DOM rebuilds
        pair.Host.AdvanceClock(160);
        Assert.True(s.IsSwitching);
        Assert.Equal(builds, s.BuildCount);

        // Finish delay -> commits cleanly
        pair.Host.AdvanceClock(240);
        Assert.True(task.IsCompletedSuccessfully);
        Assert.False(s.IsSwitching);
        Assert.Equal("ws-northwind", s.CurrentWorkspace!.Id);
        Assert.NotNull(changed);
        Assert.Equal("ws-northwind", changed!.Id);
        Assert.Equal("ws-arc", changed.Previous!.Id);
        Assert.Equal(TeamSwitcherFaceLine.Plan, s.FaceEngine.Line);

        // Settle crossfade & check draw-in -> loop stops!
        pair.Host.AdvanceClock(400);
        Assert.Equal(builds, s.BuildCount);
        Assert.False(s.HasActiveLoop);
        Assert.Empty(pair.Host.Diagnostics);
    }

    [Fact]
    public async Task Custom_SwitchHandler_Failure_Reverts_And_Clears_Error_After_4s()
    {
        TeamSwitcherSwitchFailedEventArgs? failed = null;
        using var pair = new DisposablePair(MountSwitcher(ArcMotionLevel.Off, setup: s =>
        {
            s.SwitchHandler = (_, _) => Task.FromException(new InvalidOperationException("Permission denied"));
            s.OnSwitchFailed = e => failed = e;
        }));
        var s = pair.Switcher;

        await s.SwitchToAsync("ws-northwind");
        Assert.False(s.IsSwitching);
        Assert.Equal("ws-arc", s.CurrentWorkspace!.Id);
        Assert.NotNull(failed);
        Assert.Equal("Permission denied", s.ErrorText);
        Assert.Equal(TeamSwitcherFaceLine.Error, s.FaceEngine.Line);

        // After 4s, error auto-clears back to Plan line and loop stops
        pair.Host.AdvanceClock(4100);
        Assert.Null(s.ErrorText);
        Assert.Equal(TeamSwitcherFaceLine.Plan, s.FaceEngine.Line);
        Assert.False(s.HasActiveLoop);
        Assert.Empty(pair.Host.Diagnostics);
    }

    [Fact]
    public void Superseding_Switch_Cancels_Previous_Token()
    {
        var firstTcs = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        CancellationToken firstToken = default;
        int call = 0;

        using var pair = new DisposablePair(MountSwitcher(ArcMotionLevel.Off, setup: s =>
        {
            s.SwitchHandler = (_, ct) =>
            {
                if (++call == 1)
                {
                    firstToken = ct;
                    return firstTcs.Task;
                }
                return Task.CompletedTask;
            };
        }));
        var s = pair.Switcher;

        _ = s.SwitchToAsync("ws-northwind");
        Assert.False(firstToken.IsCancellationRequested);

        _ = s.SwitchToAsync("ws-kestrel");
        Assert.True(firstToken.IsCancellationRequested);
        Assert.Equal("ws-kestrel", s.CurrentWorkspace!.Id);
    }

    // ---- 6. EXTREME PERFORMANCE: 0 Per-Frame DOM Rebuilds Across 120+ Frames ----

    [Fact]
    public void ExtremePerf_Zero_PerFrame_Dom_Rebuilds_Across_120_Open_Glide_Switch_Frames()
    {
        using var pair = new DisposablePair(MountSwitcher(ArcMotionLevel.Full, setup: s =>
        {
            s.SimulatedDelay = TimeSpan.FromMilliseconds(400);
        }));
        var s = pair.Switcher;
        int initialBuilds = s.BuildCount;
        Assert.Equal(1, initialBuilds);

        // Open menu -> 30 frames (presence scale+fade + chevron spring)
        s.Open();
        for (int f = 0; f < 30; f++)
        {
            pair.Host.AdvanceClock(16);
        }

        // Glide highlight across 5 rows -> 40 frames (bounce-free spring)
        for (int step = 0; step < 5; step++)
        {
            s.MoveHighlight(1, animate: true);
            for (int f = 0; f < 8; f++)
            {
                pair.Host.AdvanceClock(16);
            }
        }

        // Switch workspace with shimmer + spinner + face crossfade + check draw-in -> 60 frames
        _ = s.SwitchToAsync("ws-fabrikam");
        for (int f = 0; f < 60; f++)
        {
            pair.Host.AdvanceClock(16);
        }

        // Strictly ZERO DOM rebuilds across all 130 animated frames!
        Assert.Equal(initialBuilds, s.BuildCount);
        Assert.Equal("ws-fabrikam", s.CurrentWorkspace!.Id);
        Assert.False(s.IsSwitching);
        Assert.False(s.HasActiveLoop);
        Assert.Empty(pair.Host.Diagnostics);
    }

    // ---- 7. Backward Compatibility (SpecialAiInteractionsTests Contract) ----

    [Fact]
    public void BackwardCompat_Click_Trigger_And_Item_Fires_OnSwitch_Synchronously()
    {
        using var host = new SpecialTestHost(width: 960f, height: 1200f);
        TeamSwitcherWorkspace? switched = null;
        host.Mount(new Div
        {
            Class = "flex flex-col gap-4 p-4",
            Children = [new TeamSwitcher { OnSwitch = w => switched = w }],
        });
        host.Click(host.FindBySlot("arc-team-switcher-trigger")!);
        var teamItems = host.FindAllBySlot("arc-team-switcher-item");
        Assert.True(teamItems.Count >= 2);
        host.Click(teamItems[1]);
        Assert.NotNull(switched);
        Assert.Empty(host.Diagnostics);
    }

    // ---- 8. Light & Dark OKLCH Software Rasterization + Motion Levels ----

    [Theory]
    [InlineData(ArcAppearance.Light, ArcMotionLevel.Full)]
    [InlineData(ArcAppearance.Dark, ArcMotionLevel.Full)]
    [InlineData(ArcAppearance.Light, ArcMotionLevel.Reduced)]
    [InlineData(ArcAppearance.Dark, ArcMotionLevel.Off)]
    public void Software_Rasterization_Open_And_Closed_Clean_In_Light_And_Dark(ArcAppearance appearance, ArcMotionLevel motion)
    {
        using var pair = new DisposablePair(MountSwitcher(motion, appearance, setup: s =>
        {
            s.DefaultOpen = true;
        }));
        pair.Host.AdvanceClock(240);
        var clear = appearance == ArcAppearance.Dark ? Color.Black : Color.White;
        using var bmp = pair.Host.RenderBitmap(clear);
        int painted = SpecialTestHost.CountNonColorPixels(bmp, clear);
        Assert.True(painted > 500, $"Expected rich rendered pixels in {appearance}/{motion}, got {painted}.");
        Assert.Empty(pair.Host.Diagnostics);
    }
}
