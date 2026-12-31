using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AwA.Arc;
using AwA.Arc.Special.Ai;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Platform;
using AwAUI.UI;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special.Tests.Fidelity;

/// <summary>
/// 1:1 Fidelity and extreme-performance verification suite for <see cref="DesignToCode"/> against official
/// <c>TKCode.Arc.Special.Ai.DesignToCode</c>:
/// <list type="bullet">
///   <item>Pure format rules (<see cref="DesignToCodeFormat"/>), labels (<see cref="DesignToCodeLabels"/>), region clamping (0..1 legacy &amp; 0..100 percent), and <see cref="DesignToCodeWordPacer"/> cadence.</item>
///   <item>Full simulated run (<c>Ready → Analyzing → Writing → Done</c>), 5 official Pricing Card regions, exact <c>PricingCard.tsx</c> output, and callbacks.</item>
///   <item><c>Full</c>, <c>Reduced</c>, and <c>Off</c> motion compliance (scanline reveal, word-paced streaming with 140 ms fades vs part-by-part without fades).</item>
///   <item>Custom async <see cref="DesignToCode.Generator"/> (region/chunk linking, cancellation on Stop, late write ignore, failure &amp; Try again).</item>
///   <item>Interactive Code ↔ Preview crossfade, working Pricing Card Monthly/Yearly toggle, custom <see cref="DesignToCode.PreviewFactory"/>, and framework target tabs (<c>tsx</c> / <c>awaui</c> / <c>html</c>).</item>
///   <item>Drop zone, file validation, Remove, Choose file, Use sample, Import design file, drag cover, Copy → Check 1.9 s morph, responsive 640/520/440 px breakpoints, and Escape stop.</item>
///   <item>Extreme performance: 0 per-frame DOM rebuilds (<c>BuildCount</c> strictly constant across 180+ scanning/streaming frames), cached line layouts, 0 idle timers when settled/unmounted, Light &amp; Dark OKLCH rendering.</item>
/// </list>
/// </summary>
[Collection("SpecialTheme")]
public sealed partial class DesignToCodeFidelityTests
{
    private readonly record struct MountedCard(SpecialTestHost Host, DesignToCode Card) : IDisposable
    {
        public void Dispose() => Host.Dispose();
    }

    private static MountedCard MountCard(
        ArcMotionLevel level = ArcMotionLevel.Off,
        ArcAppearance appearance = ArcAppearance.Light,
        float width = 820f,
        float height = 760f,
        Action<DesignToCode>? setup = null)
    {
        var host = new SpecialTestHost(width: width, height: height);
        ArcThemeManager.Apply(ArcThemeState.Default with { Appearance = appearance, MotionLevel = level });
        DesignToCode? mounted = null;
        var card = new DesignToCode
        {
            AutoPlay = false,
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

    private static void Run(SpecialTestHost host, DesignToCode card, double seconds)
    {
        card.Advance(seconds);
        host.Frame();
    }

    private static void RunUntil(SpecialTestHost host, DesignToCode card, Func<bool> predicate, double limit = 20.0)
    {
        double spent = 0.0;
        while (!predicate() && spent < limit)
        {
            card.Advance(0.1);
            spent += 0.1;
            host.Frame();
        }
        Assert.True(predicate(), $"Condition did not become true within {limit}s (Phase={card.Phase}, CodeLen={card.Code.Length}).");
    }

    private static string DefaultReactCode => string.Concat(DesignToCodeSimulation.DefaultReactParts.Select(p => p.Text));

    private static int CountWords(string text)
        => text.Split([' ', '\n', '\t'], StringSplitOptions.RemoveEmptyEntries).Length;

    // ---- 1. Pure Rules, Labels, Region Normalization & WordPacer ----

    [Fact]
    public void Format_Rules_And_Labels_Match_Official_TKCode_Exact_Specs()
    {
        Assert.True(DesignToCodeFormat.Accepts("image/png,image/jpeg,image/webp", "a.PNG"));
        Assert.True(DesignToCodeFormat.Accepts("image/png,image/jpeg,image/webp", "a.jpg"));
        Assert.False(DesignToCodeFormat.Accepts("image/png,image/jpeg,image/webp", "a.gif"));
        Assert.True(DesignToCodeFormat.Accepts("image/*", "a.gif"));
        Assert.True(DesignToCodeFormat.Accepts(".fig, .png", "a.fig"));
        Assert.True(DesignToCodeFormat.Accepts("", "anything.bin"));

        Assert.Equal("PNG, JPEG or WebP", DesignToCodeFormat.TypesText("image/png,image/jpeg,image/webp"));
        Assert.Equal("PNG", DesignToCodeFormat.TypesText("image/png"));
        Assert.Equal("PNG or JPEG", DesignToCodeFormat.TypesText(".png,.jpg"));

        Assert.Equal("10 MB", DesignToCodeFormat.SizeText(10L * 1024 * 1024));
        Assert.Equal("1.5 MB", DesignToCodeFormat.SizeText(1536L * 1024));
        Assert.Equal("500 KB", DesignToCodeFormat.SizeText(500L * 1024));

        Assert.Equal(0, DesignToCodeFormat.LineCount(""));
        Assert.Equal(1, DesignToCodeFormat.LineCount("a"));
        Assert.Equal(2, DesignToCodeFormat.LineCount("a\nb\n"));
        Assert.Equal(2, DesignToCodeFormat.LineCount("a\nb"));

        var labels = DesignToCodeLabels.Default;
        Assert.Equal("1 region", labels.Regions(1));
        Assert.Equal("5 regions", labels.Regions(5));
        Assert.Equal("52 lines in 3.4s", labels.DoneMeta(52, TimeSpan.FromSeconds(3.44)));
        Assert.Equal("Generation failed. Try again.", labels.Failed(""));
        Assert.Equal("Writing code.", labels.AnnounceRegions([]));
        Assert.Equal("Found 1 region: Price. Writing code.", labels.AnnounceRegions(["Price"]));
        Assert.Equal("PNG, up to 10 MB", labels.DropHint("PNG", "10 MB"));
    }

    [Fact]
    public void Region_Clamps_Both_Percent_And_Legacy_Normalized_Coordinates()
    {
        var pct = DesignToCodeRegion.FromPercent("a", "A", 90, -5, 30, 120);
        var fp = pct.Fraction;
        Assert.InRange(fp.X, 0.899f, 0.901f);
        Assert.InRange(fp.Y, 0f, 0.001f);
        Assert.InRange(fp.Width, 0.099f, 0.101f);
        Assert.InRange(fp.Height, 0.999f, 1.001f);

        // Legacy 0..1 floats remain 100% compatible
        var legacy = new DesignToCodeRegion("hdr", "Header", 0.08f, 0.10f, 0.84f, 0.20f);
        var fl = legacy.Fraction;
        Assert.InRange(fl.X, 0.079f, 0.081f);
        Assert.InRange(fl.Y, 0.099f, 0.101f);
        Assert.InRange(fl.Width, 0.839f, 0.841f);
        Assert.InRange(fl.Height, 0.199f, 0.201f);

        // Default sample parts cover every region in exact order
        var partRegions = DesignToCodeSimulation.DefaultReactParts
            .Where(p => p.RegionId is not null)
            .Select(p => p.RegionId!)
            .ToArray();
        Assert.Equal(DesignToCodeSimulation.DefaultRegions.Select(r => r.Id).ToArray(), partRegions);
    }

    [Fact]
    public void WordPacer_Releases_Whole_Words_And_Drains_On_Complete()
    {
        var pacer = new DesignToCodeWordPacer();
        pacer.Push("export function PricingCard() { return true; }");
        Assert.True(pacer.PendingWords >= 6);

        string? first = pacer.Tick(TimeSpan.Zero);
        Assert.NotNull(first);
        Assert.InRange(CountWords(first!), 1, 8);

        // Within MinInterval (34ms), returns null with zero work
        Assert.Null(pacer.Tick(TimeSpan.FromMilliseconds(20)));

        pacer.Complete();
        var collected = first!;
        var t = TimeSpan.FromMilliseconds(40);
        for (int i = 0; i < 40 && !pacer.IsFinished; i++)
        {
            if (pacer.Tick(t) is { } batch) collected += batch;
            t += TimeSpan.FromMilliseconds(40);
        }
        Assert.True(pacer.IsFinished);
        Assert.Equal("export function PricingCard() { return true; }", collected);
    }

    // ---- 2. Initial States & Simulated Run ----

    [Fact]
    public void Opens_On_Sample_Design_And_Completes_Full_Simulated_Run()
    {
        using var env = MountCard(ArcMotionLevel.Off);
        var (host, card) = env;

        Assert.Equal(DesignToCodePhase.Ready, card.Phase);
        Assert.Same(DesignToCodeSimulation.DefaultSource, card.EffectiveSource);
        Assert.Null(card.Source);
        Assert.Equal("Ready", card.StatusParts.Label);
        Assert.Equal("pricing-card.png", card.StatusParts.File);
        Assert.Equal(string.Empty, card.Code);
        Assert.Equal(DesignToCodeView.Code, card.View);
        Assert.False(card.IsClockActive); // 0 idle timers!

        DesignToCodeCompletedEventArgs? completed = null;
        string? legacyCompleted = null;
        var phases = new List<DesignToCodePhase>();
        card.OnCompletedArgs = args => completed = args;
        card.OnCompleted = code => legacyCompleted = code;
        card.OnPhaseChanged = p => phases.Add(p);

        card.Generate();
        Assert.Equal(DesignToCodePhase.Analyzing, card.Phase);
        Assert.True(card.IsSimulated);
        Assert.Equal(5, card.DetectedRegions.Count);
        Assert.Equal("Stop", card.MainLabelEngine.Label);
        Assert.Contains("nothing was uploaded or opened", card.LastAnnouncement ?? "", StringComparison.Ordinal);
        Assert.True(double.IsNaN(card.CanvasEngine.ScanPosition));
        Assert.All(card.CanvasEngine.Views, v => Assert.True(v.IsRevealed));

        Run(host, card, 1.1);
        Assert.Equal(DesignToCodePhase.Writing, card.Phase);
        Assert.Equal("Found 5 regions: Header, Billing toggle, Price, Features, Button. Writing code.", card.LastAnnouncement);
        Assert.Equal("Writing", card.StatusParts.Label);
        Assert.Equal("PricingCard.tsx", card.StatusParts.File);
        Assert.Equal("5 regions", card.StatusParts.Meta);

        RunUntil(host, card, () => card.Phase == DesignToCodePhase.Done);
        Assert.Equal(DefaultReactCode, card.Code);
        Assert.Equal(DefaultReactCode, card.CodeEngine.Code);
        Assert.Equal(DefaultReactCode, legacyCompleted);
        Assert.NotNull(completed);
        Assert.Equal(DesignToCodeFormat.LineCount(DefaultReactCode), completed!.LineCount);
        Assert.Same(DesignToCodeSimulation.DefaultSource, completed.Design);
        Assert.True(completed.Elapsed > TimeSpan.FromSeconds(1));
        Assert.Equal("Regenerate", card.MainLabelEngine.Label);
        Assert.Equal("Done", card.StatusParts.Label);
        Assert.StartsWith($"{completed.LineCount} lines in ", card.StatusParts.Meta ?? "", StringComparison.Ordinal);
        Assert.Null(card.CanvasEngine.Active);
        Assert.Contains(DesignToCodePhase.Analyzing, phases);
        Assert.Contains(DesignToCodePhase.Writing, phases);
        Assert.Contains(DesignToCodePhase.Done, phases);
        Assert.False(card.IsClockActive); // Settled -> 0 idle timers!
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void Motion_Levels_Full_Reduced_Off_Behave_With_1To1_Fidelity()
    {
        // Reduced motion: reveals all regions immediately, writes one part every 0.3 s without chunk fades
        using (var env = MountCard(ArcMotionLevel.Reduced))
        {
            var (host, card) = env;
            card.Generate();
            Assert.All(card.CanvasEngine.Views, v => Assert.True(v.IsRevealed));
            RunUntil(host, card, () => card.Phase == DesignToCodePhase.Writing && card.Code.Length > 0, 3.0);
            Assert.Equal(DesignToCodeSimulation.DefaultReactParts[0].Text, card.Code);
            Assert.Empty(card.CodeEngine.FadesSnapshot());

            RunUntil(host, card, () => card.Code.Length > DesignToCodeSimulation.DefaultReactParts[0].Text.Length, 3.0);
            Assert.Equal(
                DesignToCodeSimulation.DefaultReactParts[0].Text + DesignToCodeSimulation.DefaultReactParts[1].Text,
                card.Code);
            Assert.Equal("header", card.CanvasEngine.Active);
            Assert.Equal("header", card.CodeEngine.WritingRegion);
        }

        // Full motion: scanline sweeps 0..1 revealing regions as it crosses their Y, then streams <= 8 words/batch with fades
        using (var env = MountCard(ArcMotionLevel.Full))
        {
            var (host, card) = env;
            card.Generate();
            Run(host, card, 0.2);
            Assert.InRange(card.CanvasEngine.ScanPosition, 0.15, 0.25);
            Assert.True(card.CanvasEngine.Views.Single(v => v.Region.Id == "header").IsRevealed);
            Assert.False(card.CanvasEngine.Views.Single(v => v.Region.Id == "billing").IsRevealed);

            Run(host, card, 0.5);
            Assert.True(card.CanvasEngine.Views.Single(v => v.Region.Id == "features").IsRevealed);
            Assert.False(card.CanvasEngine.Views.Single(v => v.Region.Id == "cta").IsRevealed);

            RunUntil(host, card, () => card.Code.Length > 0, 2.0);
            Assert.Equal(DesignToCodePhase.Writing, card.Phase);
            Assert.True(double.IsNaN(card.CanvasEngine.ScanPosition));
            Assert.All(card.CanvasEngine.Views, v => Assert.True(v.IsRevealed));

            string before = card.Code;
            card.Advance(0.05);
            Assert.True(CountWords(card.Code[before.Length..]) <= 8);
            Assert.NotEmpty(card.CodeEngine.FadesSnapshot());

            RunUntil(host, card, () => card.Phase == DesignToCodePhase.Done);
            Assert.Equal(DefaultReactCode, card.Code);
            Assert.True(card.CodeEngine.HasTokens(0));
        }
    }

    // ---- 3. Custom Generator, Cancellation, Failure & Stop ----

    [Fact]
    public async Task Custom_Generator_Links_Regions_Handles_Failure_And_Ignores_Late_Writes_After_Stop()
    {
        var finish = new TaskCompletionSource();
        DesignToCodeContext? capturedCtx = null;
        var source = new DesignToCodeSource("signup.png", null, DesignToCodeSourceKind.File);

        using (var env = MountCard(ArcMotionLevel.Off, setup: c =>
        {
            c.Source = source;
            c.Generator = (_, ctx) =>
            {
                capturedCtx = ctx;
                return finish.Task;
            };
        }))
        {
            var (host, card) = env;
            card.Generate();
            Assert.False(card.IsSimulated);
            Assert.NotNull(capturedCtx);

            capturedCtx!.AddRegion(DesignToCodeRegion.FromPercent("form", "Form", 10, 20, 80, 50));
            capturedCtx.AddRegion(DesignToCodeRegion.FromPercent("submit", "Submit", 10, 75, 80, 10));
            Assert.Equal(["form", "submit"], card.DetectedRegions.Select(r => r.Id).ToArray());

            capturedCtx.Write("export function Signup() {\n");
            capturedCtx.Write("  <form>\n", "form");
            capturedCtx.Write("  <button>Sign up</button>\n", "submit");
            capturedCtx.Write("}\n");

            Run(host, card, 1.2);
            Assert.Equal(DesignToCodePhase.Writing, card.Phase);

            finish.SetResult();
            await Task.Yield();
            RunUntil(host, card, () => card.Phase == DesignToCodePhase.Done, 5.0);

            Assert.Equal("export function Signup() {\n  <form>\n  <button>Sign up</button>\n}\n", card.Code);
            Assert.Equal(new string?[] { null, "form", "submit", null }, card.CodeEngine.LineRegions().ToArray());
            Assert.Equal((2, 2), card.CodeEngine.LinesOf("submit"));
            Assert.Null(card.RegionAt(0));
            Assert.Equal("form", card.RegionAt(28));
        }

        // Failure -> Error + Try again
        var fail = new TaskCompletionSource();
        using (var env = MountCard(ArcMotionLevel.Off, setup: c =>
        {
            c.Source = source;
            c.Generator = async (_, ctx) =>
            {
                ctx.Write("const a = 1;\n");
                await fail.Task;
            };
        }))
        {
            var (host, card) = env;
            card.Generate();
            Run(host, card, 1.2);
            fail.SetException(new InvalidOperationException("the model timed out"));
            await Task.Yield();
            host.Frame();

            Assert.Equal(DesignToCodePhase.Error, card.Phase);
            Assert.Equal("Generation failed: the model timed out. Try again.", card.ErrorMessage);
            Assert.Equal(card.ErrorMessage, card.StatusParts.Label);
            Assert.Equal("Try again", card.MainLabelEngine.Label);
        }

        // Stopping cancels CancellationToken & ignores late writes
        DesignToCodeContext? stopCtx = null;
        using (var env = MountCard(ArcMotionLevel.Off, setup: c =>
        {
            c.Source = source;
            c.Generator = (_, ctx) =>
            {
                stopCtx = ctx;
                return Task.Delay(Timeout.Infinite, ctx.CancellationToken);
            };
        }))
        {
            var (host, card) = env;
            card.Generate();
            Assert.False(stopCtx!.CancellationToken.IsCancellationRequested);
            card.Stop();
            Assert.True(stopCtx.CancellationToken.IsCancellationRequested);
            stopCtx.Write("late");
            stopCtx.AddRegion(DesignToCodeRegion.FromPercent("late", "Late", 0, 0, 10, 10));
            Run(host, card, 1.0);
            Assert.Equal(string.Empty, card.Code);
            Assert.Empty(card.DetectedRegions);
            Assert.Equal(DesignToCodePhase.Stopped, card.Phase);
            Assert.Equal("Partial code kept", card.StatusParts.Meta);
        }
    }

    // ---- 4. Interactive Preview, Target Tabs, Region Linking, Copy, Drop/Import, AutoPlay & Breakpoints ----

    [Fact]
    public async Task Preview_Targets_RegionLinking_Copy_DropZone_Import_And_Breakpoints_Work()
    {
        using var env = MountCard(ArcMotionLevel.Full, setup: c => c.ShowTargetTabs = true);
        var (host, card) = env;

        card.Generate();
        RunUntil(host, card, () => card.Phase == DesignToCodePhase.Done);

        // Render once so canvas ShotRect and tag rects are populated
        using (var bmp = host.RenderBitmap())
        {
            Assert.True(bmp.Width > 0 && bmp.Height > 0);
        }

        // Canvas smallest-box hit testing & region linking
        var priceRegion = card.CanvasEngine.Views.Single(v => v.Region.Id == "price").Region;
        var priceBox = card.CanvasEngine.BoxOf(priceRegion);
        Assert.True(priceBox.Width > 0f);
        Assert.Equal("price", card.CanvasEngine.RegionAt(new Point(priceBox.X + priceBox.Width * 0.5f, priceBox.Y + priceBox.Height * 0.5f)));
        Assert.Null(card.CanvasEngine.RegionAt(new Point(1f, 1f)));
        Assert.InRange(card.CanvasEngine.ShotRect.Width / card.CanvasEngine.ShotRect.Height, 0.78f, 0.82f);

        card.InvokeRegion("price");
        Assert.Equal("price", card.HighlightedRegion);
        Assert.Equal("price", card.CodeEngine.HighlightedRegion);
        Assert.True(card.CanvasEngine.IsHighlighted("price"));

        // Switch target tabs (tsx -> awaui -> html)
        card.SelectTarget("awaui");
        host.Frame();
        Assert.Equal("PricingCard.cs", card.EffectiveFileName);
        Assert.Equal("cs", card.EffectiveLanguage);
        Assert.Contains("public sealed partial class PricingCard", card.Code, StringComparison.Ordinal);

        card.SelectTarget("html");
        host.Frame();
        Assert.Equal("pricing-card.html", card.EffectiveFileName);
        Assert.Contains("<article class=\"pricing-card\"", card.Code, StringComparison.Ordinal);

        // Copy code triggers 1.9s Copy -> Check spring morph and returns cleanly
        string? copied = null;
        card.OnCopied = s => copied = s;
        card.CopyCode();
        Assert.Equal(card.Code, copied);
        Assert.True(card.CopyEngine.IsCopied);
        Run(host, card, 2.3);
        Assert.False(card.CopyEngine.IsCopied);

        // Interactive Preview tab & PricingCard Monthly ($24) <-> Yearly ($19)
        card.View = DesignToCodeView.Preview;
        Run(host, card, 0.3);
        Assert.Equal(DesignToCodeView.Preview, card.View);
        Assert.NotNull(card.PricingPreview);
        Assert.Equal(24, card.PricingPreview!.ShownPrice);
        card.PricingPreview.IsYearly = true;
        Assert.Equal(19, card.PricingPreview.ShownPrice);

        // New Generate returns to Code and resets preview back to Monthly
        card.Generate();
        Assert.Equal(DesignToCodeView.Code, card.View);
        Assert.False(card.PricingPreview.IsYearly);
        RunUntil(host, card, () => card.Phase == DesignToCodePhase.Done);

        // Remove -> Drop zone -> Validation -> Use sample -> Simulated Import -> Custom Importer
        card.RemoveDesign();
        host.Frame();
        Assert.Equal(DesignToCodePhase.Empty, card.Phase);
        Assert.Null(card.EffectiveSource);
        Assert.False(card.LoadFile("anim.gif", null));
        Assert.Equal("That file type isn't supported. Choose a PNG, JPEG or WebP image.", card.ErrorMessage);
        Assert.False(card.LoadFile("huge.png", null, 11L * 1024 * 1024));
        Assert.Equal("That file is over 10 MB. Choose a smaller image.", card.ErrorMessage);

        card.UseSample();
        host.Frame();
        Assert.Equal(DesignToCodePhase.Ready, card.Phase);
        Assert.Null(card.ErrorMessage);

        await card.ImportDesignFileAsync();
        Assert.Equal(DesignToCodeSourceKind.DesignFile, card.Source!.Kind);
        Assert.Equal("Pricing / Pro card", card.Source.Name);

        var customFrame = new DesignToCodeSource("Checkout / Summary", null, DesignToCodeSourceKind.DesignFile);
        card.DesignFileImporter = _ => Task.FromResult<DesignToCodeSource?>(customFrame);
        await card.ImportDesignFileAsync();
        Assert.Same(customFrame, card.Source);

        // Drag cover toggle
        card.SetDragging(true);
        Assert.True(card.IsDragging);
        card.SetDragging(false);
        Assert.False(card.IsDragging);

        // Responsive breakpoints: 820 (split) -> 600 (stacked) -> 500 (compact) -> 400 (narrow)
        card.SetWidthForTest(820f);
        Assert.False(card.IsStackedLayout);
        Assert.False(card.IsCompactLayout);
        Assert.False(card.IsNarrowLayout);

        card.SetWidthForTest(600f);
        Assert.True(card.IsStackedLayout);
        Assert.False(card.IsCompactLayout);

        card.SetWidthForTest(500f);
        Assert.True(card.IsCompactLayout);
        Assert.Null(card.StatusParts.File);

        card.SetWidthForTest(400f);
        Assert.True(card.IsNarrowLayout);
        Assert.Null(card.StatusParts.Meta);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void Stacked_And_Split_Preserve_The_Code_And_Preview_Viewport()
    {
        using var mounted = MountCard(width: 647, height: 920);
        var (host, card) = mounted;
        Rect Bounds(string part) => host.FindBySlot("arc-design-to-code-" + part)!.GetBoundingClientRect();
        card.Generate();
        RunUntil(host, card, () => card.Phase == DesignToCodePhase.Done);
        foreach (int width in new[] { 615, 360, 655, 876, 415 })
        {
            host.Layout(width + 32, 920);
            Assert.Equal(352, Bounds("output-pane").Height, 1);
            Assert.True(Bounds("code-surface").Height >= 260);
            Assert.True(Bounds("code-surface").Bottom <= Bounds("footer").Top + 1);
            if (width < 640) Assert.True(Bounds("output-pane").Top >= Bounds("design-pane").Bottom);
            else Assert.True(Bounds("output-pane").Left >= Bounds("design-pane").Right);
        }

        card.View = DesignToCodeView.Preview;
        host.Frame();
        Assert.True(Bounds("preview-layer").Height >= 260);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void PricingCard_ScanAndTabsKeepFocusAndCodeAligned()
    {
        using var host = new SpecialTestHost(width: 640, height: 900);
        ArcThemeManager.Apply(ArcThemeState.Default with { MotionLevel = ArcMotionLevel.Full });
        var card = DesignToCode.CreatePricingCard();
        card.UsesManualTime = true;
        host.Mount(card);
        Element Part(string name) => host.FindBySlot("arc-design-to-code-" + name)!;
        bool Tabbable(string name) => host.Root.FocusManager.GetTabOrder().Contains(Part(name));
        Assert.Equal(DesignToCodePhase.Ready, card.Phase);
        Assert.False(Tabbable("copy"));
        Assert.False(card.IsStackedLayout);
        Assert.Null(host.FindBySlot("arc-design-to-code-target-tabs"));
        Assert.Equal("Claude Sonnet 5.5", card.ModelName);
        Assert.Equal(new Size(1440, 1080), card.EffectiveSource!.SketchSize);
        int builds = card.BuildCount;
        Run(host, card, 0.9);
        Assert.Equal(DesignToCodePhase.Analyzing, card.Phase);
        Assert.InRange(card.CanvasEngine.ScanPosition, 0.43, 0.54);
        Assert.Equal(4, host.FindAllBySlot("arc-design-to-code-region").Count);
        Assert.False(Tabbable("import"));
        RunUntil(host, card, () => card.Phase == DesignToCodePhase.Done);
        Assert.Equal(builds, card.BuildCount);
        Assert.True(Tabbable("import"));
        Assert.True(Tabbable("copy"));
        Assert.True(Tabbable("view-code"));
        Assert.False(Tabbable("view-preview"));
        Assert.Contains("Start 14-day trial", card.Code, StringComparison.Ordinal);
        Assert.Contains("Up to 20 seats", card.Code, StringComparison.Ordinal);
        Assert.DoesNotContain("./icons", card.Code, StringComparison.Ordinal);
        using (var frame = host.RenderBitmap()) Assert.True(frame.Height > 0);
        var tags = host.FindAllBySlot("arc-design-to-code-region");
        Assert.Equal(5, tags.Count);
        var price = tags[2];
        Assert.Equal("Price: show its code", price.GetAttribute("aria-label"));
        host.Click(price);
        Assert.True(card.IsAutoPlayStopped);
        Assert.Equal("price", card.HighlightedRegion);
        host.KeyDown(price, "ArrowDown");
        Assert.Equal("features", card.HighlightedRegion);
        Assert.Same(tags[3], host.Focused);
        Assert.Equal("features", card.CodeEngine.HighlightedRegion);
        host.KeyDown(Part("code-surface"), "Home");
        Assert.Equal(0, card.CodeEngine.ScrollY);
        host.KeyDown(null, "PageDown");
        Assert.True(card.CodeEngine.ScrollY > 0);
        host.KeyDown(Part("view-code"), "ArrowRight");
        Run(host, card, 0.2);
        Assert.Equal(DesignToCodeView.Preview, card.View);
        Assert.Same(Part("view-preview"), host.Focused);
        Assert.False(Tabbable("view-code"));
        Assert.True(Tabbable("view-preview"));
        Assert.False(Tabbable("code-surface"));
        foreach (int width in new[] { 640, 639, 520, 519, 440, 439, 304, 655 })
        {
            host.Layout(width, 900);
            var output = Part("output-pane").GetBoundingClientRect();
            var preview = Part("pricing-preview").GetBoundingClientRect();
            Assert.Equal(width < 640, card.IsStackedLayout);
            Assert.Equal(width < 520, card.IsCompactLayout);
            Assert.Equal(width < 440, card.IsNarrowLayout);
            Assert.True(Part("copy").GetBoundingClientRect().Right <= output.Right);
            Assert.True(preview.Width > 0 && preview.Right <= output.Right && preview.Bottom <= output.Bottom);
        }
        host.KeyDown(Part("view-preview"), "ArrowLeft");
        Run(host, card, 0.2);
        Assert.Equal(DesignToCodeView.Code, card.View);
        Assert.True(Tabbable("code-surface"));
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void PricingCard_PreviewChangesBillingAndEscapeKeepsTheVisibleCode()
    {
        using var host = new SpecialTestHost(width: 655, height: 840);
        ArcThemeManager.Apply(ArcThemeState.Default with { MotionLevel = ArcMotionLevel.Full });
        var card = DesignToCode.CreatePricingCard();
        card.UsesManualTime = true;
        host.Mount(card);
        RunUntil(host, card, () => card.Phase == DesignToCodePhase.Done);
        string full = card.Code;
        Run(host, card, DesignToCodeToken.HoldCodeSeconds + 0.2);
        Assert.Equal(DesignToCodeView.Preview, card.View);
        Assert.Equal(24, card.PricingPreview!.ShownPrice);
        Run(host, card, DesignToCodeToken.PreviewActionSeconds);
        Assert.Equal(19, card.PricingPreview.ShownPrice);
        Run(host, card, DesignToCodeToken.HoldPreviewSeconds - DesignToCodeToken.PreviewActionSeconds);
        Assert.Equal(DesignToCodePhase.Analyzing, card.Phase);
        Assert.Equal(24, card.PricingPreview.ShownPrice);
        Run(host, card, 1.4);
        string partial = card.Code;
        Assert.NotEmpty(partial);
        Assert.True(partial.Length < full.Length);
        host.KeyDown(host.FindBySlot("arc-design-to-code-code-surface"), "Escape");
        Run(host, card, 2);
        Assert.Equal(DesignToCodePhase.Stopped, card.Phase);
        Assert.Equal(partial, card.Code);
        Assert.False(card.IsClockActive);
        Assert.Empty(host.Diagnostics);
    }

    private sealed class Screenshot(string name, byte[] data, Task<long>? size = null) : StorageFile
    {
        public override string Name => name;
        public override string Path => string.Empty;
        public override Task<Stream> OpenReadAsync() => Task.FromResult<Stream>(new MemoryStream(data));
        public override Task<Stream> OpenWriteAsync() => throw new NotSupportedException();
        public override Task<long> GetSizeAsync() => size ?? Task.FromResult(-1L);
    }

    [Fact]
    public async Task Local_Screenshots_Respect_Validation_And_Ignore_Stale_Reads()
    {
        using var mounted = MountCard();
        var (host, card) = mounted;
        using var bitmap = new Bitmap(new PixelSize(20, 10));
        byte[] png = AwAUI.Imaging.PngCodec.Encode(bitmap);
        Assert.True(await card.LoadFileAsync(new Screenshot("mock.png", png)));
        Assert.Equal("mock.png", card.Source!.Name);
        Assert.Equal(png.Length, card.Source.Size);
        Assert.NotNull(card.Source.Image);
        host.Frame();
        Assert.False(await card.LoadFileAsync(new Screenshot("invalid.png", [42])));
        Assert.Equal(DesignToCodeLabels.Default.Unreadable, card.ErrorMessage);
        Assert.False(await card.LoadFileAsync(new Screenshot("notes.txt", png)));
        Assert.Equal("mock.png", card.Source.Name);
        card.MaxFileSize = 10;
        Assert.False(await card.LoadFileAsync(new Screenshot("unknown-size.png", png)));
        Assert.Contains("over", card.ErrorMessage, StringComparison.Ordinal);
        card.MaxFileSize = 10 * 1024 * 1024;
        var delay = new TaskCompletionSource<long>();
        var pending = card.LoadFileAsync(new Screenshot("late.png", png, delay.Task));
        card.UseSample();
        delay.SetResult(png.Length);
        Assert.False(await pending);
        Assert.Equal(DesignToCodeSourceKind.Sample, card.Source.Kind);
        Assert.Null(card.ErrorMessage);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void AutoPlay_Loops_Through_Code_Preview_FlipBilling_And_Stops_On_Interaction()
    {
        using var env = MountCard(ArcMotionLevel.Full, setup: c => c.AutoPlay = true);
        var (host, card) = env;

        Run(host, card, 0.05);
        Assert.Equal(DesignToCodePhase.Analyzing, card.Phase);
        RunUntil(host, card, () => card.Phase == DesignToCodePhase.Done);

        // HoldCode -> transitions to Preview
        Run(host, card, DesignToCodeToken.HoldCodeSeconds + 0.1);
        Assert.Equal(DesignToCodeView.Preview, card.View);

        // PreviewAction at 1.4s flips billing to Yearly ($19)
        Run(host, card, DesignToCodeToken.PreviewActionSeconds + 0.1);
        Assert.NotNull(card.PricingPreview);
        Assert.True(card.PricingPreview!.IsYearly);

        // HoldPreview finishes -> restarts Analyzing in Code view
        Run(host, card, DesignToCodeToken.HoldPreviewSeconds - DesignToCodeToken.PreviewActionSeconds + 0.1);
        Assert.Equal(DesignToCodePhase.Analyzing, card.Phase);
        Assert.Equal(DesignToCodeView.Code, card.View);

        // Stopping autoplay lets the active run finish and then halts cleanly (0 idle timers)
        card.StopAutoPlay();
        Assert.True(card.IsAutoPlayStopped);
        RunUntil(host, card, () => card.Phase == DesignToCodePhase.Done);
        Run(host, card, DesignToCodeToken.HoldCodeSeconds + 1.0);
        Assert.Equal(DesignToCodeView.Code, card.View);
        Assert.False(card.IsClockActive);
    }

    // ---- 5. EXTREME PERFORMANCE: 0 Per-Frame DOM Rebuilds Across 180+ Frames & 0 Idle Timers ----

    [Fact]
    public void ExtremePerf_Zero_DomRebuilds_Across_180Plus_Scanning_And_Streaming_Frames_And_Zero_Idle_Timers()
    {
        using var env = MountCard(ArcMotionLevel.Full);
        var (host, card) = env;

        // Initial render settled in Ready -> 0 idle timers
        using (var _ = host.RenderBitmap()) { }
        Assert.False(card.IsClockActive);

        int baselineBuilds = card.BuildCount;
        card.Generate();

        // Advance 240+ frames (4+ full seconds @ 60 Hz) covering Analyzing scanline + 5 region reveals +
        // Writing syntax-highlighted streaming + 140 ms chunk fades + Done!
        int frames = 0;
        while (frames < 240 || card.Phase != DesignToCodePhase.Done)
        {
            card.Step(1.0 / 60.0);
            host.Frame();
            if (frames % 12 == 0)
            {
                using var frameBmp = host.RenderBitmap();
                Assert.True(frameBmp.Width > 0);
            }
            frames++;
            if (frames > 600) break;
        }

        Assert.Equal(DesignToCodePhase.Done, card.Phase);
        Assert.True(frames >= 180, $"Expected >= 180 animated frames, got {frames}.");

        // STRICT INVARIANT: 0 per-frame DOM rebuilds across the entire scan -> stream -> done lifecycle!
        Assert.Equal(baselineBuilds, card.BuildCount);

        // Finish any trailing fade-out/status-swap frames (0.5s) -> clock MUST shut off completely!
        Run(host, card, 0.5);
        Assert.False(card.IsClockActive);
        Assert.Equal(baselineBuilds, card.BuildCount);

        // Advancing clock while idle must do ZERO wasted repaints
        int canvasPaintsBefore = card.CanvasEngine.PaintCount;
        int codePaintsBefore = card.CodeEngine.PaintCount;
        host.AdvanceClock(500);
        Assert.Equal(canvasPaintsBefore, card.CanvasEngine.PaintCount);
        Assert.Equal(codePaintsBefore, card.CodeEngine.PaintCount);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void Light_And_Dark_Oklch_Rendering_And_Legacy_Props_Succeed_With_Zero_Diagnostics()
    {
        foreach (var appearance in new[] { ArcAppearance.Light, ArcAppearance.Dark })
        {
            using var env = MountCard(ArcMotionLevel.Full, appearance, setup: c =>
            {
                c.SourceName = "pricing-card.fig";
                c.FileName = "ProPlanCard.cs";
                c.ModelName = "Claude Sonnet · Vision";
                c.Regions =
                [
                    new("header", "Header", 0.08f, 0.08f, 0.84f, 0.16f),
                    new("cta", "Primary CTA", 0.08f, 0.80f, 0.84f, 0.12f),
                ];
                c.CodeLines =
                [
                    "public sealed class ProPlanCard : Component",
                    "{",
                    "    protected override Node Build() => new Button(\"Upgrade now\");",
                    "}",
                ];
            });
            var (host, card) = env;
            card.Generate();
            Run(host, card, 0.45); // Mid-scanline render
            using (var midBmp = host.RenderBitmap())
            {
                Assert.True(midBmp.Width > 0 && midBmp.Height > 0);
            }
            RunUntil(host, card, () => card.Phase == DesignToCodePhase.Done);
            using (var doneBmp = host.RenderBitmap())
            {
                Assert.True(doneBmp.Width > 0 && doneBmp.Height > 0);
            }
            Assert.Contains("ProPlanCard", card.Code, StringComparison.Ordinal);
            Assert.Empty(host.Diagnostics);
        }
    }
}
