using System;
using System.Runtime.CompilerServices;
using AwA.Arc.EclipseToggle;
using AwA.Arc.Gallery.Catalog;
using AwAUI.UI;
using EclipseToggleControl = AwA.Arc.EclipseToggle.EclipseToggle;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Gallery.Demos.Components;

/// <summary>
/// Dedicated ArcGallery showcase for <see cref="EclipseToggleControl"/> featuring the full cinematic stage
/// (1:1 solar eclipse + bidirectional swirling spiral vortex) and compact standalone toggle modes.
/// </summary>
public static partial class EclipseToggleDemo
{
#pragma warning disable CA2255
    [ModuleInitializer]
#pragma warning restore CA2255
    internal static void Register()
    {
        ComponentDemoRegistry.RegisterComponent("eclipse-toggle", BuildSpec);
    }

    public static ComponentPageSpec BuildSpec() => new(
        [
            new ComponentDemoSection(
                "Preview",
                "Click, press Space/Enter, or drag the 3D cratered Moon across the recessed pill track to eclipse the glowing Sun. Crossing into totality triggers a diamond-ring flare, volumetric corona, and a counter-clockwise swirling spiral burst settling into twinkling stars; pulling away reveals a burnt-orange sunrise crescent as the stars vortex clockwise back into the sun.",
                _ => new StagePreviewDemo(),
                """
                using AwA.Arc.EclipseToggle;

                new EclipseToggle
                {
                    Mode = EclipseToggleMode.Stage,
                    Width = 640,
                    Height = 480,
                    IsDark = false,
                    IsDarkChanged = isDark => Console.WriteLine(isDark ? "Dark" : "Light"),
                };
                """,
                IsHero: true),
            new ComponentDemoSection(
                "Compact standalone toggle",
                "Set Mode=\"EclipseToggleMode.Compact\" to embed the solar-eclipse toggle cleanly inside headers, toolbars, or settings rows with optional SyncArcTheme integration.",
                _ => new CompactToggleDemo(),
                """
                using AwA.Arc.EclipseToggle;

                new EclipseToggle
                {
                    Mode = EclipseToggleMode.Compact,
                    TrackWidth = 148,
                    TrackHeight = 72,
                    SyncArcTheme = true,
                };
                """),
        ],
        [
            new("IsDark", "bool", "false", "Whether the toggle is in Dark (total solar eclipse) mode."),
            new("IsDarkChanged", "Action<bool>?", "null", "Fired when the user commits a toggle between Light and Dark."),
            new("OnChanged", "Action<EclipseToggleState>?", "null", "Fired on toggle commit with the full live eclipse state snapshot."),
            new("SyncArcTheme", "bool", "false", "When true, committing a toggle also switches ArcThemeManager between Light and Dark."),
            new("Mode", "EclipseToggleMode", "Stage", "Stage renders the full dynamic sky, starfield, and full-viewport vortex; Compact sizes around the pill track."),
            new("Width / Height", "float", "640 / 480", "Optional explicit outer dimensions in logical pixels."),
            new("TrackWidth / TrackHeight", "float", "auto", "Optional explicit recessed pill track dimensions (defaults to 2.06:1 aspect ratio)."),
            new("Disabled", "bool", "false", "Disables pointer drag, click, and keyboard interaction."),
        ]);

    private sealed partial class StagePreviewDemo : Component
    {
        private readonly State<bool> _isDark = new(false);

        protected override Node Build()
        {
            bool dark = _isDark.Value;
            return new Div
            {
                Class = "flex w-full flex-col items-center gap-3",
                Children =
                [
                    new Div
                    {
                        Class = "w-full max-w-[680px] overflow-hidden rounded-panel border border-border shadow-resting",
                        Children =
                        [
                            new EclipseToggleControl
                            {
                                Mode = EclipseToggleMode.Stage,
                                Width = 680f,
                                Height = 510f,
                                IsDark = dark,
                                IsDarkChanged = next => _isDark.Value = next,
                            },
                        ],
                    },
                    new UIText(dark
                        ? "Dark mode — drag Moon left or click to break totality"
                        : "Light mode — drag Moon right over the Sun or click to eclipse")
                    {
                        Class = "text-xs text-muted",
                    },
                ],
            };
        }
    }

    private sealed partial class CompactToggleDemo : Component
    {
        private readonly State<bool> _isDark = new(false);

        protected override Node Build()
        {
            bool dark = _isDark.Value;
            return new Div
            {
                Class = "flex flex-wrap items-center justify-center gap-8 rounded-panel border border-border bg-surface p-8",
                Children =
                [
                    new EclipseToggleControl
                    {
                        Mode = EclipseToggleMode.Compact,
                        TrackWidth = 148f,
                        TrackHeight = 72f,
                        IsDark = dark,
                        IsDarkChanged = next => _isDark.Value = next,
                    },
                    new EclipseToggleControl
                    {
                        Mode = EclipseToggleMode.Compact,
                        TrackWidth = 96f,
                        TrackHeight = 46f,
                        IsDark = dark,
                        IsDarkChanged = next => _isDark.Value = next,
                    },
                ],
            };
        }
    }
}
