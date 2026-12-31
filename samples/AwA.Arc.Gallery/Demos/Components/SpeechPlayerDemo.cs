using System;
using System.Collections.Generic;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Tasks;
using AwA.Arc.Gallery.Catalog;
using AwA.Arc.Special.Ai;
using AwAUI;
using AwAUI.UI;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Gallery.Demos.Components;

/// <summary>
/// Dedicated 1:1 ArcGallery showcase and interactive Playground for <see cref="SpeechPlayer"/>,
/// overriding <c>"speech-player"</c> and its <c>special-ai-chat-assist</c> item via
/// <see cref="ModuleInitializerAttribute"/>.
/// </summary>
public static partial class SpeechPlayerDemo
{
    private static readonly (string Key, string Label, string Author, string Text)[] s_samples =
    [
        (
            "lisbon",
            "Lisbon travel plan",
            "Atlas 3 Pro",
            SpeechSimulation.DefaultSampleReply
        ),
        (
            "architecture",
            "Streaming TTS note",
            "Arc Assistant",
            "Streaming audio synthesis pairs word-level alignment timings with a lightweight waveform scrubber so readers can jump directly to any phrase.\n\nClick any word in the reply to seek there immediately, hover the scrubber for a live timestamp preview, or switch voices without losing your place."
        ),
        (
            "brief",
            "Short summary",
            "Atlas 3 Mini",
            "Quarterly uptime held at 99.98% across all three regions, with median synthesis latency down 34% after moving word layout to retained surfaces."
        ),
    ];

#pragma warning disable CA2255
    [ModuleInitializer]
#pragma warning restore CA2255
    internal static void Register()
    {
        ComponentDemoRegistry.RegisterComponent("speech-player", BuildSpec);
        ComponentDemoRegistry.RegisterSpecialItem(
            "special-ai-chat-assist",
            "SpeechPlayer",
            new SpecialDemoItem(
                "SpeechPlayer",
                "1:1 Arc read-aloud speech player with gliding word-by-word highlight, click-any-word-to-seek, interactive waveform/track scrubber with hover timestamp preview, 0.75×–2× speed cycle, voice picker popover, and 0 per-frame DOM rebuilds.",
                static () => new ReadAloudExample()));
    }

    private sealed partial class ReadAloudExample : Component
    {
        private readonly SpeechSimulation _flight = SpeechSimulation.CreateFlight();
        private readonly State<bool> _fail = new(false);

        protected override Node Build() => new Div
        {
            Class = "flex w-full max-w-[640px] flex-col items-center gap-5",
            Children =
            [
                new SpeechPlayer
                {
                    Variant = SpeechPlayerVariant.Plain,
                    Simulation = _flight,
                    AuthorMark = AiMarks.Claude,
                    ScrubberStyle = SpeechScrubberStyle.Track,
                    ShowsSkipControls = false,
                    DurationSeconds = 10,
                    Class = "w-full px-4 pt-4 pb-3",
                    OnStateChanged = state =>
                    {
                        if (state == SpeechPlayerState.Failed) _fail.Value = false;
                    },
                },
                AiPreview.Toggle("Fail next voice request", _fail.Value, value =>
                {
                    _flight.FailNextRequest = value;
                    _fail.Value = value;
                }, legacy: true),
            ],
        };
    }

    public static ComponentPageSpec BuildSpec()
    {
        var playground = AiPreview.CSharpPlayground(
            "SpeechPlayer",
            [
                new PlaygroundKnob(
                    "Sample",
                    PlaygroundKnobKind.Choice,
                    "lisbon",
                    Group: "Content",
                    Choices:
                    [
                        new("lisbon", "Lisbon travel plan"),
                        new("architecture", "Streaming TTS note"),
                        new("brief", "Short summary"),
                    ]),
                new PlaygroundKnob(
                    "Variant",
                    PlaygroundKnobKind.Choice,
                    "Card",
                    Group: "Appearance",
                    Choices:
                    [
                        new("Card", "Card (bordered surface)"),
                        new("Plain", "Plain (chat column)"),
                    ]),
                new PlaygroundKnob(
                    "Scrubber",
                    PlaygroundKnobKind.Choice,
                    "Waveform",
                    Group: "Appearance",
                    Choices:
                    [
                        new("Waveform", "Waveform bars"),
                        new("Track", "Minimal Arc track"),
                    ]),
                new PlaygroundKnob(
                    "Voice",
                    PlaygroundKnobKind.Choice,
                    "ava",
                    Group: "Playback",
                    Choices:
                    [
                        new("ava", "Ava — Warm"),
                        new("leo", "Leo — Calm"),
                        new("maya", "Maya — Bright"),
                        new("noah", "Noah — Steady"),
                    ]),
                new PlaygroundKnob(
                    "Speed",
                    PlaygroundKnobKind.Choice,
                    "Normal",
                    Group: "Playback",
                    Choices:
                    [
                        new("ThreeQuarter", "0.75×"),
                        new("Normal", "1×"),
                        new("OneAndQuarter", "1.25×"),
                        new("OneAndHalf", "1.5×"),
                        new("Twice", "2×"),
                    ]),
                new PlaygroundKnob(
                    "Width",
                    PlaygroundKnobKind.Choice,
                    "Wide",
                    Group: "Responsive",
                    Choices:
                    [
                        new("Wide", "Wide (640 px)"),
                        new("Narrow", "Narrow (390 px — compact)"),
                    ]),
                new PlaygroundKnob("ShowsSkipControls", PlaygroundKnobKind.Switch, true, Group: "Playback"),
                new PlaygroundKnob("ShowRemainingTime", PlaygroundKnobKind.Switch, false, Group: "Playback"),
                new PlaygroundKnob("AutoPlay", PlaygroundKnobKind.Switch, true, Group: "Playback"),
                new PlaygroundKnob("FailSynthesis", PlaygroundKnobKind.Switch, false, Group: "Simulation"),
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
                string sampleKey = KnobString(values, "Sample", "lisbon");
                string variantKey = KnobString(values, "Variant", "Card");
                string scrubberKey = KnobString(values, "Scrubber", "Waveform");
                string voiceId = KnobString(values, "Voice", "ava");
                string speedKey = KnobString(values, "Speed", "Normal");
                string widthKey = KnobString(values, "Width", "Wide");
                bool showSkip = KnobBool(values, "ShowsSkipControls", true);
                bool showRemaining = KnobBool(values, "ShowRemainingTime", false);
                bool autoPlay = KnobBool(values, "AutoPlay", true);
                bool fail = KnobBool(values, "FailSynthesis", false);
                ArcMotionLevel motion = ParseMotion(KnobString(values, "Motion", "Full"));
                bool paused = KnobBool(values, "IsPaused", false);

                var (_, _, author, replyText) = ResolveSample(sampleKey);
                var variant = variantKey == "Plain" ? SpeechPlayerVariant.Plain : SpeechPlayerVariant.Card;
                var scrubber = scrubberKey == "Track" ? SpeechScrubberStyle.Track : SpeechScrubberStyle.Waveform;
                var speed = ParseSpeed(speedKey);
                double? widthOverride = widthKey == "Narrow" ? 390.0 : null;
                string widthStyle = widthOverride.HasValue
                    ? FormattableString.Invariant($"width: {widthOverride.Value:0}px; max-width: 100%;")
                    : "width: 640px; max-width: 100%;";

                Func<SpeechRequest, Task<SpeechAudio>>? synthesize = fail
                    ? static req => SpeechSimulation.SynthesizeAsync(req, new SpeechSimulationOptions { Delay = TimeSpan.FromMilliseconds(320), Fail = true })
                    : null;

                var sim = new SpeechSimulation
                {
                    Text = replyText,
                    AuthorName = author,
                    Voices = SpeechSimulation.DefaultVoices,
                };

                return new Div
                {
                    Style = widthStyle,
                    Class = "mx-auto",
                    Children =
                    [
                        new SpeechPlayer
                        {
                            Key = FormattableString.Invariant($"sp-{sampleKey}-{variantKey}-{scrubberKey}-{voiceId}-{speedKey}-{widthKey}-{fail}-{autoPlay}-{motion}"),
                            Simulation = sim,
                            Synthesize = synthesize,
                            SelectedVoiceId = voiceId,
                            Speed = speed,
                            Variant = variant,
                            ScrubberStyle = scrubber,
                            ShowsSkipControls = showSkip,
                            ShowRemainingTime = showRemaining,
                            AutoPlay = autoPlay,
                            ContainerWidthOverride = widthOverride,
                            MotionLevelOverride = motion,
                            IsPaused = paused,
                        },
                    ],
                };
            },
            values =>
            {
                string variantKey = KnobString(values, "Variant", "Card");
                string scrubberKey = KnobString(values, "Scrubber", "Waveform");
                string voiceId = KnobString(values, "Voice", "ava");
                string speedKey = KnobString(values, "Speed", "Normal");
                bool showSkip = KnobBool(values, "ShowsSkipControls", true);
                bool showRemaining = KnobBool(values, "ShowRemainingTime", false);
                bool autoPlay = KnobBool(values, "AutoPlay", true);
                string motion = KnobString(values, "Motion", "Full");
                bool paused = KnobBool(values, "IsPaused", false);

                var sb = new StringBuilder();
                sb.AppendLine("new SpeechPlayer");
                sb.AppendLine("{");
                string sample = KnobString(values, "Sample", "lisbon");
                var (_, _, author, text) = ResolveSample(sample);
                if (sample == "lisbon")
                    sb.AppendLine("    Simulation = SpeechSimulation.CreateDefaultSample(),");
                else
                {
                    sb.AppendLine("    Simulation = new SpeechSimulation");
                    sb.AppendLine("    {");
                    sb.AppendLine($"        Text = {AiPreview.Quote(text)},");
                    sb.AppendLine($"        AuthorName = {AiPreview.Quote(author)},");
                    sb.AppendLine("        Voices = SpeechSimulation.DefaultVoices,");
                    sb.AppendLine("    },");
                }
                if (KnobBool(values, "FailSynthesis", false))
                    sb.AppendLine("    Synthesize = req => SpeechSimulation.SynthesizeAsync(req, new SpeechSimulationOptions { Delay = TimeSpan.FromMilliseconds(320), Fail = true }),");
                if (KnobString(values, "Width", "Wide") == "Narrow")
                    sb.AppendLine("    Class = \"max-w-[390px]\",");
                if (variantKey != "Card") sb.AppendLine($"    Variant = SpeechPlayerVariant.{variantKey},");
                if (scrubberKey != "Waveform") sb.AppendLine($"    ScrubberStyle = SpeechScrubberStyle.{scrubberKey},");
                if (voiceId != "ava") sb.AppendLine($"    SelectedVoiceId = \"{voiceId}\",");
                if (speedKey != "Normal") sb.AppendLine($"    Speed = SpeechSpeed.{speedKey},");
                if (!showSkip) sb.AppendLine("    ShowsSkipControls = false,");
                if (showRemaining) sb.AppendLine("    ShowRemainingTime = true,");
                if (autoPlay) sb.AppendLine("    AutoPlay = true,");
                if (motion != "Full") sb.AppendLine($"    MotionLevelOverride = ArcMotionLevel.{motion},");
                if (paused) sb.AppendLine("    IsPaused = true,");
                sb.Append("};");
                return sb.ToString();
            });

        return new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Read aloud with synchronized word highlight & waveform scrubber",
                    "Click a word or the track to seek, change the playback speed, or switch voices. The offline simulation highlights each word without playing audio.",
                    _ => new ReadAloudExample(),
                    """
                    new SpeechPlayer
                    {
                        Simulation = SpeechSimulation.CreateFlight(),
                        Variant = SpeechPlayerVariant.Plain,
                        ScrubberStyle = SpeechScrubberStyle.Track,
                        ShowsSkipControls = false,
                        DurationSeconds = 10,
                        Class = "w-full px-4 pt-4 pb-3",
                    };
                    """,
                    IsHero: true,
                    Playground: playground),
                new ComponentDemoSection(
                    "Plain chat-column variant with minimal track scrubber",
                    "Use Variant = SpeechPlayerVariant.Plain and ScrubberStyle = SpeechScrubberStyle.Track to embed directly inside an AI conversation stream without double borders, keeping the 3→5 px hover-thickening track and 12 px thumb.",
                    _ => new Div
                    {
                        Class = "mx-auto w-full max-w-[640px] rounded-surface border border-border-subtle bg-surface-muted/30 p-5",
                        Children =
                        [
                            new SpeechPlayer
                            {
                                AuthorName = "Atlas 3 Pro",
                                Text = "Two-stage speculative decoding drafts four candidate tokens with a compact model, then verifies them in a single forward pass of the target model.\n\nWhen acceptance stays above seventy percent, throughput doubles with zero change to the output distribution.",
                                Voices = SpeechSimulation.DefaultVoices,
                                Variant = SpeechPlayerVariant.Plain,
                                ScrubberStyle = SpeechScrubberStyle.Track,
                                ShowsSkipControls = false,
                                SpeedPresets = SpeechPlayer.OfficialSpeedPresets,
                            },
                        ],
                    },
                    """
                    new SpeechPlayer
                    {
                        AuthorName = "Atlas 3 Pro",
                        Text = "Two-stage speculative decoding...",
                        Voices = SpeechSimulation.DefaultVoices,
                        Variant = SpeechPlayerVariant.Plain,
                        ScrubberStyle = SpeechScrubberStyle.Track,
                        ShowsSkipControls = false,
                        SpeedPresets = SpeechPlayer.OfficialSpeedPresets,
                    };
                    """),
                new ComponentDemoSection(
                    "Failure & one-click retry recovery",
                    "When a custom Synthesize provider rejects, the timeline shows the alert glyph and error message while the circular play disc morphs into Retry. Pressing Retry re-invokes the provider cleanly.",
                    _ => new SpeechPlayerRetryShowcase(),
                    """
                    Node BuildExample()
                    {
                        int attempts = 0;
                        return new SpeechPlayer
                        {
                            Text = "Retry recovers seamlessly when the voice backend comes back.",
                            Voices = SpeechSimulation.DefaultVoices,
                            Synthesize = req => SpeechSimulation.SynthesizeAsync(req, new SpeechSimulationOptions
                            {
                                Fail = ++attempts == 1,
                            }),
                        };
                    }
                    """),
                new ComponentDemoSection(
                    "Motion compliance (Reduced & Off)",
                    "Reduced motion disables same-line highlight gliding and alternating-voice simulation loops while keeping word-opacity fades. Motion Off snaps highlights, reading dims, and button icons instantaneously.",
                    _ => new Div
                    {
                        Class = "flex w-full flex-col items-center gap-4 py-2",
                        Children =
                        [
                            new UIText("MotionLevelOverride = ArcMotionLevel.Reduced") { Class = "text-xs font-medium text-muted" },
                            new SpeechPlayer
                            {
                                AuthorName = "Reduced Motion",
                                Text = "Reduced motion cuts highlights directly from word to word and drops continuous waveform pulsing while keeping full read-aloud synchronization.",
                                Voices = SpeechSimulation.DefaultVoices,
                                MotionLevelOverride = ArcMotionLevel.Reduced,
                                AutoPlay = true,
                            },
                        ],
                    },
                    """
                    new SpeechPlayer
                    {
                        Text = "Reduced motion cuts highlights directly from word to word...",
                        Voices = SpeechSimulation.DefaultVoices,
                        MotionLevelOverride = ArcMotionLevel.Reduced,
                        AutoPlay = true,
                    };
                    """),
            ],
            [
                new("Text / Simulation", "string? / SpeechSimulation?", "Default / null", "Reply text (blank lines split paragraphs) or self-playing demo simulation. Explicit Text takes precedence over Simulation."),
                new("Synthesize", "Func<SpeechRequest, Task<SpeechAudio>>?", "null", "Cancellable TTS provider returning ISpeechAudio, word timings, and/or duration. Null uses deterministic timed simulation."),
                new("Voices / SelectedVoiceId", "IReadOnlyList<SpeechVoice>? / string?", "4 defaults / null", "Voice picker list and active voice ID. Switching voices mid-playback aborts pending requests and resumes from the current word."),
                new("Speed / SpeedPresets", "SpeechSpeed / IReadOnlyList<SpeechSpeed>?", "Normal / 5 presets", "Playback speed (0.75×, 1×, 1.25×, 1.5×, 2×) cycled with zero button-width jitter."),
                new("Variant / ScrubberStyle", "SpeechPlayerVariant / SpeechScrubberStyle", "Card / Waveform", "Card or borderless Plain layout; interactive speech-cadence Waveform or minimal official Track scrubber."),
                new("ShowsSkipControls / SkipStepSeconds", "bool / double", "true / 5.0", "Compact ±5 s skip controls (hidden automatically below 440 px narrow breakpoint)."),
                new("ShowRemainingTime", "bool", "false", "Displays remaining countdown (-0:18) instead of total duration; clicking the right timestamp toggles it live."),
                new("Actions / ShowsDefaultActions", "Node? / bool", "null / true", "Custom action-row buttons or default Copy, Good response, and Bad response buttons."),
                new("Labels", "SpeechPlayerLabels", "Default", "Full localization table for dock labels, error copy, speed text, and polite screen-reader announcements."),
                new("MotionLevelOverride / IsPaused", "ArcMotionLevel? / bool", "Theme / false", "Full / Reduced / Off motion compliance and clean clock pause with zero idle timers."),
            ],
            Guidance: "Use SpeechPlayer to give AI replies synchronized read-aloud playback with zero per-frame DOM churn. Wire Synthesize to your TTS engine (returning ISpeechAudio and optional word alignments), or supply a SpeechSimulation for instant offline prototyping.");
    }

    private sealed partial class SpeechPlayerRetryShowcase : Component
    {
        private int _attempts;

        protected override Node Build()
        {
            return new Div
            {
                Class = "flex w-full justify-center py-2",
                Children =
                [
                    new SpeechPlayer
                    {
                        AuthorName = "Voice Service",
                        Text = "First synthesis attempt simulates a transient backend error. Press Retry to fetch audio cleanly and begin synchronized word-by-word playback.",
                        Voices = SpeechSimulation.DefaultVoices,
                        Synthesize = req =>
                        {
                            bool fail = System.Threading.Interlocked.Increment(ref _attempts) == 1;
                            return SpeechSimulation.SynthesizeAsync(req, new SpeechSimulationOptions
                            {
                                Delay = TimeSpan.FromMilliseconds(260),
                                Fail = fail,
                            });
                        },
                    },
                ],
            };
        }
    }

    private static (string Key, string Label, string Author, string Text) ResolveSample(string key)
    {
        for (int i = 0; i < s_samples.Length; i++)
        {
            if (string.Equals(s_samples[i].Key, key, StringComparison.Ordinal))
            {
                return s_samples[i];
            }
        }
        return s_samples[0];
    }

    private static SpeechSpeed ParseSpeed(string key) => key switch
    {
        "ThreeQuarter" => SpeechSpeed.ThreeQuarter,
        "OneAndQuarter" => SpeechSpeed.OneAndQuarter,
        "OneAndHalf" => SpeechSpeed.OneAndHalf,
        "Twice" => SpeechSpeed.Twice,
        _ => SpeechSpeed.Normal,
    };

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
