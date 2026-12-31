using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using AwA.Arc;
using AwA.Arc.Special.Ai;
using AwAUI;
using AwAUI.UI;

namespace AwA.Arc.Special.Tests.Fidelity;

/// <summary>
/// 1:1 Fidelity and extreme-performance verification suite for <see cref="ProviderKeys"/>
/// against official <c>TKCode.Arc.Special.Ai.ProviderKeys</c>:
/// <list type="bullet">
///   <item>Format validation &amp; masking parity (<see cref="ProviderKeyProvider.CheckFormat"/>, <see cref="ProviderKey.Mask"/>, <see cref="ProviderKeysLabels.Ago"/>).</item>
///   <item>Timed 5-second reveal with draining hairline countdown ring, manual toggle, auto-mask, and server-only (<c>Value = null</c>) disabling.</item>
///   <item>One-click copy with 1.5 s check morph and audit callback.</item>
///   <item>Async status retest with 270° spinner, <see cref="ProviderKeysSimulation"/>, custom <see cref="ProviderKeys.TestKey"/>, and explicit <c>NoKeyTest</c> failure.</item>
///   <item>Inline Add/Rotate spring drawer with live prefix/character/length validation, verification spinner, animated Connected check draw-in + 650 ms hold, rotation preserving old key until hold ends, rejection handling, and Cancel abort.</item>
///   <item>Remove &amp; Undo with draining countdown ring, restoration without firing <see cref="ProviderKeys.OnKeyRemoved"/>, and final commit on window expiry or unmount.</item>
///   <item>Extreme performance: strictly 0 per-frame DOM rebuilds (<c>BuildCount == 1</c>) across 180+ frames of animations, zero idle timers when settled or unmounted.</item>
///   <item>Full / Reduced / Off motion compliance and Light / Dark OKLCH software rendering parity.</item>
/// </list>
/// </summary>
[Collection("SpecialTheme")]
public sealed partial class ProviderKeysFidelityTests
{
    private readonly struct MountedPair(SpecialTestHost host, ProviderKeys card) : IDisposable
    {
        public SpecialTestHost Host { get; } = host;
        public ProviderKeys Card { get; } = card;
        public void Deconstruct(out SpecialTestHost host, out ProviderKeys card)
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
        float height = 720f,
        Action<ProviderKeys>? setup = null)
    {
        var host = new SpecialTestHost(width: width, height: height);
        ArcThemeManager.Apply(ArcThemeState.Default with { Appearance = appearance, MotionLevel = level });
        ProviderKeys? mounted = null;
        var card = new ProviderKeys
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

    [Theory]
    [InlineData(599, false)]
    [InlineData(360, true)]
    [InlineData(304, true)]
    [InlineData(270, true)]
    public void Example_OpensFirstUnsetProvider_AndWaitsForSimulatedConnection(float width, bool narrow)
    {
        using var host = new SpecialTestHost(width: width, height: 1200);
        var card = ProviderKeys.CreateExample();
        host.Mount(card);
        Assert.Equal(narrow, card.IsNarrow);
        Assert.Equal(5, card.Rows.Count);
        Assert.Equal("sk-ant-••••4f2a", card.Rows[0].ShownKey);
        Assert.Equal("Rejected 3 days ago", card.Rows[3].ShownMeta);
        var row = card.Rows[4];
        Assert.Equal("Get one at console.x.ai", row.ShownKey);
        host.Click(host.FindAllBySlot("arc-provider-keys-add-first")[0]);
        host.AdvanceClock(500);
        Assert.Equal(ProviderKeysFormPhase.Editing, row.FormPhase);
        host.Click(host.FindAllBySlot("arc-provider-keys-sample")[4]);
        Assert.Equal("Format looks right", row.ShownHelper);
        Assert.Equal(row.DraftKey, Assert.IsType<InputElement>(row.InputRef.Current).Value);
        var save = host.FindAllBySlot("arc-provider-keys-save")[4];
        var sample = host.FindAllBySlot("arc-provider-keys-sample")[4];
        var drawerBounds = row.FormDrawerRef.Current!.GetBoundingClientRect();
        var saveBounds = save.GetBoundingClientRect();
        var sampleBounds = sample.GetBoundingClientRect();
        Assert.True(saveBounds.Right <= drawerBounds.Right && saveBounds.Bottom <= drawerBounds.Bottom,
            $"Save {saveBounds}, sample {sampleBounds}, drawer {drawerBounds}");
        host.Click(save);
        Assert.Equal(ProviderKeysFormPhase.Testing, row.FormPhase);
        host.AdvanceClock(950);
        Assert.Equal(ProviderKeysFormPhase.Connected, row.FormPhase);
        Assert.Null(row.Key);
        host.AdvanceClock(2200);
        Assert.Equal(ProviderKeysFormPhase.Closed, row.FormPhase);
        Assert.Equal("xai-••••FmFw", row.ShownKey);
        Assert.Equal("Not used yet", row.ShownMeta);
        Assert.False(card.HasActiveTimer);
        Assert.Empty(host.Diagnostics);
    }

    [Theory]
    [InlineData(304, 659, 40)]
    [InlineData(554, 659, 40)]
    [InlineData(555, 627, 32)]
    [InlineData(561, 627, 32)]
    [InlineData(562, 427, 32)]
    [InlineData(599, 427, 32)]
    public void Example_Adapts_Rows_And_Returns_Focus_To_The_Trigger(int width, int height, int targetSize)
    {
        using var host = new SpecialTestHost(width: width, height: 1200);
        var card = ProviderKeys.CreateExample();
        host.Mount(card);
        var row = card.Rows[0];
        var reveal = row.RevealBtnRef.Current!;
        Assert.Equal(height, host.FindBySlot("arc-provider-keys")!.GetBoundingClientRect().Height);
        Assert.Equal(targetSize, reveal.GetBoundingClientRect().Width);
        var status = row.StatusBtnRef.Current!.GetBoundingClientRect();
        Assert.InRange(status.Top, row.RowRootRef.Current!.GetBoundingClientRect().Top, reveal.GetBoundingClientRect().Top);
        if (card.IsNarrow)
        {
            Assert.True(status.Bottom <= reveal.GetBoundingClientRect().Top);
            Assert.True(row.MetaSurfaceRef.Current!.GetBoundingClientRect().Right <= reveal.GetBoundingClientRect().Left);
        }
        host.Click(reveal);
        Assert.True(row.IsRevealed);
        Assert.Equal("Hide the Anthropic key", reveal.GetAttribute("aria-label"));
        var rotate = row.RotateBtnRef.Current!;
        host.Click(rotate);
        host.AdvanceClock(420);
        Assert.Same(row.InputRef.Current, host.Focused);
        Assert.Equal(row.HelperSurfaceRef.Current!.Id, row.InputRef.Current!.GetAttribute("aria-describedby"));
        host.KeyDown(row.InputRef.Current!, "Escape");
        host.AdvanceClock(420);
        Assert.Equal(ProviderKeysFormPhase.Closed, row.FormPhase);
        Assert.Same(rotate, host.Focused);
        host.Click(row.RemoveBtnRef.Current!);
        Assert.Same(row.UndoBtnRef.Current, host.Focused);
        host.Click(row.UndoBtnRef.Current!);
        Assert.Same(row.RemoveBtnRef.Current, host.Focused);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void Example_RotationPreservesOldValueUntilCommit_AndRemovalCanBeUndone()
    {
        using var host = new SpecialTestHost(width: 599, height: 900);
        var card = ProviderKeys.CreateExample();
        host.Mount(card);
        var row = card.Rows[0];
        var old = row.Key;
        host.Click(host.FindAllBySlot("arc-provider-keys-rotate")[0]);
        host.AdvanceClock(650);
        Assert.Contains("Replaces sk-ant-••••4f2a", row.ShownHelper);
        host.Click(host.FindAllBySlot("arc-provider-keys-sample")[0]);
        host.Click(host.FindAllBySlot("arc-provider-keys-save")[0]);
        host.AdvanceClock(1100);
        Assert.Same(old, row.Key);
        host.AdvanceClock(2100);
        Assert.Equal("sk-ant-••••FmFw", row.ShownKey);
        var rotated = row.Key;
        host.Click(host.FindAllBySlot("arc-provider-keys-remove")[0]);
        Assert.Equal("Removed just now", row.ShownMeta);
        host.AdvanceClock(1100);
        host.Click(host.FindAllBySlot("arc-provider-keys-undo")[0]);
        host.AdvanceClock(600);
        Assert.Same(rotated, row.Key);
        Assert.False(card.HasActiveTimer);
        Assert.Empty(host.Diagnostics);
    }

    // ---- 1. Format Validation, Masking & Relative Time Parity ----

    [Fact]
    public void CheckFormat_Mask_And_Ago_Match_Official()
    {
        var openai = new ProviderKeyProvider("openai", "OpenAI", "sk-", 20);
        Assert.Equal(ProviderKeyFormat.Empty, openai.CheckFormat(""));
        Assert.Equal(ProviderKeyFormat.Empty, openai.CheckFormat("   "));
        Assert.Equal(ProviderKeyFormat.WrongPrefix, openai.CheckFormat("pk-12345678901234567890"));
        // Partial prefix while still typing is TooShort, not WrongPrefix
        Assert.Equal(ProviderKeyFormat.TooShort, openai.CheckFormat("sk"));
        Assert.Equal(ProviderKeyFormat.BadCharacters, openai.CheckFormat("sk-abc def 123456789012"));
        Assert.Equal(ProviderKeyFormat.TooShort, openai.CheckFormat("sk-12345"));
        Assert.Equal(ProviderKeyFormat.Valid, openai.CheckFormat("sk-proj_1234.5678-90abcdef"));

        var key = new ProviderKey("openai", ProviderKeyStatus.Connected, "sk-proj-arc8f2a9c4d1e7b0934f2a", "4f2a");
        Assert.Equal("sk-••••4f2a", ProviderKey.Mask(key, openai));

        Assert.Equal("just now", ProviderKeysLabels.Ago(TimeSpan.FromSeconds(15)));
        Assert.Equal("5 min ago", ProviderKeysLabels.Ago(TimeSpan.FromMinutes(5)));
        Assert.Equal("3 h ago", ProviderKeysLabels.Ago(TimeSpan.FromHours(3)));
        Assert.Equal("yesterday", ProviderKeysLabels.Ago(TimeSpan.FromDays(1)));
        Assert.Equal("4 days ago", ProviderKeysLabels.Ago(TimeSpan.FromDays(4)));
    }

    // ---- 2. Reveal Countdown Ring, Auto-Hide & Server-Only Keys ----

    [Fact]
    public void Reveal_Drains_Countdown_Ring_AutoHides_And_Respects_ServerOnly()
    {
        using var pair = MountCard(ArcMotionLevel.Full, setup: c =>
        {
            c.RevealDuration = TimeSpan.FromSeconds(2);
        });
        var (host, card) = pair;

        var openai = card.RowOf("openai")!;
        Assert.False(openai.IsRevealed);
        Assert.Equal("sk-••••4f2a", openai.ShownKey);

        // Click reveal button
        host.Click(host.FindAllBySlot("arc-provider-keys-reveal")[0]);
        Assert.True(openai.IsRevealed);
        Assert.Equal("sk-proj-arc8f2a9c4d1e7b0934f2a", openai.ShownKey);
        Assert.True(card.HasActiveTimer);
        Assert.Contains("OpenAI key shown for 2 seconds", card.LastAnnouncement);

        // Mid-way through reveal: countdown ring has drained partially
        host.AdvanceClock(1000);
        Assert.True(openai.IsRevealed);
        Assert.InRange(openai.RevealIconEngine.RingFraction, 0.25, 0.75);

        // After full duration: auto-masks and settles timer
        host.AdvanceClock(1400);
        Assert.False(openai.IsRevealed);
        Assert.Equal("sk-••••4f2a", openai.ShownKey);
        Assert.Contains("OpenAI key hidden", card.LastAnnouncement);
        Assert.False(card.HasActiveTimer);

        // Server-only keys (Value = null) cannot be revealed or copied
        card.Keys = ProviderKeysPresets.ServerOnlyKeys;
        var serverOpenAi = card.RowOf("openai")!;
        card.ToggleReveal(serverOpenAi);
        Assert.False(serverOpenAi.IsRevealed);
        Assert.Empty(host.Diagnostics);
    }

    // ---- 3. Copy Feedback Morph ----

    [Fact]
    public void Copy_Fires_Callback_Morphs_And_Reverts_Without_Rebuild()
    {
        string? copiedProvider = null;
        using var pair = MountCard(ArcMotionLevel.Full, setup: c =>
        {
            c.OnKeyCopied = id => copiedProvider = id;
        });
        var (host, card) = pair;
        int buildsBefore = card.BuildCount;

        host.Click(host.FindAllBySlot("arc-provider-keys-copy")[0]);
        Assert.Equal("openai", copiedProvider);
        Assert.Contains("OpenAI key copied", card.LastAnnouncement);
        Assert.True(card.HasActiveTimer);

        // Advance past 1.5 s copy morph + 160 ms swap
        host.AdvanceClock(1900);
        Assert.False(card.HasActiveTimer);
        Assert.Equal(buildsBefore, card.BuildCount);
        Assert.Empty(host.Diagnostics);
    }

    // ---- 4. Status Retest (Simulation, Custom TestKey, and NoKeyTest) ----

    [Fact]
    public void Retest_Runs_Spinner_And_Respects_Simulation_CustomTester_And_NoKeyTest()
    {
        var changes = new List<ProviderKeysChange>();
        using var pair = MountCard(ArcMotionLevel.Full, setup: c =>
        {
            c.Simulation = new ProviderKeysSimulation { Delay = TimeSpan.FromMilliseconds(320) };
            c.OnKeysChanged = e => changes.Add(e.Change);
        });
        var (host, card) = pair;

        // Retest invalid Google key via Simulation -> spins, then fails again with 401 Unauthorized
        var google = card.RowOf("google")!;
        Assert.Equal(ProviderKeyStatus.Invalid, google.Key!.Status);

        host.Click(host.FindAllBySlot("arc-provider-keys-status")[2]);
        Assert.True(google.IsRetesting);
        Assert.Equal("Testing", google.ShownStatus);

        host.AdvanceClock(160);
        Assert.True(google.StatusEngine.SpinnerAngleDegrees > 1.0);

        host.AdvanceClock(400);
        Assert.False(google.IsRetesting);
        Assert.Equal(ProviderKeyStatus.Invalid, google.Key!.Status);
        Assert.Equal("401 Unauthorized", google.ShownMeta);
        Assert.Contains("Simulated, nothing was sent.", card.LastAnnouncement);
        Assert.Contains(ProviderKeysChange.Retested, changes);

        // Explicit Simulation = null & TestKey = null -> fails with Labels.NoKeyTest
        card.Simulation = null;
        var openai = card.RowOf("openai")!;
        card.RetestRow(openai);
        Assert.Equal(ProviderKeyStatus.Invalid, openai.Key!.Status);
        Assert.Equal(ProviderKeysLabels.Default.NoKeyTest, openai.Key!.Error);

        // Custom TestKey succeeds -> restores Connected
        card.TestKey = static _ => Task.FromResult(ProviderKeyTestResult.Ok("verified"));
        card.RetestRow(openai);
        host.AdvanceClock(320);
        Assert.Equal(ProviderKeyStatus.Connected, openai.Key!.Status);
        Assert.Empty(host.Diagnostics);
    }

    // ---- 5. Inline Add & Rotate Form (Validation, Spinner, Connected Hold, Rejection, Cancel) ----

    [Fact]
    public void InlineForm_Validates_Verifies_HoldsConnected_Rotates_And_HandlesRejection()
    {
        ProviderKey? savedLegacy = null;
        ProviderKeySavedEventArgs? savedDetail = null;
        bool rejectNext = false;

        using var pair = MountCard(ArcMotionLevel.Full, setup: c =>
        {
            c.ConnectedHold = TimeSpan.FromMilliseconds(300);
            c.TestKey = _ => Task.FromResult(rejectNext
                ? ProviderKeyTestResult.Fail("401 Unauthorized")
                : ProviderKeyTestResult.Ok("12 models available"));
            c.OnKeySaved = k => savedLegacy = k;
            c.OnKeySavedDetail = e => savedDetail = e;
        });
        var (host, card) = pair;

        // Open Add form on unset Groq row
        var groq = card.RowOf("groq")!;
        Assert.Null(groq.Key);
        host.Click(host.FindAllBySlot("arc-provider-keys-add")[3]);
        Assert.Equal(ProviderKeysFormPhase.Editing, groq.FormPhase);
        Assert.Equal(ProviderKeySaveMode.Add, groq.FormMode);

        // Live validation: wrong prefix -> bad chars -> too short on submit -> valid
        card.HandleDraftInput(groq, "bad_prefix");
        Assert.Contains("Groq keys start with gsk_", groq.ShownHelper);

        card.HandleDraftInput(groq, "gsk_bad space!");
        Assert.Equal(ProviderKeysLabels.Default.BadCharacters, groq.ShownHelper);

        card.HandleDraftInput(groq, "gsk_short");
        card.SubmitForm(groq);
        Assert.Equal(ProviderKeysLabels.Default.TooShort, groq.ShownHelper);

        // Valid key, but tester rejects
        rejectNext = true;
        card.HandleDraftInput(groq, "gsk_1234567890abcdef123456");
        Assert.Equal(ProviderKeysLabels.Default.LooksRight, groq.ShownHelper);
        card.SubmitForm(groq);
        Assert.Equal(ProviderKeysFormPhase.Editing, groq.FormPhase);
        Assert.True(groq.FormErrorIsRejection);
        Assert.Equal("Rejected: 401 Unauthorized", groq.ShownHelper);

        // Now accept -> enters Connected hold (300 ms) -> commits key & closes drawer
        rejectNext = false;
        card.HandleDraftInput(groq, "gsk_9999999999abcdef999999");
        card.SubmitForm(groq);
        Assert.Equal(ProviderKeysFormPhase.Connected, groq.FormPhase);
        Assert.Equal("Connected · 12 models available", groq.ShownHelper);
        Assert.Null(groq.Key); // not swapped until Connected hold completes!

        host.AdvanceClock(400);
        Assert.Equal(ProviderKeysFormPhase.Closed, groq.FormPhase);
        Assert.NotNull(groq.Key);
        Assert.Equal(ProviderKeyStatus.Connected, groq.Key!.Status);
        Assert.Equal("9999", groq.Key!.DisplayLast4);
        Assert.NotNull(savedLegacy);
        Assert.NotNull(savedDetail);
        Assert.Equal(ProviderKeySaveMode.Add, savedDetail!.Mode);

        // Rotate existing OpenAI key -> old key remains until Connected hold finishes
        var openai = card.RowOf("openai")!;
        string oldVal = openai.Key!.Value!;
        host.Click(host.FindAllBySlot("arc-provider-keys-rotate")[0]);
        Assert.Equal(ProviderKeySaveMode.Rotate, openai.FormMode);
        card.HandleDraftInput(openai, "sk-rotated-key-9876543210abcd");
        card.SubmitForm(openai);
        Assert.Equal(ProviderKeysFormPhase.Connected, openai.FormPhase);
        Assert.Equal(oldVal, openai.Key!.Value); // old key preserved during Connected hold

        host.AdvanceClock(450);
        Assert.Equal(ProviderKeysFormPhase.Closed, openai.FormPhase);
        Assert.Equal("sk-rotated-key-9876543210abcd", openai.Key!.Value);
        Assert.Equal(ProviderKeySaveMode.Rotate, savedDetail!.Mode);
        Assert.Empty(host.Diagnostics);
    }

    // ---- 6. Remove & Undo Window ----

    [Fact]
    public void Remove_Shows_UndoRing_Restores_On_Undo_And_Commits_On_Expiry()
    {
        var removedIds = new List<string>();
        var changes = new List<ProviderKeysChange>();
        using var pair = MountCard(ArcMotionLevel.Full, setup: c =>
        {
            c.UndoDuration = TimeSpan.FromSeconds(2);
            c.OnKeyRemoved = id => removedIds.Add(id);
            c.OnKeysChanged = e => changes.Add(e.Change);
        });
        var (host, card) = pair;

        var openai = card.RowOf("openai")!;
        string originalVal = openai.Key!.Value!;

        // Remove OpenAI -> immediate UI removal, Undo shown, OnKeyRemoved NOT yet fired
        host.Click(host.FindAllBySlot("arc-provider-keys-remove")[0]);
        Assert.Null(openai.Key);
        Assert.NotNull(openai.PendingRemoval);
        Assert.Equal("Key removed", openai.ShownKey);
        Assert.Empty(removedIds);
        Assert.Contains(ProviderKeysChange.Removed, changes);

        // Undo within window -> restores key without firing OnKeyRemoved
        host.AdvanceClock(800);
        Assert.InRange(openai.UndoEngine.Fraction, 0.3, 0.8);
        host.Click(host.FindAllBySlot("arc-provider-keys-undo")[0]);
        Assert.NotNull(openai.Key);
        Assert.Equal(originalVal, openai.Key!.Value);
        Assert.Null(openai.PendingRemoval);
        Assert.Empty(removedIds);
        Assert.Contains(ProviderKeysChange.Restored, changes);

        // Remove again and let Undo window expire -> fires OnKeyRemoved
        host.Click(host.FindAllBySlot("arc-provider-keys-remove")[0]);
        host.AdvanceClock(2400);
        Assert.Null(openai.PendingRemoval);
        Assert.Equal("No key added", openai.ShownKey);
        Assert.Single(removedIds);
        Assert.Equal("openai", removedIds[0]);
        Assert.False(card.HasActiveTimer);
        Assert.Empty(host.Diagnostics);
    }

    // ---- 7. EXTREME PERFORMANCE: 0 Per-Frame DOM Rebuilds & Zero Idle Timers ----

    [Fact]
    public void ZeroPerFrameDomRebuilds_Across_180_Frames_And_ZeroIdleTimers()
    {
        using var pair = MountCard(ArcMotionLevel.Full, setup: c =>
        {
            c.RevealDuration = TimeSpan.FromSeconds(1.2);
            c.UndoDuration = TimeSpan.FromSeconds(1.2);
            c.ConnectedHold = TimeSpan.FromMilliseconds(350);
            c.Simulation = new ProviderKeysSimulation { Delay = TimeSpan.FromMilliseconds(400) };
        });
        var (host, card) = pair;

        Assert.Equal(1, card.BuildCount);
        Assert.False(card.HasActiveTimer);

        // 1. Reveal + 40 frames
        host.Click(host.FindAllBySlot("arc-provider-keys-reveal")[0]);
        for (int f = 0; f < 40; f++) host.AdvanceClock(16);
        Assert.Equal(1, card.BuildCount);

        // 2. Copy + 20 frames
        host.Click(host.FindAllBySlot("arc-provider-keys-copy")[1]);
        for (int f = 0; f < 20; f++) host.AdvanceClock(16);
        Assert.Equal(1, card.BuildCount);

        // 3. Status retest spinner + 30 frames
        host.Click(host.FindAllBySlot("arc-provider-keys-status")[2]);
        for (int f = 0; f < 30; f++) host.AdvanceClock(16);
        Assert.Equal(1, card.BuildCount);

        // 4. Open Add form (spring expand) + live typing + verify spinner + Connected hold + spring collapse (~60 frames)
        var groq = card.RowOf("groq")!;
        host.Click(host.FindAllBySlot("arc-provider-keys-add")[3]);
        for (int f = 0; f < 15; f++) host.AdvanceClock(16);
        card.HandleDraftInput(groq, "gsk_perf_test_key_0123456789abcd");
        card.SubmitForm(groq);
        for (int f = 0; f < 60; f++) host.AdvanceClock(16);
        Assert.Equal(1, card.BuildCount);

        // 5. Remove + Undo + theme switch (Light -> Dark -> Light) + settle
        host.Click(host.FindAllBySlot("arc-provider-keys-remove")[0]);
        for (int f = 0; f < 15; f++) host.AdvanceClock(16);
        host.Click(host.FindAllBySlot("arc-provider-keys-undo")[0]);
        ArcThemeManager.Apply(ArcThemeState.Default with { Appearance = ArcAppearance.Dark, MotionLevel = ArcMotionLevel.Full });
        ArcThemeManager.Apply(ArcThemeState.Default with { Appearance = ArcAppearance.Light, MotionLevel = ArcMotionLevel.Full });

        // Let all timers finish and settle
        host.AdvanceClock(2500);
        Assert.Equal(1, card.BuildCount);
        Assert.False(card.HasActiveTimer);
        Assert.Empty(host.Diagnostics);
    }

    // ---- 8. Motion Compliance (Full / Reduced / Off) & Light/Dark Software Rendering ----

    [Theory]
    [InlineData(ArcAppearance.Light, ArcMotionLevel.Full)]
    [InlineData(ArcAppearance.Light, ArcMotionLevel.Reduced)]
    [InlineData(ArcAppearance.Light, ArcMotionLevel.Off)]
    [InlineData(ArcAppearance.Dark, ArcMotionLevel.Full)]
    [InlineData(ArcAppearance.Dark, ArcMotionLevel.Off)]
    public void Renders_Cleanly_Across_Appearances_MotionLevels_And_Loading(ArcAppearance appearance, ArcMotionLevel level)
    {
        using var pair = MountCard(level, appearance);
        var (host, card) = pair;

        // Open form & reveal a key to exercise all DrawingSurfaces
        host.Click(host.FindAllBySlot("arc-provider-keys-reveal")[0]);
        host.Click(host.FindAllBySlot("arc-provider-keys-add")[3]);
        host.AdvanceClock(240);

        var bg = appearance == ArcAppearance.Dark ? Color.FromRgb(12, 12, 16) : Color.White;
        using var bmp = host.RenderBitmap(bg);
        int painted = SpecialTestHost.CountNonColorPixels(bmp, bg);
        Assert.True(painted > 1500, $"Expected rich ProviderKeys pixels for {appearance}/{level}, got {painted}.");

        // Loading skeleton mode
        card.IsLoading = true;
        host.AdvanceClock(240);
        if (level == ArcMotionLevel.Off)
        {
            Assert.False(card.HasActiveTimer);
        }
        else
        {
            Assert.True(card.HasActiveTimer);
        }
        using var loadBmp = host.RenderBitmap(bg);
        Assert.True(SpecialTestHost.CountNonColorPixels(loadBmp, bg) > 500);
        Assert.Equal(1, card.BuildCount);
        Assert.Empty(host.Diagnostics);
    }
}
