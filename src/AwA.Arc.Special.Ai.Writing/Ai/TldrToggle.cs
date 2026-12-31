using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Threading.Tasks;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Platform;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// AI article reader &amp; summarizer card (1:1 port of official <c>TKCode.Arc.TldrToggle</c>) rebuilt on
/// retained <see cref="DrawingSurface"/> layers driven by a single <see cref="UIClock"/> loop with
/// strictly zero per-frame DOM rebuilds:
/// <list type="bullet">
///   <item>Editorial header with source mark or tinted monogram, source name, publication date, automatic or
///     explicit reading time (at 230 WPM), 20/28 headline, and author initials + name row.</item>
///   <item>Gliding Full / Summary / Key points mode switcher on a 0.26s critically damped settle spring with
///     roving tabindex and arrow/Home/End keyboard navigation, paired with a 1–5 length slider (~35–130 words /
///     3–7 points) that stacks responsively below 520 px.</item>
///   <item>Retained streaming body surface with shimmering "Reading the article" line, 3–8 word chunked reveal
///     with 140 ms per-chunk fades, dashed-circle → check key-point checklist, interactive <c>¶ N</c> jump links
///     with smooth 160 ms / 1400 ms / 600 ms paragraph highlight, error alert with Try again, and a bounce-free
///     0.26s height spring morphing smoothly between Full article and TL;DR.</item>
///   <item>Footer with semantic status glyph + shimmering Writing/Thinking label, word &amp; reading-time
///     reduction pill, model credit, Stop (plus Escape key), Regenerate, and Copy → Check spring morph.</item>
///   <item>Per-(Mode, Length) result caching, optional <see cref="AutoPlay"/>, full Light/Dark OKLCH palette,
///     and <c>Full</c>/<c>Reduced</c>/<c>Off</c> motion compliance.</item>
/// </list>
/// </summary>
public sealed partial class TldrToggle : Component
{
    private static readonly TimeSpan s_frameInterval = TimeSpan.FromMilliseconds(16);
    private static readonly TldrToggleSimulation s_defaultSimulation = TldrToggleSimulation.CreateDefault();
    private static readonly TldrArticle s_emptyArticle = new(string.Empty, []);
    private static readonly TldrModel s_noModel = new(string.Empty);

    private static readonly TldrMode[] s_modes =
    [
        TldrMode.Full,
        TldrMode.Summary,
        TldrMode.KeyPoints,
    ];

    private const int MaxJumpButtons = 7;

    private sealed class Runtime
    {
        public readonly Ref<Element> RootRef = new();
        public readonly Ref<Element> ControlsRef = new();
        public readonly Ref<Element> ModeTrackRef = new();
        public readonly Ref<Element> ModeGlideSurfaceRef = new();
        public readonly AiTabStop[] ModeBtnRefs = [new(), new(), new()];
        public readonly Ref<Element> LengthWrapRef = new();
        public readonly Ref<Element> LengthSurfaceRef = new();
        public readonly Ref<Element> BodyBoxRef = new();
        public readonly Ref<Element> BodySurfaceRef = new();
        public readonly Ref<Element> SourceParagraphRef = new();
        public readonly Ref<Element> AlertWrapRef = new();
        public readonly Ref<Element> AlertTextSurfaceRef = new();
        public readonly Ref<Element> StatusSurfaceRef = new();
        public readonly Ref<Element> ReductionSurfaceRef = new();
        public readonly Ref<Element> StopBtnRef = new();
        public readonly Ref<Element> RegenBtnRef = new();
        public readonly Ref<Element> CopyBtnRef = new();
        public readonly Ref<Element> CopySurfaceRef = new();
        public readonly Ref<Element> AnnouncerRef = new();
        public readonly Ref<Element>[] JumpBtnRefs = [new(), new(), new(), new(), new(), new(), new()];

        public readonly TldrToggleModeGlideEngine ModeGlide = new();
        public readonly TldrToggleLengthEngine LengthEngine = new();
        public readonly TldrToggleBodyEngine BodyEngine = new();
        public readonly TldrToggleStatusEngine StatusEngine = new();
        public readonly TldrToggleReductionEngine ReductionEngine = new();
        public readonly TldrToggleCopyEngine CopyEngine = new();
        public readonly TldrToggleAlertTextEngine AlertTextEngine = new();

        public readonly Dictionary<(TldrMode Mode, int Length), TldrToggleResult> Cache = [];
        public readonly StringBuilder StreamSummary = new();
        public readonly List<(string? SourceId, StringBuilder Text)> StreamPoints = [];
        public readonly List<TldrStreamEvent> DrainBuffer = new(16);

        public readonly Action OnFrameTickAction;
        public readonly Action<DrawingSurfacePaintContext> PaintLength;
        public readonly Action<DrawingSurfacePaintContext> PaintBody;
        public readonly Action<DrawingSurfacePaintContext> PaintAlertText;
        public readonly Action<DrawingSurfacePaintContext> PaintStatus;
        public readonly Action<DrawingSurfacePaintContext> PaintReduction;
        public readonly Action<DrawingSurfacePaintContext> PaintCopy;

        public Runtime(TldrToggle owner)
        {
            OnFrameTickAction = owner.OnFrameTick;
            PaintLength = ctx => LengthEngine.Paint(ctx.DrawingContext, new Rect(0f, 0f, ctx.ContentBox.Width, ctx.ContentBox.Height), ArcThemeManager.PeekTokens(), owner.Root?.TextEngine);
            PaintBody = ctx =>
            {
                var tokens = ArcThemeManager.PeekTokens();
                BodyEngine.Paint(ctx.DrawingContext, new Rect(0f, 0f, ctx.ContentBox.Width, ctx.ContentBox.Height), tokens, owner.Root?.TextEngine, owner.EffectiveMotionLevel);
                if (BodyEngine.RowBoundsDirty)
                {
                    BodyEngine.RowBoundsDirty = false;
                    owner.SyncJumpButtons();
                }
            };
            PaintAlertText = ctx => AlertTextEngine.Paint(ctx.DrawingContext, new Rect(0f, 0f, ctx.ContentBox.Width, ctx.ContentBox.Height), ArcThemeManager.PeekTokens(), owner.Root?.TextEngine);
            PaintStatus = ctx => StatusEngine.Paint(ctx.DrawingContext, new Rect(0f, 0f, ctx.ContentBox.Width, ctx.ContentBox.Height), ArcThemeManager.PeekTokens(), owner.Root?.TextEngine, owner.EffectiveMotionLevel);
            PaintReduction = ctx => ReductionEngine.Paint(ctx.DrawingContext, new Rect(0f, 0f, ctx.ContentBox.Width, ctx.ContentBox.Height), ArcThemeManager.PeekTokens(), owner.Root?.TextEngine);
            PaintCopy = ctx => CopyEngine.Paint(ctx.DrawingContext, new Rect(0f, 0f, ctx.ContentBox.Width, ctx.ContentBox.Height), ArcThemeManager.PeekTokens(), owner.Root?.TextEngine);
        }
    }

    private Runtime? _rt;
    private Runtime Rt => _rt ??= new Runtime(this);

    // Structural refs (lazily allocated so discarded parent-rebuild carriers allocate zero refs/engines)
    private Ref<Element> _rootRef => Rt.RootRef;
    private Ref<Element> _controlsRef => Rt.ControlsRef;
    private Ref<Element> _modeTrackRef => Rt.ModeTrackRef;
    private Ref<Element> _modeGlideSurfaceRef => Rt.ModeGlideSurfaceRef;
    private AiTabStop[] _modeBtnRefs => Rt.ModeBtnRefs;
    private Ref<Element> _lengthWrapRef => Rt.LengthWrapRef;
    private Ref<Element> _lengthSurfaceRef => Rt.LengthSurfaceRef;
    private Ref<Element> _bodyBoxRef => Rt.BodyBoxRef;
    private Ref<Element> _bodySurfaceRef => Rt.BodySurfaceRef;
    private Ref<Element> _alertWrapRef => Rt.AlertWrapRef;
    private Ref<Element> _alertTextSurfaceRef => Rt.AlertTextSurfaceRef;
    private Ref<Element> _statusSurfaceRef => Rt.StatusSurfaceRef;
    private Ref<Element> _reductionSurfaceRef => Rt.ReductionSurfaceRef;
    private Ref<Element> _stopBtnRef => Rt.StopBtnRef;
    private Ref<Element> _regenBtnRef => Rt.RegenBtnRef;
    private Ref<Element> _copyBtnRef => Rt.CopyBtnRef;
    private Ref<Element> _copySurfaceRef => Rt.CopySurfaceRef;
    private Ref<Element> _announcerRef => Rt.AnnouncerRef;
    private Ref<Element>[] _jumpBtnRefs => Rt.JumpBtnRefs;

    // Retained visual engines
    private TldrToggleModeGlideEngine _modeGlide => Rt.ModeGlide;
    private TldrToggleLengthEngine _lengthEngine => Rt.LengthEngine;
    private TldrToggleBodyEngine _bodyEngine => Rt.BodyEngine;
    private TldrToggleStatusEngine _statusEngine => Rt.StatusEngine;
    private TldrToggleReductionEngine _reductionEngine => Rt.ReductionEngine;
    private TldrToggleCopyEngine _copyEngine => Rt.CopyEngine;
    private TldrToggleAlertTextEngine _alertTextEngine => Rt.AlertTextEngine;

    // Runtime state (no State<T> fields -> strictly 0 per-frame DOM rebuilds)
    private Dictionary<(TldrMode Mode, int Length), TldrToggleResult> _cache => Rt.Cache;
    private StringBuilder _streamSummary => Rt.StreamSummary;
    private List<(string? SourceId, StringBuilder Text)> _streamPoints => Rt.StreamPoints;
    private List<TldrStreamEvent> _drainBuffer => Rt.DrainBuffer;

    private TldrMode _mode = TldrMode.Full;
    private int _length = TldrToggleToken.DefaultLength;
    private TldrTogglePhase _phase = TldrTogglePhase.Idle;
    private (TldrMode Mode, int Length)? _shownKey;
    private TldrToggleRun? _activeRun;
    private int _runId;
    private bool _touched;
    private bool _autoPlayed;
    private double _autoPlayElapsed;
    private bool _autoPlayPending;
    private sealed partial class FailureMessage : Component
    {
        public required State<(string Title, string Message)> Error { get; init; }

        protected override Node Build()
        {
            var (title, message) = Error.Value;
            return new Div
            {
                Class = "flex min-w-0 flex-1 flex-col gap-1",
                Children =
                [
                    new UIText(title) { Class = "text-[13px] font-medium leading-[19px] text-foreground" },
                    new UIText(message) { Class = "text-xs leading-[18px] text-secondary" },
                ],
            };
        }
    }

    private sealed partial class JumpCaption : Component
    {
        public required State<int> Number { get; init; }

        protected override Node Build() => new UIText(FormattableString.Invariant($"¶{Number.Value}"));
    }

    // A ranked point can refer to any paragraph. Its visual label and keyboard hint use the same source.
    private readonly State<int>[] _jumpNumbers = [new(1), new(2), new(3), new(4), new(5), new(6), new(7)];

    private void SetJumpNumber(int slot, int paragraph)
    {
        if (slot < _jumpNumbers.Length && paragraph > 0 && _jumpNumbers[slot].Peek() != paragraph)
            _jumpNumbers[slot].Value = paragraph;
    }

    private bool Blog => PlayingSimulation?.Blog == true;
    private readonly Ref<Element> _blogFooter = new();
    private readonly Ref<Element> _blogTitle = new();
    private readonly Ref<Element> _blogRetry = new();
    private readonly State<(string Title, string Message)> _blogError = new(("", ""));
    private bool _isNarrow;
    private bool _isCompact;
    private double? _containerWidthOverride;
    private float _lastMeasuredBodyWidth;
    private string? _sourceParagraphId;
    private bool _focusSource;
    private bool _draggingLength;

    private UIRoot? _layoutRoot;
    private IDisposable? _frameTimer;
    private DemoViewport? _viewport;
    private Action<ArcThemeState>? _onThemeChanged;
    private TimeSpan _lastTick;
    private bool _hasLastTick;

    // ---- Public API (100% backward compatible + 1:1 TKCode.Arc parity) ----

    /// <summary>The article to show and summarize; null plays <see cref="Simulation"/> or the default editorial article.</summary>
    public TldrArticle? Article { get; set; }

    /// <summary>
    /// Produces summaries and key points as an async stream of <see cref="TldrStreamEvent"/>s.
    /// Null simulates them locally via <see cref="TldrStreams"/> or <see cref="Simulation"/>.
    /// </summary>
    public TldrSummarizer? Summarizer { get; set; }

    /// <summary>Model credit shown in the footer; null uses the simulation's model.</summary>
    public TldrModel? Model { get; set; }

    /// <summary>Initial display mode (defaults to <see cref="TldrMode.Full"/>).</summary>
    public TldrMode Mode { get; set; } = TldrMode.Full;

    /// <summary>Initial summary length 1–5 (defaults to 2: ~60 words / 4 points).</summary>
    public int Length { get; set; } = TldrToggleToken.DefaultLength;

    /// <summary>
    /// Opens the summary automatically after 1 second unless the reader interacts first.
    /// Null defaults to false for explicit articles and true when a <see cref="Simulation"/> is explicitly supplied.
    /// </summary>
    public bool? AutoPlay { get; set; }

    /// <summary>Pre-authored editorial simulation played when <see cref="Article"/> is null.</summary>
    public TldrToggleSimulation? Simulation { get; set; }

    /// <summary>Marks announcements and errors as simulated; null infers from simulation/summarizer presence.</summary>
    public bool? IsSimulated { get; set; }

    /// <summary>All strings and format functions shown or announced by the card.</summary>
    private TldrToggleLabels? _labelsOverride;
    [System.Diagnostics.CodeAnalysis.AllowNull]
    public TldrToggleLabels Labels
    {
        get => _labelsOverride ?? TldrToggleLabels.FromLocalization(ArcLocalization.ResolveManager(this));
        set { _labelsOverride = value; }
    }

    /// <summary>Whether to show the word &amp; reading-time reduction pill when summarized.</summary>
    public bool ShowReductionPill { get; set; } = true;

    /// <summary>Whether to show the Copy → Check button in the footer.</summary>
    public bool ShowCopyButton { get; set; } = true;

    /// <summary>Optional motion level override for isolated demos and tests.</summary>
    public ArcMotionLevel? MotionLevelOverride { get; set; }

    /// <summary>Raised when the reading mode changes.</summary>
    public Action<TldrMode>? OnModeChanged { get; set; }

    /// <summary>Raised when the summary length (1–5) changes.</summary>
    public Action<int>? OnLengthChanged { get; set; }

    /// <summary>Raised when a key point's <c>¶</c> jump link navigates back to a source paragraph.</summary>
    public Action<string>? OnJumpToParagraph { get; set; }

    /// <summary>Raised when a summary or key-points run finishes and is cached.</summary>
    public Action<TldrCompletedEvent>? OnCompleted { get; set; }

    /// <summary>Raised when the Copy button is activated with the copied text.</summary>
    public Action<string>? OnCopy { get; set; }

    /// <summary>Invoked once when mounted, exposing the live component instance.</summary>
    public Action<TldrToggle>? OnReady { get; set; }

    /// <summary>Additional CSS utility classes on the root card.</summary>
    public string? Class { get; set; }

    /// <summary>Unmatched attributes forwarded onto the root card.</summary>
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    // ---- Internal inspection & test hooks ----

    internal int BuildCount { get; private set; }
    internal bool HasActiveLoop => _frameTimer is not null;
    internal TldrMode CurrentMode => _mode;
    internal int CurrentLength => _length;
    internal TldrTogglePhase Phase => _phase;
    internal bool IsRunning => _phase is TldrTogglePhase.Thinking or TldrTogglePhase.Writing;
    internal int RequestCount { get; private set; }
    internal int CachedCount => _cache.Count;
    internal string SummaryText => _bodyEngine.SummaryText;
    internal IReadOnlyList<TldrToggleBodyEngine.PointEntry> PointRows => _bodyEngine.Points;
    internal string? HighlightedParagraphId => _bodyEngine.HighlightedParagraphId;
    internal double HighlightOpacity => _bodyEngine.HighlightOpacity;
    internal double BodyDisplayedHeight => _bodyEngine.DisplayedHeight;
    internal double BodyNaturalHeight => _bodyEngine.NaturalHeight;
    internal string StatusText => _statusEngine.Text;
    internal string ReductionText => _reductionEngine.Text;
    internal double ReductionOpacity => _reductionEngine.Opacity;
    internal bool IsCopied => _copyEngine.IsCopied;
    internal double CopyMorphProgress => _copyEngine.MorphProgress;
    internal bool IsTouched => _touched;
    internal bool IsNarrow => _isNarrow;
    internal bool IsCompact => _isCompact;
    internal string? LastAnnouncement { get; private set; }
    internal bool ForceNextFail { get; set; }
    internal TldrToggleModeGlideEngine ModeGlideEngine => _modeGlide;
    internal TldrToggleBodyEngine BodyEngine => _bodyEngine;
    internal TldrToggleStatusEngine StatusEngine => _statusEngine;
    internal TldrToggleCopyEngine CopyEngine => _copyEngine;

    internal double? ContainerWidthOverride
    {
        get => _containerWidthOverride;
        set
        {
            _containerWidthOverride = value;
            if (IsMounted)
            {
                UpdateResponsiveBreakpoints(value ?? MeasureRootWidth());
            }
        }
    }

    internal TldrToggleSimulation? PlayingSimulation =>
        Article is null ? (Simulation ?? s_defaultSimulation) : null;

    internal TldrArticle DisplayedArticle =>
        Article ?? PlayingSimulation?.Article ?? s_emptyArticle;

    internal TldrModel DisplayedModel =>
        Model ?? PlayingSimulation?.Model ?? s_noModel;

    internal bool EffectiveAutoPlay =>
        AutoPlay ?? (Article is null && Simulation is not null);

    internal bool EffectiveSimulated =>
        IsSimulated ?? (PlayingSimulation is not null || Summarizer is null);

    internal string ReadingTimeText
    {
        get
        {
            var article = DisplayedArticle;
            if (!string.IsNullOrWhiteSpace(article.ReadingTime))
            {
                return article.ReadingTime!;
            }
            int words = TldrStreams.ArticleWordCount(article);
            int mins = Math.Max(1, (int)Math.Ceiling(words / (double)TldrToggleToken.WordsPerMinute));
            return EffectiveLabels.ReadingTime(mins);
        }
    }

    internal string CurrentText
    {
        get
        {
            if (_shownKey is { } key && _cache.TryGetValue(key, out var cached))
            {
                if (cached.Points is { } pts)
                {
                    var sb = new StringBuilder();
                    for (int i = 0; i < pts.Count; i++)
                    {
                        if (i > 0) sb.Append('\n');
                        sb.Append("• ").Append(pts[i].Text);
                    }
                    return sb.ToString();
                }
                return cached.Text;
            }
            if (_mode == TldrMode.KeyPoints)
            {
                var sb = new StringBuilder();
                for (int i = 0; i < _streamPoints.Count; i++)
                {
                    if (i > 0) sb.Append('\n');
                    sb.Append("• ").Append(_streamPoints[i].Text.ToString().Trim());
                }
                return sb.ToString();
            }
            return _streamSummary.ToString().Trim();
        }
    }

    private TldrToggleLabels EffectiveLabels =>
        _labelsOverride ?? TldrToggleLabels.ResolveCached(ArcLocalization.ResolveManager(this));

    private ArcMotionLevel EffectiveMotionLevel =>
        MotionLevelOverride ?? ArcThemeManager.Peek().MotionLevel;

    // ---- Lifecycle ----

    protected override void OnMount()
    {
        _mode = Mode;
        _length = Math.Clamp(Length, TldrToggleToken.MinLength, TldrToggleToken.MaxLength);
        _copyEngine.SetLabels(EffectiveLabels.Copy, EffectiveLabels.Copied);
        _bodyEngine.Blog = _lengthEngine.Blog = _statusEngine.Blog = Blog;
        _bodyEngine.SetArticle(DisplayedArticle.Paragraphs);

        if (Root is { } root)
        {
            _layoutRoot = root;
            root.LayoutCompleted += OnLayoutCompleted;
        }

        _onThemeChanged = _ =>
        {
            if (!IsMounted) return;
            MarkAllSurfacesDirty();
        };
        ArcThemeManager.Changed += _onThemeChanged;

        UpdateResponsiveBreakpoints(_containerWidthOverride ?? MeasureRootWidth());
        SyncModeButtons(animateGlide: false);
        SyncLengthSlider(animate: false);
        SyncViewForCurrentModeAndLength(animate: false);

        if (EffectiveAutoPlay && _mode == TldrMode.Full && DisplayedArticle.Paragraphs.Count > 0)
        {
            _autoPlayPending = true;
            _autoPlayElapsed = 0.0;
            EnsureLoop();
        }

        OnReady?.Invoke(this);
    }

    protected override void OnUnmount()
    {
        CancelActiveRun();
        StopLoop();
        if (_layoutRoot is not null)
        {
            _layoutRoot.LayoutCompleted -= OnLayoutCompleted;
            _layoutRoot = null;
        }
        if (_onThemeChanged is not null)
        {
            ArcThemeManager.Changed -= _onThemeChanged;
            _onThemeChanged = null;
        }
    }

    private void OnLayoutCompleted(UIRoot root)
    {
        if (!IsMounted) return;
        UpdateModeGlideTarget(animate: _modeGlide.IsAnimating, EffectiveMotionLevel);
    }

    // ---- Public interactive methods ----

    /// <summary>Switches the card to <paramref name="mode"/> and notifies <see cref="OnModeChanged"/>.</summary>
    public void SetMode(TldrMode mode) => SwitchMode(mode, userInitiated: true);

    /// <summary>Sets summary length (1–5) and notifies <see cref="OnLengthChanged"/>.</summary>
    public void SetLength(int length) => ChangeLength(length, userInitiated: true);

    /// <summary>Discards the cached result for the current mode and length and streams a fresh one.</summary>
    public void Regenerate()
    {
        _touched = true;
        _autoPlayPending = false;
        if (_mode == TldrMode.Full || DisplayedArticle.Paragraphs.Count == 0) return;
        _cache.Remove((_mode, _length));
        _shownKey = null;
        StartRun((_mode, _length));
    }

    /// <summary>Stops an active stream and keeps whatever text has arrived (Escape does the same).</summary>
    public void Stop()
    {
        _touched = true;
        _autoPlayPending = false;
        if (!IsRunning) return;

        bool stoppedBeforeText = _phase == TldrTogglePhase.Thinking;
        CancelActiveRun();
        SetPhase(TldrTogglePhase.Stopped);
        if (stoppedBeforeText)
        {
            _bodyEngine.ShowNote(EffectiveLabels.StoppedEarly, EffectiveMotionLevel);
            SyncBodyHeight();
        }
        else if (_mode == TldrMode.KeyPoints)
        {
            _bodyEngine.FinishKeyPoints(EffectiveMotionLevel);
            SyncJumpButtons();
        }
        UpdateFooter(animate: true);
        Announce(EffectiveLabels.Stopped);
        EnsureLoop();
    }

    /// <summary>
    /// Switches to <see cref="TldrMode.Full"/>, highlights paragraph <paramref name="paragraphId"/>,
    /// and notifies <see cref="OnJumpToParagraph"/> and <see cref="OnModeChanged"/>.
    /// </summary>
    public void JumpTo(string paragraphId)
    {
        if (string.IsNullOrEmpty(paragraphId)) return;
        var paragraphs = DisplayedArticle.Paragraphs;
        if (TldrToggleBodyEngine.FindParagraphNumber(paragraphs, paragraphId) <= 0) return;

        _touched = true;
        _autoPlayPending = false;
        OnJumpToParagraph?.Invoke(paragraphId);
        SwitchMode(TldrMode.Full, userInitiated: true);
        _bodyEngine.TriggerHighlight(paragraphId, EffectiveMotionLevel);
        _sourceParagraphId = paragraphId;
        _focusSource = true;
        PositionSourceParagraph();
        InvalidateSurface(_bodySurfaceRef);
        EnsureLoop();
    }

    /// <summary>Copies the current summary or key-points checklist and triggers the Copy → Check morph.</summary>
    public void CopyCurrent()
    {
        _touched = true;
        string text = CurrentText;
        if (string.IsNullOrEmpty(text)) return;

        if (Root?.Input.Clipboard is { } clipboard) _ = clipboard.SetTextAsync(text);
        OnCopy?.Invoke(text);
        _copyEngine.TriggerCopied(EffectiveMotionLevel);
        InvalidateSurface(_copySurfaceRef);
        EnsureLoop();
    }

    /// <summary>Triggers autoplay immediately (opens Summary unless already touched or not in Full mode).</summary>
    public void PlayNow()
    {
        if (_autoPlayed || _touched || !EffectiveAutoPlay || _mode != TldrMode.Full || DisplayedArticle.Paragraphs.Count == 0)
        {
            _autoPlayPending = false;
            return;
        }
        _autoPlayed = true;
        _autoPlayPending = false;
        SwitchMode(TldrMode.Summary, userInitiated: false);
    }

    // ---- Declarative one-time Build (BuildCount == 1 strictly) ----

    protected override Node Build()
    {
        BuildCount++;
        _ = _labelsOverride is null ? TldrToggleLabels.ResolveCached(ArcLocalization.ResolveManager(this)) : null;
        var article = DisplayedArticle;
        var labels = EffectiveLabels;
        var model = DisplayedModel;

        // 1. Header: source mark/monogram + meta line + headline + author row
        var headerChildren = new List<Node>(3);

        var metaParts = new List<string>(3);
        if (!string.IsNullOrWhiteSpace(article.SourceName)) metaParts.Add(article.SourceName!);
        if (!string.IsNullOrWhiteSpace(article.Date)) metaParts.Add(article.Date!);
        if (article.Paragraphs.Count > 0) metaParts.Add(ReadingTimeText);
        string metaLine = string.Join(" · ", metaParts);

        if (metaLine.Length > 0)
        {
            var sourceRowChildren = new List<Node>(2);
            if (article.SourceMark is not null)
            {
                sourceRowChildren.Add(ArcSpecialAiParts.Glyph(article.SourceMark, "size-3.5 shrink-0 text-secondary"));
            }
            else if (!string.IsNullOrWhiteSpace(article.SourceName))
            {
                string mono = article.SourceName!.Trim()[..1].ToUpperInvariant();
                sourceRowChildren.Add(new Div
                {
                    Class = "inline-flex size-5 shrink-0 items-center justify-center rounded-[6px] bg-accent/12 text-[11px] font-semibold text-accent",
                    Children = [new UIText(mono)],
                });
            }
            sourceRowChildren.Add(new UIText(metaLine) { Class = "text-[13px] leading-[18px] text-muted" });
            headerChildren.Add(new Div
            {
                Class = "flex items-center gap-2",
                Children = [.. sourceRowChildren],
            });
        }

        if (!string.IsNullOrWhiteSpace(article.Title))
        {
            var titleNode = new UIText(article.Title)
            {
                Class = "text-[20px] font-semibold leading-[28px] tracking-[-0.01em] text-foreground",
            };
            titleNode.Attributes["role"] = "heading";
            titleNode.Attributes["aria-level"] = "2";
            headerChildren.Add(titleNode);
        }

        if (!string.IsNullOrWhiteSpace(article.AuthorName))
        {
            string initials = ExtractInitials(article.AuthorName!);
            headerChildren.Add(new Div
            {
                Class = "flex items-center gap-2",
                Children =
                [
                    new Div
                    {
                        Class = "inline-flex size-6 shrink-0 items-center justify-center rounded-full border border-border-subtle bg-surface-muted text-[10px] font-semibold text-secondary",
                        Children = [new UIText(initials)],
                    },
                    new UIText(article.AuthorName!) { Class = "text-[13px] font-medium text-secondary" },
                ],
            });
        }

        var header = new Div
        {
            Class = "flex flex-col gap-[10px]",
            Children = [.. headerChildren],
        };
        if (Blog)
        {
            header.Class = "flex flex-col gap-2";
            header.Children =
            [
                new Div
                {
                    Class = "flex h-4 items-center gap-2 text-xs text-secondary",
                    Children = [ArcSpecialAiParts.Glyph(AiMarks.LinearMono, "size-3.5 text-foreground"), new UIText(article.SourceName ?? "")],
                },
                new UIText(article.Title) { Ref = _blogTitle, Class = "arc-ai-display text-[17px] leading-[19px] font-medium tracking-[-0.015em] text-foreground" },
                new Div
                {
                    Class = "mt-1 flex min-h-5 items-center gap-2 text-xs text-secondary",
                    Children =
                    [
                        AiAvatar.Iris.Surface("size-5"),
                        new UIText(article.AuthorName ?? ""),
                        new UIText($"·  {article.Date} · {ReadingTimeText}") { Class = "text-muted" },
                    ],
                },
            ];
        }
        header.Attributes["data-slot"] = "arc-tldr-toggle-header";

        // 2. Controls row: Gliding Full / Summary / Key points switcher + Length slider
        var modeGlideSurface = new DrawingSurface(ctx =>
        {
            if (!_modeGlide.HasTarget)
            {
                UpdateModeGlideTarget(animate: false, EffectiveMotionLevel);
            }
            _modeGlide.Paint(
                ctx.DrawingContext,
                new Rect(0f, 0f, ctx.ContentBox.Width, ctx.ContentBox.Height),
                ArcThemeManager.PeekTokens());
        })
        {
            Ref = _modeGlideSurfaceRef,
            Class = "pointer-events-none absolute inset-0",
            Role = Role.Image,
            AriaLabel = "",
        };

        var modeButtons = new Div
        {
            Class = "relative z-10 inline-flex items-center",
        };
        modeButtons.Attributes["data-slot"] = "arc-tldr-toggle-modes";
        modeButtons.Attributes["role"] = "tablist";
        modeButtons.Attributes["aria-label"] = labels.ModeGroup;

        for (int i = 0; i < s_modes.Length; i++)
        {
            int idx = i;
            var modeVal = s_modes[i];
            string label = modeVal switch
            {
                TldrMode.Full => labels.Full,
                TldrMode.Summary => labels.Summary,
                _ => labels.KeyPoints,
            };
            modeButtons.Children.Add(_modeBtnRefs[idx].Render($"mode-{idx}", modeVal == _mode, active =>
            {
                var btn = new UIButton
                {
                    Class = "relative inline-flex h-[28px] items-center justify-center rounded-[8px] px-3 text-[13px] font-medium cursor-pointer select-none whitespace-nowrap outline-none",
                    OnClick = _ =>
                    {
                        _touched = true;
                        _autoPlayPending = false;
                        SwitchMode(modeVal, userInitiated: true);
                    },
                    OnKeyDown = e => OnModeKeyDown(e, idx),
                    Children = [new UIText(label)],
                };
                btn.Attributes["type"] = "button";
                if (Blog) btn.Class = "relative inline-flex h-8 items-center justify-center rounded-[8px] px-3 text-[13px] font-medium cursor-pointer select-none whitespace-nowrap outline-none";
                btn.Attributes["role"] = "tab";
                btn.Attributes["aria-pressed"] = active ? "true" : "false";
                btn.Attributes["aria-selected"] = active ? "true" : "false";
                return btn;
            }));
        }

        var modeTrack = new Div
        {
            Ref = _modeTrackRef,
            Class = "relative inline-flex shrink-0 items-center rounded-[11px] border border-border-subtle bg-surface-muted/75 p-[3px]",
            Children = [modeGlideSurface, modeButtons],
        };

        var lengthSurface = new DrawingSurface(Rt.PaintLength)
        {
            Ref = _lengthSurfaceRef,
            Class = Blog ? "h-[58px] w-full cursor-pointer select-none" : "h-[36px] w-full cursor-pointer select-none",
            Role = Role.Slider,
            AriaLabel = labels.Length,
            OnPointerDown = e => OnLengthPointer(e, isDown: true),
            OnPointerMove = e => { if (_draggingLength) OnLengthPointer(e, isDown: false); },
            OnPointerUp = _ => _draggingLength = false,
            OnKeyDown = OnLengthKeyDown,
        };
        lengthSurface.TabIndex = 0;
        lengthSurface.Attributes["aria-valuemin"] = TldrToggleToken.MinLength.ToString(CultureInfo.InvariantCulture);
        lengthSurface.Attributes["aria-valuemax"] = TldrToggleToken.MaxLength.ToString(CultureInfo.InvariantCulture);
        lengthSurface.Attributes["aria-valuenow"] = _length.ToString(CultureInfo.InvariantCulture);

        var lengthWrap = new Div
        {
            Ref = _lengthWrapRef,
            Class = "flex w-full max-w-[240px] min-w-[160px] flex-1 items-center",
            Children = [lengthSurface],
        };
        lengthWrap.Attributes["data-slot"] = "arc-tldr-toggle-length";

        var controlsRow = new Div
        {
            Ref = _controlsRef,
            Class = Blog ? "flex flex-wrap items-center justify-between gap-3 py-5 -mx-6 px-6 border-b border-border-subtle"
                : "mt-[18px] flex flex-wrap items-center justify-between gap-[12px] border-y border-border-subtle py-[10px]",
            Children = [modeTrack, lengthWrap],
        };

        // 3. Body box: spring-interpolated height container + retained DrawingSurface + pre-allocated jump buttons + error alert
        var bodySurface = new DrawingSurface(Rt.PaintBody)
        {
            Ref = _bodySurfaceRef,
            Class = "h-full w-full",
            Role = Role.Image,
            AriaLabel = article.Title,
            OnContentBoxChanged = (box, _) =>
            {
                if (box.Width > 1f && MathF.Abs(box.Width - _lastMeasuredBodyWidth) > 1f)
                {
                    _lastMeasuredBodyWidth = box.Width;
                    UpdateResponsiveBreakpoints(_containerWidthOverride ?? MeasureRootWidth());
                    SyncBodyHeight(box.Width);
                }
            },
        };

        // The article is painted on one surface. A single focus target follows
        // the linked paragraph when the user returns from Key points.
        var source = new Div
        {
            Ref = Rt.SourceParagraphRef,
            Class = "absolute left-0 right-0 pointer-events-none rounded-[6px] focus-visible:ring-2 focus-visible:ring-focus-ring",
            TabIndex = -1,
            Style = "display:none",
        };
        source.Attributes["data-slot"] = "arc-tldr-toggle-source";
        var bodyBoxChildren = new List<Node>(MaxJumpButtons + 3) { bodySurface, source };

        // Pre-allocate up to 7 interactive jump buttons (positioned imperatively with 0 DOM rebuilds)
        for (int i = 0; i < MaxJumpButtons; i++)
        {
            int slotIndex = i;
            var jumpBtn = new UIButton
            {
                Key = $"jump-{slotIndex}",
                Ref = _jumpBtnRefs[slotIndex],
                Class = "absolute right-0 inline-flex h-[24px] min-w-[28px] items-center justify-center rounded-[6px] border border-border-subtle bg-surface px-1.5 text-[11px] font-medium text-muted hover:border-accent/40 hover:text-accent cursor-pointer",
                Style = "display: none; top: 0px;",
                OnClick = _ => OnJumpButtonClick(slotIndex),
                Children = [new JumpCaption { Number = _jumpNumbers[slotIndex] }],
            };
            if (Blog) jumpBtn.Class = "absolute right-0 inline-flex h-6 min-w-[28px] items-center justify-center rounded-[6px] px-1 text-[13px] font-medium text-secondary hover:bg-surface-muted cursor-pointer";
            jumpBtn.Attributes["type"] = "button";
            jumpBtn.Attributes["data-slot"] = "arc-tldr-toggle-jump";
            bodyBoxChildren.Add(jumpBtn);
        }

        // Failure alert overlay (shown imperatively when Phase == Failed)
        var alertMsgSurface = new DrawingSurface(Rt.PaintAlertText)
        {
            Ref = _alertTextSurfaceRef,
            Class = "min-h-[20px] flex-1",
            Role = Role.Image,
            AriaLabel = "",
        };

        var retryBtn = new UIButton
        {
            Class = "inline-flex h-[30px] shrink-0 items-center justify-center rounded-[8px] border border-border bg-surface px-3 text-[12px] font-medium text-foreground hover:bg-surface-muted cursor-pointer",
            OnClick = _ => Regenerate(),
            Children = [new UIText(labels.TryAgain)],
        };
        retryBtn.Attributes["type"] = "button";
        retryBtn.Attributes["data-slot"] = "arc-tldr-toggle-retry";

        var alertWrap = new Div
        {
            Ref = _alertWrapRef,
            Class = "flex w-full items-center gap-[10px] rounded-[12px] border border-danger/30 bg-danger/8 px-[14px] py-[12px]",
            Style = "display: none;",
            Children =
            [
                ArcSpecialAiParts.Glyph(ArcIcons.CircleAlert, "size-4 shrink-0 text-danger"),
                alertMsgSurface,
                retryBtn,
            ],
        };
        if (Blog)
        {
            retryBtn.Ref = _blogRetry;
            retryBtn.Class = "inline-flex h-8 shrink-0 items-center justify-center gap-2 rounded-[12px] bg-foreground px-3 text-[13px] text-background hover:opacity-90 cursor-pointer";
            retryBtn.Style = "display:none";
            retryBtn.Children = [ArcSpecialAiParts.Glyph(AiMarks.Regenerate, "size-4"), new UIText(labels.TryAgain)];
            alertWrap.Class = "flex w-full items-start gap-3";
            alertWrap.Children =
            [
                ArcSpecialAiParts.Glyph(ArcIcons.CircleAlert, "mt-0.5 size-4 shrink-0 text-danger"),
                new FailureMessage { Error = _blogError },
            ];
        }
        alertWrap.Attributes["role"] = "alert";
        alertWrap.Attributes["data-slot"] = "arc-tldr-toggle-alert";
        bodyBoxChildren.Add(alertWrap);

        var bodyBox = new Div
        {
            Ref = _bodyBoxRef,
            Class = Blog ? "relative mt-5 mb-4 w-full overflow-hidden" : "relative my-[18px] w-full overflow-hidden",
            Children = [.. bodyBoxChildren],
        };
        bodyBox.Attributes["data-slot"] = "arc-tldr-toggle-body";

        // 4. Footer: status surface + reduction pill + model credit + actions (Stop / Regenerate / Copy)
        var statusSurface = new DrawingSurface(Rt.PaintStatus)
        {
            Ref = _statusSurfaceRef,
            Class = Blog ? "h-4 shrink-0" : "h-[24px] w-[124px] shrink-0",
            Style = Blog ? "width:70px" : null,
            Role = Role.Image,
            AriaLabel = labels.FullArticle,
        };

        var reductionSurface = new DrawingSurface(Rt.PaintReduction)
        {
            Ref = _reductionSurfaceRef,
            Class = "h-[24px] w-[148px] shrink-0",
            Style = ShowReductionPill ? null : "display: none;",
            Role = Role.Image,
            AriaLabel = "",
        };

        var footerLeftChildren = new List<Node>(3) { statusSurface, reductionSurface };
        if (!string.IsNullOrWhiteSpace(model.Name))
        {
            footerLeftChildren.Add(new Div
            {
                Class = "hidden sm:inline-flex items-center gap-1.5 text-[12px] text-muted",
                Children =
                [
                    ArcSpecialAiParts.Glyph(model.Mark ?? ArcIcons.Sparkles, "size-3.5 shrink-0 text-accent/80"),
                    new UIText(model.Name),
                ],
            });
        }

        var stopBtn = new UIButton
        {
            Ref = _stopBtnRef,
            Class = "inline-flex h-[32px] items-center gap-1.5 rounded-[8px] border border-border-subtle bg-surface px-2.5 text-[13px] font-medium text-secondary hover:bg-surface-muted hover:text-foreground cursor-pointer",
            Style = "display: none;",
            OnClick = _ => Stop(),
            Children =
            [
                ArcSpecialAiParts.Glyph(ArcIcons.Square, "size-3 shrink-0"),
                new UIText(labels.Stop),
            ],
        };
        stopBtn.Attributes["type"] = "button";
        stopBtn.Attributes["data-slot"] = "arc-tldr-toggle-stop";

        var regenBtn = new UIButton
        {
            Ref = _regenBtnRef,
            Class = "inline-flex size-[32px] items-center justify-center rounded-[8px] border border-border-subtle bg-surface text-secondary hover:bg-surface-muted hover:text-foreground cursor-pointer",
            Style = "display: none;",
            OnClick = _ => Regenerate(),
            Children = [ArcSpecialAiParts.Glyph(ArcIcons.RefreshCw, "size-4")],
        };
        regenBtn.Attributes["type"] = "button";
        regenBtn.Attributes["aria-label"] = labels.Regenerate;
        regenBtn.Attributes["title"] = labels.Regenerate;
        regenBtn.Attributes["data-slot"] = "arc-tldr-toggle-regenerate";

        var copySurface = new DrawingSurface(Rt.PaintCopy)
        {
            Ref = _copySurfaceRef,
            Class = "h-[20px] w-[66px]",
            Role = Role.Image,
            AriaLabel = labels.Copy,
        };

        var copyBtn = new UIButton
        {
            Ref = _copyBtnRef,
            Class = "inline-flex h-[32px] items-center justify-center rounded-[8px] border border-border-subtle bg-surface px-2.5 hover:bg-surface-muted cursor-pointer",
            Style = "display: none;",
            OnClick = _ => CopyCurrent(),
            Children = [copySurface],
        };
        copyBtn.Attributes["type"] = "button";
        copyBtn.Attributes["aria-label"] = labels.Copy;
        copyBtn.Attributes["data-slot"] = "arc-tldr-toggle-copy";

        var footer = new Div
        {
            Class = "flex min-h-[40px] flex-wrap items-center justify-between gap-2 border-t border-border-subtle pt-[10px]",
            Children =
            [
                new Div
                {
                    Class = "flex flex-wrap items-center gap-2 min-w-0",
                    Children = [.. footerLeftChildren],
                },
                new Div
                {
                    Class = "flex items-center gap-1.5 shrink-0",
                    Children = [stopBtn, regenBtn, copyBtn],
                },
            ],
        };
        if (Blog)
        {
            footer.Ref = _blogFooter;
            footer.Class = "flex min-h-8 flex-wrap items-center justify-between gap-3";
            stopBtn.Class = "inline-flex h-8 items-center gap-2 rounded-[10px] px-1 text-xs text-secondary hover:bg-surface-muted cursor-pointer";
            stopBtn.Children = [new Div { Class = "size-2.5 rounded-[2px] bg-secondary" }, new UIText(labels.Stop)];
            copySurface.Class = "h-5 w-4";
            copyBtn.Class = regenBtn.Class = "inline-flex size-8 items-center justify-center rounded-[10px] text-secondary hover:bg-surface-muted cursor-pointer";
            regenBtn.Children = [ArcSpecialAiParts.Glyph(AiMarks.Regenerate, "size-4")];
            footer.Children =
            [
                new Div
                {
                    Class = "flex h-4 shrink-0 items-center gap-1.5 text-xs text-secondary",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex shrink-0 items-center gap-1.5",
                            Children = [ArcSpecialAiParts.Glyph(AiMarks.Claude, "size-3.5"), new UIText(model.Name), new UIText("·")],
                        },
                        statusSurface,
                    ],
                },
                new Div { Class = "ml-auto flex shrink-0 items-center gap-1", Children = [stopBtn, copyBtn, regenBtn, retryBtn] },
            ];
        }
        footer.Attributes["data-slot"] = "arc-tldr-toggle-footer";

        // 5. Accessible live region announcer (zero DOM rebuilds via SetAttributeOverride)
        var announcer = new Div { Ref = _announcerRef, Class = "sr-only" };
        announcer.Attributes["role"] = "status";
        announcer.Attributes["aria-live"] = "polite";

        var root = ArcSpecialAiParts.Style(
            new Div
            {
                Ref = _rootRef,
                OnPointerDown = _ =>
                {
                    _touched = true;
                    _autoPlayPending = false;
                },
                OnKeyDown = e =>
                {
                    _touched = true;
                    _autoPlayPending = false;
                    if (e.Key == "Escape" && IsRunning)
                    {
                        Stop();
                        e.StopPropagation();
                    }
                },
                Children = [header, controlsRow, bodyBox, footer, announcer],
            },
            "arc-tldr-toggle",
            Blog ? "flex w-full max-w-[680px] flex-col rounded-[24px] border border-border bg-surface p-6"
                : "flex w-full max-w-[680px] flex-col rounded-[20px] border border-border bg-surface p-[24px] shadow-resting",
            Class,
            Rest);

        root.Attributes["aria-label"] = article.Title;
        return root;
    }

    // ---- Mode & Length transitions ----

    private void SwitchMode(TldrMode next, bool userInitiated)
    {
        if (_mode == next) return;
        _sourceParagraphId = null;
        _focusSource = false;
        Rt.SourceParagraphRef.Current?.SetStyleOverride("display", "none");
        _mode = next;
        if (next != TldrMode.Full)
        {
            _bodyEngine.ClearHighlight();
        }
        SyncModeButtons(animateGlide: true);
        SyncLengthSlider(animate: true);
        SyncViewForCurrentModeAndLength(animate: true);
        OnModeChanged?.Invoke(next);
    }

    private void ChangeLength(int next, bool userInitiated)
    {
        int clamped = Math.Clamp(next, TldrToggleToken.MinLength, TldrToggleToken.MaxLength);
        if (_length == clamped) return;
        _length = clamped;
        SyncLengthSlider(animate: true);
        if (_mode != TldrMode.Full)
        {
            SyncViewForCurrentModeAndLength(animate: true);
        }
        OnLengthChanged?.Invoke(clamped);
    }

    private void SyncViewForCurrentModeAndLength(bool animate)
    {
        var article = DisplayedArticle;
        var level = EffectiveMotionLevel;

        if (article.Paragraphs.Count == 0)
        {
            CancelActiveRun();
            _shownKey = null;
            SetPhase(TldrTogglePhase.Idle);
            SetAlertVisible(false);
            _bodyEngine.ShowNote(EffectiveLabels.Empty, level);
            SyncBodyHeight();
            SyncJumpButtons();
            UpdateFooter(animate);
            EnsureLoop();
            return;
        }

        if (_mode == TldrMode.Full)
        {
            CancelActiveRun();
            _shownKey = null;
            SetPhase(TldrTogglePhase.Idle);
            SetAlertVisible(false);
            _bodyEngine.ShowFullArticle(animate, level);
            SyncBodyHeight();
            SyncJumpButtons();
            UpdateFooter(animate);
            EnsureLoop();
            return;
        }

        var key = (_mode, _length);
        if (_shownKey == key && (_phase == TldrTogglePhase.Done || IsRunning))
        {
            return;
        }

        if (_cache.TryGetValue(key, out var cached))
        {
            CancelActiveRun();
            ShowCachedResult(key, cached, animate);
            return;
        }

        StartRun(key, animate);
    }

    // ---- Summarization run lifecycle (clock-paced simulation + async TldrSummarizer) ----

    private void CancelActiveRun()
    {
        _runId++;
        if (_activeRun is not null)
        {
            _activeRun.CancelAndDispose();
            _activeRun = null;
        }
    }

    private void StartRun((TldrMode Mode, int Length) key, bool animate = true)
    {
        CancelActiveRun();
        int id = _runId;
        _shownKey = key;
        _streamSummary.Clear();
        _streamPoints.Clear();
        SetAlertVisible(false);
        SetPhase(TldrTogglePhase.Thinking);

        var level = EffectiveMotionLevel;
        _bodyEngine.ShowThinking(EffectiveLabels.Reading, level);
        SyncBodyHeight();
        SyncJumpButtons();
        UpdateFooter(animate);
        Announce(EffectiveLabels.Summarizing(DisplayedModel.Name));
        RequestCount++;

        bool useAsyncSummarizer = PlayingSimulation is null && Summarizer is not null && !ForceNextFail;
        var run = new TldrToggleRun(id, key.Mode, key.Length, isAsyncStream: useAsyncSummarizer);
        _activeRun = run;

        var request = new TldrRequest(key.Mode, key.Length, DisplayedArticle, run.Cancellation.Token);

        if (useAsyncSummarizer)
        {
            var summarizer = Summarizer!;
            _ = PumpAsyncSummarizer(run, summarizer, request);
        }
        else
        {
            var sim = PlayingSimulation;
            bool fail = ForceNextFail || sim?.FailNextRequest == true || sim?.SimulateFailure == true;
            ForceNextFail = false;
            if (sim?.FailNextRequest == true)
            {
                sim.FailNextRequest = false;
                sim.OnFailure?.Invoke();
            }

            double thinkSeconds = sim is not null
                ? sim.ThinkTime.TotalSeconds
                : TldrStreams.DefaultThinkTime.TotalSeconds;

            run.RemainingThink = Math.Max(0.0, thinkSeconds);
            run.SimulatedFail = fail;
            run.SimulatedFailMessage = fail ? (Blog ? "The model did not respond in time." : "The model did not answer in time.") : null;
            if (!fail)
            {
                if (key.Mode == TldrMode.KeyPoints)
                {
                    var pts = sim is not null ? sim.Points(request) : TldrStreams.SimulatedPoints(request);
                    run.SimulatedEvents = TldrStreams.BuildEvents(null, pts);
                }
                else
                {
                    string summary = sim is not null ? sim.Summary(request) : TldrStreams.SimulatedSummary(request);
                    run.SimulatedEvents = TldrStreams.BuildEvents(summary, null);
                }
                run.NextChunkPace = 0.0;
            }
        }

        EnsureLoop();
    }

    private static async Task PumpAsyncSummarizer(TldrToggleRun run, TldrSummarizer summarizer, TldrRequest request)
    {
        try
        {
            var stream = summarizer(request);
            await foreach (var ev in stream.WithCancellation(run.Cancellation.Token).ConfigureAwait(false))
            {
                if (run.Cancellation.IsCancellationRequested) return;
                run.EnqueueAsync(ev);
            }
            if (!run.Cancellation.IsCancellationRequested)
            {
                run.MarkAsyncDone();
            }
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception ex)
        {
            if (!run.Cancellation.IsCancellationRequested)
            {
                run.MarkAsyncFailed(ex.Message);
            }
        }
    }

    private void StepActiveRun(double dt)
    {
        var run = _activeRun;
        if (run is null || run.Id != _runId) return;

        if (run.IsAsyncStream)
        {
            _drainBuffer.Clear();
            run.DrainAsync(_drainBuffer, out bool done, out string? error);
            for (int i = 0; i < _drainBuffer.Count; i++)
            {
                ApplyStreamEvent(run.Mode, _drainBuffer[i]);
            }
            if (error is not null)
            {
                FailRun(error);
                return;
            }
            if (done)
            {
                FinishRun(run.Mode, run.Length);
            }
            return;
        }

        // Deterministic clock-paced simulation
        if (run.RemainingThink > 0.0)
        {
            run.RemainingThink -= dt;
            if (run.RemainingThink > 0.0) return;
        }

        if (run.SimulatedFail)
        {
            FailRun(run.SimulatedFailMessage);
            return;
        }

        var events = run.SimulatedEvents;
        if (events is null || run.SimulatedIndex >= events.Count)
        {
            FinishRun(run.Mode, run.Length);
            return;
        }

        run.SinceLastChunk += dt;
        while (run.SimulatedIndex < events.Count && run.SinceLastChunk >= run.NextChunkPace)
        {
            run.SinceLastChunk -= run.NextChunkPace;
            var ev = events[run.SimulatedIndex++];
            ApplyStreamEvent(run.Mode, ev);

            // Point marker goes out immediately with the first text chunk after it
            if (ev.Kind == TldrStreamEventKind.Point && run.SimulatedIndex < events.Count)
            {
                var nextEv = events[run.SimulatedIndex++];
                ApplyStreamEvent(run.Mode, nextEv);
            }

            run.NextChunkPace = run.RollNextPace();
            if (run.NextChunkPace <= 0.0) break;
        }

        if (run.SimulatedIndex >= events.Count)
        {
            FinishRun(run.Mode, run.Length);
        }
    }

    private void ApplyStreamEvent(TldrMode mode, TldrStreamEvent item)
    {
        var level = EffectiveMotionLevel;
        if (_phase == TldrTogglePhase.Thinking)
        {
            SetPhase(TldrTogglePhase.Writing);
            if (mode == TldrMode.KeyPoints)
            {
                _bodyEngine.BeginKeyPointsStream(level);
            }
            else
            {
                _bodyEngine.BeginSummaryStream(level);
            }
            UpdateFooter(animate: true);
        }

        if (mode == TldrMode.KeyPoints)
        {
            if (item.Kind == TldrStreamEventKind.Point)
            {
                int num = TldrToggleBodyEngine.FindParagraphNumber(DisplayedArticle.Paragraphs, item.Source);
                SetJumpNumber(_streamPoints.Count, num);
                _streamPoints.Add((num > 0 ? item.Source : null, new StringBuilder()));
                _bodyEngine.AddKeyPoint(item.Source, num);
            }
            else if (!string.IsNullOrEmpty(item.Text))
            {
                if (_streamPoints.Count == 0)
                {
                    _streamPoints.Add((null, new StringBuilder()));
                    _bodyEngine.AddKeyPoint(null, 0);
                }
                _streamPoints[^1].Text.Append(item.Text);
                _bodyEngine.AppendKeyPointChunk(item.Text, fade: true, level);
            }
        }
        else if (item.Kind == TldrStreamEventKind.Text && !string.IsNullOrEmpty(item.Text))
        {
            _streamSummary.Append(item.Text);
            _bodyEngine.AppendSummaryChunk(item.Text, fade: true, level);
        }

        SyncBodyHeight();
        InvalidateSurface(_bodySurfaceRef);
    }

    private void FinishRun(TldrMode mode, int length)
    {
        _activeRun?.CancelAndDispose();
        _activeRun = null;

        TldrToggleResult result;
        if (mode == TldrMode.KeyPoints)
        {
            var pts = new TldrKeyPoint[_streamPoints.Count];
            var textSb = new StringBuilder();
            int words = 0;
            for (int i = 0; i < _streamPoints.Count; i++)
            {
                string ptText = _streamPoints[i].Text.ToString().Trim();
                pts[i] = new TldrKeyPoint(_streamPoints[i].SourceId, ptText);
                words += TldrStreams.WordCount(ptText);
                if (i > 0) textSb.Append('\n');
                textSb.Append(ptText);
            }
            result = new TldrToggleResult(textSb.ToString(), pts, words);
            _bodyEngine.FinishKeyPoints(EffectiveMotionLevel);
            SyncJumpButtons();
        }
        else
        {
            string text = _streamSummary.ToString().Trim();
            result = new TldrToggleResult(text, null, TldrStreams.WordCount(text));
        }

        _cache[(mode, length)] = result;
        SetPhase(TldrTogglePhase.Done);
        SyncBodyHeight();
        UpdateFooter(animate: true);

        var labels = EffectiveLabels;
        Announce(result.Points is { } list ? labels.PointsReady(list.Count) : labels.SummaryReady(result.Words));
        OnCompleted?.Invoke(new TldrCompletedEvent(mode, length, result.Text, result.Points, result.Words));
        InvalidateSurface(_bodySurfaceRef);
    }

    private void FailRun(string? message)
    {
        _activeRun?.CancelAndDispose();
        _activeRun = null;

        var labels = EffectiveLabels;
        string text = string.IsNullOrWhiteSpace(message) ? labels.FailedMessage : message.Trim();
        if (EffectiveSimulated)
        {
            text = text.TrimEnd('.') + ". " + labels.Simulated + ".";
        }

        SetPhase(TldrTogglePhase.Failed);
        _bodyEngine.Hide();
        if (Blog)
            _blogError.Value = (_mode == TldrMode.KeyPoints ? "Couldn’t find key points" : "Couldn’t summarize", text);
        _alertTextEngine.SetMessage(text);
        InvalidateSurface(_alertTextSurfaceRef);
        SetAlertVisible(true);
        SyncJumpButtons();
        UpdateFooter(animate: true);

        LastAnnouncement = text;
        _announcerRef.Current?.SetAttributeOverride("aria-label", text);
        _bodyBoxRef.Current?.SetStyleOverride("height", "auto");
    }

    private void ShowCachedResult((TldrMode Mode, int Length) key, TldrToggleResult result, bool animate)
    {
        _shownKey = key;
        _streamSummary.Clear();
        _streamPoints.Clear();
        SetAlertVisible(false);
        SetPhase(TldrTogglePhase.Done);

        var level = EffectiveMotionLevel;
        if (result.Points is { } points)
        {
            for (int i = 0; i < points.Count; i++)
            {
                SetJumpNumber(i, TldrToggleBodyEngine.FindParagraphNumber(DisplayedArticle.Paragraphs, points[i].SourceId));
                _streamPoints.Add((points[i].SourceId, new StringBuilder(points[i].Text)));
            }
            _bodyEngine.ShowKeyPointsWhole(points, DisplayedArticle.Paragraphs, animate, level);
        }
        else
        {
            _streamSummary.Append(result.Text);
            _bodyEngine.ShowSummaryWhole(result.Text, animate, level);
        }

        SyncBodyHeight();
        SyncJumpButtons();
        UpdateFooter(animate);
        InvalidateSurface(_bodySurfaceRef);
        EnsureLoop();
    }

    // ---- Imperative DOM / Visual Sync (0 DOM rebuilds) ----

    private void SetPhase(TldrTogglePhase phase)
    {
        _phase = phase;
        _rootRef.Current?.SetAttributeOverride("aria-busy", IsRunning ? "true" : "false");
    }

    private void SetAlertVisible(bool visible)
    {
        _blogRetry.Current?.SetStyleOverride("display", visible ? "inline-flex" : "none");
        _alertWrapRef.Current?.SetStyleOverride("display", visible ? "flex" : "none");
        _bodySurfaceRef.Current?.SetStyleOverride("display", visible ? "none" : "block");
    }

    private void SyncModeButtons(bool animateGlide)
    {
        bool hasText = DisplayedArticle.Paragraphs.Count > 0;
        var tokens = ArcThemeManager.PeekTokens();
        var level = EffectiveMotionLevel;
        int activeIdx = (int)_mode;

        for (int i = 0; i < s_modes.Length; i++)
        {
            var btn = _modeBtnRefs[i].Current;
            if (btn is null) continue;
            bool active = i == activeIdx;
            _modeBtnRefs[i].SetTabStop(active);
            btn.SetStyleOverride("color", ToCssRgba(active ? tokens.Foreground : tokens.TextMuted));
            btn.SetStyleOverride("pointer-events", hasText ? "auto" : "none");
            btn.SetStyleOverride("opacity", hasText ? "1" : "0.45");
        }

        UpdateModeGlideTarget(animateGlide, level);
    }

    private void UpdateModeGlideTarget(bool animate, ArcMotionLevel level)
    {
        int activeIdx = (int)_mode;
        var surfaceEl = _modeGlideSurfaceRef.Current ?? _modeTrackRef.Current;
        var activeEl = _modeBtnRefs[activeIdx].Current;
        if (surfaceEl is null || activeEl is null)
        {
            return;
        }

        var surfaceRect = surfaceEl.GetBoundingClientRect();
        var activeRect = activeEl.GetBoundingClientRect();
        if (surfaceRect.Width <= 1f || activeRect.Width <= 1f)
        {
            return;
        }

        float relX = activeRect.X - surfaceRect.X;
        if (relX < 0f) relX = TldrToggleToken.ModeTrackPadding;
        bool shouldAnimate = animate && _modeGlide.HasTarget;
        if (_modeGlide.MoveTo(relX, activeRect.Width, level, shouldAnimate))
        {
            InvalidateSurface(_modeGlideSurfaceRef);
            if (_modeGlide.IsAnimating)
            {
                EnsureLoop();
            }
        }
    }

    private void SyncLengthSlider(bool animate)
    {
        bool hasText = DisplayedArticle.Paragraphs.Count > 0;
        bool enabled = hasText && _mode != TldrMode.Full;
        var labels = EffectiveLabels;
        var fmtMode = _mode == TldrMode.Full ? TldrMode.Summary : _mode;
        string valText = labels.LengthValue(fmtMode, _length);

        _lengthEngine.Update(_length, labels.Length, valText, enabled, EffectiveMotionLevel, animate);
        var surf = _lengthSurfaceRef.Current;
        if (surf is not null)
        {
            surf.SetAttributeOverride("aria-valuenow", _length.ToString(CultureInfo.InvariantCulture));
            surf.SetAttributeOverride("aria-valuetext", valText);
            surf.SetAttributeOverride("aria-disabled", enabled ? "false" : "true");
            surf.SetStyleOverride("pointer-events", enabled ? "auto" : "none");
            InvalidateSurface(_lengthSurfaceRef);
        }
        EnsureLoop();
    }

    private void SyncBodyHeight(float? measuredWidth = null)
    {
        if (_phase == TldrTogglePhase.Failed) return;
        float width = measuredWidth is { } mw && mw > 1f ? mw : MeasureBodyWidth();
        _lastMeasuredBodyWidth = width;
        double h = _bodyEngine.MeasureHeight(width, Root?.TextEngine, ArcThemeManager.PeekTokens(), EffectiveMotionLevel);
        double padded = h > 0.0 ? h + (Blog ? 0.0 : 6.0) : 0.0;
        _bodyBoxRef.Current?.SetStyleOverride("height", FormattableString.Invariant($"{padded:0.##}px"));
        PositionSourceParagraph();
    }

    private void PositionSourceParagraph()
    {
        if (_sourceParagraphId is null || Rt.SourceParagraphRef.Current is not { } target) return;
        var bounds = _bodyEngine.ParagraphsLayout;
        for (int i = 0; i < bounds.Count && i < DisplayedArticle.Paragraphs.Count; i++)
        {
            var paragraph = bounds[i];
            if (paragraph.Id != _sourceParagraphId) continue;
            target.SetAttributeOverride("aria-label", DisplayedArticle.Paragraphs[i].Text);
            target.SetStyleOverride("display", "block");
            target.SetStyleOverride("top", FormattableString.Invariant($"{paragraph.Y:0.##}px"));
            target.SetStyleOverride("height", FormattableString.Invariant($"{paragraph.Height:0.##}px"));
            if (_focusSource && _bodyEngine.DisplayedHeight >= paragraph.Y + paragraph.Height - .5f)
            {
                _focusSource = false;
                Root?.RequestAfterLayout(FocusSourceParagraph);
            }
            return;
        }
    }

    private void FocusSourceParagraph()
    {
        if (IsMounted && _mode == TldrMode.Full && _sourceParagraphId is not null)
            Rt.SourceParagraphRef.Current?.Focus();
    }

    private void SyncJumpButtons()
    {
        var points = _bodyEngine.Points;
        bool showList = _bodyEngine.VisualMode == TldrBodyVisualMode.KeyPoints;
        var labels = EffectiveLabels;

        for (int i = 0; i < MaxJumpButtons; i++)
        {
            var btn = _jumpBtnRefs[i].Current;
            if (btn is null) continue;

            if (showList && i < points.Count && points[i].IsLinked && points[i].ParagraphNumber > 0)
            {
                var pt = points[i];
                btn.SetStyleOverride("display", "inline-flex");
                btn.SetStyleOverride("top", FormattableString.Invariant($"{pt.RowY:0.##}px"));
                btn.SetAttributeOverride("aria-label", labels.JumpTo(pt.ParagraphNumber, pt.Text.ToString().Trim()));
                btn.SetAttributeOverride("title", labels.JumpTip(pt.ParagraphNumber));
            }
            else
            {
                btn.SetStyleOverride("display", "none");
            }
        }
    }

    private void UpdateFooter(bool animate)
    {
        var labels = EffectiveLabels;
        var level = EffectiveMotionLevel;
        var cached = _shownKey is { } key && _cache.TryGetValue(key, out var kept) ? kept : null;

        string statusText = _phase switch
        {
            TldrTogglePhase.Thinking => labels.Thinking,
            TldrTogglePhase.Writing => labels.Writing,
            TldrTogglePhase.Done when cached?.Points is { } pts => Blog ? $"{pts.Count} points" : labels.Points(pts.Count),
            TldrTogglePhase.Done => labels.Words(cached?.Words ?? TldrStreams.WordCount(_streamSummary.ToString())),
            TldrTogglePhase.Stopped => labels.Stopped,
            TldrTogglePhase.Failed => labels.Failed,
            _ => labels.FullArticle,
        };

        if (_statusEngine.SetStatus(_phase, statusText, level, animate))
        {
            _statusSurfaceRef.Current?.SetAttributeOverride("aria-label", statusText);
            InvalidateSurface(_statusSurfaceRef);
        }

        if (Blog)
        {
            _blogFooter.Current?.SetStyleOverride("display", _mode == TldrMode.Full ? "none" : "flex");
        }

        // Word & reading-time reduction pill
        if (ShowReductionPill)
        {
            string reduction = string.Empty;
            if (_phase == TldrTogglePhase.Done && cached is not null)
            {
                int articleWords = TldrStreams.ArticleWordCount(DisplayedArticle);
                reduction = labels.ReductionPill(articleWords, cached.Words);
            }
            _reductionEngine.Update(reduction, level, animate);
            InvalidateSurface(_reductionSurfaceRef);
        }

        // Action buttons visibility
        bool running = IsRunning;
        bool finished = _phase is TldrTogglePhase.Done or TldrTogglePhase.Stopped;
        bool hasCopyable = finished && !string.IsNullOrEmpty(CurrentText);

        _stopBtnRef.Current?.SetStyleOverride("display", running ? "inline-flex" : "none");
        _regenBtnRef.Current?.SetStyleOverride("display", finished ? "inline-flex" : "none");
        _copyBtnRef.Current?.SetStyleOverride("display", ShowCopyButton && hasCopyable ? "inline-flex" : "none");
    }

    private bool IsNarrowAt(double width) => Blog ? width <= TldrToggleToken.NarrowWidth : width < TldrToggleToken.NarrowWidth;
    private bool IsCompactAt(double width) => Blog ? width <= TldrToggleToken.CompactWidth : width < TldrToggleToken.CompactWidth;

    private void UpdateResponsiveBreakpoints(double width)
    {
        if (width <= 1.0) return;
        bool narrow = IsNarrowAt(width);
        bool compact = IsCompactAt(width);
        _isNarrow = narrow;
        _isCompact = compact;

        var root = _rootRef.Current;
        if (root is not null)
        {
            string pad = compact ? Blog ? "20px 16px" : "16px" : "24px";
            root.SetStyleOverride("padding", pad);
        }

        var controls = _controlsRef.Current;
        if (controls is not null)
        {
            controls.SetStyleOverride("flex-direction", narrow ? "column" : "row");
            controls.SetStyleOverride("align-items", narrow ? "stretch" : "center");
        }

        var track = _modeTrackRef.Current;
        if (track is not null)
        {
            track.SetStyleOverride("align-self", narrow ? "flex-start" : "center");
        }

        var lenWrap = _lengthWrapRef.Current;
        if (lenWrap is not null)
        {
            lenWrap.SetStyleOverride("max-width", narrow ? "100%" : Blog ? "220px" : "240px");
            if (Blog)
            {
                lenWrap.SetStyleOverride("flex", narrow ? "none" : "1");
                _blogTitle.Current?.SetStyleOverride("max-width", width < 309 ? "182px" : "100%");
                controls?.SetStyleOverride("padding", compact ? "16px 16px 6px" : narrow ? "20px 24px 10px" : "20px 24px");
                controls?.SetStyleOverride("margin", compact ? "0 -16px" : "0 -24px");
                _bodyBoxRef.Current?.SetStyleOverride("margin-top", compact ? "16px" : "20px");
                for (int i = 0; i < _modeBtnRefs.Length; i++)
                    _modeBtnRefs[i].Current?.SetStyleOverride("padding", compact ? "0 10.5px" : "0 12px");
            }
        }
    }

    private void Announce(string text)
    {
        string said = EffectiveSimulated ? text + ". " + EffectiveLabels.Simulated : text;
        LastAnnouncement = said;
        _announcerRef.Current?.SetAttributeOverride("aria-label", said);
    }

    // ---- Pointer & Keyboard handlers ----

    private void OnModeKeyDown(KeyEvent e, int currentIndex)
    {
        int next = currentIndex;
        if (e.Key is "ArrowRight" or "ArrowDown") next = (currentIndex + 1) % s_modes.Length;
        else if (e.Key is "ArrowLeft" or "ArrowUp") next = (currentIndex + s_modes.Length - 1) % s_modes.Length;
        else if (e.Key == "Home") next = 0;
        else if (e.Key == "End") next = s_modes.Length - 1;
        else return;

        if (next != currentIndex)
        {
            _touched = true;
            _autoPlayPending = false;
            SwitchMode(s_modes[next], userInitiated: true);
            _modeBtnRefs[next].Current?.Focus(new FocusOptions { Origin = FocusOrigin.Keyboard });
            e.PreventDefault();
            e.StopPropagation();
        }
    }

    private void OnLengthPointer(PointerEvent e, bool isDown)
    {
        if (_mode == TldrMode.Full || DisplayedArticle.Paragraphs.Count == 0) return;
        if (isDown) _draggingLength = true;
        _touched = true;
        _autoPlayPending = false;

        var surf = _lengthSurfaceRef.Current;
        var rect = surf?.GetBoundingClientRect() ?? default;
        float w = rect.Width > 1f ? rect.Width : TldrToggleToken.SliderMaxWidth;
        float localX = rect.Width > 1f ? e.Position.X - rect.X : e.Position.X;
        int picked = TldrToggleLengthEngine.HitTestLength(localX, w, Blog ? 11f : 8f);
        ChangeLength(picked, userInitiated: true);
    }

    private void OnLengthKeyDown(KeyEvent e)
    {
        if (_mode == TldrMode.Full || DisplayedArticle.Paragraphs.Count == 0) return;
        int next = _length;
        if (e.Key is "ArrowRight" or "ArrowUp") next = Math.Min(TldrToggleToken.MaxLength, _length + 1);
        else if (e.Key is "ArrowLeft" or "ArrowDown") next = Math.Max(TldrToggleToken.MinLength, _length - 1);
        else if (e.Key == "Home") next = TldrToggleToken.MinLength;
        else if (e.Key == "End") next = TldrToggleToken.MaxLength;
        else return;

        if (next != _length)
        {
            _touched = true;
            _autoPlayPending = false;
            ChangeLength(next, userInitiated: true);
            e.PreventDefault();
            e.StopPropagation();
        }
    }

    private void OnJumpButtonClick(int slotIndex)
    {
        var points = _bodyEngine.Points;
        if (slotIndex < 0 || slotIndex >= points.Count) return;
        string? src = points[slotIndex].SourceId;
        if (!string.IsNullOrEmpty(src))
        {
            JumpTo(src);
        }
    }

    // ---- Single UIClock frame loop (auto-stops when settled -> 0 idle timers!) ----

    private bool NeedsAnimationLoop()
    {
        var level = EffectiveMotionLevel;
        if (_activeRun is not null) return true;
        if (_autoPlayPending && !_touched && !_autoPlayed) return true;
        if (_modeGlide.IsAnimating) return true;
        if (_lengthEngine.IsAnimating) return true;
        if (_bodyEngine.IsAnimating(level)) return true;
        if (_statusEngine.IsAnimating(level)) return true;
        if (_reductionEngine.IsAnimating) return true;
        if (_copyEngine.IsAnimating(level)) return true;
        return false;
    }

    private void EnsureLoop()
    {
        if (!IsMounted || _frameTimer is not null) return;
        if (!NeedsAnimationLoop()) return;
        var clock = Root?.Clock;
        if (clock is null) return;

        _lastTick = clock.Now;
        _hasLastTick = true;
        _frameTimer = clock.Schedule(s_frameInterval, Rt.OnFrameTickAction);
    }

    private void StopLoop()
    {
        _viewport?.Cancel();
        _frameTimer?.Dispose();
        _frameTimer = null;
        _hasLastTick = false;
    }

    private void OnFrameTick()
    {
        _frameTimer = null;
        if (!IsMounted) return;
        var clock = Root?.Clock;
        if (clock is null) return;

        if (DemoViewport.Enabled && EffectiveAutoPlay && Summarizer is null && !_draggingLength &&
            PlayingSimulation is not null &&
            (_viewport ??= new(_rootRef, EnsureLoop)).WaitIfHidden(Root))
            return;

        var now = clock.Now;
        double dt = _hasLastTick ? (now - _lastTick).TotalSeconds : s_frameInterval.TotalSeconds;
        _lastTick = now;
        _hasLastTick = true;
        dt = Math.Clamp(dt, 0.001, 0.05);

        StepAll(dt);

        if (NeedsAnimationLoop() && _frameTimer is null)
        {
            _frameTimer = clock.Schedule(s_frameInterval, Rt.OnFrameTickAction);
        }
    }

    private void StepAll(double dt)
    {
        var level = EffectiveMotionLevel;

        // Responsive check when container width is measured
        double w = _containerWidthOverride ?? MeasureRootWidth();
        if (w > 1.0 && (IsNarrowAt(w) != _isNarrow || IsCompactAt(w) != _isCompact))
        {
            UpdateResponsiveBreakpoints(w);
        }

        // Sync mode glide pill against measured button layout
        UpdateModeGlideTarget(animate: _modeGlide.IsAnimating, level);

        // AutoPlay timer (1.0s delay)
        if (_autoPlayPending && !_touched && !_autoPlayed)
        {
            _autoPlayElapsed += dt;
            if (_autoPlayElapsed >= TldrToggleToken.AutoPlayDelaySeconds)
            {
                PlayNow();
            }
        }

        // Active summarization stream
        if (_activeRun is not null)
        {
            StepActiveRun(dt);
        }

        if (_modeGlide.Step(dt, level))
        {
            InvalidateSurface(_modeGlideSurfaceRef);
        }

        if (_lengthEngine.Step(dt, level))
        {
            InvalidateSurface(_lengthSurfaceRef);
        }

        if (_bodyEngine.Step(dt, level))
        {
            if (_phase != TldrTogglePhase.Failed)
            {
                double h = _bodyEngine.DisplayedHeight;
                double padded = h > 0.0 ? h + (Blog ? 0.0 : 6.0) : 0.0;
                _bodyBoxRef.Current?.SetStyleOverride("height", FormattableString.Invariant($"{padded:0.##}px"));
                if (_focusSource) PositionSourceParagraph();
            }
            InvalidateSurface(_bodySurfaceRef);
        }

        if (_statusEngine.Step(dt, level))
        {
            InvalidateSurface(_statusSurfaceRef);
        }

        if (_reductionEngine.Step(dt, level))
        {
            InvalidateSurface(_reductionSurfaceRef);
        }

        if (_copyEngine.Step(dt, level))
        {
            InvalidateSurface(_copySurfaceRef);
        }
    }

    private static void InvalidateSurface(Ref<Element> surfaceRef)
        => (surfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();

    private void MarkAllSurfacesDirty()
    {
        InvalidateSurface(_modeGlideSurfaceRef);
        InvalidateSurface(_lengthSurfaceRef);
        InvalidateSurface(_bodySurfaceRef);
        InvalidateSurface(_statusSurfaceRef);
        InvalidateSurface(_reductionSurfaceRef);
        InvalidateSurface(_copySurfaceRef);
        InvalidateSurface(_alertTextSurfaceRef);
    }

    private double MeasureRootWidth()
    {
        var root = _rootRef.Current;
        var rect = root?.GetBoundingClientRect() ?? default;
        return rect.Width > 1f ? rect.Width : 640.0;
    }

    private float MeasureBodyWidth()
    {
        var box = _bodyBoxRef.Current;
        var rect = box?.GetBoundingClientRect() ?? default;
        if (rect.Width > 1f) return rect.Width;
        double rootW = _containerWidthOverride ?? MeasureRootWidth();
        float pad = _isCompact ? TldrToggleToken.CompactCardPadding * 2f : TldrToggleToken.CardPadding * 2f;
        return MathF.Max(180f, (float)rootW - pad);
    }

    private static string ExtractInitials(string name)
    {
        string trimmed = name.Trim();
        if (trimmed.Length == 0) return "?";
        int space = trimmed.IndexOf(' ');
        if (space <= 0 || space + 1 >= trimmed.Length)
        {
            return char.ToUpperInvariant(trimmed[0]).ToString();
        }
        return string.Concat(
            char.ToUpperInvariant(trimmed[0]),
            char.ToUpperInvariant(trimmed[space + 1]));
    }

    private static string ToCssRgba(Color c)
    {
        int r = Math.Clamp((int)MathF.Round(c.R * 255f), 0, 255);
        int g = Math.Clamp((int)MathF.Round(c.G * 255f), 0, 255);
        int b = Math.Clamp((int)MathF.Round(c.B * 255f), 0, 255);
        return FormattableString.Invariant($"rgba({r}, {g}, {b}, {c.A:0.###})");
    }
}
