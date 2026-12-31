using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Text;
using AwA.Arc.Gallery.Catalog;
using AwA.Arc.Special.Ai;
using AwAUI;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Gallery.Demos.Components;

/// <summary>
/// Dedicated 1:1 ArcGallery showcase and interactive Playground for <see cref="TrainingRun"/>, overriding
/// <c>"training-run"</c> and its <c>special-ai-agents</c> group item via <see cref="ModuleInitializerAttribute"/>.
/// </summary>
public static partial class TrainingRunDemo
{
#pragma warning disable CA2255
    [ModuleInitializer]
#pragma warning restore CA2255
    internal static void Register()
    {
        ComponentDemoRegistry.RegisterComponent("training-run", BuildSpec);
        ComponentDemoRegistry.RegisterSpecialItem(
            "special-ai-agents",
            "TrainingRun",
            new SpecialDemoItem(
                "TrainingRun",
                "1:1 Arc live fine-tuning dashboard: spinning status header, dual raw/EMA-smoothed loss & validation chart with crosshair tooltip and segmented epoch bar, rolling KPI wheels, spring-animated event log, confirm-cancel, OOM checkpoint retry, and async deploy with 0 per-frame DOM rebuilds.",
                static () => SupportTriage(0)));
    }

    private static TrainingRun SupportTriage(int scenario) => new()
    {
        Simulation = TrainingRunSimulation.CreateSupportTriage(),
        Scenario = scenario == 0 ? TrainingRunScenario.Healthy : TrainingRunScenario.Oom,
        Labels = new TrainingRunLabels { RetryFromCheckpoint = "Retry" },
    };

    public static ComponentPageSpec BuildSpec()
    {
        var playground = AiPreview.CSharpPlayground(
            "TrainingRun",
            [
                new PlaygroundKnob(
                    "Scenario",
                    PlaygroundKnobKind.Choice,
                    "Healthy",
                    Group: "Simulation",
                    Choices:
                    [
                        new("Healthy", "Healthy (3 epochs)"),
                        new("Oom", "OOM at step 940"),
                        new("Completed", "Completed + Deploy"),
                        new("Failed", "Failed + Retry"),
                        new("Paused", "Paused mid-run"),
                        new("Queued", "Queued (empty chart)"),
                    ]),
                new PlaygroundKnob(
                    "Width",
                    PlaygroundKnobKind.Choice,
                    "Wide",
                    Group: "Responsive",
                    Choices:
                    [
                        new("Wide", "Wide (640 px — 4 cols)"),
                        new("Narrow", "Narrow (400 px — 2×2 + stacked)"),
                    ]),
                new PlaygroundKnob(
                    "Actions",
                    PlaygroundKnobKind.Choice,
                    "All",
                    Group: "Controls",
                    Choices:
                    [
                        new("All", "All actions"),
                        new("None", "Read-only (None)"),
                    ]),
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
                string scenarioKey = KnobString(values, "Scenario", "Healthy");
                string widthKey = KnobString(values, "Width", "Wide");
                string actionsKey = KnobString(values, "Actions", "All");
                var motion = ParseMotion(KnobString(values, "Motion", "Full"));
                bool paused = KnobBool(values, "IsPaused", false);

                double? widthOverride = widthKey == "Narrow" ? 400.0 : null;
                var actions = actionsKey == "None" ? TrainingRunActions.None : TrainingRunActions.All;

                var card = new TrainingRun
                {
                    Key = FormattableString.Invariant($"tr-pg-{scenarioKey}-{widthKey}-{actionsKey}-{motion}"),
                    Actions = actions,
                    ContainerWidthOverride = widthOverride,
                    Scenario = scenarioKey is "Oom" or "Failed" ? TrainingRunScenario.Oom : TrainingRunScenario.Healthy,
                    AutoPlay = scenarioKey != "Queued",
                    OnReady = StartAt(scenarioKey)?.Value,
                    MotionLevelOverride = motion,
                    IsPaused = paused,
                };

                return new Div
                {
                    Class = "flex w-full justify-center py-2",
                    Children = [card],
                };
            },
            values =>
            {
                string scenarioKey = KnobString(values, "Scenario", "Healthy");
                string widthKey = KnobString(values, "Width", "Wide");
                string actionsKey = KnobString(values, "Actions", "All");
                string motion = KnobString(values, "Motion", "Full");
                bool paused = KnobBool(values, "IsPaused", false);

                var sb = new StringBuilder();
                sb.AppendLine("new TrainingRun");
                sb.AppendLine("{");
                if (widthKey == "Narrow") sb.AppendLine("    ContainerWidthOverride = 400,");
                if (scenarioKey is "Oom" or "Failed") sb.AppendLine("    Scenario = TrainingRunScenario.Oom,");
                if (scenarioKey == "Queued") sb.AppendLine("    AutoPlay = false,");
                if (StartAt(scenarioKey) is { } start) sb.AppendLine($"    OnReady = {start.Code},");
                if (actionsKey == "None") sb.AppendLine("    Actions = TrainingRunActions.None,");
                if (motion != "Full") sb.AppendLine($"    MotionLevelOverride = ArcMotionLevel.{motion},");
                if (paused) sb.AppendLine("    IsPaused = true,");
                sb.Append("};");
                return sb.ToString();
            });

        return new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Live fine-tuning dashboard",
                    "Inspect the training and validation curves as the job runs. Pause, resume or cancel, recover a failed run from its last checkpoint, or simulate deploying the completed model.",
                    _ => new AiPreview.Scenarios
                    {
                        Names = ["Healthy run", "Out of memory"],
                        Below = true,
                        Class = "flex w-full min-w-0 flex-col items-center gap-5",
                        Example = SupportTriage,
                    },
                    """
                    new TrainingRun { Simulation = TrainingRunSimulation.CreateSupportTriage() };
                    """,
                    IsHero: true,
                    Playground: playground),
                new ComponentDemoSection(
                    "Interactive OOM recovery, scrubbing & deploy",
                    "Jump across the simulated 2,400-step lifecycle to test GPU out-of-memory failure at step 940, Retry from checkpoint rollback to step 800, two-step Confirm cancel, chart hover/arrow scrubbing, and async Deploy with copyable endpoint.",
                    _ => new InteractiveTrainingRunDemo(),
                    """
                    new TrainingRun
                    {
                        Scenario = TrainingRunScenario.Oom,
                        OnRetryRequested = () => Console.WriteLine("Retrying from checkpoint"),
                        OnDeployed = ep => Console.WriteLine($"Deployed: {ep}"),
                    };
                    """),
                new ComponentDemoSection(
                    "Completed results & deploy flow",
                    "When a run completes, the 4 rolling KPI cells crossfade into completion metrics (Train loss with starting loss hint, Validation loss with best step hint, Steps with epoch count, and Duration) at identical reserved height, unlocking Deploy.",
                    _ => new Div
                    {
                        Class = "flex w-full justify-center py-2",
                        Children = [CompletedCard().Value],
                    },
                    CompletedCard().Code + ";"),
                new ComponentDemoSection(
                    "Narrow responsive card (< 440 px)",
                    "Below 440 px card width, padding drops from 20 px to 16 px, the validation legend shortens to \"Val\", stats fold into a 2×2 grid, and the footer stacks actions cleanly beneath the dataset.",
                    _ => new Div
                    {
                        Class = "flex w-full justify-center py-2",
                        Children = [NarrowCard().Value],
                    },
                    NarrowCard().Code + ";"),
            ],
            [
                new("Status", "TrainingRunStatus?", "null (simulated)", "Explicit lifecycle state (Queued, Running, Paused, Completed, Failed, Cancelled). Leave null to play Simulation."),
                new("JobName", "string?", "Simulation name", "Title shown in the header; falls back to Simulation.JobName or Labels.DefaultName."),
                new("Model / BaseModel", "TrainingRunModel? / string", "Llama 3.3 8B", "Base model identity with optional 24 px SVG mark (or rounded monogram badge)."),
                new("Details", "IReadOnlyList<string>?", "[\"LoRA r16\", \"8× H200\"]", "Concise facts joined with middle dots in the header subtitle."),
                new("Dataset / DatasetName", "TrainingRunDataset? / string", "org/support-tickets-18k", "Training dataset shown in the footer with 14 px mark and tabular example count."),
                new("Step / TotalSteps / Epochs", "int", "0 / 2400 / 3", "Fixes the chart X-axis and epoch bands/segments from the very first sample."),
                new("Curve / Loss", "IReadOnlyList<TrainingRunLossPoint>?", "Simulated", "Chronological train & validation loss samples (supports Apply / AddLossPoint / RollbackLossAfter)."),
                new("Events", "IReadOnlyList<TrainingRunEvent>?", "Simulated", "Chronological event log (oldest first); newest 3 render with a 0.24 s spring slide."),
                new("LearningRate / Elapsed / Eta", "double? / TimeSpan?", "Simulated", "Live KPI readouts formatted in scientific notation and h/m/s on rolling digit wheels."),
                new("Metrics", "IReadOnlyList<TrainingRunMetric>?", "Auto-computed", "Up to 4 completion results replacing live stats without changing card height."),
                new("Actions", "TrainingRunActions", "All", "Bitmask controlling Pause, Resume, Cancel, Retry, Restart, and Deploy visibility."),
                new("DeployHandler", "Func<CancellationToken, Task<string?>>?", "Simulated", "Async deploy callback returning an endpoint; aborted automatically on unmount or status change."),
                new("Scenario / Simulation", "TrainingRunScenario / TrainingRunSimulation?", "Healthy / Default", "Built-in deterministic 2,400-step simulation (Healthy or Oom at step 940); set Simulation = null for an empty queued card."),
                new("Labels", "TrainingRunLabels", "Default", "Complete localization table for statuses, stats, buttons, chart ARIA names, and formatters."),
                new("MotionLevelOverride", "ArcMotionLevel?", "Theme MotionLevel", "Per-instance Full / Reduced / Off motion compliance."),
            ],
            Guidance: "Use TrainingRun to monitor fine-tuning, RLHF, or embedding jobs in real time. Stream updates with Apply(TrainingRunProgress) or FollowAsync(IAsyncEnumerable<TrainingRunProgress>) without throttling — the retained chart and rolling KPI wheels ease smoothly at 60 fps with zero per-frame DOM rebuilds.");
    }

    private sealed partial class InteractiveTrainingRunDemo : Component
    {
        private TrainingRun? _card;
        private readonly State<TrainingRunScenario> _scenario = new(TrainingRunScenario.Oom);
        private readonly State<string> _statusNote = new("Hover chart to scrub · click buttons below to jump to OOM or Completion.");

        protected override Node Build()
        {
            var sc = _scenario.Value;
            return new Div
            {
                Class = "flex w-full flex-col items-center gap-3 py-2",
                Children =
                [
                    new Div
                    {
                        Class = "flex flex-wrap items-center justify-center gap-2",
                        Children =
                        [
                            ActionChip("Jump to step 900", () =>
                            {
                                _card?.AdvanceSimulation(23.2);
                                _statusNote.Value = "Advanced to step ~900 (OOM triggers at step 940).";
                            }),
                            ActionChip("Trigger OOM (step 940)", () =>
                            {
                                _card?.AdvanceSimulation(24.5);
                                _statusNote.Value = "CUDA OOM at step 940 — click Retry from checkpoint to roll back to step 800.";
                            }),
                            ActionChip("Fast-forward to Done", () =>
                            {
                                _card?.AdvanceSimulation(60.0);
                                _statusNote.Value = "Completed! Click Deploy to test the async endpoint & Copy button.";
                            }),
                            ActionChip(sc == TrainingRunScenario.Oom ? "Switch to Healthy" : "Switch to OOM", () =>
                            {
                                _scenario.Value = sc == TrainingRunScenario.Oom ? TrainingRunScenario.Healthy : TrainingRunScenario.Oom;
                                _statusNote.Value = FormattableString.Invariant($"Switched scenario to {_scenario.Value}.");
                            }),
                        ],
                    },
                    new UIText(_statusNote.Value) { Class = "text-xs text-muted text-center" },
                    new TrainingRun
                    {
                        Key = FormattableString.Invariant($"tr-interactive-{sc}"),
                        Scenario = sc,
                        OnReady = c => _card = c,
                        OnStatusChanged = st => _statusNote.Value = FormattableString.Invariant($"Status -> {st}"),
                        OnDeployed = ep => _statusNote.Value = "Deployed endpoint: " + (ep ?? "(none)"),
                        OnCopyEndpoint = ep => _statusNote.Value = "Copied endpoint: " + ep,
                    },
                ],
            };
        }

        private static UIButton ActionChip(string text, Action onClick) => new()
        {
            Class = "inline-flex h-8 cursor-pointer items-center rounded-pill border border-border bg-surface px-3 text-xs font-medium text-foreground hover:bg-surface-muted",
            OnClick = _ => onClick(),
            Children = [new UIText(text)],
        };
    }

    // Seek the same player as the live example. Static samples cannot resume from a checkpoint
    // or deploy and used to need a second copy of the chart, events and loss formulas here.
    private static AiPreview.Example<Action<TrainingRun>>? StartAt(string scenario) => scenario switch
    {
        "Completed" => AiPreview.Capture<Action<TrainingRun>>(static run => run.AdvanceSimulation(60)),
        "Failed" => AiPreview.Capture<Action<TrainingRun>>(static run => run.AdvanceSimulation(25)),
        "Paused" => AiPreview.Capture<Action<TrainingRun>>(static run =>
        {
            run.AdvanceSimulation(31.43);
            run.TriggerPause();
        }),
        _ => null,
    };

    private static AiPreview.Example<TrainingRun> CompletedCard() => AiPreview.Capture(new TrainingRun
    {
        OnReady = static run => run.AdvanceSimulation(60),
    });

    private static AiPreview.Example<TrainingRun> NarrowCard() => AiPreview.Capture(new TrainingRun
    {
        ContainerWidthOverride = 400,
        AutoPlay = false,
        OnReady = static run => run.AdvanceSimulation(35.18),
    });

    private static string KnobString(IReadOnlyDictionary<string, object> values, string name, string fallback)
        => values.TryGetValue(name, out var v) && v is not null ? v.ToString() ?? fallback : fallback;

    private static bool KnobBool(IReadOnlyDictionary<string, object> values, string name, bool fallback)
        => values.TryGetValue(name, out var v) && v is bool b ? b : fallback;

    private static ArcMotionLevel ParseMotion(string value) => value switch
    {
        "Reduced" => ArcMotionLevel.Reduced,
        "Off" => ArcMotionLevel.Off,
        _ => ArcMotionLevel.Full,
    };
}
