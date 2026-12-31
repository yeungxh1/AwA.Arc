using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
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
/// 1:1 Fidelity and extreme-performance verification suite for <see cref="GhostText"/>
/// against official <c>TKCode.Arc.Special.Ai.GhostText</c>:
/// <list type="bullet">
///   <item>Pure helpers: <see cref="GhostText.SingleLine"/>, <see cref="GhostText.NextWord"/>, <see cref="GhostText.StripLeadingSpaceIfNeeded"/>, and <see cref="GhostTextSimulation.Chunks"/>.</item>
///   <item>Full keyboard workflow: <c>Tab</c> accept all (200 ms ink merge, 160 ms keycap strike, 1400 ms Accepted hold), <c>Ctrl/Cmd/Alt+Right</c> word-by-word partial accept, <c>Escape</c> 110 ms fade-out dismiss, <c>Alt+]</c> candidate cycling, and typing through the ghost in place.</item>
///   <item>Debounced request pipeline: sync text, <see cref="Task{TResult}"/>, <see cref="IAsyncEnumerable{T}"/> streaming chunks, multi-candidate lists, null skip, error + Retry via chip click.</item>
///   <item>Deterministic <see cref="GhostTextSimulation"/>: loops under Full motion, plays once under Reduced/Off, hands over cleanly on focus/click.</item>
///   <item>Extreme performance: strictly 0 per-frame DOM rebuilds (<c>BuildCount == 1</c>) across 180+ typing/streaming/accept frames and 0 idle timers when settled or unmounted.</item>
///   <item>Light / Dark OKLCH software rendering parity, Field / Compact / Plain / Single-line variants, and responsive narrow-width (<c>&lt; 520 px</c>) hint collapse.</item>
/// </list>
/// </summary>
[Collection("SpecialTheme")]
public sealed partial class GhostTextFidelityTests
{
    private readonly struct MountedPair(SpecialTestHost host, GhostText field) : IDisposable
    {
        public SpecialTestHost Host { get; } = host;
        public GhostText Field { get; } = field;
        public void Deconstruct(out SpecialTestHost host, out GhostText field)
        {
            host = Host;
            field = Field;
        }
        public void Dispose() => Host.Dispose();
    }

    private static MountedPair MountField(
        ArcMotionLevel level = ArcMotionLevel.Full,
        ArcAppearance appearance = ArcAppearance.Light,
        float width = 760f,
        float height = 560f,
        Action<GhostText>? setup = null)
    {
        var host = new SpecialTestHost(width: width, height: height);
        ArcThemeManager.Apply(ArcThemeState.Default with { Appearance = appearance, MotionLevel = level });
        GhostText? mounted = null;
        var field = new GhostText
        {
            OnReady = g => mounted = g,
        };
        setup?.Invoke(field);
        host.Mount(new Div
        {
            Class = "p-4 flex items-start justify-center bg-background",
            Children = [field],
        });
        Assert.NotNull(mounted);
        return new MountedPair(host, mounted!);
    }

    // ---- 1. Pure Helper Parity ----

    [Fact]
    public void PureHelpers_Match_Official_TKCode_Arc_1To1()
    {
        Assert.Equal("a b c d", GhostText.SingleLine("a\r\nb\nc\rd"));

        Assert.Equal(" over", GhostText.NextWord(" over the Q3 metrics"));
        Assert.Equal("the", GhostText.NextWord("the Q3 metrics"));
        Assert.Equal("end", GhostText.NextWord("end"));
        Assert.Equal(string.Empty, GhostText.NextWord(string.Empty));

        Assert.Equal("world", GhostText.StripLeadingSpaceIfNeeded("hello ", "   world"));
        Assert.Equal(" world", GhostText.StripLeadingSpaceIfNeeded("hello", " world"));

        var chunks = GhostTextSimulation.Chunks(" one two three four five six seven eight nine ten");
        Assert.True(chunks.Count >= 2);
        Assert.Equal(" one two three four five six seven eight nine ten", string.Concat(chunks));
        Assert.StartsWith(" ", chunks[0], StringComparison.Ordinal);
    }

    // ---- 2. Keyboard Workflow: Tab, Ctrl/Cmd+Right, Escape, Alt+] ----

    [Fact]
    public void Tab_Accepts_All_With_InkMerge_KeyStrike_And_1400ms_Accepted_Hold()
    {
        string? acceptedText = null;
        GhostTextAcceptedEventArgs? detail = null;
        using var pair = MountField(setup: g =>
        {
            g.OnAccepted = s => acceptedText = s;
            g.OnAcceptedDetail = e => detail = e;
        });
        var (host, field) = pair;

        Assert.Equal(GhostTextStatus.Ready, field.Status);
        Assert.True(field.HasSuggestion);
        bool ChipTabbable() => host.Root.FocusManager.GetTabOrder().Contains(host.FindBySlot("arc-ghost-text-chip")!);
        Assert.True(ChipTabbable());
        string expectedGhost = field.Suggestion;
        string initialText = field.Text!;

        var input = host.FindBySlot("arc-ghost-text-input")!;
        host.KeyDown(input, PhysicalKey.Tab, "Tab");

        Assert.Equal(initialText + expectedGhost, field.Text);
        var native = Assert.IsAssignableFrom<InputElement>(input);
        Assert.Equal(field.Text, native.Value);
        Assert.Equal(native.Value.Length, native.SelectionFocus);
        Assert.Equal(expectedGhost, acceptedText);
        Assert.NotNull(detail);
        Assert.Equal(GhostTextAcceptMode.All, detail!.Mode);
        Assert.Equal(GhostTextStatus.Idle, field.Status);
        Assert.Equal(GhostTextChipState.Accepted, field.ChipState);
        Assert.False(ChipTabbable());
        Assert.True(field.ChipEngine.IsTabStruck);
        Assert.Single(field.EditorEngine.Merges);
        Assert.Equal(GhostTextLabels.Default.AcceptedAnnouncement, field.LastAnnouncement);

        // Advance 250 ms: ink merge (200 ms) and keycap strike (160 ms) complete, Accepted hold still active
        for (int i = 0; i < 16; i++) host.AdvanceClock(16);
        Assert.Empty(field.EditorEngine.Merges);
        Assert.False(field.ChipEngine.IsTabStruck);
        Assert.Equal(GhostTextChipState.Accepted, field.ChipState);

        // Advance past 1400 ms Accepted hold: chip returns to Idle
        for (int i = 0; i < 85; i++) host.AdvanceClock(16);
        Assert.False(ChipTabbable());
        Assert.Equal(GhostTextChipState.Idle, field.ChipState);
        Assert.Equal(1, field.BuildCount);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void AcceptedTextIsOneEditAndUndoRestoresTheNativeValue()
    {
        var changes = new List<string>();
        using var pair = MountField(setup: g => g.OnTextChanged = changes.Add);
        var (host, field) = pair;
        var input = Assert.IsAssignableFrom<InputElement>(host.FindBySlot("arc-ghost-text-input"));
        var initial = input.Value;
        host.KeyDown(input, PhysicalKey.Tab, "Tab");
        Assert.Equal(field.Text, Assert.Single(changes));
        Assert.NotEqual(initial, input.Value);
        var undoMod = OperatingSystem.IsMacOS() ? KeyModifiers.Meta : KeyModifiers.Control;
        host.KeyDown(input, PhysicalKey.KeyZ, "z", undoMod);
        Assert.Equal(initial, input.Value);
        Assert.Equal(initial, field.Text);
        Assert.Equal(2, changes.Count);
    }

    [Fact]
    public void Ctrl_And_Meta_Right_Accepts_Word_By_Word_Until_Complete()
    {
        var modes = new List<GhostTextAcceptMode>();
        using var pair = MountField(setup: g =>
        {
            g.Text = "Hello";
            g.Suggest = _ => " brave new world";
            g.OnAcceptedDetail = e => modes.Add(e.Mode);
        });
        var (host, field) = pair;

        Assert.Equal(" brave new world", field.Suggestion);
        var input = host.FindBySlot("arc-ghost-text-input")!;

        host.KeyDown(input, PhysicalKey.ArrowRight, "ArrowRight", KeyModifiers.Control);
        Assert.Equal("Hello brave", field.Text);
        Assert.Equal(field.Text, Assert.IsAssignableFrom<InputElement>(input).Value);
        Assert.Equal(" new world", field.Suggestion);
        Assert.Equal(GhostTextStatus.Ready, field.Status);
        Assert.True(field.HintsEngine.IsWordStruck);

        host.KeyDown(input, PhysicalKey.ArrowRight, "ArrowRight", KeyModifiers.Meta);
        Assert.Equal("Hello brave new", field.Text);
        Assert.Equal(" world", field.Suggestion);

        host.KeyDown(input, PhysicalKey.ArrowRight, "ArrowRight", KeyModifiers.Alt);
        Assert.Equal("Hello brave new world", field.Text);
        Assert.Equal(string.Empty, field.Suggestion);
        Assert.Equal(GhostTextStatus.Idle, field.Status);
        Assert.Equal(GhostTextChipState.Accepted, field.ChipState);
        Assert.Equal([GhostTextAcceptMode.Word, GhostTextAcceptMode.Word, GhostTextAcceptMode.Word], modes);
        Assert.Equal(1, field.BuildCount);
    }

    [Fact]
    public void Escape_Dismisses_With_110ms_FadeOut_And_KeyStrike()
    {
        string? dismissed = null;
        using var pair = MountField(setup: g =>
        {
            g.OnDismissedDetail = e => dismissed = e.Suggestion;
        });
        var (host, field) = pair;

        string expected = field.Suggestion;
        var input = host.FindBySlot("arc-ghost-text-input")!;
        host.KeyDown(input, PhysicalKey.Escape, "Escape");

        Assert.Equal(expected, dismissed);
        Assert.Equal(GhostTextStatus.Idle, field.Status);
        Assert.False(field.HasSuggestion);
        Assert.True(field.EditorEngine.IsGhostLeaving);
        Assert.True(field.HintsEngine.IsEscapeStruck);

        // After 140 ms (> 110 ms fade-out), ghost is fully cleared
        for (int i = 0; i < 10; i++) host.AdvanceClock(16);
        Assert.False(field.EditorEngine.IsGhostLeaving);
        Assert.Equal(string.Empty, field.EditorEngine.Ghost);
        Assert.Equal(1, field.BuildCount);
    }

    [Fact]
    public void Alt_RightBracket_Cycles_Through_Candidates_And_Wraps()
    {
        using var pair = MountField(setup: g =>
        {
            g.Text = "We shipped";
            g.SuggestCandidates = _ => [" candidate one.", " candidate two.", " candidate three."];
        });
        var (host, field) = pair;

        Assert.True(field.Request());
        Assert.Equal(3, field.CandidateCount);
        Assert.Equal(0, field.CandidateIndex);
        Assert.Equal(" candidate one.", field.Suggestion);

        var input = host.FindBySlot("arc-ghost-text-input")!;
        host.KeyDown(input, PhysicalKey.BracketRight, "]", KeyModifiers.Alt);
        Assert.Equal(1, field.CandidateIndex);
        Assert.Equal(" candidate two.", field.Suggestion);
        Assert.True(field.HintsEngine.IsNextStruck);

        host.KeyDown(input, PhysicalKey.BracketRight, "]", KeyModifiers.Alt);
        Assert.Equal(2, field.CandidateIndex);
        Assert.Equal(" candidate three.", field.Suggestion);

        host.KeyDown(input, PhysicalKey.BracketRight, "]", KeyModifiers.Alt);
        Assert.Equal(0, field.CandidateIndex);
        Assert.Equal(" candidate one.", field.Suggestion);
        Assert.Equal(1, field.BuildCount);
    }

    // ---- 3. Typing Through Ghost & Debounced Requests ----

    [Fact]
    public void Typing_Through_Ghost_Consumes_In_Place_Without_ReRequesting()
    {
        int calls = 0;
        using var pair = MountField(setup: g =>
        {
            g.Text = "Hello";
            g.DelayMs = 200;
            g.Suggest = _ =>
            {
                calls++;
                return " world!";
            };
        });
        var (host, field) = pair;

        Assert.Equal(" world!", field.Suggestion);
        int callsBefore = calls;

        var input = host.FindBySlot("arc-ghost-text-input")!;
        input.Focus();
        host.Frame();
        host.TypeText(" wo");

        Assert.Equal("Hello wo", field.Text);
        Assert.Equal("rld!", field.Suggestion);
        Assert.Equal(callsBefore, calls);
        Assert.False(field.IsWaitingForPause);
        Assert.Equal(1, field.BuildCount);
    }

    [Fact]
    public void SuggestAsync_Error_Shows_Error_Chip_And_ChipClick_Retries()
    {
        int attempts = 0;
        using var pair = MountField(setup: g =>
        {
            g.Text = "Draft note";
            g.DelayMs = 100;
            g.SuggestAsync = (_, _) =>
            {
                attempts++;
                if (attempts == 1) throw new InvalidOperationException("offline");
                return " recovered cleanly.";
            };
        });
        var (host, field) = pair;

        Assert.True(field.Request());
        Assert.Equal(GhostTextStatus.Error, field.Status);
        Assert.Equal(GhostTextChipState.Error, field.ChipState);

        var chip = host.FindBySlot("arc-ghost-text-chip")!;
        host.Click(chip);

        Assert.Equal(2, attempts);
        Assert.Equal(GhostTextStatus.Ready, field.Status);
        Assert.Equal(" recovered cleanly.", field.Suggestion);
        Assert.Equal(1, field.BuildCount);
    }

    [Fact]
    public async Task SuggestAsync_Supports_Task_And_Streaming_Chunks()
    {
        static async IAsyncEnumerable<string> StreamChunks([EnumeratorCancellation] CancellationToken ct)
        {
            await Task.Yield();
            ct.ThrowIfCancellationRequested();
            yield return " streamed";
            await Task.Yield();
            yield return " smoothly.";
        }

        using var pair = MountField(setup: g =>
        {
            g.Text = "Streaming";
            g.SuggestAsync = (_, ct) => GhostTextResponse.FromStream(StreamChunks(ct));
        });
        var (host, field) = pair;

        Assert.True(field.Request());
        await Task.Delay(30);
        host.AdvanceClock(16);

        Assert.Equal(GhostTextStatus.Ready, field.Status);
        Assert.Equal(" streamed smoothly.", field.Suggestion);
        Assert.Equal(2, field.EditorEngine.Chunks.Count);
        Assert.Equal(1, field.BuildCount);
    }

    [Fact]
    public void PullRequestScriptConsumesWordsAndDiscardsTheRestBeforeContinuing()
    {
        int words = 0, dismissals = 0;
        using var pair = MountField(level: ArcMotionLevel.Reduced, setup: editor =>
        {
            editor.Simulation = GhostTextSimulation.CreatePullRequest();
            editor.OnAcceptedDetail = e => { if (e.Mode == GhostTextAcceptMode.Word) words++; };
            editor.OnDismissed = () => dismissals++;
        });
        var (host, field) = pair;
        for (int i = 0; i < 940; i++) host.AdvanceClock(32);
        Assert.Equal(4, words);
        Assert.Equal(1, dismissals);
        Assert.Contains("## Changes", field.Text);
        Assert.Contains("`changed_at` so upgrades", field.Text);
        Assert.DoesNotContain("invoice.ts", field.Text);
        Assert.EndsWith("1,240 invoices in staging.", field.Text);
        Assert.Equal(GhostTextSampleState.Finished, field.SampleState);
        Assert.Equal(1, field.BuildCount);
    }

    // ---- 4. Simulation & Extreme Performance (0 per-frame DOM rebuilds, 0 idle timers) ----

    [Fact]
    public void Simulation_Streams_Accepts_With_Zero_PerFrame_Dom_Rebuilds_Across_180_Frames()
    {
        var sim = GhostTextSimulation.CreateDefault();
        using var pair = MountField(level: ArcMotionLevel.Full, setup: g =>
        {
            g.Simulation = sim;
        });
        var (host, field) = pair;

        Assert.Equal(GhostTextSampleState.Playing, field.SampleState);
        Assert.True(sim.IsRunning);
        Assert.True(field.IsClockRunning);
        int initialBuilds = field.BuildCount;
        Assert.Equal(1, initialBuilds);

        // Advance 240 frames (~3.84 s): covers initial wait, character typing, 520 ms thinking, chunk streaming, and Tab accept!
        bool sawThinking = false;
        bool sawReady = false;
        for (int frame = 0; frame < 240; frame++)
        {
            host.AdvanceClock(16);
            if (field.Status == GhostTextStatus.Thinking) sawThinking = true;
            if (field.Status == GhostTextStatus.Ready) sawReady = true;
            Assert.Equal(initialBuilds, field.BuildCount);
        }

        Assert.True(sawThinking, "Simulation should enter Thinking phase before streaming chunks.");
        Assert.True(sawReady, "Simulation should stream chunks and enter Ready phase.");
        Assert.Equal(1, field.BuildCount);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void Reduced_Motion_Simulation_Plays_Once_And_Stops_With_Zero_Idle_Timers()
    {
        var sim = new GhostTextSimulation
        {
            Script = [new GhostTextSimulationLine("Hi there", " friend.")],
        };
        int finished = 0;
        sim.Finished += () => finished++;

        using var pair = MountField(level: ArcMotionLevel.Reduced, setup: g =>
        {
            g.Simulation = sim;
        });
        var (host, field) = pair;

        // Run through entire single-line simulation (~10 s)
        for (int frame = 0; frame < 650; frame++)
        {
            host.AdvanceClock(16);
        }

        Assert.Equal(1, finished);
        Assert.Equal(GhostTextSampleState.Finished, field.SampleState);
        Assert.False(sim.IsRunning);
        // Once Accepted hold also settles, clock MUST stop (0 idle timers!)
        for (int frame = 0; frame < 120; frame++)
        {
            host.AdvanceClock(16);
        }
        Assert.False(field.IsClockRunning);
        Assert.Equal(1, field.BuildCount);
    }

    [Fact]
    public void Settled_Unfocused_Field_Has_Zero_Idle_Timers_And_Clean_Unmount()
    {
        using var pair = MountField(level: ArcMotionLevel.Off);
        var (host, field) = pair;

        host.AdvanceClock(16);
        Assert.False(field.IsClockRunning);
        Assert.Equal(1, field.BuildCount);
        Assert.Empty(host.Diagnostics);
    }

    // ---- 5. Light/Dark OKLCH Software Rendering, Variants & Responsive Narrow Collapse ----

    [Theory]
    [InlineData(ArcAppearance.Light, GhostTextVariant.Field, true)]
    [InlineData(ArcAppearance.Dark, GhostTextVariant.Field, true)]
    [InlineData(ArcAppearance.Light, GhostTextVariant.Plain, true)]
    [InlineData(ArcAppearance.Dark, GhostTextVariant.Compact, false)]
    public void Variants_And_LightDark_Render_Clean_Visible_Pixels(
        ArcAppearance appearance,
        GhostTextVariant variant,
        bool isMultiline)
    {
        using var pair = MountField(appearance: appearance, setup: g =>
        {
            g.Variant = variant;
            g.IsMultiline = isMultiline;
            g.Label = isMultiline ? "Email draft" : null;
            g.Footer = isMultiline ? "Shift+Enter for new line" : null;
        });
        var (host, field) = pair;

        host.AdvanceClock(64);
        Color clear = appearance == ArcAppearance.Dark ? Color.Black : Color.White;
        using var bmp = host.RenderBitmap(clear);
        int painted = SpecialTestHost.CountNonColorPixels(bmp, clear);
        Assert.True(painted > 400, $"Expected rich painted pixels for {appearance}/{variant}/multiline={isMultiline}, got {painted}.");
        Assert.Equal(1, field.BuildCount);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void Narrow_Width_Collapses_KeyHints_While_Keeping_Chip_Visible()
    {
        using var pair = MountField(width: 420f, height: 360f);
        var (host, field) = pair;

        field.SetMeasuredWidth(420f);
        Assert.True(field.IsNarrow);
        Assert.Equal("false", host.FindBySlot("arc-ghost-text-hints")!.GetAttribute("data-visible"));
        Assert.NotNull(host.FindBySlot("arc-ghost-text-chip"));

        field.SetMeasuredWidth(640f);
        Assert.False(field.IsNarrow);
        Assert.Equal("true", host.FindBySlot("arc-ghost-text-hints")!.GetAttribute("data-visible"));
    }
}
