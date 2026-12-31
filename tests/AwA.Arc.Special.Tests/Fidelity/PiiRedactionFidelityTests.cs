using System;
using System.Collections.Generic;
using System.Linq;
using AwA.Arc;
using AwA.Arc.Special.Ai;
using AwAUI;
using AwAUI.UI;

namespace AwA.Arc.Special.Tests.Fidelity;

/// <summary>
/// 1:1 Fidelity and extreme-performance verification suite for <see cref="PiiRedaction"/>
/// against official <c>TKCode.Arc.Special.Ai.PiiRedaction</c>.
/// </summary>
[Collection("SpecialTheme")]
public sealed partial class PiiRedactionFidelityTests
{
    private readonly struct MountedPair(SpecialTestHost host, PiiRedaction card) : IDisposable
    {
        public SpecialTestHost Host { get; } = host;
        public PiiRedaction Card { get; } = card;

        public void Deconstruct(out SpecialTestHost host, out PiiRedaction card)
        {
            host = Host;
            card = Card;
        }

        public void Dispose() => Host.Dispose();
    }

    private static MountedPair MountCard(
        ArcMotionLevel level = ArcMotionLevel.Full,
        ArcAppearance appearance = ArcAppearance.Light,
        float width = 760f,
        float height = 900f,
        Action<PiiRedaction>? setup = null)
    {
        var host = new SpecialTestHost(width: width, height: height);
        ArcThemeManager.Apply(ArcThemeState.Default with { Appearance = appearance, MotionLevel = level });
        PiiRedaction? mounted = null;
        var card = new PiiRedaction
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
        return new MountedPair(host, mounted!);
    }

    // ---- 1. Pure Zero-Reflection [GeneratedRegex] PiiRedactor Parity ----

    [Fact]
    public void PiiRedactor_DetectsAllCategories_Deduplicates_And_Restores_1To1()
    {
        const string text =
            "Hi, I'm Clara Chen. Email clara.chen@acme.io or call +1 415-555-0192. " +
            "Card 4532-0151-1283-0366, SSN 123-45-6789, key sk-live-9f8a7b6c5d4e3f2a1b0c, host 10.42.18.94 on 2026-12-10. " +
            "Repeat: CLARA.CHEN@ACME.IO.";

        var matches = PiiRedactor.Detect(text);
        var result = PiiRedactor.Redact(text, matches);

        Assert.Contains("[NAME_1]", result.SafePrompt, StringComparison.Ordinal);
        Assert.Contains("[EMAIL_1]", result.SafePrompt, StringComparison.Ordinal);
        Assert.Contains("[PHONE_1]", result.SafePrompt, StringComparison.Ordinal);
        Assert.Contains("[CARD_1]", result.SafePrompt, StringComparison.Ordinal);
        Assert.Contains("[SSN_1]", result.SafePrompt, StringComparison.Ordinal);
        Assert.Contains("[APIKEY_1]", result.SafePrompt, StringComparison.Ordinal);
        Assert.Contains("[IP_1]", result.SafePrompt, StringComparison.Ordinal);

        // ISO date must NOT be falsely detected as phone
        Assert.Contains("2026-12-10", result.SafePrompt, StringComparison.Ordinal);

        // Repeated email (case-insensitive) reuses EMAIL_1 rather than creating EMAIL_2
        Assert.DoesNotContain("[EMAIL_2]", result.SafePrompt, StringComparison.Ordinal);
        Assert.Equal(2, result.Entities.Count(e => e.Token == "EMAIL_1"));

        // Luhn check
        Assert.True(PiiRedactor.PassesLuhn("4532-0151-1283-0366"));
        Assert.False(PiiRedactor.PassesLuhn("4532-0151-1283-0367"));

        // Restore with ranges leaves unknown tokens intact
        string raw = "Confirmed for [NAME_1] ([EMAIL_1], [IP_1]) with unknown [EMAIL_9].";
        string restored = PiiRedactor.RestoreWithRanges(raw, result.Entities, out var ranges);
        Assert.Contains("Clara Chen", restored, StringComparison.Ordinal);
        Assert.Contains("clara.chen@acme.io", restored, StringComparison.Ordinal);
        Assert.Contains("10.42.18.94", restored, StringComparison.Ordinal);
        Assert.Contains("[EMAIL_9]", restored, StringComparison.Ordinal);
        Assert.Equal(3, ranges.Count);

        // StreamChunks deterministic 3-6 word splitting
        var chunks = PiiRedactor.StreamChunks(raw);
        Assert.True(chunks.Count >= 2);
        Assert.Equal(raw.Length, chunks[^1]);
    }

    // ---- 2. Full Scan -> Send -> Stream -> Restore Lifecycle & 0 Per-Frame DOM Rebuilds ----

    [Fact]
    public void DuplicateCharge_ScansThenRestoresAllFourValues_AndStopsForTheReader()
    {
        using var pair = MountCard(width: 392, setup: card =>
        {
            card.Simulation = PiiRedactionSimulation.CreateDuplicateCharge();
            card.AutoPlay = true;
            card.ShowCopyButton = false;
        });
        var (host, card) = pair;
        for (int i = 0; i < 360 && card.Phase != PiiRedactionPhase.Done; i++) host.AdvanceClock(16);
        Assert.Equal(PiiRedactionPhase.Done, card.Phase);
        Assert.Equal(4, card.Entities.Count);
        foreach (var entity in card.Entities)
        {
            Assert.Contains(entity.Placeholder, card.SafePrompt!);
            Assert.DoesNotContain(entity.Value, card.SafePrompt!);
            Assert.Contains(entity.Value, card.Reply!);
        }
        card.ToggleShowOriginal();
        for (int i = 0; i < 210; i++) host.AdvanceClock(16);
        Assert.True(card.IsShowingOriginal);
        Assert.Equal(PiiRedactionPhase.Done, card.Phase);
        Assert.Empty(host.Diagnostics);
    }

    private static void DuplicateCharge(PiiRedaction card)
    {
        card.Simulation = PiiRedactionSimulation.CreateDuplicateCharge();
        card.Labels = PiiRedactionLabels.DuplicateCharge;
        card.AutoPlay = true;
        card.ShowCopyButton = false;
    }

    [Theory]
    [InlineData(304, 2, 44, true)]
    [InlineData(372, 2, 44, false)]
    [InlineData(599, 4, 32, false)]
    public void DuplicateCharge_AllPhasesKeepVisibleStatusAndResponsiveActions(
        int width, int columns, int buttonHeight, bool stacked)
    {
        using var pair = MountCard(width: width + 32, height: 1440, setup: DuplicateCharge);
        var (host, card) = pair;
        var status = host.FindBySlot("arc-pii-redaction-status")!;
        var send = host.FindBySlot("arc-pii-redaction-send")!;
        var grid = host.FindAllBySlot("arc-pii-redaction-cell");
        host.Frame();
        var bounds = host.FindBySlot("arc-pii-redaction")!.GetBoundingClientRect();
        Assert.Equal(width, bounds.Width);
        Assert.Equal(columns, grid.Count(c => c.GetBoundingClientRect().Top == grid[0].GetBoundingClientRect().Top));
        var phases = new HashSet<PiiRedactionPhase>();
        for (int i = 0; i <= 375; i++)
        {
            host.AdvanceClock(16);
            if (!phases.Add(card.Phase)) continue;
            var label = status.GetBoundingClientRect();
            var button = send.GetBoundingClientRect();
            Assert.Equal(19, label.Height);
            Assert.True(label.Width >= 120);
            Assert.Equal(buttonHeight, button.Height);
            Assert.Equal(stacked, label.Bottom <= button.Top);
            Assert.True(stacked || label.Right <= button.Left);
            Assert.True(bounds.Right > button.Right);
        }
        Assert.Contains(PiiRedactionPhase.Idle, phases);
        Assert.Contains(PiiRedactionPhase.Streaming, phases);
        Assert.Contains(PiiRedactionPhase.Done, phases);
        Assert.Contains("Reply restored", status.GetAttribute("aria-label"));
        Assert.Equal(1, card.BuildCount);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void DuplicateCharge_ManualStopsResetAndRunAgainPreserveTheChosenView()
    {
        using var pair = MountCard(width: 631, setup: DuplicateCharge);
        var (host, card) = pair;
        var primary = host.FindBySlot("arc-pii-redaction-send")!;
        host.Click(primary);
        host.AdvanceClock(100);
        host.Click(primary);
        Assert.Equal(PiiRedactionPhase.Idle, card.Phase);
        Assert.Equal("Scan stopped", card.StatusText);
        var toggle = host.FindBySlot("arc-pii-redaction-toggle")!;
        var reset = host.FindBySlot("arc-pii-redaction-reset")!;
        Assert.False(toggle.IsTabStop);
        Assert.False(reset.IsTabStop);

        host.Click(primary);
        for (int i = 0; i < 90; ++i) host.AdvanceClock(16);
        Assert.Equal(PiiRedactionPhase.Redacted, card.Phase);
        Assert.True(toggle.IsTabStop);
        Assert.True(reset.IsTabStop);
        host.Click(primary);
        host.AdvanceClock(100);
        host.Click(primary);
        Assert.Equal("Stopped. No reply was shown", card.StatusText);
        Assert.Null(card.Reply);
        host.Click(host.FindBySlot("arc-pii-redaction-toggle")!);
        host.Click(primary);
        for (int i = 0; i < 210; ++i) host.AdvanceClock(16);
        Assert.Equal(PiiRedactionPhase.Done, card.Phase);
        host.Click(primary);
        for (int i = 0; i < 210; ++i) host.AdvanceClock(16);
        Assert.Equal(PiiRedactionPhase.Redacted, card.Phase);
        Assert.True(card.IsShowingOriginal);
        host.Click(host.FindBySlot("arc-pii-redaction-reset")!);
        host.Frame();
        Assert.Same(host.FindBySlot("arc-pii-redaction-input"), host.Focused);
        Assert.False(toggle.IsTabStop);
        Assert.False(reset.IsTabStop);
        Assert.Equal(PiiRedactionPhase.Idle, card.Phase);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void DuplicateCharge_InlineHitTargetsExcludePlaceholderTextTypedByTheUser()
    {
        const string message = "Keep [NAME_1] and ask Sofia Ramirez for an update.";
        using var pair = MountCard(ArcMotionLevel.Off, width: 336, setup: card =>
        {
            DuplicateCharge(card);
            card.AutoPlay = false;
            card.Message = message;
        });
        var (host, card) = pair;
        using var bitmap = host.RenderBitmap();
        Assert.Equal("Keep [NAME_1] and ask [NAME_2] for an update.", card.SafePrompt);
        Assert.Equal(message, PiiRedactor.Restore(card.SafePrompt, card.Entities));
        var engine = card.MessageEngine;
        Assert.NotEmpty(engine.EntityHitRects);
        Assert.All(engine.EntityHitRects, rect => Assert.Equal(0, rect.EntityIndex));
        var local = engine.EntityHitRects[0].Bounds.Center;
        var box = host.FindBySlot("arc-pii-redaction-message")!.GetBoundingClientRect();
        host.ClickAt(new Point(box.X + local.X, box.Y + local.Y));
        Assert.Equal(0, card.PeekedEntityIndex);
        host.AdvanceClock(2600);
        Assert.Equal(-1, card.PeekedEntityIndex);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void FullLifecycle_FlowDots_Streaming_Restore_And_ZeroDomRebuilds()
    {
        var phases = new List<PiiRedactionPhase>();
        PiiRedactionResult? redactedResult = null;
        PiiReplyRestoredInfo? restoredInfo = null;

        using var pair = MountCard(setup: c =>
        {
            c.Simulation = PiiRedactionSimulation.CreateDefault();
            c.InitialPhase = PiiRedactionPhase.Idle;
            c.OnPhaseChanged = p => phases.Add(p);
            c.OnRedacted = r => redactedResult = r;
            c.OnReplyRestoredDetail = info => restoredInfo = info;
        });
        var (host, card) = pair;

        Assert.Equal(1, card.BuildCount);
        Assert.Equal(PiiRedactionPhase.Idle, card.Phase);
        Assert.False(card.HasActiveLoop);

        // 1. Trigger Scan via primary button
        host.Click(host.FindBySlot("arc-pii-redaction-send")!);
        Assert.Equal(PiiRedactionPhase.Scanning, card.Phase);
        Assert.True(card.HasActiveLoop);

        // Advance through staggered mark tints (4 entities * 120ms + 160ms + safety) -> ~50 frames
        for (int i = 0; i < 60; i++)
        {
            host.AdvanceClock(16);
        }
        Assert.Equal(PiiRedactionPhase.Redacted, card.Phase);
        Assert.NotNull(redactedResult);
        Assert.Equal(4, card.MaskedCount);
        Assert.Equal(4, card.Entities.Count);
        Assert.Equal(PiiRedactionCellKind.Found, card.CellEngine(PiiType.Name).Kind);
        Assert.Equal(PiiRedactionCellKind.Found, card.CellEngine(PiiType.Email).Kind);
        Assert.Equal(PiiRedactionCellKind.Found, card.CellEngine(PiiType.Phone).Kind);
        Assert.Equal(PiiRedactionCellKind.Found, card.CellEngine(PiiType.Card).Kind);

        // 2. Trigger Send via primary button
        host.Click(host.FindBySlot("arc-pii-redaction-send")!);
        Assert.Equal(PiiRedactionPhase.Sending, card.Phase);
        Assert.True(card.FlowEngine.OutDotVisible);

        // Advance 200+ frames through Sending -> Thinking -> Streaming -> Restoring -> Done
        bool sawThinking = false;
        bool sawStreaming = false;
        bool sawRestoring = false;
        for (int i = 0; i < 240; i++)
        {
            host.AdvanceClock(16);
            if (card.Phase == PiiRedactionPhase.Thinking) sawThinking = true;
            if (card.Phase == PiiRedactionPhase.Streaming) sawStreaming = true;
            if (card.Phase == PiiRedactionPhase.Restoring) sawRestoring = true;
        }

        Assert.True(sawThinking);
        Assert.True(sawStreaming);
        Assert.True(sawRestoring);
        Assert.Equal(PiiRedactionPhase.Done, card.Phase);
        Assert.NotNull(restoredInfo);
        Assert.True(restoredInfo!.Value.IsSimulated);
        Assert.Contains("Clara Chen", card.Reply!, StringComparison.Ordinal);
        Assert.Contains("clara.chen@acme.io", card.Reply!, StringComparison.Ordinal);
        Assert.DoesNotContain("[NAME_1]", card.Reply!, StringComparison.Ordinal);

        // Let fades settle and verify zero idle timers + STRICTLY 0 per-frame DOM rebuilds!
        for (int i = 0; i < 30; i++) host.AdvanceClock(16);
        Assert.False(card.HasActiveLoop);
        Assert.Equal(1, card.BuildCount);
        Assert.Empty(host.Diagnostics);
    }

    // ---- 3. Category Filter Toggles, Black-Bar Wipe, Show Original, Click-to-Peek & Copy Morph ----

    [Fact]
    public void CategoryFilter_MaskStyle_Peek_And_CopyMorph_ZeroDomRebuilds()
    {
        string? copiedText = null;
        using var pair = MountCard(setup: c =>
        {
            c.Simulation = PiiRedactionSimulation.CreateSecurityIncident();
            c.ShowExtendedCategories = true;
            c.OnCopy = text => copiedText = text;
        });
        var (host, card) = pair;

        Assert.Equal(1, card.BuildCount);
        Assert.Equal(PiiRedactionPhase.Redacted, card.Phase);
        int initialCount = card.MaskedCount;
        Assert.True(initialCount >= 5); // Name, Email, ApiKey, IpAddress, Ssn

        // Toggle off ApiKey category via cell click
        var cells = host.FindAllBySlot("arc-pii-redaction-cell");
        Assert.Equal(7, cells.Count);
        var apiKeyCell = cells[(int)PiiType.ApiKey];
        host.Click(apiKeyCell);
        Assert.False(card.IsCategoryEnabled(PiiType.ApiKey));
        Assert.Equal(PiiRedactionCellKind.Disabled, card.CellEngine(PiiType.ApiKey).Kind);
        Assert.Equal(initialCount - 1, card.MaskedCount);
        Assert.Contains("sk-live-9f8a7b6c5d4e3f2a1b0c", card.SafePrompt!, StringComparison.Ordinal);

        // Re-enable ApiKey
        host.Click(apiKeyCell);
        Assert.True(card.IsCategoryEnabled(PiiType.ApiKey));
        Assert.Equal(initialCount, card.MaskedCount);
        Assert.Contains("[APIKEY_1]", card.SafePrompt!, StringComparison.Ordinal);

        // Switch to BlackBar wipe-over and animate wipe
        card.SetMaskStyle(PiiMaskStyle.BlackBar);
        Assert.Equal(PiiMaskStyle.BlackBar, card.CurrentMaskStyle);
        for (int i = 0; i < 20; i++) host.AdvanceClock(16);
        Assert.True(card.MessageEngine.WipeProgress >= 0.99);

        // Click-to-temporarily-peek entity 0, then verify auto re-mask after 2.4s
        Assert.True(card.PeekEntity(0));
        Assert.Equal(0, card.PeekedEntityIndex);
        host.AdvanceClock(500);
        Assert.Equal(0, card.PeekedEntityIndex);
        for (int i = 0; i < 160; i++) host.AdvanceClock(16);
        Assert.Equal(-1, card.PeekedEntityIndex);

        // Toggle Show original switch
        host.Click(host.FindBySlot("arc-pii-redaction-toggle")!);
        Assert.True(card.IsShowingOriginal);
        for (int i = 0; i < 20; i++) host.AdvanceClock(16);
        Assert.True(card.MessageEngine.OriginalOpacity >= 0.99);

        // Copy redacted text -> Check morph -> settles back after 1.6s
        var clipboard = new AiTestClipboard();
        host.Root.Input.Clipboard = clipboard;
        host.Click(host.FindBySlot("arc-pii-redaction-copy")!);
        Assert.Equal(copiedText, clipboard.Text);
        Assert.NotNull(copiedText);
        Assert.Contains("[EMAIL_1]", copiedText!, StringComparison.Ordinal);
        Assert.True(card.IsCopied);
        for (int i = 0; i < 15; i++) host.AdvanceClock(16);
        Assert.True(card.CopyMorphProgress > 0.7);
        for (int i = 0; i < 130; i++) host.AdvanceClock(16);
        Assert.False(card.IsCopied);
        Assert.True(card.CopyMorphProgress < 0.05);
        Assert.False(card.HasActiveLoop);
        Assert.Equal(1, card.BuildCount);
        Assert.Empty(host.Diagnostics);
    }

    // ---- 4. Stop, Reset, Error/Retry, AutoPlay & Motion Compliance ----

    [Fact]
    public void Stop_Reset_ErrorRetry_AutoPlay_And_MotionCompliance()
    {
        // Reduced motion completes Send -> Done without dot travel wait
        using (var pair = MountCard(level: ArcMotionLevel.Reduced))
        {
            var (host, card) = pair;
            card.Send();
            Assert.Equal(PiiRedactionPhase.Thinking, card.Phase);
            Assert.False(card.FlowEngine.OutDotVisible);
            for (int i = 0; i < 70; i++) host.AdvanceClock(16);
            Assert.Equal(PiiRedactionPhase.Done, card.Phase);
            Assert.Equal(1, card.BuildCount);
            Assert.Empty(host.Diagnostics);
        }

        // Off motion snaps immediately
        using (var pair = MountCard(level: ArcMotionLevel.Off))
        {
            var (host, card) = pair;
            card.ToggleShowOriginal();
            Assert.Equal(1.0, card.MessageEngine.OriginalOpacity);
            Assert.Equal(0.0, card.MessageEngine.RedactedOpacity);
            Assert.False(card.HasActiveLoop);
            Assert.Equal(1, card.BuildCount);
        }

        // Error + Retry + Stop + Reset
        using (var pair = MountCard(setup: c => c.InitialPhase = PiiRedactionPhase.Idle))
        {
            var (host, card) = pair;
            card.ForceNextScanFail = true;
            card.Scan();
            Assert.Equal(PiiRedactionPhase.Error, card.Phase);
            Assert.Equal("Retry", card.PrimaryLabelText);

            // Retry scan succeeds
            host.Click(host.FindBySlot("arc-pii-redaction-send")!);
            for (int i = 0; i < 60; i++) host.AdvanceClock(16);
            Assert.Equal(PiiRedactionPhase.Redacted, card.Phase);

            // Send then Stop returns to Redacted
            card.Send();
            Assert.Equal(PiiRedactionPhase.Sending, card.Phase);
            card.Stop();
            Assert.Equal(PiiRedactionPhase.Redacted, card.Phase);

            // Reset returns to Idle
            host.Click(host.FindBySlot("arc-pii-redaction-reset")!);
            Assert.Equal(PiiRedactionPhase.Idle, card.Phase);
            Assert.Equal(1, card.BuildCount);
            Assert.Empty(host.Diagnostics);
        }

        // AutoPlay starts automatically and stops on user TakeOver
        using (var pair = MountCard(setup: c => c.AutoPlay = true))
        {
            var (host, card) = pair;
            Assert.Equal(PiiRedactionPhase.Idle, card.Phase);
            Assert.True(card.IsAutoPlaying);
            for (int i = 0; i < 90; i++) host.AdvanceClock(16);
            Assert.NotEqual(PiiRedactionPhase.Idle, card.Phase);
            card.Stop();
            Assert.True(card.HasTakenOver);
            Assert.False(card.IsAutoPlaying);
            Assert.Equal(1, card.BuildCount);
        }
    }

    // ---- 5. Responsive Breakpoints, Light/Dark OKLCH Rendering & Unmount Cleanup ----

    [Fact]
    public void ResponsiveBreakpoints_LightAndDarkRender_And_UnmountStopsTimer()
    {
        foreach (var appearance in new[] { ArcAppearance.Light, ArcAppearance.Dark })
        {
            using var pair = MountCard(appearance: appearance, setup: c =>
            {
                c.Simulation = PiiRedactionSimulation.CreateDefault();
            });
            var (host, card) = pair;

            card.ContainerWidthOverride = 480;
            Assert.True(card.IsNarrow);
            Assert.False(card.IsCompact);

            card.ContainerWidthOverride = 360;
            Assert.True(card.IsNarrow);
            Assert.True(card.IsCompact);

            card.ContainerWidthOverride = 640;
            Assert.False(card.IsNarrow);
            Assert.False(card.IsCompact);

            Color bg = appearance == ArcAppearance.Dark ? Color.Black : Color.White;
            using var bmp = host.RenderBitmap(bg);
            Assert.True(SpecialTestHost.CountNonColorPixels(bmp, bg) > 400);
            Assert.Equal(1, card.BuildCount);
            Assert.Empty(host.Diagnostics);
        }

        // Unmount during active animation must dispose timer cleanly
        var unmountHost = new SpecialTestHost();
        PiiRedaction? live = null;
        unmountHost.Mount(new PiiRedaction { AutoPlay = true, OnReady = c => live = c });
        Assert.NotNull(live);
        Assert.True(live!.HasActiveLoop);
        unmountHost.Dispose();
        Assert.False(live.HasActiveLoop);
    }
}
