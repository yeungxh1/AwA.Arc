using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Text;
using AwA.Arc.Gallery.Catalog;
using AwA.Arc.Special.Ai;
using AwAUI;
using AwAUI.UI;

namespace AwA.Arc.Gallery.Demos.Components;

/// <summary>
/// Dedicated 1:1 ArcGallery showcase and interactive Playground for <see cref="PiiRedaction"/>,
/// overriding <c>"pii-redaction"</c> and its <c>special-ai-creative-code</c> item via
/// <see cref="ModuleInitializerAttribute"/>.
/// </summary>
public static partial class PiiRedactionDemo
{
#pragma warning disable CA2255
    [ModuleInitializer]
#pragma warning restore CA2255
    internal static void Register()
    {
        ComponentDemoRegistry.RegisterComponent("pii-redaction", BuildSpec);
        ComponentDemoRegistry.RegisterSpecialItem(
            "special-ai-creative-code",
            "PiiRedaction",
            new SpecialDemoItem(
                "PiiRedaction",
                "1:1 Arc AI PII guardrail & redaction workbench: zero-reflection [GeneratedRegex] detection for names, emails, phones, Luhn cards, SSNs, API keys, and IPs; toggleable category filter cells; [TOKEN] pills & animated black-bar wipe-over; click-to-temporarily-peek spans; 3-node You → Guard → Model flow with travelling dots; chunked streaming reply with local restoration; and Copy → Check spring morph.",
                Preview));
    }

    private static Node Preview() => new PiiRedaction
    {
        Simulation = PiiRedactionSimulation.CreateDuplicateCharge(),
        AutoPlay = ArcThemeManager.MotionLevel == ArcMotionLevel.Full,
        ShowCopyButton = false,
        Labels = PiiRedactionLabels.DuplicateCharge,
    };

    public static ComponentPageSpec BuildSpec()
    {
        var playground = AiPreview.CSharpPlayground(
            "PiiRedaction",
            [
                new PlaygroundKnob(
                    "Preset",
                    PlaygroundKnobKind.Choice,
                    "Billing",
                    Group: "Data",
                    Choices:
                    [
                        new("Billing", "Billing Refund (Name/Email/Phone/Card)"),
                        new("Security", "Security Incident (SSN/API Key/IP)"),
                        new("Editable", "Editable Ready-to-Scan"),
                    ]),
                new PlaygroundKnob(
                    "MaskStyle",
                    PlaygroundKnobKind.Choice,
                    "Token",
                    Group: "View",
                    Choices:
                    [
                        new("Token", "Colored [TOKEN] Pills"),
                        new("BlackBar", "Animated Black-Bar Wipe"),
                    ]),
                new PlaygroundKnob("ShowOriginal", PlaygroundKnobKind.Switch, false, Group: "View"),
                new PlaygroundKnob("AutoPlay", PlaygroundKnobKind.Switch, false, Group: "Lifecycle"),
                new PlaygroundKnob("ShowCopyButton", PlaygroundKnobKind.Switch, true, Group: "Chrome"),
                new PlaygroundKnob("ShowExtendedCategories", PlaygroundKnobKind.Switch, false, Group: "Chrome"),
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
                string preset = KnobString(values, "Preset", "Billing");
                var maskStyle = ParseMaskStyle(KnobString(values, "MaskStyle", "Token"));
                bool showOriginal = KnobBool(values, "ShowOriginal", false);
                bool autoPlay = KnobBool(values, "AutoPlay", false);
                bool showCopy = KnobBool(values, "ShowCopyButton", true);
                bool showExtended = KnobBool(values, "ShowExtendedCategories", false);
                var motion = ParseMotion(KnobString(values, "Motion", "Full"));

                string key = FormattableString.Invariant(
                    $"pii-pg-{preset}-{maskStyle}-{showOriginal}-{autoPlay}-{showCopy}-{showExtended}-{motion}");

                var sim = preset == "Security"
                    ? PiiRedactionSimulation.CreateSecurityIncident()
                    : PiiRedactionSimulation.CreateDefault();

                PiiRedactionPhase? initialPhase = preset == "Editable"
                    ? PiiRedactionPhase.Idle
                    : (PiiRedactionPhase?)null;

                return new PiiRedaction
                {
                    Key = key,
                    Simulation = sim,
                    ModelName = sim.ModelName ?? "Claude Sonnet 4",
                    MaskStyle = maskStyle,
                    ShowOriginal = showOriginal,
                    AutoPlay = autoPlay,
                    InitialPhase = initialPhase,
                    ShowCopyButton = showCopy,
                    ShowExtendedCategories = showExtended || preset == "Security",
                    MotionLevelOverride = motion,
                };
            },
            BuildCode);

        return new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Interactive Playground",
                    "Scan a duplicate charge, send the safe prompt to the simulated model and restore the customer's details locally.",
                    _ => Preview(),
                    """
                    new PiiRedaction
                    {
                        Simulation = PiiRedactionSimulation.CreateDuplicateCharge(),
                        Labels = PiiRedactionLabels.DuplicateCharge,
                        AutoPlay = true,
                        ShowCopyButton = false,
                    };
                    """,
                    IsHero: true,
                    Playground: playground),
                new ComponentDemoSection(
                    "Security Incident & Black-Bar Wipe",
                    "Detects leaked API keys, IPv4 addresses, and US SSNs alongside names and emails, masking them with an animated black-bar [REDACTED] wipe-over while preserving local reply restoration.",
                    _ => new Div
                    {
                        Class = "flex w-full justify-center py-2",
                        Children =
                        [
                            new PiiRedaction
                            {
                                Simulation = PiiRedactionSimulation.CreateSecurityIncident(),
                                ModelName = "GPT-5",
                                MaskStyle = PiiMaskStyle.BlackBar,
                                ShowExtendedCategories = true,
                            },
                        ],
                    },
                    """
                    new PiiRedaction
                    {
                        Simulation = PiiRedactionSimulation.CreateSecurityIncident(),
                        ModelName = "GPT-5",
                        MaskStyle = PiiMaskStyle.BlackBar,
                        ShowExtendedCategories = true,
                    };
                    """),
                new ComponentDemoSection(
                    "AutoPlay Guardrail Loop",
                    "Plays the complete Scan → Send → Stream → Restore → Reset guardrail sequence on a continuous loop under Full motion until the reader interacts.",
                    _ => new Div
                    {
                        Class = "flex w-full justify-center py-2",
                        Children =
                        [
                            new PiiRedaction
                            {
                                Simulation = PiiRedactionSimulation.CreateDefault(),
                                AutoPlay = true,
                            },
                        ],
                    },
                    """
                    new PiiRedaction
                    {
                        Simulation = PiiRedactionSimulation.CreateDefault(),
                        AutoPlay = true,
                    };
                    """),
            ],
            [
                new("Message", "string?", "Default / Simulation", "Initial user prompt to scan and redact; null plays Simulation.Message."),
                new("Names", "IReadOnlyList<string>?", "Simulation names", "Known names always flagged in addition to built-in introduction patterns."),
                new("Detector", "Func<string, CancellationToken, Task<IReadOnlyList<PiiMatch>>>?", "null", "Optional async DLP/NER detector replacing the built-in [GeneratedRegex] PiiRedactor."),
                new("Sender", "Func<string, CancellationToken, Task<string>>?", "null", "Optional async model sender receiving the safe prompt and returning a raw reply with placeholders."),
                new("Simulation", "PiiRedactionSimulation?", "Default", "Self-contained prompt, names, model name, and placeholder reply for offline demos."),
                new("MaskStyle", "PiiMaskStyle", "Token", "Token ([EMAIL_1] colored pills) or BlackBar (animated redaction bar wipe-over)."),
                new("ShowOriginal", "bool", "false", "Initial state of the Show original switch."),
                new("AutoPlay", "bool", "false", "Plays Scan → Send → Stream → Restore on a loop under Full motion until user interaction."),
                new("ShowCopyButton / ShowExtendedCategories", "bool", "true / false", "Controls visibility of the Copy → Check button and SSN/API Key/IP category cells."),
                new("OnRedacted / OnReplyRestored / OnPhaseChanged / OnCopy", "Callbacks", "null", "Lifecycle hooks for redaction results, restored replies, phase transitions, and copy."),
                new("Labels", "PiiRedactionLabels", "Default", "Complete localization table for all visible text, cell values, and live announcements."),
                new("MotionLevelOverride", "ArcMotionLevel?", "Theme MotionLevel", "Per-instance Full / Reduced / Off motion compliance."),
            ]);
    }

    private static string KnobString(IReadOnlyDictionary<string, object> values, string key, string fallback) =>
        values.TryGetValue(key, out var raw) && raw is string s && !string.IsNullOrEmpty(s) ? s : fallback;

    private static bool KnobBool(IReadOnlyDictionary<string, object> values, string key, bool fallback) =>
        values.TryGetValue(key, out var raw) && raw is bool b ? b : fallback;

    private static PiiMaskStyle ParseMaskStyle(string value) => value switch
    {
        "BlackBar" => PiiMaskStyle.BlackBar,
        _ => PiiMaskStyle.Token,
    };

    private static ArcMotionLevel ParseMotion(string value) => value switch
    {
        "Reduced" => ArcMotionLevel.Reduced,
        "Off" => ArcMotionLevel.Off,
        _ => ArcMotionLevel.Full,
    };

    private static string BuildCode(IReadOnlyDictionary<string, object> values)
    {
        string preset = KnobString(values, "Preset", "Billing");
        string maskStyle = KnobString(values, "MaskStyle", "Token");
        bool showOriginal = KnobBool(values, "ShowOriginal", false);
        bool autoPlay = KnobBool(values, "AutoPlay", false);
        bool showCopy = KnobBool(values, "ShowCopyButton", true);
        bool showExtended = KnobBool(values, "ShowExtendedCategories", false);
        string motion = KnobString(values, "Motion", "Full");

        var sb = new StringBuilder();
        sb.AppendLine("new PiiRedaction");
        sb.AppendLine("{");
        sb.AppendLine(preset == "Security"
            ? "    Simulation = PiiRedactionSimulation.CreateSecurityIncident(),"
            : "    Simulation = PiiRedactionSimulation.CreateDefault(),");
        if (preset == "Editable") sb.AppendLine("    InitialPhase = PiiRedactionPhase.Idle,");
        if (maskStyle != "Token") sb.AppendLine($"    MaskStyle = PiiMaskStyle.{maskStyle},");
        if (showOriginal) sb.AppendLine("    ShowOriginal = true,");
        if (autoPlay) sb.AppendLine("    AutoPlay = true,");
        if (!showCopy) sb.AppendLine("    ShowCopyButton = false,");
        if (showExtended || preset == "Security") sb.AppendLine("    ShowExtendedCategories = true,");
        if (motion != "Full") sb.AppendLine($"    MotionLevelOverride = ArcMotionLevel.{motion},");
        sb.Append("};");
        return sb.ToString();
    }
}
