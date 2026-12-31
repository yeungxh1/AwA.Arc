using System;
using System.Collections.Generic;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Text;
using AwA.Arc.Gallery.Catalog;
using AwA.Arc.Special.Ai;
using AwAUI;
using AwAUI.UI;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Gallery.Demos.Components;

/// <summary>
/// Dedicated 1:1 ArcGallery showcase and interactive Playground for <see cref="DictationButton"/> and
/// <see cref="DictationControl"/>, overriding <c>"dictation-button"</c> and its <c>special-ai-chat-assist</c>
/// item via <see cref="ModuleInitializerAttribute"/>.
/// </summary>
public static partial class DictationButtonDemo
{
    private static readonly (string Key, string Label, AiPreview.Example<IReadOnlyList<DictationPhrase>> Phrases)[] s_scripts =
    [
        (
            "design",
            "Design team reply",
            AiPreview.Capture<IReadOnlyList<DictationPhrase>>([
                new("Draft a short reply to the design team", "Draft a short reply to the desk team"),
                new("thanking them for the new onboarding screens,"),
                new("and ask if the empty states can ship on Friday.", "and ask if the empty states can ship on fry day"),
            ])
        ),
        (
            "support",
            "Billing tickets",
            AiPreview.Capture<IReadOnlyList<DictationPhrase>>([
                new("Summarize the last three support tickets about billing", "Summarize the last free support tickets about billing"),
                new("and list anything that still needs a refund."),
            ])
        ),
        (
            "release",
            "Release notes",
            AiPreview.Capture<IReadOnlyList<DictationPhrase>>([
                new("Ship the v2.4 release notes to the changelog", "Ship the too point for release notes"),
                new("and notify the design team before 4 PM.", "and notify design team before four."),
            ])
        ),
    ];

#pragma warning disable CA2255
    [ModuleInitializer]
#pragma warning restore CA2255
    internal static void Register()
    {
        ComponentDemoRegistry.RegisterComponent("dictation-button", BuildSpec);
        ComponentDemoRegistry.RegisterSpecialItem(
            "special-ai-chat-assist",
            "DictationButton",
            new SpecialDemoItem(
                "DictationButton",
                "1:1 Arc voice-to-text composer with right-anchored morphing 36→216 px recording pill, 60 ms traveling audio waveform ring buffer, live interim-to-final word fade-in, tabular elapsed timer, transcribing spinner, responsive breakpoints, and 0 per-frame DOM rebuilds.",
                static () => Composer()));
    }

    private static Node Composer() => new AiPreview.Scenarios
    {
        Names = ["Mic allowed", "Mic blocked"],
        Below = true,
        Class = "flex w-full min-h-[320px] flex-col items-center justify-center gap-5 px-4",
        Example = index => new DictationButton
        {
            Model = new DictationModel("Claude Sonnet 5.5", AiMarks.Claude),
            Placeholder = "Message Claude",
            Simulation = SimulatedDictationRecognizer.CreateComposer(deny: index == 1),
            AutoPlay = index == 0 && ArcThemeManager.MotionLevel == ArcMotionLevel.Full,
            MinRows = 2,
            Class = "max-w-[600px]",
            Labels = new DictationButtonLabels { InsertKey = "↵", InsertHint = "Insert", CancelHint = "Cancel" },
        },
    };

    public static ComponentPageSpec BuildSpec()
    {
        var playground = AiPreview.CSharpPlayground(
            "DictationButton",
            [
                new PlaygroundKnob(
                    "Script",
                    PlaygroundKnobKind.Choice,
                    "design",
                    Group: "Simulation",
                    Choices:
                    [
                        new("design", "Design team reply"),
                        new("support", "Billing tickets"),
                        new("release", "Release notes"),
                    ]),
                new PlaygroundKnob(
                    "Model",
                    PlaygroundKnobKind.Choice,
                    "Atlas 3 Pro",
                    Group: "Composer",
                    Choices:
                    [
                        new("Atlas 3 Pro", "Atlas 3 Pro"),
                        new("Whisper v3", "Whisper v3"),
                        new("None", "None (hidden)"),
                    ]),
                new PlaygroundKnob(
                    "Width",
                    PlaygroundKnobKind.Choice,
                    "Wide",
                    Group: "Responsive",
                    Choices:
                    [
                        new("Wide", "Wide (600 px — hints)"),
                        new("Narrow", "Narrow (440 px — model)"),
                        new("Compact", "Compact (380 px — short error)"),
                        new("Tiny", "Tiny (340 px — pill only)"),
                    ]),
                new PlaygroundKnob("DenyMic", PlaygroundKnobKind.Switch, false, Group: "Simulation"),
                new PlaygroundKnob("AutoPlay", PlaygroundKnobKind.Switch, true, Group: "Simulation"),
                new PlaygroundKnob("Disabled", PlaygroundKnobKind.Switch, false, Group: "Composer"),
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
                new PlaygroundKnob("IsPaused", PlaygroundKnobKind.Switch, false, Group: "Motion"),
            ],
            (values, _) =>
            {
                string scriptKey = KnobString(values, "Script", "design");
                string modelName = KnobString(values, "Model", "Atlas 3 Pro");
                string widthKey = KnobString(values, "Width", "Wide");
                bool denyMic = KnobBool(values, "DenyMic", false);
                bool autoPlay = KnobBool(values, "AutoPlay", true);
                bool disabled = KnobBool(values, "Disabled", false);
                ArcMotionLevel motion = ParseMotion(KnobString(values, "Motion", "Full"));
                bool paused = KnobBool(values, "IsPaused", false);

                double? widthOverride = widthKey switch
                {
                    "Narrow" => 440.0,
                    "Compact" => 380.0,
                    "Tiny" => 340.0,
                    _ => null,
                };
                string widthStyle = widthOverride.HasValue
                    ? FormattableString.Invariant($"width: {widthOverride.Value:0}px; max-width: 100%;")
                    : "width: 560px; max-width: 100%;";

                var sim = new SimulatedDictationRecognizer
                {
                    Scripts = [ResolveScript(scriptKey).Value],
                    Deny = denyMic,
                };

                return new Div
                {
                    Style = widthStyle,
                    Class = "mx-auto",
                    Children =
                    [
                        new DictationButton
                        {
                            Key = FormattableString.Invariant($"pg-{scriptKey}-{modelName}-{widthKey}-{denyMic}-{autoPlay}-{motion}"),
                            Simulation = sim,
                            Model = modelName == "None" ? null : new DictationModel(modelName),
                            ModelName = modelName == "None" ? null : modelName,
                            Placeholder = "Message Atlas...",
                            AutoPlay = autoPlay && !denyMic,
                            Disabled = disabled,
                            ContainerWidthOverride = widthOverride,
                            MotionLevelOverride = motion,
                            IsPaused = paused,
                        },
                    ],
                };
            },
            values =>
            {
                string modelName = KnobString(values, "Model", "Atlas 3 Pro");
                bool denyMic = KnobBool(values, "DenyMic", false);
                bool autoPlay = KnobBool(values, "AutoPlay", true);
                bool disabled = KnobBool(values, "Disabled", false);
                string motion = KnobString(values, "Motion", "Full");
                bool paused = KnobBool(values, "IsPaused", false);

                var sb = new StringBuilder();
                sb.AppendLine("new DictationButton");
                sb.AppendLine("{");
                if (modelName != "None") sb.AppendLine($"    Model = new DictationModel(\"{modelName}\"),");
                sb.AppendLine("    Placeholder = \"Message Atlas...\",");
                string script = ResolveScript(KnobString(values, "Script", "design")).Code;
                sb.AppendLine("    Simulation = new SimulatedDictationRecognizer");
                sb.AppendLine("    {");
                sb.AppendLine($"        Scripts = [{script}],");
                if (denyMic) sb.AppendLine("        Deny = true,");
                sb.AppendLine("    },");
                string width = KnobString(values, "Width", "Wide") switch
                {
                    "Narrow" => "440",
                    "Compact" => "380",
                    "Tiny" => "340",
                    _ => "560",
                };
                sb.AppendLine($"    Class = \"max-w-[{width}px]\",");
                if (autoPlay && !denyMic) sb.AppendLine("    AutoPlay = true,");
                if (disabled) sb.AppendLine("    Disabled = true,");
                if (motion != "Full") sb.AppendLine($"    MotionLevelOverride = ArcMotionLevel.{motion},");
                if (paused) sb.AppendLine("    IsPaused = true,");
                sb.Append("};");
                return sb.ToString();
            });

        return new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Interactive voice composer with live word streaming",
                    "Watch a simulated mic transcribe, correct, and insert words. Press Enter to insert, Escape to cancel, or try blocked microphone access. No audio is recorded.",
                    _ => Composer(),
                    """
                    new DictationButton
                    {
                        Model = new DictationModel("Claude Sonnet 5.5"),
                        Placeholder = "Message Claude",
                        Simulation = SimulatedDictationRecognizer.CreateComposer(),
                        MinRows = 2,
                        AutoPlay = true,
                    };
                    """,
                    IsHero: true,
                    Playground: playground),
                new ComponentDemoSection(
                    "Standalone DictationControl pill",
                    "Drop just the morphing 36→216 px dictation control into an existing input toolbar. Words stream via OnTranscriptChanged and finalize through OnCommitted.",
                    _ => new DictationControlStandaloneShowcase(),
                    """
                    new DictationControl
                    {
                        Simulation = SimulatedDictationRecognizer.CreateDefault(),
                        OnTranscriptChanged = e => Console.WriteLine($"{e.Final} [{e.Interim}]"),
                        OnCommitted = e => Console.WriteLine($"Inserted {e.WordCount} words: {e.Text}"),
                    };
                    """),
                new ComponentDemoSection(
                    "Blocked microphone & error recovery",
                    "When microphone permission is denied (DictationErrorCode.NotAllowed), the pill morphs into a Try again button with a mic-off glyph while the toolbar explains how to fix it. Press Escape to dismiss or click Try again.",
                    _ => new Div
                    {
                        Class = "flex w-full justify-center py-2",
                        Children =
                        [
                            new DictationButton
                            {
                                Model = new DictationModel("Atlas 3 Pro"),
                                Placeholder = "Click the mic to trigger permission denied...",
                                Simulation = new SimulatedDictationRecognizer
                                {
                                    Deny = true,
                                    StartDelay = TimeSpan.FromMilliseconds(180),
                                },
                            },
                        ],
                    },
                    """
                    new DictationButton
                    {
                        Model = new DictationModel("Atlas 3 Pro"),
                        Simulation = new SimulatedDictationRecognizer { Deny = true },
                    };
                    """),
                new ComponentDemoSection(
                    "Motion compliance (Reduced & Off)",
                    "Reduced motion keeps informative audio feedback by pulsing waveform bars in place along a centered hump profile without horizontal travel or pill spring overshoot. Motion Off renders still dots and instant face transitions.",
                    _ => new Div
                    {
                        Class = "flex w-full flex-col items-center gap-4 py-2",
                        Children =
                        [
                            new UIText("MotionLevelOverride = ArcMotionLevel.Reduced") { Class = "text-xs font-medium text-muted" },
                            new DictationButton
                            {
                                Model = new DictationModel("Whisper v3"),
                                Placeholder = "Reduced motion in-place waveform pulse...",
                                MotionLevelOverride = ArcMotionLevel.Reduced,
                                AutoPlay = true,
                            },
                        ],
                    },
                    """
                    new DictationButton
                    {
                        Model = new DictationModel("Whisper v3"),
                        MotionLevelOverride = ArcMotionLevel.Reduced,
                        AutoPlay = true,
                    };
                    """),
            ],
            [
                new("Text / Placeholder", "string? / string?", "\"\" / \"Speak or type...\"", "Composer text and placeholder. Enter sends; Shift+Enter adds a newline."),
                new("Recognizer", "IDictationRecognizer?", "null", "Custom speech adapter supplying audio levels and cumulative transcripts."),
                new("Simulation", "SimulatedDictationRecognizer?", "Built-in default", "Scripted offline speech simulation with interim guesses, self-corrections, and syllable levels. Set null explicitly to mark mic unavailable."),
                new("Model / ModelName", "DictationModel? / string?", "\"Whisper v3\"", "Toolbar model mark and name; yields to keyboard hints while listening and error copy on failure."),
                new("MaxDuration / MaxDurationSeconds", "double", "120.0", "Maximum recording duration in seconds before auto-inserting (0 disables limit)."),
                new("Labels", "DictationButtonLabels?", "Default", "Full localization table for tooltips, key hints, time formatter, error/short-error copy, and live-region announcements."),
                new("AutoPlay / LoopAutoPlay", "bool / bool", "false / true", "Loops a scripted listen → insert → send pass until first pointer, key, or focus touches the card."),
                new("MotionLevelOverride / IsPaused", "ArcMotionLevel? / bool", "Theme / false", "Full / Reduced / Off motion compliance and clean clock pause with zero idle timers."),
                new("OnTranscriptChanged / OnCommitted / OnSend", "Action<string>?", "null", "Backward-compatible string callbacks plus rich OnLiveTranscriptChanged, OnDictationCommitted, OnDictationStatusChanged, and OnSendRequested."),
            ],
            Guidance: "Use DictationButton as a drop-in AI chat composer with voice dictation, or embed DictationControl directly into your own custom input bar. Connect Recognizer to Whisper, Web Speech, or native OS speech APIs while keeping the 240 ms spring pill, 60 ms waveform ring buffer, and zero-rebuild rendering.");
    }

    private sealed partial class DictationControlStandaloneShowcase : Component
    {
        private readonly State<string> _committed = new("Click the mic pill to stream into a custom toolbar.");
        private readonly State<string> _live = new(string.Empty);

        protected override Node Build()
        {
            return new Div
            {
                Class = "flex w-full max-w-xl flex-col gap-3 rounded-surface border border-border bg-surface p-4",
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center justify-between gap-3",
                        Children =
                        [
                            new Div
                            {
                                Class = "min-w-0 flex-1",
                                Children =
                                [
                                    new UIText(_committed.Value) { Class = "text-sm text-foreground" },
                                    string.IsNullOrEmpty(_live.Value)
                                        ? new Fragment()
                                        : new UIText(_live.Value) { Class = "mt-1 text-xs text-muted italic" },
                                ],
                            },
                            new DictationControl
                            {
                                Simulation = SimulatedDictationRecognizer.CreateDefault(),
                                OnTranscriptChanged = e => _live.Value = e.Transcript.Text,
                                OnCommitted = e =>
                                {
                                    _live.Value = string.Empty;
                                    _committed.Value = e.Text;
                                },
                                OnCancelled = () => _live.Value = string.Empty,
                            },
                        ],
                    },
                ],
            };
        }
    }

    private static AiPreview.Example<IReadOnlyList<DictationPhrase>> ResolveScript(string key)
    {
        for (int i = 0; i < s_scripts.Length; i++)
        {
            if (string.Equals(s_scripts[i].Key, key, StringComparison.Ordinal))
            {
                return s_scripts[i].Phrases;
            }
        }
        return s_scripts[0].Phrases;
    }

    private static ArcMotionLevel ParseMotion(string value) => value switch
    {
        "Reduced" => ArcMotionLevel.Reduced,
        "Off" => ArcMotionLevel.Off,
        _ => ArcMotionLevel.Full,
    };

    private static string KnobString(IReadOnlyDictionary<string, object> values, string key, string fallback)
        => values.TryGetValue(key, out var raw) && raw is string s ? s : fallback;

    private static bool KnobBool(IReadOnlyDictionary<string, object> values, string key, bool fallback)
        => values.TryGetValue(key, out var raw) && raw is bool b ? b : fallback;
}
