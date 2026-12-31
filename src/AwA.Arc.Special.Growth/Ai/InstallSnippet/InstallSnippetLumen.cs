using System;
using System.Globalization;
using AwAUI;
using AwAUI.Svg;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special.Ai;

public sealed partial class InstallSnippet
{
    private bool _lumen;
    private UIRoot? _layoutRoot;
    private float _measuredWidth;
    private bool _measureTabs;
    private bool _showingPackages;
    private double _buttonWidth = 109;
    private double _targetButtonWidth = 109;
    private double _buttonVelocity;
    private bool ResizingButton => Math.Abs(_buttonWidth - _targetButtonWidth) > .01 || Math.Abs(_buttonVelocity) > .01;
    private ArcDesignTokens Palette => _lumen ? ArcSpecialAiParts.ExampleTokens : ArcThemeManager.PeekTokens();

    /// <summary>Creates the interactive Lumen quickstart. The local sample key cannot authorize a request.</summary>
    public static InstallSnippet CreateLumen()
    {
        var example = new InstallSnippet
        {
            _lumen = true,
            Title = "Set up Lumen",
            Description = string.Empty,
            Version = null,
            KeyPlaceholder = "DEMO_KEY",
            _simKeyDurationSeconds = .24,
            Simulation = new InstallSnippetSimulation { Frameworks = Lumen.Frameworks, KeyPrefix = "lm_live_" },
            Labels = new InstallSnippetLabels
            {
                InstallDescription = "Add the SDK",
                KeyDescription = "Demo key",
                CodeDescription = "Deploy your app",
                CreatedSimulated = "Demo key ready",
                NewKey = "Regenerate",
                CopyKey = "Copy key line",
                SimulatedKeyAnnouncement = "Demo key generated. This sample key only works in the preview.",
            },
        };
        example._fwGlide.QuickStart = example._pmGlide.QuickStart = true;
        for (int i = 0; i < s_steps.Length; ++i)
        {
            example._markers[i].QuickStart = true;
            example._codeEngines[i].QuickStart = true;
            example._codeEngines[i].Numbered = s_steps[i] == InstallSnippetStep.Code;
            example._fileEngines[i] = new(isMono: true, fontSize: 12, hasFileIcon: false);
        }
        return example;
    }

    private static class Lumen
    {
        private static SvgDocument Mark(string content) => SvgDocument.Parse(
            "<svg xmlns='http://www.w3.org/2000/svg' viewBox='0 0 24 24' fill='currentColor'>" + content + "</svg>");

        private static SvgDocument Next => field ??= Mark(
            "<circle cx='12' cy='12' r='12'/><path d='M8 17V7l12 15m-4-15v8' fill='none' stroke='white' stroke-width='1.4'/>");
        private static SvgDocument React => field ??= Mark(
            "<g fill='none' stroke='currentColor' stroke-width='1.3'><ellipse cx='12' cy='12' rx='11' ry='4.3'/>" +
            "<ellipse cx='12' cy='12' rx='11' ry='4.3' transform='rotate(60 12 12)'/>" +
            "<ellipse cx='12' cy='12' rx='11' ry='4.3' transform='rotate(-60 12 12)'/></g><circle cx='12' cy='12' r='2'/>");
        private static SvgDocument Vue => field ??= Mark("<path d='M0 2h9l3 5 3-5h9L12 23ZM6 3l6 10 6-10h-3l-3 5-3-5Z' fill-rule='evenodd'/>");
        private static SvgDocument Html => field ??= Mark(
            "<path d='M2 0h20l-2 21-8 3-8-3z'/><path fill='white' d='M6 5h12v2H8l.3 2h9l-.6 8-4.7 1.5L7 17l-.2-3h2l.2 1.6 3 .8 3-.8.3-4.4H6.6Z'/>");

        internal static readonly SvgDocument[] Managers =
        [
            Mark("<path fill-rule='evenodd' d='M0 0h24v24H0ZM5 6v13h9V8h3v11h2V6Z'/>"),
            Mark("<path d='M0 0h7v7H0zm8.5 0h7v7h-7zM17 0h7v7h-7zm0 8.5h7v7h-7zm-8.5 0h7v7h-7zm0 8.5h7v7h-7zM0 17h7v7H0zm17 0h7v7h-7z'/>"),
            Mark("<circle cx='12' cy='12' r='12'/><path d='M7 18q-3-6 2-9l1-4 2 2 3-2q2 6-1 9l1 4 5-3' fill='none' stroke='white' stroke-width='1.2'/>"),
            Mark("<path d='M12 1C9 6 0 5 0 14a12 10 0 0 0 24 0c0-9-9-8-12-13'/><path stroke='white' stroke-linecap='round' stroke-width='2' d='M7 12h.6m8.8 0h.6m-7 4q2 3 4 0M7 7l2-2'/>"),
        ];

        internal static SvgDocument Rocket => field ??= Mark(
            "<g fill='none' stroke='currentColor' stroke-width='1.5' stroke-linejoin='round'>" +
            "<path d='M7 12C9 6 15 2 22 2c0 7-4 13-10 15l-5-5ZM7 12H2l3-5 5-1m2 11v5l5-3 1-5M5 15l-3 7 7-3'/>" +
            "<circle cx='16' cy='8' r='2'/></g>");

        private static readonly InstallSnippetFile s_vite = new(".env", "VITE_LUMEN_KEY={{key}}", Language: "env");

        internal static readonly InstallSnippetFramework[] Frameworks =
        [
            InstallSnippetFramework.FromSteps("next", "Next.js", "@lumen/next", mark: Next,
                key: new(".env.local", "NEXT_PUBLIC_LUMEN_KEY={{key}}", Language: "env"),
                code: new("app/layout.tsx", """
                    import { Lumen } from "@lumen/next";

                    export default function RootLayout({ children }) {
                      return (
                        <html lang="en">
                          <body>{children}<Lumen /></body>
                        </html>
                      );
                    }
                    """, Language: "tsx")),
            InstallSnippetFramework.FromSteps("react", "React", "@lumen/react", mark: React, key: s_vite,
                code: new("src/main.tsx", """
                    import { createRoot } from "react-dom/client";
                    import { LumenProvider } from "@lumen/react";
                    import App from "./App";

                    createRoot(document.getElementById("root")!).render(
                      <LumenProvider apiKey={import.meta.env.VITE_LUMEN_KEY}>
                        <App />
                      </LumenProvider>
                    );
                    """, Language: "tsx")),
            InstallSnippetFramework.FromSteps("vue", "Vue", "@lumen/vue", mark: Vue, key: s_vite,
                code: new("src/main.ts", """
                    import { createApp } from "vue";
                    import { lumen } from "@lumen/vue";
                    import App from "./App.vue";

                    createApp(App)
                      .use(lumen, { apiKey: import.meta.env.VITE_LUMEN_KEY })
                      .mount("#app");
                    """, Language: "ts")),
            InstallSnippetFramework.FromSteps("html", "HTML", mark: Html,
                install: new("index.html", """<script src="https://cdn.lumen.dev/v2/lumen.min.js" defer></script>""",
                    "Load the script from our CDN", "html"),
                key: new("index.html", """<meta name="lumen-key" content="{{key}}" />""", Language: "html"),
                code: new("index.html", """
                    <script>
                      window.addEventListener("load", () => {
                        lumen.page();
                        document.querySelector("#upgrade").onclick = () =>
                          lumen.track("upgrade_clicked", { plan: "pro" });
                      });
                    </script>
                    """, Language: "html")),
        ];
    }


    private bool _fullWidthCode;
    private readonly Ref<Element>[] _stepHeaderRefs = [new(), new(), new()];
    private readonly Ref<Element>[] _stepCodePanelRefs = [new(), new(), new()];
    private readonly Ref<Element> _stepListRef = new();
    private readonly Ref<Element>[] _stepIconRefs = [new(), new(), new()];

    private static string ManagerWidth(int index) => index switch { 1 => "68px", 3 => "57px", _ => "61px" };

    private void UpdateMarker(int index)
    {
        double progress = InstallSnippetToken.StandardEase(_markers[index].DoneProgress);
        _stepIconRefs[index].Current?.SetStyleOverride("opacity", FormattableString.Invariant($"{1 - progress:0.###}"));
    }

    private void MeasureTabs(UIRoot root)
    {
        if (!IsMounted || _rootRef.Current is not { } element) return;
        float width = (float)(_containerWidthOverride ?? element.GetBoundingClientRect().Width);
        if (width < 1 || (!_measureTabs && Math.Abs(_measuredWidth - width) < .5f)) return;
        _measuredWidth = width;
        _measureTabs = false;
        ApplyBreakpoints(width);
        root.RequestAfterLayout(() =>
        {
            if (!IsMounted) return;
            PlaceGlidingHighlights(animate: false);
            InvalidateSurface(_fwGlideSurfaceRef);
            InvalidateSurface(_pmGlideSurfaceRef);
        });
    }

    private void SizeGenerateButton(double dt, bool snap)
    {
        if (snap)
        {
            _buttonVelocity = 0;
            _buttonWidth = _targetButtonWidth;
        }
        else
            InstallSnippetToken.StepCriticallyDamped(ref _buttonWidth, ref _buttonVelocity, _targetButtonWidth, dt, 20, .01, .01);
        _generateBtnRef.Current?.SetStyleOverride("width", FormattableString.Invariant($"{_buttonWidth:0.##}px"));
    }

    private void SyncQuickStart(InstallSnippetFramework framework, bool busy, bool ready, bool failed)
    {
        if (_stepFileSurfaceRefs[0].Current is { } install)
        {
            if (_showingPackages != framework.UsesPackages)
            {
                _measureTabs = true;
                _showingPackages = framework.UsesPackages;
            }
            install.SetStyleOverride("display", framework.UsesPackages ? "none" : "block");
        }
        var labels = EffectiveLabels;
        if (_generateBtnRef.Current is { } button)
        {
            bool secondary = ready && !failed;
            button.SetStyleOverride("opacity", "1");
            _targetButtonWidth = secondary ? 97 : 109;
            if (EffectiveMotionLevel != ArcMotionLevel.Full) SizeGenerateButton(0, snap: true);
            button.SetStyleOverride("color", ArcSpecialAiParts.CssColor(secondary ? Palette.Foreground : Palette.AccentForeground));
            button.SetStyleOverride("border-color", ArcSpecialAiParts.CssColor(secondary ? Palette.BorderSubtle : Palette.Accent));
            button.SetStyleOverride("background-color", ArcSpecialAiParts.CssColor(secondary ? Palette.Surface : Palette.Accent));
            button.SetAttributeOverride("aria-label", failed ? labels.TryAgain : secondary ? labels.NewKey : labels.GenerateKey);
            button.SetAttributeOverride("aria-disabled", busy ? "true" : "false");
        }
        for (int i = 0; i < s_steps.Length; ++i)
        {
            string title = labels.TitleOf(s_steps[i]);
            _stepElRefs[i].Current?.SetAttributeOverride("aria-label", _done[i] ? labels.DoneTitle(title) : title);
        }
    }

    private Div QuickStartStep(int i, DrawingSurface marker, DrawingSurface description, DrawingSurface file,
        UIButton copy, DrawingSurface code, Div managers, UIButton generate)
    {
        var step = s_steps[i];
        bool installing = step == InstallSnippetStep.Install;
        bool key = step == InstallSnippetStep.Key;
        bool ship = step == InstallSnippetStep.Code;
        var labels = EffectiveLabels;
        marker.ClipToBounds = false;
        marker.Class = "absolute inset-0 block w-full h-full";
        description.Class = "block w-full h-5";
        file.Class = "block h-5 min-w-0 flex-1 ml-2";
        copy.Class = "inline-flex size-7 shrink-0 items-center justify-center rounded-[10px] bg-transparent hover:bg-surface-muted cursor-pointer";
        var glyph = new Div
        {
            Ref = _stepIconRefs[i],
            Class = "mt-0.5 flex size-4 items-center justify-center text-secondary",
            Children = [ArcSpecialAiParts.Glyph(installing ? ArcIcons.Package : key ? ArcIcons.Key : Lumen.Rocket)],
        };
        var head = new Div
        {
            Ref = _stepHeaderRefs[i],
            Class = "flex h-10 w-full shrink-0 justify-between gap-2",
            Children =
            [
                new Div
                {
                    Class = "flex min-w-0 flex-1 flex-col gap-px",
                    Children =
                    [
                        new UIText(labels.TitleOf(step)) { Class = "text-[13px] font-medium leading-[14px] text-foreground truncate" },
                        description,
                    ],
                },
                key ? generate : null,
            ],
        };
        var snippet = new Div
        {
            Ref = _stepCodePanelRefs[i],
            Class = "mt-3 flex min-w-0 self-stretch flex-col overflow-hidden rounded-[14px] border border-border-subtle bg-surface-muted/50",
            Children =
            [
                new Div
                {
                    Class = "flex h-10 w-full shrink-0 items-center justify-between gap-1.5 border-b border-border-subtle px-1.5",
                    Children = [installing ? managers : null, file, copy],
                },
                new Div
                {
                    Class = "min-w-0 w-full overflow-x-auto scrollbar-none",
                    Children = [code],
                },
            ],
        };
        snippet.Attributes["data-slot"] = "arc-install-snippet-panel";
        var row = new Div
        {
            Key = "step-" + i.ToString(CultureInfo.InvariantCulture),
            Ref = _stepElRefs[i],
            Class = "flex w-full min-w-0 items-stretch gap-3" + (ship ? "" : " pb-5"),
            Children =
            [
                new Div
                {
                    Class = "relative flex w-6 shrink-0 justify-center",
                    Children = [marker, glyph],
                },
                new Div
                {
                    Class = "flex min-w-0 flex-1 flex-col",
                    Children = [head, snippet],
                },
            ],
        };
        row.Attributes["role"] = "listitem";
        row.Attributes["data-slot"] = "arc-install-snippet-step";
        row.Attributes["data-step"] = step.ToString().ToLowerInvariant();
        return row;
    }

    private Node QuickStartCard(Div tabs, NodeList steps, Span announcer)
    {
        var panel = new Div
        {
            Ref = _stepListRef,
            Class = "mt-5 flex w-full min-w-0 flex-col",
            Children = steps,
        };
        panel.Attributes["role"] = "list";
        panel.Attributes["aria-label"] = EffectiveLabels.Steps;
        var root = new Div
        {
            Ref = _rootRef,
            Children =
            [
                new UIText(_title) { Class = "text-[14px] font-medium leading-[15px] text-foreground" },
                tabs,
                panel,
                announcer,
            ],
        };
        _measureTabs = true;
        root.Attributes["data-example"] = "lumen";
        return ArcSpecialAiParts.Style(root, "arc-install-snippet",
            "flex w-full min-w-0 max-w-[640px] flex-col rounded-[20px] border border-border-subtle bg-surface p-5",
            Class, Rest);
    }
}
