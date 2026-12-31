using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Platform;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// Isolated comment editor host so typing, resetting, or switching placeholders (when "Other" is selected)
/// never triggers a rebuild of <see cref="FeedbackActions"/> or <see cref="ResponseFeedback"/>
/// (<c>BuildCount</c> stays strictly constant).
/// </summary>
internal sealed partial class ResponseFeedbackCommentHost : Component
{
    private string _value = string.Empty;
    private string _placeholder = "Add details (optional)";
    private string _ariaLabel = "Details";
    private int _maxLength = 1000;
    private bool _readOnly;

    public Action<string>? OnUserInput { get; set; }
    public Action? OnSubmitShortcut { get; set; }
    public Action<ResponseFeedbackCommentHost>? OnHostMounted { get; set; }
    public bool Compact { get; set; }
    public string InitialPlaceholder { get; set; } = "Add details (optional)";
    public string InitialAriaLabel { get; set; } = "Details";
    public int InitialMaxLength { get; set; } = 1000;

    protected override void OnMount()
    {
        _placeholder = InitialPlaceholder;
        _ariaLabel = InitialAriaLabel;
        _maxLength = InitialMaxLength;
        OnHostMounted?.Invoke(this);
    }

    public void ResetAndSync(string placeholder, string ariaLabel, int maxLength, bool readOnly)
    {
        bool changed = _value.Length > 0
            || !string.Equals(_placeholder, placeholder, StringComparison.Ordinal)
            || !string.Equals(_ariaLabel, ariaLabel, StringComparison.Ordinal)
            || _maxLength != maxLength
            || _readOnly != readOnly;
        _value = string.Empty;
        _placeholder = placeholder;
        _ariaLabel = ariaLabel;
        _maxLength = maxLength;
        _readOnly = readOnly;
        if (changed && IsMounted)
        {
            Invalidate();
        }
    }

    public void SyncMeta(string placeholder, string ariaLabel, int maxLength, bool readOnly)
    {
        bool changed = !string.Equals(_placeholder, placeholder, StringComparison.Ordinal)
            || !string.Equals(_ariaLabel, ariaLabel, StringComparison.Ordinal)
            || _maxLength != maxLength
            || _readOnly != readOnly;
        _placeholder = placeholder;
        _ariaLabel = ariaLabel;
        _maxLength = maxLength;
        _readOnly = readOnly;
        if (changed && IsMounted)
        {
            Invalidate();
        }
    }

    protected override Node Build()
    {
        var area = new TextArea
        {
            Value = _value,
            Placeholder = _placeholder,
            ReadOnly = _readOnly,
            Class = Compact ? "h-[72px] min-h-[72px] w-full resize-none rounded-[12px] border border-border bg-surface px-3 py-2 text-[13px] leading-5 text-foreground placeholder:text-muted outline-none focus:border-accent"
                : "min-h-[66px] w-full resize-none rounded-control border border-border bg-surface px-3 py-2 text-[13px] leading-[19.6px] text-foreground placeholder:text-muted outline-none focus:border-accent",
            OnInput = e =>
            {
                string next = e.Value ?? string.Empty;
                if (_maxLength > 0 && next.Length > _maxLength)
                {
                    next = next[.._maxLength];
                }
                _value = next;
                OnUserInput?.Invoke(next);
            },
            OnKeyDown = e =>
            {
                if (string.Equals(e.Key, "Enter", StringComparison.Ordinal)
                    && (e.Modifiers & (KeyModifiers.Control | KeyModifiers.Meta)) != 0)
                {
                    e.PreventDefault();
                    OnSubmitShortcut?.Invoke();
                }
            },
        };
        area.Attributes["data-slot"] = "arc-response-feedback-comment";
        area.Attributes["aria-label"] = _ariaLabel;
        if (_maxLength > 0)
        {
            area.Attributes["maxlength"] = _maxLength.ToString(CultureInfo.InvariantCulture);
        }
        return area;
    }
}

/// <summary>
/// Standalone AI reply feedback row + spring-expanding reason/comment drawer + thank-you confirmation
/// (1:1 port of official <c>TKCode.Arc.FeedbackActions</c>).
/// Engineered for extreme performance: zero per-frame DOM rebuilds (<see cref="BuildCount"/> strictly
/// constant across all vote/expand/chip/submit/thanks/collapse frames), retained <see cref="DrawingSurface"/>
/// glyphs, and zero idle timers when settled or unmounted.
/// </summary>
public sealed partial class FeedbackActions : Component
{
    private static readonly TimeSpan s_frameInterval = TimeSpan.FromMilliseconds(16);

    /// <summary>Default reason chips offered after a thumbs down (1:1 TKCode.Arc).</summary>
    public static IReadOnlyList<string> DefaultNegativeReasons { get; } =
    [
        "Inaccurate",
        "Not helpful",
        "Too long",
        "Unsafe",
        "Other",
    ];

    /// <summary>Default reason chips offered after a thumbs up (1:1 TKCode.Arc).</summary>
    public static IReadOnlyList<string> DefaultPositiveReasons { get; } =
    [
        "Accurate",
        "Easy to follow",
        "Good examples",
        "Saved me time",
    ];

    /// <summary>How long a simulated details send takes when <see cref="FeedbackHandler"/> is null.</summary>
    internal static TimeSpan SimulatedDelay { get; set; } =
        TimeSpan.FromMilliseconds(ResponseFeedbackToken.DefaultSimulatedDelayMs);

    private enum PanelPhase
    {
        Form,
        Sending,
        Thanks,
    }

    private sealed class ChipSlot
    {
        public required string Label { get; init; }
        public required Ref<Element> ButtonRef { get; init; }
        public bool Selected;
    }

    // ---- Refs for strictly zero-DOM-rebuild imperative styling ----
    private readonly Ref<Element> _rootRef = new();
    private readonly Ref<Element> _upBtnRef = new();
    private readonly Ref<Element> _upSurfaceRef = new();
    private readonly Ref<Element> _downBtnRef = new();
    private readonly Ref<Element> _downSurfaceRef = new();
    private readonly Ref<Element> _rowErrorRef = new();
    private readonly Ref<Element> _announcerRef = new();

    private readonly Ref<Element> _panelWrapperRef = new();
    private readonly Ref<Element> _panelCardRef = new();
    private readonly Ref<Element> _formViewRef = new();
    private readonly Ref<Element> _formHeaderRef = new();
    private readonly Ref<Element> _negTitleRef = new();
    private readonly Ref<Element> _posTitleRef = new();
    private readonly Ref<Element> _negChipsRef = new();
    private readonly Ref<Element> _posChipsRef = new();
    private readonly Ref<Element> _commentWrapRef = new();
    private readonly Ref<Element> _footnoteRef = new();
    private readonly Ref<Element> _formErrorRef = new();
    private readonly Ref<Element> _secondaryBtnRef = new();
    private readonly Ref<Element> _secondaryCancelSpanRef = new();
    private readonly Ref<Element> _secondarySkipSpanRef = new();
    private readonly Ref<Element> _submitBtnRef = new();
    private readonly Ref<Element> _submitSpinnerRef = new();
    private readonly Ref<Element> _submitLabelRef = new();
    private readonly Ref<Element> _sendLabelRef = new();
    private readonly Ref<Element> _retryLabelRef = new();

    private readonly Ref<Element> _thanksViewRef = new();
    private readonly Ref<Element> _thanksTickRef = new();
    private readonly Ref<Element> _thanksRealMsgRef = new();
    private readonly Ref<Element> _thanksSimMsgRef = new();

    // ---- Retained zero-allocation engines ----
    private readonly ResponseFeedbackGlyphCache _glyphs = new();
    private readonly ResponseFeedbackThumbEngine _upEngine = new(isUp: true);
    private readonly ResponseFeedbackThumbEngine _downEngine = new(isUp: false);
    private readonly ResponseFeedbackSubmitSpinnerEngine _spinnerEngine = new();
    private readonly ResponseFeedbackThanksTickEngine _thanksTickEngine = new();
    private readonly ResponseFeedbackPanelSpring _panelSpring = new();

    // Optional external leading engines driven by our single UIClock loop (registered by ResponseFeedback)
    private ResponseFeedbackCopyEngine? _copyEngine;
    private Ref<Element>? _copySurfaceRef;
    private ResponseFeedbackRowIconEngine? _regenEngine;
    private Ref<Element>? _regenSurfaceRef;
    private ResponseFeedbackRowIconEngine? _shareEngine;
    private Ref<Element>? _shareSurfaceRef;

    private readonly List<ChipSlot> _negChips = [];
    private readonly List<ChipSlot> _posChips = [];
    private ResponseFeedbackCommentHost? _commentHost;

    // ---- Flow state (never stored in per-frame State<T>!) ----
    private FeedbackRating _rating = FeedbackRating.None;
    private FeedbackRating _panelFor = FeedbackRating.None;
    private PanelPhase _phase = PanelPhase.Form;
    private string _commentText = string.Empty;
    private bool _ratingFailed;
    private bool _detailsFailed;
    private bool _lastSubmissionSimulated;
    private bool _isNarrow;
    private double _simulatedSendRemaining;
    private bool _simulatedSendActive;
    private const double ThanksDelay = 0.040;
    private const double SwapDuration = ThanksDelay + ResponseFeedbackToken.SwapFadeSeconds;
    private double _swapTime = SwapDuration;
    private double _thanksRemaining;
    private bool _thanksCountdownActive;
    private CancellationTokenSource? _ratingSendCts;
    private CancellationTokenSource? _detailsSendCts;
    private string? _lastAnnouncement;
    private int _buildCount;

    // ---- Unified UIClock animation loop ----
    private readonly Action _stepFrameAction;
    private readonly Action<ArcThemeState> _onThemeChanged;
    private IDisposable? _animLoop;
    private TimeSpan _lastFrameTime;
    private bool _hasLastFrameTime;
    private bool _themeSubscribed;
    private bool _unmounted;

    public FeedbackActions()
    {
        _stepFrameAction = StepFrame;
        _onThemeChanged = OnThemeChanged;
    }

    // ---- Public API (1:1 TKCode.Arc.FeedbackActions + AwAUI extensions) ----

    /// <summary>Optional leading nodes rendered before the thumbs (e.g. Copy, Regenerate, Share).</summary>
    public Node? Leading { get; set; }

    /// <summary>Optional trailing node pinned to the end of the row (e.g. timestamp or token count).</summary>
    public Node? Trailing { get; set; }

    /// <summary>Passed back on every submission so feedback can be stored against a message.</summary>
    public string? MessageId { get; set; }

    /// <summary>Initial rating (e.g. loaded from a database).</summary>
    public FeedbackRating InitialRating { get; set; } = FeedbackRating.None;

    /// <summary>
    /// Optional async handler to persist feedback. Called with <see cref="FeedbackStage.Rating"/> on every thumb press
    /// and <see cref="FeedbackStage.Details"/> when reasons/note are submitted. Throw to show inline error + Try again.
    /// Null simulates sends.
    /// </summary>
    public Func<FeedbackSubmission, CancellationToken, Task>? FeedbackHandler { get; set; }

    /// <summary>Reason chips offered after a thumbs down.</summary>
    public IReadOnlyList<string>? NegativeReasons { get; set; }

    /// <summary>Reason chips offered after a thumbs up. An empty list skips the follow-up panel.</summary>
    public IReadOnlyList<string>? PositiveReasons { get; set; }

    /// <summary>Shows the optional note field after a thumbs down.</summary>
    public bool AllowComment { get; set; } = true;

    /// <summary>Placeholder for the optional note field.</summary>
    public string CommentPlaceholder { get; set; } = "Add details (optional)";

    /// <summary>Maximum character length of the note field.</summary>
    public int CommentMaxLength { get; set; } = 1000;

    /// <summary>Quiet privacy line next to Submit. Hidden below 400 px width; null hides it.</summary>
    public string? PrivacyNote { get; set; } = "Shares this reply for review";

    /// <summary>Optional override for the second line of the thank-you state.</summary>
    public string? ThanksMessage { get; set; }

    /// <summary>How long the thank-you state holds before folding back into the row.</summary>
    public TimeSpan ThanksDuration { get; set; } =
        TimeSpan.FromMilliseconds(ResponseFeedbackToken.DefaultThanksDurationMs);

    /// <summary>Whether the thumbs can be pressed (disable while the reply is still streaming).</summary>
    public bool IsRatingEnabled { get; set; } = true;

    /// <summary>
    /// When true, Submit/Send requires at least one selected chip or non-empty comment (strict TKCode.Arc mode).
    /// Defaults to false so quick one-click submit remains backward compatible.
    /// </summary>
    public bool RequireSelectionToSubmit { get; set; }

    /// <summary>Shows an Undo button inside the thank-you state to clear feedback and fold away.</summary>
    public bool AllowUndo { get; set; } = true;

    /// <summary>Localized labels and screen-reader announcements.</summary>
    private ResponseFeedbackLabels? _labelsOverride;
    [System.Diagnostics.CodeAnalysis.AllowNull]
    public ResponseFeedbackLabels Labels
    {
        get => _labelsOverride ?? ResponseFeedbackLabels.FromLocalization(ArcLocalization.ResolveManager(this));
        set { _labelsOverride = value; }
    }

    private ResponseFeedbackLabels EffectiveLabels =>
        _labelsOverride ?? ResponseFeedbackLabels.ResolveCached(ArcLocalization.ResolveManager(this));

    /// <summary>Optional per-instance motion level override (defaults to <see cref="ArcThemeManager.Current"/>).</summary>
    public ArcMotionLevel? MotionLevelOverride { get; set; }

    /// <summary>Invoked when a thumb press changes the rating (including clearing it to <see cref="FeedbackRating.None"/>).</summary>
    public Action<FeedbackRating>? OnRatingChanged { get; set; }

    /// <summary>Invoked synchronously for every details submission (and rating submissions when <see cref="EmitRatingSubmissionsToCallback"/> is true).</summary>
    public Action<FeedbackSubmission>? OnSubmitFeedback { get; set; }

    /// <summary>Invoked for every submission (both <see cref="FeedbackStage.Rating"/> and <see cref="FeedbackStage.Details"/>).</summary>
    public Action<FeedbackSubmission, bool>? OnFeedbackSubmitted { get; set; }

    /// <summary>Invoked when the user clicks Undo inside the thank-you state.</summary>
    public Action? OnUndo { get; set; }

    /// <summary>Invoked once mounted with this instance for imperative control or testing.</summary>
    public Action<FeedbackActions>? OnReady { get; set; }

    /// <summary>Optional extra CSS classes on the root container.</summary>
    public string? Class { get; set; }

    [CaptureUnmatchedAttributes]
    public AttributeDictionary? Rest { get; set; }

    // ---- Public / Internal state inspection ----

    public FeedbackRating Rating => _rating;
    public bool IsPanelOpen => _panelFor != FeedbackRating.None;
    public bool IsShowingThanks => _phase == PanelPhase.Thanks && IsPanelOpen;
    public bool IsSending => _phase == PanelPhase.Sending;
    public bool IsRatingErrorShown => _ratingFailed;
    public bool IsDetailsErrorShown => _detailsFailed;
    public string? Announcement => _lastAnnouncement;

    internal int BuildCount => _buildCount;
    internal bool HasActiveAnimationLoop => _animLoop is not null;
    internal bool HasActiveTimers => _animLoop is not null || _simulatedSendActive || _thanksCountdownActive;
    internal double PanelHeight => _panelSpring.CurrentHeight;
    internal double PanelOpacity => _panelSpring.CurrentOpacity;
    internal double UpFillAmount => _upEngine.FillAmount;
    internal double DownFillAmount => _downEngine.FillAmount;
    internal double UpPressScale => _upEngine.PressScale;
    internal double DownPressScale => _downEngine.PressScale;
    internal double ThanksTickProgress => _thanksTickEngine.Progress;
    internal int UpPaintCount => _upEngine.PaintCount;
    internal int DownPaintCount => _downEngine.PaintCount;
    internal int ThanksTickPaintCount => _thanksTickEngine.PaintCount;
    internal bool IsNarrowLayout => _isNarrow;

    internal void RegisterLeadingEngines(
        ResponseFeedbackCopyEngine? copyEngine,
        Ref<Element>? copySurfaceRef,
        ResponseFeedbackRowIconEngine? regenEngine,
        Ref<Element>? regenSurfaceRef,
        ResponseFeedbackRowIconEngine? shareEngine,
        Ref<Element>? shareSurfaceRef)
    {
        _copyEngine = copyEngine;
        _copySurfaceRef = copySurfaceRef;
        _regenEngine = regenEngine;
        _regenSurfaceRef = regenSurfaceRef;
        _shareEngine = shareEngine;
        _shareSurfaceRef = shareSurfaceRef;
    }

    internal void NotifyExternalAnimationNeeded()
    {
        if (!_unmounted)
        {
            InvalidateLeadingSurfaces();
            EnsureAnimationLoop();
        }
    }

    internal void SetNarrowWidth(double width)
    {
        bool narrow = ResponseFeedbackToken.IsNarrow(width);
        if (narrow == _isNarrow) return;
        _isNarrow = narrow;
        SyncFooterImperative();
        if (Compact) SyncSubmitButtonImperative();
    }

    /// <summary>Programmatically selects or toggles a rating.</summary>
    public void SetRating(FeedbackRating rating)
    {
        if (!IsRatingEnabled) return;
        PressThumb(rating, forceExact: true);
    }

    /// <summary>Closes the panel without sending; the rating remains intact.</summary>
    public void ClosePanel()
    {
        if (!IsPanelOpen) return;
        _panelFor = FeedbackRating.None;
        CancelDetailsSend();
        _thanksCountdownActive = false;
        _thanksRemaining = 0.0;
        if (_phase == PanelPhase.Sending)
        {
            _phase = PanelPhase.Form;
            _spinnerEngine.SetActive(false);
        }
        _panelSpring.SetTarget(open: false, targetHeight: 0.0, EffectiveMotionLevel);
        ApplyPanelSpringImperative();
        EnsureAnimationLoop();
    }

    /// <summary>Undoes the submitted feedback: clears rating, closes panel, and notifies listeners.</summary>
    public void UndoFeedback()
    {
        _thanksCountdownActive = false;
        _thanksRemaining = 0.0;
        CancelDetailsSend();
        _ratingSendCts?.Cancel();
        _ratingSendCts = null;
        _ratingFailed = false;
        _detailsFailed = false;
        _panelFor = FeedbackRating.None;
        _phase = PanelPhase.Form;
        _spinnerEngine.SetActive(false);
        _rating = FeedbackRating.None;
        var level = EffectiveMotionLevel;
        _upEngine.SetChecked(false, level);
        _downEngine.SetChecked(false, level);
        _panelSpring.SetTarget(open: false, targetHeight: 0.0, level);
        ResetFormSelections();
        SyncAllImperative();
        Announce(EffectiveLabels.RatingCleared);
        OnRatingChanged?.Invoke(FeedbackRating.None);
        OnUndo?.Invoke();
        EnsureAnimationLoop();
    }

    protected override void OnMount()
    {
        _unmounted = false;
        if (!_themeSubscribed)
        {
            ArcThemeManager.Changed += _onThemeChanged;
            _themeSubscribed = true;
        }
        if (Root is { } root) root.LayoutCompleted += MeasureOpenPanel;
        _rating = InitialRating;
        var level = EffectiveMotionLevel;
        _upEngine.SetEnabled(IsRatingEnabled);
        _downEngine.SetEnabled(IsRatingEnabled);
        _upEngine.SetChecked(_rating == FeedbackRating.Up, ArcMotionLevel.Off);
        _downEngine.SetChecked(_rating == FeedbackRating.Down, ArcMotionLevel.Off);
        _panelSpring.SetTarget(open: false, targetHeight: 0.0, ArcMotionLevel.Off);
        SyncAllImperative();
        OnReady?.Invoke(this);
    }

    protected override void OnUnmount()
    {
        _unmounted = true;
        if (Root is { } root) root.LayoutCompleted -= MeasureOpenPanel;
        StopAnimationLoop();
        CancelDetailsSend();
        _ratingSendCts?.Cancel();
        _ratingSendCts = null;
        _thanksCountdownActive = false;
        _simulatedSendActive = false;
        if (_themeSubscribed)
        {
            ArcThemeManager.Changed -= _onThemeChanged;
            _themeSubscribed = false;
        }
        _glyphs.Clear();
    }

    private ArcMotionLevel EffectiveMotionLevel =>
        MotionLevelOverride ?? ArcThemeManager.Current.MotionLevel;

    public bool Compact { get; set; }
    public Func<bool>? SimulateSendError { get; set; }

    private ArcDesignTokens CurrentTokens => Compact
        ? ArcSpecialAiParts.ExampleTokens
        : ArcThemeManager.PeekTokens();

    protected override Node Build()
    {
        _buildCount++;
        _ = _labelsOverride is null ? ResponseFeedbackLabels.ResolveCached(ArcLocalization.ResolveManager(this)) : null;
        var labels = EffectiveLabels;
        _upEngine.Accented = _downEngine.Accented = Compact;
        _thanksTickEngine.Compact = Compact;
        var negReasons = NegativeReasons ?? DefaultNegativeReasons;
        var posReasons = PositiveReasons ?? DefaultPositiveReasons;

        // ---- Action row ----
        var rowChildren = new NodeList(6);
        if (Leading is not null)
        {
            rowChildren.Add(new Div
            {
                Class = "flex items-center gap-0.5 mr-0.5",
                Children = [Leading],
            });
        }

        // Thumbs up & down buttons with retained 36x36 DrawingSurfaces
        var upBtn = BuildThumbButton(
            isUp: true,
            slot: "arc-response-feedback-up",
            label: labels.GoodResponse,
            btnRef: _upBtnRef,
            surfaceRef: _upSurfaceRef,
            engine: _upEngine,
            onClick: () => PressThumb(FeedbackRating.Up, forceExact: false));

        var downBtn = BuildThumbButton(
            isUp: false,
            slot: "arc-response-feedback-down",
            label: labels.BadResponse,
            btnRef: _downBtnRef,
            surfaceRef: _downSurfaceRef,
            engine: _downEngine,
            onClick: () => PressThumb(FeedbackRating.Down, forceExact: false));

        rowChildren.Add(new Div
        {
            Class = "flex items-center gap-0.5",
            Children = [upBtn, downBtn],
        });

        // Inline row error (hidden by default via display:none)
        var rowRetryBtn = new UIButton
        {
            Class = "inline-flex h-7 items-center rounded-pill px-2 text-xs font-medium text-foreground hover:bg-surface-muted cursor-pointer",
            OnClick = _ => SendRating(_rating),
            Children = [new UIText(labels.TryAgain)],
        };
        rowRetryBtn.Attributes["type"] = "button";
        rowRetryBtn.Attributes["data-slot"] = "arc-response-feedback-row-retry";

        var rowError = new Div
        {
            Ref = _rowErrorRef,
            Class = "ml-2 flex items-center gap-1.5 text-xs text-danger",
            Style = "display: none;",
            Children =
            [
                ArcSpecialAiParts.Glyph(ArcIcons.CircleAlert, "size-3.5 shrink-0 text-danger"),
                new UIText(labels.RatingFailed) { Class = "truncate" },
                rowRetryBtn,
            ],
        };
        rowError.Attributes["data-slot"] = "arc-response-feedback-row-error";
        rowError.Attributes["role"] = "alert";
        rowChildren.Add(rowError);

        // Flexible spacer + optional trailing content
        rowChildren.Add(new Div { Class = "flex-1" });
        if (Trailing is not null)
        {
            var trailingWrap = new Div
            {
                Class = "ml-2 flex items-center text-xs text-muted",
                Children = [Trailing],
            };
            trailingWrap.Attributes["data-slot"] = "arc-response-feedback-trailing";
            rowChildren.Add(trailingWrap);
        }

        // Visually hidden polite live region
        var announcer = new Div
        {
            Ref = _announcerRef,
            Class = "sr-only",
            Style = "position: absolute; width: 1px; height: 1px; overflow: hidden; opacity: 0; pointer-events: none;",
        };
        announcer.Attributes["aria-live"] = "polite";
        announcer.Attributes["data-slot"] = "arc-response-feedback-announcer";
        rowChildren.Add(announcer);

        var actionRow = new Div
        {
            Class = Compact ? "relative -ml-2 -mt-1 flex h-8 items-center" : "relative flex min-h-[36px] items-center",
            Children = rowChildren,
        };
        actionRow.Attributes["data-slot"] = "arc-response-feedback-actions";

        // ---- Expandable spring-height panel ----
        _negChips.Clear();
        var negChipNodes = new NodeList(negReasons.Count);
        for (int i = 0; i < negReasons.Count; i++)
        {
            negChipNodes.Add(BuildChip(negReasons[i], i, isNegative: true));
        }
        var negChipsRow = new Div
        {
            Ref = _negChipsRef,
            Class = Compact ? "flex flex-wrap gap-2" : "flex flex-wrap gap-1.5",
            Children = negChipNodes,
        };
        negChipsRow.Attributes["role"] = "group";
        negChipsRow.Attributes["aria-label"] = labels.NegativeTitle;

        _posChips.Clear();
        var posChipNodes = new NodeList(posReasons.Count);
        for (int i = 0; i < posReasons.Count; i++)
        {
            posChipNodes.Add(BuildChip(posReasons[i], i, isNegative: false));
        }
        var posChipsRow = new Div
        {
            Ref = _posChipsRef,
            Class = Compact ? "flex flex-wrap gap-2" : "flex flex-wrap gap-1.5",
            Style = "display: none;",
            Children = posChipNodes,
        };
        posChipsRow.Attributes["role"] = "group";
        posChipsRow.Attributes["aria-label"] = labels.PositiveTitle;

        var negTitle = new Span
        {
            Ref = _negTitleRef,
            Class = "text-[13px] font-medium text-foreground",
            Children = [new UIText(labels.NegativeTitle)],
        };
        var posTitle = new Span
        {
            Ref = _posTitleRef,
            Class = "text-[13px] font-medium text-foreground",
            Style = "display: none;",
            Children = [new UIText(labels.PositiveTitle)],
        };

        var closeBtn = new UIButton
        {
            Class = "inline-flex size-7 items-center justify-center rounded-pill text-secondary hover:bg-surface-muted hover:text-foreground cursor-pointer",
            OnClick = _ => ClosePanel(),
            Children = [ArcSpecialAiParts.Glyph(ArcIcons.X, "size-3.5")],
        };
        closeBtn.Attributes["type"] = "button";
        closeBtn.Attributes["aria-label"] = labels.Close;
        closeBtn.Attributes["data-slot"] = "arc-response-feedback-close";

        var formHeader = new Div
        {
            Ref = _formHeaderRef,
            Class = "flex items-center justify-between gap-2",
            Children =
            [
                new Div { Class = "flex items-center", Children = [negTitle, posTitle] },
                closeBtn,
            ],
        };

        var commentWrap = new Div
        {
            Ref = _commentWrapRef,
            Style = AllowComment ? "" : "display: none;",
            Children =
            [
                new ResponseFeedbackCommentHost
                {
                    Compact = Compact,
                    Key = "rf-comment-host",
                    InitialPlaceholder = CommentPlaceholder,
                    InitialAriaLabel = labels.Note,
                    InitialMaxLength = CommentMaxLength,
                    OnHostMounted = h => _commentHost = h,
                    OnUserInput = txt =>
                    {
                        _commentText = txt;
                        SyncSubmitButtonImperative();
                    },
                    OnSubmitShortcut = SubmitDetails,
                },
            ],
        };

        var footnote = new Div
        {
            Ref = _footnoteRef,
            Class = "min-w-0 flex-1 truncate text-xs text-muted",
            Children = [new UIText(PrivacyNote ?? string.Empty)],
        };

        var formError = new Div
        {
            Ref = _formErrorRef,
            Class = "min-w-0 flex-1 items-center gap-1.5 text-xs text-danger",
            Style = "display: none;",
            Children =
            [
                ArcSpecialAiParts.Glyph(ArcIcons.CircleAlert, "size-3.5 shrink-0 text-danger"),
                new UIText(labels.SendFailed) { Class = "truncate" },
            ],
        };
        formError.Attributes["data-slot"] = "arc-response-feedback-form-error";
        formError.Attributes["role"] = "alert";

        var cancelSpan = new Span { Ref = _secondaryCancelSpanRef, Children = [new UIText(labels.Cancel)] };
        var skipSpan = new Span { Ref = _secondarySkipSpanRef, Style = "display: none;", Children = [new UIText(labels.Skip)] };
        var secondaryBtn = new UIButton
        {
            Ref = _secondaryBtnRef,
            Class = "inline-flex h-8 items-center rounded-control px-2.5 text-xs font-medium text-secondary hover:bg-surface-muted hover:text-foreground cursor-pointer",
            OnClick = _ => ClosePanel(),
            Children = [cancelSpan, skipSpan],
        };
        secondaryBtn.Attributes["type"] = "button";
        secondaryBtn.Attributes["data-slot"] = "arc-response-feedback-cancel";

        var spinnerSurface = new DrawingSurface(ctx =>
            _spinnerEngine.Paint(ctx.DrawingContext, new Rect(0f, 0f, ctx.ContentBox.Width, ctx.ContentBox.Height), CurrentTokens))
        {
            Ref = _submitSpinnerRef,
            Class = "size-3.5 shrink-0 pointer-events-none",
            Style = "display: none;",
            Role = Role.Image,
        };
        spinnerSurface.Attributes["aria-hidden"] = "true";

        var submitLabel = new Span { Ref = _submitLabelRef, Children = [new UIText(labels.Submit)] };
        var sendLabel = new Span { Ref = _sendLabelRef, Style = "display: none;", Children = [new UIText(labels.Send)] };
        var retryLabel = new Span { Ref = _retryLabelRef, Style = "display: none;", Children = [new UIText(labels.TryAgain)] };

        var submitBtn = new UIButton
        {
            Ref = _submitBtnRef,
            Class = "inline-flex h-8 items-center gap-1.5 rounded-control bg-accent px-3 text-xs font-medium text-accent-foreground hover:bg-accent-strong cursor-pointer",
            OnClick = _ => SubmitDetails(),
            Children = [spinnerSurface, submitLabel, sendLabel, retryLabel],
        };
        submitBtn.Attributes["type"] = "button";
        submitBtn.Attributes["data-slot"] = "arc-response-feedback-submit";

        var formFooter = new Div
        {
            Class = "flex items-center justify-between gap-2 pt-0.5",
            Children =
            [
                new Div { Class = "min-w-0 flex-1 flex items-center", Children = [footnote, formError] },
                new Div { Class = "flex shrink-0 items-center gap-2", Children = [secondaryBtn, submitBtn] },
            ],
        };

        var formView = new Div
        {
            Ref = _formViewRef,
            Class = "flex flex-col gap-2.5",
            Children = [formHeader, negChipsRow, posChipsRow, commentWrap, formFooter],
        };
        formView.Attributes["data-slot"] = "arc-response-feedback-form";
        if (Compact)
        {
            formHeader.Class = "flex h-5 items-center justify-between gap-2";
            formHeader.Children = [negTitle, closeBtn];
            formFooter.Class = "flex h-8 items-center justify-between gap-2";
            formFooter.Children =
            [
                new Div { Class = "flex min-w-0 flex-1 items-center", Children = [posTitle, footnote, formError] },
                new Div { Class = "flex shrink-0 items-center gap-2", Children = [secondaryBtn, submitBtn] },
            ];
            submitBtn.Class = "inline-flex h-8 items-center gap-1.5 rounded-[12px] bg-accent px-3 text-[13px] font-medium text-accent-foreground hover:bg-accent-strong cursor-pointer";
            secondaryBtn.Class = "inline-flex h-8 items-center rounded-[12px] px-3 text-[13px] font-medium text-secondary hover:bg-surface-muted cursor-pointer";
            formView.Class = "flex flex-col gap-3";
            formView.Children = [formHeader, negChipsRow, commentWrap, formFooter, posChipsRow];
        }

        // ---- Thank-you view (pre-built, toggled via display:flex/none) ----
        var thanksTickSurface = new DrawingSurface(ctx =>
            _thanksTickEngine.Paint(ctx.DrawingContext, new Rect(0f, 0f, ctx.ContentBox.Width, ctx.ContentBox.Height), CurrentTokens))
        {
            Ref = _thanksTickRef,
            Class = "size-[22px] shrink-0 pointer-events-none",
            Role = Role.Image,
        };
        thanksTickSurface.Attributes["aria-hidden"] = "true";

        string realThanksMsg = ThanksMessage ?? labels.ThanksMessage;
        string simThanksMsg = ThanksMessage ?? labels.SimulatedThanks;

        var thanksRealSpan = new Span
        {
            Ref = _thanksRealMsgRef,
            Class = "text-xs text-muted",
            Style = "display: none;",
            Children = [new UIText(realThanksMsg)],
        };
        var thanksSimSpan = new Span
        {
            Ref = _thanksSimMsgRef,
            Class = "text-xs text-muted",
            Children = [new UIText(simThanksMsg)],
        };

        var thanksChildren = new NodeList(3);
        thanksChildren.Add(thanksTickSurface);
        thanksChildren.Add(new Div
        {
            Class = Compact ? "flex min-w-0 flex-1 flex-wrap items-center gap-x-2 gap-y-[3px]" : "min-w-0 flex-1 flex flex-col gap-0.5",
            Children =
            [
                new UIText(labels.Thanks) { Class = "text-[13px] font-medium text-foreground" },
                thanksRealSpan,
                thanksSimSpan,
            ],
        });

        if (AllowUndo)
        {
            var undoBtn = new UIButton
            {
                Class = "inline-flex h-7 shrink-0 items-center gap-1 rounded-pill px-2.5 text-xs font-medium text-secondary hover:bg-surface-muted hover:text-foreground cursor-pointer",
                OnClick = _ => UndoFeedback(),
                Children =
                [
                    ArcSpecialAiParts.Glyph(ArcIcons.Undo2, "size-3 shrink-0"),
                    new UIText(labels.Undo),
                ],
            };
            undoBtn.Attributes["type"] = "button";
            undoBtn.Attributes["data-slot"] = "arc-response-feedback-undo";
            thanksChildren.Add(undoBtn);
        }

        var thanksView = new Div
        {
            Ref = _thanksViewRef,
            Class = "items-center gap-2.5",
            Style = "display: none;",
            Children = thanksChildren,
        };
        thanksView.Attributes["data-slot"] = "arc-response-feedback-thanks";

        var panelCard = new Div
        {
            Ref = _panelCardRef,
            Class = "rounded-[16px] border border-border bg-surface px-3.5 py-3",
            Children = [formView, thanksView],
        };

        if (Compact)
        {
            thanksView.Class = "min-h-8 items-center gap-2";
            thanksTickSurface.Class = "size-4 shrink-0 pointer-events-none";
            panelCard.Class = "relative mt-2 w-full shrink-0 overflow-hidden rounded-[14px] border border-border bg-surface-muted/60 p-3";
        }

        var panelWrapper = new Div
        {
            Ref = _panelWrapperRef,
            Style = "display: none; max-height: 0px; opacity: 0; margin-top: 0px; overflow: hidden; pointer-events: none;",
            Children = [panelCard],
        };
        panelWrapper.Attributes["data-slot"] = "arc-response-feedback-panel";

        var root = new Div
        {
            Ref = _rootRef,
            OnKeyDown = e =>
            {
                if (string.Equals(e.Key, "Escape", StringComparison.Ordinal) && IsPanelOpen)
                {
                    e.PreventDefault();
                    ClosePanel();
                }
            },
            Children = [actionRow, panelWrapper],
        };

        if (Compact)
        {
            var measure = new DrawingSurface
            {
                Class = "absolute inset-x-0 top-0 h-px pointer-events-none",
                OnContentBoxChanged = (box, _) => { if (box.Width > 0) SetNarrowWidth(box.Width); },
            };
            actionRow.Children.Add(measure);
        }
        return ArcSpecialAiParts.Style(
            root,
            "arc-feedback-actions",
            "flex w-full flex-col",
            Class,
            Rest);
    }

    private UIButton BuildThumbButton(
        bool isUp,
        string slot,
        string label,
        Ref<Element> btnRef,
        Ref<Element> surfaceRef,
        ResponseFeedbackThumbEngine engine,
        Action onClick)
    {
        var surface = new DrawingSurface(ctx =>
            engine.Paint(ctx.DrawingContext, new Rect(0f, 0f, ctx.ContentBox.Width, ctx.ContentBox.Height), CurrentTokens, _glyphs))
        {
            Ref = surfaceRef,
            Class = Compact ? "size-8 pointer-events-none" : "size-9 pointer-events-none",
            Role = Role.Image,
        };
        surface.Attributes["aria-hidden"] = "true";

        var btn = new UIButton
        {
            Ref = btnRef,
            Class = Compact ? "inline-flex size-8 items-center justify-center rounded-[12px] bg-transparent p-0 cursor-pointer" : "inline-flex size-9 items-center justify-center rounded-pill bg-transparent p-0 cursor-pointer outline-none",
            OnClick = _ => onClick(),
            OnPointerDown = _ =>
            {
                engine.Press(EffectiveMotionLevel);
                InvalidateSurface(surfaceRef);
                EnsureAnimationLoop();
            },
            OnPointerUp = _ =>
            {
                engine.Release(EffectiveMotionLevel);
                InvalidateSurface(surfaceRef);
                EnsureAnimationLoop();
            },
            OnPointerEnter = _ =>
            {
                engine.SetHovered(true, EffectiveMotionLevel);
                InvalidateSurface(surfaceRef);
                EnsureAnimationLoop();
            },
            OnPointerLeave = _ =>
            {
                engine.SetHovered(false, EffectiveMotionLevel);
                engine.Release(EffectiveMotionLevel);
                InvalidateSurface(surfaceRef);
                EnsureAnimationLoop();
            },
            Children = [surface],
        };
        btn.Attributes["type"] = "button";
        btn.Attributes["aria-label"] = label;
        btn.Attributes["aria-pressed"] = "false";
        btn.Attributes["data-slot"] = slot;
        btn.Attributes["data-thumb"] = isUp ? "up" : "down";
        return btn;
    }

    private UIButton BuildChip(string reason, int index, bool isNegative)
    {
        var slot = new ChipSlot
        {
            Label = reason,
            ButtonRef = new Ref<Element>(),
            Selected = false,
        };
        if (isNegative) _negChips.Add(slot);
        else _posChips.Add(slot);

        var btn = new UIButton
        {
            Ref = slot.ButtonRef,
            Class = Compact ? "inline-flex h-7 items-center rounded-pill border border-border bg-surface px-3 text-xs text-secondary hover:text-foreground cursor-pointer"
                : "inline-flex h-7 items-center rounded-pill border border-border bg-surface px-3 text-[13px] font-medium text-secondary hover:bg-surface-muted hover:text-foreground cursor-pointer",
            OnClick = _ => ToggleChip(slot, isNegative),
            Children = [new UIText(reason)],
        };
        btn.Attributes["type"] = "button";
        btn.Attributes["aria-pressed"] = "false";
        btn.Attributes["data-slot"] = "arc-response-feedback-chip";
        btn.Attributes["data-index"] = index.ToString(CultureInfo.InvariantCulture);
        return btn;
    }

    // ---- Interaction logic (1:1 TKCode.Arc.FeedbackActions) ----

    private void PressThumb(FeedbackRating thumb, bool forceExact)
    {
        if (!IsRatingEnabled) return;

        var old = _rating;
        var next = forceExact ? thumb : (old == thumb ? FeedbackRating.None : thumb);
        var level = EffectiveMotionLevel;

        if (IsPanelOpen)
        {
            CancelDetailsSend();
            _thanksCountdownActive = false;
            _thanksRemaining = 0.0;
        }

        _swapTime = SwapDuration;
        _rating = next;
        _ratingFailed = false;
        _detailsFailed = false;

        _upEngine.SetChecked(next == FeedbackRating.Up, level, pop: next == FeedbackRating.Up);
        _downEngine.SetChecked(next == FeedbackRating.Down, level, pop: next == FeedbackRating.Down);

        var posReasons = PositiveReasons ?? DefaultPositiveReasons;
        bool shouldOpen = next == FeedbackRating.Down
            || (next == FeedbackRating.Up && posReasons.Count > 0);

        if (shouldOpen)
        {
            _panelFor = next;
            _phase = PanelPhase.Form;
            _spinnerEngine.SetActive(false);
            ResetFormSelections();
            _panelSpring.SetTarget(open: true, targetHeight: EstimatePanelHeight(), level);
        }
        else
        {
            _panelFor = FeedbackRating.None;
            _phase = PanelPhase.Form;
            _spinnerEngine.SetActive(false);
            _panelSpring.SetTarget(open: false, targetHeight: 0.0, level);
        }

        SyncAllImperative();
        OnRatingChanged?.Invoke(next);
        SendRating(next);
        EnsureAnimationLoop();
    }

    private void ToggleChip(ChipSlot slot, bool isNegative)
    {
        if (_phase == PanelPhase.Sending) return;
        slot.Selected = !slot.Selected;
        ApplyChipStyleImperative(slot);

        // If "Other" chip was toggled on negative form, swap comment placeholder to OtherPlaceholder
        if (isNegative && AllowComment && _commentHost is not null)
        {
            var labels = EffectiveLabels;
            bool otherPicked = IsOtherSelected();
            _commentHost.SyncMeta(
                otherPicked ? labels.OtherPlaceholder : CommentPlaceholder,
                labels.Note,
                CommentMaxLength,
                _phase == PanelPhase.Sending);
        }

        SyncSubmitButtonImperative();
    }

    private bool IsOtherSelected()
    {
        var otherLabel = EffectiveLabels.Other;
        for (int i = 0; i < _negChips.Count; i++)
        {
            if (_negChips[i].Selected && string.Equals(_negChips[i].Label, otherLabel, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }
        return false;
    }

    private List<string> CollectSelectedReasons()
    {
        var list = _panelFor == FeedbackRating.Up ? _posChips : _negChips;
        var result = new List<string>(list.Count);
        for (int i = 0; i < list.Count; i++)
        {
            if (list[i].Selected) result.Add(list[i].Label);
        }
        return result;
    }

    private bool HasFormContent()
    {
        var list = _panelFor == FeedbackRating.Up ? _posChips : _negChips;
        for (int i = 0; i < list.Count; i++)
        {
            if (list[i].Selected) return true;
        }
        return _panelFor == FeedbackRating.Down && AllowComment && !string.IsNullOrWhiteSpace(_commentText);
    }

    private bool CanSubmitNow =>
        IsPanelOpen
        && _phase == PanelPhase.Form
        && (!RequireSelectionToSubmit || HasFormContent() || _detailsFailed);

    private void ResetFormSelections()
    {
        for (int i = 0; i < _negChips.Count; i++) _negChips[i].Selected = false;
        for (int i = 0; i < _posChips.Count; i++) _posChips[i].Selected = false;
        _commentText = string.Empty;
        _detailsFailed = false;
        var labels = EffectiveLabels;
        _commentHost?.ResetAndSync(CommentPlaceholder, labels.Note, CommentMaxLength, readOnly: false);
    }

    private async void SendRating(FeedbackRating rating)
    {
        _ratingSendCts?.Cancel();
        var cts = new CancellationTokenSource();
        _ratingSendCts = cts;
        _ratingFailed = false;
        SyncRowErrorImperative();

        var handler = FeedbackHandler;
        bool simulated = handler is null;
        var submission = new FeedbackSubmission(MessageId, FeedbackStage.Rating, rating, Array.Empty<string>(), null);
        OnFeedbackSubmitted?.Invoke(submission, simulated);

        var labels = EffectiveLabels;
        string said = rating switch
        {
            FeedbackRating.Up => labels.RatedUp,
            FeedbackRating.Down => labels.RatedDown,
            _ => labels.RatingCleared,
        };
        Announce(simulated ? said + ". " + labels.Simulated : said);

        if (handler is null) return;

        try
        {
            await handler(submission, cts.Token);
        }
        catch (Exception) when (cts.IsCancellationRequested || _unmounted)
        {
            return;
        }
        catch (Exception)
        {
            if (ReferenceEquals(_ratingSendCts, cts) && !_unmounted)
            {
                _ratingFailed = true;
                SyncRowErrorImperative();
                Announce(labels.RatingFailed);
            }
            return;
        }

        if (ReferenceEquals(_ratingSendCts, cts))
        {
            _ratingSendCts = null;
        }
    }

    private void CancelDetailsSend()
    {
        _detailsSendCts?.Cancel();
        _detailsSendCts = null;
        _simulatedSendActive = false;
        _simulatedSendRemaining = 0.0;
    }

    private void SubmitDetails()
    {
        if (!CanSubmitNow) return;

        var rating = _panelFor;
        var reasons = CollectSelectedReasons();
        string? note = rating == FeedbackRating.Down && AllowComment && !string.IsNullOrWhiteSpace(_commentText)
            ? _commentText.Trim()
            : null;

        var handler = FeedbackHandler;
        bool simulated = handler is null;
        _lastSubmissionSimulated = simulated;
        var submission = new FeedbackSubmission(MessageId, FeedbackStage.Details, rating, reasons, note);

        // Emit synchronously before async work (1:1 TKCode.Arc + backward-compatible with SpecialAiInteractionsTests)
        OnSubmitFeedback?.Invoke(submission);
        OnFeedbackSubmitted?.Invoke(submission, simulated);

        var labels = EffectiveLabels;
        _detailsFailed = false;

        if (simulated)
        {
            double delaySec = Math.Max(0.0, SimulatedDelay.TotalSeconds);
            if (delaySec <= 0.001)
            {
                CompleteSimulatedSend();
                return;
            }
            _phase = PanelPhase.Sending;
            _spinnerEngine.SetActive(true);
            _simulatedSendActive = true;
            _simulatedSendRemaining = delaySec;
            Announce(labels.Sending);
            SyncFormPhaseImperative();
            EnsureAnimationLoop();
            return;
        }

        _ = SendDetailsAsync(handler!, submission);
    }

    private async Task SendDetailsAsync(
        Func<FeedbackSubmission, CancellationToken, Task> handler,
        FeedbackSubmission submission)
    {
        CancelDetailsSend();
        var cts = new CancellationTokenSource();
        _detailsSendCts = cts;
        _phase = PanelPhase.Sending;
        _spinnerEngine.SetActive(true);
        var labels = EffectiveLabels;
        Announce(labels.Sending);
        SyncFormPhaseImperative();
        EnsureAnimationLoop();

        try
        {
            await handler(submission, cts.Token);
        }
        catch (Exception) when (cts.IsCancellationRequested || _unmounted)
        {
            return;
        }
        catch (Exception)
        {
            if (ReferenceEquals(_detailsSendCts, cts) && !_unmounted)
            {
                _detailsSendCts = null;
                _phase = PanelPhase.Form;
                _spinnerEngine.SetActive(false);
                _detailsFailed = true;
                SyncFormPhaseImperative();
                Announce(labels.SendFailed);
            }
            return;
        }

        if (!ReferenceEquals(_detailsSendCts, cts) || cts.IsCancellationRequested || _unmounted)
        {
            return;
        }
        _detailsSendCts = null;
        EnterThanksPhase(simulated: false);
    }

    private void CompleteSimulatedSend()
    {
        _simulatedSendActive = false;
        _simulatedSendRemaining = 0;
        if (SimulateSendError?.Invoke() == true)
        {
            _phase = PanelPhase.Form;
            _detailsFailed = true;
            _spinnerEngine.SetActive(false);
            Announce(EffectiveLabels.SendFailed);
            SyncFormPhaseImperative();
            return;
        }
        EnterThanksPhase(simulated: true);
    }

    private void EnterThanksPhase(bool simulated)
    {
        _simulatedSendActive = false;
        _simulatedSendRemaining = 0.0;
        _phase = PanelPhase.Thanks;
        _spinnerEngine.SetActive(false);
        _lastSubmissionSimulated = simulated;

        var level = EffectiveMotionLevel;
        _swapTime = Compact && level == ArcMotionLevel.Full ? 0.0 : SwapDuration;
        _thanksTickEngine.Play(level);
        if (!Compact)
            _panelSpring.SetTarget(open: true, targetHeight: ResponseFeedbackToken.ThanksPanelEstimatedHeight, level);

        var labels = EffectiveLabels;
        string msg = ThanksMessage ?? (simulated ? labels.SimulatedThanks : labels.ThanksMessage);
        Announce(labels.Thanks + ". " + msg);

        double holdSec = ThanksDuration.TotalSeconds;
        if (holdSec > 0.001)
        {
            _thanksCountdownActive = true;
            _thanksRemaining = holdSec;
        }
        else
        {
            _thanksCountdownActive = false;
            _thanksRemaining = 0.0;
        }

        SyncAllImperative();
        EnsureAnimationLoop();
    }

    private void MeasureOpenPanel(UIRoot root)
    {
        if (!Compact || !IsPanelOpen || _panelCardRef.Current is not { } card) return;
        // This child retains its natural size while the wrapper clips it. Include
        // the top gap in the spring so wrapping the chips never changes the last frame.
        double measured = card.GetBoundingClientRect().Height;
        if (measured <= 0) return;
        double target = measured + ResponseFeedbackToken.PanelMarginTop;
        if (Math.Abs(_panelSpring.TargetHeight - target) < 0.25) return;
        // The success message takes the new height immediately. The outgoing
        // form is clipped inside the card for the first 100 ms of the swap.
        _panelSpring.SetTarget(true, target, IsShowingThanks ? ArcMotionLevel.Off : EffectiveMotionLevel);
        ApplyPanelSpringImperative();
        EnsureAnimationLoop();
    }

    private void ApplySwap()
    {
        if (!IsShowingThanks || _swapTime >= SwapDuration)
        {
            _formViewRef.Current?.SetStyleOverride("opacity", null);
            _thanksViewRef.Current?.SetStyleOverride("opacity", null);
            _thanksViewRef.Current?.SetStyleOverride("transform", null);
            return;
        }
        double exit = Math.Min(1, _swapTime / ResponseFeedbackToken.SwapOutSeconds);
        double opacity = Math.Pow(1 - exit, 3);
        _formViewRef.Current?.SetStyleOverride("opacity", FormattableString.Invariant($"{opacity:0.###}"));
        double progress = Math.Max(0, (_swapTime - ThanksDelay) / ResponseFeedbackToken.SwapFadeSeconds);
        double enter = 1 - Math.Pow(1 - progress, 5);
        if (_thanksViewRef.Current is not { } thanks) return;
        thanks.SetStyleOverride("opacity", FormattableString.Invariant($"{enter:0.###}"));
        thanks.SetStyleOverride("transform", FormattableString.Invariant($"translateY({2 * (1 - enter):0.##}px)"));
    }

    private double EstimatePanelHeight()
    {
        if (_phase == PanelPhase.Thanks)
        {
            return ResponseFeedbackToken.ThanksPanelEstimatedHeight;
        }
        if (_panelFor == FeedbackRating.Up)
        {
            return ResponseFeedbackToken.PositivePanelEstimatedHeight;
        }
        return AllowComment
            ? ResponseFeedbackToken.NegativePanelEstimatedHeight
            : ResponseFeedbackToken.NegativePanelNoCommentHeight;
    }

    // ---- Imperative zero-DOM-rebuild visual synchronization ----

    private void SyncAllImperative()
    {
        SyncThumbsImperative();
        SyncRowErrorImperative();
        SyncFormPhaseImperative();
        ApplyPanelSpringImperative();
    }

    private void SyncThumbsImperative()
    {
        if (_upBtnRef.Current is { } upEl)
        {
            upEl.SetAttributeOverride("aria-pressed", _rating == FeedbackRating.Up ? "true" : "false");
            upEl.SetStyleOverride("opacity", IsRatingEnabled ? "1" : "0.45");
            upEl.SetStyleOverride("cursor", IsRatingEnabled ? "pointer" : "default");
        }
        if (_downBtnRef.Current is { } downEl)
        {
            downEl.SetAttributeOverride("aria-pressed", _rating == FeedbackRating.Down ? "true" : "false");
            downEl.SetStyleOverride("opacity", IsRatingEnabled ? "1" : "0.45");
            downEl.SetStyleOverride("cursor", IsRatingEnabled ? "pointer" : "default");
        }
        InvalidateSurface(_upSurfaceRef);
        InvalidateSurface(_downSurfaceRef);
    }

    private void SyncRowErrorImperative()
    {
        if (_rowErrorRef.Current is { } el)
        {
            el.SetStyleOverride("display", _ratingFailed ? "flex" : "none");
        }
    }

    private void SyncFormPhaseImperative()
    {
        bool showThanks = _phase == PanelPhase.Thanks;
        if (Compact) ApplySwap();
        bool isNegative = _panelFor != FeedbackRating.Up;

        if (_formViewRef.Current is { } fEl)
        {
            bool overlay = showThanks && IsShowingThanks && _swapTime < ResponseFeedbackToken.SwapOutSeconds;
            fEl.SetStyleOverride("display", !showThanks || overlay ? "flex" : "none");
            if (Compact)
            {
                fEl.SetAttributeOverride("inert", showThanks ? "" : null);
                fEl.SetAttributeOverride("aria-hidden", showThanks ? "true" : null);
                fEl.SetStyleOverride("position", overlay ? "absolute" : null);
                fEl.SetStyleOverride("top", overlay ? "12px" : null);
                fEl.SetStyleOverride("left", overlay ? "12px" : null);
                fEl.SetStyleOverride("right", overlay ? "12px" : null);
            }
        }
        if (_thanksViewRef.Current is { } tEl)
        {
            tEl.SetStyleOverride("display", showThanks ? "flex" : "none");
        }

        if (showThanks)
        {
            if (_thanksRealMsgRef.Current is { } realEl)
            {
                realEl.SetStyleOverride("display", _lastSubmissionSimulated ? "none" : "block");
            }
            if (_thanksSimMsgRef.Current is { } simEl)
            {
                simEl.SetStyleOverride("display", _lastSubmissionSimulated ? "block" : "none");
            }
            InvalidateSurface(_thanksTickRef);
            return;
        }

        if (Compact)
        {
            _formHeaderRef.Current?.SetStyleOverride("display", isNegative ? "flex" : "none");
            _formViewRef.Current?.SetStyleOverride("gap", isNegative ? "12px" : "6px");
            _formViewRef.Current?.SetStyleOverride("margin-top", isNegative ? "0px" : "-6px");
        }
        if (_negTitleRef.Current is { } ntEl) ntEl.SetStyleOverride("display", isNegative ? "inline" : "none");
        if (_posTitleRef.Current is { } ptEl) ptEl.SetStyleOverride("display", isNegative ? "none" : "inline");
        if (_negChipsRef.Current is { } ncEl) ncEl.SetStyleOverride("display", isNegative ? "flex" : "none");
        if (_posChipsRef.Current is { } pcEl) pcEl.SetStyleOverride("display", isNegative ? "none" : "flex");
        if (_commentWrapRef.Current is { } cwEl) cwEl.SetStyleOverride("display", isNegative && AllowComment ? "block" : "none");

        for (int i = 0; i < _negChips.Count; i++) ApplyChipStyleImperative(_negChips[i]);
        for (int i = 0; i < _posChips.Count; i++) ApplyChipStyleImperative(_posChips[i]);

        SyncFooterImperative();
        SyncSubmitButtonImperative();
    }

    private void SyncFooterImperative()
    {
        bool isNegative = _panelFor != FeedbackRating.Up;
        bool showFootnote = isNegative && !_detailsFailed && !_isNarrow && !string.IsNullOrEmpty(PrivacyNote);
        if (_footnoteRef.Current is { } fnEl)
        {
            fnEl.SetStyleOverride("display", showFootnote ? "block" : "none");
        }
        if (_formErrorRef.Current is { } errEl)
        {
            errEl.SetStyleOverride("display", _detailsFailed ? "flex" : "none");
        }
        bool hideSecondary = _isNarrow && isNegative;
        if (_secondaryBtnRef.Current is { } secEl)
        {
            secEl.SetStyleOverride("display", hideSecondary ? "none" : "inline-flex");
        }
        if (_secondaryCancelSpanRef.Current is { } cEl)
        {
            cEl.SetStyleOverride("display", isNegative ? "inline" : "none");
        }
        if (_secondarySkipSpanRef.Current is { } sEl)
        {
            sEl.SetStyleOverride("display", isNegative ? "none" : "inline");
        }
    }

    private void SyncSubmitButtonImperative()
    {
        bool isNegative = _panelFor != FeedbackRating.Up;
        bool sending = _phase == PanelPhase.Sending;
        bool enabled = sending || CanSubmitNow;
        if (Compact && !isNegative)
        {
            bool skip = !sending && !_detailsFailed && !HasFormContent();
            _posTitleRef.Current?.SetStyleOverride("display", _detailsFailed ? "none" : "inline");
            _secondaryBtnRef.Current?.SetStyleOverride("display", skip ? "inline-flex" : "none");
            _submitBtnRef.Current?.SetStyleOverride("display", skip ? "none" : "inline-flex");
        }
        else if (Compact) _submitBtnRef.Current?.SetStyleOverride("display", "inline-flex");

        if (_submitSpinnerRef.Current is { } spEl)
        {
            spEl.SetStyleOverride("display", sending ? "block" : "none");
            if (sending) InvalidateSurface(_submitSpinnerRef);
        }
        if (_submitLabelRef.Current is { } subEl)
        {
            subEl.SetStyleOverride("display", !_detailsFailed && isNegative ? "inline" : "none");
        }
        if (_sendLabelRef.Current is { } sndEl)
        {
            sndEl.SetStyleOverride("display", !_detailsFailed && !isNegative ? "inline" : "none");
        }
        if (_retryLabelRef.Current is { } rtyEl)
        {
            rtyEl.SetStyleOverride("display", _detailsFailed ? "inline" : "none");
        }
        if (_submitBtnRef.Current is { } btnEl)
        {
            btnEl.SetStyleOverride("opacity", enabled ? "1" : "0.45");
            btnEl.SetStyleOverride("cursor", enabled ? "pointer" : "default");
            btnEl.SetAttributeOverride("aria-disabled", enabled ? "false" : "true");
        }
    }

    private void ApplyChipStyleImperative(ChipSlot slot)
    {
        if (slot.ButtonRef.Current is not { } el) return;
        var tokens = CurrentTokens;
        if (slot.Selected && Compact)
        {
            el.SetStyleOverride("background-color", ArcSpecialAiParts.CssColor(tokens.AccentSubtle));
            el.SetStyleOverride("border-color", ArcSpecialAiParts.CssColor(tokens.Accent));
            el.SetStyleOverride("color", ArcSpecialAiParts.CssColor(tokens.Accent));
        }
        else if (slot.Selected)
        {
            // 1:1 TKCode.Arc: selected chips invert to solid Foreground fill + Background text
            el.SetStyleOverride("background-color", ArcSpecialAiParts.CssColor(tokens.Foreground));
            el.SetStyleOverride("border-color", ArcSpecialAiParts.CssColor(tokens.Foreground));
            el.SetStyleOverride("color", ArcSpecialAiParts.CssColor(tokens.Background));
        }
        else
        {
            el.SetStyleOverride("background-color", ArcSpecialAiParts.CssColor(tokens.Surface));
            el.SetStyleOverride("border-color", ArcSpecialAiParts.CssColor(tokens.Border));
            el.SetStyleOverride("color", ArcSpecialAiParts.CssColor(tokens.TextSecondary));
        }
        el.SetAttributeOverride("aria-pressed", slot.Selected ? "true" : "false");
    }

    private void ApplyPanelSpringImperative()
    {
        if (_panelWrapperRef.Current is not { } el) return;
        double h = Math.Max(0.0, _panelSpring.CurrentHeight);
        double op = Math.Clamp(_panelSpring.CurrentOpacity, 0.0, 1.0);
        bool expanding = _panelSpring.IsExpandedTarget;
        bool visible = expanding || h > 0.5 || op > 0.01;
        if (Compact)
        {
            el.SetStyleOverride("display", visible ? "block" : "none");
            el.SetStyleOverride("max-height", "none");
            el.SetStyleOverride("height", FormattableString.Invariant($"{h:0.##}px"));
            el.SetStyleOverride("opacity", FormattableString.Invariant($"{op:0.###}"));
            el.SetStyleOverride("overflow", expanding && !_panelSpring.IsAnimating ? "visible" : "hidden");
            el.SetStyleOverride("pointer-events", expanding ? "auto" : "none");
            return;
        }
        double marginTop = visible
            ? ResponseFeedbackToken.PanelMarginTop * Math.Clamp(expanding ? Math.Max(op, 0.01) : op, 0.0, 1.0)
            : 0.0;
        double ty = expanding ? -6.0 * (1.0 - op) : 0.0;

        double renderOp = expanding ? Math.Max(op, 0.01) : op;
        el.SetStyleOverride("display", visible ? "block" : "none");
        el.SetStyleOverride("max-height", FormattableString.Invariant($"{h:0.##}px"));
        el.SetStyleOverride("opacity", FormattableString.Invariant($"{renderOp:0.###}"));
        el.SetStyleOverride("margin-top", FormattableString.Invariant($"{marginTop:0.##}px"));
        el.SetStyleOverride("transform", FormattableString.Invariant($"translateY({ty:0.##}px)"));
        el.SetStyleOverride("overflow", expanding ? "visible" : "hidden");
        el.SetStyleOverride("pointer-events", expanding ? "auto" : "none");
    }

    private void Announce(string text)
    {
        if (string.Equals(_lastAnnouncement, text, StringComparison.Ordinal)) return;
        _lastAnnouncement = text;
        if (_announcerRef.Current is { } el)
        {
            el.SetAttributeOverride("aria-label", text);
        }
    }

    // ---- Unified UIClock animation loop (0 timers when settled/unmounted) ----

    private void OnThemeChanged(ArcThemeState _)
    {
        if (_unmounted) return;
        _glyphs.Clear();
        SyncAllImperative();
        InvalidateLeadingSurfaces();
    }

    private bool NeedsAnimationLoop()
    {
        var level = EffectiveMotionLevel;
        if (_simulatedSendActive || _thanksCountdownActive || (IsShowingThanks && _swapTime < SwapDuration)) return true;
        if (_panelSpring.IsAnimating) return true;
        if (_upEngine.IsAnimating(level) || _downEngine.IsAnimating(level)) return true;
        if (_spinnerEngine.IsAnimating(level) || _thanksTickEngine.IsAnimating) return true;
        if (_copyEngine is not null && _copyEngine.IsAnimating(level)) return true;
        if (_regenEngine is not null && _regenEngine.IsAnimating(level)) return true;
        if (_shareEngine is not null && _shareEngine.IsAnimating(level)) return true;
        return false;
    }

    private void EnsureAnimationLoop()
    {
        if (_unmounted || _animLoop is not null || !NeedsAnimationLoop())
        {
            return;
        }
        var clock = Root?.Clock;
        if (clock is null) return;
        _lastFrameTime = clock.Now;
        _hasLastFrameTime = true;
        _animLoop = clock.Schedule(s_frameInterval, _stepFrameAction);
    }

    private void StopAnimationLoop()
    {
        _animLoop?.Dispose();
        _animLoop = null;
        _hasLastFrameTime = false;
    }

    private void StepFrame()
    {
        _animLoop = null;
        if (_unmounted) return;

        var clock = Root?.Clock;
        if (clock is null) return;

        var now = clock.Now;
        double dt = _hasLastFrameTime ? Math.Clamp((now - _lastFrameTime).TotalSeconds, 0.001, 0.1) : 0.016;
        _lastFrameTime = now;
        _hasLastFrameTime = true;

        var level = EffectiveMotionLevel;

        // 1. Simulated details send countdown
        if (_simulatedSendActive)
        {
            _simulatedSendRemaining -= dt;
            if (_simulatedSendRemaining <= 0.0)
            {
                CompleteSimulatedSend();
            }
        }

        // 2. Thank-you auto-collapse countdown
        if (_thanksCountdownActive)
        {
            _thanksRemaining -= dt;
            if (_thanksRemaining <= 0.0)
            {
                _thanksCountdownActive = false;
                _thanksRemaining = 0.0;
                if (IsShowingThanks)
                {
                    ClosePanel();
                }
            }
        }

        if (IsShowingThanks && _swapTime < SwapDuration)
        {
            bool leaving = _swapTime < ResponseFeedbackToken.SwapOutSeconds;
            _swapTime = level == ArcMotionLevel.Full ? Math.Min(SwapDuration, _swapTime + dt) : SwapDuration;
            if (leaving && _swapTime >= ResponseFeedbackToken.SwapOutSeconds)
                SyncFormPhaseImperative();
            else
                ApplySwap();
        }

        // 3. Step all retained engines & spring drawer
        if (_upEngine.Step(dt, level)) InvalidateSurface(_upSurfaceRef);
        if (_downEngine.Step(dt, level)) InvalidateSurface(_downSurfaceRef);
        if (_spinnerEngine.Step(dt, level)) InvalidateSurface(_submitSpinnerRef);
        if (_thanksTickEngine.Step(dt, level)) InvalidateSurface(_thanksTickRef);
        if (_panelSpring.Step(dt, level)) ApplyPanelSpringImperative();

        if (_copyEngine is not null && _copyEngine.Step(dt, level) && _copySurfaceRef is not null)
        {
            InvalidateSurface(_copySurfaceRef);
        }
        if (_regenEngine is not null && _regenEngine.Step(dt, level) && _regenSurfaceRef is not null)
        {
            InvalidateSurface(_regenSurfaceRef);
        }
        if (_shareEngine is not null && _shareEngine.Step(dt, level) && _shareSurfaceRef is not null)
        {
            InvalidateSurface(_shareSurfaceRef);
        }

        // Completing a send or closing the panel can already have scheduled a frame.
        if (_animLoop is not null) return;
        if (NeedsAnimationLoop())
        {
            _animLoop = clock.Schedule(s_frameInterval, _stepFrameAction);
        }
        else
        {
            _hasLastFrameTime = false;
        }
    }

    private void InvalidateLeadingSurfaces()
    {
        if (_copySurfaceRef is not null) InvalidateSurface(_copySurfaceRef);
        if (_regenSurfaceRef is not null) InvalidateSurface(_regenSurfaceRef);
        if (_shareSurfaceRef is not null) InvalidateSurface(_shareSurfaceRef);
    }

    private static void InvalidateSurface(Ref<Element> r)
    {
        if (r.Current is DrawingSurfaceElement dse)
        {
            dse.InvalidatePaint();
        }
    }
}
