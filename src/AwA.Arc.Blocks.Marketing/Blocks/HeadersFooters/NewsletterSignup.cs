// Ported from Arc's free newsletter-signup block (MIT, Copyright (c) 2026 Elia Kuratli).
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Blocks;

/// <summary>Presentation variant of <see cref="NewsletterSignup"/>.</summary>
public enum NewsletterVariant
{
    /// <summary>Two-column editorial band with form on the left and stacked Margins issues + readers on the right.</summary>
    Inline,
    /// <summary>Self-contained 460px card with a cropped issue-stack preview tray on top and form below.</summary>
    Card,
}

/// <summary>Submission lifecycle phase of <see cref="NewsletterSignup"/>.</summary>
public enum NewsletterPhase
{
    Idle,
    Sending,
    Done,
}

/// <summary>One story row inside a <see cref="NewsletterIssueData"/> card.</summary>
public sealed record NewsletterStory(string Title, int Minutes, string TileKey = "table-lamp");

/// <summary>One editorial issue in a <see cref="NewsletterPublication"/> stack.</summary>
public sealed record NewsletterIssueData(int Number, string Date, string Subject, IReadOnlyList<NewsletterStory> Stories);

/// <summary>A publication with an upcoming issue (addressed to the subscriber on signup) and recent issues.</summary>
public sealed record NewsletterPublication(string Name, NewsletterIssueData Upcoming, IReadOnlyList<NewsletterIssueData> Recent);

/// <summary>Legacy issue descriptor kept for backwards compatibility.</summary>
public sealed record NewsletterIssue(int Number, string Title, string Date, string Summary, string? AddressedTo = null);

/// <summary>
/// Newsletter signup ported from Arc's newsletter-signup block, as a two-column band (<see cref="NewsletterVariant.Inline"/>) or
/// a card (<see cref="NewsletterVariant.Card"/>). Subscribing deals the upcoming issue, addressed to the subscriber, onto the
/// front of the stack. An invalid or failed submission shakes the form and keeps the address.
/// </summary>
/// <remarks>
/// Every issue keeps its own card. The stack moves by changing each card's depth on compositor slots, so contents never swap in
/// place and nothing is laid out or painted again while it moves.
/// </remarks>
public sealed partial class NewsletterSignup : Component
{
    private readonly State<string> _email = new("");
    private readonly State<NewsletterPhase> _phase = new(NewsletterPhase.Idle);
    private readonly State<string?> _error = new((string?)null);
    private readonly State<string?> _subscribedEmail = new((string?)null);
    private readonly State<bool> _hasFailedOnce = new(false);
    private readonly State<bool> _submittedOnce = new(false);

    /// <summary>One issue card. Depth 0 is the front of the stack; each level behind sits 12px higher and 4.5% smaller.</summary>
    private sealed class CardView
    {
        public readonly Ref<Element> Root = new();
        public readonly Ref<Element> Front = new();
        public SiteSpringChannel Depth = new(0, 0.004, 0.04);
        public SiteSpringChannel Drop = new(0, 0.1, 1.0);
        public SiteTween Alpha;
    }

    private const int StackSize = 3;
    private const double DropDistance = 56.0;

    private readonly Ref<Element> _capsuleRef = new();
    // Index 0 is the upcoming issue, 1 and up are the recent ones
    private readonly CardView[] _cards = [new(), new(), new(), new()];
    private readonly SiteFrameLoop _loop;
    private readonly Ref<Element> _outlineRef = new();
    private double _shakeElapsed = -1;
    private SiteTween _outline;
    private bool _outlineReady;
    private bool _outlineError;
    private bool _dealt;
    private bool _deckReady;
    private string? _recipient;

    private IDisposable? _sendTimer;
    private CancellationTokenSource? _sendCts;
    private bool _readyFired;

    public NewsletterSignup() => _loop = new SiteFrameLoop(Step);

    internal int BuildCount { get; private set; }
    internal bool IsAnimationLoopActive => _loop.IsActive;

    public NewsletterVariant Variant { get; set; } = NewsletterVariant.Inline;
    public string? Title { get; set; }
    public string? Description { get; set; }
    public string Placeholder { get; set; } = "you@company.com";
    public string ButtonLabel { get; set; } = "Subscribe";
    public string PrivacyNote { get; set; } = "No tracking pixels. Unsubscribe with one click.";
    public string PrivacyLinkLabel { get; set; } = "Privacy policy";
    public bool IsPrivacyLinkVisible { get; set; } = true;
    public int ReaderCount { get; set; } = 12480;
    public bool IsReadersVisible { get; set; } = true;
    public bool IsPublicationVisible { get; set; } = true;
    public NewsletterPublication? Publication { get; set; }
    public Func<string, CancellationToken, Task>? SubscribeAsync { get; set; }
    public bool CompactLayout { get; set; }
    public ArcMotionLevel? MotionLevel { get; set; }
    public Action<string>? OnSubscribed { get; set; }
    public Action<NewsletterSignup>? OnReady { get; set; }

    // Legacy compatibility aliases
    public string? Heading { get; set; }
    public string? Subheading { get; set; }

    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    public NewsletterPhase Phase => _phase.Peek();
    public string? SubscribedEmail => _subscribedEmail.Peek();

    private ArcMotionLevel EffectiveMotionLevel => MotionLevel ?? ArcThemeManager.Peek().MotionLevel;
    private bool Animates => EffectiveMotionLevel == ArcMotionLevel.Full;

    private NewsletterPublication EffectivePublication() => Publication ?? DefaultPublication;

    /// <summary>Resets a completed subscription back to Idle ("Use a different email") and takes the dealt issue off the stack.</summary>
    public void Reset()
    {
        _sendTimer?.Dispose();
        _sendTimer = null;
        _sendCts?.Cancel();
        _phase.Value = NewsletterPhase.Idle;
        _subscribedEmail.Value = null;
        _email.Value = "";
        _error.Value = null;
        _submittedOnce.Value = false;
        _hasFailedOnce.Value = false;
    }

    protected override void OnMount()
    {
        base.OnMount();
        if (!_readyFired && OnReady is not null)
        {
            _readyFired = true;
            OnReady(this);
        }
    }

    protected override void OnUnmount()
    {
        _loop.Stop();
        _sendTimer?.Dispose();
        _sendTimer = null;
        _sendCts?.Cancel();
        _sendCts?.Dispose();
        _sendCts = null;
        base.OnUnmount();
    }

    private void TriggerShake()
    {
        if (!Animates) return;
        _shakeElapsed = 0;
        _loop.Start(Root?.Clock);
    }

    /// <summary>Moves every card to its place for the current phase. Cards retarget from where they are.</summary>
    private void SyncDeck(bool dealt)
    {
        bool animate = _deckReady && Animates;
        if (_deckReady && dealt == _dealt) { ApplyDeck(); return; }
        _deckReady = true;
        _dealt = dealt;

        var upcoming = _cards[0];
        if (dealt)
        {
            if (animate && upcoming.Alpha.Value <= 0) upcoming.Drop.Jump(DropDistance);
            upcoming.Drop.SpringTo(0, SiteMotion.Smooth, animate);
            upcoming.Alpha.To(1, SiteMotion.Standard, SiteEase.Enter, animate);
        }
        else
        {
            upcoming.Drop.SpringTo(DropDistance, SiteMotion.Smooth, animate);
            upcoming.Alpha.To(0, SiteMotion.Exit, SiteEase.Standard, animate);
        }
        for (int i = 1; i < _cards.Length; i++)
        {
            int depth = dealt ? i : i - 1;
            _cards[i].Depth.SpringTo(depth, SiteMotion.Smooth, animate);
            _cards[i].Alpha.To(depth < StackSize ? 1 : 0, SiteMotion.Standard, SiteEase.Standard, animate);
        }
        ApplyDeck();
        if (animate) _loop.Start(Root?.Clock);
    }

    private bool Step(double dt)
    {
        if (!IsMounted) return false;
        bool moving = false;
        if (_shakeElapsed >= 0)
        {
            _shakeElapsed += dt;
            if (_shakeElapsed >= 0.36) _shakeElapsed = -1;
            else moving = true;
            _capsuleRef.Current?.SetVisualOverride(new VisualProps
            {
                TranslateX = _shakeElapsed >= 0 ? (float)SiteMotion.EvalShakePx(_shakeElapsed) : 0f,
            });
        }
        if (_outline.Step(dt)) ApplyOutline();
        moving |= _outline.IsMoving;
        for (int i = 0; i < _cards.Length; i++)
        {
            var card = _cards[i];
            if (card.Depth.Step(dt) | card.Drop.Step(dt) | card.Alpha.Step(dt)) ApplyCard(card);
            moving |= card.Depth.IsMoving || card.Drop.IsMoving || card.Alpha.IsMoving;
        }
        return moving;
    }

    private void ApplyOutline() => _outlineRef.Current?.SetVisualOverride(new VisualProps { Opacity = (float)_outline.Value });

    private void ApplyDeck()
    {
        for (int i = 0; i < _cards.Length; i++) ApplyCard(_cards[i]);
    }

    private static void ApplyCard(CardView card)
    {
        float depth = (float)card.Depth.Value;
        float scale = 1f - 0.045f * depth;
        card.Root.Current?.SetVisualOverride(new VisualProps
        {
            TranslateY = (float)card.Drop.Value - 12f * depth,
            ScaleX = scale,
            ScaleY = scale,
            OriginY = 0f,
            Opacity = (float)card.Alpha.Value,
        });
        // The bright face and its shadow belong to the front card only
        card.Front.Current?.SetVisualOverride(new VisualProps { Opacity = Math.Clamp(1f - depth, 0f, 1f) });
    }

    private string? Validate(string raw)
    {
        string trimmed = raw.Trim();
        if (trimmed.Length == 0) return "Enter your email address";
        if (!SiteEmail.IsValid(trimmed)) return "Enter an email like name@company.com";
        return null;
    }

    /// <summary>Sets the email address and submits the newsletter form.</summary>
    public void Submit(string email)
    {
        _email.Value = email ?? "";
        Submit();
    }

    public void Submit()
    {
        if (_phase.Peek() != NewsletterPhase.Idle) return;
        _submittedOnce.Value = true;
        string trimmed = _email.Peek().Trim();
        string? err = Validate(trimmed);
        if (err is not null)
        {
            _error.Value = err;
            TriggerShake();
            return;
        }

        _phase.Value = NewsletterPhase.Sending;
        _error.Value = null;

        if (SubscribeAsync is { } handler)
        {
            _sendCts?.Cancel();
            _sendCts?.Dispose();
            _sendCts = new CancellationTokenSource();
            _ = RunCustomSubscribeAsync(handler, trimmed, _sendCts.Token);
        }
        else if (Root?.Clock is { } clock)
        {
            _sendTimer?.Dispose();
            _sendTimer = clock.Schedule(TimeSpan.FromMilliseconds(1100), () =>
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
            _hasFailedOnce.Value = true;
            _phase.Value = NewsletterPhase.Idle;
            _error.Value = "That didn't go through. Your email is kept, so try again.";
            TriggerShake();
        }
    }

    private void CompleteSubscribe(string email)
    {
        _subscribedEmail.Value = email;
        _phase.Value = NewsletterPhase.Done;
        _error.Value = null;
        _hasFailedOnce.Value = false;
        OnSubscribed?.Invoke(email);
    }

    private Node BuildIssueCard(string pubName, NewsletterIssueData issue, CardView view, string? recipient, bool hidden, bool inCardTray)
    {
        int storyCount = Math.Min(3, issue.Stories.Count);
        var storyRows = new NodeList(storyCount);
        for (int s = 0; s < storyCount; s++)
        {
            var story = issue.Stories[s];
            var cells = new NodeList
            {
                new Div
                {
                    Class = "size-11 rounded-[10px] overflow-hidden bg-surface-muted shrink-0",
                    Children = [new DrawingSurface(SiteArtwork.StoryPainter(story.TileKey)) { Class = "w-full h-full block" }],
                },
                new UIText(story.Title) { Class = "flex-1 min-w-0 text-[13px] leading-snug text-secondary line-clamp-2" },
            };
            if (!CompactLayout) cells.Add(new UIText($"{story.Minutes} min") { Class = "text-[11.5px] text-muted tabular-nums shrink-0" });
            storyRows.Add(new Div { Class = "flex items-center gap-3 min-h-[44px]", Children = cells });
        }

        var metaKids = new NodeList();
        if (string.IsNullOrEmpty(recipient) || !CompactLayout) metaKids.Add(new UIText(issue.Date) { Class = "text-xs text-muted shrink-0" });
        if (!string.IsNullOrEmpty(recipient))
        {
            if (!CompactLayout) metaKids.Add(new UIText("·") { Class = "text-xs text-muted" });
            metaKids.Add(new UIText("To") { Class = "text-xs text-secondary" });
            metaKids.Add(new UIText(recipient) { Class = "text-xs font-medium text-foreground truncate" });
        }

        var card = new Div
        {
            Key = $"issue-{issue.Number}",
            Ref = view.Root,
            // All cards share one grid cell, so the stack is as tall as its tallest issue and never changes height
            Class = "relative [grid-area:1/1] flex min-w-0 flex-col rounded-[22px] border border-border bg-surface-muted p-[22px] pb-[18px]",
            Children =
            [
                new Div
                {
                    Ref = view.Front,
                    Class = BlockParts.Cn(
                        "pointer-events-none absolute -inset-px rounded-[22px] border border-border bg-surface",
                        inCardTray ? null : "shadow-raised"),
                },
                new Div
                {
                    Class = "relative flex items-baseline justify-between gap-2",
                    Children =
                    [
                        new UIText(pubName) { Class = "text-[20px] font-medium tracking-[-0.02em] text-foreground" },
                        new UIText($"Issue {issue.Number}") { Class = "text-xs text-muted tabular-nums" },
                    ],
                },
                new Div { Class = "relative mt-1 flex items-center gap-1.5 min-w-0", Children = metaKids },
                new UIText(issue.Subject)
                {
                    Class = inCardTray || CompactLayout
                        ? "relative mt-4 mb-3.5 pt-4 border-t border-border text-[18px] leading-[1.2] font-medium tracking-[-0.02em] text-foreground min-h-[44px]"
                        : "relative mt-5 mb-4 pt-5 border-t border-border text-[22px] leading-[1.15] font-medium tracking-[-0.025em] text-foreground min-h-[52px]",
                },
                new Div { Class = "relative flex flex-col gap-2.5", Children = storyRows },
            ],
        };
        if (hidden) card.Attributes["aria-hidden"] = "true";
        return card;
    }

    private Node BuildIssueStack(bool inCardTray)
    {
        var pub = EffectivePublication();
        bool done = _phase.Value == NewsletterPhase.Done;
        if (_subscribedEmail.Value is { } email) _recipient = email; // kept while the dealt card leaves after a reset

        // Painted back to front. The order never changes, only the depth of each card does
        var cards = new NodeList(_cards.Length);
        for (int i = Math.Min(StackSize, pub.Recent.Count); i >= 1; i--)
            cards.Add(BuildIssueCard(pub.Name, pub.Recent[i - 1], _cards[i], null, false, inCardTray));
        cards.Add(BuildIssueCard(pub.Name, pub.Upcoming, _cards[0], _recipient, !done, inCardTray));

        UseEffect(() =>
        {
            SyncDeck(done);
            return null;
        }, BuildCount);

        return new Div
        {
            Class = "w-full max-w-[440px] pt-6",
            Children = [new Div { Class = "grid grid-cols-[minmax(0,1fr)]", Children = cards }],
        };
    }

    private Node BuildReadersRow(bool inCard)
    {
        bool done = _phase.Value == NewsletterPhase.Done;
        int count = ReaderCount + (done ? 1 : 0);
        string formatted = count.ToString("N0", CultureInfo.InvariantCulture);

        return new Div
        {
            Class = inCard
                ? "mt-5 pt-5 border-t border-border-subtle flex items-center gap-3"
                : "flex items-center justify-center gap-3",
            Children =
            [
                SiteArtwork.BuildFaceStack(5, 3, 32, 8, inCard ? "border-surface" : "border-background"),
                new SiteSwap
                {
                    ContentKey = done ? "done" : "idle",
                    MotionLevel = EffectiveMotionLevel,
                    Content = new Div
                    {
                        Class = "flex flex-wrap items-baseline gap-1 text-sm text-secondary",
                        Children =
                        [
                            new UIText(formatted) { Class = "font-medium text-foreground tabular-nums" },
                            new UIText(done ? "readers, including you" : "readers") { Class = "text-secondary whitespace-nowrap" },
                        ],
                    },
                },
            ],
        };
    }

    private Node BuildForm()
    {
        var phase = _phase.Value;
        string? err = _error.Value;
        bool failed = _hasFailedOnce.Value;
        bool isDone = phase == NewsletterPhase.Done;
        bool isSending = phase == NewsletterPhase.Sending;

        const string borderCls = "border-border-strong hover:border-foreground/50 focus-within:border-foreground";

        // The error and success outline is a layer that fades over the resting border
        if (err is not null) _outlineError = true;
        else if (isDone) _outlineError = false;
        bool outlined = err is not null || isDone;
        UseEffect(() =>
        {
            _outline.To(outlined ? 1 : 0, SiteMotion.Fast, SiteEase.Standard, _outlineReady && Animates);
            _outlineReady = true;
            ApplyOutline();
            if (_outline.IsMoving) _loop.Start(Root?.Clock);
            return null;
        }, outlined);
        var outline = new Div
        {
            Ref = _outlineRef,
            Class = BlockParts.Cn(
                "pointer-events-none absolute rounded-full border",
                CompactLayout ? "inset-x-0 top-0 h-[52px]" : "-inset-px",
                _outlineError ? "border-danger" : "border-success/50"),
        };

        var submitBtn = new Button
        {
            Size = ControlSize.Medium,
            IsLoading = isSending,
            Class = BlockParts.Cn(
                "group rounded-full text-sm transition-colors duration-[160ms]",
                CompactLayout ? "h-12 w-full px-5" : "h-full min-h-0 min-w-[132px] px-5",
                isDone ? "border-transparent bg-success/15 text-success hover:bg-success/15 cursor-default" : null),
            OnClick = _ => Submit(),
            Children = isDone
                ? [BlockParts.Glyph(ArcIcons.Check, "size-4"), new UIText("Subscribed")]
                :
                [
                    new UIText(failed ? "Try again" : ButtonLabel),
                    BlockParts.Glyph(ArcIcons.ArrowRight, "size-4 transition-transform duration-[160ms] group-hover:translate-x-[3px]"),
                ],
        };
        if (isDone) (submitBtn.Rest ??= [])["aria-disabled"] = "true";

        var emailInput = new Input
        {
            Value = _email.Value,
            ValueChanged = v =>
            {
                _email.Value = v;
                if (_submittedOnce.Peek()) _error.Value = Validate(v);
                else if (_error.Peek() is not null) _error.Value = null;
            },
            Placeholder = Placeholder,
            InputType = "email",
            ReadOnly = phase != NewsletterPhase.Idle,
            OnSubmit = _ => Submit(),
            Class = CompactLayout
                ? $"h-[52px] w-full rounded-full border {borderCls} bg-surface px-5 text-[15px]"
                : "flex-1 min-w-0 rounded-none border-0 bg-transparent px-0 shadow-none h-full text-[15px]",
        };

        (emailInput.Rest ??= [])["aria-invalid"] = err is not null ? "true" : "false";

        Node capsule = CompactLayout
            ? new Div
            {
                Ref = _capsuleRef,
                Class = "relative flex flex-col gap-2.5 w-full",
                Children = [emailInput, submitBtn, outline],
            }
            : new Div
            {
                Ref = _capsuleRef,
                Class = $"relative flex items-center gap-1.5 h-[58px] w-full rounded-full border {borderCls} bg-surface pl-[22px] pr-[5px] py-[5px] transition-colors duration-[160ms]",
                Children = [emailInput, submitBtn, outline],
            };

        Node messageLine;
        if (err is not null)
        {
            messageLine = new UIText(err) { Class = "text-[13px] text-danger leading-snug" };
        }
        else if (isDone)
        {
            var resetBtn = new UIButton
            {
                Class = "border-0 bg-transparent text-[13px] font-medium text-foreground underline underline-offset-4 cursor-pointer hover:opacity-80",
                OnClick = _ => Reset(),
                Children = [new UIText("Use a different email")],
            };
            resetBtn.Attributes["type"] = "button";
            messageLine = new Div
            {
                Class = "flex flex-wrap items-center gap-2 text-[13px] text-secondary",
                Children = [new UIText("Check your inbox to confirm."), resetBtn],
            };
        }
        else
        {
            var kids = new NodeList { new UIText(PrivacyNote) { Class = "text-[13px] text-muted" } };
            if (IsPrivacyLinkVisible && !string.IsNullOrEmpty(PrivacyLinkLabel))
            {
                var priv = new UIButton
                {
                    Class = "border-0 bg-transparent text-[13px] text-foreground underline underline-offset-4 cursor-pointer hover:opacity-80",
                    Children = [new UIText(PrivacyLinkLabel)],
                };
                priv.Attributes["type"] = "button";
                kids.Add(priv);
            }
            messageLine = new Div { Class = "flex flex-wrap items-center gap-1.5", Children = kids };
        }

        return new Div
        {
            Class = "flex flex-col gap-3 w-full",
            Children =
            [
                capsule,
                new Div
                {
                    Class = CompactLayout ? "min-h-[22px] px-1" : "min-h-[22px] pl-[22px]",
                    Children = [new SiteSwap { ContentKey = err ?? (isDone ? "done" : "note"), Content = messageLine, MotionLevel = EffectiveMotionLevel }],
                },
            ],
        };
    }

    protected override Node Build()
    {
        BuildCount++;
        string title = (Title ?? Heading) ?? (Variant == NewsletterVariant.Card
            ? "Get the next issue on Friday"
            : "Five minutes on interface craft, every Friday");
        string desc = (Description ?? Subheading) ?? (Variant == NewsletterVariant.Card
            ? "Three links and one short essay on interface craft. Five minutes, once a week."
            : "Three links worth your time and one short essay on the details that make software feel right.");

        Node body;
        if (Variant == NewsletterVariant.Card)
        {
            var cardKids = new NodeList();
            if (IsPublicationVisible)
            {
                cardKids.Add(new Div
                {
                    Class = CompactLayout
                        ? "h-[220px] px-5 pt-4 bg-surface-muted border-b border-border overflow-hidden flex justify-center"
                        : "h-[248px] px-8 pt-5 bg-surface-muted border-b border-border overflow-hidden flex justify-center",
                    Children = [BuildIssueStack(inCardTray: true)],
                });
            }

            var contentKids = new NodeList
            {
                new UIText(title) { Class = "text-[24px] leading-[1.15] font-medium tracking-[-0.025em] text-foreground" },
                new UIText(desc) { Class = "mt-2 text-[14.5px] leading-relaxed text-secondary" },
                new Div { Class = "mt-6", Children = [BuildForm()] },
            };
            if (IsReadersVisible) contentKids.Add(BuildReadersRow(inCard: true));

            cardKids.Add(new Div
            {
                Class = CompactLayout ? "p-6 flex flex-col" : "p-8 flex flex-col",
                Children = contentKids,
            });

            body = new Div
            {
                Class = CompactLayout ? "w-full px-4 py-8 flex justify-center" : "w-full px-6 py-12 flex justify-center",
                Children =
                [
                    new Div
                    {
                        Class = "w-full max-w-[460px] rounded-[32px] border border-border bg-surface shadow-resting overflow-hidden flex flex-col",
                        Children = cardKids,
                    },
                ],
            };
        }
        else // Inline
        {
            bool hasRight = IsPublicationVisible || IsReadersVisible;
            var leftCol = new Div
            {
                Class = hasRight ? "flex flex-col max-w-[540px] w-full" : "flex flex-col max-w-[720px] w-full mx-auto",
                Children =
                [
                    new UIText(title)
                    {
                        Class = CompactLayout
                            ? "text-[30px] leading-[1.1] font-medium tracking-[-0.03em] text-foreground"
                            : "text-[clamp(1.875rem,calc(1rem+3cqi),2.625rem)] text-balance leading-[1.1] font-medium tracking-[-0.03em] text-foreground",
                    },
                    new UIText(desc) { Class = "mt-4 text-base leading-relaxed text-secondary" },
                    new Div { Class = CompactLayout ? "mt-8" : "mt-10", Children = [BuildForm()] },
                ],
            };

            if (hasRight)
            {
                var rightKids = new NodeList();
                if (IsPublicationVisible) rightKids.Add(BuildIssueStack(inCardTray: false));
                if (IsReadersVisible) rightKids.Add(BuildReadersRow(inCard: false));

                body = new Div
                {
                    Class = CompactLayout
                        ? "mx-auto max-w-[1120px] px-4 py-12 flex flex-col gap-10 items-center"
                        : "mx-auto max-w-[1120px] px-8 py-14 grid grid-cols-[minmax(0,1fr)_minmax(0,440px)] gap-14 items-center @max-[860px]:grid-cols-1 @max-[860px]:justify-items-center @max-[860px]:gap-10 @max-[560px]:px-4",
                    Children =
                    [
                        leftCol,
                        new Div { Class = "w-full flex flex-col items-center gap-6", Children = rightKids },
                    ],
                };
            }
            else
            {
                body = new Div
                {
                    Class = CompactLayout ? "mx-auto max-w-[1120px] px-4 py-12" : "mx-auto max-w-[1120px] px-8 py-16",
                    Children = [leftCol],
                };
            }
        }

        var root = new Div
        {
            Class = BlockParts.Cn("@container w-full bg-background", Class),
            Children = [body],
        };
        root.Attributes["data-slot"] = "arc-block-newsletter-signup";
        if (Rest is not null) foreach (var kv in Rest) root.Attributes[kv.Key] = kv.Value?.ToString() ?? "";
        return root;
    }

    /// <summary>Arc's official sample publication "Margins" (issues 146–149, 3 stories each).</summary>
    public static NewsletterPublication DefaultPublication { get; } = new(
        "Margins",
        new(149, "Friday, October 2", "Designing for the second visit, not the first",
        [
            new("Empty states that invite a first step", 5, "reading-chair"),
            new("Texture without noise, from a ceramics studio", 4, "stacked-bowls"),
            new("How a concert hall seats two thousand people", 7, "concert-hall"),
        ]),
        [
            new(148, "Friday, September 25", "Why the best settings pages feel quiet",
            [
                new("What a sunroom teaches about contrast", 4, "sunroom"),
                new("The case for a single accent color", 3, "ceramic-lamp"),
                new("Lisbon tram signs and wayfinding at scale", 6, "lisbon-tram"),
            ]),
            new(147, "Friday, September 18", "Springs that settle instead of bounce",
            [
                new("Reading the ridge line of an animation curve", 5, "mountain-ridges"),
                new("A table lamp and the warmth of dark mode", 3, "table-lamp"),
                new("Curves in architecture and in corners", 4, "curved-facade"),
            ]),
            new(146, "Friday, September 11", "Copy that sounds like a person",
            [
                new("Error messages that take the blame", 4, "glass-carafe"),
                new("Writing buttons as verbs", 3, "home-office"),
                new("Tone of voice at the dinner table", 5, "salmon-dinner"),
            ]),
        ]);
}
