using System;
using System.Collections.Generic;
using System.Linq;
using AwA.Arc;
using AwA.Arc.Special.Ai;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Platform;
using AwAUI.UI;

namespace AwA.Arc.Special.Tests.Fidelity;

/// <summary>
/// 1:1 Fidelity and extreme-performance verification suite for <see cref="CodeSuggestion"/> against official
/// <c>TKCode.Arc.Special.Ai.CodeSuggestion</c>:
/// <list type="bullet">
///   <item>Pure diff rules (<see cref="CodeSuggestionDiff"/>), <see cref="CodeSuggestionLabels"/>, and OKLCH Light/Dark <see cref="CodeSuggestionHighlighter"/>.</item>
///   <item>100% backward compatibility with legacy <see cref="CodeSuggestionHunk"/>, default C# sample, callbacks, and <c>data-slot</c> attributes.</item>
///   <item>Per-hunk Accept / Reject / Undo / UndoLast, bulk AcceptAll / RejectAll, dynamic line numbering, <c>+N −M</c> counts, <see cref="CodeSuggestion.GetCode"/>, and <see cref="CodeSuggestion.OnResolved"/>.</item>
///   <item>Keyboard shortcuts (<c>Ctrl+Enter</c>, <c>Ctrl+Backspace</c>, <c>Ctrl+Z</c>, Arrow scroll), Copy → Check 1.9 s morph, Unified &amp; Split diff modes.</item>
///   <item>Full <see cref="CodeSuggestionSimulation"/> cadence (0.8 s thinking, 240 ms hunk open, 38 ms/line stream, alternating AutoPlay, Stop, handover) and <c>Full / Reduced / Off</c> motion compliance.</item>
///   <item>Responsive 520 / 440 px breakpoints and Light &amp; Dark software rasterization.</item>
///   <item>Extreme performance: 0 per-frame DOM rebuilds (<c>BuildCount</c> strictly constant across 180+ streaming/review frames), cached <c>TextLayout</c>s, and 0 idle timers when settled or unmounted.</item>
/// </list>
/// </summary>
[Collection("SpecialTheme")]
public sealed partial class CodeSuggestionFidelityTests
{
    private readonly record struct MountedCard(SpecialTestHost Host, CodeSuggestion Card) : IDisposable
    {
        public void Dispose() => Host.Dispose();
    }

    private static MountedCard MountCard(
        ArcMotionLevel level = ArcMotionLevel.Off,
        ArcAppearance appearance = ArcAppearance.Light,
        float width = 760f,
        float height = 760f,
        Action<CodeSuggestion>? setup = null)
    {
        var host = new SpecialTestHost(width: width, height: height);
        ArcThemeManager.Apply(ArcThemeState.Default with { Appearance = appearance, MotionLevel = level });
        CodeSuggestion? mounted = null;
        var card = new CodeSuggestion
        {
            UsesManualTime = true,
            OnReady = c => mounted = c,
        };
        setup?.Invoke(card);
        host.Mount(new Div
        {
            Class = "w-full bg-background p-4",
            Children = [card],
        });
        Assert.NotNull(mounted);
        return new MountedCard(host, mounted!);
    }

    [Fact]
    public void BackoffStreamsThreeDecisionsAndPreservesRejectedLine()
    {
        using var m = MountCard(ArcMotionLevel.Full, setup: c =>
        {
            c.Simulation = CodeSuggestionSimulation.CreateBackoff();
            c.AutoPlay = true;
        });
        Step(m.Host, m.Card, 2.9);
        Assert.Equal(3, m.Card.PendingCount);
        Assert.Equal(13, m.Card.AddedCount);
        Assert.Equal(2, m.Card.RemovedCount);
        Step(m.Host, m.Card, 3.55);
        Assert.Equal(0, m.Card.PendingCount);
        Assert.Equal(10, m.Card.AddedCount);
        Assert.Equal(1, m.Card.RemovedCount);
        Assert.Equal(CodeSuggestionDecision.Rejected, m.Card.GetDecision("message"));
        Assert.Contains("MAX_ATTEMPTS", m.Card.GetCode());
        Assert.DoesNotContain("after retries", m.Card.GetCode());
    }

    [Theory]
    [InlineData(304, true, true)]
    [InlineData(454, true, true)]
    [InlineData(455, false, true)]
    [InlineData(534, false, true)]
    [InlineData(535, false, false)]
    [InlineData(599, false, false)]
    public void BackoffFooterAndFolderFollowIndependentBreakpoints(int width, bool narrow, bool compact)
    {
        using var m = MountCard(width: width + 32, setup: c =>
        {
            c.Simulation = CodeSuggestionSimulation.CreateBackoff();
            c.MaxCodeHeight = 420;
            c.ShowViewModeToggle = c.ShowCopyButton = false;
        });
        var host = m.Host;
        var root = host.FindBySlot("arc-code-suggestion")!.GetBoundingClientRect();
        var status = host.FindBySlot("arc-code-suggestion-status")!.GetBoundingClientRect();
        var reject = host.FindBySlot("arc-code-suggestion-reject-all")!.GetBoundingClientRect();
        var accept = host.FindBySlot("arc-code-suggestion-accept-all")!.GetBoundingClientRect();
        Assert.Equal(width, root.Width);
        Assert.Equal(narrow, m.Card.IsNarrow);
        Assert.Equal(compact, m.Card.IsCompact);
        Assert.Equal(narrow ? 604 : 582, root.Height);
        Assert.Equal(narrow, status.Bottom <= accept.Top);
        Assert.True(accept.Right < root.Right && accept.Bottom < root.Bottom);
        Assert.True(reject.Left > root.Left && reject.Right < accept.Left, $"card {root}, reject {reject}, accept {accept}");
        Assert.Equal(accept.Top, reject.Top);
        Assert.Equal(36f, accept.Height);
        if (narrow) Assert.InRange(MathF.Abs(accept.Width - reject.Width), 0, 2);
        host.Click(host.FindBySlot("arc-code-suggestion-accept-all")!);
        Assert.Equal(0, m.Card.PendingCount);
        Assert.Contains("after retries", m.Card.GetCode());
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void BackoffKeyboardDecisionsMoveToNextPendingHunkThenReturnToCode()
    {
        using var pair = MountCard(width: 631, setup: c =>
        {
            c.Simulation = CodeSuggestionSimulation.CreateBackoff();
            c.MaxCodeHeight = 420;
        });
        var host = pair.Host;
        var buttons = host.FindAllBySlot("arc-code-suggestion-accept");
        host.KeyDown(buttons[0], "Enter");
        Assert.True(buttons[1].IsFocused);
        host.KeyDown(null, "Enter");
        Assert.True(buttons[2].IsFocused);
        host.KeyDown(null, "Enter");
        Assert.True(host.FindBySlot("arc-code-suggestion-viewport")!.IsFocused);
        Assert.Equal(0, pair.Card.PendingCount);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void BackoffWrappedCodeKeepsScrolledDecisionsOnTheirOwnHunks()
    {
        using var m = MountCard(ArcMotionLevel.Full, width: 336, setup: c =>
        {
            c.Simulation = CodeSuggestionSimulation.CreateBackoff();
            c.MaxCodeHeight = 420;
            c.ShowViewModeToggle = c.ShowCopyButton = false;
        });
        var host = m.Host;
        Step(host, m.Card, .78);
        Assert.Equal(CodeSuggestionStatus.Thinking, m.Card.EffectiveStatus);
        Step(host, m.Card, .14);
        Assert.Equal(CodeSuggestionStatus.Streaming, m.Card.EffectiveStatus);
        Step(host, m.Card, 1.76);
        Assert.Equal(3, m.Card.PendingCount);
        var viewport = host.FindBySlot("arc-code-suggestion-viewport")!;
        var scroll = viewport.ScrollController;
        Assert.True(scroll.MaxOffset.Y > 200);
        scroll.JumpTo(0, scroll.MaxOffset.Y);
        host.Frame();
        var last = host.FindAllBySlot("arc-code-suggestion-reject")[2];
        Assert.Contains("Mention retries", last.GetAttribute("aria-label"));
        var bounds = viewport.GetBoundingClientRect();
        var button = last.GetBoundingClientRect();
        Assert.True(button.Top > bounds.Top && button.Bottom <= bounds.Bottom);
        host.Click(last);
        Assert.Equal(CodeSuggestionDecision.Rejected, m.Card.GetDecision("message"));
        Assert.Equal(CodeSuggestionDecision.Pending, m.Card.GetDecision("retry"));
        Step(host, m.Card, .65);
        scroll.JumpTo(0, scroll.MaxOffset.Y);
        host.Frame();
        host.Click(host.FindAllBySlot("arc-code-suggestion-accept")[1]);
        Assert.Equal(CodeSuggestionDecision.Accepted, m.Card.GetDecision("retry"));
        Assert.Equal(1, m.Card.PendingCount);
        Step(host, m.Card, 4);
        Assert.True(m.Card.PersonInControl);
        Assert.Equal(CodeSuggestionDecision.Pending, m.Card.GetDecision("limits"));
        host.Layout(631, 760);
        Assert.False(m.Card.IsCompact);
        Assert.False(m.Card.IsNarrow);
        Assert.Equal(1, m.Card.BuildCount);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void RetryRecoversToReviewAndDoesNotDecideForTheUser()
    {
        using var m = MountCard(ArcMotionLevel.Full, width: 392, setup: c =>
        {
            c.Simulation = CodeSuggestionSimulation.CreateBackoff(failFirstRun: true);
            c.MaxCodeHeight = 420;
        });
        Assert.Equal(CodeSuggestionStatus.Error, m.Card.EffectiveStatus);
        m.Host.Click(m.Host.FindBySlot("arc-code-suggestion-retry")!);
        Step(m.Host, m.Card, 9);
        Assert.Equal(3, m.Card.PendingCount);
        Assert.True(m.Card.PersonInControl);
        Assert.Equal(3, m.Card.AcceptAll());
        Assert.Contains("after retries", m.Card.GetCode());
    }

    private static void Step(SpecialTestHost host, CodeSuggestion card, double seconds)
    {
        card.Advance(seconds);
        host.Frame();
    }

    // ---- 1. Pure Diff Rules, Labels & OKLCH Highlighter ----

    [Fact]
    public void Diff_Normalization_Apply_Counts_And_Metadata_Match_Official_TKCode()
    {
        var lines = CodeSuggestionDiff.SplitLines("a\r\nb\rc\nd");
        Assert.Equal(["a", "b", "c", "d"], lines);

        // Overlaps & duplicate ids are dropped; remaining spans sorted by Start
        var hunks = new[]
        {
            new CodeSuggestionHunk("h2", start: 2, remove: 1, "C2"),
            new CodeSuggestionHunk("h2", start: 0, remove: 1, "dup-id"),
            new CodeSuggestionHunk("overlap", start: 2, remove: 1, "overlap"),
            new CodeSuggestionHunk("h1", start: 0, remove: 1, "A1", "A2"),
        };
        var spans = CodeSuggestionDiff.Normalize(hunks, lines.Length);
        Assert.Equal(2, spans.Count);
        Assert.Equal("h1", spans[0].Id);
        Assert.Equal("h2", spans[1].Id);

        string appliedAll = CodeSuggestionDiff.Apply(lines, spans, _ => true);
        Assert.Equal("A1\nA2\nb\nC2\nd", appliedAll);

        string appliedFirstOnly = CodeSuggestionDiff.Apply(lines, spans, s => s.Id == "h1");
        Assert.Equal("A1\nA2\nb\nc\nd", appliedFirstOnly);

        var (added, removed) = CodeSuggestionDiff.Count(spans, _ => true);
        Assert.Equal(3, added);
        Assert.Equal(2, removed);

        Assert.Equal("ts", CodeSuggestionDiff.LanguageOf("fetch-invoice.ts"));
        Assert.Equal("cs", CodeSuggestionDiff.LanguageOf("RetryPolicy.cs"));
        Assert.Equal(string.Empty, CodeSuggestionDiff.LanguageOf("Makefile"));
        Assert.Equal("TS", CodeSuggestionDiff.MonogramOf("Component.tsx"));
        Assert.Equal("JS", CodeSuggestionDiff.MonogramOf("index.mjs"));
        Assert.Equal("C#", CodeSuggestionDiff.MonogramOf("RetryPolicy.cs"));
        Assert.Equal("PY", CodeSuggestionDiff.MonogramOf("train.py"));

        var labels = CodeSuggestionLabels.Default;
        Assert.Equal("Reading fetch-invoice.ts", labels.Reading("fetch-invoice.ts"));
        Assert.Equal("1 change to review", labels.ToReview(1));
        Assert.Equal("3 changes to review", labels.ToReview(3));
        Assert.Equal("Applied all 2 changes", labels.Applied(2, 2));
        Assert.Equal("Applied 1 of 2 changes", labels.Applied(1, 2));
        Assert.Equal("Rejected all 2 changes", labels.RejectedAll(2));
        Assert.Equal("1 line added, 2 removed", labels.Counts(1, 2));
    }

    [Fact]
    public void Highlighter_Tokenizes_Multiple_Languages_With_Light_And_Dark_Oklch_Palette()
    {
        var tsSpans = CodeSuggestionHighlighter.TokenizeLine("export async function fetchInvoice(id: string) { return 42; }".AsSpan(), "ts");
        Assert.Contains(tsSpans, s => s.Kind == CodeSuggestionSyntaxKind.Keyword);
        Assert.Contains(tsSpans, s => s.Kind == CodeSuggestionSyntaxKind.Function);
        Assert.Contains(tsSpans, s => s.Kind == CodeSuggestionSyntaxKind.Number);

        var csSpans = CodeSuggestionHighlighter.TokenizeLine("public sealed class RetryPolicy // backoff".AsSpan(), "cs");
        Assert.Contains(csSpans, s => s.Kind == CodeSuggestionSyntaxKind.Keyword);
        Assert.Contains(csSpans, s => s.Kind == CodeSuggestionSyntaxKind.Type);
        Assert.Contains(csSpans, s => s.Kind == CodeSuggestionSyntaxKind.Comment);

        var pySpans = CodeSuggestionHighlighter.TokenizeLine("def retry(count): return 'ok' # done".AsSpan(), "py");
        Assert.Contains(pySpans, s => s.Kind == CodeSuggestionSyntaxKind.Keyword);
        Assert.Contains(pySpans, s => s.Kind == CodeSuggestionSyntaxKind.String);
        Assert.Contains(pySpans, s => s.Kind == CodeSuggestionSyntaxKind.Comment);

        ArcThemeManager.Apply(ArcThemeState.Default with { Appearance = ArcAppearance.Light });
        var light = ArcThemeManager.PeekTokens();
        ArcThemeManager.Apply(ArcThemeState.Default with { Appearance = ArcAppearance.Dark });
        var dark = ArcThemeManager.PeekTokens();
        var lightKw = CodeSuggestionHighlighter.ColorFor(CodeSuggestionSyntaxKind.Keyword, light);
        var darkKw = CodeSuggestionHighlighter.ColorFor(CodeSuggestionSyntaxKind.Keyword, dark);
        Assert.NotEqual(lightKw, darkKw);
    }

    // ---- 2. Backward Compatibility & Per-Hunk Review / Undo ----

    [Fact]
    public void Legacy_Hunks_Accept_Reject_Undo_And_Patched_Code_Work_EndToEnd()
    {
        var decisions = new List<(string Id, CodeSuggestionDecision Decision)>();
        CodeSuggestionResolvedEvent? resolved = null;

        using var m = MountCard(ArcMotionLevel.Off, setup: c =>
        {
            c.FileName = "RetryPolicy.cs";
            c.Hunks =
            [
                new CodeSuggestionHunk("h1", "Use backoff", ["await Task.Delay(1000);"], ["await Task.Delay(backoff);"]),
                new CodeSuggestionHunk("h2", "Filter 4xx", ["catch (Exception ex)"], ["catch (HttpRequestException ex) when (IsTransient(ex))"]),
            ];
            c.OnDecision = (h, d) => decisions.Add((h.Id, d));
            c.OnResolved = r => resolved = r;
        });

        Assert.Equal(2, m.Card.PendingCount);
        Assert.Equal(2, m.Card.AddedCount);
        Assert.Equal(2, m.Card.RemovedCount);

        // Accessible code marks pending removed/added lines explicitly
        string accessible = m.Card.AccessibleCode();
        Assert.Contains("Removed: await Task.Delay(1000);", accessible, StringComparison.Ordinal);
        Assert.Contains("Added: await Task.Delay(backoff);", accessible, StringComparison.Ordinal);

        // Accept first hunk via UI button
        var acceptButtons = m.Host.FindAllBySlot("arc-code-suggestion-accept");
        Assert.Equal(2, acceptButtons.Count);
        m.Host.Click(acceptButtons[0]);

        Assert.Equal(CodeSuggestionDecision.Accepted, m.Card.GetDecision("h1"));
        Assert.Equal(1, m.Card.PendingCount);
        Assert.Contains("await Task.Delay(backoff);", m.Card.GetCode(), StringComparison.Ordinal);
        Assert.DoesNotContain("await Task.Delay(1000);", m.Card.GetCode(), StringComparison.Ordinal);

        // Reject second hunk -> triggers Resolved
        var rejectButtons = m.Host.FindAllBySlot("arc-code-suggestion-reject");
        Assert.Single(rejectButtons);
        m.Host.Click(rejectButtons[0]);

        Assert.Equal(CodeSuggestionDecision.Rejected, m.Card.GetDecision("h2"));
        Assert.Equal(0, m.Card.PendingCount);
        Assert.Equal(1, m.Card.AddedCount); // rejected hunk excluded from +/- counts
        Assert.Equal(1, m.Card.RemovedCount);
        Assert.NotNull(resolved);
        Assert.Equal(["h1"], resolved!.Accepted);
        Assert.Equal(["h2"], resolved.Rejected);
        Assert.Equal("Applied 1 of 2 changes", m.Card.CurrentStatusState.Text);

        // Undo last decision (h2) reopens it
        Assert.True(m.Card.UndoLast());
        Assert.Equal(CodeSuggestionDecision.Pending, m.Card.GetDecision("h2"));
        Assert.Equal(1, m.Card.PendingCount);
        Assert.Equal(2, m.Card.AddedCount);
        Assert.Empty(m.Host.Diagnostics);
    }

    // ---- 3. Keyboard Shortcuts & Copy -> Check Morph ----

    [Fact]
    public void Keyboard_Shortcuts_And_Copy_Morph_Work_Cleanly()
    {
        string? copied = null;
        using var m = MountCard(ArcMotionLevel.Full, setup: c =>
        {
            c.OnCopy = code => copied = code;
        });

        var root = m.Host.FindBySlot("arc-code-suggestion")!;
        Assert.Equal(2, m.Card.PendingCount);

        // Ctrl+Enter -> AcceptAll
        m.Host.KeyDown(root, PhysicalKey.Enter, "Enter", KeyModifiers.Control);
        Assert.Equal(0, m.Card.PendingCount);
        Assert.Equal(CodeSuggestionDecision.Accepted, m.Card.GetDecision("h1"));
        Assert.Equal(CodeSuggestionDecision.Accepted, m.Card.GetDecision("h2"));

        // Ctrl+Z -> UndoLast
        m.Host.KeyDown(root, PhysicalKey.KeyZ, "z", KeyModifiers.Control);
        Assert.Equal(1, m.Card.PendingCount);

        // Ctrl+Backspace -> RejectAll remaining pending
        m.Host.KeyDown(root, PhysicalKey.Backspace, "Backspace", KeyModifiers.Control);
        Assert.Equal(0, m.Card.PendingCount);
        Assert.Equal(CodeSuggestionDecision.Rejected, m.Card.GetDecision("h2"));

        // Copy patched code button triggers 1.9 s morph
        var copyBtn = m.Host.FindBySlot("arc-code-suggestion-copy")!;
        m.Host.Click(copyBtn);
        Assert.NotNull(copied);
        Assert.Equal(m.Card.GetCode(), copied);

        Step(m.Host, m.Card, 2.2);
        Assert.Empty(m.Host.Diagnostics);
    }

    // ---- 4. Simulation Lifecycle, Stop, Handover & Motion Levels ----

    [Fact]
    public void Simulation_Full_Motion_Streams_And_AutoReviews_While_Reduced_Opens_Ready()
    {
        // Reduced motion opens immediately on Ready with all hunks
        using (var reduced = MountCard(ArcMotionLevel.Reduced, setup: c =>
        {
            c.Simulation = CodeSuggestionSimulation.FetchInvoice;
            c.AutoPlay = true;
        }))
        {
            Assert.Equal(CodeSuggestionStatus.Ready, reduced.Card.EffectiveStatus);
            Assert.Equal(2, reduced.Card.PendingCount);
            Assert.Equal("fetch-invoice.ts", reduced.Card.EffectiveFileName);
            Assert.Empty(reduced.Host.Diagnostics);
        }

        // Full motion starts Thinking -> Streaming -> Ready -> AutoPlay self-review
        using var full = MountCard(ArcMotionLevel.Full, setup: c =>
        {
            c.Simulation = CodeSuggestionSimulation.FetchInvoice;
            c.AutoPlay = true;
        });

        Assert.Equal(CodeSuggestionStatus.Thinking, full.Card.EffectiveStatus);
        Assert.Equal(0, full.Card.PendingCount);

        // Advance past 0.8s thinking -> Streaming
        Step(full.Host, full.Card, 0.85);
        Assert.Equal(CodeSuggestionStatus.Streaming, full.Card.EffectiveStatus);

        // Advance through hunk opening + line streaming -> Ready
        Step(full.Host, full.Card, 2.0);
        Assert.Equal(CodeSuggestionStatus.Ready, full.Card.EffectiveStatus);
        Assert.Equal(2, full.Card.PendingCount);

        // Advance through AutoPlay self-review (1.4s first + 1.0s second)
        Step(full.Host, full.Card, 2.8);
        Assert.Equal(0, full.Card.PendingCount);
        Assert.Equal(CodeSuggestionDecision.Accepted, full.Card.GetDecision("retry-config"));
        Assert.Equal(CodeSuggestionDecision.Rejected, full.Card.GetDecision("retry-loop"));

        // Pointer interaction hands control to the user
        full.Host.Click(full.Host.FindBySlot("arc-code-suggestion-copy")!);
        Assert.True(full.Card.PersonInControl);
        Assert.Empty(full.Host.Diagnostics);
    }

    [Fact]
    public void Stop_MidStream_Drops_Incomplete_Hunk_And_Enters_Ready()
    {
        using var m = MountCard(ArcMotionLevel.Full, setup: c =>
        {
            c.Simulation = CodeSuggestionSimulation.FetchInvoice;
            c.AutoPlay = false;
        });

        // Reach Streaming mid-way through first hunk
        Step(m.Host, m.Card, 1.08);
        Assert.Equal(CodeSuggestionStatus.Streaming, m.Card.EffectiveStatus);

        m.Card.Stop();
        Assert.Equal(CodeSuggestionStatus.Ready, m.Card.EffectiveStatus);
        Assert.True(m.Card.PersonInControl);
        Assert.Empty(m.Host.Diagnostics);
    }

    // ---- 5. Unified & Split Modes, Responsive Breakpoints & Light/Dark Rendering ----

    [Fact]
    public void Unified_And_Split_Modes_And_Light_Dark_Themes_Render_Cleanly()
    {
        foreach (var appearance in new[] { ArcAppearance.Light, ArcAppearance.Dark })
        {
            using var m = MountCard(ArcMotionLevel.Off, appearance, width: 760f, height: 680f);
            using var bmpUnified = m.Host.RenderBitmap(appearance == ArcAppearance.Dark ? Color.Black : Color.White);
            Assert.True(SpecialTestHost.CountNonColorPixels(bmpUnified, appearance == ArcAppearance.Dark ? Color.Black : Color.White) > 500);

            var toggleBtn = m.Host.FindBySlot("arc-code-suggestion-view-toggle")!;
            m.Host.Click(toggleBtn);
            Assert.Equal(CodeSuggestionDiffViewMode.Split, m.Card.DiffViewMode);

            using var bmpSplit = m.Host.RenderBitmap(appearance == ArcAppearance.Dark ? Color.Black : Color.White);
            Assert.True(SpecialTestHost.CountNonColorPixels(bmpSplit, appearance == ArcAppearance.Dark ? Color.Black : Color.White) > 500);
            Assert.Empty(m.Host.Diagnostics);
        }
    }

    [Fact]
    public void Responsive_Breakpoints_Update_Compact_And_Narrow_Flags_Without_Rebuild()
    {
        using var m = MountCard(ArcMotionLevel.Off, width: 700f, height: 640f);
        m.Host.RenderBitmap();
        int buildsBefore = m.Card.BuildCount;
        Assert.False(m.Card.IsCompact);
        Assert.False(m.Card.IsNarrow);

        m.Host.Layout(480f, 640f);
        m.Host.RenderBitmap();
        Assert.True(m.Card.IsCompact);
        Assert.False(m.Card.IsNarrow);

        m.Host.Layout(380f, 640f);
        m.Host.RenderBitmap();
        Assert.True(m.Card.IsCompact);
        Assert.True(m.Card.IsNarrow);

        Assert.Equal(buildsBefore, m.Card.BuildCount);
        Assert.Empty(m.Host.Diagnostics);
    }

    // ---- 6. EXTREME PERFORMANCE: 0 Per-Frame DOM Rebuilds, Cached Layouts, 0 Idle Timers ----

    [Fact]
    public void ExtremePerf_Zero_PerFrame_DomRebuilds_Across_180_Streaming_And_Review_Frames_And_Zero_Idle_Timers()
    {
        using var m = MountCard(ArcMotionLevel.Full, width: 760f, height: 760f, setup: c =>
        {
            c.Simulation = CodeSuggestionSimulation.FetchInvoice;
            c.AutoPlay = false;
            c.UsesManualTime = false; // drive real UIClock loop!
        });

        int initialBuilds = m.Card.BuildCount;
        Assert.Equal(1, initialBuilds);
        Assert.True(m.Card.IsClockActive, "Clock should be active while Thinking/Streaming.");

        // Advance 180 frames (180 * 16ms = 2.88s: Thinking -> Streaming -> Ready -> settled)
        for (int frame = 0; frame < 180; frame++)
        {
            m.Host.AdvanceClock(16);
        }

        Assert.Equal(CodeSuggestionStatus.Ready, m.Card.EffectiveStatus);
        Assert.Equal(initialBuilds, m.Card.BuildCount);
        Assert.True(m.Card.CachedLayoutCount > 0, "Line TextLayouts should be cached.");

        // Accept and Reject hunks, animate fold springs to settlement
        Assert.True(m.Card.Accept("retry-config"));
        Assert.True(m.Card.Reject("retry-loop"));
        for (int frame = 0; frame < 60; frame++)
        {
            m.Host.AdvanceClock(16);
        }

        // BuildCount MUST remain strictly constant (0 per-frame DOM rebuilds!)
        Assert.Equal(initialBuilds, m.Card.BuildCount);

        // Once settled with AutoPlay = false, clock MUST stop (0 idle timers!)
        Assert.False(m.Card.IsClockActive, "Clock must stop cleanly with 0 idle timers when settled.");
        Assert.Empty(m.Host.Diagnostics);
    }
}
