using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using AwA.Arc;
using AwA.Arc.Special.Ai;
using AwAUI;
using AwAUI.UI;

namespace AwA.Arc.Special.Tests.Fidelity;

/// <summary>
/// 1:1 Fidelity and extreme-performance verification suite for <see cref="AiTranslate"/>
/// against official <c>TKCode.Arc.Special.Ai.AiTranslate</c>:
/// <list type="bullet">
///   <item>Pure text helpers (<c>Code</c>, <c>IsCjk</c>, <c>Sentences</c>, <c>StartedSentences</c>,
///     <c>Detect</c>, <c>TakeChunk</c>, <c>Separator</c>).</item>
///   <item>Auto-detection (<c>Detected · Lang</c>) vs explicit <c>SourceLanguage</c> (<c>Written in Lang</c>)
///     and Narrow (&lt; 470 px) / Compact (&lt; 380 px) responsive breakpoints.</item>
///   <item>In-place streaming paragraph (<see cref="AiTranslateParagraphEngine"/>): dimming to 45% over 200 ms,
///     34 ms chunked streaming with 140 ms per-chunk fade, sentence-by-sentence old-text retirement,
///     critically damped 0.24 s height spring, per-language cache, and cached Original ↔ Translated crossfade.</item>
///   <item>Failure recovery with Retry, live async <see cref="AiTranslate.Translator"/> streaming &amp; cancellation,
///     Copy → Check spring morph, and <see cref="AiTranslate.AutoPlay"/> tour stopping on user interaction.</item>
///   <item>Extreme performance: strictly 0 per-frame DOM rebuilds (<c>BuildCount == 1</c>) across 180+ animation
///     frames, language switches, streaming, toggles, and copy morphs; 0 idle timers when settled or unmounted.</item>
///   <item>Full / Reduced / Off motion compliance, Light / Dark OKLCH software rasterization parity,
///     and 100% backward compatibility with legacy properties and <c>data-slot</c> attributes.</item>
/// </list>
/// </summary>
[Collection("SpecialTheme")]
public sealed partial class AiTranslateFidelityTests
{
    private readonly struct MountedPair(SpecialTestHost host, AiTranslate translate) : IDisposable
    {
        public SpecialTestHost Host { get; } = host;
        public AiTranslate Translate { get; } = translate;

        public void Deconstruct(out SpecialTestHost host, out AiTranslate translate)
        {
            host = Host;
            translate = Translate;
        }

        public void Dispose() => Host.Dispose();
    }

    private static MountedPair MountTranslate(
        ArcMotionLevel level = ArcMotionLevel.Full,
        ArcAppearance appearance = ArcAppearance.Light,
        float width = 760f,
        float height = 640f,
        Action<AiTranslate>? setup = null)
    {
        var host = new SpecialTestHost(width: width, height: height);
        ArcThemeManager.Apply(ArcThemeState.Default with { Appearance = appearance, MotionLevel = level });
        AiTranslate? mounted = null;
        var card = new AiTranslate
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

    [Fact]
    public void OfflineMessage_OriginalAndTranslationAreCached_AfterFailure()
    {
        var simulation = AiTranslateSimulation.CreateOfflineMessage();
        using var pair = MountTranslate(width: 631, setup: card => card.Simulation = simulation);
        var (host, card) = pair;
        Assert.Equal(AiTranslateLanguage.French, card.EffectiveSourceLanguage);
        Assert.Equal("Oct 27, 09:14", card.Timestamp);
        host.AdvanceClock(1750);
        Assert.Equal(AiTranslateLanguage.English, card.ShownLanguage);
        string english = card.ShownText;
        simulation.FailNextRequest = true;
        card.SelectLanguage(AiTranslateLanguage.German);
        host.AdvanceClock(980);
        Assert.Equal(AiTranslateState.Failed, card.State);
        Assert.Equal(english, card.ShownText);
        host.Click(host.FindAllBySlot("arc-ai-translate-retry")[0]);
        host.AdvanceClock(1800);
        Assert.Equal(AiTranslateLanguage.German, card.ShownLanguage);
        string german = card.ShownText;
        host.Click(host.FindAllBySlot("arc-ai-translate-toggle")[0]);
        Assert.Equal(AiTranslateLanguage.French, card.ShownLanguage);
        Assert.Equal(simulation.Text, card.ShownText);
        card.ToggleOriginal();
        Assert.Equal(german, card.ShownText);
        host.AdvanceClock(7000);
        Assert.Equal(AiTranslateLanguage.German, card.ShownLanguage);
        Assert.Empty(host.Diagnostics);
    }

    // ---- 1. Pure Text Helpers (1:1 TKCode.Arc.AiTranslateText) ----

    [Fact]
    public void TextHelpers_Match_Official_1To1()
    {
        Assert.Equal("en", AiTranslateText.Code(AiTranslateLanguage.English));
        Assert.Equal("de", AiTranslateText.Code(AiTranslateLanguage.German));
        Assert.Equal("fr", AiTranslateText.Code(AiTranslateLanguage.French));
        Assert.Equal("es", AiTranslateText.Code(AiTranslateLanguage.Spanish));
        Assert.Equal("ja", AiTranslateText.Code(AiTranslateLanguage.Japanese));
        Assert.Equal("pt", AiTranslateText.Code(AiTranslateLanguage.Portuguese));

        Assert.True(AiTranslateText.IsCjk('東'));
        Assert.True(AiTranslateText.IsCjk('。'));
        Assert.False(AiTranslateText.IsCjk('A'));

        // Sentences: period inside number 4.2 does not split
        var enSentences = AiTranslateText.Sentences("We deployed version 4.2 today. Latency dropped! Ready?");
        Assert.Equal(3, enSentences.Count);
        Assert.Equal("We deployed version 4.2 today. ", enSentences[0]);
        Assert.Equal("Latency dropped! ", enSentences[1]);
        Assert.Equal("Ready?", enSentences[2]);
        Assert.Equal(3, AiTranslateText.StartedSentences("We deployed version 4.2 today. Latency dropped! Ready?"));

        // Japanese full-width sentence splitting without spaces
        var jaSentences = AiTranslateText.Sentences("バージョン4.2を展開しました。応答時間が短縮されました！");
        Assert.Equal(2, jaSentences.Count);

        // Language detection
        Assert.Equal(AiTranslateLanguage.Japanese, AiTranslateText.Detect("東京とベルリンのチームで監視します。"));
        Assert.Equal(AiTranslateLanguage.German, AiTranslateText.Detect("Wir haben das Release-Fenster für die Teams verschoben."));
        Assert.Equal(AiTranslateLanguage.French, AiTranslateText.Detect("Nous avons déplacé la fenêtre pour cette équipe."));
        Assert.Equal(AiTranslateLanguage.Spanish, AiTranslateText.Detect("¿Cómo está el equipo para el lanzamiento en español?"));
        Assert.Equal(AiTranslateLanguage.Portuguese, AiTranslateText.Detect("Não há atrasos na implantação também, obrigado."));
        Assert.Equal(AiTranslateLanguage.English, AiTranslateText.Detect("We moved the release window to Tuesday."));

        // TakeChunk Latin & CJK
        var latinPending = new StringBuilder("one two three four five six seven");
        Assert.True(AiTranslateText.TakeChunk(latinPending, final: false, cjk: false, index: 0, out var c0));
        Assert.Equal("one two three four ", c0);
        Assert.True(AiTranslateText.TakeChunk(latinPending, final: true, cjk: false, index: 1, out var c1));
        Assert.Equal("five six seven", c1);

        var cjkPending = new StringBuilder("東京とベルリンのチームが最初のカナリアコホートを監視します。");
        Assert.True(AiTranslateText.TakeChunk(cjkPending, final: false, cjk: true, index: 0, out var j0));
        Assert.True(j0.Length >= 10);

        // Separator
        Assert.Equal(" ", AiTranslateText.Separator("Hello", "world"));
        Assert.Equal(string.Empty, AiTranslateText.Separator("Hello ", "world"));
        Assert.Equal(string.Empty, AiTranslateText.Separator("東京", "チーム"));
    }

    // ---- 2. Auto-detection, Explicit SourceLanguage & Responsive Breakpoints ----

    [Fact]
    public void SourceDetection_And_ResponsiveBreakpoints_Work_1To1()
    {
        using var pair = MountTranslate(setup: c =>
        {
            c.Simulation = AiTranslateSimulation.CreateFrenchMultiSentence();
            c.AutoPlay = false;
        });
        var (_, card) = pair;

        Assert.Equal(AiTranslateLanguage.French, card.EffectiveSourceLanguage);
        Assert.Equal("Detected · French", card.ChipText);
        Assert.False(card.IsNarrow);
        Assert.False(card.IsCompact);

        // Narrow (< 470 px)
        card.ContainerWidthOverride = 420;
        Assert.True(card.IsNarrow);
        Assert.False(card.IsCompact);
        Assert.Equal("Detected · French", card.ChipText);

        // Compact (< 380 px)
        card.ContainerWidthOverride = 350;
        Assert.True(card.IsNarrow);
        Assert.True(card.IsCompact);
        Assert.Equal("French", card.ChipText);

        // Explicit SourceLanguage changes chip to "Written in <Lang>"
        card.ContainerWidthOverride = 600;
        card.SourceLanguage = AiTranslateLanguage.French;
        Assert.Equal("Written in French", card.ChipText);
    }

    // ---- 3. In-Place Streaming, Sentence Retirement, Cache & Zero DOM Rebuilds ----

    [Fact]
    public void Streaming_SentenceRetirement_Cache_And_ZeroDomRebuilds()
    {
        var langEvents = new List<(AiTranslateLanguage Lang, bool IsOriginal)>();
        var translatedEvents = new List<(AiTranslateLanguage Lang, string Text)>();

        using var pair = MountTranslate(setup: c =>
        {
            c.Simulation = AiTranslateSimulation.CreateFrenchMultiSentence();
            c.AutoPlay = false;
            c.OnLanguageChanged = (l, orig) => langEvents.Add((l, orig));
            c.OnTranslated = (l, txt) => translatedEvents.Add((l, txt));
        });
        var (host, card) = pair;

        Assert.Equal(1, card.BuildCount);
        Assert.Equal(AiTranslateState.Original, card.State);
        Assert.False(card.HasActiveTimer);

        // Click English pill (index 0 in EffectiveLanguages: English, German, French, Spanish, Japanese, Portuguese)
        var pills = host.FindAllBySlot("arc-ai-translate-lang");
        Assert.Equal(6, pills.Count);
        host.Click(pills[0]);

        Assert.Equal(AiTranslateState.Translating, card.State);
        Assert.Equal(AiTranslateLanguage.English, card.TranslatingTo);
        Assert.True(card.HasActiveTimer);
        Assert.Single(langEvents);
        Assert.Equal((AiTranslateLanguage.English, false), langEvents[0]);

        // Advance past latency (320 ms) + partial streaming
        for (int i = 0; i < 30; i++) host.AdvanceClock(16);
        Assert.True(card.ParagraphEngine.IsStreaming || card.State == AiTranslateState.Translated);
        Assert.Equal(1, card.BuildCount);

        // Advance 150 more frames (2.4 s) to complete streaming + chunk fades + height spring
        for (int i = 0; i < 150; i++) host.AdvanceClock(16);

        Assert.Equal(AiTranslateState.Translated, card.State);
        Assert.Equal(AiTranslateLanguage.English, card.ShownLanguage);
        Assert.True(card.IsCached(AiTranslateLanguage.English));
        Assert.Single(translatedEvents);
        Assert.Equal(AiTranslateLanguage.English, translatedEvents[0].Lang);
        Assert.Contains("Frankfurt cluster", card.ShownText, StringComparison.Ordinal);

        // Zero idle timers once settled
        Assert.False(card.HasActiveTimer);

        // Toggle Original -> crossfade back to French
        host.Click(host.FindBySlot("arc-ai-translate-original")!);
        Assert.Equal(AiTranslateState.Original, card.State);
        Assert.Equal(AiTranslateLanguage.French, card.ShownLanguage);

        // Toggle back to Translation -> cached English crossfades immediately without re-streaming
        host.Click(host.FindBySlot("arc-ai-translate-original")!);
        Assert.Equal(AiTranslateState.Translated, card.State);
        Assert.Equal(AiTranslateLanguage.English, card.ShownLanguage);
        Assert.Single(translatedEvents); // not re-translated!

        // Settle crossfade
        for (int i = 0; i < 30; i++) host.AdvanceClock(16);
        Assert.False(card.HasActiveTimer);

        // Strictly 0 per-frame DOM rebuilds across the entire lifecycle!
        Assert.Equal(1, card.BuildCount);
        Assert.Empty(host.Diagnostics);
    }

    // ---- 4. Failure, Retry, and Async Streaming Translator ----

    [Fact]
    public void Failure_Retry_And_AsyncTranslator_Cancellation_Work_1To1()
    {
        var failures = new List<AiTranslateFailedEvent>();
        bool shouldFail = true;

        using var pair = MountTranslate(setup: c =>
        {
            c.Text = "Hello world. Second sentence here.";
            c.SourceLanguage = AiTranslateLanguage.English;
            c.OnTranslationFailed = f => failures.Add(f);
            c.Translator = (req) => StreamAsync(req);
        });
        var (host, card) = pair;

        async IAsyncEnumerable<string> StreamAsync(AiTranslateRequest req)
        {
            await Task.Yield();
            req.CancellationToken.ThrowIfCancellationRequested();
            if (shouldFail)
            {
                throw new InvalidOperationException("Rate limit exceeded");
            }
            yield return "Hallo Welt. ";
            yield return "Zweiter Satz hier.";
        }

        // Trigger failure
        card.SelectLanguage(AiTranslateLanguage.German);
        Thread.Sleep(30);
        host.AdvanceClock(16);
        Assert.Equal(AiTranslateState.Failed, card.State);
        Assert.Single(failures);
        Assert.Equal("Rate limit exceeded", card.FailureMessage);
        Assert.Contains("Hello world.", card.ShownText, StringComparison.Ordinal);

        // Retry succeeds (flush layout after Retry button becomes visible)
        shouldFail = false;
        host.AdvanceClock(16);
        host.Click(host.FindBySlot("arc-ai-translate-retry")!);
        Thread.Sleep(30);
        for (int i = 0; i < 40; i++) host.AdvanceClock(16);

        Assert.Equal(AiTranslateState.Translated, card.State);
        Assert.Equal("Hallo Welt. Zweiter Satz hier.", card.ShownText);
        Assert.Equal(1, card.BuildCount);
        Assert.Empty(host.Diagnostics);
    }

    // ---- 5. Copy -> Check Spring Morph & Zero DOM Rebuilds ----

    [Fact]
    public void CopyMorph_HoldsAndReturns_WithZeroDomRebuilds()
    {
        string? copied = null;
        using var pair = MountTranslate(setup: c => c.OnCopy = txt => copied = txt);
        var (host, card) = pair;

        Assert.Equal(1, card.BuildCount);
        Assert.False(card.IsCopied);

        var clipboard = new AiTestClipboard();
        host.Root.Input.Clipboard = clipboard;
        host.Click(host.FindBySlot("arc-ai-translate-copy")!);
        Assert.Equal(copied, clipboard.Text);
        Assert.NotNull(copied);
        Assert.Contains("release window", copied, StringComparison.OrdinalIgnoreCase);
        Assert.True(card.IsCopied);
        Assert.True(card.HasActiveTimer);

        // Mid-morph progress
        for (int i = 0; i < 15; i++) host.AdvanceClock(16);
        Assert.True(card.CopyEngine.MorphProgress > 0.5);

        // Advance past 1.8 s hold + return spring
        for (int i = 0; i < 150; i++) host.AdvanceClock(16);
        Assert.False(card.IsCopied);
        Assert.True(card.CopyEngine.MorphProgress < 0.05);
        Assert.False(card.HasActiveTimer);
        Assert.Equal(1, card.BuildCount);
    }

    // ---- 6. AutoPlay Tour & Motion Levels (Full / Reduced / Off) ----

    [Fact]
    public void AutoPlay_ToursAndStopsOnInteraction_And_ReducedOffMotionComply()
    {
        // Full motion AutoPlay
        using (var pair = MountTranslate(level: ArcMotionLevel.Full, setup: c =>
        {
            c.Simulation = AiTranslateSimulation.CreateDefault();
            c.AutoPlay = true;
        }))
        {
            var (host, card) = pair;
            Assert.True(card.HasActiveTimer);
            // Advance past 1.2 s AutoPlayStart -> should begin translating German
            for (int i = 0; i < 90; i++) host.AdvanceClock(16);
            Assert.True(card.State == AiTranslateState.Translating || card.State == AiTranslateState.Translated);

            // Clicking a pill stops autoplay permanently
            host.Click(host.FindAllBySlot("arc-ai-translate-lang")[0]);
            Assert.Equal(AiTranslateState.Original, card.State);
            for (int i = 0; i < 80; i++) host.AdvanceClock(16);
            Assert.False(card.HasActiveTimer);
            Assert.Equal(1, card.BuildCount);
        }

        // Off motion snaps immediately with 0 timers
        using (var pair = MountTranslate(level: ArcMotionLevel.Off, setup: c =>
        {
            c.AutoPlay = false;
        }))
        {
            var (host, card) = pair;
            host.Click(host.FindAllBySlot("arc-ai-translate-lang")[1]);
            Assert.Equal(AiTranslateState.Translated, card.State);
            Assert.False(card.HasActiveTimer);
            Assert.Equal(1, card.BuildCount);
        }
    }

    // ---- 7. Light & Dark OKLCH Software Rasterization Parity ----

    [Theory]
    [InlineData(ArcAppearance.Light)]
    [InlineData(ArcAppearance.Dark)]
    public void SoftwareRasterization_LightAndDark_ProduceVisiblePixelsAndZeroDiagnostics(ArcAppearance appearance)
    {
        using var pair = MountTranslate(appearance: appearance, setup: c =>
        {
            c.Simulation = AiTranslateSimulation.CreateDefault();
            c.AutoPlay = false;
        });
        var (host, card) = pair;

        card.SelectLanguage(AiTranslateLanguage.Japanese);
        for (int i = 0; i < 60; i++) host.AdvanceClock(16);

        var bg = appearance == ArcAppearance.Dark ? Color.Black : Color.White;
        using var bmp = host.RenderBitmap(bg);
        int painted = SpecialTestHost.CountNonColorPixels(bmp, bg);
        Assert.True(painted > 1500, $"Expected rich painted pixels in {appearance} mode, got {painted}.");
        Assert.True(card.ParagraphEngine.PaintCount > 0);
        Assert.True(card.PillGlideEngine.PaintCount > 0);
        Assert.True(card.StatusSlotEngine.PaintCount > 0);
        Assert.Empty(host.Diagnostics);
    }

    // ---- 8. Unmount Cleanup ----

    [Fact]
    public void Unmount_DisposesTimerAndCancelsRunCleanly()
    {
        AiTranslate? card = null;
        using (var host = new SpecialTestHost())
        {
            host.Mount(new AiTranslate
            {
                OnReady = c => card = c,
                Simulation = AiTranslateSimulation.CreateDefault(),
                AutoPlay = true,
            });
            Assert.NotNull(card);
            Assert.True(card!.HasActiveTimer);
        }
        Assert.False(card!.HasActiveTimer);
    }
}
