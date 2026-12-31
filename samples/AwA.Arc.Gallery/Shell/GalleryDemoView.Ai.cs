using System;
using AwAUI;
using AwAUI.Svg;
using AwAUI.UI;
using DialogPrimitive = AwAUI.Controls.Primitives.Dialog;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Gallery.Shell;

public sealed partial class GalleryDemoView
{
    private readonly Ref<Element> _fullscreenTrigger = new();
    private readonly Ref<Element> _closeFullscreen = new();
    private static readonly SegmentedOption[] s_showcaseTabs = [new("preview", "Preview"), new("code", "Code")];

    // Use catalog names so local route aliases (notably ai-command-palette) cannot select the wrong frame.
    internal static bool UsesInsetCanvas(string name) => name is
        "AgentStatus" or "ToolCall" or "AgentPlan" or "AgentTimeline" or "ContextWindow"
        or "SourceCards" or "ModelCard" or "AiWorkflow" or "CodeSuggestion" or "ImageGeneration"
        or "DictationButton" or "PiiRedaction" or "ResponseFeedback" or "LlmCostCalculator"
        or "ProviderKeys" or "GenerationStats" or "AiTranslate" or "ConnectorSetup" or "EnrichColumn"
        or "TicketRouter" or "AskYourData" or "AgentCursor" or "ProviderStatus" or "TrainingRun"
        or "AiCommandPalette" or "AiMascot" or "UpgradePrompt" or "ReferralCard" or "TrialBanner"
        or "TeamSwitcher" or "LiveVisitors" or "SocialProofToast" or "InstallSnippet";

    private void ApplyPreviewTheme(Div stage, bool inset, bool mobile)
    {
        stage.Attributes["data-arc-preview"] = inset ? "v2" : "v1";
#if ARC_GALLERY_AI
        if (GalleryAppearancePanel.ActiveFontFamily == "geist")
        {
            if (Root?.TextEngine is { } engine) GalleryAiFonts.EnsureRegistered(engine.Fonts);
            stage.Class += " gallery-ai-inter";
        }
        if (inset) stage.Style = Special.Ai.ArcSpecialAiParts.ExampleStyle;
        else if (ArcThemeManager.Tokens is { IsDark: true, IsHighContrast: false })
            stage.Style = (mobile ? "" : "background-color:#141414;")
                + "--arc-surface-muted:#1f1f1f;--arc-border:#2b2b2b;";
#endif
    }

    private static SvgDocument FitIcon => field ??= SvgDocument.Parse(
        "<svg xmlns='http://www.w3.org/2000/svg' viewBox='0 0 24 24' fill='none' stroke='currentColor' " +
        "stroke-width='2' stroke-linecap='round'><path d='M3 7V4q0-1 1-1h3m10 0h3q1 0 1 1v3m0 10v3q0 1-1 1h-3M7 21H4q-1 0-1-1v-3'/></svg>");

    private static UIButton IconButton(SvgDocument icon, string label, Action click, bool? active = null)
    {
        var button = new UIButton
        {
            Class = "gallery-ai-action inline-flex size-7 shrink-0 items-center justify-center rounded-[8px] text-secondary"
                + " hover:bg-surface-muted hover:text-foreground active:bg-control-track cursor-pointer transition-colors"
                + " outline-none focus-visible:ring-2 focus-visible:ring-focus-ring"
                + (active == true ? " bg-surface-muted" : " bg-transparent"),
            OnClick = _ => click(),
            Children = [Glyph(icon, "size-3.5 pointer-events-none")],
        };
        button.Attributes["type"] = "button";
        button.Attributes["aria-label"] = label;
        button.Attributes["title"] = label;
        if (active.HasValue) button.Attributes["aria-pressed"] = active.Value ? "true" : "false";
        return button;
    }

    private Node ShowcaseViewport(Node content, bool mobile, bool inset, bool fullscreen)
    {
        if (mobile) return new GalleryPhonePreview { Preview = content, Inset = inset, Fullscreen = fullscreen };
        // The shared frame has a 760 px canvas including two 8 px gutters.
        // Only examples with a wide canvas grow into the extra space.
        bool wide = inset && Entry?.ClassName is "AgentStatus" or "ModelCard" or "AiWorkflow"
            or "LlmCostCalculator" or "ConnectorSetup" or "EnrichColumn" or "UpgradePrompt" or "TeamSwitcher" or "LiveVisitors";
        return new Div
        {
            Key = "fit",
            Class = "my-auto flex w-full min-w-0 shrink-0 items-center justify-center" + (wide ? "" : " max-w-[744px]"),
            Children = [content],
        };
    }

    private Node FullscreenShowcase(Node preview, string title, bool mobile, bool inset)
    {
        var close = IconButton(ArcIcons.X, "Close fullscreen preview", () => _fullscreen.Value = false);
        close.Ref = _closeFullscreen;
        var body = new Div
        {
            Class = "flex min-h-0 flex-1 flex-col items-center overflow-y-auto overscroll-contain "
                + (mobile ? "bg-surface-muted p-4" : "bg-surface px-6 py-10"),
            Children = [ShowcaseViewport(preview, mobile, inset, true)],
        };
        ApplyPreviewTheme(body, inset, mobile);
        return new DialogPrimitive.Root
        {
            Open = true,
            OnOpenChange = open => _fullscreen.Value = open,
            Children =
            [
                new DialogPrimitive.Portal
                {
                    Children =
                    [
                        new DialogPrimitive.Content
                        {
                            Attributes = new AttributeDictionary
                            {
                                ["aria-label"] = title,
                                ["data-slot"] = "gallery-fullscreen-preview",
                                ["class"] = "fixed inset-0 z-50 flex min-h-0 flex-col border border-border bg-surface outline-none animate-arc-pop-in",
                            },
                            OnOpenAutoFocus = e => { e.PreventDefault(); _closeFullscreen.Current?.Focus(); },
                            OnCloseAutoFocus = e => { e.PreventDefault(); _fullscreenTrigger.Current?.Focus(); },
                            Children =
                            [
                                new Div
                                {
                                    Class = "flex h-12 shrink-0 items-center justify-between gap-4 border-b border-border pl-4 pr-2",
                                    Children = [new UIText(title) { Class = "truncate text-[13px] font-medium text-secondary" }, close],
                                },
                                body,
                            ],
                        },
                    ],
                },
            ],
        };
    }
}

/// <summary>Lay out at the phone's logical size. Scale the rendered screen and its hit targets together.</summary>
internal sealed partial class GalleryPhonePreview : Component
{
    private const float ScreenWidth = 390;
    private const float ScreenHeight = 844;
    private readonly Ref<Element> _device = new();
    private readonly Ref<Element> _screen = new();
    private float _scale;

    public Node? Preview { get; set; }
    public bool Inset { get; set; }
    public bool Fullscreen { get; set; }

    private void Resize(float width, float height)
    {
        if (width <= 20 || height <= 0) return;
        float available = Fullscreen ? Math.Clamp(height - 108, 100, ScreenHeight)
            : Math.Clamp(height - 220, ScreenHeight * .8f, 760);
        float scale = Math.Min((width - 20) / ScreenWidth, available / ScreenHeight);
        if (Math.Abs(scale - _scale) < .0001f) return;
        _scale = scale;
        _device.Current?.SetStyleOverride("width", FormattableString.Invariant($"{ScreenWidth * scale + 20:0.##}px"));
        _device.Current?.SetStyleOverride("height", FormattableString.Invariant($"{ScreenHeight * scale + 20:0.##}px"));
        _screen.Current?.SetStyleOverride("transform", FormattableString.Invariant($"scale({scale:0.#####})"));
    }

    protected override Node Build()
    {
        var screen = new Div
        {
            Ref = _screen,
            Class = "flex w-[390px] h-[844px] shrink-0 flex-col overflow-y-auto overscroll-contain scrollbar-none "
                + (Inset ? "bg-surface-muted p-2" : "bg-surface p-6"),
            Style = !Inset && ArcThemeManager.Tokens is { IsDark: true, IsHighContrast: false }
                ? "transform-origin:top left;background-color:#141414"
                : "transform-origin:top left",
            Children = [new Div { Class = "my-auto flex w-full shrink-0 items-center justify-center", Children = [Preview!] }],
        };
        screen.Attributes["data-slot"] = "gallery-phone-screen";
        var device = new Div
        {
            Ref = _device,
            Class = "flex h-[864px] w-[410px] shrink-0 flex-col overflow-hidden rounded-[46px] border border-border bg-surface"
                + (Fullscreen ? " shadow-floating" : ""),
            Style = "padding:9px",
            Children =
            [
                new Div
                {
                    Class = "relative flex h-full w-full min-w-0 overflow-hidden rounded-[36px] border-border",
                    Children = [screen],
                },
            ],
        };
        device.Attributes["data-slot"] = "gallery-phone";
        return new Div
        {
            Class = "relative my-auto flex w-full min-w-0 shrink-0 items-center justify-center overflow-hidden",
            Children =
            [
                new DrawingSurface(static _ => { })
                {
                    Class = "pointer-events-none absolute top-0 left-0 h-screen w-full",
                    OnContentBoxChanged = (box, _) => Resize(box.Width, box.Height),
                },
                device,
            ],
        };
    }
}
