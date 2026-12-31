using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Threading.Tasks;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Threading;
using AwAUI.UI;
using ArcButton = AwA.Arc.Button;
using UIButton = AwAUI.UI.Button;
using UIImage = AwAUI.UI.Image;
using UIInput = AwAUI.UI.Input;
using UILabel = AwAUI.UI.Label;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Blocks;

/// <summary>Attribution details for the testimonial shown on the glass panel of <see cref="GlassSplitSignIn"/>.</summary>
public sealed record GlassSplitAuthor(string Name, string Role, string? Avatar = null);

/// <summary>Email and password credentials submitted by <see cref="GlassSplitSignIn"/>.</summary>
public sealed record GlassSplitCredentials(string Email, string Password);

/// <summary>Optional light and dark portrait image paths overriding the procedural Cycles glass artwork.</summary>
public sealed record GlassSplitImage(string Light, string Dark);

/// <summary>
/// Official Arc UI split sign-in card pairing a Cycles-inspired fanned clear glass panes visual
/// (rendered procedurally on <see cref="DrawingSurface"/> or via custom light/dark image override)
/// and calm lower-left testimonial beside a complete email, password, and OAuth sign-in form.
/// </summary>
[SuppressMessage("Design", "CA1001:Types that own disposable fields should be disposable", Justification = "Timers and artwork are disposed in Component.OnUnmount.")]
public sealed partial class GlassSplitSignIn : Component
{
    private const int SimulatedSignInDelayMs = 900;
    private const int SimulatedProviderDelayMs = 650;
    private const int StageExitDurationFullMs = 170;
    private const int StageExitDurationReducedMs = 135;
    private const int TickStartDelayMs = 90;
    private static readonly TimeSpan FrameStep = TimeSpan.FromMilliseconds(16);
    private static readonly TimeSpan ArtworkSettleDelay = TimeSpan.FromMilliseconds(250);
    private const int MaxArtworkPixels = 1536 * 1024; // One RGBA bitmap, at most 6 MiB.

    private readonly string _idPrefix = BlockParts.NextId("arc-glass-split");
    private readonly Ref<Element> _artworkSurfaceRef = new();
    private readonly Ref<Element> _tickSurfaceRef = new();
    private readonly Ref<Element> _emailInputRef = new();
    private readonly Ref<Element> _passwordInputRef = new();

    private readonly State<string> _email = new("");
    private readonly State<string> _password = new("");
    private readonly State<bool> _showPassword = new(false);
    private readonly State<string?> _emailError = new((string?)null);
    private readonly State<string?> _passwordError = new((string?)null);
    private readonly State<bool> _submitting = new(false);
    private readonly State<string?> _busyProvider = new((string?)null);
    private readonly State<string?> _signedInTarget = new((string?)null);
    private readonly State<string?> _resetSentMessage = new((string?)null);
    private readonly State<int> _stageGen = new(0);
    private readonly State<bool> _stageExiting = new(false);

    private bool _emailEdited;
    private string _lastEmailErrorText = "";
    private string _lastPasswordErrorText = "";
    private bool _exitingWasSignedIn;
    private string? _exitingSignedInTarget;
    private int _requestSeq;

    private bool _lastThemeDark;
    private int _artworkPaintVersion;
    private Bitmap? _artworkBitmap;
    private IDisposable? _artworkTimer;
    private (float Width, float Height, float Scale, bool Dark) _artworkKey;
    private Action<DrawingSurfacePaintContext>? _paintArtworkDelegate;

    // Retained DrawingSurface animation state for signed-in hairline-ring checkmark
    private Action<DrawingSurfacePaintContext>? _paintTickDelegate;
    private Action? _tickStepAction;
    private UIClock? _tickClock;
    private IDisposable? _tickTimer;
    private TimeSpan _tickStart;
    private double _tickProgress = 1.0;
    private int _tickPaintVersion;

    private IDisposable? _stageExitTimer;
    private IDisposable? _simulatedTimer;

    /// <summary>Initializes a new <see cref="GlassSplitSignIn"/> block with default Halden sample content.</summary>
    public GlassSplitSignIn()
    {
    }

    /// <summary>Product name shown beside the mark, in the footnote, and in signed-in confirmation.</summary>
    public string Brand { get; set; } = "Halden";

    /// <summary>Optional custom brand mark. Defaults to the Halden layered-panes SVG mark.</summary>
    public Node? Logo { get; set; }

    /// <summary>Primary form heading (28px display scale).</summary>
    public string Title { get; set; } = "Sign in to Halden";

    /// <summary>Concise subtitle displayed beneath the heading; null or empty hides it.</summary>
    public string? Description { get; set; } = "Welcome back. Pick up where your team left off.";

    /// <summary>Initial prefilled email for a returning user. Pass an empty string for a blank field.</summary>
    public string DefaultEmail { get; set; } = "maya@northwind.com";

    /// <summary>Ordered provider identifiers (e.g. <c>google</c>, <c>github</c>). Pass an empty list to hide providers and divider.</summary>
    public IReadOnlyList<string> Providers { get; set; } = ["google", "github"];

    /// <summary>Testimonial displayed over the calm lower-left of the glass panel from 760px; null or empty hides it.</summary>
    public string? Quote { get; set; } = "We moved four teams onto Halden in a week. Reviews that took days now close before lunch.";

    /// <summary>Controls whether the testimonial overlay is shown on wide viewports.</summary>
    public bool ShowQuote { get; set; } = true;

    /// <summary>Author attribution displayed beneath <see cref="Quote"/>.</summary>
    public GlassSplitAuthor? Author { get; set; } = new("Sofia Ramirez", "Head of Product, Northwind");

    /// <summary>
    /// Async sign-in callback invoked after client validation passes. Throw an exception to display its message under Password.
    /// When null, simulates a 0.9s request rejecting <c>"password"</c> and accepting any 8+ character password.
    /// </summary>
    public Func<GlassSplitCredentials, Task>? OnSignIn { get; set; }

    /// <summary>
    /// Async OAuth provider callback. Throw an exception to display its message under Password.
    /// When null, simulates a brief provider sign-in flow showing a spinner on the active button while disabling sibling actions.
    /// </summary>
    public Func<string, Task>? OnProvider { get; set; }

    /// <summary>Invoked when the user clicks <c>Forgot password?</c>; the polite footnote confirms a reset link was sent.</summary>
    public Action? OnForgotPassword { get; set; }

    /// <summary>Invoked when the user clicks <c>Create an account</c> in the footnote.</summary>
    public Action? OnCreateAccount { get; set; }

    /// <summary>Optional custom light/dark portrait image override. When null, renders procedural Cycles-inspired glass panes.</summary>
    public GlassSplitImage? Image { get; set; }

    /// <summary>Additional Tailwind classes merged onto the root section.</summary>
    public string? Class { get; set; }

    /// <summary>Extra attributes forwarded to the root section element.</summary>
    [CaptureUnmatchedAttributes]
    public AttributeDictionary? Rest { get; set; }

    internal double TickProgress => _tickProgress;
    internal bool IsTickAnimating => _tickTimer is not null;

    protected override void OnUnmount()
    {
        ClearArtworkCache();
        _requestSeq++;
        _unmountCts?.Cancel();
        _unmountCts?.Dispose();
        _unmountCts = null;
        StopTickLoop();
        _stageExitTimer?.Dispose();
        _stageExitTimer = null;
        _simulatedTimer?.Dispose();
        _simulatedTimer = null;
        _paintArtworkDelegate = null;
        _paintTickDelegate = null;
        _tickStepAction = null;
    }

    private System.Threading.CancellationTokenSource? _unmountCts;

    private System.Threading.CancellationToken GetUnmountToken()
        => (_unmountCts ??= new System.Threading.CancellationTokenSource()).Token;

    protected override Node Build()
    {
        var tokens = ArcThemeManager.Tokens;
        var motion = tokens.MotionLevel;
        bool isDark = tokens.IsDark;

        if (_lastThemeDark != isDark)
        {
            _lastThemeDark = isDark;
            _artworkPaintVersion++;
            _tickPaintVersion++;
        }

        string emailValue = _emailEdited ? _email.Value : (DefaultEmail ?? "");
        string passwordValue = _password.Value;
        bool showPassword = _showPassword.Value;
        string? emailError = _emailError.Value;
        string? passwordError = _passwordError.Value;
        bool submitting = _submitting.Value;
        string? busyProvider = _busyProvider.Value;
        string? signedInTarget = _signedInTarget.Value;
        string? resetSentMessage = _resetSentMessage.Value;
        int stageGen = _stageGen.Value;
        bool stageExiting = _stageExiting.Value;

        bool isSignedIn = !string.IsNullOrEmpty(signedInTarget);
        bool isBusy = submitting || busyProvider is not null;

        if (!string.IsNullOrEmpty(emailError)) _lastEmailErrorText = emailError;
        if (!string.IsNullOrEmpty(passwordError)) _lastPasswordErrorText = passwordError;

        var mediaPanel = BuildMediaPanel(isDark);
        var sidePanel = BuildSidePanel(
            emailValue,
            passwordValue,
            showPassword,
            emailError,
            passwordError,
            submitting,
            busyProvider,
            isBusy,
            isSignedIn,
            signedInTarget,
            resetSentMessage,
            stageGen,
            stageExiting,
            motion);

        string? announcement = isSignedIn
            ? "Signed in as " + signedInTarget
            : !string.IsNullOrEmpty(emailError)
                ? emailError
                : !string.IsNullOrEmpty(passwordError)
                    ? passwordError
                    : resetSentMessage;

        var shell = new Div
        {
            Class = "mx-auto grid w-full max-w-[1200px] rounded-surface border border-border bg-surface p-2 shadow-resting @max-[759px]:grid-cols-1 @[760px]:min-h-[720px] @[760px]:grid-cols-2",
            Children = [mediaPanel, sidePanel],
        };
        shell.Attributes["data-slot"] = "arc-glass-split-shell";

        var root = new Div
        {
            Role = Role.Region,
            Children =
            [
                shell,
                new BlockAnnouncer { Message = announcement },
            ],
        };
        root.Attributes["aria-label"] = string.IsNullOrWhiteSpace(Title) ? "Sign in" : Title;

        return BlockParts.Style(
            root,
            "arc-block-glass-split-signin",
            "@container w-full bg-background text-foreground @max-[759px]:px-4 @max-[759px]:py-6 @[760px]:p-10",
            Class,
            Rest);
    }

    private Div BuildMediaPanel(bool isDark)
    {
        var mediaChildren = new NodeList();
        string? customImageSrc = ResolveCustomImage(isDark);

        if (!string.IsNullOrEmpty(customImageSrc))
        {
            ClearArtworkCache();
            var img = new UIImage
            {
                Source = customImageSrc,
                Alt = string.Empty,
                Class = "pointer-events-none absolute inset-0 block size-full select-none object-cover @max-[759px]:[object-position:100%_34%] @[760px]:[object-position:100%_0]",
            };
            img.Attributes["data-slot"] = "arc-glass-split-image";
            img.Attributes["aria-hidden"] = "true";
            mediaChildren.Add(img);
        }
        else
        {
            _paintArtworkDelegate ??= PaintArtworkSurface;
            var artwork = new DrawingSurface(_paintArtworkDelegate)
            {
                Key = "arc-glass-split-artwork-surface",
                Ref = _artworkSurfaceRef,
                PaintVersion = _artworkPaintVersion,
                AlwaysRepaint = false,
                ClipToBounds = true,
                Class = "pointer-events-none absolute inset-0 block size-full select-none",
            };
            artwork.Attributes["data-slot"] = "arc-glass-split-artwork";
            artwork.Attributes["aria-hidden"] = "true";
            mediaChildren.Add(artwork);
        }

        if (ShowQuote && !string.IsNullOrWhiteSpace(Quote))
        {
            mediaChildren.Add(BuildTestimonial());
        }

        var media = new Div
        {
            Class = "relative overflow-hidden bg-surface-muted @max-[759px]:h-[112px] @[760px]:h-auto @[760px]:min-h-full",
            Style = "border-radius: calc(var(--arc-radius-surface) - 8px); isolation: isolate;",
            Children = mediaChildren,
        };
        media.Attributes["data-slot"] = "arc-glass-split-media";
        return media;
    }

    private Div BuildTestimonial()
    {
        var quoteChildren = new NodeList
        {
            new Div
            {
                Class = "text-lg font-normal leading-[1.45] tracking-[-0.015em] text-foreground",
                Children = [new UIText(Quote!)],
            },
        };

        if (Author is { } author)
        {
            Node avatarNode;
            if (!string.IsNullOrWhiteSpace(author.Avatar) && LooksLikeImageUrl(author.Avatar))
            {
                avatarNode = new UIImage
                {
                    Source = author.Avatar,
                    Alt = string.Empty,
                    Width = 32f,
                    Height = 32f,
                    Class = "block size-8 shrink-0 rounded-pill object-cover",
                };
            }
            else
            {
                string initials = !string.IsNullOrWhiteSpace(author.Avatar) && author.Avatar.Length <= 3
                    ? author.Avatar.ToUpperInvariant()
                    : BlockParts.InitialsOf(author.Name);

                var badge = new Div
                {
                    Class = "flex size-8 shrink-0 items-center justify-center rounded-pill border border-border bg-surface/85 text-xs font-medium text-foreground shadow-resting",
                    Children = [new UIText(initials)],
                };
                badge.Attributes["aria-hidden"] = "true";
                avatarNode = badge;
            }

            var authorMeta = new Div
            {
                Class = "flex min-w-0 flex-col",
                Children =
                [
                    new Span { Class = "text-sm font-medium leading-[1.35] text-foreground", Children = [new UIText(author.Name)] },
                    new Span { Class = "text-sm leading-[1.35] text-secondary", Children = [new UIText(author.Role)] },
                ],
            };

            quoteChildren.Add(new Div
            {
                Class = "flex items-center gap-3",
                Children = [avatarNode, authorMeta],
            });
        }

        var quoteBox = new Div
        {
            Class = "@max-[759px]:hidden @[760px]:flex absolute right-10 bottom-10 left-10 z-10 max-w-[264px] flex-col gap-5",
            Children = quoteChildren,
        };
        quoteBox.Attributes["data-slot"] = "arc-glass-split-quote";
        return quoteBox;
    }

    private Div BuildSidePanel(
        string emailValue,
        string passwordValue,
        bool showPassword,
        string? emailError,
        string? passwordError,
        bool submitting,
        string? busyProvider,
        bool isBusy,
        bool isSignedIn,
        string? signedInTarget,
        string? resetSentMessage,
        int stageGen,
        bool stageExiting,
        ArcMotionLevel motion)
    {
        var brandRow = new Div
        {
            Class = "flex h-8 items-center gap-2 text-base font-medium tracking-[-0.02em] text-foreground",
            Children =
            [
                Logo ?? BlockParts.Glyph(GlassSplitMarks.Halden, "size-5 shrink-0 pointer-events-none"),
                new Span { Children = [new UIText(Brand)] },
            ],
        };
        brandRow.Attributes["data-slot"] = "arc-glass-split-brand";

        Node activeStageContent = isSignedIn
            ? BuildSignedInView(signedInTarget!, motion)
            : BuildFormView(
                emailValue,
                passwordValue,
                showPassword,
                emailError,
                passwordError,
                submitting,
                busyProvider,
                isBusy,
                resetSentMessage);

        string? enterAnimClass = stageGen > 0
            ? motion switch
            {
                ArcMotionLevel.Full => "arc-glass-split-stage-in",
                ArcMotionLevel.Reduced => "arc-glass-split-stage-fade-in",
                _ => null,
            }
            : null;

        string? exitAnimClass = stageExiting && motion != ArcMotionLevel.Off
            ? motion == ArcMotionLevel.Full
                ? "arc-glass-split-stage-out"
                : "arc-glass-split-stage-fade-out"
            : null;

        var stageChildren = new NodeList();
        if (stageExiting && exitAnimClass is not null)
        {
            Node outgoingContent = _exitingWasSignedIn
                ? BuildSignedInView(_exitingSignedInTarget ?? "", ArcMotionLevel.Off, interactive: false)
                : BuildFormView(
                    emailValue,
                    passwordValue,
                    showPassword,
                    emailError,
                    passwordError,
                    submitting: false,
                    busyProvider: null,
                    isBusy: true,
                    resetSentMessage: null);

            var outgoingWrap = new Div
            {
                Key = FormattableString.Invariant($"stage-out-{stageGen}"),
                Class = BlockParts.Cn("pointer-events-none absolute inset-x-0 top-0 w-full select-none", exitAnimClass),
                Children = [outgoingContent],
            };
            outgoingWrap.Attributes["aria-hidden"] = "true";
            stageChildren.Add(outgoingWrap);
        }

        var incomingWrap = new Div
        {
            Key = FormattableString.Invariant($"stage-in-{stageGen}-{(isSignedIn ? "done" : "form")}"),
            Class = BlockParts.Cn("w-full", enterAnimClass),
            Children = [activeStageContent],
        };
        stageChildren.Add(incomingWrap);

        var stage = new Div
        {
            Class = "relative mx-auto flex w-full max-w-[360px] flex-col justify-center",
            Children = stageChildren,
        };
        stage.Attributes["data-slot"] = "arc-glass-split-stage";

        var stageHost = new Div
        {
            Class = "flex min-w-0 flex-1 items-center justify-center",
            Children = [stage],
        };

        var legal = new Div
        {
            Class = "text-center text-xs leading-4 text-muted",
            Children = [new UIText("By continuing you agree to the Terms and Privacy policy.")],
        };
        legal.Attributes["data-slot"] = "arc-glass-split-legal";

        var side = new Div
        {
            Class = "flex min-w-0 flex-col justify-between gap-8 pt-6 @max-[759px]:px-3 @max-[759px]:pb-3 @[760px]:px-10 @[760px]:pb-4 @[1080px]:px-16",
            Children = [brandRow, stageHost, legal],
        };
        side.Attributes["data-slot"] = "arc-glass-split-side";
        return side;
    }

    private Div BuildFormView(
        string emailValue,
        string passwordValue,
        bool showPassword,
        string? emailError,
        string? passwordError,
        bool submitting,
        string? busyProvider,
        bool isBusy,
        string? resetSentMessage)
    {
        var nodes = new NodeList
        {
            new Div
            {
                Class = "text-[28px] font-medium leading-[1.18] tracking-[-0.025em] text-foreground",
                Children = [new UIText(Title)],
            },
        };

        if (!string.IsNullOrWhiteSpace(Description))
        {
            nodes.Add(new Div
            {
                Class = "mt-2 text-[15px] leading-relaxed text-secondary",
                Children = [new UIText(Description!)],
            });
        }

        // OAuth provider buttons + divider (hidden when Providers is empty)
        bool hasProviders = Providers is { Count: > 0 };
        if (hasProviders)
        {
            var providerButtons = new NodeList();
            for (int i = 0; i < Providers.Count; i++)
            {
                string rawProvider = Providers[i];
                if (string.IsNullOrWhiteSpace(rawProvider)) continue;
                string providerKey = rawProvider.Trim().ToLowerInvariant();
                bool isThisBusy = string.Equals(busyProvider, providerKey, StringComparison.Ordinal);

                var btnChildren = new NodeList();
                if (string.Equals(providerKey, "google", StringComparison.Ordinal))
                {
                    btnChildren.Add(BlockParts.Glyph(GlassSplitMarks.Google, "size-4 shrink-0 pointer-events-none"));
                }
                else if (string.Equals(providerKey, "github", StringComparison.Ordinal))
                {
                    btnChildren.Add(BlockParts.Glyph(GlassSplitMarks.GitHub, "size-4 shrink-0 pointer-events-none"));
                }
                btnChildren.Add(new UIText(FormatProviderLabel(providerKey)));

                var providerBtn = new ArcButton
                {
                    Key = "provider-" + providerKey,
                    Variant = ButtonVariant.Secondary,
                    Size = ControlSize.Large,
                    IsLoading = isThisBusy,
                    Disabled = isBusy && !isThisBusy,
                    Class = "w-full",
                    OnClick = _ => InvokeProvider(providerKey),
                    Children = btnChildren,
                    Rest = new AttributeDictionary
                    {
                        ["data-provider"] = providerKey,
                    },
                };
                providerButtons.Add(providerBtn);
            }

            if (providerButtons.Count > 0)
            {
                var providerGrid = new Div
                {
                    Class = providerButtons.Count == 1
                        ? "mt-7 grid grid-cols-1 gap-2"
                        : "mt-7 grid grid-cols-2 gap-2",
                    Children = providerButtons,
                };
                providerGrid.Attributes["data-slot"] = "arc-glass-split-providers";
                providerGrid.Attributes["data-count"] = providerButtons.Count.ToString(CultureInfo.InvariantCulture);
                nodes.Add(providerGrid);

                var divider = new Div
                {
                    Role = Role.Separator,
                    Class = "my-6 flex items-center gap-3 text-xs text-muted",
                    Children =
                    [
                        new Div { Class = "h-px flex-1 bg-border" },
                        new Span { Children = [new UIText("or continue with email")] },
                        new Div { Class = "h-px flex-1 bg-border" },
                    ],
                };
                divider.Attributes["data-slot"] = "arc-glass-split-divider";
                nodes.Add(divider);
            }
            else
            {
                hasProviders = false;
            }
        }

        string emailId = _idPrefix + "-email";
        string emailErrId = _idPrefix + "-email-error";
        string passwordId = _idPrefix + "-password";
        string passwordErrId = _idPrefix + "-password-error";

        // Email field
        var emailLabel = new UILabel
        {
            For = emailId,
            Class = "text-sm font-medium leading-5 text-foreground select-none",
            OnClick = _ => _emailInputRef.Current?.Focus(),
            Children = [new UIText("Email")],
        };

        var emailInput = new UIInput
        {
            Id = emailId,
            Ref = _emailInputRef,
            Value = emailValue,
            InputType = "email",
            Placeholder = "you@company.com",
            Disabled = isBusy,
            Class = "arc-glass-split-input",
            OnInput = e => HandleEmailInput(e.Value),
            OnSubmit = _ => Submit(),
        };
        emailInput.Attributes["data-slot"] = "arc-glass-split-email-input";
        emailInput.Attributes["autocomplete"] = "email";
        emailInput.Attributes["inputmode"] = "email";
        emailInput.Attributes["spellcheck"] = "false";
        if (!string.IsNullOrEmpty(emailError))
        {
            emailInput.Attributes["aria-invalid"] = "true";
            emailInput.Attributes["aria-describedby"] = emailErrId;
        }

        var emailField = new Div
        {
            Class = "flex flex-col gap-2",
            Children =
            [
                emailLabel,
                emailInput,
                BuildInlineErrorSlot(emailErrId, emailError, _lastEmailErrorText),
            ],
        };
        emailField.Attributes["data-slot"] = "arc-glass-split-email-field";

        // Password field
        var passwordLabel = new UILabel
        {
            For = passwordId,
            Class = "text-sm font-medium leading-5 text-foreground select-none",
            OnClick = _ => _passwordInputRef.Current?.Focus(),
            Children = [new UIText("Password")],
        };

        var forgotBtn = new UIButton
        {
            Disabled = isBusy,
            Class = "arc-glass-split-link border-0 bg-transparent p-0 text-sm font-medium text-foreground cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring rounded-[4px] disabled:opacity-50 disabled:cursor-not-allowed",
            OnClick = _ => HandleForgotPassword(),
            Children = [new UIText("Forgot password?")],
        };
        forgotBtn.Attributes["type"] = "button";
        forgotBtn.Attributes["data-slot"] = "arc-glass-split-forgot";

        var passwordLabelRow = new Div
        {
            Class = "flex items-center justify-between gap-3",
            Children = [passwordLabel, forgotBtn],
        };

        var passwordInput = new UIInput
        {
            Id = passwordId,
            Ref = _passwordInputRef,
            Value = passwordValue,
            InputType = showPassword ? "text" : "password",
            Placeholder = "At least 8 characters",
            Disabled = isBusy,
            Class = "arc-glass-split-input pr-12",
            OnInput = e => HandlePasswordInput(e.Value),
            OnSubmit = _ => Submit(),
        };
        passwordInput.Attributes["data-slot"] = "arc-glass-split-password-input";
        passwordInput.Attributes["autocomplete"] = "current-password";
        if (!string.IsNullOrEmpty(passwordError))
        {
            passwordInput.Attributes["aria-invalid"] = "true";
            passwordInput.Attributes["aria-describedby"] = passwordErrId;
        }

        var revealIconSwap = new ArcBlurSwap
        {
            Key = "password-eye-swap",
            ContentKey = showPassword ? "eye-off" : "eye",
            Mode = ArcSwapMode.Pop,
            Content = BlockParts.Glyph(showPassword ? ArcIcons.EyeOff : ArcIcons.Eye, "size-4 pointer-events-none"),
        };

        var revealBtn = new UIButton
        {
            Disabled = isBusy,
            Class = "arc-glass-split-reveal absolute top-[7px] right-[7px] z-10 flex size-9 items-center justify-center rounded-[calc(var(--arc-radius-control)-4px)] border-0 bg-transparent p-0 text-secondary hover:bg-surface-muted hover:text-foreground cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring disabled:opacity-50 disabled:cursor-not-allowed",
            OnClick = _ => TogglePasswordVisibility(),
            Children = [revealIconSwap],
        };
        revealBtn.Attributes["type"] = "button";
        revealBtn.Attributes["data-slot"] = "arc-glass-split-password-toggle";
        revealBtn.Attributes["aria-pressed"] = showPassword ? "true" : "false";
        revealBtn.Attributes["aria-label"] = showPassword ? "Hide password" : "Show password";
        revealBtn.Attributes["aria-controls"] = passwordId;

        var passwordInputWrap = new Div
        {
            Class = "relative w-full",
            Children = [passwordInput, revealBtn],
        };

        var passwordField = new Div
        {
            Class = "flex flex-col gap-2",
            Children =
            [
                passwordLabelRow,
                passwordInputWrap,
                BuildInlineErrorSlot(passwordErrId, passwordError, _lastPasswordErrorText),
            ],
        };
        passwordField.Attributes["data-slot"] = "arc-glass-split-password-field";

        var submitBtn = new ArcButton
        {
            Variant = ButtonVariant.Primary,
            Size = ControlSize.Large,
            IsLoading = submitting,
            Disabled = isBusy && !submitting,
            Class = "mt-2 w-full",
            OnClick = _ => Submit(),
            Children = [new UIText("Sign in")],
            Rest = new AttributeDictionary
            {
                ["type"] = "submit",
                ["data-glass-split-action"] = "submit",
            },
        };

        var formStack = new Div
        {
            Class = hasProviders ? "flex flex-col gap-4" : "mt-7 flex flex-col gap-4",
            Children = [emailField, passwordField, submitBtn],
        };
        formStack.Attributes["data-slot"] = "arc-glass-split-form";
        nodes.Add(formStack);

        // Polite live footnote (Create account link OR Reset link confirmation)
        Node footnoteContent;
        if (!string.IsNullOrEmpty(resetSentMessage))
        {
            footnoteContent = new Span
            {
                Class = "inline-flex items-center justify-center gap-2 text-foreground",
                Children =
                [
                    BlockParts.Glyph(ArcIcons.Check, "size-4 text-success shrink-0 pointer-events-none"),
                    new UIText(resetSentMessage),
                ],
            };
        }
        else
        {
            var createBtn = new UIButton
            {
                Disabled = isBusy,
                Class = "arc-glass-split-link border-0 bg-transparent p-0 text-sm font-medium text-foreground cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring rounded-[4px] disabled:opacity-50 disabled:cursor-not-allowed",
                OnClick = _ => OnCreateAccount?.Invoke(),
                Children = [new UIText("Create an account")],
            };
            createBtn.Attributes["type"] = "button";
            createBtn.Attributes["data-slot"] = "arc-glass-split-create-account";

            footnoteContent = new Span
            {
                Class = "inline-flex items-center justify-center gap-1 flex-wrap",
                Children =
                [
                    new UIText("New to " + Brand + "? "),
                    createBtn,
                ],
            };
        }

        var footnote = new Div
        {
            Class = "mt-6 flex min-h-5 items-center justify-center text-center text-sm leading-5 text-secondary",
            Children =
            [
                new ArcBlurSwap
                {
                    Key = "footnote-swap",
                    ContentKey = string.IsNullOrEmpty(resetSentMessage) ? "create" : "reset",
                    Mode = ArcSwapMode.BlurSwap,
                    Content = footnoteContent,
                },
            ],
        };
        footnote.Attributes["data-slot"] = "arc-glass-split-footnote";
        footnote.Attributes["aria-live"] = "polite";
        nodes.Add(footnote);

        var wrap = new Div
        {
            Class = "flex w-full flex-col",
            Children = nodes,
        };
        wrap.Attributes["data-slot"] = "arc-glass-split-form-wrap";
        return wrap;
    }

    private Div BuildSignedInView(string target, ArcMotionLevel motion, bool interactive = true)
    {
        _paintTickDelegate ??= PaintTickSurface;
        var tickSurface = new DrawingSurface(_paintTickDelegate)
        {
            Key = interactive ? "arc-glass-split-tick-surface" : "arc-glass-split-tick-exit",
            Ref = interactive ? _tickSurfaceRef : null,
            Width = 48f,
            Height = 48f,
            PaintVersion = _tickPaintVersion,
            AlwaysRepaint = false,
            ClipToBounds = false,
            Class = "mb-6 block shrink-0 pointer-events-none",
        };
        tickSurface.Attributes["data-slot"] = "arc-glass-split-tick";
        tickSurface.Attributes["aria-hidden"] = "true";

        var signedInHeading = new Div
        {
            Class = "text-[28px] font-medium leading-[1.18] tracking-[-0.025em] text-foreground",
            Children = [new UIText("You're signed in")],
        };

        var signedInDesc = new Div
        {
            Class = "mt-2 text-[15px] leading-relaxed text-secondary",
            Children =
            [
                new UIText("Signed in as "),
                new Span { Class = "font-medium text-foreground", Children = [new UIText(target)] },
                new UIText(" to " + Brand + "."),
            ],
        };

        var resetBtn = new ArcButton
        {
            Variant = ButtonVariant.Secondary,
            Size = ControlSize.Large,
            Disabled = !interactive,
            Class = "mt-8 w-full",
            OnClick = _ => ResetSignIn(),
            Children = [new UIText("Sign out / Try again")],
            Rest = new AttributeDictionary
            {
                ["data-glass-split-action"] = "reset",
            },
        };

        var done = new Div
        {
            Class = "flex w-full flex-col items-start",
            Children = [tickSurface, signedInHeading, signedInDesc, resetBtn],
        };
        done.Attributes["data-slot"] = "arc-glass-split-signed-in";
        done.Attributes["role"] = "status";
        done.Attributes["aria-live"] = "polite";
        done.Attributes["data-motion"] = motion.ToString().ToLowerInvariant();
        return done;
    }

    private static Div BuildInlineErrorSlot(string errorId, string? activeError, string cachedText)
    {
        bool open = !string.IsNullOrEmpty(activeError);
        string text = open ? activeError! : cachedText;

        var inner = new Div
        {
            Class = "flex items-start gap-2 pt-0.5 text-sm leading-[18px] text-danger",
            Children =
            [
                BlockParts.Glyph(ArcIcons.CircleAlert, "mt-0.5 size-3.5 shrink-0 pointer-events-none"),
                new Span { Children = [new UIText(text)] },
            ],
        };
        inner.Attributes["data-slot"] = "arc-glass-split-error";

        var slot = new Div
        {
            Id = errorId,
            Class = "-mt-1 w-full",
            Children =
            [
                new ArcSpringDisclosure
                {
                    Key = errorId + "-disclosure",
                    IsOpen = open,
                    Spring = open ? ArcSpring.Smooth : ArcSpring.Quick,
                    Children = [inner],
                },
            ],
        };
        slot.Attributes["aria-live"] = "polite";
        return slot;
    }

    // ------------------------------------------------------------------ Interactions

    private void HandleEmailInput(string value)
    {
        _emailEdited = true;
        _email.Value = value;
        if (_emailError.Peek() is not null)
        {
            _emailError.Value = null;
        }
        if (_resetSentMessage.Peek() is not null)
        {
            _resetSentMessage.Value = null;
        }
    }

    private void HandlePasswordInput(string value)
    {
        _password.Value = value;
        if (_passwordError.Peek() is not null)
        {
            _passwordError.Value = null;
        }
    }

    private void TogglePasswordVisibility()
    {
        if (_submitting.Peek() || _busyProvider.Peek() is not null) return;
        _showPassword.Value = !_showPassword.Peek();
    }

    private void HandleForgotPassword()
    {
        if (_submitting.Peek() || _busyProvider.Peek() is not null) return;
        OnForgotPassword?.Invoke();
        string currentEmail = (_emailEdited ? _email.Peek() : (DefaultEmail ?? "")).Trim();
        _resetSentMessage.Value = !string.IsNullOrEmpty(currentEmail) && IsValidEmail(currentEmail)
            ? "Reset link sent to " + currentEmail + "."
            : "Reset link sent. Check your inbox.";
    }

    private void Submit()
    {
        if (_submitting.Peek() || _busyProvider.Peek() is not null) return;

        string email = (_emailEdited ? _email.Peek() : (DefaultEmail ?? "")).Trim();
        string password = _password.Peek();

        string? emailErr = ValidateEmail(email);
        string? passwordErr = ValidatePassword(password);

        if (emailErr is not null || passwordErr is not null)
        {
            _emailError.Value = emailErr;
            _passwordError.Value = passwordErr;
            if (emailErr is not null)
            {
                _emailInputRef.Current?.Focus();
            }
            else
            {
                _passwordInputRef.Current?.Focus();
            }
            return;
        }

        _emailError.Value = null;
        _passwordError.Value = null;
        _resetSentMessage.Value = null;
        _submitting.Value = true;

        int seq = ++_requestSeq;

        if (OnSignIn is { } customHandler)
        {
            IDispatcher? dispatcher = Root?.Host?.Dispatcher ?? Reactive.CurrentThreadDispatcher;
            _ = RunCustomSignInAsync(customHandler, new GlassSplitCredentials(email, password), seq, dispatcher);
            return;
        }

        // Default simulated 0.9s async sign-in (uses UIClock when available for deterministic testing)
        _simulatedTimer?.Dispose();
        if (Root?.Clock is { } clock)
        {
            _simulatedTimer = clock.Schedule(TimeSpan.FromMilliseconds(SimulatedSignInDelayMs), () =>
            {
                _simulatedTimer = null;
                CompleteSimulatedSignIn(email, password, seq);
            });
        }
        else
        {
            IDispatcher? dispatcher = Root?.Host?.Dispatcher ?? Reactive.CurrentThreadDispatcher;
            _ = RunFallbackSimulatedSignInAsync(email, password, seq, dispatcher);
        }
    }

    private void CompleteSimulatedSignIn(string email, string password, int seq)
    {
        if (!IsMounted || seq != _requestSeq) return;
        _submitting.Value = false;

        if (string.Equals(password, "password", StringComparison.Ordinal))
        {
            _passwordError.Value = "That email and password don't match.";
            _passwordInputRef.Current?.Focus();
            return;
        }

        TransitionToSignedIn(email);
    }

    private async Task RunFallbackSimulatedSignInAsync(string email, string password, int seq, IDispatcher? dispatcher)
    {
        try
        {
            await Task.Delay(SimulatedSignInDelayMs, GetUnmountToken()).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            return;
        }
        Dispatch(dispatcher, () => CompleteSimulatedSignIn(email, password, seq));
    }

    private async Task RunCustomSignInAsync(
        Func<GlassSplitCredentials, Task> handler,
        GlassSplitCredentials credentials,
        int seq,
        IDispatcher? dispatcher)
    {
        string? error = null;
#pragma warning disable CA1031
        try
        {
            var task = handler(credentials);
            if (task is not null)
            {
                await task;
            }
        }
        catch (Exception ex)
        {
            error = string.IsNullOrWhiteSpace(ex.Message) ? "Unable to sign in. Please try again." : ex.Message;
        }
#pragma warning restore CA1031

        Dispatch(dispatcher, () =>
        {
            if (!IsMounted || seq != _requestSeq) return;
            _submitting.Value = false;
            if (error is not null)
            {
                _passwordError.Value = error;
                _passwordInputRef.Current?.Focus();
                return;
            }
            TransitionToSignedIn(credentials.Email);
        });
    }

    private void InvokeProvider(string providerKey)
    {
        if (_submitting.Peek() || _busyProvider.Peek() is not null) return;

        _emailError.Value = null;
        _passwordError.Value = null;
        _resetSentMessage.Value = null;
        _busyProvider.Value = providerKey;

        int seq = ++_requestSeq;
        string displayLabel = FormatProviderLabel(providerKey);

        if (OnProvider is { } customProvider)
        {
            IDispatcher? dispatcher = Root?.Host?.Dispatcher ?? Reactive.CurrentThreadDispatcher;
            _ = RunCustomProviderAsync(customProvider, providerKey, displayLabel, seq, dispatcher);
            return;
        }

        _simulatedTimer?.Dispose();
        if (Root?.Clock is { } clock)
        {
            _simulatedTimer = clock.Schedule(TimeSpan.FromMilliseconds(SimulatedProviderDelayMs), () =>
            {
                _simulatedTimer = null;
                if (!IsMounted || seq != _requestSeq) return;
                _busyProvider.Value = null;
                TransitionToSignedIn(displayLabel);
            });
        }
        else
        {
            IDispatcher? dispatcher = Root?.Host?.Dispatcher ?? Reactive.CurrentThreadDispatcher;
            _ = RunFallbackSimulatedProviderAsync(displayLabel, seq, dispatcher);
        }
    }

    private async Task RunFallbackSimulatedProviderAsync(string displayLabel, int seq, IDispatcher? dispatcher)
    {
        try
        {
            await Task.Delay(SimulatedProviderDelayMs, GetUnmountToken()).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            return;
        }
        Dispatch(dispatcher, () =>
        {
            if (!IsMounted || seq != _requestSeq) return;
            _busyProvider.Value = null;
            TransitionToSignedIn(displayLabel);
        });
    }

    private async Task RunCustomProviderAsync(
        Func<string, Task> handler,
        string providerKey,
        string displayLabel,
        int seq,
        IDispatcher? dispatcher)
    {
        string? error = null;
#pragma warning disable CA1031
        try
        {
            var task = handler(providerKey);
            if (task is not null)
            {
                await task;
            }
        }
        catch (Exception ex)
        {
            error = string.IsNullOrWhiteSpace(ex.Message)
                ? "Unable to continue with " + displayLabel + "."
                : ex.Message;
        }
#pragma warning restore CA1031

        Dispatch(dispatcher, () =>
        {
            if (!IsMounted || seq != _requestSeq) return;
            _busyProvider.Value = null;
            if (error is not null)
            {
                _passwordError.Value = error;
                return;
            }
            TransitionToSignedIn(displayLabel);
        });
    }

    private void TransitionToSignedIn(string target)
    {
        BeginStageCrossfade(wasSignedIn: false, previousTarget: null);
        _signedInTarget.Value = target;
        StartTickDrawAnimation();
    }

    private void ResetSignIn()
    {
        _requestSeq++;
        _simulatedTimer?.Dispose();
        _simulatedTimer = null;
        StopTickLoop();

        string? prevTarget = _signedInTarget.Peek();
        BeginStageCrossfade(wasSignedIn: !string.IsNullOrEmpty(prevTarget), previousTarget: prevTarget);

        _submitting.Value = false;
        _busyProvider.Value = null;
        _emailError.Value = null;
        _passwordError.Value = null;
        _resetSentMessage.Value = null;
        _password.Value = "";
        _showPassword.Value = false;
        _signedInTarget.Value = null;
    }

    private void BeginStageCrossfade(bool wasSignedIn, string? previousTarget)
    {
        _stageExitTimer?.Dispose();
        _stageExitTimer = null;

        var motion = ArcThemeManager.Peek().MotionLevel;
        if (motion == ArcMotionLevel.Off || Root?.Clock is not { } clock)
        {
            _stageExiting.Value = false;
            return;
        }

        _exitingWasSignedIn = wasSignedIn;
        _exitingSignedInTarget = previousTarget;
        int nextGen = _stageGen.Peek() + 1;
        _stageGen.Value = nextGen;
        _stageExiting.Value = true;

        int exitMs = motion == ArcMotionLevel.Full ? StageExitDurationFullMs : StageExitDurationReducedMs;
        _stageExitTimer = clock.Schedule(TimeSpan.FromMilliseconds(exitMs), () =>
        {
            _stageExitTimer = null;
            if (!IsMounted) return;
            if (_stageGen.Peek() == nextGen)
            {
                _stageExiting.Value = false;
            }
        });
    }

    // ------------------------------------------------------------------ Retained Surface Painters & Tick Animation

    private void PaintArtworkSurface(DrawingSurfacePaintContext ctx)
    {
        bool isDark = ArcThemeManager.PeekTokens().IsDark;
        var box = ctx.ContentBox;
        // A retained vector display list still replays rotated shadows and clips
        // on each scroll. Cache only this static surface, never the quote or form.
        if (OperatingSystem.IsBrowser() && Root?.Clock is { } clock)
        {
            var key = (box.Width, box.Height, ctx.Scale, isDark);
            if (_artworkKey != key)
            {
                ClearArtworkCache();
                _artworkKey = key;
                // First layout, font loading and interactive resizes can all change
                // the size. Keep drawing vectors until the final size settles.
                float w = MathF.Ceiling(box.Width * ctx.Scale), h = MathF.Ceiling(box.Height * ctx.Scale);
                if (w is > 1 and <= 4096 && h is > 1 and <= 4096 && w * h <= MaxArtworkPixels)
                    _artworkTimer = clock.Schedule(ArtworkSettleDelay, CaptureArtwork);
            }
            if (_artworkBitmap is { } bitmap)
            {
                ctx.DrawingContext.DrawImage(bitmap, box);
                return;
            }
        }
        GlassSplitArtworkPainter.PaintGlassArtwork(ctx.DrawingContext, box, isDark);
    }

    private void CaptureArtwork()
    {
        _artworkTimer = null;
        if (_artworkSurfaceRef.Current is not DrawingSurfaceElement { IsAttached: true } surface) return;
        // Offscreen readback is optional. A missing target or lost graphics
        // context leaves the vector display list in place.
        try
        {
            _artworkBitmap = surface.CaptureSubtreeSnapshot(_artworkKey.Scale, Color.Transparent);
        }
        catch (NotSupportedException) { return; }
        catch (InvalidOperationException) { return; }
        if (_artworkBitmap is not null) surface.InvalidatePaint();
    }

    private void ClearArtworkCache()
    {
        _artworkTimer?.Dispose();
        _artworkTimer = null;
        _artworkBitmap?.Dispose();
        _artworkBitmap = null;
        _artworkKey = default;
    }

    private void PaintTickSurface(DrawingSurfacePaintContext ctx)
    {
        var tokens = ArcThemeManager.PeekTokens();
        GlassSplitArtworkPainter.PaintCheckRing(ctx.DrawingContext, ctx.ContentBox, (float)_tickProgress, tokens);
    }

    private void StartTickDrawAnimation()
    {
        StopTickLoop();
        var motion = ArcThemeManager.Peek().MotionLevel;
        if (motion != ArcMotionLevel.Full || Root?.Clock is not { } clock)
        {
            _tickProgress = 1.0;
            InvalidateTickSurface();
            return;
        }

        _tickClock = clock;
        _tickProgress = 0.0;
        InvalidateTickSurface();

        // Start drawing the checkmark right after the crossfade begins
        _tickTimer = clock.Schedule(TimeSpan.FromMilliseconds(TickStartDelayMs), () =>
        {
            _tickTimer = null;
            if (!IsMounted || _tickClock is null) return;
            _tickStart = _tickClock.Now;
            ScheduleTickStep();
        });
    }

    private void ScheduleTickStep()
    {
        if (!IsMounted || _tickClock is null) return;
        _tickStepAction ??= StepTickDraw;
        _tickTimer = _tickClock.Schedule(FrameStep, _tickStepAction);
    }

    private void StepTickDraw()
    {
        _tickTimer = null;
        if (!IsMounted || _tickClock is null)
        {
            StopTickLoop();
            return;
        }

        double elapsed = Math.Max(0.0, (_tickClock.Now - _tickStart).TotalSeconds);
        var (dx, v) = SpringSolver.Evaluate(ArcMotionPresets.Smooth, -1.0, 0.0, elapsed);
        if ((Math.Abs(dx) < 0.002 && Math.Abs(v) < 0.01) || elapsed > 3.0)
        {
            _tickProgress = 1.0;
            StopTickLoop();
            InvalidateTickSurface();
            return;
        }

        _tickProgress = Math.Clamp(1.0 + dx, 0.0, 1.0);
        InvalidateTickSurface();
        ScheduleTickStep();
    }

    private void StopTickLoop()
    {
        _tickTimer?.Dispose();
        _tickTimer = null;
        _tickClock = null;
    }

    private void InvalidateTickSurface()
    {
        _tickPaintVersion++;
        if (_tickSurfaceRef.Current is DrawingSurfaceElement dse)
        {
            dse.InvalidatePaint();
        }
    }

    // ------------------------------------------------------------------ Helpers

    private string? ResolveCustomImage(bool isDark)
    {
        if (Image is null) return null;
        string? primary = isDark ? Image.Dark : Image.Light;
        if (!string.IsNullOrWhiteSpace(primary)) return primary;
        string? fallback = isDark ? Image.Light : Image.Dark;
        return string.IsNullOrWhiteSpace(fallback) ? null : fallback;
    }

    private static string? ValidateEmail(string email)
    {
        if (string.IsNullOrEmpty(email))
        {
            return "Enter your email address.";
        }
        return IsValidEmail(email) ? null : "Enter a valid email address.";
    }

    private static bool IsValidEmail(string email)
    {
        if (email.Length < 5) return false;
        int at = email.IndexOf('@', StringComparison.Ordinal);
        if (at <= 0 || at >= email.Length - 3) return false;
        if (email.IndexOf('@', at + 1) >= 0) return false;
        for (int i = 0; i < email.Length; i++)
        {
            if (char.IsWhiteSpace(email[i])) return false;
        }
        int dot = email.IndexOf('.', at + 1);
        return dot > at + 1 && dot < email.Length - 1;
    }

    private static string? ValidatePassword(string password)
    {
        if (string.IsNullOrEmpty(password))
        {
            return "Enter your password.";
        }
        if (password.Length < 8)
        {
            return "Password must be at least 8 characters.";
        }
        return null;
    }

    private static string FormatProviderLabel(string providerKey) => providerKey switch
    {
        "google" => "Google",
        "github" => "GitHub",
        _ when providerKey.Length > 1 => char.ToUpperInvariant(providerKey[0]) + providerKey[1..],
        _ => providerKey.ToUpperInvariant(),
    };

    private static bool LooksLikeImageUrl(string value)
        => value.StartsWith("http://", StringComparison.OrdinalIgnoreCase)
        || value.StartsWith("https://", StringComparison.OrdinalIgnoreCase)
        || value.StartsWith("/", StringComparison.Ordinal)
        || value.StartsWith("data:", StringComparison.OrdinalIgnoreCase);

    private static void Dispatch(IDispatcher? dispatcher, Action action)
    {
        if (dispatcher is not null && !dispatcher.CheckAccess())
        {
            dispatcher.Post(action);
        }
        else
        {
            action();
        }
    }
}
