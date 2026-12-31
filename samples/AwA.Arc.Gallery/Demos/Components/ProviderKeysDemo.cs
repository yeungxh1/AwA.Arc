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
/// Dedicated 1:1 ArcGallery showcase and interactive Playground for <see cref="ProviderKeys"/>,
/// overriding <c>"provider-keys"</c> and its <c>special-ai-platform</c> group item via <see cref="ModuleInitializerAttribute"/>.
/// </summary>
public static partial class ProviderKeysDemo
{
#pragma warning disable CA2255
    [ModuleInitializer]
#pragma warning restore CA2255
    internal static void Register()
    {
        ComponentDemoRegistry.RegisterComponent("provider-keys", BuildSpec);
        ComponentDemoRegistry.RegisterSpecialItem(
            "special-ai-platform",
            "ProviderKeys",
            new SpecialDemoItem(
                "ProviderKeys",
                "1:1 Arc BYOK API key vault: per-provider rows with tinted marks, masked keys, 5 s reveal countdown ring, one-click copy morph, spring Add/Rotate drawer with live format validation & async connection verification, remove-with-undo ring, and 0 per-frame DOM rebuilds.",
                static () => ProviderKeys.CreateExample()));
    }

    public static ComponentPageSpec BuildSpec()
    {
        var playground = AiPreview.CSharpPlayground(
            "ProviderKeys",
            [
                new PlaygroundKnob(
                    "Dataset",
                    PlaygroundKnobKind.Choice,
                    "Default",
                    Group: "Data",
                    Choices:
                    [
                        new("Default", "Mixed (Connected / Invalid / Unset)"),
                        new("ServerOnly", "Server-only (Last4 only)"),
                        new("Empty", "Empty (All unset)"),
                    ]),
                new PlaygroundKnob(
                    "Tester",
                    PlaygroundKnobKind.Choice,
                    "Simulation",
                    Group: "Verification",
                    Choices:
                    [
                        new("Simulation", "Built-in Simulation (700 ms)"),
                        new("AlwaysAccept", "Custom TestKey (Accept)"),
                        new("AlwaysReject", "Custom TestKey (401 Reject)"),
                        new("None", "No Tester (NoKeyTest error)"),
                    ]),
                new PlaygroundKnob(
                    "RevealSeconds",
                    PlaygroundKnobKind.Choice,
                    "5",
                    Group: "Timers",
                    Choices:
                    [
                        new("3", "3 seconds"),
                        new("5", "5 seconds"),
                        new("10", "10 seconds"),
                    ]),
                new PlaygroundKnob("IsLoading", PlaygroundKnobKind.Switch, false, Group: "State"),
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
                string dataset = KnobString(values, "Dataset", "Default");
                string tester = KnobString(values, "Tester", "Simulation");
                string revealSecStr = KnobString(values, "RevealSeconds", "5");
                bool isLoading = KnobBool(values, "IsLoading", false);
                var motion = ParseMotion(KnobString(values, "Motion", "Full"));

                int revealSec = revealSecStr switch
                {
                    "3" => 3,
                    "10" => 10,
                    _ => 5,
                };

                IReadOnlyList<ProviderKey>? keys = dataset switch
                {
                    "ServerOnly" => ProviderKeysPresets.ServerOnlyKeys,
                    "Empty" => Array.Empty<ProviderKey>(),
                    _ => ProviderKeysPresets.DefaultKeys,
                };

                var card = new ProviderKeys
                {
                    Key = FormattableString.Invariant($"pk-pg-{dataset}-{tester}-{revealSec}-{isLoading}-{motion}"),
                    Keys = keys,
                    RevealDuration = TimeSpan.FromSeconds(revealSec),
                    IsLoading = isLoading,
                    MotionLevelOverride = motion,
                };

                switch (tester)
                {
                    case "AlwaysAccept":
                        card.TestKey = static _ => Task.FromResult(ProviderKeyTestResult.Ok("14 models available"));
                        break;
                    case "AlwaysReject":
                        card.TestKey = static _ => Task.FromResult(ProviderKeyTestResult.Fail("401 Unauthorized"));
                        break;
                    case "None":
                        card.Simulation = null;
                        break;
                    default:
                        card.Simulation = new ProviderKeysSimulation();
                        break;
                }

                return new Div
                {
                    Class = "flex w-full justify-center py-2",
                    Children = [card],
                };
            },
            values =>
            {
                string dataset = KnobString(values, "Dataset", "Default");
                string tester = KnobString(values, "Tester", "Simulation");
                string revealSec = KnobString(values, "RevealSeconds", "5");
                bool isLoading = KnobBool(values, "IsLoading", false);
                string motion = KnobString(values, "Motion", "Full");

                var sb = new StringBuilder();
                sb.AppendLine("new ProviderKeys");
                sb.AppendLine("{");
                if (dataset == "ServerOnly")
                    sb.AppendLine("    Keys = ProviderKeysPresets.ServerOnlyKeys,");
                else if (dataset == "Empty")
                    sb.AppendLine("    Keys = Array.Empty<ProviderKey>(),");
                if (tester == "AlwaysAccept")
                    sb.AppendLine("    TestKey = _ => Task.FromResult(ProviderKeyTestResult.Ok(\"14 models available\")),");
                else if (tester == "AlwaysReject")
                    sb.AppendLine("    TestKey = _ => Task.FromResult(ProviderKeyTestResult.Fail(\"401 Unauthorized\")),");
                else if (tester == "None")
                    sb.AppendLine("    Simulation = null,");
                if (revealSec != "5")
                    sb.AppendLine($"    RevealDuration = TimeSpan.FromSeconds({revealSec}),");
                if (isLoading)
                    sb.AppendLine("    IsLoading = true,");
                if (motion != "Full")
                    sb.AppendLine($"    MotionLevelOverride = ArcMotionLevel.{motion},");
                sb.Append("};");
                return sb.ToString();
            });

        return new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Interactive BYOK vault with verification & countdown rings",
                    "Try the five demo providers. Add a sample key, test its connection, rotate it, or undo a removal. All checks run locally.",
                    _ => ProviderKeys.CreateExample(),
                    """
                    ProviderKeys.CreateExample();
                    """,
                    IsHero: true,
                    Playground: playground),

                new ComponentDemoSection(
                    "Server-only keys (Last4 only)",
                    "When your backend never returns full API keys to the client, pass only Last4 and leave Value null. Masked keys still display cleanly, Reveal and Copy automatically disable, and Rotate / Retest / Remove continue working.",
                    _ => new Div
                    {
                        Class = "mx-auto flex w-full max-w-2xl justify-center py-2",
                        Children =
                        [
                            new ProviderKeys
                            {
                                Title = "Workspace API Keys",
                                Description = "Full key values stay on the server; only the last four characters are displayed.",
                                Keys = ProviderKeysPresets.ServerOnlyKeys,
                            },
                        ],
                    },
                    """
                    new ProviderKeys
                    {
                        Keys = ProviderKeysPresets.ServerOnlyKeys,
                    };
                    """),

                new ComponentDemoSection(
                    "Loading skeleton shimmer",
                    "Set IsLoading = true while fetching stored keys from your API to preserve exact row geometry with an OKLab-interpolated shimmer pulse.",
                    _ => new Div
                    {
                        Class = "mx-auto flex w-full max-w-2xl justify-center py-2",
                        Children =
                        [
                            new ProviderKeys
                            {
                                IsLoading = true,
                            },
                        ],
                    },
                    """
                    new ProviderKeys
                    {
                        IsLoading = true,
                    };
                    """),
            ],
            [
                new ApiPropSpec("Providers", "IReadOnlyList<ProviderKeyProvider>?", "DefaultProviders", "Ordered provider catalog with key prefix, minimum length, monogram, and optional SVG mark/color."),
                new ApiPropSpec("Keys", "IReadOnlyList<ProviderKey>?", "DefaultKeys", "Stored keys per provider (Connected, Invalid, Unset); omit Value to keep full keys server-only."),
                new ApiPropSpec("TestKey", "Func<ProviderKeyTestRequest, Task<ProviderKeyTestResult>>?", "null", "Async server verification handler for Add, Rotate, and Retest actions."),
                new ApiPropSpec("Simulation", "ProviderKeysSimulation?", "Default simulation", "Built-in simulated verifier when TestKey is null; set explicitly to null to fail with Labels.NoKeyTest."),
                new ApiPropSpec("RevealDuration / UndoDuration", "TimeSpan", "5 s / 5 s", "Countdown durations for timed key reveal and remove-with-undo."),
                new ApiPropSpec("IsLoading", "bool", "false", "Displays placeholder skeleton bars with exact row geometry while keys load."),
                new ApiPropSpec("Title / Description / Footer", "string?", "Default copy", "Card header and encryption footer copy; null or empty hides the slot."),
                new ApiPropSpec("Labels", "ProviderKeysLabels", "Default", "All visible copy, format messages, and screen-reader announcements."),
                new ApiPropSpec("MotionLevelOverride", "ArcMotionLevel?", "null", "Per-instance Full / Reduced / Off motion compliance override."),
                new ApiPropSpec("OnKeySaved / OnKeyRemoved / OnKeyCopied / OnKeysChanged", "Action<...>", "null", "Persistence and audit callbacks for add, rotate, retest, remove, restore, and copy."),
            ],
            "1:1 fidelity Arc ProviderKeys BYOK vault built on retained DrawingSurfaces with 0 per-frame DOM rebuilds.");
    }

    private static string KnobString(IReadOnlyDictionary<string, object> values, string key, string fallback)
        => values.TryGetValue(key, out var raw) && raw is string s && !string.IsNullOrEmpty(s) ? s : fallback;

    private static bool KnobBool(IReadOnlyDictionary<string, object> values, string key, bool fallback)
        => values.TryGetValue(key, out var raw) && raw is bool b ? b : fallback;

    private static ArcMotionLevel ParseMotion(string value) => value switch
    {
        "Reduced" => ArcMotionLevel.Reduced,
        "Off" => ArcMotionLevel.Off,
        _ => ArcMotionLevel.Full,
    };
}
