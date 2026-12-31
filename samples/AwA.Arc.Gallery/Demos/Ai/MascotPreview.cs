using System;
using AwA.Arc.Special.Ai;
using AwAUI;
using AwAUI.UI;

namespace AwA.Arc.Gallery.Demos.Components;

internal enum MascotKind { Pebble, Pixel, Ghost, Cube, Spark }

/// <summary>
/// Drives only the scenario changes. The native mascot retains its own animation
/// phase, pointer tracking and pose interpolation even when a pose is pinned.
/// </summary>
internal sealed partial class MascotPreview : Component
{
    private readonly record struct Step(int Pose, int HoldMs);
    private static readonly Step[] s_pebble =
    [
        new(0, 2600), new(1, 2300), new(2, 2600), new(3, 3600),
        new(4, 2300), new(0, 1800), new(2, 1700), new(5, 2000),
    ];
    private static readonly Step[] s_ghost =
    [
        new(0, 2600), new(1, 2200), new(2, 2600), new(3, 3600),
        new(4, 2300), new(0, 1600), new(2, 1700), new(5, 2100),
    ];
    private static readonly Step[] s_cube =
        [new(0, 2400), new(1, 2800), new(2, 3200), new(3, 2300), new(4, 1700)];
    private static readonly Step[] s_spark =
        [new(0, 1800), new(1, 2800), new(2, 3600), new(3, 2200)];
    private static readonly Step[] s_pixel =
    [
        new(0, 1800), new(1, 2400), new(2, 3200), new(3, 2000),
        new(0, 1400), new(1, 2000), new(4, 2200),
    ];
    private static readonly string[] s_six = ["Idle", "Listening", "Thinking", "Writing", "Done", "Error"];
    private static readonly string[] s_five = ["Idle", "Thinking", "Writing", "Done", "Error"];
    private static readonly string[] s_auto = ["Auto", .. s_five];
    private static readonly string[] s_labels = ["Ready", "Listening", "Thinking", "Writing a reply", "Reply ready", "Reply failed"];
    private static readonly string[] s_cubeLabels = ["Ask Atlas anything", "Thinking", "Writing the release notes", "Release notes ready", "Repository unavailable"];
    private static readonly string[] s_pixelLabels = ["Ready when you are", "Thinking it through", "Writing the reply", "Reply ready", "Try again"];

    public required MascotKind Kind { get; init; }
    private readonly State<int> _pose = new(0);
    private readonly State<int> _width = new(599);
    private readonly State<bool> _playing = new(true);
    private readonly Ref<Element> _stage = new();
    private int _index;

    private Step[] Tour => Kind switch
    {
        MascotKind.Cube => s_cube,
        MascotKind.Ghost => s_ghost,
        MascotKind.Spark => s_spark,
        MascotKind.Pixel => s_pixel,
        _ => s_pebble,
    };

    private void Select(int pose)
    {
        _playing.Value = false;
        _pose.Value = pose;
        _index = Array.FindIndex(Tour, step => step.Pose == pose);
    }

    private void Next()
    {
        if (!_playing.Peek()) return;
        _index = (_index + 1) % Tour.Length;
        _pose.Value = Tour[_index].Pose;
    }

    protected override Node Build()
    {
        int pose = _pose.Value;
        bool fullMotion = ArcThemeManager.MotionLevel == ArcMotionLevel.Full;
        bool playing = _playing.Value && fullMotion;
        UseEffect(() =>
        {
            if (!playing) return null;
            int ms = _index < 0 ? 1800 : Tour[_index].HoldMs;
            var timer = AiVisibleTimer.Schedule(Root, _stage, TimeSpan.FromMilliseconds(ms), Next);
            return () => timer?.Dispose();
        }, playing, pose);

        bool pixel = Kind == MascotKind.Pixel;
        bool spark = Kind == MascotKind.Spark;
        bool cube = Kind == MascotKind.Cube;
        bool ghost = Kind == MascotKind.Ghost;
        Node character = Kind switch
        {
            MascotKind.Cube => new CubeMascot { Status = (CubeMascotStatus)pose, Size = 160, AssistantName = "Atlas" },
            MascotKind.Ghost => new GhostMascot { Status = (GhostMascotStatus)pose, Size = 152, AssistantName = "Atlas", ShowStatusLabel = false },
            MascotKind.Pixel => new PixelMascot { Status = (PixelMascotStatus)pose, Scale = 6, HeadOnly = true, AssistantName = "Atlas", ShowStatusLabel = false },
            MascotKind.Spark => new AiSpark { Status = (AiSparkStatus)pose, Size = 120, Luminescence = false },
            _ => AiMascotSamples.CreateAtlas((AiMascotStatus)pose),
        };
        int width = _width.Value;
        bool pebble = Kind == MascotKind.Pebble;
        bool gutters = pebble && Root?.ViewportSize.Width > 480;
        int available = Math.Min(560, width - (gutters ? 32 : 0));
        bool compact = Kind switch
        {
            MascotKind.Spark => width <= 392,
            MascotKind.Pixel => width <= 452,
            MascotKind.Pebble => available <= 478,
            _ => width <= 476,
        };
        bool grid = pixel && compact || ghost && compact || pebble && available <= 368;
        bool stack = fullMotion && Kind switch
        {
            MascotKind.Cube => compact,
            MascotKind.Spark => width < (compact ? 317 : 399),
            MascotKind.Pebble => available < (grid ? 286 : 399),
            MascotKind.Ghost => width < 298,
            _ => false,
        };

        var stage = new Div
        {
            Ref = _stage,
            Class = "relative flex w-full shrink-0 items-center justify-center " + (pixel ? "h-36"
                : spark ? compact ? "h-[200px]" : "h-[240px]" : ghost ? "h-[200px]" : "h-[208px]"),
            Children = [character],
        };
        stage.Attributes["data-slot"] = "ai-mascot-stage";
        var options = pixel ? s_auto : spark || cube ? s_five : s_six;
        var tabs = AiPreview.Tabs(options, pixel ? playing ? 0 : pose + 1 : pose,
            index =>
            {
                if (pixel && index == 0) _playing.Value = true;
                else Select(pixel ? index - 1 : index);
            }, Kind switch
            {
                MascotKind.Cube => "Cube state",
                MascotKind.Ghost => "Ghost state",
                MascotKind.Spark => "Spark state",
                _ => "Mascot state",
            });
        var controls = new Div
        {
            Class = "relative flex w-full min-w-0 items-center gap-2 "
                + (stack ? "flex-col justify-center " : (ghost || cube) && !compact ? "justify-between " : "justify-center ")
                + (ghost || cube ? "pt-2 " : pixel ? "mt-6 " : "")
                + (ghost || cube && !compact ? "px-1" : ""),
            Children = [tabs],
        };
        controls.Attributes["data-slot"] = "ai-mascot-controls";
        controls.Attributes["data-mascot"] = Kind.ToString();
        if (grid) controls.Attributes["data-grid"] = "true";
        if (compact) controls.Attributes["data-compact"] = "true";
        if (pixel && width <= 332) controls.Attributes["data-small"] = "true";
        if (pixel && width <= 592) controls.Attributes["data-touch"] = "true";

        if (!pixel && fullMotion)
        {
            var toggle = AiPreview.Action(playing ? "Pause" : "Play", playing ? ArcIcons.Pause : ArcIcons.Play,
                () => _playing.Value = !playing, iconOnly: !cube);
            toggle.Attributes["data-slot"] = "ai-mascot-playback";
            controls.Children.Add(toggle);
        }
        if ((ghost || cube) && !compact)
            controls.Children.Add(new Div { Class = "absolute inset-x-0 top-0 h-px bg-border-subtle pointer-events-none" });

        var card = new Div
        {
            Class = spark ? "flex w-full max-w-[580px] flex-col items-center pb-6"
                : pixel ? "flex w-full flex-col items-center"
                : "relative flex w-full max-w-[560px] flex-col items-center p-2"
                    + (pebble ? " rounded-[20px] border border-border bg-surface" : ""),
            Children = [stage],
        };
        if (!spark)
        {
            var labels = cube ? s_cubeLabels : pixel ? s_pixelLabels : s_labels;
            var caption = new Div
            {
                Class = "relative flex w-full justify-center " + (pixel ? "h-8" : ghost ? "h-9" : "h-10"),
            };
            for (int i = 0; i < labels.Length; i++)
            {
                bool current = pose == i;
                var label = new Div
                {
                    Class = "absolute inset-x-0 flex h-5 items-center justify-center "
                        + (pixel ? "bottom-0 " : ghost ? "top-0 " : "top-1 ")
                        + (current ? "opacity-100" : "opacity-0")
                        + (fullMotion ? " transition-opacity duration-[160ms]" : ""),
                    Children =
                    [
                        new TextShimmer
                        {
                            Text = labels[i],
                            IsActive = fullMotion && current && !pixel && i > 0 && i < (cube ? 3 : 4),
                            Class = "text-[13px] leading-5 text-secondary",
                        },
                    ],
                };
                label.Attributes["aria-hidden"] = current ? "false" : "true";
                caption.Children.Add(label);
            }
            card.Children.Add(caption);
        }
        card.Children.Add(controls);
        if ((cube || ghost) && !compact)
            card.Children.Add(new Div { Class = "pointer-events-none absolute inset-0 rounded-[20px] border border-border" });

        return new Div
        {
            Class = "relative flex w-full min-w-0 justify-center " + (spark ? "" : ghost ? "py-4" : "py-6")
                + (gutters ? " px-4" : ""),
            Children = [card, AiPreview.WidthProbe(measured => _width.Value = (int)MathF.Round(measured))],
        };
    }
}
