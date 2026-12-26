// Ported from Arc's free site-footer block (MIT, Copyright (c) 2026 Elia Kuratli).
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Blocks;

/// <summary>Presentation variant of <see cref="SiteFooter"/>.</summary>
public enum SiteFooterVariant
{
    /// <summary>Link columns beside brand intro and inline newsletter signup, plus legal/status/social row.</summary>
    Columns,
    /// <summary>Quiet two-row layout: brand + single link row, then copyright + status + social.</summary>
    Minimal,
    /// <summary>Columns layout closing with an oversized, bottom-cropped, vertically fading Arc arch in brand gradient.</summary>
    Logo,
}

/// <summary>Status indicator dot tone in <see cref="SiteFooter"/>.</summary>
public enum SiteStatusTone
{
    Success,
    Warning,
    Danger,
}

/// <summary>Link origin kind in <see cref="SiteFooter"/>.</summary>
public enum SiteFooterNavigationKind
{
    Brand,
    Column,
    Legal,
    Social,
    Status,
}

/// <summary>One footer link.</summary>
public sealed record SiteFooterLink(string Label, string? Href = null, bool IsExternal = false);

/// <summary>One titled column of footer links.</summary>
public sealed record SiteFooterColumn(string Title, IReadOnlyList<SiteFooterLink> Links);

/// <summary>Navigation event payload emitted by <see cref="SiteFooter"/>.</summary>
public sealed record SiteFooterNavigateEventArgs(SiteFooterLink Link, SiteFooterNavigationKind Kind);

/// <summary>
/// Marketing website footer ported from Arc's site-footer block: link columns beside an inline newsletter signup
/// (<see cref="SiteFooterVariant.Columns"/>), two quiet rows (<see cref="SiteFooterVariant.Minimal"/>), or a closing arch that
/// rises in when it scrolls into view (<see cref="SiteFooterVariant.Logo"/>). It adapts to the width of its container.
/// </summary>
public sealed partial class SiteFooter : Component
{
    private enum SubscribePhase { Idle, Sending, Done }

    private readonly State<string> _email = new("");
    private readonly State<SubscribePhase> _phase = new(SubscribePhase.Idle);
    private readonly State<string?> _error = new((string?)null);
    private readonly State<string?> _confirmedEmail = new((string?)null);
    private readonly State<bool> _touched = new(false);

    // The arch is drawn once; its 900ms rise is a compositor slot
    private readonly Ref<Element> _archRef = new();
    private readonly SiteFrameLoop _loop;
    private readonly SiteViewObserver _archView;
    private SiteTween _arch;
    private bool _archSeen;

    // Async simulated delay timer
    private IDisposable? _sendTimer;
    private CancellationTokenSource? _sendCts;

    public SiteFooter()
    {
        _loop = new SiteFrameLoop(Step);
        _archView = new SiteViewObserver(_archRef, OnArchView);
    }

    internal int BuildCount { get; private set; }
    internal bool IsAnimationLoopActive => _loop.IsActive;

    public SiteFooterVariant Variant { get; set; } = SiteFooterVariant.Columns;
    public string BrandName { get; set; } = "Arc";
    public string? BrandHref { get; set; }
    public string? Tagline { get; set; } = "Interface components that move with intent.";
    public IReadOnlyList<SiteFooterColumn>? Columns { get; set; }
    public IReadOnlyList<SiteFooterLink>? Links { get; set; }
    public IReadOnlyList<SiteFooterLink>? LegalLinks { get; set; }
    public IReadOnlyList<SiteFooterLink>? SocialLinks { get; set; }
    public bool IsNewsletterVisible { get; set; } = true;
    public string NewsletterTitle { get; set; } = "Get the monthly release notes";
    public string NewsletterDescription { get; set; } = "One email a month. Unsubscribe anytime.";
    public string NewsletterPlaceholder { get; set; } = "you@example.com";
    public string NewsletterSubscribeLabel { get; set; } = "Subscribe";
    public string NewsletterSubscribedLabel { get; set; } = "Subscribed";
    public Func<string, CancellationToken, Task>? SubscribeAsync { get; set; }
    public bool IsStatusVisible { get; set; } = true;
    public string StatusLabel { get; set; } = "All systems normal";
    public SiteStatusTone StatusTone { get; set; } = SiteStatusTone.Success;
    public string? StatusHref { get; set; }
    public int? Year { get; set; }
    public bool ShowTopBorder { get; set; } = true;
    public bool CompactLayout { get; set; }
    public ArcMotionLevel? MotionLevel { get; set; }
    public Action<SiteFooterNavigateEventArgs>? OnNavigate { get; set; }
    public Action<string>? OnSubscribed { get; set; }
    public Action<SiteFooter>? OnReady { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    private ArcMotionLevel EffectiveMotionLevel => MotionLevel ?? ArcThemeManager.Peek().MotionLevel;
    private bool Animates => EffectiveMotionLevel == ArcMotionLevel.Full;

    protected override void OnMount()
    {
        base.OnMount();
        OnReady?.Invoke(this);
    }

    protected override void OnUnmount()
    {
        _loop.Stop();
        _archView.Detach();
        _sendTimer?.Dispose();
        _sendTimer = null;
        _sendCts?.Cancel();
        _sendCts?.Dispose();
        _sendCts = null;
        base.OnUnmount();
    }

    private void OnArchView(double shown)
    {
        if (shown < 0.3) return;
        _archSeen = true;
        _archView.Detach();
        _arch.To(1, 0.9, SiteEase.Enter);
        _loop.Start(Root?.Clock);
    }

    private bool Step(double dt)
    {
        if (!IsMounted) return false;
        if (_arch.Step(dt)) ApplyArch();
        return _arch.IsMoving;
    }

    private void ApplyArch() => _archRef.Current?.SetVisualOverride(new VisualProps
    {
        TranslateY = 40f * (1f - (float)_arch.Value),
        Opacity = (float)_arch.Value,
    });

    private IReadOnlyList<SiteFooterColumn> EffectiveColumns() =>
        Columns is { Count: > 0 } custom ? custom : DefaultColumns;

    private IReadOnlyList<SiteFooterLink> EffectiveLegal() =>
        LegalLinks is { Count: > 0 } custom ? custom : DefaultLegalLinks;

    private IReadOnlyList<SiteFooterLink> EffectiveSocial() =>
        SocialLinks is { Count: > 0 } custom ? custom : DefaultSocialLinks;

    private static SiteFooterLink[]? s_defaultMinimalLinks;

    private IReadOnlyList<SiteFooterLink> EffectiveMinimalLinks()
    {
        if (Links is { Count: > 0 } custom) return custom;
        if (Columns is not { Count: > 0 } && LegalLinks is not { Count: > 0 })
        {
            return s_defaultMinimalLinks ??=
            [
                DefaultColumns[0].Links[0],
                DefaultColumns[1].Links[0],
                DefaultColumns[2].Links[0],
                DefaultLegalLinks[0],
                DefaultLegalLinks[1],
            ];
        }
        var cols = EffectiveColumns();
        var legal = EffectiveLegal();
        var result = new List<SiteFooterLink>(cols.Count + 2);
        for (int i = 0; i < cols.Count; i++)
            if (cols[i].Links.Count > 0) result.Add(cols[i].Links[0]);
        for (int i = 0; i < Math.Min(2, legal.Count); i++)
            result.Add(legal[i]);
        return result;
    }

    private void ValidateEmail(string raw, bool force)
    {
        string trimmed = raw.Trim();
        if (trimmed.Length == 0)
            _error.Value = force ? "Enter your email address" : null;
        else if (!SiteEmail.IsValid(trimmed))
            _error.Value = "That email doesn't look right";
        else
            _error.Value = null;
    }

    private void SubmitNewsletter()
    {
        if (_phase.Peek() != SubscribePhase.Idle) return;
        _touched.Value = true;
        string trimmed = _email.Peek().Trim();
        ValidateEmail(trimmed, force: true);
        if (_error.Peek() is not null) return;

        _phase.Value = SubscribePhase.Sending;
        _error.Value = null;

        if (SubscribeAsync is { } handler)
        {
            _sendCts?.Cancel();
            _sendCts?.Dispose();
            _sendCts = new CancellationTokenSource();
            var ct = _sendCts.Token;
            _ = RunCustomSubscribeAsync(handler, trimmed, ct);
        }
        else if (Root?.Clock is { } clock)
        {
            _sendTimer?.Dispose();
            _sendTimer = clock.Schedule(TimeSpan.FromMilliseconds(900), () =>
            {
                _sendTimer = null;
                if (!IsMounted) return;
                CompleteSubscribe(trimmed);
            });
        }
        else
        {
            CompleteSubscribe(trimmed);
        }
    }

    private async Task RunCustomSubscribeAsync(Func<string, CancellationToken, Task> handler, string email, CancellationToken ct)
    {
        try
        {
            await handler(email, ct);
            if (ct.IsCancellationRequested || !IsMounted) return;
            CompleteSubscribe(email);
        }
        catch (OperationCanceledException)
        {
        }
        catch
        {
            if (!IsMounted) return;
            _phase.Value = SubscribePhase.Idle;
            _error.Value = "We couldn't subscribe you. Try again in a moment";
        }
    }

    private void CompleteSubscribe(string email)
    {
        _confirmedEmail.Value = email;
        _phase.Value = SubscribePhase.Done;
        _error.Value = null;
        OnSubscribed?.Invoke(email);
    }

    private void FireNavigate(SiteFooterLink link, SiteFooterNavigationKind kind) =>
        OnNavigate?.Invoke(new SiteFooterNavigateEventArgs(link, kind));

    /// <summary>Joins the wide classes with the ones for narrow containers; <see cref="CompactLayout"/> forces the narrow ones.</summary>
    private string Responsive(string wide, string narrow, string container) =>
        CompactLayout ? narrow : $"{wide} {container}";

    private Node BuildLinkButton(SiteFooterLink link, SiteFooterNavigationKind kind)
    {
        var kids = new NodeList { new UIText(link.Label) };
        if (link.IsExternal)
        {
            kids.Add(BlockParts.Glyph(
                SiteArtwork.ArrowUpRightSvg,
                "size-[13px] text-muted shrink-0 transition-transform duration-[160ms] group-hover:translate-x-px group-hover:-translate-y-px"));
        }
        var btn = new UIButton
        {
            Key = link.Label,
            Class = "group border-0 bg-transparent inline-flex items-center gap-[3px] px-0 py-0.5 text-sm text-secondary hover:text-foreground focus-visible:text-foreground cursor-pointer transition-colors duration-[160ms]",
            OnClick = _ => FireNavigate(link, kind),
            Children = kids,
        };
        btn.Attributes["type"] = "button";
        return btn;
    }

    private Node BuildStatusBadge()
    {
        string dotBg = StatusTone switch
        {
            SiteStatusTone.Warning => "bg-warning",
            SiteStatusTone.Danger => "bg-danger",
            _ => "bg-success",
        };
        string haloBg = StatusTone switch
        {
            SiteStatusTone.Warning => "bg-warning/18",
            SiteStatusTone.Danger => "bg-danger/18",
            _ => "bg-success/18",
        };

        var btn = new UIButton
        {
            Class = "border-0 bg-transparent inline-flex items-center gap-2 px-0 py-0.5 text-sm text-secondary hover:text-foreground cursor-pointer transition-colors duration-[160ms]",
            OnClick = _ => FireNavigate(new SiteFooterLink(StatusLabel, StatusHref), SiteFooterNavigationKind.Status),
            Children =
            [
                new Div
                {
                    Class = $"relative size-[7px] shrink-0 rounded-full {dotBg}",
                    Children = [new Div { Class = $"absolute -inset-[3px] rounded-full {haloBg}" }],
                },
                new UIText(StatusLabel),
            ],
        };
        btn.Attributes["type"] = "button";
        return btn;
    }

    private Node BuildBrandButton()
    {
        var btn = new UIButton
        {
            Class = "border-0 bg-transparent inline-flex items-center gap-2 p-0 text-base font-medium text-foreground cursor-pointer w-fit",
            OnClick = _ => FireNavigate(new SiteFooterLink(BrandName, BrandHref), SiteFooterNavigationKind.Brand),
            Children =
            [
                BlockParts.Glyph(SiteArtwork.ArcMarkSvg, "size-[22px] text-foreground shrink-0"),
                new UIText(BrandName) { Class = "tracking-tight font-medium text-foreground" },
            ],
        };
        btn.Attributes["type"] = "button";
        return btn;
    }

    private Node BuildNewsletterBox()
    {
        var phase = _phase.Value;
        string? err = _error.Value;
        string? confirmed = _confirmedEmail.Value;
        bool isDone = phase == SubscribePhase.Done;
        bool isSending = phase == SubscribePhase.Sending;

        string pillBorder = err is not null
            ? "border-danger"
            : "border-border focus-within:border-border-strong";

        // The button keeps its place while the label becomes a spinner and then a confirmation
        var submitBtn = new Button
        {
            Size = ControlSize.Small,
            IsLoading = isSending,
            Class = "shrink-0 rounded-[15px]",
            OnClick = _ => SubmitNewsletter(),
            Children = isDone
                ? [BlockParts.Glyph(ArcIcons.Check, "size-[15px]"), new UIText(NewsletterSubscribedLabel)]
                : [new UIText(NewsletterSubscribeLabel)],
        };
        if (isDone) (submitBtn.Rest ??= [])["aria-disabled"] = "true";

        string msgText = err ?? (isDone && confirmed is not null ? $"Check {confirmed} to confirm" : NewsletterDescription);
        string msgTone = err is not null ? "text-danger" : isDone ? "text-success" : "text-muted";
        var message = new Div
        {
            Class = "min-h-5",
            Children =
            [
                new SiteSwap
                {
                    ContentKey = msgText,
                    MotionLevel = EffectiveMotionLevel,
                    Content = new UIText(msgText) { Class = $"text-xs leading-5 {msgTone}" },
                },
            ],
        };
        message.Attributes["aria-live"] = "polite";

        return new Div
        {
            Class = Responsive("mt-5 flex w-full max-w-[400px] flex-col gap-2", "mt-5 flex w-full flex-col gap-2", "@max-[520px]:max-w-none"),
            Children =
            [
                new UIText(NewsletterTitle) { Class = "text-sm font-medium text-foreground" },
                new Div
                {
                    Class = $"flex h-11 items-center gap-2 rounded-control border {pillBorder} bg-surface py-[3px] pl-4 pr-[3px] transition-colors duration-[160ms]",
                    OnFocusOut = _ =>
                    {
                        if (_phase.Peek() != SubscribePhase.Idle || _email.Peek().Length == 0) return;
                        _touched.Value = true;
                        ValidateEmail(_email.Peek(), force: true);
                    },
                    Children =
                    [
                        new Input
                        {
                            Value = _email.Value,
                            ValueChanged = v =>
                            {
                                _email.Value = v;
                                if (_touched.Peek()) ValidateEmail(v, force: true);
                            },
                            Placeholder = NewsletterPlaceholder,
                            InputType = "email",
                            ReadOnly = phase != SubscribePhase.Idle,
                            OnSubmit = _ => SubmitNewsletter(),
                            Class = BlockParts.Cn("h-full min-w-0 flex-1 rounded-none border-0 bg-transparent px-0 text-sm shadow-none", isDone ? "text-secondary" : null),
                        },
                        submitBtn,
                    ],
                },
                message,
            ],
        };
    }

    protected override Node Build()
    {
        BuildCount++;
        int year = Year ?? DateTime.Now.Year;
        string copyright = $"© {year} {BrandName}";
        var legal = EffectiveLegal();
        var social = EffectiveSocial();

        var socialRow = new NodeList();
        if (IsStatusVisible) socialRow.Add(BuildStatusBadge());
        var socialLinks = new NodeList();
        for (int i = 0; i < social.Count; i++)
            socialLinks.Add(BuildLinkButton(social[i], SiteFooterNavigationKind.Social));
        socialRow.Add(new Div { Class = "flex flex-wrap items-center gap-x-4 gap-y-1", Children = socialLinks });

        if (Variant == SiteFooterVariant.Minimal)
        {
            var mLinks = EffectiveMinimalLinks();
            var mLinkNodes = new NodeList(mLinks.Count);
            for (int i = 0; i < mLinks.Count; i++)
                mLinkNodes.Add(BuildLinkButton(mLinks[i], SiteFooterNavigationKind.Column));

            string minCopy = string.IsNullOrEmpty(Tagline) ? copyright : $"{copyright}. {Tagline}";

            var minRoot = new Div
            {
                Class = BlockParts.Cn(
                    "@container w-full bg-background px-6 pt-8 pb-6 flex flex-col overflow-hidden",
                    ShowTopBorder ? "border-t border-border" : "",
                    Class),
                Children =
                [
                    new Div
                    {
                        Class = "flex flex-wrap items-center justify-between gap-x-6 gap-y-3",
                        Children =
                        [
                            BuildBrandButton(),
                            new Div { Class = "flex flex-wrap items-center gap-x-4 gap-y-1", Children = mLinkNodes },
                        ],
                    },
                    new Div
                    {
                        Class = "mt-6 pt-5 border-t border-border-subtle flex flex-wrap items-center justify-between gap-x-6 gap-y-3",
                        Children =
                        [
                            new UIText(minCopy) { Class = "text-sm text-muted" },
                            new Div { Class = "flex flex-wrap items-center gap-x-5 gap-y-2", Children = socialRow },
                        ],
                    },
                ],
            };
            minRoot.Attributes["data-slot"] = "arc-block-site-footer";
            if (Rest is not null) foreach (var kv in Rest) minRoot.Attributes[kv.Key] = kv.Value?.ToString() ?? "";
            return minRoot;
        }

        // Columns & Logo layouts share the top brand+columns section and bottom legal bar
        var introKids = new NodeList { BuildBrandButton() };
        if (!string.IsNullOrEmpty(Tagline))
            introKids.Add(new UIText(Tagline) { Class = "max-w-[320px] text-sm leading-[1.4] text-secondary" });
        if (Variant == SiteFooterVariant.Columns && IsNewsletterVisible)
            introKids.Add(BuildNewsletterBox());

        var cols = EffectiveColumns();
        var colNodes = new NodeList(cols.Count);
        for (int c = 0; c < cols.Count; c++)
        {
            var col = cols[c];
            var linkNodes = new NodeList(col.Links.Count);
            for (int li = 0; li < col.Links.Count; li++)
                linkNodes.Add(BuildLinkButton(col.Links[li], SiteFooterNavigationKind.Column));

            colNodes.Add(new Div
            {
                Class = "flex flex-col",
                Children =
                [
                    new UIText(col.Title) { Class = "text-sm font-medium text-foreground mb-3" },
                    new Div { Class = "flex flex-col gap-2 items-start", Children = linkNodes },
                ],
            });
        }

        var legalNodes = new NodeList(legal.Count);
        for (int i = 0; i < legal.Count; i++)
            legalNodes.Add(BuildLinkButton(legal[i], SiteFooterNavigationKind.Legal));

        var footerKids = new NodeList
        {
            new Div
            {
                Class = Responsive(
                    "grid grid-cols-[minmax(0,1fr)_minmax(0,1.25fr)] gap-12",
                    "grid grid-cols-1 gap-10",
                    "@max-[760px]:grid-cols-1 @max-[760px]:gap-10"),
                Children =
                [
                    new Div { Class = "flex min-w-0 flex-col gap-3", Children = introKids },
                    new Div
                    {
                        Class = Responsive(
                            "grid grid-cols-3 content-start gap-6",
                            "grid grid-cols-2 content-start gap-x-4 gap-y-8",
                            "@max-[520px]:grid-cols-2 @max-[520px]:gap-x-4 @max-[520px]:gap-y-8"),
                        Children = colNodes,
                    },
                ],
            },
            new Div
            {
                Class = Responsive(
                    "mt-12 pt-5 border-t border-border-subtle flex flex-wrap items-center justify-between gap-x-6 gap-y-3",
                    "mt-12 pt-5 border-t border-border-subtle flex flex-col items-start gap-3",
                    "@max-[520px]:flex-col @max-[520px]:items-start"),
                Children =
                [
                    new Div
                    {
                        Class = "flex flex-wrap items-center gap-x-5 gap-y-2",
                        Children =
                        [
                            new UIText(copyright) { Class = "text-sm text-muted" },
                            new Div { Class = "flex flex-wrap items-center gap-x-4 gap-y-1", Children = legalNodes },
                        ],
                    },
                    new Div { Class = "flex flex-wrap items-center gap-x-5 gap-y-2", Children = socialRow },
                ],
            },
        };

        if (Variant == SiteFooterVariant.Logo)
        {
            bool dark = SiteBrandPalette.IsDarkTheme(ArcThemeManager.Tokens);
            UseEffect(() =>
            {
                if (_archSeen || !Animates) { _archSeen = true; _arch.Jump(1); }
                else _archView.Attach(Root);
                ApplyArch();
                return null;
            }, Variant);

            footerKids.Add(new Div
            {
                Key = "arch",
                Ref = _archRef,
                Class = "pointer-events-none mt-10 -mx-6 w-[calc(100%+48px)] shrink-0 aspect-[64/30]",
                Children = [new DrawingSurface(SiteArtwork.FooterArchPainter(dark)) { Class = "block h-full w-full" }],
            });
        }

        var root = new Div
        {
            Class = BlockParts.Cn(
                Variant == SiteFooterVariant.Logo
                    ? "@container w-full bg-background px-6 pt-12 pb-0 flex flex-col overflow-hidden"
                    : "@container w-full bg-background px-6 pt-12 pb-6 flex flex-col overflow-hidden",
                ShowTopBorder ? "border-t border-border" : "",
                Class),
            Children = footerKids,
        };
        root.Attributes["data-slot"] = "arc-block-site-footer";
        if (Rest is not null) foreach (var kv in Rest) root.Attributes[kv.Key] = kv.Value?.ToString() ?? "";
        return root;
    }

    public static IReadOnlyList<SiteFooterColumn> DefaultColumns { get; } =
    [
        new("Product", [new("Components"), new("Blocks"), new("Templates"), new("Pricing")]),
        new("Resources", [new("Documentation"), new("Changelog"), new("Guides"), new("Figma kit", IsExternal: true)]),
        new("Company", [new("About"), new("Customers"), new("Careers"), new("Contact")]),
    ];

    public static IReadOnlyList<SiteFooterLink> DefaultLegalLinks { get; } =
    [
        new("Privacy"),
        new("Terms"),
        new("Licenses"),
    ];

    public static IReadOnlyList<SiteFooterLink> DefaultSocialLinks { get; } =
    [
        new("X", IsExternal: true),
        new("GitHub", IsExternal: true),
        new("LinkedIn", IsExternal: true),
    ];
}
