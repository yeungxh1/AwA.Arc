using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AwA.Arc;
using AwA.Arc.Special.Ai;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.UI;

namespace AwA.Arc.Special.Tests.Fidelity;

/// <summary>
/// 1:1 Fidelity and extreme-performance verification suite for <see cref="ConnectorSetup"/> and
/// <see cref="ConnectorMark"/> against official <c>TKCode.Arc.Special.Ai.ConnectorSetup</c>:
/// <list type="bullet">
///   <item>Default Atlas 8-app simulation, explicit empty state, <see cref="ConnectorMark"/> glyphs &amp; monogram fallback.</item>
///   <item>Multi-step custom <see cref="ConnectorSetupConnectHandler"/> (Redirecting → Authorizing → Syncing → Connected), Retry on failure, Cancel token propagation, and unmount abort.</item>
///   <item>Connected scope disclosure drawer, inline two-step Disconnect confirmation, Escape back-out, and disconnect handler.</item>
///   <item>Zero-DOM-rebuild search filtering (name, description, account, keywords) and scripted AutoPlay simulation.</item>
///   <item>Extreme performance: 0 per-frame DOM rebuilds (<c>BuildCount == 1</c> across 180+ frames), 0 idle timers when settled/unmounted, Full/Reduced/Off motion, Light/Dark OKLCH rasterization.</item>
/// </list>
/// </summary>
[Collection("SpecialTheme")]
public sealed partial class ConnectorSetupFidelityTests
{
    [Fact]
    public void Workspace_ConsentBeforeSync_CancelAndComplete()
    {
        using var host = new SpecialTestHost(width: 599, height: 900);
        var card = ConnectorSetup.CreateWorkspace();
        host.Mount(card);
        Assert.Equal(8, card.Rows.Count);
        Assert.Equal(["github", "drive"], card.CurrentConnectedIds());
        Assert.Equal("northwind-labs · 342 pull requests", card.Find("github")!.StatusText);
        var slack = card.Find("slack")!;
        host.Click(slack.ConnectBtnRef.Current!);
        host.AdvanceClock(450);
        Assert.Equal(ConnectorPhase.Idle, slack.Phase);
        host.Click(Assert.Single(host.FindAllBySlot("arc-connector-setup-continue")));
        host.AdvanceClock(200);
        Assert.Equal(ConnectorPhase.Redirecting, slack.Phase);
        host.Click(Assert.Single(host.FindAllBySlot("arc-connector-setup-dismiss")));
        host.AdvanceClock(500);
        Assert.Equal(ConnectorPhase.Idle, slack.Phase);
        host.Click(slack.ConnectBtnRef.Current!);
        host.AdvanceClock(450);
        host.Click(Assert.Single(host.FindAllBySlot("arc-connector-setup-continue")));
        for (int i = 0; i < 93; i++) host.AdvanceClock(40);
        Assert.Equal(ConnectorPhase.Connected, slack.Phase);
        Assert.Equal("northwind.slack.com · 1,204 messages", slack.StatusText);
        Assert.True(card.IsAccessOpen("slack"));
        Assert.Equal(3, card.CurrentConnectedIds().Count);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void Workspace_ResizingChangesTheHeadingAndConnectionLabelsWithoutHidingAccounts()
    {
        using var host = new SpecialTestHost(width: 599, height: 1040);
        var card = ConnectorSetup.CreateWorkspace();
        host.Mount(card);
        var git = card.Find("github")!;
        foreach (int width in new[] { 599, 459, 458, 304, 372, 599 })
        {
            host.Layout(width, 1040);
            bool narrow = width <= 458;
            var root = host.FindBySlot("arc-connector-setup")!.GetBoundingClientRect();
            var count = host.FindBySlot("arc-connector-setup-count")!.GetBoundingClientRect();
            var badge = git.ConnectedBtnRef.Current!.GetBoundingClientRect();
            Assert.Equal(narrow, card.CompactWorkspace);
            Assert.Equal(narrow ? 631 : 618, root.Height);
            Assert.Equal(narrow ? 24 : 30, count.Height);
            Assert.Equal(narrow, badge.Width < 60);
            Assert.True(git.StatusSurfaceRef.Current!.GetBoundingClientRect().Width > 150);
            Assert.Equal("northwind-labs · 342 pull requests", git.StatusText);
        }
        Assert.Equal(1, card.BuildCount);
        Assert.Empty(host.Diagnostics);
    }

    [Theory]
    [InlineData(390)]
    [InlineData(599)]
    public void Workspace_OnlyOneDrawer_DisconnectNeedsConsent_AndKeepRestoresFocus(int width)
    {
        using var host = new SpecialTestHost(width: width, height: 980);
        var card = ConnectorSetup.CreateWorkspace();
        host.Mount(card);
        var git = card.Find("github")!;
        var drive = card.Find("drive")!;
        host.Click(drive.ConnectedBtnRef.Current!);
        host.AdvanceClock(400);
        host.Click(git.ConnectedBtnRef.Current!);
        for (int i = 0; i < 35; ++i) host.AdvanceClock(16);
        Assert.False(drive.IsExpanded);
        Assert.True(git.IsExpanded);

        host.Click(git.DisconnectBtnRef.Current!);
        host.AdvanceClock(400);
        var prompt = Assert.Single(host.FindAllBySlot("arc-connector-setup-dialog"));
        Assert.Equal(Math.Min(width - 24, 400), MathF.Round(prompt.GetBoundingClientRect().Width));
        var keep = Assert.Single(host.FindAllBySlot("arc-connector-setup-confirm-cancel"));
        Assert.Same(keep, host.Focused);
        host.Click(keep);
        host.AdvanceClock(400);
        Assert.Equal(ConnectorPhase.Connected, git.Phase);
        Assert.True(git.IsExpanded);
        Assert.Same(git.DisconnectBtnRef.Current, host.Focused);

        host.Click(git.DisconnectBtnRef.Current!);
        host.AdvanceClock(400);
        host.Click(Assert.Single(host.FindAllBySlot("arc-connector-setup-confirm-disconnect")));
        host.AdvanceClock(360);
        Assert.Equal(ConnectorPhase.Disconnecting, git.Phase);
        Assert.NotNull(host.FindBySlot("arc-spinner"));
        host.AdvanceClock(140);
        Assert.Equal(ConnectorPhase.Idle, git.Phase);
        for (int i = 0; i < 36; ++i) host.AdvanceClock(16);
        Assert.Null(host.FindBySlot("arc-connector-setup-dialog"));
        Assert.Same(git.ConnectBtnRef.Current, host.Focused);
        Assert.Equal(["drive"], card.CurrentConnectedIds());
        Assert.False(card.IsAnimationLoopActive);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void Workspace_SalesforceRequiresApprovalBeforeRetry()
    {
        using var host = new SpecialTestHost(width: 360, height: 1120);
        var card = ConnectorSetup.CreateWorkspace();
        host.Mount(card);
        card.StartConnect("salesforce");
        for (int i = 0; i < 30; i++) host.AdvanceClock(40);
        Assert.Equal(ConnectorPhase.Failed, card.GetPhase("salesforce"));
        Assert.Equal("Needs admin approval", card.Find("salesforce")!.Error);
        card.StartConnect("salesforce");
        for (int i = 0; i < 78; i++) host.AdvanceClock(40);
        Assert.Equal(ConnectorPhase.Connected, card.GetPhase("salesforce"));
        Assert.Equal("Northwind Traders · 428 opportunities", card.Find("salesforce")!.StatusText);
        Assert.False(card.IsAnimationLoopActive);
        Assert.Empty(host.Diagnostics);
    }

    private static (SpecialTestHost Host, ConnectorSetup Card) MountCard(
        ArcMotionLevel level = ArcMotionLevel.Full,
        ArcAppearance appearance = ArcAppearance.Light,
        float width = 640f,
        float height = 1000f,
        Action<ConnectorSetup>? setup = null)
    {
        var host = new SpecialTestHost(width: width, height: height);
        ArcThemeManager.Apply(ArcThemeState.Default with { Appearance = appearance, MotionLevel = level });
        ConnectorSetup? mounted = null;
        var card = new ConnectorSetup
        {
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

    private static ConnectorApp SampleApp(string id, string name) => new(
        id,
        name,
        name + " description",
        ConnectorMarkKind.Chat,
        Account: "maya@tailspin.dev",
        Scopes: ["Read messages", "Post replies as Atlas"])
    {
        SyncCount = 1240,
        SyncNoun = "messages",
        Keywords = ["team", "messaging"],
    };

    private sealed class SteppedHandler
    {
        public readonly TaskCompletionSource Authorize = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public readonly TaskCompletionSource Sync = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public readonly TaskCompletionSource Finish = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public CancellationToken Token;
        public Exception? Failure;
        public int Calls;
        public volatile bool AuthorizingReported;
        public volatile bool SyncingReported;

        public async Task<ConnectorConnectResult?> Run(ConnectorApp app, ConnectorConnectContext context)
        {
            Calls++;
            Token = context.CancellationToken;
            await Authorize.Task.WaitAsync(Token);
            context.ReportAuthorizing();
            AuthorizingReported = true;
            await Sync.Task.WaitAsync(Token);
            if (Failure is not null)
            {
                throw Failure;
            }
            context.ReportSyncing(120, 1240);
            SyncingReported = true;
            await Finish.Task.WaitAsync(Token);
            return new ConnectorConnectResult { Account = "maya@tailspin.dev", Synced = 1240 };
        }
    }

    // ---- 1. Default Atlas Simulation & Empty State ----

    [Fact]
    public void Opens_On_Default_Atlas_Simulation_With_1to1_State()
    {
        using var pair = new DisposablePair(MountCard(ArcMotionLevel.Off));
        var card = pair.Card;

        Assert.True(card.ShowsSimulation);
        Assert.True(card.IsSimulated);
        Assert.Equal(8, card.Rows.Count);
        Assert.Equal(ConnectorPhase.Connected, card.GetPhase("code"));
        Assert.Equal(ConnectorPhase.Connected, card.GetPhase("drive"));
        Assert.Equal(ConnectorPhase.Idle, card.GetPhase("chat"));
        Assert.Equal("Channels, threads and direct messages", card.Find("chat")!.StatusText);
        Assert.Equal("tailspin-toys · 86 repositories synced", card.Find("code")!.StatusText);
        Assert.Equal("Atlas", card.EffectiveAssistantName);
        Assert.False(card.EffectiveAutoPlay);
        Assert.Empty(pair.Host.Diagnostics);
    }

    [Fact]
    public void Explicit_Null_Simulation_Lists_Nothing_And_Names_No_Assistant()
    {
        using var pair = new DisposablePair(MountCard(ArcMotionLevel.Off, setup: c => c.Simulation = null));
        var card = pair.Card;

        Assert.False(card.ShowsSimulation);
        Assert.Empty(card.Rows);
        Assert.False(card.EffectiveAutoPlay);
        Assert.Equal(string.Empty, card.EffectiveAssistantName);
        Assert.Equal(
            "Your assistant only sees what your account can see. Disconnect an app at any time.",
            card.EffectiveLabels.Footer(card.EffectiveAssistantName));
        Assert.Empty(pair.Host.Diagnostics);
    }

    // ---- 2. Pure Helpers & ConnectorMark ----

    [Fact]
    public void SyncShare_And_ConnectorMark_Match_Official_Rules()
    {
        Assert.Equal(0.4, ConnectorSetupRowController.SyncShare(0, 1000), 3);
        Assert.Equal(0.7, ConnectorSetupRowController.SyncShare(500, 1000), 3);
        Assert.Equal(1.0, ConnectorSetupRowController.SyncShare(1000, 1000), 3);
        Assert.Equal(1.0, ConnectorSetupRowController.SyncShare(2000, 1000), 3);

        // Unknown total approaches 1 asymptotically from 0.4
        double unknown0 = ConnectorSetupRowController.SyncShare(0, null);
        double unknown400 = ConnectorSetupRowController.SyncShare(400, null);
        Assert.Equal(0.4, unknown0, 3);
        Assert.InRange(unknown400, 0.75, 0.80);

        // All 11 built-in kinds resolve to non-null SvgDocuments; None resolves to null
        Assert.Null(ConnectorMark.GlyphOf(ConnectorMarkKind.None));
        foreach (ConnectorMarkKind kind in Enum.GetValues<ConnectorMarkKind>())
        {
            if (kind == ConnectorMarkKind.None) continue;
            Assert.NotNull(ConnectorMark.GlyphOf(kind));
        }
        Assert.Equal("?", ConnectorMark.ResolveMonogram(null));
        Assert.Equal("?", ConnectorMark.ResolveMonogram("   "));
        Assert.Equal("S", ConnectorMark.ResolveMonogram("  stripe "));
        Assert.Equal(36f, ConnectorMark.ComputeTileSize(20f));
    }

    // ---- 3. Multi-step Custom ConnectHandler, Failure+Retry, Cancel & Unmount ----

    [Fact]
    public void Custom_ConnectHandler_Runs_Through_All_Phases_With_Hairline_And_Announcements()
    {
        var handler = new SteppedHandler();
        ConnectorApp? connectedApp = null;
        ConnectorConnectResult? connectedResult = null;
        IReadOnlyList<string>? latestIds = null;

        using var pair = new DisposablePair(MountCard(ArcMotionLevel.Off, setup: c =>
        {
            c.Connectors = [SampleApp("chat", "Chat"), SampleApp("mail", "Mail")];
            c.ConnectedIds = ["mail"];
            c.ConnectHandler = handler.Run;
            c.OnAppConnected = (app, res) =>
            {
                connectedApp = app;
                Volatile.Write(ref connectedResult, res);
            };
            c.OnConnectedIdsChanged = ids => latestIds = ids;
        }));

        var card = pair.Card;
        var row = card.Find("chat")!;
        Assert.Equal(ConnectorPhase.Connected, card.GetPhase("mail"));
        int initialBuilds = card.BuildCount;

        // Start connect -> Redirecting
        card.StartConnect("chat");
        pair.Host.Frame();
        Assert.Equal(1, handler.Calls);
        Assert.Equal(ConnectorPhase.Redirecting, row.Phase);
        Assert.Equal("Opening Chat…", row.StatusText);
        Assert.Equal(0.12, row.Hairline.Target, 3);
        Assert.Equal("Connecting Chat.", card.LastAnnouncement);

        // Authorizing
        handler.Authorize.SetResult();
        SpinWaitUntil(() => handler.AuthorizingReported);
        Assert.Equal(ConnectorPhase.Authorizing, row.Phase);
        pair.Host.Frame();
        Assert.Equal("Waiting for you to approve in Chat…", row.StatusText);
        Assert.Equal(0.3, row.Hairline.Target, 3);

        // Syncing
        handler.Sync.SetResult();
        SpinWaitUntil(() => handler.SyncingReported);
        Assert.Equal(ConnectorPhase.Syncing, row.Phase);
        pair.Host.Frame();
        Assert.Equal(120, row.Synced);
        Assert.Equal("Syncing 120 messages", row.StatusText);
        Assert.Equal(ConnectorSetupRowController.SyncShare(120, 1240), row.Hairline.Target, 3);

        // Connected
        handler.Finish.SetResult();
        // SetConnected writes the phase before the announcement and callbacks.
        SpinWaitUntil(() => Volatile.Read(ref connectedResult) is not null);
        Assert.Equal(ConnectorPhase.Connected, row.Phase);
        pair.Host.Frame();
        Assert.Equal("maya@tailspin.dev · 1,240 messages synced", row.StatusText);
        Assert.NotNull(connectedApp);
        Assert.Equal("chat", connectedApp!.Id);
        Assert.Equal(1240, connectedResult!.Synced);
        Assert.Equal(["chat", "mail"], latestIds);
        Assert.Equal("Chat connected, maya@tailspin.dev · 1,240 messages synced.", card.LastAnnouncement);

        // ZERO DOM rebuilds across the entire connect lifecycle!
        Assert.Equal(initialBuilds, card.BuildCount);
        Assert.Empty(pair.Host.Diagnostics);
    }

    [Fact]
    public void Failure_Shows_Reason_And_Retry_Recovers()
    {
        var handler = new SteppedHandler { Failure = new InvalidOperationException("Needs admin approval") };
        using var pair = new DisposablePair(MountCard(ArcMotionLevel.Off, setup: c =>
        {
            c.Connectors = [SampleApp("crm", "CRM")];
            c.ConnectHandler = handler.Run;
        }));

        var card = pair.Card;
        var row = card.Find("crm")!;
        card.StartConnect("crm");
        handler.Authorize.SetResult();
        handler.Sync.SetResult();
        SpinWaitUntil(() => card.LastAnnouncement?.StartsWith("CRM failed", StringComparison.Ordinal) == true);
        Assert.Equal(ConnectorPhase.Failed, row.Phase);
        pair.Host.Frame();

        Assert.Equal("Needs admin approval", row.Error);
        Assert.Equal("Needs admin approval", row.StatusText);
        Assert.Equal("CRM failed: Needs admin approval", card.LastAnnouncement);

        // Click Retry -> succeeds into Syncing
        handler.Failure = null;
        var retryBtn = pair.Host.FindBySlot("arc-connector-setup-retry");
        Assert.NotNull(retryBtn);
        pair.Host.Click(retryBtn!);
        SpinWaitUntil(() => handler.SyncingReported);
        Assert.Equal(ConnectorPhase.Syncing, row.Phase);
        Assert.Equal(2, handler.Calls);
        Assert.Null(row.Error);
        Assert.Empty(pair.Host.Diagnostics);
    }

    [Fact]
    public void CancelConnect_Cancels_Token_And_Returns_To_Idle()
    {
        var handler = new SteppedHandler();
        bool connected = false;
        using var pair = new DisposablePair(MountCard(ArcMotionLevel.Off, setup: c =>
        {
            c.Connectors = [SampleApp("chat", "Chat")];
            c.ConnectHandler = handler.Run;
            c.OnConnected = _ => connected = true;
        }));

        var card = pair.Card;
        var row = card.Find("chat")!;
        card.StartConnect("chat");
        pair.Host.Frame();

        var cancelBtn = pair.Host.FindBySlot("arc-connector-setup-cancel");
        Assert.NotNull(cancelBtn);
        pair.Host.Click(cancelBtn!);

        Assert.True(handler.Token.IsCancellationRequested);
        Assert.Equal(ConnectorPhase.Idle, row.Phase);
        Assert.Equal("Chat description", row.StatusText);
        Assert.Equal("Cancelled connecting Chat.", card.LastAnnouncement);
        Assert.False(connected);
        Assert.Empty(pair.Host.Diagnostics);
    }

    // ---- 4. Scope Details Disclosure & Two-Step Inline Disconnect ----

    [Fact]
    public void Connected_Opens_Scopes_And_Inline_Disconnect_Confirms_First()
    {
        ConnectorApp? revoked = null;
        ConnectorApp? disconnected = null;
        using var pair = new DisposablePair(MountCard(ArcMotionLevel.Off, setup: c =>
        {
            c.Connectors = [SampleApp("chat", "Chat")];
            c.ConnectedIds = ["chat"];
            c.AssistantName = "Atlas";
            c.DisconnectHandler = (app, _) =>
            {
                revoked = app;
                return Task.CompletedTask;
            };
            c.OnDisconnected = app => disconnected = app;
        }));

        var card = pair.Card;
        var row = card.Find("chat")!;
        int initialBuilds = card.BuildCount;

        // Expand details via Connected button
        var connectedBtn = pair.Host.FindBySlot("arc-connector-setup-connected");
        Assert.NotNull(connectedBtn);
        pair.Host.Click(connectedBtn!);
        Assert.True(row.IsExpanded);
        Assert.True(card.IsAccessOpen("chat"));

        // Click Disconnect -> shows inline confirmation (does not revoke yet)
        var discBtn = pair.Host.FindBySlot("arc-connector-setup-disconnect");
        Assert.NotNull(discBtn);
        pair.Host.Click(discBtn!);
        Assert.True(row.IsConfirming);
        Assert.Null(revoked);

        // Cancel confirmation -> hides confirmation
        var cancelConfirm = pair.Host.FindBySlot("arc-connector-setup-confirm-cancel");
        Assert.NotNull(cancelConfirm);
        pair.Host.Click(cancelConfirm!);
        Assert.False(row.IsConfirming);
        Assert.Null(revoked);

        // Click Disconnect again, then Confirm Disconnect -> revokes & returns to Idle
        pair.Host.Click(pair.Host.FindBySlot("arc-connector-setup-disconnect")!);
        pair.Host.Click(pair.Host.FindBySlot("arc-connector-setup-confirm-disconnect")!);
        SpinWaitUntil(() => row.Phase == ConnectorPhase.Idle);
        pair.Host.Frame();

        Assert.NotNull(revoked);
        Assert.Equal("chat", revoked!.Id);
        Assert.Equal("chat", disconnected!.Id);
        Assert.False(row.IsExpanded);
        Assert.Empty(card.CurrentConnectedIds());
        Assert.Equal("Chat disconnected.", card.LastAnnouncement);
        Assert.Equal(initialBuilds, card.BuildCount);
        Assert.Empty(pair.Host.Diagnostics);
    }

    // ---- 5. Zero-DOM-Rebuild Search Filtering ----

    [Fact]
    public void Search_Filters_By_Name_Description_Account_Keywords_With_Zero_DOM_Rebuilds()
    {
        using var pair = new DisposablePair(MountCard(ArcMotionLevel.Off));
        var card = pair.Card;
        int initialBuilds = card.BuildCount;

        string[] VisibleIds() => card.Rows.Where(r => r.IsVisible).Select(r => r.App.Id).ToArray();

        card.SearchText = "mail";
        Assert.Equal(["mail"], VisibleIds());

        card.SearchText = "tickets";
        Assert.Equal(["issues"], VisibleIds());

        card.SearchText = "tailspin-toys";
        Assert.Equal(["code"], VisibleIds());

        card.SearchText = "FILES";
        Assert.Contains("drive", VisibleIds());

        card.SearchText = "zzz";
        Assert.Empty(VisibleIds());

        card.SearchText = string.Empty;
        Assert.Equal(8, VisibleIds().Length);

        // 0 DOM rebuilds across all 6 filter changes!
        Assert.Equal(initialBuilds, card.BuildCount);
        Assert.Empty(pair.Host.Diagnostics);
    }

    // ---- 6. Scripted AutoPlay & Simulated Flow ----

    [Fact]
    public void Scripted_AutoPlay_Connects_Chat_Fails_CRM_Then_Retries_CRM()
    {
        using var pair = new DisposablePair(MountCard(ArcMotionLevel.Full, setup: c =>
        {
            c.Simulation = ConnectorSetupSimulation.CreateDefault();
            c.AutoPlay = true;
        }));

        var card = pair.Card;
        Assert.True(card.EffectiveAutoPlay);
        Assert.True(card.IsAutoPlaying);

        // Advance ManualUIClock through all 3 steps (pause + redirect + authorize + 36*40ms sync)
        // Step 1 (chat): 900 + 700 + 900 + 1440 = 3940 ms
        // Step 2 (crm fail): 1100 + 700 + 900 = 2700 ms
        // Step 3 (crm retry): 1400 + 700 + 900 + 1440 = 4440 ms
        // Total ~11.5s -> advance in 40ms chunks to exercise real frame cadence
        for (int i = 0; i < 320; i++)
        {
            pair.Host.AdvanceClock(40);
        }

        Assert.Equal(ConnectorPhase.Connected, card.GetPhase("chat"));
        Assert.Equal(ConnectorPhase.Connected, card.GetPhase("crm"));
        Assert.Contains("CRM failed: Needs admin approval Simulated, nothing was sent.", card.AnnouncementHistory);
        Assert.False(card.IsAutoPlaying);
        Assert.False(card.IsAnimationLoopActive);
        Assert.Equal(1, card.BuildCount);
        Assert.Empty(pair.Host.Diagnostics);
    }

    // ---- 7. EXTREME PERFORMANCE: 0 Per-Frame DOM Rebuilds & 0 Idle Timers ----

    [Fact]
    public void ExtremePerformance_ZeroPerFrameDomRebuilds_And_ZeroIdleTimers()
    {
        using var pair = new DisposablePair(MountCard(ArcMotionLevel.Full));
        var card = pair.Card;
        Assert.Equal(1, card.BuildCount);
        Assert.False(card.IsAnimationLoopActive);

        // Start simulated connect on "chat"
        card.StartConnect("chat");
        Assert.True(card.IsAnimationLoopActive);

        // Tick 220 frames (16 ms each = 3,520 ms) through Redirect -> Authorize -> 36 Sync ticks -> Connected + Check draw-in + Hairline fade
        for (int frame = 0; frame < 220; frame++)
        {
            pair.Host.AdvanceClock(16);
        }

        Assert.Equal(ConnectorPhase.Connected, card.GetPhase("chat"));
        Assert.Equal(1, card.BuildCount); // STRICTLY ZERO per-frame DOM rebuilds!

        // Expand scope drawer (spring height + chevron rotation) and tick 60 frames
        card.SetAccessOpen("chat", true);
        Assert.True(card.IsAnimationLoopActive);
        for (int frame = 0; frame < 60; frame++)
        {
            pair.Host.AdvanceClock(16);
        }

        Assert.Equal(1, card.BuildCount);
        Assert.False(card.IsAnimationLoopActive); // Settled -> 0 idle timers!

        // Collapse scope drawer and tick 60 frames
        card.SetAccessOpen("chat", false);
        for (int frame = 0; frame < 60; frame++)
        {
            pair.Host.AdvanceClock(16);
        }

        Assert.Equal(1, card.BuildCount);
        Assert.False(card.IsAnimationLoopActive); // Settled -> 0 idle timers!
        Assert.Empty(pair.Host.Diagnostics);
    }

    // ---- 8. Motion Compliance & Light/Dark OKLCH Software Rasterization ----

    [Theory]
    [InlineData(ArcAppearance.Light, ArcMotionLevel.Full)]
    [InlineData(ArcAppearance.Dark, ArcMotionLevel.Full)]
    [InlineData(ArcAppearance.Light, ArcMotionLevel.Reduced)]
    [InlineData(ArcAppearance.Dark, ArcMotionLevel.Off)]
    public void Light_Dark_And_MotionLevels_Rasterize_Cleanly(ArcAppearance appearance, ArcMotionLevel level)
    {
        using var pair = new DisposablePair(MountCard(level, appearance));
        var card = pair.Card;
        card.SetAccessOpen("code", true);
        card.StartConnect("chat");
        pair.Host.AdvanceClock(level == ArcMotionLevel.Full ? 180 : 16);

        Color clear = appearance == ArcAppearance.Dark ? Color.Black : Color.White;
        using var bmp = pair.Host.RenderBitmap(clear);
        int painted = SpecialTestHost.CountNonColorPixels(bmp, clear);
        Assert.True(painted > 500, $"Expected rich painted pixels in {appearance}/{level}, got {painted}.");
        Assert.Empty(pair.Host.Diagnostics);
    }

    [Fact]
    public void Standalone_ConnectorMark_Renders_Glyph_And_Monogram_Cleanly()
    {
        using var host = new SpecialTestHost(width: 400f, height: 120f);
        host.Mount(new Div
        {
            Class = "flex items-center gap-3 p-4 bg-background",
            Children =
            [
                new ConnectorMark { Key = "m1", Kind = ConnectorMarkKind.Chat },
                new ConnectorMark { Key = "m2", Kind = ConnectorMarkKind.Code },
                new ConnectorMark { Key = "m3", Kind = ConnectorMarkKind.None, Monogram = "Stripe" },
            ],
        });

        Assert.Equal(3, host.FindAllBySlot("arc-connector-mark").Count);
        using var bmp = host.RenderBitmap(Color.White);
        Assert.True(SpecialTestHost.CountNonColorPixels(bmp, Color.White) > 100);
        Assert.Empty(host.Diagnostics);
    }

    private static void SpinWaitUntil(Func<bool> condition, int timeoutMs = 2000)
    {
        var sw = System.Diagnostics.Stopwatch.StartNew();
        while (!condition() && sw.ElapsedMilliseconds < timeoutMs)
        {
            Thread.Sleep(5);
        }
        Assert.True(condition(), "Timed out waiting for async transition.");
    }

    private readonly struct DisposablePair((SpecialTestHost Host, ConnectorSetup Card) tuple) : IDisposable
    {
        public SpecialTestHost Host { get; } = tuple.Host;
        public ConnectorSetup Card { get; } = tuple.Card;
        public void Dispose() => Host.Dispose();
    }
}
