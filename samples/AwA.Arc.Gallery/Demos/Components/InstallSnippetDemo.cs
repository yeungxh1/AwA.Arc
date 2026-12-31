using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Tasks;
using AwA.Arc.Gallery.Catalog;
using AwA.Arc.Special.Ai;
using AwAUI;
using AwAUI.UI;

namespace AwA.Arc.Gallery.Demos.Components;

/// <summary>
/// Dedicated 1:1 ArcGallery showcase and interactive Playground for <see cref="InstallSnippet"/>,
/// overriding <c>"install-snippet"</c> and its <c>special-ai-platform</c> group item via <see cref="ModuleInitializerAttribute"/>.
/// </summary>
public static partial class InstallSnippetDemo
{
#pragma warning disable CA2255
    [ModuleInitializer]
#pragma warning restore CA2255
    internal static void Register()
    {
        ComponentDemoRegistry.RegisterComponent("install-snippet", BuildSpec);
        ComponentDemoRegistry.RegisterSpecialItem(
            "special-ai-platform",
            "InstallSnippet",
            new SpecialDemoItem(
                "InstallSnippet",
                "1:1 Arc SDK quickstart & API-key onboarding card: gliding framework & package-manager tabs (npm/pnpm/yarn/bun/pip/go/curl/dotnet), syntax-highlighted snippets with live inline {{key}} wipe-in + Mask/Reveal toggle, Copy → Check spring morph, numbered step checkmarks, and 0 per-frame DOM rebuilds.",
                static () => new InstallSnippet()));
    }

    public static ComponentPageSpec BuildSpec()
    {
        var playground = AiPreview.CSharpPlayground(
            "InstallSnippet",
            [
                new PlaygroundKnob(
                    "Framework",
                    PlaygroundKnobKind.Choice,
                    "node",
                    Group: "SDK",
                    Choices:
                    [
                        new("node", "Node.js"),
                        new("python", "Python"),
                        new("go", "Go"),
                        new("curl", "cURL"),
                        new("dotnet", ".NET"),
                    ]),
                new PlaygroundKnob(
                    "PackageManager",
                    PlaygroundKnobKind.Choice,
                    "Npm",
                    Group: "SDK",
                    Choices:
                    [
                        new("Npm", "npm"),
                        new("Pnpm", "pnpm"),
                        new("Yarn", "yarn"),
                        new("Bun", "bun"),
                    ]),
                new PlaygroundKnob(
                    "KeyMode",
                    PlaygroundKnobKind.Choice,
                    "Simulated",
                    Group: "API Key",
                    Choices:
                    [
                        new("Simulated", "Simulated generator"),
                        new("Supplied", "Pre-supplied ApiKey"),
                        new("Failing", "Failing generator (Try again)"),
                    ]),
                new PlaygroundKnob("MaskApiKey", PlaygroundKnobKind.Switch, false, Group: "API Key"),
                new PlaygroundKnob("ShowVersion", PlaygroundKnobKind.Switch, true, Group: "Appearance"),
                new PlaygroundKnob(
                    "Motion",
                    PlaygroundKnobKind.Choice,
                    "Full",
                    Group: "Motion",
                    Choices:
                    [
                        new("Full", "Full"),
                        new("Reduced", "Reduced"),
                        new("Off", "Off"),
                    ]),
            ],
            (values, _) =>
            {
                string fw = KnobString(values, "Framework", "node");
                string pmStr = KnobString(values, "PackageManager", "Npm");
                string keyMode = KnobString(values, "KeyMode", "Simulated");
                bool maskKey = KnobBool(values, "MaskApiKey", false);
                bool showVersion = KnobBool(values, "ShowVersion", true);
                var motion = ParseMotion(KnobString(values, "Motion", "Full"));

                var pm = ParsePackageManager(pmStr);
                var snippet = new InstallSnippet
                {
                    Key = FormattableString.Invariant($"is-pg-{fw}-{pm}-{keyMode}-{maskKey}-{showVersion}-{motion}"),
                    SelectedFramework = fw,
                    PackageManager = pm,
                    Version = showVersion ? "v2.4.0" : null,
                    ApiKey = keyMode == "Supplied" ? "arc_live_9f8a7b6c5d4e3f2a1b0c" : null,
                    AsyncKeyGenerator = keyMode == "Failing"
                        ? static async ct =>
                        {
                            await Task.Delay(350, ct);
                            throw new InvalidOperationException("Key service temporarily unavailable.");
                        }
                        : null,
                    MaskApiKey = maskKey,
                    MotionLevelOverride = motion,
                };

                return new Div
                {
                    Class = "flex w-full justify-center py-2",
                    Children = [snippet],
                };
            },
            values =>
            {
                string fw = KnobString(values, "Framework", "node");
                string pmStr = KnobString(values, "PackageManager", "Npm");
                string keyMode = KnobString(values, "KeyMode", "Simulated");
                bool maskKey = KnobBool(values, "MaskApiKey", false);
                bool showVersion = KnobBool(values, "ShowVersion", true);
                string motion = KnobString(values, "Motion", "Full");

                var sb = new StringBuilder();
                sb.AppendLine("new InstallSnippet");
                sb.AppendLine("{");
                if (fw != "node") sb.AppendLine($"    SelectedFramework = \"{fw}\",");
                if (pmStr != "Npm") sb.AppendLine($"    PackageManager = InstallSnippetPackageManager.{pmStr},");
                if (!showVersion) sb.AppendLine("    Version = null,");
                if (keyMode == "Supplied") sb.AppendLine("    ApiKey = \"arc_live_9f8a7b6c5d4e3f2a1b0c\",");
                if (keyMode == "Failing")
                {
                    sb.AppendLine("    AsyncKeyGenerator = async ct =>");
                    sb.AppendLine("    {");
                    sb.AppendLine("        await Task.Delay(350, ct);");
                    sb.AppendLine("        throw new InvalidOperationException(\"Key service temporarily unavailable.\");");
                    sb.AppendLine("    },");
                }
                if (maskKey) sb.AppendLine("    MaskApiKey = true,");
                if (motion != "Full") sb.AppendLine($"    MotionLevelOverride = ArcMotionLevel.{motion},");
                sb.Append("};");
                return sb.ToString();
            });

        return new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Interactive 3-step SDK quickstart",
                    "Pick a framework, copy the setup commands and generate a local demo key. The preview does not create a real account or contact a provider.",
                    _ => InstallSnippet.CreateLumen(),
                    "InstallSnippet.CreateLumen();",
                    IsHero: true,
                    Playground: playground),
                new ComponentDemoSection(
                    "Signed-in reader with pre-supplied & masked API key",
                    "When ApiKey is supplied, the Generate key button and status hint hide automatically while the Mask/Reveal button lets users inspect or mask their live key in place without affecting clipboard copy.",
                    _ => new Div
                    {
                        Class = "mx-auto flex w-full max-w-2xl justify-center py-2",
                        Children =
                        [
                            new InstallSnippet
                            {
                                Title = "Workspace quickstart",
                                Description = "Your scoped production key is pre-filled below.",
                                Version = "v2.4.0",
                                SelectedFramework = "python",
                                ApiKey = "arc_live_8c4e2a1f9b7d6e5c3a2b",
                                MaskApiKey = true,
                            },
                        ],
                    },
                    """
                    new InstallSnippet
                    {
                        SelectedFramework = "python",
                        ApiKey = "arc_live_8c4e2a1f9b7d6e5c3a2b",
                        MaskApiKey = true,
                    };
                    """),
                new ComponentDemoSection(
                    "Compact & Narrow responsive cards",
                    "Below 460 px (Narrow) card padding tightens and package-manager tabs switch to monograms; below 380 px (Compact) framework marks and the version pill hide cleanly.",
                    _ => new Div
                    {
                        Class = "mx-auto flex w-full flex-wrap items-start justify-center gap-6 py-2",
                        Children =
                        [
                            new Div
                            {
                                Class = "w-full min-w-0 max-w-[420px]",
                                Children =
                                [
                                    new InstallSnippet
                                    {
                                        Title = "Narrow (420 px)",
                                    },
                                ],
                            },
                            new Div
                            {
                                Class = "w-full min-w-0 max-w-[350px]",
                                Children =
                                [
                                    new InstallSnippet
                                    {
                                        Title = "Compact (350 px)",
                                    },
                                ],
                            },
                        ],
                    },
                    """
                    new InstallSnippet { Class = "max-w-[350px]" };
                    """),
            ],
            [
                new ApiPropSpec("Title / Description / Version", "string / string / string?", "\"Get started in 30 seconds\"", "Card heading, subtitle, and optional monospace version pill (hides below CompactWidth)."),
                new ApiPropSpec("Frameworks", "IReadOnlyList<InstallSnippetFramework>?", "DefaultFrameworks", "SDK framework tabs (Node.js, Python, Go, cURL, .NET by default); supports 3-step InstallSnippetFile definitions."),
                new ApiPropSpec("SelectedFramework", "string?", "\"node\"", "Active framework tab id."),
                new ApiPropSpec("PackageManager", "InstallSnippetPackageManager", "Npm", "JS package manager for step 1 (Npm, Pnpm, Yarn, Bun)."),
                new ApiPropSpec("ApiKey / KeyPlaceholder", "string? / string", "null / \"YOUR_API_KEY\"", "Pre-supplied API key (hides Generate button) and tinted placeholder token."),
                new ApiPropSpec("KeyGenerator / AsyncKeyGenerator", "Func<string>? / Func<CancellationToken, Task<string>>?", "null (simulated)", "Custom sync or async key provisioning factory; null runs simulated demo key generation."),
                new ApiPropSpec("MaskApiKey", "bool", "false", "Masks the active API key in displayed code while keeping clipboard copy unmasked."),
                new ApiPropSpec("Simulation", "InstallSnippetSimulation?", "null", "Demo SDK frameworks and invented key prefix when Frameworks is not set."),
                new ApiPropSpec("Labels", "InstallSnippetLabels", "Default", "All visible UI strings and screen-reader announcements."),
                new ApiPropSpec("MotionLevelOverride", "ArcMotionLevel?", "null", "Per-instance Full / Reduced / Off motion compliance override."),
            ],
            "1:1 fidelity Arc InstallSnippet built on retained DrawingSurfaces with 0 per-frame DOM rebuilds.");
    }

    private static string KnobString(IReadOnlyDictionary<string, object> values, string key, string fallback)
        => values.TryGetValue(key, out var raw) && raw is string s && !string.IsNullOrEmpty(s) ? s : fallback;

    private static bool KnobBool(IReadOnlyDictionary<string, object> values, string key, bool fallback)
        => values.TryGetValue(key, out var raw) && raw is bool b ? b : fallback;

    private static InstallSnippetPackageManager ParsePackageManager(string value) => value switch
    {
        "Pnpm" => InstallSnippetPackageManager.Pnpm,
        "Yarn" => InstallSnippetPackageManager.Yarn,
        "Bun" => InstallSnippetPackageManager.Bun,
        _ => InstallSnippetPackageManager.Npm,
    };

    private static ArcMotionLevel ParseMotion(string value) => value switch
    {
        "Reduced" => ArcMotionLevel.Reduced,
        "Off" => ArcMotionLevel.Off,
        _ => ArcMotionLevel.Full,
    };
}
