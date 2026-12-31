using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Svg;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// AI response card with copy → check spring morph, regenerate, optional share, thumbs up/down rating,
/// spring-expanding reason chips &amp; optional comment drawer, animated thank-you tick confirmation &amp; undo
/// (1:1 fidelity rebuild of official <c>TKCode.Arc.ResponseFeedback</c> with strictly 0 per-frame DOM rebuilds
/// and 0 idle timers when settled or unmounted).
/// </summary>
public sealed partial class ResponseFeedback : Component
{
    private readonly Ref<Element> _copyBtnRef = new();
    private readonly Ref<Element> _copySurfaceRef = new();
    private readonly Ref<Element> _regenSurfaceRef = new();
    private readonly Ref<Element> _shareSurfaceRef = new();

    private readonly ResponseFeedbackGlyphCache _glyphs = new();
    private readonly ResponseFeedbackCopyEngine _copyEngine = new();
    private readonly ResponseFeedbackRowIconEngine _regenEngine = new(ArcIcons.RefreshCw);
    private readonly ResponseFeedbackRowIconEngine _shareEngine = new(ArcIcons.Share);

    private FeedbackActions? _actions;
    private int _buildCount;

    // ---- Backward-compatible public API ----

    public string? MessageId { get; set; } = "msg-42";
    public string ModelName { get; set; } = "Arc Assistant";
    public string? PromptText { get; set; } = "How can we cut cold-start latency on our edge worker without sacrificing streaming?";
    public string ReplyText { get; set; } = "Keep the entry bundle under 40 KB by lazy-loading parser plugins, enable HTTP/2 chunked flushes before tool calls finish, and pre-warm DNS + TLS pools at boot.";
    public IReadOnlyList<string>? PositiveReasons { get; set; }
    public IReadOnlyList<string>? NegativeReasons { get; set; }
    public bool AllowsRegenerate { get; set; } = true;
    public bool AllowComment { get; set; } = true;
    public string? PrivacyNote { get; set; } = "Feedback is used to improve response quality.";
    public Action<FeedbackRating>? OnRatingChanged { get; set; }
    public Action<FeedbackSubmission>? OnSubmitFeedback { get; set; }
    public Action? OnRegenerate { get; set; }
    public Action<string>? OnCopy { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    // ---- 1:1 TKCode.Arc ResponseFeedback extensions ----

    /// <summary>The model's 24×24 mark glyph drawn at 16 px; defaults to <see cref="ArcIcons.Sparkles"/>.</summary>
    public SvgDocument? ModelMark { get; set; }

    /// <summary>Plain text for the copy action; when null, falls back to <see cref="ReplyText"/>.</summary>
    public string? CopyText { get; set; }

    /// <summary>Shows the Copy → Check action button in the leading row.</summary>
    public bool ShowCopyButton { get; set; } = true;

    /// <summary>Shows an optional Share action button in the leading row.</summary>
    public bool AllowsShare { get; set; }

    /// <summary>Invoked when the Share button is clicked.</summary>
    public Action<string>? OnShare { get; set; }

    /// <summary>Optional content pinned to the end of the action row (e.g., timestamp or token count).</summary>
    public Node? Trailing { get; set; }

    /// <summary>Initial rating loaded from storage.</summary>
    public FeedbackRating InitialRating { get; set; } = FeedbackRating.None;

    /// <summary>Optional async persistence handler (null simulates sends).</summary>
    public Func<FeedbackSubmission, CancellationToken, Task>? FeedbackHandler { get; set; }

    /// <summary>Placeholder for the optional comment field.</summary>
    public string CommentPlaceholder { get; set; } = "Add details (optional)";

    /// <summary>Maximum character length for the optional comment field.</summary>
    public int CommentMaxLength { get; set; } = 1000;

    /// <summary>Optional override for the thank-you state's second line.</summary>
    public string? ThanksMessage { get; set; }

    /// <summary>How long the thank-you confirmation holds before folding back into the row.</summary>
    public TimeSpan ThanksDuration { get; set; } =
        TimeSpan.FromMilliseconds(ResponseFeedbackToken.DefaultThanksDurationMs);

    /// <summary>Whether the rating thumbs are enabled (disable while reply is streaming).</summary>
    public bool IsRatingEnabled { get; set; } = true;

    /// <summary>When true, Submit/Send requires a selected chip or note (strict TKCode.Arc mode).</summary>
    public bool RequireSelectionToSubmit { get; set; }

    /// <summary>Compact conversation layout with the positive action next to the question.</summary>
    public bool Compact { get; set; }

    /// <summary>Called when a simulated detail submission finishes. Return true to retain the form for retry.</summary>
    public Func<bool>? SimulateSendError { get; set; }

    /// <summary>Example thread about a slow query with separate positive and negative reason panels.</summary>
    public static ResponseFeedback CreateQueryExample() => new()
    {
        ModelName = "Claude Sonnet 5.5",
        ModelMark = AiMarks.Claude,
        PromptText = "Why is my orders query slower with the new index?",
        ReplyText = "The index sorts orders by date before filtering for payment. Try indexing both status and created_at so the database can filter and sort in one pass.",
        Compact = true,
        AllowUndo = false,
        AllowsRegenerate = false,
        PrivacyNote = "Shares this reply for review",
        RequireSelectionToSubmit = true,
        Labels = new ResponseFeedbackLabels
        {
            Thanks = "Thanks for the feedback",
            SimulatedThanks = "Demo feedback saved.",
            Close = "Close feedback",
            SendFailed = "Couldn't send",
        },
    };

    /// <summary>Shows an Undo button inside the thank-you state.</summary>
    public bool AllowUndo { get; set; } = true;

    /// <summary>Localized labels and screen-reader announcements.</summary>
    private ResponseFeedbackLabels? _labelsOverride;
    [System.Diagnostics.CodeAnalysis.AllowNull]
    public ResponseFeedbackLabels Labels
    {
        get => _labelsOverride ?? ResponseFeedbackLabels.FromLocalization(ArcLocalization.ResolveManager(this));
        set { _labelsOverride = value; }
    }

    /// <summary>Optional per-instance motion level override.</summary>
    public ArcMotionLevel? MotionLevelOverride { get; set; }

    /// <summary>Invoked for every submission (both rating and details stages) with simulated flag.</summary>
    public Action<FeedbackSubmission, bool>? OnFeedbackSubmitted { get; set; }

    /// <summary>Invoked when the user clicks Undo inside the thank-you state.</summary>
    public Action? OnUndo { get; set; }

    /// <summary>Invoked once mounted with this instance.</summary>
    public Action<ResponseFeedback>? OnReady { get; set; }

    /// <summary>The inner <see cref="FeedbackActions"/> control once mounted.</summary>
    public FeedbackActions? Actions => _actions;

    // ---- Internal test / telemetry hooks ----

    internal int BuildCount => _buildCount;
    internal int ActionsBuildCount => _actions?.BuildCount ?? 0;
    internal bool HasActiveAnimationLoop => _actions?.HasActiveAnimationLoop ?? false;
    internal bool HasActiveTimers => _actions?.HasActiveTimers ?? false;
    internal bool IsCopied => _copyEngine.IsCopied;
    internal double CopyMorphProgress => _copyEngine.MorphProgress;
    internal double CopyPressScale => _copyEngine.PressScale;
    internal int CopyPaintCount => _copyEngine.PaintCount;
    internal int RegenPaintCount => _regenEngine.PaintCount;

    protected override void OnMount()
    {
        OnReady?.Invoke(this);
    }

    protected override void OnUnmount()
    {
        _copyEngine.Reset();
        _glyphs.Clear();
    }

    private ArcMotionLevel EffectiveMotionLevel =>
        MotionLevelOverride ?? ArcThemeManager.Current.MotionLevel;

    private static ArcDesignTokens CurrentTokens => ArcThemeManager.PeekTokens();

    protected override Node Build()
    {
        _buildCount++;
        var labels = _labelsOverride ?? ResponseFeedbackLabels.ResolveCached(ArcLocalization.ResolveManager(this));
        var children = new NodeList(4);

        // 1. Optional user prompt bubble (right-aligned, 18px radius, 48px left inset)
        if (!string.IsNullOrEmpty(PromptText))
        {
            var prompt = new Div
            {
                Class = Compact ? "self-end max-w-[85%] rounded-[14px] bg-surface-muted px-3 py-2 text-[13px] leading-5"
                    : "self-end ml-12 rounded-[18px] bg-surface-muted px-3.5 py-[9px] text-[13px] leading-[22px] text-foreground",
                Children = [new UIText(PromptText)],
            };
            prompt.Attributes["data-slot"] = "arc-response-feedback-prompt";
            children.Add(prompt);
        }

        // 2. Model mark + name + reply body
        var modelChildren = new NodeList(2);
        modelChildren.Add(ArcSpecialAiParts.Glyph(ModelMark ?? ArcIcons.Sparkles, "size-4 shrink-0 text-accent"));
        if (!string.IsNullOrEmpty(ModelName))
        {
            modelChildren.Add(new UIText(ModelName) { Class = "text-[13px] font-medium text-foreground" });
        }

        var replyText = new UIText(ReplyText)
        {
            Class = Compact ? "text-[13.5px] leading-[19px] text-foreground" : "text-[13px] leading-[22px] text-foreground",
        };
        replyText.Attributes["data-slot"] = "arc-response-feedback-reply";

        children.Add(new Div
        {
            Class = Compact ? "flex flex-col gap-2" : "flex flex-col gap-2.5",
            Children =
            [
                new Div { Class = Compact ? "flex min-h-5 items-center gap-2" : "flex items-center gap-2", Children = modelChildren },
                replyText,
            ],
        });

        // 3. Leading action buttons (Copy -> Check morph, Regenerate, optional Share + subtle divider)
        var leadingChildren = new NodeList(4);
        if (ShowCopyButton)
        {
            leadingChildren.Add(BuildCopyButton(labels));
        }
        if (AllowsRegenerate)
        {
            leadingChildren.Add(BuildRowIconButton(
                slot: "arc-response-feedback-regenerate",
                label: labels.Regenerate,
                surfaceRef: _regenSurfaceRef,
                engine: _regenEngine,
                onClick: () =>
                {
                    _regenEngine.TriggerSpin(EffectiveMotionLevel);
                    _actions?.NotifyExternalAnimationNeeded();
                    OnRegenerate?.Invoke();
                }));
        }
        if (AllowsShare)
        {
            leadingChildren.Add(BuildRowIconButton(
                slot: "arc-response-feedback-share",
                label: labels.Share,
                surfaceRef: _shareSurfaceRef,
                engine: _shareEngine,
                onClick: () => OnShare?.Invoke(CopyText ?? ReplyText)));
        }
        if (!Compact && leadingChildren.Count > 0)
        {
            leadingChildren.Add(new Div { Class = "mx-1 h-3.5 w-px bg-border-subtle" });
        }

        Node? leadingNode = leadingChildren.Count > 0
            ? new Div { Class = "flex items-center gap-0.5", Children = leadingChildren }
            : null;

        // 4. Inner FeedbackActions (owns single UIClock loop + spring drawer + thumbs + form + thanks)
        var actions = new FeedbackActions
        {
            Key = "rf-actions",
            Compact = Compact,
            SimulateSendError = SimulateSendError,
            Leading = leadingNode,
            Trailing = Trailing,
            MessageId = MessageId,
            InitialRating = InitialRating,
            FeedbackHandler = FeedbackHandler,
            NegativeReasons = NegativeReasons,
            PositiveReasons = PositiveReasons,
            AllowComment = AllowComment,
            CommentPlaceholder = CommentPlaceholder,
            CommentMaxLength = CommentMaxLength,
            PrivacyNote = PrivacyNote,
            ThanksMessage = ThanksMessage,
            ThanksDuration = ThanksDuration,
            IsRatingEnabled = IsRatingEnabled,
            RequireSelectionToSubmit = RequireSelectionToSubmit,
            AllowUndo = AllowUndo,
            Labels = labels,
            MotionLevelOverride = MotionLevelOverride,
            OnRatingChanged = OnRatingChanged,
            OnSubmitFeedback = OnSubmitFeedback,
            OnFeedbackSubmitted = OnFeedbackSubmitted,
            OnUndo = OnUndo,
            OnReady = a =>
            {
                _actions = a;
                a.RegisterLeadingEngines(
                    ShowCopyButton ? _copyEngine : null,
                    ShowCopyButton ? _copySurfaceRef : null,
                    AllowsRegenerate ? _regenEngine : null,
                    AllowsRegenerate ? _regenSurfaceRef : null,
                    AllowsShare ? _shareEngine : null,
                    AllowsShare ? _shareSurfaceRef : null);
            },
        };
        children.Add(actions);

        return ArcSpecialAiParts.Style(
            new Div { Children = children },
            "arc-response-feedback",
            Compact ? "flex w-full max-w-[500px] flex-col gap-4 rounded-[20px] border border-border bg-surface p-4"
                : "flex w-full max-w-[560px] flex-col gap-4 rounded-[20px] border border-border bg-surface p-6 shadow-resting",
            Class,
            Rest);
    }

    private UIButton BuildCopyButton(ResponseFeedbackLabels labels)
    {
        var surface = new DrawingSurface(ctx =>
            _copyEngine.Paint(ctx.DrawingContext, new Rect(0f, 0f, ctx.ContentBox.Width, ctx.ContentBox.Height), CurrentTokens))
        {
            Ref = _copySurfaceRef,
            Class = Compact ? "size-8 pointer-events-none" : "size-9 pointer-events-none",
            Role = Role.Image,
        };
        surface.Attributes["aria-hidden"] = "true";

        var btn = new UIButton
        {
            Ref = _copyBtnRef,
            Class = Compact ? "inline-flex size-8 items-center justify-center rounded-[12px] bg-transparent p-0 cursor-pointer" : "inline-flex size-9 items-center justify-center rounded-pill bg-transparent p-0 cursor-pointer outline-none",
            OnClick = e =>
            {
                string payload = CopyText ?? ReplyText;
                _copyEngine.TriggerCopied(EffectiveMotionLevel);
                if (_copyBtnRef.Current is { } el)
                {
                    el.SetAttributeOverride("aria-label", labels.Copied);
                }
                _actions?.NotifyExternalAnimationNeeded();
                if (Root?.Input.Clipboard is { } clipboard) _ = clipboard.SetTextAsync(payload);
                OnCopy?.Invoke(payload);
            },
            OnPointerDown = _ =>
            {
                _copyEngine.Press(EffectiveMotionLevel);
                _actions?.NotifyExternalAnimationNeeded();
            },
            OnPointerUp = _ =>
            {
                _copyEngine.Release(EffectiveMotionLevel);
                _actions?.NotifyExternalAnimationNeeded();
            },
            OnPointerEnter = _ =>
            {
                _copyEngine.SetHovered(true, EffectiveMotionLevel);
                _actions?.NotifyExternalAnimationNeeded();
            },
            OnPointerLeave = _ =>
            {
                _copyEngine.SetHovered(false, EffectiveMotionLevel);
                _copyEngine.Release(EffectiveMotionLevel);
                _actions?.NotifyExternalAnimationNeeded();
            },
            Children = [surface],
        };
        btn.Attributes["type"] = "button";
        btn.Attributes["aria-label"] = labels.CopyReply;
        btn.Attributes["data-slot"] = "arc-response-feedback-copy";
        return btn;
    }

    private UIButton BuildRowIconButton(
        string slot,
        string label,
        Ref<Element> surfaceRef,
        ResponseFeedbackRowIconEngine engine,
        Action onClick)
    {
        var surface = new DrawingSurface(ctx =>
            engine.Paint(ctx.DrawingContext, new Rect(0f, 0f, ctx.ContentBox.Width, ctx.ContentBox.Height), CurrentTokens, _glyphs))
        {
            Ref = surfaceRef,
            Class = "size-9 pointer-events-none",
            Role = Role.Image,
        };
        surface.Attributes["aria-hidden"] = "true";

        var btn = new UIButton
        {
            Class = "inline-flex size-9 items-center justify-center rounded-pill bg-transparent p-0 cursor-pointer outline-none",
            OnClick = _ => onClick(),
            OnPointerDown = _ =>
            {
                engine.Press(EffectiveMotionLevel);
                _actions?.NotifyExternalAnimationNeeded();
            },
            OnPointerUp = _ =>
            {
                engine.Release(EffectiveMotionLevel);
                _actions?.NotifyExternalAnimationNeeded();
            },
            OnPointerEnter = _ =>
            {
                engine.SetHovered(true, EffectiveMotionLevel);
                _actions?.NotifyExternalAnimationNeeded();
            },
            OnPointerLeave = _ =>
            {
                engine.SetHovered(false, EffectiveMotionLevel);
                engine.Release(EffectiveMotionLevel);
                _actions?.NotifyExternalAnimationNeeded();
            },
            Children = [surface],
        };
        btn.Attributes["type"] = "button";
        btn.Attributes["aria-label"] = label;
        btn.Attributes["data-slot"] = slot;
        return btn;
    }
}
