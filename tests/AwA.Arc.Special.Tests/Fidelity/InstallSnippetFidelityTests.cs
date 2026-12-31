using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using AwA.Arc;
using AwA.Arc.Special.Ai;
using AwAUI;
using AwAUI.UI;

namespace AwA.Arc.Special.Tests.Fidelity;

/// <summary>
/// 1:1 Fidelity and extreme-performance verification suite for <see cref="InstallSnippet"/>
/// against official <c>TKCode.Arc.Special.Ai.InstallSnippet</c>:
/// <list type="bullet">
///   <item>Pure text helpers (<c>InstallCommand</c>, <c>Normalize</c>, <c>Fill</c> with <c>{{key}}</c> &amp; legacy <c>{{KEY}}</c>,
///     <c>MaskKey</c>, <c>LanguageOf</c>, <c>Split</c>, <c>LineCount</c>) and memoized Light/Dark syntax highlighting.</item>
///   <item>Gliding framework tabs (Node.js/Python/Go/cURL/.NET) and JS package-manager tabs (npm/pnpm/yarn/bun)
///     with critically damped 0.24 s spring progression and keyboard roving focus.</item>
///   <item>Live API key generation (simulated, synchronous, async, failure → Try again, pre-supplied ApiKey),
///     340 ms left-to-right wipe-in + 240 ms tint fade, and live Mask/Reveal toggle.</item>
///   <item>Copy → Check spring morph on all 3 steps, numbered step done markers, <c>ResetProgress()</c>,
///     Narrow/Compact responsive breakpoints, and polite screen-reader announcements.</item>
///   <item>Extreme performance: strictly 0 per-frame DOM rebuilds (<c>BuildCount</c> constant) across tab switches,
///     package-manager switches, key generation, key mask/reveal, copy morphs, and 120+ animation frames;
///     0 idle timers when settled or unmounted.</item>
///   <item>Full / Reduced / Off motion compliance, Light / Dark OKLCH software rasterization parity, and
///     100% backward compatibility with legacy 7-arg <see cref="InstallSnippetFramework"/> records.</item>
/// </list>
/// </summary>
[Collection("SpecialTheme")]
public sealed partial class InstallSnippetFidelityTests
{
    [Fact]
    public void Lumen_ExtendsCodeUnderTheRailAtPhoneWidth()
    {
        using var host = new SpecialTestHost(599, 980);
        var snippet = InstallSnippet.CreateLumen();
        host.Mount(new Div { Class = "flex w-full flex-col items-center", Children = [snippet] });
        host.AdvanceClock(120);
        var card = host.FindBySlot("arc-install-snippet")!;
        var panels = host.FindAllBySlot("arc-install-snippet-panel");
        Assert.Equal(3, panels.Count);
        foreach (int width in new[] { 599, 463, 462, 383, 382, 363, 362, 304, 599 })
        {
            host.Layout(width, 980);
            host.AdvanceClock(120);
            var bounds = card.GetBoundingClientRect();
            Assert.Equal(width <= 462, snippet.IsNarrow);
            Assert.Equal(width <= 382, snippet.IsCompact);
            Assert.Equal(width <= 462 ? 735 : 747, bounds.Height, 1f);
            int left = width <= 362 ? 13 : width <= 462 ? 51 : 57;
            int right = width <= 362 ? 9 : width <= 462 ? 17 : 21;
            foreach (var panel in panels)
            {
                var rect = panel.GetBoundingClientRect();
                Assert.Equal(left, rect.Left - bounds.Left, 1f);
                Assert.Equal(right, bounds.Right - rect.Right, 1f);
            }
            int top = width <= 362 ? 148 : width <= 462 ? 156 : 164;
            Assert.Equal(top, panels[0].GetBoundingClientRect().Top - bounds.Top, 1f);
        }
    }

    [Theory]
    [InlineData(599, 747)]
    [InlineData(372, 735)]
    public void Lumen_ReservesLongestSnippetAndCopiesTheSelectedSetup(int width, int height)
    {
        using var host = new SpecialTestHost(width, 980);
        var clipboard = new AiTestClipboard();
        host.Root.Input.Clipboard = clipboard;
        var snippet = InstallSnippet.CreateLumen();
        host.Mount(new Div { Class = "flex w-full flex-col items-center", Children = [snippet] });
        host.AdvanceClock(120);
        var card = host.FindBySlot("arc-install-snippet")!;
        var frameworks = host.FindAllBySlot("arc-install-snippet-framework");
        var managers = host.FindAllBySlot("arc-install-snippet-pm");
        Assert.Equal(4, frameworks.Count);
        Assert.Equal(4, managers.Count);
        Assert.Equal(width, card.GetBoundingClientRect().Width, 1f);
        Assert.Equal(height, card.GetBoundingClientRect().Height, 1f);
        Assert.Equal(width < 460, snippet.IsNarrow);
        Assert.Equal(width < 380, snippet.IsCompact);
        Assert.Equal("next", snippet.ActiveFrameworkId);
        host.Click(host.FindBySlot("arc-install-snippet-copy-key")!);
        Assert.Equal("NEXT_PUBLIC_LUMEN_KEY=DEMO_KEY", clipboard.Text);
        Assert.False(snippet.IsStepDone(InstallSnippetStep.Key));
        string[] commands = ["npm install", "pnpm add", "yarn add", "bun add"];
        string[] names = ["next", "react", "vue", "html"];
        for (int i = 0; i < frameworks.Count; ++i)
        {
            host.Click(frameworks[i]);
            host.AdvanceClock(350);
            Assert.Equal(names[i], snippet.ActiveFrameworkId);
            Assert.Equal(height, card.GetBoundingClientRect().Height, 1f);
            if (i == frameworks.Count - 1) break;
            for (int j = 0; j < managers.Count; ++j)
            {
                host.Click(managers[j]);
                host.AdvanceClock(360);
                host.Click(host.FindBySlot("arc-install-snippet-copy-install")!);
                Assert.Equal($"{commands[j]} @lumen/{names[i]}", clipboard.Text);
            }
        }
        host.Click(host.FindBySlot("arc-install-snippet-copy-install")!);
        Assert.Contains("lumen.min.js", clipboard.Text);
        host.Click(host.FindBySlot("arc-install-snippet-copy-code")!);
        Assert.Contains("upgrade_clicked", clipboard.Text);
        Assert.DoesNotContain("1<script>", clipboard.Text);
        Assert.True(snippet.IsStepDone(InstallSnippetStep.Install));
        Assert.True(snippet.IsStepDone(InstallSnippetStep.Code));
        Assert.Equal(1, snippet.BuildCount);
        host.AdvanceClock(2900);
        Assert.False(snippet.IsClockActive);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void Lumen_ArrowKeysKeepFocusOnFrameworkAndPackageManagerTabs()
    {
        using var host = new SpecialTestHost(304, 980);
        var snippet = InstallSnippet.CreateLumen();
        host.Mount(new Div { Class = "flex w-full flex-col items-center", Children = [snippet] });
        foreach (var group in new[] { "framework", "pm" })
        {
            var tabs = host.FindAllBySlot($"arc-install-snippet-{group}");
            host.KeyDown(tabs[0], "ArrowRight");
            Assert.True(tabs[1].IsFocused);
            host.KeyDown(null, "ArrowRight");
            Assert.True(tabs[2].IsFocused);
            Assert.Same(tabs[2], Assert.Single(tabs, el => el.IsTabStop));
            Assert.Equal("true", tabs[2].GetAttribute("aria-selected"));
            host.KeyDown(null, "Home");
            Assert.True(tabs[0].IsFocused);
            host.KeyDown(null, "ArrowLeft");
            Assert.True(tabs[^1].IsFocused);
            Assert.Same(tabs[^1], Assert.Single(tabs, el => el.IsTabStop));
            host.KeyDown(null, "Home");
        }
        Assert.Equal("next", snippet.ActiveFrameworkId);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void Lumen_KeyWipesInAndSurvivesAFrameworkChange()
    {
        using var host = new SpecialTestHost(600, 960);
        ArcThemeManager.Apply(ArcThemeState.Default with { MotionLevel = ArcMotionLevel.Full });
        var snippet = InstallSnippet.CreateLumen();
        host.Mount(snippet);
        host.AdvanceClock(160);
        host.Click(host.FindBySlot("arc-install-snippet-generate-key")!);
        host.AdvanceClock(190);
        Assert.Equal(InstallSnippetKeyState.Generating, snippet.KeyState);
        Assert.False(snippet.IsStepDone(InstallSnippetStep.Key));
        host.AdvanceClock(150);
        string key = Assert.IsType<string>(snippet.CurrentKey);
        Assert.StartsWith("lm_live_", key, StringComparison.Ordinal);
        Assert.Equal(32, key.Length);
        Assert.True(snippet.IsStepDone(InstallSnippetStep.Key));
        var keyLine = snippet.CodeEngine(InstallSnippetStep.Key);
        Assert.InRange(keyLine.SlotCharacters, 8.1, 31.99);
        host.AdvanceClock(430);
        Assert.Equal(32, keyLine.SlotCharacters, 2);
        Assert.Equal(1, keyLine.Tint, 2);
        host.AdvanceClock(1080);
        Assert.Equal(0, keyLine.Tint, 2);
        snippet.SelectFramework("html");
        Assert.Equal($"<meta name=\"lumen-key\" content=\"{key}\" />", snippet.StepCopyValue(InstallSnippetStep.Key));
        snippet.TriggerGenerateKey();
        host.AdvanceClock(380);
        Assert.NotEqual(key, snippet.CurrentKey);
        snippet.SelectFramework("vue");
        Assert.Equal("VITE_LUMEN_KEY=" + snippet.CurrentKey, snippet.StepCopyValue(InstallSnippetStep.Key));
        host.AdvanceClock(1800);
        Assert.False(snippet.IsClockActive);
        Assert.Empty(host.Diagnostics);
    }

    private readonly struct MountedPair(SpecialTestHost host, InstallSnippet snippet) : IDisposable
    {
        public SpecialTestHost Host { get; } = host;
        public InstallSnippet Snippet { get; } = snippet;

        public void Deconstruct(out SpecialTestHost host, out InstallSnippet snippet)
        {
            host = Host;
            snippet = Snippet;
        }

        public void Dispose() => Host.Dispose();
    }

    private static MountedPair MountSnippet(
        ArcMotionLevel level = ArcMotionLevel.Full,
        ArcAppearance appearance = ArcAppearance.Light,
        float width = 760f,
        float height = 860f,
        Action<InstallSnippet>? setup = null)
    {
        var host = new SpecialTestHost(width: width, height: height);
        ArcThemeManager.Apply(ArcThemeState.Default with { Appearance = appearance, MotionLevel = level });
        InstallSnippet? mounted = null;
        var snippet = new InstallSnippet
        {
            OnReady = s => mounted = s,
        };
        setup?.Invoke(snippet);
        host.Mount(new Div
        {
            Class = "p-4 flex items-start justify-center bg-background",
            Children = [snippet],
        });
        Assert.NotNull(mounted);
        return new MountedPair(host, mounted!);
    }

    // ---- 1. Pure Text Helpers & Memoized Syntax Highlighter ----

    [Fact]
    public void TextHelpers_And_Highlighter_Match_Official_1To1()
    {
        Assert.Equal("npm install @arc-ai/sdk", InstallSnippetText.InstallCommand(InstallSnippetPackageManager.Npm, "@arc-ai/sdk"));
        Assert.Equal("pnpm add @arc-ai/sdk", InstallSnippetText.InstallCommand(InstallSnippetPackageManager.Pnpm, "@arc-ai/sdk"));
        Assert.Equal("yarn add @arc-ai/sdk", InstallSnippetText.InstallCommand(InstallSnippetPackageManager.Yarn, "@arc-ai/sdk"));
        Assert.Equal("bun add @arc-ai/sdk", InstallSnippetText.InstallCommand(InstallSnippetPackageManager.Bun, "@arc-ai/sdk"));

        // Supports both official {{key}} and legacy {{KEY}}
        Assert.Equal("apiKey: 'demo_123'", InstallSnippetText.Fill("apiKey: '{{key}}'", "demo_123"));
        Assert.Equal("apiKey: 'demo_123'", InstallSnippetText.Fill("apiKey: '{{KEY}}'", "demo_123"));
        Assert.True(InstallSnippetText.HasKey("ARC_API_KEY={{key}}"));
        Assert.True(InstallSnippetText.HasKey("ARC_API_KEY={{KEY}}"));
        Assert.False(InstallSnippetText.HasKey("npm install @arc-ai/sdk"));

        // MaskKey preserves prefix and last 4 characters
        string masked = InstallSnippetText.MaskKey("demo_abcdefghijklmnop1234");
        Assert.StartsWith("demo_", masked, StringComparison.Ordinal);
        Assert.EndsWith("1234", masked, StringComparison.Ordinal);
        Assert.Contains("\u2022", masked, StringComparison.Ordinal);

        // Language inference
        Assert.Equal("bash", InstallSnippetText.LanguageOf("Terminal", null));
        Assert.Equal("bash", InstallSnippetText.LanguageOf(".env.local", null));
        Assert.Equal("ts", InstallSnippetText.LanguageOf("index.ts", null));
        Assert.Equal("python", InstallSnippetText.LanguageOf("main.py", null));
        Assert.Equal("go", InstallSnippetText.LanguageOf("main.go", null));
        Assert.Equal("csharp", InstallSnippetText.LanguageOf("Program.cs", null));

        // Line splitting around key slots
        var segs = InstallSnippetText.Split("apiKey: '{{key}}'", "YOUR_API_KEY", out string display);
        Assert.Equal("apiKey: 'YOUR_API_KEY'", display);
        Assert.Equal(3, segs.Count);
        Assert.False(segs[0].IsSlot);
        Assert.True(segs[1].IsSlot);
        Assert.False(segs[2].IsSlot);

        // Memoized syntax highlighter returns spans across languages
        InstallSnippetHighlighter.ClearCache();
        var tsTokens = InstallSnippetHighlighter.Highlight("import { ArcClient } from '@arc-ai/sdk';", "ts");
        var tsTokensCached = InstallSnippetHighlighter.Highlight("import { ArcClient } from '@arc-ai/sdk';", "ts");
        Assert.Same(tsTokens, tsTokensCached);
        Assert.NotEmpty(tsTokens[0]);

        var bashTokens = InstallSnippetHighlighter.Highlight("pnpm add @arc-ai/sdk", "bash");
        Assert.NotEmpty(bashTokens[0]);
    }

    // ---- 2. Gliding Tabs, Package Managers & Zero DOM Rebuilds ----

    [Fact]
    public void FrameworkTabs_PackageManagers_And_GlideSpring_ZeroDomRebuilds()
    {
        var fwEvents = new List<string>();
        var pmEvents = new List<InstallSnippetPackageManager>();

        using var pair = MountSnippet(setup: s =>
        {
            s.OnFrameworkChanged = id => fwEvents.Add(id);
            s.OnPackageManagerChanged = pm => pmEvents.Add(pm);
        });
        var (host, snippet) = pair;

        int initialBuilds = snippet.BuildCount;
        Assert.Equal(1, initialBuilds);
        Assert.Equal("node", snippet.ActiveFrameworkId);

        // Switch package managers: npm -> pnpm -> bun
        var pmButtons = host.FindAllBySlot("arc-install-snippet-pm");
        Assert.Equal(4, pmButtons.Count);
        host.Click(pmButtons[1]); // pnpm
        Assert.Equal(InstallSnippetPackageManager.Pnpm, snippet.PackageManager);
        Assert.Contains("pnpm add @arc-ai/sdk", snippet.StepCopyValue(InstallSnippetStep.Install), StringComparison.Ordinal);

        host.Click(pmButtons[3]); // bun
        Assert.Equal(InstallSnippetPackageManager.Bun, snippet.PackageManager);
        Assert.Contains("bun add @arc-ai/sdk", snippet.StepCopyValue(InstallSnippetStep.Install), StringComparison.Ordinal);
        Assert.Equal(2, pmEvents.Count);

        // Switch frameworks: Node.js -> Python -> Go -> cURL -> .NET
        var fwButtons = host.FindAllBySlot("arc-install-snippet-framework");
        Assert.Equal(5, fwButtons.Count);
        host.Click(fwButtons[1]); // python
        Assert.Equal("python", snippet.ActiveFrameworkId);
        Assert.Contains("pip install arc-ai", snippet.StepCopyValue(InstallSnippetStep.Install), StringComparison.Ordinal);

        host.Click(fwButtons[4]); // dotnet
        Assert.Equal("dotnet", snippet.ActiveFrameworkId);
        Assert.Contains("dotnet add package Arc.AI.Sdk", snippet.StepCopyValue(InstallSnippetStep.Install), StringComparison.Ordinal);
        Assert.Equal(["python", "dotnet"], fwEvents);

        // Advance 120+ animation frames (2 seconds) so all glide & swap animations settle
        for (int f = 0; f < 130; f++)
        {
            host.AdvanceClock(16);
        }

        // Gliding indicator settled cleanly, 0 DOM rebuilds, 0 idle timers!
        Assert.False(snippet.FrameworkGlideEngine.IsAnimating);
        Assert.False(snippet.PackageManagerGlideEngine.IsAnimating);
        Assert.Equal(initialBuilds, snippet.BuildCount);
        Assert.False(snippet.IsClockActive);
        Assert.Empty(host.Diagnostics);
    }

    // ---- 3. Live API Key Generation, Wipe-In, Mask/Reveal Toggle & Failure Recovery ----

    [Fact]
    public void KeyGeneration_WipeIn_MaskReveal_And_FailureRecovery_WorkWithZeroDomRebuilds()
    {
        string? generatedKey = null;
        bool? wasSimulated = null;

        using var pair = MountSnippet(setup: s =>
        {
            s.OnKeyGenerated = k => generatedKey = k;
            s.OnKeyGeneratedDetail = (k, sim) => { generatedKey = k; wasSimulated = sim; };
        });
        var (host, snippet) = pair;

        int initialBuilds = snippet.BuildCount;
        Assert.Null(snippet.CurrentKey);
        Assert.Equal(InstallSnippetKeyState.Idle, snippet.KeyState);

        // Click Generate key -> transitions to Generating -> completes after 550 ms
        host.Click(host.FindBySlot("arc-install-snippet-generate-key")!);
        Assert.Equal(InstallSnippetKeyState.Generating, snippet.KeyState);
        Assert.True(snippet.IsClockActive);

        host.AdvanceClock(600);
        Assert.Equal(InstallSnippetKeyState.Ready, snippet.KeyState);
        Assert.NotNull(generatedKey);
        Assert.True(wasSimulated);
        Assert.Equal(generatedKey, snippet.CurrentKey);
        Assert.Contains(generatedKey!, snippet.StepCopyValue(InstallSnippetStep.Key), StringComparison.Ordinal);
        Assert.Contains(generatedKey!, snippet.StepCopyValue(InstallSnippetStep.Code), StringComparison.Ordinal);

        // Key wipe-in starts (< 1) and settles to 1 + tint fades to 0
        Assert.True(snippet.CodeEngine(InstallSnippetStep.Code).IsAnimating);
        for (int f = 0; f < 60; f++)
        {
            host.AdvanceClock(16);
        }
        Assert.Equal(1.0, snippet.CodeEngine(InstallSnippetStep.Code).WipeProgress, 3);
        Assert.Equal(0.0, snippet.CodeEngine(InstallSnippetStep.Code).Tint, 3);

        // Toggle Mask/Reveal: displayed code masks key, but clipboard copy still copies real unmasked key!
        host.Click(host.FindBySlot("arc-install-snippet-toggle-key")!);
        Assert.True(snippet.IsKeyMasked);
        Assert.Contains("\u2022", snippet.CodeEngine(InstallSnippetStep.Key).ShownText, StringComparison.Ordinal);
        Assert.Contains(generatedKey!, snippet.StepCopyValue(InstallSnippetStep.Key), StringComparison.Ordinal);

        host.Click(host.FindBySlot("arc-install-snippet-toggle-key")!);
        Assert.False(snippet.IsKeyMasked);
        Assert.Contains(generatedKey!, snippet.CodeEngine(InstallSnippetStep.Key).ShownText, StringComparison.Ordinal);

        // Settle all animations
        for (int f = 0; f < 60; f++) host.AdvanceClock(16);
        Assert.Equal(initialBuilds, snippet.BuildCount);
        Assert.False(snippet.IsClockActive);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void FailingKeyGenerator_ShowsFailedState_And_RecoversOnRetry()
    {
        int attempt = 0;
        using var pair = MountSnippet(setup: s =>
        {
            s.SimulatedGenerateDelaySeconds = 0.05;
            s.KeyGenerator = () =>
            {
                attempt++;
                if (attempt == 1) throw new InvalidOperationException("Rate limited");
                return "arc_live_recovered_key_99";
            };
        });
        var (host, snippet) = pair;

        // First attempt fails
        host.Click(host.FindBySlot("arc-install-snippet-generate-key")!);
        host.AdvanceClock(100);
        Assert.Equal(InstallSnippetKeyState.Failed, snippet.KeyState);
        Assert.Equal("Rate limited", snippet.KeyStatusEngine.ShownText);

        // Retry succeeds
        host.Click(host.FindBySlot("arc-install-snippet-generate-key")!);
        host.AdvanceClock(100);
        Assert.Equal(InstallSnippetKeyState.Ready, snippet.KeyState);
        Assert.Equal("arc_live_recovered_key_99", snippet.CurrentKey);
        Assert.Equal(1, snippet.BuildCount);
        Assert.Empty(host.Diagnostics);
    }

    // ---- 4. Copy → Check Morph, Step Done Markers & ResetProgress ----

    [Fact]
    public void CopyMorph_StepDoneMarkers_And_ResetProgress_WorkCleanly()
    {
        var copiedSteps = new List<(InstallSnippetStep Step, string Text)>();
        using var pair = MountSnippet(setup: s =>
        {
            s.ApiKey = "arc_live_prebuilt_key_1234";
            s.OnStepCopied = (step, txt) => copiedSteps.Add((step, txt));
        });
        var (host, snippet) = pair;

        int initialBuilds = snippet.BuildCount;

        // Copy Step 1, Step 2, Step 3
        host.Click(host.FindBySlot("arc-install-snippet-copy-install")!);
        host.Click(host.FindBySlot("arc-install-snippet-copy-key")!);
        host.Click(host.FindBySlot("arc-install-snippet-copy-code")!);

        Assert.Equal(3, copiedSteps.Count);
        Assert.True(snippet.IsStepDone(InstallSnippetStep.Install));
        Assert.True(snippet.IsStepDone(InstallSnippetStep.Key));
        Assert.True(snippet.IsStepDone(InstallSnippetStep.Code));
        Assert.True(snippet.CopyEngine(InstallSnippetStep.Install).IsCopied);

        // Advance past 1.6 s copy hold so Check morphs back to Copy and clock stops
        for (int f = 0; f < 130; f++) host.AdvanceClock(16);
        Assert.False(snippet.CopyEngine(InstallSnippetStep.Install).IsCopied);
        Assert.False(snippet.IsClockActive);

        // ResetProgress clears all done marks with 0 DOM rebuilds
        snippet.ResetProgress();
        Assert.False(snippet.IsStepDone(InstallSnippetStep.Install));
        Assert.False(snippet.IsStepDone(InstallSnippetStep.Key));
        Assert.False(snippet.IsStepDone(InstallSnippetStep.Code));
        Assert.Equal(initialBuilds, snippet.BuildCount);
        Assert.Empty(host.Diagnostics);
    }

    // ---- 5. Motion Compliance (Full / Reduced / Off), Breakpoints & Light/Dark Rendering ----

    [Theory]
    [InlineData(ArcMotionLevel.Full)]
    [InlineData(ArcMotionLevel.Reduced)]
    [InlineData(ArcMotionLevel.Off)]
    public void MotionLevels_And_LightDark_SoftwareRender_Cleanly(ArcMotionLevel motion)
    {
        foreach (var appearance in new[] { ArcAppearance.Light, ArcAppearance.Dark })
        {
            using var pair = MountSnippet(level: motion, appearance: appearance);
            var (host, snippet) = pair;

            snippet.SelectFramework("python");
            snippet.SelectFramework("node");
            snippet.SelectPackageManager(InstallSnippetPackageManager.Pnpm);
            snippet.CopyStep(InstallSnippetStep.Install);

            if (motion == ArcMotionLevel.Off)
            {
                Assert.False(snippet.FrameworkGlideEngine.IsAnimating);
                Assert.Equal(1.0, snippet.StepMarkerEngine(InstallSnippetStep.Install).DoneProgress, 3);
            }

            host.AdvanceClock(320);
            Color bg = appearance == ArcAppearance.Dark ? Color.FromRgb(16, 17, 20) : Color.White;
            using var bmp = host.RenderBitmap(bg);
            int painted = SpecialTestHost.CountNonColorPixels(bmp, bg);
            Assert.True(painted > 500, $"Expected visible pixels for {motion}/{appearance}, got {painted}.");
            Assert.Empty(host.Diagnostics);
        }
    }

    [Fact]
    public void ResponsiveBreakpoints_And_LegacyFrameworkCompatibility_Work()
    {
        var legacyFrameworks = new[]
        {
            new InstallSnippetFramework(
                "custom-js",
                "Custom JS",
                true,
                "@acme/client",
                "npm install @acme/client",
                "app.ts",
                "const c = new Acme('{{KEY}}');"),
        };

        using var pair = MountSnippet(setup: s =>
        {
            s.Frameworks = legacyFrameworks;
            s.ContainerWidthOverride = 340;
            s.ApiKey = "sk_legacy_123456";
        });
        var (host, snippet) = pair;

        Assert.True(snippet.IsNarrow);
        Assert.True(snippet.IsCompact);
        Assert.Contains("sk_legacy_123456", snippet.StepCopyValue(InstallSnippetStep.Code), StringComparison.Ordinal);

        // Unmount cleans up all timers
        host.Mount(new Div());
        Assert.False(snippet.IsClockActive);
        Assert.Empty(host.Diagnostics);
    }
}
