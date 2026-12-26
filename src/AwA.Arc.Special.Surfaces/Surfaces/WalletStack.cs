using System;
using System.Collections.Generic;
using System.Globalization;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Platform;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special;

/// <summary>
/// Interactive digital wallet stack (Arc Wallet stack, design reference):
/// brushed metal, guilloche black, frosted glass (with real compositor backdrop blur), and deep OKLCH color finishes;
/// gold/silver EMV chip, contactless mark, embossed card number, orbit network mark, and pointer-tracked specular light.
/// Hover to fan the deck and lift/tilt cards, drag vertically (1:1 with iOS rubber-banding and 0.2s momentum projection)
/// or use arrow keys to cycle cards, and click/Enter to raise a card into its counting-up balance and staggered recent activity.
/// Zero DOM rebuilds occur during springs, hover, tilt, drags, count rolls, or activity transitions.
/// </summary>
public sealed partial class WalletStack : Component
{
    private static readonly IReadOnlyList<WalletStackCard> s_defaultCards = WalletStackSamples.Cards();
    private static readonly SpringSpec s_smoothSpring = ArcMotionPresets.Smooth;
    private static readonly ArcSpringCurve s_smoothCurve = ArcSpringCurve.For(ArcSpring.Smooth);

    private const double HeaderExitSeconds = 0.072;
    private const double HeaderEnterSeconds = 0.160;
    private const double HeaderEnterDelaySeconds = 0.040;
    private const double CountRollSeconds = 0.700;
    private const double PressSeconds = 0.160;
    private const double DetailExitSeconds = 0.180;
    private const double DetailEnterSeconds = 0.300;
    private const double RowFadeSeconds = 0.700;

    private enum DragMode
    {
        None,
        Stack,
        Open,
    }

    private sealed class CardSlotState
    {
        public readonly Ref<Element> SlotRef = new();
        public readonly Ref<Element> ShadowSurfaceRef = new();
        public readonly Ref<Element> ViewRef = new();
        public readonly Ref<Element> FaceSurfaceRef = new();

        public double Lift;
        public double LiftVel;
        public double LiftTarget;

        public double Raise;
        public double RaiseVel;
        public double RaiseTarget;

        public double TiltX;
        public double TiltVx;
        public double TiltTargetX;

        public double TiltY;
        public double TiltVy;
        public double TiltTargetY;

        public double Light = WalletStackLayout.RestLight;
        public double LightVel;
        public double LightTarget = WalletStackLayout.RestLight;

        public double Press = 1.0;
        public double PressStart = 1.0;
        public double PressTarget = 1.0;
        public double PressElapsed = PressSeconds;

        public bool FocusVisible;
        public WalletStackPose LastPose;

        // Cached last-committed DOM state to avoid redundant CSS parsing & style invalidations.
        public bool HasCommittedVisual;
        public float LastSlotY;
        public float LastSlotScale;
        public float LastSlotOpacity;
        public string? LastSlotPointerEvents;
        public string? LastViewTransform;
        public double LastPaintedTiltX = double.NaN;
        public double LastPaintedTiltY = double.NaN;
        public double LastPaintedLight = double.NaN;
        public float GlassBackdropHeight = float.PositiveInfinity;
    }

    private readonly Ref<Element> _rootRef = new();
    private readonly Ref<Element> _stageRef = new();
    private readonly Ref<Element> _countWrapRef = new();
    private readonly Ref<Element> _countSurfaceRef = new();
    private readonly Ref<Element> _allCardsRef = new();
    private readonly Ref<Element> _detailWrapRef = new();
    private readonly Ref<Element> _detailSurfaceRef = new();

    private readonly List<CardSlotState> _slots = new();
    private IReadOnlyList<WalletStackCard> _activeCards = s_defaultCards;
    private WalletStackFormat _format = new("USD", null);

    // Continuous motion state (never stored in State<T> so animations cause zero DOM rebuilds).
    private double _position;
    private double _positionVel;
    private double _positionTarget;

    private double _fan;
    private double _fanVel;
    private double _fanTarget;

    private double _countShown = 1.0;
    private double _countShownStart = 1.0;
    private double _countShownTarget = 1.0;
    private double _countShownElapsed = 1.0;
    private double _countShownDuration = HeaderEnterSeconds;
    private double _countShownDelay;

    private double _buttonShown;
    private double _buttonShownStart;
    private double _buttonShownTarget;
    private double _buttonShownElapsed = 1.0;
    private double _buttonShownDuration = HeaderExitSeconds;
    private double _buttonShownDelay;

    // Rolling count state ("1 of 4")
    private int _countValue = 1;
    private string _countCurrent = "1";
    private string? _countPrevious;
    private int _countDirection = 1;
    private double _countRollElapsed = CountRollSeconds;
    private double _countRollProgress = 1.0;

    // Activity detail state (body cross-fade, balance count-up, 3 staggered rows)
    private WalletStackCard? _detailCard;
    private WalletStackCard? _pendingDetailCard;
    private double _detailBodyOpacity;
    private double _detailBodyStart;
    private double _detailBodyTarget;
    private double _detailBodyElapsed = DetailEnterSeconds;
    private double _detailBodyDuration = DetailEnterSeconds;
    private bool _detailBodyExiting;

    private double _detailBalance;
    private double _detailBalanceVel;
    private double _detailBalanceTarget;

    private readonly double[] _rowOpacity = new double[WalletStackDetailPainter.MaxRows];
    private readonly double[] _rowOpacityElapsed = new double[WalletStackDetailPainter.MaxRows];
    private readonly double[] _rowOffset = new double[WalletStackDetailPainter.MaxRows];
    private readonly double[] _rowOffsetVel = new double[WalletStackDetailPainter.MaxRows];
    private readonly double[] _rowDelay = new double[WalletStackDetailPainter.MaxRows];

    // Logical selection / focus / drag state
    private WalletStackCard? _open;
    private int _front;
    private int _raised = -1;
    private int _previousRaised = -1;
    private int _hoveredIndex = -1;
    private int _pressedIndex = -1;
    private bool _pointerInside;
    private bool _hoverIsMouse;
    private bool _initialized;
    private int? _lastPositionProp;
    private string? _lastSelectedIdProp;
    private WalletStackCard? _lastSelectedCardProp;
    private ArcMotionLevel _lastMotionLevel = ArcMotionLevel.Full;

    // Drag gesture state + 4-sample ring buffer for velocity estimation
    private DragMode _dragMode;
    private long _activePointerId = -1;
    private Point _pressOrigin;
    private double _dragStart;
    private int _dragStartIndex;
    private double _dragDistance;
    private double _dragZero;
    private bool _dragRejectedCrossAxis;
    private readonly (double Y, double TimeSec)[] _velSamples = new (double, double)[6];
    private int _velCount;
    private int _velHead;

    private WalletStackGeometry _geometry = new(WalletStackGeometry.DefaultWalletWidth);
    private IDisposable? _animTimer;
    private TimeSpan? _lastTickTime;
    private int _buildVersion;

    // Last-committed DOM overrides to skip no-op style/attribute updates during 60fps animation.
    private string? _lastDetailTransform;
    private string? _lastDetailOpacity;
    private string? _lastDetailVisibility;
    private string? _lastDetailPointerEvents;
    private bool? _lastRootOpen;
    private bool? _lastRootFanned;
    private int _lastRootPosition = int.MinValue;

    /// <summary>The heading above the stack, also its accessible name.</summary>
    public string Label { get; set; } = WalletStackSamples.Label;

    /// <summary>ISO 4217 currency code for balances and activity (default <c>"USD"</c>).</summary>
    public string Currency { get; set; } = "USD";

    /// <summary>Backwards-compatible currency symbol override when set to a value other than <c>"$"</c> with default <see cref="Currency"/>.</summary>
    public string CurrencySymbol { get; set; } = "$";

    /// <summary>Culture used to format balances, activity amounts, and header integers (<c>en-US</c> when null).</summary>
    public CultureInfo? Culture { get; set; }

    /// <summary>Cards in stack order (index 0 in front). Defaults to <see cref="WalletStackSamples.Cards"/>.</summary>
    public IReadOnlyList<WalletStackCard>? Cards { get; set; }

    /// <summary>Optional initial/controlled index of the front card.</summary>
    public int? Position { get; set; }

    /// <summary>Optional initial/controlled open card.</summary>
    public WalletStackCard? SelectedCard { get; set; }

    /// <summary>Optional initial/controlled open card id.</summary>
    public string? SelectedCardId { get; set; }

    /// <summary>Whether hovering with a mouse fans the stack and lifts hovered cards (default true).</summary>
    public bool IsFanEnabled { get; set; } = true;

    /// <summary>Whether hovered cards tilt toward the mouse and shift their specular light (default true).</summary>
    public bool IsTiltEnabled { get; set; } = true;

    /// <summary>Optional explicit wallet width in px (defaults to max 296px; scales every cqw detail proportionally).</summary>
    public double? Width { get; set; }

    /// <summary>Optional per-instance motion level override (defaults to theme <see cref="ArcThemeState.MotionLevel"/>).</summary>
    public ArcMotionLevel? MotionLevel { get; set; }

    /// <summary>Optional localized labels override; when null, defaults resolve from the active localization catalogs.</summary>
    public WalletStackLabels? Labels { get; set; }

    /// <summary>Backwards-compatible callback invoked when a card opens, switches, or returns to the stack.</summary>
    public Action<WalletStackCard?>? OnSelectedCardChanged { get; set; }

    /// <summary>Rich selection callback receiving <c>(oldCard, newCard)</c>.</summary>
    public Action<WalletStackCard?, WalletStackCard?>? OnCardSelectionChanged { get; set; }

    /// <summary>Callback invoked when another card comes to the front: <c>(oldPosition, newPosition, frontCard)</c>.</summary>
    public Action<int, int, WalletStackCard?>? OnPositionChanged { get; set; }

    /// <summary>Additional CSS classes merged onto the root element.</summary>
    public string? Class { get; set; }

    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    /// <summary>Whether a card is currently open.</summary>
    public bool IsOpen => _open is not null;

    /// <summary>Index of the currently front (or open) card.</summary>
    public int FrontIndex => _raised >= 0 && _open is not null
        ? _raised
        : Math.Clamp(_front, 0, Math.Max(0, _activeCards.Count - 1));

    /// <summary>The currently open card, or null while all cards are in the stack.</summary>
    public WalletStackCard? CurrentSelectedCard => _open;

    /// <summary>Current continuous stack position (read by tests).</summary>
    internal double StackPosition => _position;

    /// <summary>Current fan amount (0..1, read by tests).</summary>
    internal double FanAmount => _fan;

    /// <summary>Summed raise of all cards (0 closed, 1 open; read by tests).</summary>
    internal double OpenAmount
    {
        get
        {
            double sum = 0.0;
            for (int i = 0; i < _slots.Count; i++)
            {
                sum += _slots[i].Raise;
            }
            return sum;
        }
    }

    /// <summary>Brings the next card to the front (or opens the next card while one is open).</summary>
    public void Next() => Step(1, focus: false);

    /// <summary>Brings the previous card to the front (or opens the previous card while one is open).</summary>
    public void Previous() => Step(-1, focus: false);

    /// <summary>Brings card <paramref name="index"/> to the front (or switches the open card to it).</summary>
    public void GoTo(int index) => Navigate(index, velocity: 0.0, focus: false);

    /// <summary>Opens <paramref name="card"/> if it belongs to the current deck.</summary>
    public void Open(WalletStackCard card)
    {
        int index = FindCardIndex(card);
        if (index >= 0)
        {
            OpenCard(index, velocity: 0.0);
        }
    }

    /// <summary>Opens the card at <paramref name="index"/>.</summary>
    public void Open(int index)
    {
        if (index >= 0 && index < _activeCards.Count)
        {
            OpenCard(index, velocity: 0.0);
        }
    }

    /// <summary>Returns the open card to the stack.</summary>
    public void Close() => CloseCard(velocity: 0.0, focus: false);

    protected override void OnUnmount()
    {
        _animTimer?.Dispose();
        _animTimer = null;
        _activePointerId = -1;
        _dragMode = DragMode.None;
    }

    protected override Node Build()
    {
        var tokens = ArcThemeManager.Tokens;
        var motion = ResolveMotionLevel(subscribe: true);
        var labels = EffectiveLabels;
        var cards = Cards is { Count: > 0 } ? Cards : s_defaultCards;
        bool isDark = tokens.IsDark;

        string? symbolOverride = string.Equals(Currency, "USD", StringComparison.OrdinalIgnoreCase) &&
                                 !string.Equals(CurrencySymbol, "$", StringComparison.Ordinal)
            ? CurrencySymbol
            : null;
        _format = new WalletStackFormat(Currency, Culture, symbolOverride);

        double walletWidth = Width is { } explicitW && double.IsFinite(explicitW) && explicitW > 40.0
            ? explicitW
            : WalletStackGeometry.DefaultWalletWidth;
        _geometry = new WalletStackGeometry(walletWidth);

        SyncCardsAndProps(cards, motion);

        float stageWidth = (float)(_geometry.CardWidth + 2.0 * WalletStackGeometry.Inset);
        float stageHeight = (float)_geometry.StageHeight;
        float cardWidth = (float)_geometry.CardWidth;
        float cardHeight = (float)_geometry.CardHeight;
        float shadowMargin = (float)WalletStackGeometry.ShadowMargin;
        float cardLeftInSpill = shadowMargin + (float)WalletStackGeometry.Inset;
        float cardTopInSpill = (float)WalletStackGeometry.Inset;
        float detailTop = (float)WalletStackLayout.DetailTop(_geometry);
        float detailHeight = MathF.Max(80f, stageHeight - detailTop - 36f);

        bool fullMotion = motion == ArcMotionLevel.Full;
        double openAmt = OpenAmount;
        var (detailOff, detailOp) = WalletStackLayout.Detail(openAmt);
        bool detailVisible = openAmt > 0.001 || _open is not null;

        // Build detail panel (sits behind cards inside the stage)
        var detailSurface = new DrawingSurface(ctx =>
        {
            var currentTokens = ArcThemeManager.PeekTokens();
            WalletStackDetailPainter.Paint(
                ctx.DrawingContext,
                ctx.ContentBox,
                ctx.TextEngine,
                _detailCard,
                _format,
                _detailBalance,
                _detailBodyOpacity,
                _rowOpacity,
                _rowOffset,
                currentTokens);
        })
        {
            Ref = _detailSurfaceRef,
            Width = cardWidth,
            Height = detailHeight,
            Class = "block h-full w-full pointer-events-none",
        };
        detailSurface.Attributes["aria-hidden"] = "true";

        var detailWrap = new Div
        {
            Ref = _detailWrapRef,
            Class = "absolute",
            Style = FormattableString.Invariant(
                $"left: {cardLeftInSpill:0.##}px; top: {detailTop:0.##}px; width: {cardWidth:0.##}px; height: {detailHeight:0.##}px; transform: translateY({detailOff:0.##}px); opacity: {detailOp:0.###}; pointer-events: {(detailOp > 0.99 ? "auto" : "none")}; visibility: {(detailVisible ? "visible" : "hidden")};"),
            Children = [detailSurface],
        };
        detailWrap.Attributes["data-slot"] = "arc-wallet-stack-detail";
        detailWrap.Attributes["data-card-id"] = _detailCard?.Id ?? string.Empty;
        detailWrap.Attributes["data-balance"] = _detailCard is { } dc ? _format.Money(dc.Balance) : string.Empty;
        detailWrap.Attributes["role"] = "region";
        if (_detailCard is not null)
        {
            detailWrap.Attributes["aria-label"] = labels.ActivityName(_detailCard);
        }

        // Build card slots in back-to-front order so index 0 renders and hit-tests on top!
        // First compute all poses so Glass cards can trim their backdrop read to the visible exposed strip.
        for (int i = 0; i < cards.Count; i++)
        {
            int tuckRank = WalletStackLayout.TuckRank(i, _raised, _previousRaised);
            _slots[i].LastPose = WalletStackLayout.Pose(i, cards.Count, _geometry, _position, _fan, _slots[i].Lift, openAmt, _slots[i].Raise, tuckRank);
        }
        for (int i = 0; i < cards.Count; i++)
        {
            if (cards[i].Material == WalletStackMaterial.Glass)
            {
                _slots[i].GlassBackdropHeight = ComputeGlassBackdropHeight(i);
            }
        }

        var stageChildren = new NodeList(cards.Count + 1) { detailWrap };
        int front = FrontIndex;
        for (int i = cards.Count - 1; i >= 0; i--)
        {
            int idx = i;
            var card = cards[idx];
            var slotState = _slots[idx];
            var pose = slotState.LastPose;

            // Soft drop shadow surface (bleeds around card box so 34px/60px blur never clips)
            var shadowSurface = new DrawingSurface(ctx =>
            {
                var currentTokens = ArcThemeManager.PeekTokens();
                var cardLocal = new Rect(96f, 48f, cardWidth, cardHeight);
                WalletStackCardPainter.PaintSlotShadow(ctx.DrawingContext, cardLocal, slotState.LastPose.Shadow, currentTokens.IsDark);
            })
            {
                Ref = slotState.ShadowSurfaceRef,
                ClipToBounds = false,
                Class = "pointer-events-none absolute block",
                Style = "left: -96px; top: -48px; right: -96px; bottom: -110px;",
            };
            shadowSurface.Attributes["aria-hidden"] = "true";

            // Card face surface (12px bleed for contact shadow & 2px focus ring).
            var faceSurface = new DrawingSurface(ctx =>
            {
                var currentTokens = ArcThemeManager.PeekTokens();
                var cardLocal = new Rect(12f, 12f, cardWidth, cardHeight);
                slotState.LastPaintedTiltX = slotState.TiltX;
                slotState.LastPaintedTiltY = slotState.TiltY;
                slotState.LastPaintedLight = slotState.Light;
                WalletStackCardPainter.PaintCardFace(
                    ctx.DrawingContext,
                    cardLocal,
                    ctx.Scale,
                    ctx.TextEngine,
                    card,
                    currentTokens.IsDark,
                    labels,
                    slotState.TiltX,
                    slotState.TiltY,
                    slotState.Light,
                    slotState.FocusVisible,
                    currentTokens.FocusRing,
                    card.Material == WalletStackMaterial.Glass ? slotState.GlassBackdropHeight : float.PositiveInfinity);
            })
            {
                Ref = slotState.FaceSurfaceRef,
                ClipToBounds = false,
                Class = "pointer-events-none absolute block",
                Style = "left: -12px; top: -12px; right: -12px; bottom: -12px;",
            };
            faceSurface.Attributes["aria-hidden"] = "true";

            string? tiltCss = FormatCardViewTransform(slotState);
            bool isExpanded = _open is not null && idx == _raised;
            var cardView = new Div
            {
                Ref = slotState.ViewRef,
                TabIndex = idx == front ? 0 : -1,
                Class = "absolute inset-0 cursor-pointer select-none outline-none",
                Style = tiltCss is not null
                    ? FormattableString.Invariant($"transform-origin: 50% 50%; transform: {tiltCss};")
                    : "transform-origin: 50% 50%;",
                OnPointerEnter = e => HandleCardPointerEnter(idx, e),
                OnPointerMove = e => HandleCardPointerMove(idx, e),
                OnPointerLeave = e => HandleCardPointerLeave(idx, e),
                OnPointerDown = e => HandleCardPointerDown(idx, e),
                OnPointerUp = HandlePointerUp,
                OnPointerCancel = HandlePointerCancel,
                OnFocus = _ => HandleCardFocus(idx),
                OnBlur = _ => HandleCardBlur(idx),
                OnKeyDown = HandleKeyDown,
                Children = [faceSurface],
            };
            cardView.Attributes["data-slot"] = "arc-wallet-stack-card";
            cardView.Attributes["data-card-id"] = card.Id;
            cardView.Attributes["data-card-index"] = idx.ToString(CultureInfo.InvariantCulture);
            cardView.Attributes["data-material"] = card.Material.ToString().ToLowerInvariant();
            cardView.Attributes["data-expanded"] = isExpanded ? "true" : "false";
            cardView.Attributes["role"] = "button";
            cardView.Attributes["aria-expanded"] = isExpanded ? "true" : "false";
            cardView.Attributes["aria-label"] = labels.CardName(card, idx + 1, cards.Count, _format.Money(card.Balance));

            double clampedOpacity = Math.Clamp(pose.Opacity, 0.0, 1.0);
            string slotStyle = FormattableString.Invariant(
                $"left: {cardLeftInSpill:0.##}px; top: {cardTopInSpill:0.##}px; width: {cardWidth:0.##}px; height: {cardHeight:0.##}px; transform-origin: 50% 0%; pointer-events: {(clampedOpacity > 0.01 ? "auto" : "none")};");

            var slotWrap = new Div
            {
                Key = card.Id,
                Ref = slotState.SlotRef,
                Class = "absolute",
                Style = slotStyle,
                Children = [shadowSurface, cardView],
            };
            stageChildren.Add(slotWrap);
        }

        // Vertically-clipped spill container (clips pocket cleanly at stage bottom while allowing 96px horizontal shadow spill).
        var spillClip = new Div
        {
            Class = "pointer-events-none absolute overflow-hidden",
            Style = FormattableString.Invariant($"top: 0; bottom: 0; left: -{shadowMargin:0}px; right: -{shadowMargin:0}px;"),
            Children = stageChildren,
        };

        var stage = new Div
        {
            Ref = _stageRef,
            Class = "relative select-none",
            Style = FormattableString.Invariant(
                $"width: {stageWidth:0.##}px; height: {stageHeight:0.##}px; margin-left: -{WalletStackGeometry.Inset:0}px; margin-right: -{WalletStackGeometry.Inset:0}px;"),
            OnPointerEnter = HandleStagePointerEnter,
            OnPointerMove = HandleStagePointerMove,
            OnPointerLeave = HandleStagePointerLeave,
            OnPointerUp = HandlePointerUp,
            OnPointerCancel = HandlePointerCancel,
            Children = [spillClip],
        };
        stage.Attributes["data-slot"] = "arc-wallet-stack-stage";
        stage.Attributes["aria-label"] = Label;
        stage.Attributes["aria-description"] = labels.KeyboardHint;

        // Header right: rolling counter + "All cards" pill button
        string countBefore = labels.CountBefore(cards.Count);
        string countAfter = labels.CountAfter(cards.Count);
        string countText = countBefore + _countCurrent + countAfter;

        var countSurface = new DrawingSurface(ctx =>
        {
            var currentTokens = ArcThemeManager.PeekTokens();
            var lbl = labels;
            WalletStackCardPainter.PaintHeaderCount(
                ctx.DrawingContext,
                ctx.ContentBox,
                ctx.TextEngine,
                lbl.CountBefore(_activeCards.Count),
                _countCurrent,
                _countPrevious,
                lbl.CountAfter(_activeCards.Count),
                _countRollProgress,
                _countDirection,
                ResolveMotionLevel(subscribe: false) == ArcMotionLevel.Full,
                currentTokens.TextMuted);
        })
        {
            Ref = _countSurfaceRef,
            Width = 104f,
            Height = (float)WalletStackGeometry.HeaderHeight,
            Class = "block h-full w-full pointer-events-none",
        };
        countSurface.Attributes["aria-hidden"] = "true";

        double countScale = fullMotion ? 0.96 + 0.04 * _countShown : 1.0;
        var countWrap = new Div
        {
            Ref = _countWrapRef,
            Class = "pointer-events-none absolute right-0 top-0 flex items-center justify-end",
            Style = FormattableString.Invariant(
                $"width: 104px; height: {WalletStackGeometry.HeaderHeight:0}px; transform-origin: 100% 50%; transform: scale({countScale:0.####}); opacity: {_countShown:0.###}; visibility: {(_countShown > 0.001 || _open is null ? "visible" : "hidden")};"),
            Children = [countSurface],
        };
        countWrap.Attributes["data-slot"] = "arc-wallet-stack-count";
        countWrap.Attributes["data-text"] = countText;
        countWrap.Attributes["aria-hidden"] = "true";

        double btnScale = fullMotion ? 0.96 + 0.04 * _buttonShown : 1.0;
        var allCardsBtn = new UIButton
        {
            Ref = _allCardsRef,
            TabIndex = _open is not null ? 0 : -1,
            Class = "inline-flex items-center rounded-full border border-border bg-surface text-sm font-medium text-foreground hover:bg-surface-muted cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring focus-visible:ring-offset-2",
            Style = FormattableString.Invariant(
                $"position: absolute; right: 0; top: 0; height: {WalletStackGeometry.HeaderHeight:0}px; padding: 0 12px 0 10px; gap: 6px; white-space: nowrap; transform-origin: 100% 50%; transform: scale({btnScale:0.####}); opacity: {_buttonShown:0.###}; pointer-events: {(_open is not null ? "auto" : "none")}; visibility: {(_buttonShown > 0.001 || _open is not null ? "visible" : "hidden")};"),
            OnClick = _ =>
            {
                int index = _raised;
                CloseCard(velocity: 0.0, focus: false);
                FocusCard(index);
            },
            Children =
            [
                ArcSpecialParts.Glyph(ArcIcons.ChevronLeft, "size-4 shrink-0 pointer-events-none"),
                new UIText(labels.AllCards) { Class = "text-sm font-medium leading-none text-foreground" },
            ],
        };
        allCardsBtn.Attributes["type"] = "button";
        allCardsBtn.Attributes["data-slot"] = "arc-wallet-stack-back";
        allCardsBtn.Attributes["aria-label"] = labels.AllCards;

        var header = new Div
        {
            Class = "flex w-full items-center justify-between gap-3",
            Style = FormattableString.Invariant($"height: {WalletStackGeometry.HeaderHeight:0}px;"),
            Children =
            [
                new UIText(Label)
                {
                    Class = "min-w-0 flex-1 truncate font-medium text-foreground",
                    Style = "font-size: 16px; letter-spacing: -0.03em; line-height: 1.2;",
                },
                new Div
                {
                    Class = "relative shrink-0",
                    Style = FormattableString.Invariant($"width: 120px; height: {WalletStackGeometry.HeaderHeight:0}px;"),
                    Children = [countWrap, allCardsBtn],
                },
            ],
        };

        var root = new Div
        {
            Ref = _rootRef,
            Class = "relative flex flex-col text-foreground select-none",
            Style = FormattableString.Invariant($"width: {cardWidth:0.##}px;"),
            Children = [header, stage],
        };

        var styled = ArcSpecialParts.Style(root, "arc-wallet-stack", null, Class, Rest);
        styled.Attributes["role"] = "group";
        styled.Attributes["aria-label"] = Label;
        styled.Attributes["data-open"] = _open is not null ? "true" : "false";
        styled.Attributes["data-fanned"] = _fan > 0.5 ? "true" : "false";
        styled.Attributes["data-dragging"] = _dragMode != DragMode.None ? "true" : "false";
        styled.Attributes["data-position"] = front.ToString(CultureInfo.InvariantCulture);
        _ = isDark;

        _buildVersion++;
        UseEffect(() =>
        {
            // Visual overrides survive rebuilds and stay on reused elements, so re-apply slot poses after every build.
            for (int i = 0; i < _slots.Count; i++)
            {
                ApplySlotVisual(_slots[i], _slots[i].LastPose, force: true);
            }
            if (_countWrapRef.Current is { } wrap)
            {
                int total = _activeCards.Count;
                wrap.SetAttributeOverride("data-text", labels.CountBefore(total) + _countCurrent + labels.CountAfter(total));
            }
            if (_detailCard is { } detailCard)
            {
                SyncDetailAttributes(detailCard);
            }
            return null;
        }, labels, _buildVersion);

        return styled;
    }

    private WalletStackLabels EffectiveLabels => Labels ?? WalletStackLabels.ResolveCached(ArcLocalization.ResolveManager(this));

    private ArcMotionLevel ResolveMotionLevel(bool subscribe)
    {
        if (MotionLevel.HasValue)
        {
            return MotionLevel.Value;
        }
        return subscribe ? ArcThemeManager.Current.MotionLevel : ArcThemeManager.Peek().MotionLevel;
    }

    private void SyncCardsAndProps(IReadOnlyList<WalletStackCard> cards, ArcMotionLevel motion)
    {
        bool listChanged = !_initialized || _activeCards.Count != cards.Count;
        if (!listChanged)
        {
            for (int i = 0; i < cards.Count; i++)
            {
                if (!string.Equals(_activeCards[i].Id, cards[i].Id, StringComparison.Ordinal))
                {
                    listChanged = true;
                    break;
                }
            }
        }

        _activeCards = cards;

        if (listChanged)
        {
            WalletStackCard? prevOpen = _open;
            _slots.Clear();
            for (int i = 0; i < cards.Count; i++)
            {
                _slots.Add(new CardSlotState());
            }

            int openIndex = -1;
            if (SelectedCard is not null)
            {
                openIndex = FindCardIndex(SelectedCard);
            }
            else if (!string.IsNullOrEmpty(SelectedCardId))
            {
                openIndex = FindCardIndexById(SelectedCardId);
            }
            else if (prevOpen is not null)
            {
                openIndex = FindCardIndex(prevOpen);
            }

            _raised = openIndex;
            _previousRaised = -1;
            int initialFront = Math.Clamp(openIndex >= 0 ? openIndex : (Position ?? _front), 0, Math.Max(0, cards.Count - 1));
            _front = initialFront;
            _position = initialFront;
            _positionTarget = initialFront;
            _positionVel = 0.0;
            _fan = 0.0;
            _fanTarget = 0.0;
            _fanVel = 0.0;
            _hoveredIndex = -1;
            _pressedIndex = -1;

            if (openIndex >= 0)
            {
                _slots[openIndex].Raise = 1.0;
                _slots[openIndex].RaiseTarget = 1.0;
                _open = cards[openIndex];
                _countShown = _countShownStart = _countShownTarget = 0.0;
                _buttonShown = _buttonShownStart = _buttonShownTarget = 1.0;
                SnapDetailToCard(_open);
            }
            else
            {
                _open = null;
                _countShown = _countShownStart = _countShownTarget = 1.0;
                _buttonShown = _buttonShownStart = _buttonShownTarget = 0.0;
                ResetDetail();
            }

            _countValue = cards.Count == 0 ? 0 : FrontIndex + 1;
            _countCurrent = _format.Integer(_countValue);
            _countPrevious = null;
            _countRollProgress = 1.0;
            _countRollElapsed = CountRollSeconds;

            _initialized = true;
            _lastPositionProp = Position;
            _lastSelectedCardProp = SelectedCard;
            _lastSelectedIdProp = SelectedCardId;
            _lastMotionLevel = motion;
            return;
        }

        if (_lastMotionLevel != motion)
        {
            _lastMotionLevel = motion;
            if (motion != ArcMotionLevel.Full)
            {
                SnapMotionForReduced(motion);
            }
        }

        if (!IsFanEnabled && (_fanTarget > 0.0 || _fan > 0.0))
        {
            SetFan(0.0);
        }

        if (!IsTiltEnabled)
        {
            for (int i = 0; i < _slots.Count; i++)
            {
                LeaveTilt(_slots[i]);
            }
        }

        // Sync controlled Position prop when changed by parent
        if (Position != _lastPositionProp)
        {
            _lastPositionProp = Position;
            if (Position is { } p)
            {
                Navigate(p, velocity: 0.0, focus: false);
            }
        }

        // Sync controlled SelectedCard / SelectedCardId when changed by parent
        if (!ReferenceEquals(SelectedCard, _lastSelectedCardProp))
        {
            _lastSelectedCardProp = SelectedCard;
            if (SelectedCard is { } sc)
            {
                int idx = FindCardIndex(sc);
                if (idx >= 0) OpenCard(idx, 0.0);
                else CloseCard(0.0, false);
            }
            else if (SelectedCardId is null)
            {
                CloseCard(0.0, false);
            }
        }
        else if (!string.Equals(SelectedCardId, _lastSelectedIdProp, StringComparison.Ordinal))
        {
            _lastSelectedIdProp = SelectedCardId;
            if (!string.IsNullOrEmpty(SelectedCardId))
            {
                int idx = FindCardIndexById(SelectedCardId);
                if (idx >= 0) OpenCard(idx, 0.0);
                else CloseCard(0.0, false);
            }
            else if (SelectedCard is null)
            {
                CloseCard(0.0, false);
            }
        }
    }

    private int FindCardIndex(WalletStackCard card)
    {
        for (int i = 0; i < _activeCards.Count; i++)
        {
            if (ReferenceEquals(_activeCards[i], card) ||
                (card.Id.Length > 0 && string.Equals(_activeCards[i].Id, card.Id, StringComparison.Ordinal)))
            {
                return i;
            }
        }
        return -1;
    }

    private int FindCardIndexById(string id)
    {
        for (int i = 0; i < _activeCards.Count; i++)
        {
            if (string.Equals(_activeCards[i].Id, id, StringComparison.Ordinal))
            {
                return i;
            }
        }
        return -1;
    }

    private void SnapMotionForReduced(ArcMotionLevel motion)
    {
        _position = _positionTarget;
        _positionVel = 0.0;
        _fan = _fanTarget;
        _fanVel = 0.0;
        for (int i = 0; i < _slots.Count; i++)
        {
            var s = _slots[i];
            s.Lift = s.LiftTarget;
            s.LiftVel = 0.0;
            s.Raise = s.RaiseTarget;
            s.RaiseVel = 0.0;
            s.TiltX = s.TiltTargetX = 0.0;
            s.TiltVx = 0.0;
            s.TiltY = s.TiltTargetY = 0.0;
            s.TiltVy = 0.0;
            s.Light = s.LightTarget = WalletStackLayout.RestLight;
            s.LightVel = 0.0;
            s.Press = s.PressTarget;
            s.PressElapsed = PressSeconds;
        }
        _detailBalance = _detailBalanceTarget;
        _detailBalanceVel = 0.0;
        for (int i = 0; i < WalletStackDetailPainter.MaxRows; i++)
        {
            _rowOffset[i] = 0.0;
            _rowOffsetVel[i] = 0.0;
            if (motion == ArcMotionLevel.Off)
            {
                _rowOpacity[i] = _detailCard is not null ? 1.0 : 0.0;
                _rowOpacityElapsed[i] = RowFadeSeconds;
            }
        }
        if (motion == ArcMotionLevel.Off)
        {
            _countShown = _countShownTarget;
            _buttonShown = _buttonShownTarget;
            _countRollProgress = 1.0;
            _countPrevious = null;
            _detailBodyOpacity = _detailBodyTarget;
        }
    }

    // -------------------------------------------------------------------------
    // Public / Internal Navigation & Selection
    // -------------------------------------------------------------------------

    private void Step(int delta, bool focus)
    {
        if (_activeCards.Count == 0)
        {
            return;
        }
        int from = _open is not null ? _raised : _front;
        Navigate(from + delta, velocity: 0.0, focus: focus);
    }

    private void Navigate(int index, double velocity, bool focus)
    {
        if (_activeCards.Count == 0)
        {
            return;
        }
        index = Math.Clamp(index, 0, _activeCards.Count - 1);
        if (_open is not null)
        {
            if (index != _raised)
            {
                OpenCard(index, velocity: 0.0);
            }
        }
        else
        {
            SettlePosition(index, velocity);
        }
        if (focus)
        {
            FocusCard(index);
        }
    }

    private void SettlePosition(int index, double velocity)
    {
        bool full = ResolveMotionLevel(subscribe: false) == ArcMotionLevel.Full;
        bool alreadyHeadingThere = Math.Abs(_positionTarget - index) < 1e-6;
        _positionTarget = index;
        if (!full || Root?.Clock is null)
        {
            _position = index;
            _positionVel = 0.0;
        }
        else if (!alreadyHeadingThere || Math.Abs(velocity) > 1e-6)
        {
            _positionVel = velocity;
        }

        if (_front != index)
        {
            SetPosition(index);
        }

        ApplyAllToDom();
        EnsureAnim();
    }

    private void SetPosition(int index)
    {
        int old = _front;
        _front = index;
        UpdateCount(animate: true);
        UpdateTabStopsAndAttrs();
        if (old != index)
        {
            OnPositionChanged?.Invoke(old, index, _activeCards[index]);
        }
    }

    private void ActivateCard(int index, bool keyboard)
    {
        if (_open is not null && index == _raised)
        {
            CloseCard(velocity: 0.0, focus: keyboard);
        }
        else
        {
            OpenCard(index, velocity: 0.0);
        }
    }

    private void OpenCard(int index, double velocity)
    {
        if (index < 0 || index >= _activeCards.Count || index >= _slots.Count)
        {
            return;
        }
        var old = _open;
        var card = _activeCards[index];
        if (ReferenceEquals(old, card) && _raised == index)
        {
            return;
        }

        bool full = ResolveMotionLevel(subscribe: false) == ArcMotionLevel.Full;
        bool hasClock = Root?.Clock is not null;

        if (old is not null && _raised >= 0 && _raised < _slots.Count)
        {
            _previousRaised = _raised;
            _slots[_raised].RaiseTarget = 0.0;
            if (!full || !hasClock)
            {
                _slots[_raised].Raise = 0.0;
                _slots[_raised].RaiseVel = 0.0;
            }
        }
        else
        {
            _previousRaised = -1;
        }

        _raised = index;
        _slots[index].RaiseTarget = 1.0;
        if (!full || !hasClock)
        {
            _slots[index].Raise = 1.0;
            _slots[index].RaiseVel = 0.0;
        }
        else
        {
            _slots[index].RaiseVel = velocity;
        }

        SetFan(0.0);
        ClearHover();

        _positionTarget = index;
        if (!full || !hasClock)
        {
            _position = index;
            _positionVel = 0.0;
        }

        _open = card;
        if (_front != index)
        {
            SetPosition(index);
        }
        else
        {
            UpdateTabStopsAndAttrs();
        }

        UpdateHeader(animate: old is null);
        ShowDetail(card, previousCard: old);
        OnSelectedCardChanged?.Invoke(card);
        OnCardSelectionChanged?.Invoke(old, card);
        ApplyAllToDom();
        EnsureAnim();
    }

    private void CloseCard(double velocity, bool focus)
    {
        var old = _open;
        if (old is null || _raised < 0 || _raised >= _slots.Count)
        {
            return;
        }
        int index = _raised;
        bool full = ResolveMotionLevel(subscribe: false) == ArcMotionLevel.Full;
        bool hasClock = Root?.Clock is not null;

        _previousRaised = -1;
        _slots[index].RaiseTarget = 0.0;
        if (!full || !hasClock)
        {
            _slots[index].Raise = 0.0;
            _slots[index].RaiseVel = 0.0;
        }
        else
        {
            _slots[index].RaiseVel = velocity;
        }

        _open = null;
        ResetDetail();
        if (_pointerInside && _hoverIsMouse)
        {
            SetFan(1.0);
        }
        UpdateCount(animate: false);
        UpdateTabStopsAndAttrs();
        UpdateHeader(animate: true);
        OnSelectedCardChanged?.Invoke(null);
        OnCardSelectionChanged?.Invoke(old, null);
        if (focus)
        {
            FocusCard(index);
        }
        ApplyAllToDom();
        EnsureAnim();
    }

    private void FocusCard(int index)
    {
        if (index >= 0 && index < _slots.Count)
        {
            _slots[index].ViewRef.Current?.Focus();
        }
    }

    // -------------------------------------------------------------------------
    // Header Count Roll & All-Cards Pill Cross-Fade
    // -------------------------------------------------------------------------

    private void UpdateCount(bool animate)
    {
        int total = _activeCards.Count;
        int nextVal = total == 0 ? 0 : FrontIndex + 1;
        string nextText = _format.Integer(nextVal);
        bool changed = !string.Equals(nextText, _countCurrent, StringComparison.Ordinal);
        var motion = ResolveMotionLevel(subscribe: false);

        if (changed && animate && _countCurrent.Length > 0 && motion != ArcMotionLevel.Off && Root?.Clock is not null)
        {
            _countDirection = nextVal >= _countValue ? 1 : -1;
            _countPrevious = _countCurrent;
            _countRollElapsed = 0.0;
            _countRollProgress = 0.0;
        }
        else if (!animate || motion == ArcMotionLevel.Off || Root?.Clock is null)
        {
            _countPrevious = null;
            _countRollElapsed = CountRollSeconds;
            _countRollProgress = 1.0;
        }

        _countValue = nextVal;
        _countCurrent = nextText;

        if (_countWrapRef.Current is { } wrap)
        {
            var lbl = EffectiveLabels;
            wrap.SetAttributeOverride("data-text", lbl.CountBefore(total) + _countCurrent + lbl.CountAfter(total));
        }
        InvalidateCount();
    }

    private void UpdateHeader(bool animate)
    {
        bool open = _open is not null;
        var motion = ResolveMotionLevel(subscribe: false);
        double countTarget = open ? 0.0 : 1.0;
        double btnTarget = open ? 1.0 : 0.0;

        if (!animate || motion == ArcMotionLevel.Off || Root?.Clock is null)
        {
            _countShown = _countShownStart = _countShownTarget = countTarget;
            _countShownElapsed = _countShownDuration = HeaderEnterSeconds;
            _countShownDelay = 0.0;
            _buttonShown = _buttonShownStart = _buttonShownTarget = btnTarget;
            _buttonShownElapsed = _buttonShownDuration = HeaderEnterSeconds;
            _buttonShownDelay = 0.0;
        }
        else
        {
            _countShownStart = _countShown;
            _countShownTarget = countTarget;
            _countShownElapsed = 0.0;
            _countShownDuration = open ? HeaderExitSeconds : HeaderEnterSeconds;
            _countShownDelay = open ? 0.0 : HeaderEnterDelaySeconds;

            _buttonShownStart = _buttonShown;
            _buttonShownTarget = btnTarget;
            _buttonShownElapsed = 0.0;
            _buttonShownDuration = open ? HeaderEnterSeconds : HeaderExitSeconds;
            _buttonShownDelay = open ? HeaderEnterDelaySeconds : 0.0;
        }
        ApplyHeaderPresence();
    }

    // -------------------------------------------------------------------------
    // Activity Detail Transitions (Body Fade, Balance Count-Up, Row Stagger)
    // -------------------------------------------------------------------------

    private void ShowDetail(WalletStackCard card, WalletStackCard? previousCard)
    {
        var motion = ResolveMotionLevel(subscribe: false);
        if (motion == ArcMotionLevel.Off || Root?.Clock is null)
        {
            SnapDetailToCard(card);
            return;
        }

        if (previousCard is not null && !ReferenceEquals(previousCard, card) && _detailCard is not null)
        {
            // Switching open cards: fade old body out over 180ms first, then reveal new card.
            _pendingDetailCard = card;
            _detailBodyExiting = true;
            _detailBodyStart = _detailBodyOpacity;
            _detailBodyTarget = 0.0;
            _detailBodyElapsed = 0.0;
            _detailBodyDuration = DetailExitSeconds;
            return;
        }

        BeginDetailEnter(card, fromBalance: 0.0);
    }

    private void BeginDetailEnter(WalletStackCard card, double fromBalance)
    {
        var motion = ResolveMotionLevel(subscribe: false);
        bool full = motion == ArcMotionLevel.Full;
        _detailCard = card;
        _pendingDetailCard = null;
        _detailBodyExiting = false;

        _detailBodyStart = 0.0;
        _detailBodyOpacity = 0.0;
        _detailBodyTarget = 1.0;
        _detailBodyElapsed = 0.0;
        _detailBodyDuration = DetailEnterSeconds;

        _detailBalanceTarget = (double)card.Balance;
        if (full && Root?.Clock is not null)
        {
            _detailBalance = fromBalance;
            _detailBalanceVel = 0.0;
        }
        else
        {
            _detailBalance = _detailBalanceTarget;
            _detailBalanceVel = 0.0;
        }

        for (int i = 0; i < WalletStackDetailPainter.MaxRows; i++)
        {
            _rowDelay[i] = (80.0 + 56.0 * i) / 1000.0;
            _rowOpacity[i] = 0.0;
            _rowOpacityElapsed[i] = 0.0;
            _rowOffset[i] = full ? 10.0 : 0.0;
            _rowOffsetVel[i] = 0.0;
        }

        SyncDetailAttributes(card);
        InvalidateDetail();
    }

    private void SnapDetailToCard(WalletStackCard card)
    {
        _detailCard = card;
        _pendingDetailCard = null;
        _detailBodyExiting = false;
        _detailBodyOpacity = _detailBodyStart = _detailBodyTarget = 1.0;
        _detailBodyElapsed = _detailBodyDuration = DetailEnterSeconds;
        _detailBalance = _detailBalanceTarget = (double)card.Balance;
        _detailBalanceVel = 0.0;
        for (int i = 0; i < WalletStackDetailPainter.MaxRows; i++)
        {
            _rowDelay[i] = 0.0;
            _rowOpacity[i] = 1.0;
            _rowOpacityElapsed[i] = RowFadeSeconds;
            _rowOffset[i] = 0.0;
            _rowOffsetVel[i] = 0.0;
        }
        SyncDetailAttributes(card);
        InvalidateDetail();
    }

    private void ResetDetail()
    {
        _pendingDetailCard = null;
        _detailBodyExiting = false;
        // Keep _detailCard visible while the open spring closes (it fades out via WalletStackLayout.Detail(open)).
    }

    private void SyncDetailAttributes(WalletStackCard card)
    {
        if (_detailWrapRef.Current is { } el)
        {
            el.SetAttributeOverride("data-card-id", card.Id);
            el.SetAttributeOverride("data-balance", _format.Money(card.Balance));
            el.SetAttributeOverride("aria-label", EffectiveLabels.ActivityName(card));
        }
    }

    // -------------------------------------------------------------------------
    // Pointer, Hover, Tilt, Vertical Drag & Keyboard Input
    // -------------------------------------------------------------------------

    private void HandleStagePointerEnter(PointerEvent e)
    {
        if (e.PointerType != PointerType.Mouse)
        {
            return;
        }
        _pointerInside = true;
        _hoverIsMouse = true;
        if (_dragMode == DragMode.None && _open is null)
        {
            SetFan(1.0);
        }
    }

    private void HandleStagePointerMove(PointerEvent e)
    {
        if (_activePointerId >= 0 && e.PointerId == _activePointerId)
        {
            HandleActivePointerMove(e);
            return;
        }
        if (e.PointerType != PointerType.Mouse || _dragMode != DragMode.None)
        {
            return;
        }
        _hoverIsMouse = true;
        if (!_pointerInside)
        {
            _pointerInside = true;
            if (_open is null)
            {
                SetFan(1.0);
            }
        }
    }

    private void HandleStagePointerLeave(PointerEvent e)
    {
        if (e.PointerType != PointerType.Mouse)
        {
            return;
        }
        _pointerInside = false;
        if (_dragMode != DragMode.None)
        {
            return;
        }
        SetFan(0.0);
        ClearHover();
    }

    private void HandleCardPointerEnter(int index, PointerEvent e)
    {
        if (e.PointerType != PointerType.Mouse || _dragMode != DragMode.None)
        {
            return;
        }
        _pointerInside = true;
        _hoverIsMouse = true;
        if (_open is null)
        {
            SetFan(1.0);
        }
        SetHovered(index);
        UpdateTiltForCard(index, e.Position);
    }

    private void HandleCardPointerMove(int index, PointerEvent e)
    {
        if (_activePointerId >= 0 && e.PointerId == _activePointerId)
        {
            HandleActivePointerMove(e);
            return;
        }
        if (e.PointerType != PointerType.Mouse || _dragMode != DragMode.None)
        {
            return;
        }
        _hoverIsMouse = true;
        if (!_pointerInside)
        {
            _pointerInside = true;
            if (_open is null)
            {
                SetFan(1.0);
            }
        }
        SetHovered(index);
        UpdateTiltForCard(index, e.Position);
    }

    private void HandleCardPointerLeave(int index, PointerEvent e)
    {
        if (e.PointerType != PointerType.Mouse || _dragMode != DragMode.None)
        {
            return;
        }
        if (index >= 0 && index < _slots.Count)
        {
            LeaveTilt(_slots[index]);
        }
        if (_hoveredIndex == index)
        {
            SetHovered(-1);
        }
    }

    private void HandleCardPointerDown(int index, PointerEvent e)
    {
        if (e.PointerType == PointerType.Mouse && e.Button != PointerButtons.Left)
        {
            return;
        }
        if (index < 0 || index >= _slots.Count)
        {
            return;
        }

        _activePointerId = e.PointerId;
        _pressedIndex = index;
        _pressOrigin = e.Position;
        _dragMode = DragMode.None;
        _dragRejectedCrossAxis = false;
        _velCount = 0;
        _velHead = 0;
        RecordVelocitySample(e.Position.Y);

        _stageRef.Current?.SetPointerCapture(e.PointerId);
        SetPress(_slots[index], down: true);
    }

    private void HandleActivePointerMove(PointerEvent e)
    {
        double dx = e.Position.X - _pressOrigin.X;
        double dy = e.Position.Y - _pressOrigin.Y;
        RecordVelocitySample(e.Position.Y);

        if (_dragMode == DragMode.None)
        {
            if (_dragRejectedCrossAxis)
            {
                return;
            }
            if (Math.Abs(dx) >= WalletStackGesture.Threshold && Math.Abs(dx) > Math.Abs(dy))
            {
                _dragRejectedCrossAxis = true;
                return;
            }
            if (Math.Abs(dy) >= WalletStackGesture.Threshold)
            {
                BeginDrag(dy);
            }
            return;
        }

        double offset = dy - _dragZero;
        if (_dragMode == DragMode.Stack)
        {
            _position = WalletStackGesture.DragPosition(_dragStart, offset, _dragDistance, _activeCards.Count);
            _positionTarget = _position;
            _positionVel = 0.0;
        }
        else if (_dragMode == DragMode.Open && _raised >= 0 && _raised < _slots.Count)
        {
            double nextRaise = WalletStackGesture.OpenAmount(_dragStart, offset, _dragDistance, _geometry.CardWidth);
            _slots[_raised].Raise = nextRaise;
            _slots[_raised].RaiseTarget = nextRaise;
            _slots[_raised].RaiseVel = 0.0;
        }

        ApplyAllToDom();
    }

    private void BeginDrag(double dy)
    {
        if (_activeCards.Count == 0)
        {
            return;
        }

        if (_open is not null)
        {
            // Only the open card can be pulled; drags on tucked cards remain clicks.
            if (_pressedIndex != _raised || _raised < 0 || _raised >= _slots.Count)
            {
                _dragRejectedCrossAxis = true;
                return;
            }
            _dragMode = DragMode.Open;
            _dragStart = _slots[_raised].Raise;
            _dragDistance = WalletStackLayout.OpenDistance(_geometry, _activeCards.Count);
        }
        else
        {
            _dragMode = DragMode.Stack;
            _dragStart = _position;
            _dragStartIndex = Math.Clamp((int)Math.Round(_dragStart), 0, _activeCards.Count - 1);
            _dragDistance = WalletStackLayout.CardDistance(_geometry, _activeCards.Count, _fan);
            // Freeze fan during drag.
            _fanTarget = _fan;
            _fanVel = 0.0;
        }

        _dragZero = dy;
        if (_pressedIndex >= 0 && _pressedIndex < _slots.Count)
        {
            SetPress(_slots[_pressedIndex], down: false);
        }
        _rootRef.Current?.SetAttributeOverride("data-dragging", "true");
    }

    private void HandlePointerUp(PointerEvent e)
    {
        if (_activePointerId < 0 || e.PointerId != _activePointerId)
        {
            return;
        }
        _activePointerId = -1;
        _stageRef.Current?.ReleasePointerCapture(e.PointerId);

        int pressed = _pressedIndex;
        _pressedIndex = -1;
        if (pressed >= 0 && pressed < _slots.Count)
        {
            SetPress(_slots[pressed], down: false);
        }

        if (_dragMode != DragMode.None)
        {
            double velocityY = EstimateVelocityY();
            EndDrag(velocityY);
            return;
        }

        // Press that never crossed drag threshold -> tap/click to open, switch, or close.
        if (pressed >= 0 && pressed < _activeCards.Count)
        {
            FocusCard(pressed);
            ActivateCard(pressed, keyboard: false);
        }
    }

    private void HandlePointerCancel(PointerEvent e)
    {
        if (_activePointerId < 0 || e.PointerId != _activePointerId)
        {
            return;
        }
        _activePointerId = -1;
        _stageRef.Current?.ReleasePointerCapture(e.PointerId);

        int pressed = _pressedIndex;
        _pressedIndex = -1;
        if (pressed >= 0 && pressed < _slots.Count)
        {
            SetPress(_slots[pressed], down: false);
        }
        if (_dragMode != DragMode.None)
        {
            EndDrag(0.0);
        }
    }

    private void EndDrag(double velocityY)
    {
        var mode = _dragMode;
        _dragMode = DragMode.None;
        _rootRef.Current?.SetAttributeOverride("data-dragging", "false");

        if (mode == DragMode.Stack)
        {
            int target = WalletStackGesture.ReleaseTarget(_position, velocityY, _dragDistance, _dragStartIndex, _activeCards.Count);
            SettlePosition(target, _dragDistance > 0.0 ? velocityY / _dragDistance : 0.0);
        }
        else if (mode == DragMode.Open && _raised >= 0 && _raised < _slots.Count)
        {
            double rate = _dragDistance > 0.0 ? -velocityY / _dragDistance : 0.0;
            if (WalletStackGesture.ReleaseCloses(_slots[_raised].Raise, velocityY, _dragDistance))
            {
                CloseCard(rate, focus: false);
            }
            else
            {
                _slots[_raised].RaiseTarget = 1.0;
                _slots[_raised].RaiseVel = rate;
                EnsureAnim();
            }
        }

        if (!_pointerInside)
        {
            SetFan(0.0);
            ClearHover();
        }
        else if (_hoverIsMouse && _open is null)
        {
            SetFan(1.0);
        }
    }

    private void RecordVelocitySample(double y)
    {
        double now = (Root?.Clock?.Now ?? TimeSpan.Zero).TotalSeconds;
        _velSamples[_velHead] = (y, now);
        _velHead = (_velHead + 1) % _velSamples.Length;
        if (_velCount < _velSamples.Length)
        {
            _velCount++;
        }
    }

    private double EstimateVelocityY()
    {
        if (_velCount < 2)
        {
            return 0.0;
        }
        int latestIdx = (_velHead - 1 + _velSamples.Length) % _velSamples.Length;
        var latest = _velSamples[latestIdx];
        // Pick the oldest sample within 120ms for smooth release velocity.
        var oldest = latest;
        for (int k = 1; k < _velCount; k++)
        {
            int idx = (_velHead - 1 - k + _velSamples.Length * 2) % _velSamples.Length;
            var s = _velSamples[idx];
            if (latest.TimeSec - s.TimeSec <= 0.14)
            {
                oldest = s;
            }
        }
        double dt = latest.TimeSec - oldest.TimeSec;
        return dt > 0.002 ? (latest.Y - oldest.Y) / dt : 0.0;
    }

    private void HandleCardFocus(int index)
    {
        if (index >= 0 && index < _slots.Count)
        {
            _slots[index].FocusVisible = true;
            InvalidateCardFace(index);
        }
    }

    private void HandleCardBlur(int index)
    {
        if (index >= 0 && index < _slots.Count)
        {
            _slots[index].FocusVisible = false;
            InvalidateCardFace(index);
        }
    }

    private void HandleKeyDown(KeyEvent e)
    {
        if (e.DefaultPrevented || _activeCards.Count == 0)
        {
            return;
        }
        switch (e.PhysicalKey)
        {
            case PhysicalKey.ArrowDown:
            case PhysicalKey.ArrowRight:
                Step(1, focus: true);
                e.PreventDefault();
                break;
            case PhysicalKey.ArrowUp:
            case PhysicalKey.ArrowLeft:
                Step(-1, focus: true);
                e.PreventDefault();
                break;
            case PhysicalKey.Home:
                Navigate(0, velocity: 0.0, focus: true);
                e.PreventDefault();
                break;
            case PhysicalKey.End:
                Navigate(_activeCards.Count - 1, velocity: 0.0, focus: true);
                e.PreventDefault();
                break;
            case PhysicalKey.Enter:
            case PhysicalKey.Space:
                if (_open is not null)
                {
                    CloseCard(velocity: 0.0, focus: true);
                }
                else
                {
                    int front = FrontIndex;
                    OpenCard(front, velocity: 0.0);
                    FocusCard(front);
                }
                e.PreventDefault();
                break;
            case PhysicalKey.Escape:
                if (_open is not null)
                {
                    CloseCard(velocity: 0.0, focus: true);
                    e.PreventDefault();
                }
                break;
        }
    }

    private void SetFan(double target)
    {
        if (!IsFanEnabled)
        {
            target = 0.0;
        }
        _fanTarget = target;
        if (ResolveMotionLevel(subscribe: false) != ArcMotionLevel.Full || Root?.Clock is null)
        {
            _fan = target;
            _fanVel = 0.0;
            ApplyAllToDom();
            return;
        }
        EnsureAnim();
    }

    private void SetHovered(int index)
    {
        if (_hoveredIndex == index)
        {
            return;
        }
        if (_hoveredIndex >= 0 && _hoveredIndex < _slots.Count)
        {
            LeaveTilt(_slots[_hoveredIndex]);
        }
        _hoveredIndex = index;
        bool full = ResolveMotionLevel(subscribe: false) == ArcMotionLevel.Full && Root?.Clock is not null;
        for (int i = 0; i < _slots.Count; i++)
        {
            double target = _open is null && index == i ? 1.0 : 0.0;
            _slots[i].LiftTarget = target;
            if (!full)
            {
                _slots[i].Lift = target;
                _slots[i].LiftVel = 0.0;
            }
        }
        if (!full)
        {
            ApplyAllToDom();
        }
        else
        {
            EnsureAnim();
        }
    }

    private void ClearHover()
    {
        SetHovered(-1);
        for (int i = 0; i < _slots.Count; i++)
        {
            LeaveTilt(_slots[i]);
        }
    }

    private void UpdateTiltForCard(int index, Point pointerPos)
    {
        if (!IsTiltEnabled || index < 0 || index >= _slots.Count)
        {
            return;
        }
        if (ResolveMotionLevel(subscribe: false) != ArcMotionLevel.Full)
        {
            return;
        }
        var slotEl = _slots[index].SlotRef.Current;
        if (slotEl is null)
        {
            return;
        }
        var rect = slotEl.BoundingRect;
        if (!rect.IsFinite || rect.Width <= 0f)
        {
            rect = slotEl.GetBoundingClientRect();
        }
        if (rect.Width <= 0f || rect.Height <= 0f)
        {
            return;
        }
        double nx = Math.Clamp((pointerPos.X - rect.Left) / rect.Width * 2.0 - 1.0, -1.0, 1.0);
        double ny = Math.Clamp((pointerPos.Y - rect.Top) / rect.Height * 2.0 - 1.0, -1.0, 1.0);
        var s = _slots[index];
        s.TiltTargetX = nx;
        s.TiltTargetY = ny;
        s.LightTarget = 1.0;
        EnsureAnim();
    }

    private void LeaveTilt(CardSlotState slot)
    {
        slot.TiltTargetX = 0.0;
        slot.TiltTargetY = 0.0;
        slot.LightTarget = WalletStackLayout.RestLight;
        if (ResolveMotionLevel(subscribe: false) != ArcMotionLevel.Full || Root?.Clock is null)
        {
            slot.TiltX = slot.TiltY = 0.0;
            slot.TiltVx = slot.TiltVy = 0.0;
            slot.Light = WalletStackLayout.RestLight;
            slot.LightVel = 0.0;
            ApplyCardTransform(slot);
            return;
        }
        EnsureAnim();
    }

    private void SetPress(CardSlotState slot, bool down)
    {
        double target = down ? 0.985 : 1.0;
        slot.PressTarget = target;
        if (ResolveMotionLevel(subscribe: false) != ArcMotionLevel.Full || Root?.Clock is null)
        {
            slot.Press = target;
            slot.PressStart = target;
            slot.PressElapsed = PressSeconds;
            ApplyCardTransform(slot);
            return;
        }
        slot.PressStart = slot.Press;
        slot.PressElapsed = 0.0;
        EnsureAnim();
    }

    // -------------------------------------------------------------------------
    // Single 60fps Imperative Animation Loop (ZERO State<T> Mutations!)
    // -------------------------------------------------------------------------

    private void EnsureAnim()
    {
        if (Root?.Clock is null)
        {
            return;
        }
        if (_animTimer is not null)
        {
            return;
        }
        _lastTickTime = Root.Clock.Now;
        ScheduleTick();
    }

    private void ScheduleTick()
    {
        _animTimer = Root?.Clock?.Schedule(TimeSpan.FromMilliseconds(16), StepFrame);
    }

    private void StepFrame()
    {
        _animTimer = null;
        if (!IsMounted)
        {
            _lastTickTime = null;
            return;
        }

        double dt = 1.0 / 60.0;
        if (Root?.Clock is { } clock)
        {
            var now = clock.Now;
            if (_lastTickTime is { } prev)
            {
                double elapsed = (now - prev).TotalSeconds;
                if (elapsed > 0.0)
                {
                    dt = Math.Clamp(elapsed, 1.0 / 240.0, 0.05);
                }
            }
            _lastTickTime = now;
        }
        var motion = ResolveMotionLevel(subscribe: false);
        bool full = motion == ArcMotionLevel.Full;
        bool active = false;
        bool layoutDirty = false;
        bool countDirty = false;
        bool headerDirty = false;
        bool detailDirty = false;

        // 1. Stack position & fan springs
        if (_dragMode != DragMode.Stack)
        {
            if (full)
            {
                if (StepScalar(ref _position, ref _positionVel, _positionTarget, dt))
                {
                    active = true;
                    layoutDirty = true;
                }
                if (StepScalar(ref _fan, ref _fanVel, _fanTarget, dt))
                {
                    active = true;
                    layoutDirty = true;
                }
            }
            else
            {
                if (_position != _positionTarget) { _position = _positionTarget; _positionVel = 0.0; layoutDirty = true; }
                if (_fan != _fanTarget) { _fan = _fanTarget; _fanVel = 0.0; layoutDirty = true; }
            }
        }

        // 2. Per-card springs (lift, raise, tilt, light, press)
        for (int i = 0; i < _slots.Count; i++)
        {
            var s = _slots[i];
            if (full)
            {
                if (StepScalar(ref s.Lift, ref s.LiftVel, s.LiftTarget, dt))
                {
                    active = true;
                    layoutDirty = true;
                }
                if (!(_dragMode == DragMode.Open && i == _raised))
                {
                    if (StepScalar(ref s.Raise, ref s.RaiseVel, s.RaiseTarget, dt))
                    {
                        active = true;
                        layoutDirty = true;
                    }
                }

                bool tiltMoved = false;
                if (StepScalar(ref s.TiltX, ref s.TiltVx, s.TiltTargetX, dt)) { active = true; tiltMoved = true; }
                if (StepScalar(ref s.TiltY, ref s.TiltVy, s.TiltTargetY, dt)) { active = true; tiltMoved = true; }
                if (StepScalar(ref s.Light, ref s.LightVel, s.LightTarget, dt)) { active = true; tiltMoved = true; }

                bool pressMoved = false;
                if (s.PressElapsed < PressSeconds)
                {
                    s.PressElapsed = Math.Min(PressSeconds, s.PressElapsed + dt);
                    double p = WalletStackDetailPainter.CubicBezier(0.2, 0.0, 0.0, 1.0, s.PressElapsed / PressSeconds);
                    s.Press = s.PressStart + (s.PressTarget - s.PressStart) * p;
                    pressMoved = true;
                    if (s.PressElapsed < PressSeconds) active = true;
                }

                if (tiltMoved || pressMoved)
                {
                    ApplyCardTransform(s);
                    if (tiltMoved)
                    {
                        bool settled = s.TiltX == s.TiltTargetX && s.TiltY == s.TiltTargetY && s.Light == s.LightTarget;
                        if (settled
                            || double.IsNaN(s.LastPaintedLight)
                            || Math.Abs(s.TiltX - s.LastPaintedTiltX) >= 0.002
                            || Math.Abs(s.TiltY - s.LastPaintedTiltY) >= 0.002
                            || Math.Abs(s.Light - s.LastPaintedLight) >= 0.003)
                        {
                            InvalidateCardFace(i);
                        }
                    }
                }
            }
            else
            {
                if (s.Lift != s.LiftTarget) { s.Lift = s.LiftTarget; s.LiftVel = 0.0; layoutDirty = true; }
                if (!(_dragMode == DragMode.Open && i == _raised) && s.Raise != s.RaiseTarget)
                {
                    s.Raise = s.RaiseTarget;
                    s.RaiseVel = 0.0;
                    layoutDirty = true;
                }
            }
        }

        // 3. Header count / All-cards pill cross-fade (fades remain under Reduced motion!)
        if (motion != ArcMotionLevel.Off)
        {
            if (StepTween(ref _countShown, _countShownStart, _countShownTarget, ref _countShownElapsed, _countShownDuration, ref _countShownDelay, dt, 0.0, 0.0, 0.58, 1.0))
            {
                active = true;
                headerDirty = true;
            }
            if (StepTween(ref _buttonShown, _buttonShownStart, _buttonShownTarget, ref _buttonShownElapsed, _buttonShownDuration, ref _buttonShownDelay, dt, 0.0, 0.0, 0.58, 1.0))
            {
                active = true;
                headerDirty = true;
            }
        }

        // 4. Rolling header count (700ms on Smooth curve)
        if (_countRollElapsed < CountRollSeconds)
        {
            _countRollElapsed = Math.Min(CountRollSeconds, _countRollElapsed + dt);
            double norm = _countRollElapsed / CountRollSeconds;
            _countRollProgress = norm >= 1.0 ? 1.0 : s_smoothCurve.Evaluate(norm);
            countDirty = true;
            if (_countRollElapsed < CountRollSeconds)
            {
                active = true;
            }
            else
            {
                _countPrevious = null;
            }
        }

        // 5. Activity detail panel (body fade, balance count-up, staggered row fade/rise)
        if (motion != ArcMotionLevel.Off && (_detailCard is not null || _pendingDetailCard is not null))
        {
            if (_detailBodyElapsed < _detailBodyDuration)
            {
                _detailBodyElapsed = Math.Min(_detailBodyDuration, _detailBodyElapsed + dt);
                double u = _detailBodyDuration > 0.0 ? _detailBodyElapsed / _detailBodyDuration : 1.0;
                double eased = _detailBodyExiting
                    ? WalletStackDetailPainter.CubicBezier(0.0, 0.0, 0.58, 1.0, u)
                    : WalletStackDetailPainter.CubicBezier(0.25, 0.1, 0.35, 1.0, u);
                _detailBodyOpacity = _detailBodyStart + (_detailBodyTarget - _detailBodyStart) * eased;
                detailDirty = true;
                if (_detailBodyElapsed < _detailBodyDuration)
                {
                    active = true;
                }
                else if (_detailBodyExiting && _pendingDetailCard is { } nextCard)
                {
                    double fromBal = _detailCard is { } prevCard ? (double)prevCard.Balance : 0.0;
                    BeginDetailEnter(nextCard, fromBal);
                    active = true;
                }
            }

            if (full && !_detailBodyExiting && _detailCard is not null)
            {
                if (StepScalar(ref _detailBalance, ref _detailBalanceVel, _detailBalanceTarget, dt, posEps: 0.005, velEps: 0.05))
                {
                    active = true;
                    detailDirty = true;
                }
            }

            if (!_detailBodyExiting && _detailCard is not null)
            {
                int rowCount = Math.Min(WalletStackDetailPainter.MaxRows, _detailCard.Transactions.Count);
                for (int i = 0; i < rowCount; i++)
                {
                    if (_rowDelay[i] > 0.0)
                    {
                        _rowDelay[i] = Math.Max(0.0, _rowDelay[i] - dt);
                        active = true;
                        continue;
                    }
                    if (_rowOpacityElapsed[i] < RowFadeSeconds)
                    {
                        _rowOpacityElapsed[i] = Math.Min(RowFadeSeconds, _rowOpacityElapsed[i] + dt);
                        double norm = _rowOpacityElapsed[i] / RowFadeSeconds;
                        _rowOpacity[i] = norm >= 1.0 ? 1.0 : Math.Clamp(s_smoothCurve.Evaluate(norm), 0.0, 1.0);
                        detailDirty = true;
                        if (_rowOpacityElapsed[i] < RowFadeSeconds) active = true;
                    }
                    if (full && StepScalar(ref _rowOffset[i], ref _rowOffsetVel[i], 0.0, dt))
                    {
                        active = true;
                        detailDirty = true;
                    }
                }
            }
        }

        if (layoutDirty)
        {
            ApplyAllToDom();
        }
        if (headerDirty)
        {
            ApplyHeaderPresence();
        }
        if (countDirty)
        {
            InvalidateCount();
        }
        if (detailDirty)
        {
            InvalidateDetail();
        }

        if (active)
        {
            ScheduleTick();
        }
        else
        {
            _lastTickTime = null;
        }
    }

    private static bool StepScalar(ref double value, ref double velocity, double target, double dt, double posEps = 0.001, double velEps = 0.005)
    {
        double dx = value - target;
        if (Math.Abs(dx) < posEps && Math.Abs(velocity) < velEps)
        {
            if (value != target || velocity != 0.0)
            {
                value = target;
                velocity = 0.0;
                return true;
            }
            return false;
        }
        var (nextDx, nextV) = SpringSolver.Evaluate(in s_smoothSpring, dx, velocity, dt);
        value = target + nextDx;
        velocity = nextV;
        if (Math.Abs(nextDx) < posEps && Math.Abs(nextV) < velEps)
        {
            value = target;
            velocity = 0.0;
        }
        return true;
    }

    private static bool StepTween(
        ref double value,
        double start,
        double target,
        ref double elapsed,
        double duration,
        ref double delay,
        double dt,
        double x1,
        double y1,
        double x2,
        double y2)
    {
        if (delay > 0.0)
        {
            delay = Math.Max(0.0, delay - dt);
            return true;
        }
        if (elapsed >= duration)
        {
            if (value != target)
            {
                value = target;
                return true;
            }
            return false;
        }
        elapsed = Math.Min(duration, elapsed + dt);
        double u = duration > 0.0 ? elapsed / duration : 1.0;
        double eased = WalletStackDetailPainter.CubicBezier(x1, y1, x2, y2, u);
        value = start + (target - start) * eased;
        return true;
    }

    // -------------------------------------------------------------------------
    // Imperative DOM Style/Attribute Updates & Surface Invalidations
    // -------------------------------------------------------------------------

    private void ApplyAllToDom()
    {
        double openAmt = OpenAmount;
        int count = _activeCards.Count;

        for (int i = 0; i < _slots.Count && i < count; i++)
        {
            var slot = _slots[i];
            var prevPose = slot.LastPose;
            int tuckRank = WalletStackLayout.TuckRank(i, _raised, _previousRaised);
            var pose = WalletStackLayout.Pose(i, count, _geometry, _position, _fan, slot.Lift, openAmt, slot.Raise, tuckRank);
            bool shadowChanged = Math.Abs(prevPose.Shadow - pose.Shadow) > 1e-3;
            bool poseChanged = Math.Abs(prevPose.Y - pose.Y) > 1e-3
                || Math.Abs(prevPose.Scale - pose.Scale) > 1e-4
                || Math.Abs(prevPose.Opacity - pose.Opacity) > 1e-3
                || !slot.HasCommittedVisual;
            slot.LastPose = pose;

            if (poseChanged)
            {
                ApplySlotVisual(slot, pose, force: false);
            }

            if (shadowChanged && slot.ShadowSurfaceRef.Current is DrawingSurfaceElement shadowEl)
            {
                shadowEl.InvalidatePaint();
            }
        }

        // Update Glass visible-strip backdrop height only when it crosses a 24px bucket boundary.
        for (int i = 0; i < _slots.Count && i < count; i++)
        {
            if (_activeCards[i].Material == WalletStackMaterial.Glass)
            {
                float nextH = ComputeGlassBackdropHeight(i);
                if (MathF.Abs(_slots[i].GlassBackdropHeight - nextH) >= 1f)
                {
                    _slots[i].GlassBackdropHeight = nextH;
                    InvalidateCardFace(i);
                }
            }
        }

        // Update detail container transform & opacity from open amount
        var (detailOff, detailOp) = WalletStackLayout.Detail(openAmt);
        bool detailVisible = openAmt > 0.001 || _open is not null;
        if (_detailWrapRef.Current is { } detailEl)
        {
            string dTransform = FormattableString.Invariant($"translateY({detailOff:0.##}px)");
            string dOpacity = FormattableString.Invariant($"{detailOp:0.###}");
            string dVis = detailVisible ? "visible" : "hidden";
            string dPe = detailOp > 0.99 ? "auto" : "none";

            if (!string.Equals(_lastDetailTransform, dTransform, StringComparison.Ordinal))
            {
                _lastDetailTransform = dTransform;
                detailEl.SetStyleOverride("transform", dTransform);
            }
            if (!string.Equals(_lastDetailOpacity, dOpacity, StringComparison.Ordinal))
            {
                _lastDetailOpacity = dOpacity;
                detailEl.SetStyleOverride("opacity", dOpacity);
            }
            if (!string.Equals(_lastDetailVisibility, dVis, StringComparison.Ordinal))
            {
                _lastDetailVisibility = dVis;
                detailEl.SetStyleOverride("visibility", dVis);
            }
            if (!string.Equals(_lastDetailPointerEvents, dPe, StringComparison.Ordinal))
            {
                _lastDetailPointerEvents = dPe;
                detailEl.SetStyleOverride("pointer-events", dPe);
            }
        }

        if (_rootRef.Current is { } rootEl)
        {
            bool isOpen = _open is not null;
            bool isFanned = _fan > 0.5;
            int frontIdx = FrontIndex;
            if (_lastRootOpen != isOpen)
            {
                _lastRootOpen = isOpen;
                rootEl.SetAttributeOverride("data-open", isOpen ? "true" : "false");
            }
            if (_lastRootFanned != isFanned)
            {
                _lastRootFanned = isFanned;
                rootEl.SetAttributeOverride("data-fanned", isFanned ? "true" : "false");
            }
            if (_lastRootPosition != frontIdx)
            {
                _lastRootPosition = frontIdx;
                rootEl.SetAttributeOverride("data-position", frontIdx.ToString(CultureInfo.InvariantCulture));
            }
        }
    }

    private static void ApplySlotVisual(CardSlotState slot, in WalletStackPose pose, bool force)
    {
        if (slot.SlotRef.Current is not { } el)
        {
            return;
        }

        float y = (float)Math.Round(pose.Y, 2);
        float scale = (float)Math.Round(pose.Scale, 4);
        float opacity = (float)Math.Clamp(pose.Opacity, 0.0, 1.0);
        if (opacity >= 0.999f) opacity = 1f;

        if (force || !slot.HasCommittedVisual || slot.LastSlotY != y || slot.LastSlotScale != scale || slot.LastSlotOpacity != opacity)
        {
            slot.HasCommittedVisual = true;
            slot.LastSlotY = y;
            slot.LastSlotScale = scale;
            slot.LastSlotOpacity = opacity;

            if (MathF.Abs(y) < 0.001f && MathF.Abs(scale - 1f) < 0.0001f && opacity >= 1f)
            {
                el.ClearVisualOverride();
            }
            else
            {
                el.SetVisualOverride(new VisualProps
                {
                    TranslateY = y,
                    ScaleX = scale,
                    ScaleY = scale,
                    Opacity = opacity,
                    OriginX = 0.5f,
                    OriginY = 0f,
                });
            }
        }

        string pe = opacity > 0.01f ? "auto" : "none";
        if (!string.Equals(slot.LastSlotPointerEvents, pe, StringComparison.Ordinal))
        {
            slot.LastSlotPointerEvents = pe;
            el.SetStyleOverride("pointer-events", pe);
        }
    }

    private void ApplyCardTransform(CardSlotState slot)
    {
        if (slot.ViewRef.Current is { } viewEl)
        {
            string? transform = FormatCardViewTransform(slot);
            if (!string.Equals(slot.LastViewTransform, transform, StringComparison.Ordinal))
            {
                slot.LastViewTransform = transform;
                viewEl.SetStyleOverride("transform", transform);
            }
        }
    }

    private static string? FormatCardViewTransform(CardSlotState slot)
    {
        double rx = -WalletStackLayout.MaxTiltAngle * slot.TiltY;
        double ry = WalletStackLayout.MaxTiltAngle * slot.TiltX;
        double press = slot.Press;
        bool hasTilt = Math.Abs(rx) > 0.005 || Math.Abs(ry) > 0.005;
        bool hasPress = Math.Abs(press - 1.0) > 0.0005;

        if (!hasTilt && !hasPress)
        {
            return null;
        }
        if (hasTilt && hasPress)
        {
            return FormattableString.Invariant(
                $"perspective({WalletStackLayout.PerspectiveDepth:0}px) rotateX({rx:0.###}deg) rotateY({ry:0.###}deg) scale({press:0.####})");
        }
        if (hasTilt)
        {
            return FormattableString.Invariant(
                $"perspective({WalletStackLayout.PerspectiveDepth:0}px) rotateX({rx:0.###}deg) rotateY({ry:0.###}deg)");
        }
        return FormattableString.Invariant($"scale({press:0.####})");
    }

    private void ApplyHeaderPresence()
    {
        bool full = ResolveMotionLevel(subscribe: false) == ArcMotionLevel.Full;
        if (_countWrapRef.Current is { } countEl)
        {
            double s = full ? 0.96 + 0.04 * _countShown : 1.0;
            countEl.SetStyleOverride("opacity", FormattableString.Invariant($"{_countShown:0.###}"));
            countEl.SetStyleOverride("transform", FormattableString.Invariant($"scale({s:0.####})"));
            countEl.SetStyleOverride("visibility", _countShown > 0.001 || _open is null ? "visible" : "hidden");
        }
        if (_allCardsRef.Current is { } btnEl)
        {
            double s = full ? 0.96 + 0.04 * _buttonShown : 1.0;
            btnEl.SetStyleOverride("opacity", FormattableString.Invariant($"{_buttonShown:0.###}"));
            btnEl.SetStyleOverride("transform", FormattableString.Invariant($"scale({s:0.####})"));
            btnEl.SetStyleOverride("visibility", _buttonShown > 0.001 || _open is not null ? "visible" : "hidden");
            btnEl.SetStyleOverride("pointer-events", _open is not null ? "auto" : "none");
            btnEl.SetAttributeOverride("tabindex", _open is not null ? "0" : "-1");
        }
    }

    private void UpdateTabStopsAndAttrs()
    {
        int front = FrontIndex;
        for (int i = 0; i < _slots.Count; i++)
        {
            if (_slots[i].ViewRef.Current is { } el)
            {
                bool isExpanded = _open is not null && i == _raised;
                el.SetAttributeOverride("tabindex", i == front ? "0" : "-1");
                el.SetAttributeOverride("data-expanded", isExpanded ? "true" : "false");
                el.SetAttributeOverride("aria-expanded", isExpanded ? "true" : "false");
            }
        }
        if (_rootRef.Current is { } rootEl)
        {
            rootEl.SetAttributeOverride("data-open", _open is not null ? "true" : "false");
            rootEl.SetAttributeOverride("data-position", front.ToString(CultureInfo.InvariantCulture));
        }
    }

    private float ComputeGlassBackdropHeight(int index)
    {
        if (index < 0 || index >= _slots.Count)
        {
            return (float)_geometry.CardHeight;
        }
        var myPose = _slots[index].LastPose;
        double cardH = _geometry.CardHeight;
        double myScale = Math.Max(0.1, myPose.Scale);
        double myBottom = myPose.Y + cardH * myScale;
        double stageClipBottom = _geometry.StageHeight - WalletStackGeometry.Inset;

        double visibleBottomY = Math.Min(myBottom, stageClipBottom + 8.0);
        for (int j = 0; j < index && j < _slots.Count && j < _activeCards.Count; j++)
        {
            if (_activeCards[j].Material == WalletStackMaterial.Glass)
            {
                continue;
            }
            var frontPose = _slots[j].LastPose;
            if (frontPose.Opacity < 0.999)
            {
                continue;
            }
            if (frontPose.Scale < myScale - 0.001)
            {
                continue;
            }
            double frontBottom = frontPose.Y + cardH * frontPose.Scale;
            if (frontPose.Y > myPose.Y && frontBottom >= Math.Min(myBottom, stageClipBottom) - 1.0)
            {
                visibleBottomY = Math.Min(visibleBottomY, frontPose.Y + 14.0 * myScale);
            }
        }

        double localVisible = (visibleBottomY - myPose.Y) / myScale;
        if (localVisible >= cardH - 16.0)
        {
            return (float)cardH;
        }
        if (localVisible <= 0.5)
        {
            return 0f;
        }
        // Quantize upward to 24px buckets so animations rarely need to re-record the Glass surface.
        double bucketed = Math.Ceiling(localVisible / 24.0) * 24.0;
        return (float)Math.Min(cardH, bucketed);
    }

    private void InvalidateCardFace(int index)
    {
        if (index >= 0 && index < _slots.Count && _slots[index].FaceSurfaceRef.Current is DrawingSurfaceElement el)
        {
            el.InvalidatePaint();
        }
    }

    private void InvalidateCount()
    {
        if (_countSurfaceRef.Current is DrawingSurfaceElement el)
        {
            el.InvalidatePaint();
        }
    }

    private void InvalidateDetail()
    {
        if (_detailSurfaceRef.Current is DrawingSurfaceElement el)
        {
            el.InvalidatePaint();
        }
    }
}
