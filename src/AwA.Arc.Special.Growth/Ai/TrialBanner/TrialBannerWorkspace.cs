using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI;
using AwAUI.Controls.Primitives;
using AwAUI.Graphics.Text;
using AwAUI.Svg;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special.Ai;

public sealed partial class TrialBanner
{
    private readonly bool _workspaceExample;
    private WorkspaceView? _workspaceView;

    // Keep the calendar stable across time zones. Other instances use the caller's TimeProvider.
    private sealed class WorkspaceCalendar : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => new(2026, 10, 27, 12, 0, 0, TimeSpan.Zero);
        public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;
    }

    private static SvgDocument Alarm => field ??= SvgDocument.Parse(
        "<svg xmlns='http://www.w3.org/2000/svg' viewBox='0 0 24 24' fill='none' stroke='currentColor' stroke-width='1.5' stroke-linecap='round'>" +
        "<circle cx='12' cy='13' r='8'/><path d='M12 8v5l3 2M2 6l4-4m12 0 4 4M6 19l-2 3m14-3 2 3'/></svg>");

    internal static SvgDocument PausedMark => field ??= SvgDocument.Parse(
        "<svg xmlns='http://www.w3.org/2000/svg' viewBox='0 0 24 24' fill='none' stroke='currentColor' stroke-width='1.4'>" +
        "<circle cx='12' cy='12' r='10'/><circle cx='12' cy='10.5' r='2'/><path d='M12 12.5V16'/></svg>");

    private TrialBanner(bool workspaceExample) : this()
    {
        _workspaceExample = workspaceExample;
        _bannerRing = new(28, 2.5f, 12, 14, true);
        _cardRing = new(40, 3, 12, 14, true);
        _pillRing = new(16, 2, 0, 10, false);
        _bannerRing.ExpiredGlyph = _cardRing.ExpiredGlyph = _pillRing.ExpiredGlyph = PausedMark;
        _bannerCopy.SmallType = _cardCopy.SmallType = true;
        _cardLead = new(12, FontWeight.Normal, useMutedColor: true);
        _pillLabel = new(13, FontWeight.Medium);
        _bannerPrimaryLabel.SpinnerOnly = _cardPrimaryLabel.SpinnerOnly = true;
    }

    /// <summary>Creates the interactive Northwind trial, including a simulated payment flow.</summary>
    public static TrialBanner CreateWorkspace() => new(workspaceExample: true)
    {
        TimeProvider = new WorkspaceCalendar(),
        Variant = TrialBannerVariant.Banner,
        Workspace = "Northwind",
        LossSummary = "Okta SSO and 12 seats",
        DaysLeft = 9,
        TrialDays = 14,
        WarnAt = 3,
        Features =
        [
            new("Single sign-on with Okta", Id: "okta",
                Icon: SvgDocument.Parse("<svg xmlns='http://www.w3.org/2000/svg' viewBox='0 0 16 16'><circle cx='8' cy='8' r='5.2' fill='none' stroke='#007dc1' stroke-width='3.6'/></svg>")),
            new("Slack alerts", "4 channels", "slack", AiMarks.Slack),
            new("Linear issue sync", "148 issues", "linear", AiMarks.Linear),
            new("Team seats", "12 in use", "seats", ArcIcons.Users),
        ],
        Labels = new TrialBannerLabels
        {
            ActiveTitle = (days, plan) => $"{plan} trial · {days} left",
            WarningTitle = (plan, left) => $"Your {plan} trial ends in {left}",
            ExpiredDetail = (_, loss) => $"{loss} are paused on Free.",
            UpgradedTitle = plan => $"You're all set on {plan}",
            KeepLead = "Add a card to keep",
            LostLead = name => $"Paused while {name} is on Free",
            KeptLead = _ => "Staying on Pro",
            PillUpgraded = plan => plan + " active",
            AddPayment = "Add card",
            SnoozeTomorrow = "Remind me tomorrow",
            SnoozeThreeDays = "Remind me in 3 days",
            SnoozeUntilWarning = count => $"Remind me when {count} days are left",
            PlansNote = "Simulated: this opens your plans page.",
            BillingNote = "Simulated: this opens your billing settings.",
            AnnounceDismissed = "Trial banner hidden. Simulated, nothing was saved.",
            AnnounceUpgraded = (plan, simulated) => $"Payment method added. You stay on {plan}." +
                (simulated ? " Simulated, no card was charged." : ""),
        },
    };

    private void SyncWorkspace(int days, DateOnly end, string daysText, string date, string endDay,
        TrialStatus status, bool empty, bool animate, ArcMotionLevel motion)
    {
        var labels = EffectiveLabels;
        bool upgraded = status == TrialStatus.Upgraded;
        bool failed = _phase == TrialBillingPhase.Failed;
        bool busy = _phase == TrialBillingPhase.Busy;
        string calendarDate = end.ToString("ddd, MMM d", CultureInfo.InvariantCulture);
        string weekday = TrialBannerMath.Capitalize(endDay);
        var (title, detail, subtitle, lead) = status switch
        {
            _ when empty => (labels.EmptyTitle, "", "", ""),
            TrialStatus.Warning => (labels.WarningTitle(Plan, daysText), $"On {weekday} you lose {LossSummary}.",
                $"Ends {calendarDate}", $"You lose these on {weekday}"),
            TrialStatus.Expired => (labels.ExpiredTitle(Plan), labels.ExpiredDetail(Workspace, LossSummary),
                labels.CardExpired(calendarDate), labels.LostLead(Workspace)),
            TrialStatus.Upgraded => (labels.UpgradedTitle(Plan), $"Payment method added. Billing starts {date}.",
                $"Billing starts {calendarDate}", labels.KeptLead(Workspace)),
            _ => (labels.ActiveTitle(daysText, Plan), labels.ActiveDetail(LossSummary, date),
                $"Trial ends {calendarDate}", labels.KeepLead),
        };
        string? notice = failed ? labels.Failed : _note;
        _bannerCopy.DoubleTitle = _workspaceView?.Narrow ?? false;
        _bannerCopy.Sync(title, notice ?? detail, _isCompact, failed, animate, motion);
        _cardCopy.Sync(title, notice ?? subtitle, false, failed, animate, motion);
        _cardLead.Sync(lead, animate, motion);
        _pillLabel.Sync(status switch
        {
            _ when empty => labels.EmptyPill,
            TrialStatus.Upgraded => labels.PillUpgraded(Plan),
            TrialStatus.Expired => labels.PillExpired,
            _ => labels.PillActive(daysText),
        }, animate, motion);
        string primary = failed ? labels.TryAgain : upgraded ? "Done" :
            status == TrialStatus.Expired ? $"Upgrade to {Plan}" : labels.AddPayment;
        _bannerPrimaryLabel.Sync(primary, animate, motion, busy, true);
        _cardPrimaryLabel.Sync(primary, animate, motion, busy, true);
        double fill = empty ? 0 : TrialBannerMath.RingValue(status, days, TrialDays);
        _bannerRing.Sync(fill, status, days, empty, animate, motion);
        _cardRing.Sync(fill, status, days, empty, animate, motion);
        _pillRing.Sync(fill, status, days, empty, animate, motion);
        _workspaceView?.Refresh();
        InvalidateAllSurfaces();
        EnsureAnimationLoop();
    }

    // Face changes rebuild this small subtree. Individual animation frames update only
    // the retained ring, text and button surfaces and the face's opacity.
    private sealed partial class WorkspaceView : Component
    {
        public required TrialBanner Owner { get; init; }
        public bool Narrow { get; private set; }
        private bool CenterActions { get; set; }
        private bool _folded;
        private bool _focusPending;
        private TrialBannerLabels Labels => Owner.EffectiveLabels;
        private bool Paid => Owner.Status == TrialStatus.Upgraded;
        private bool Expired => Owner.Status == TrialStatus.Expired;
        private bool Warning => Owner.Status == TrialStatus.Warning;
        private bool Busy => Owner._phase == TrialBillingPhase.Busy;
        private string Frame => "relative flex w-full flex-col rounded-[20px] border border-border bg-surface text-foreground";

        protected override void OnMount() => Owner._workspaceView = this;
        protected override void OnUnmount() => Owner._workspaceView = null;

        internal void Refresh()
        {
            if (!IsMounted) return;
            _focusPending |= _folded != Owner._collapsed;
            Invalidate();
        }

        internal void StepStage()
        {
            if (Owner._stageShellRef.Current is not { } el) return;
            el.SetStyleOverride("opacity", Owner._stage.ActiveOpacity.ToString("0.###", CultureInfo.InvariantCulture));
        }

        internal void Measure(float width)
        {
            if (width > 0) Owner._measuredWidth = width;
            double measured = Owner._compactWidthOverride ?? Owner._measuredWidth ?? 0;
            if (measured <= 0) return;
            bool compact = measured <= TrialBannerToken.CompactBelow;
            bool narrow = measured <= 420;
            bool center = measured <= 315;
            if (compact == Owner._isCompact && narrow == Narrow && center == CenterActions) return;
            CenterActions = center;
            Narrow = narrow;
            Owner._isCompact = compact;
            Owner.Refresh(animate: false);
        }

        protected override Node Build()
        {
            var face = Owner.TargetFace();
            _folded = Owner._collapsed;
            UseEffect(() =>
            {
                if (_focusPending)
                {
                    _focusPending = false;
                    var target = _folded ? Owner._pillBtnRef :
                        face == TrialBannerFace.Card ? Owner._cardPrimaryBtnRef : Owner._bannerPrimaryBtnRef;
                    target.Current?.Focus();
                }
                return null;
            }, face);
            var live = new Span { Ref = Owner._announcerRef, Class = "sr-only" };
            live.Attributes["data-slot"] = "arc-trial-banner-announcer";
            live.Attributes["aria-live"] = "polite";
            if (Owner.Announcement is { } text) live.Attributes["aria-label"] = text;
            var stage = new Div
            {
                Ref = Owner._stageShellRef,
                Class = _folded && Owner._variant == TrialBannerVariant.Banner
                    ? "flex w-full justify-start" : "flex w-full justify-center",
                Children =
                [
                    face switch
                    {
                        TrialBannerFace.Banner => Banner(),
                        TrialBannerFace.Card => Card(false),
                        TrialBannerFace.Pill => Pill(),
                        _ => new Div(),
                    },
                ],
            };
            stage.Attributes["data-slot"] = "arc-trial-banner-stage";
            var root = ArcSpecialAiParts.Style(new Div
            {
                Ref = Owner._rootRef,
                Children =
                [
                    new DrawingSurface
                    {
                        Class = "absolute left-0 top-0 w-full h-px pointer-events-none",
                        OnContentBoxChanged = (box, _) => Measure(box.Width),
                    },
                    stage, live,
                ],
            }, "arc-trial-banner", "relative flex w-full flex-col text-[13px] text-foreground", Owner.Class, Owner.Rest);
            root.Attributes["role"] = "region";
            root.Attributes["aria-label"] = Labels.Region(Owner.Plan);
            root.Attributes["data-status"] = Owner.Status.ToString().ToLowerInvariant();
            root.Attributes["data-variant"] = face.ToString().ToLowerInvariant();
            return root;
        }

        private DrawingSurface Ring(TrialBannerRingEngine engine, Ref<Element> reference, string classes) =>
            new(ctx => engine.Paint(ctx.DrawingContext, ctx.TextEngine,
                new Size(ctx.ContentBox.Width, ctx.ContentBox.Height), ArcSpecialAiParts.ExampleTokens, Owner._glyphs))
            {
                Ref = reference,
                Class = classes,
            };

        private DrawingSurface Label(TrialBannerSingleLineEngine engine, Ref<Element> reference, string classes) =>
            new(ctx => engine.Paint(ctx.DrawingContext, ctx.TextEngine,
                new Size(ctx.ContentBox.Width, ctx.ContentBox.Height), ArcSpecialAiParts.ExampleTokens))
            {
                Ref = reference,
                Class = classes,
            };

        private DrawingSurface Copy(bool card)
        {
            var copy = card ? Owner._cardCopy : Owner._bannerCopy;
            var surface = new DrawingSurface(ctx => copy.Paint(ctx.DrawingContext, ctx.TextEngine,
                new Size(ctx.ContentBox.Width, ctx.ContentBox.Height), ArcSpecialAiParts.ExampleTokens))
            {
                Ref = card ? Owner._cardCopyRef : Owner._bannerCopyRef,
                Class = card ? "mt-3 h-[40px] w-full" :
                    (Narrow ? "mt-1 min-w-0 flex-1 h-[77px]" : Owner._isCompact
                        ? "mt-1 min-w-0 flex-1 h-[57px]" : "min-w-0 flex-1 h-[39px]"),
            };
            surface.Attributes["aria-label"] = copy.CurrentTitle + ". " + copy.CurrentDetail;
            surface.Attributes["data-slot"] = card ? "arc-trial-banner-card-copy" : "arc-trial-banner-banner-copy";
            return surface;
        }

        private string WarningTone(bool card = false)
        {
            if (!Warning) return "";
            var tokens = ArcSpecialAiParts.ExampleTokens;
            string tone = ArcSpecialAiParts.CssColor(ArcSpecialAiParts.WithAlpha(tokens.Warning, .38f));
            return "border-color:" + tone + (card ? "" :
                ";background-color:" + ArcSpecialAiParts.CssColor(TrialBannerToken.LerpColor(tokens.Surface, tokens.Warning, .06f)));
        }

        private Div Banner()
        {
            var row = new Div
            {
                Class = Owner._isCompact
                    ? Narrow ? "flex w-full items-start gap-2" : "flex w-full items-start gap-3"
                    : "flex w-full items-center gap-3",
                Children =
                [
                    Ring(Owner._bannerRing, Owner._bannerRingRef, Owner._isCompact
                        ? "mt-1.5 size-7 shrink-0" : "size-7 shrink-0"),
                    Copy(false),
                ],
            };
            var banner = new Div
            {
                Class = Frame,
                Style = (Owner._isCompact ? "padding:12px 8px 14px 14px;" : "padding:8px 8px 8px 14px;") + WarningTone(),
                Children = [row],
            };
            if (Owner.HasTrial)
            {
                var actions = new Div
                {
                    Class = CenterActions ? "mt-3 flex flex-wrap justify-center gap-1"
                        : Narrow ? "mt-3 flex flex-wrap justify-end gap-1"
                        : Owner._isCompact ? "ml-7 mt-3 flex gap-1"
                        : "flex shrink-0 gap-1",
                    Children = [Button(false, false), Button(false, true)],
                };
                if (Owner._isCompact) banner.Children.Add(actions);
                else row.Children.Add(actions);
                row.Children.Add(Tools(divider: !Owner._isCompact));
            }
            banner.Attributes["data-slot"] = "arc-trial-banner-banner";
            return banner;
        }

        private UIButton Button(bool card, bool primary)
        {
            var engine = card ? Owner._cardPrimaryLabel : Owner._bannerPrimaryLabel;
            string text = primary ? engine.CurrentText : Paid ? Labels.ManageBilling : Labels.ComparePlans;
            string size = card ? "w-full h-[38px] rounded-[14px]" :
                primary ? Paid ? "w-[59px]" : Expired ? "w-[120px]" : "w-[82px]" : "min-w-[120px] px-[13px]";
            var button = new UIButton
            {
                Class = "inline-flex items-center justify-center shrink-0 cursor-pointer text-[13px] font-medium transition-colors " +
                    (card ? "" : "h-8 rounded-[13px] ") + size +
                    (primary ? " bg-accent text-accent-foreground hover:bg-accent/90" : " text-secondary hover:bg-surface-muted"),
                AriaLabel = text,
                Disabled = primary && Busy,
                Ref = primary ? card ? Owner._cardPrimaryBtnRef : Owner._bannerPrimaryBtnRef :
                    card ? Owner._cardCompareBtnRef : Owner._bannerCompareBtnRef,
                OnClick = _ =>
                {
                    if (primary)
                    {
                        if (Paid) Owner.Dismiss();
                        else Owner.OnPrimaryClick();
                    }
                    else if (Paid) Owner.RequestManageBilling();
                    else Owner.RequestComparePlans();
                },
                Children =
                [
                    primary ? Label(engine, card ? Owner._cardPrimaryLabelRef : Owner._bannerPrimaryLabelRef,
                        "h-full w-full pointer-events-none") : new UIText(text),
                ],
            };
            button.Attributes["data-slot"] = "arc-trial-banner-" + (card ? "card-" : "banner-") +
                (primary ? "primary" : "compare");
            return button;
        }

        private Div Card(bool floating)
        {
            var top = new Div
            {
                Class = "flex w-full justify-between items-start",
                Children = [Ring(Owner._cardRing, Owner._cardRingRef, "size-10")],
            };
            var card = new Div
            {
                Class = Frame + " max-w-[340px] p-4" + (floating ? " shadow-floating" : ""),
                Style = (floating ? ArcSpecialAiParts.ExampleStyle : "") + WarningTone(true),
                Children = [top, Copy(true)],
            };
            card.Attributes["data-slot"] = "arc-trial-banner-card";
            if (!Owner.HasTrial) return card;
            top.Children.Add(new Div { Class = "-mr-1.5 -mt-1.5", Children = [Tools()] });
            card.Children.Add(new Div { Class = "mt-4 h-px w-full bg-border-subtle" });
            card.Children.Add(Label(Owner._cardLead, Owner._cardLeadRef, "mt-2.5 mb-1 w-full h-[18px]"));
            foreach (var feature in Owner.Features ?? DefaultFeatures)
            {
                var mark = ArcSpecialAiParts.Glyph(feature.Icon ?? ArcIcons.Check,
                    Expired ? "size-4 shrink-0 opacity-50" : "size-4 shrink-0");
                var row = new Div
                {
                    Class = "flex h-8 items-center gap-2 text-xs",
                    Children =
                    [
                        mark,
                        new UIText(feature.Label) { Class = "min-w-0 flex-1" + (Expired ? " text-secondary" : "") },
                        new UIText(feature.Detail ?? "") { Class = "text-secondary" },
                        Paid || Expired ? ArcSpecialAiParts.Glyph(Paid ? ArcIcons.Check : PausedMark,
                            Paid ? "size-3.5 text-success" : "size-3.5 text-secondary") : new Div { Class = "size-3.5" },
                    ],
                };
                card.Children.Add(row);
            }
            card.Children.Add(new Div
            {
                Class = "mt-4 flex w-full flex-col gap-1",
                Children = [Button(true, true), Button(true, false)],
            });
            return card;
        }

        private Div Tools(bool divider = false)
        {
            var buttons = new Div { Class = "flex shrink-0 items-center" };
            if (divider)
                buttons.Children.Add(new Div { Class = "mr-1 h-5 w-px bg-border" });
            const string tool = "inline-flex size-8 items-center justify-center rounded-[13px] text-secondary hover:bg-surface-muted cursor-pointer";
            if (Owner.IsSnoozable)
            {
                var (days, _, _) = TrialBannerMath.Resolve(Owner._daysLeft, Owner._endsAt, Owner.TimeProvider);
                var choices = new List<ArcMenuItem>
                {
                    new("tomorrow", Labels.SnoozeTomorrow, Icon: Alarm,
                        OnClick: () => Owner.Snooze(TrialSnoozeOption.Tomorrow)),
                };
                if (days > 3)
                {
                    choices.Add(new("three-days", Labels.SnoozeThreeDays, Icon: Alarm,
                        OnClick: () => Owner.Snooze(TrialSnoozeOption.ThreeDays)));
                }
                if (days - Owner.WarnAt > 1 && days - Owner.WarnAt != 3)
                {
                    choices.Add(new("warning", Labels.SnoozeUntilWarning(Owner.WarnAt.ToString(CultureInfo.InvariantCulture)),
                        Icon: Alarm, OnClick: () => Owner.Snooze(TrialSnoozeOption.UntilWarning)));
                }
                var alarm = new UIButton
                {
                    Class = tool,
                    AriaLabel = Labels.Snooze,
                    Children = [ArcSpecialAiParts.Glyph(Alarm, "size-4")],
                };
                buttons.Children.Add(new DropdownMenu
                {
                    Class = choices.Count == 3 ? "w-[253px] rounded-[20px]" : "w-[208px] rounded-[20px]",
                    Align = PopperAlign.End,
                    Trigger = alarm,
                    Items = choices,
                    Open = Owner.IsSnoozeMenuOpen,
                    OpenChanged = open =>
                    {
                        if (open == Owner.IsSnoozeMenuOpen) return;
                        Owner._snoozeMenuOpen = open;
                        Refresh();
                    },
                });
            }
            if (Owner.IsDismissible)
            {
                var dismiss = new UIButton
                {
                    Class = tool,
                    AriaLabel = Labels.Dismiss,
                    OnClick = _ => Owner.Dismiss(),
                    Children = [ArcSpecialAiParts.Glyph(ArcIcons.X, "size-4")],
                };
                dismiss.Attributes["data-slot"] = "arc-trial-banner-dismiss";
                buttons.Children.Add(dismiss);
            }
            return buttons;
        }

        private Node Pill()
        {
            string text = Owner._pillLabel.CurrentText;
            var pill = new UIButton
            {
                Ref = Owner._pillBtnRef,
                Class = "inline-flex h-8 shrink-0 items-center gap-2 rounded-full border border-border-subtle bg-surface px-3 text-[13px] cursor-pointer hover:bg-surface-muted",
                Style = WarningTone(),
                AriaLabel = Labels.Region(Owner.Plan) + ": " + text + (_folded ? ". Show details" : ""),
                Children =
                [
                    Ring(Owner._pillRing, Owner._pillRingRef, "size-4 shrink-0"),
                    new Div
                    {
                        Class = "relative flex items-center",
                        Children =
                        [
                            new UIText(text) { Class = "font-medium opacity-0" },
                            Label(Owner._pillLabel, Owner._pillLabelRef, "absolute left-0 top-0 w-full h-full"),
                        ],
                    },
                ],
            };
            pill.Attributes["data-slot"] = "arc-trial-banner-pill";
            if (_folded)
            {
                pill.OnClick = _ => Owner.OnPillClick();
                return pill;
            }
            return new Popover
            {
                Open = Owner._popoverOpen,
                OpenChanged = open =>
                {
                    if (Owner._popoverOpen != open) Owner.ToggleDetails();
                },
                Children =
                [
                    new PopoverTrigger { AsChild = true, Children = [pill] },
                    new PopoverContent
                    {
                        Align = PopperAlign.Start,
                        SideOffset = 8,
                        CollisionPadding = 12,
                        Class = "rounded-[20px] p-0 border-0 w-[340px] bg-transparent",
                        Rest = new AttributeDictionary { ["style"] = "padding:0;width:340px;border-width:0" },
                        Children = [Card(true)],
                    },
                ],
            };
        }
    }
}
