using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Platform;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIInput = AwAUI.UI.Input;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// Dual-mode Search &amp; Ask AI command palette (1:1 fidelity rebuild of official <c>TKCode.Arc.AiCommandPalette</c>)
/// engineered on retained <see cref="DrawingSurface"/> layers driven by a single <see cref="UIClock"/> loop
/// with strictly 0 per-frame DOM rebuilds and 0 idle timers:
/// <list type="bullet">
///   <item>Top bar with morphing Search / Ask AI glyph, focus-retaining <see cref="UIInput"/>, and gliding pill mode switcher (<c>160 ms</c> EaseStandard).</item>
///   <item>Fixed-height results stage (<see cref="ResultsHeight"/>, default <c>392 px</c>) that never resizes while typing, switching modes, or streaming, crossfading views in place (<c>100 ms</c> out / <c>160 ms</c> in + <c>2 px</c> rise).</item>
///   <item>Ranked fuzzy/word-prefix search with query match highlights, group headings, tabular keycaps, <c>130 ms</c> gliding active row highlight (instant jump on query change), and <c>Ask AI about “…”</c> fallback row.</item>
///   <item>Ask AI streaming answer view: <c>1.4 s</c> OKLCH thinking shimmer, <c>160 ms</c> fading numbered source chips, word-paced streaming (<c>3–7 words / 34 ms</c> with <c>140 ms</c> per-batch fades; <c>24 words / 240 ms</c> under Reduced/Off), interactive inline <c>[n]</c> citations with bidirectional partner hover lighting, Copy → Check (<c>1.9 s</c>) &amp; Regenerate actions, error/retry state, and animated follow-up action rows (spinner → stroke-drawn check / alert).</item>
///   <item>Responsive <c>40 px</c> footer with model mark + crossfading context-sensitive keyboard shortcut hints (hiding Navigate below <c>540 px</c>).</item>
///   <item>Full keyboard workflow (<c>ArrowUp</c>/<c>ArrowDown</c>/<c>Enter</c>/<c>Tab</c>/<c>Escape</c>), optional looping walkthrough (<see cref="AutoPlay"/>), Light/Dark OKLCH parity, <c>Full / Reduced / Off</c> motion compliance, and 100% backward compatibility.</item>
/// </list>
/// </summary>
public sealed partial class AiCommandPalette : Component
{
    private static readonly TimeSpan s_frameInterval = TimeSpan.FromMilliseconds(16);

    private static readonly AiCommandPaletteItem[] s_defaultItems =
    [
        new("billing", "Billing & invoices", "Pages", "Workspace settings", "G B", "payment card receipt invoice") { Icon = ArcIcons.CreditCard, IsSuggested = true },
        new("keys", "API keys & tokens", "Pages", "Security", "G K", "secret oauth webhook") { Icon = ArcIcons.Key, IsSuggested = true },
        new("members", "Invite team member", "Actions", "4 seats left", "I M", "user role") { Icon = ArcIcons.Users, IsSuggested = true },
        new("deploy", "Trigger staging deploy", "Actions", "main · 2m ago", "D S", "release preview") { Icon = ArcIcons.Zap, IsSuggested = true },
        new("logs", "Inspect error logs", "Actions", "Last 24 hours", "G L", "traces 500") { Icon = ArcIcons.Terminal, IsSuggested = true },
    ];

    private static readonly string[] s_defaultSuggestions =
    [
        "How do I rotate our webhook signing secret?",
        "Why did staging deploy fail last night?",
        "Compare Pro and Enterprise seat limits",
    ];

    private static readonly AiCommandPaletteSource[] s_defaultSources =
    [
        new("Webhook security guide", "Docs · Security") { Id = "src-1", Description = "Security docs — zero-downtime webhook secret rotation", Mark = ArcIcons.Shield },
        new("Zero-downtime secret rotation", "Runbook") { Id = "src-2", Description = "Operations runbook — rolling signing secrets", Mark = ArcIcons.FileText },
    ];

    private static readonly AiCommandPaletteAction[] s_defaultActions =
    [
        new("rotate", "Generate secondary secret", "Secondary secret generated") { Meta = "Security · Webhooks", Mark = ArcIcons.Key },
        new("open-settings", "Open webhook settings", "Opened webhook settings") { Meta = "Workspace · Security", Mark = ArcIcons.Settings },
    ];

    private const string DefaultAnswer =
        "To rotate your webhook signing secret with zero downtime, generate a secondary secret in Security → Webhooks [1]. Both secrets stay valid for 24 hours so your servers can roll over cleanly before you expire the previous key [2].";

    private enum SimAskPhase : byte
    {
        None,
        Searching,
        SourcesHold,
        StreamingChunks,
    }

    private sealed class AskSession
    {
        public required string Question { get; init; }
        public required CancellationTokenSource Cts { get; init; }
        public AiCommandPaletteWordQueue Words { get; } = new();
        public List<AiCommandPaletteWord> Shown { get; } = new(64);
        public List<AiCommandPaletteSource> Sources { get; } = new(4);
        public List<AiCommandPaletteAction> Actions { get; } = new(4);
        public Dictionary<AiCommandPaletteAction, AiCommandPaletteActionState> ActionStates { get; } = new();
        public Dictionary<AiCommandPaletteAction, double> SimActionRemaining { get; } = new();
        public AiCommandPaletteAnswerState State { get; set; } = AiCommandPaletteAnswerState.Thinking;
        public bool Appended { get; set; }
        public bool ResponderDone { get; set; }
        public string? Error { get; set; }
        public double RevealTimer { get; set; }
        public Random Pace { get; init; } = new(7);

        // Deterministic clock-driven simulation state (0 Task.Delay!)
        public bool FailSimulation { get; set; }
        public readonly HashSet<string> AttemptedActions = new(StringComparer.Ordinal);
        public readonly HashSet<string> FailActions = new(StringComparer.Ordinal);
        public double Seconds { get; set; }
        public SimAskPhase SimPhase { get; set; } = SimAskPhase.None;
        public double SimTimer { get; set; }
        public AiCommandPaletteSimulationAnswer? SimAnswer { get; set; }
        public string SimText { get; set; } = string.Empty;
        public int SimTextIndex { get; set; }
        public Random SimChunkRng { get; set; } = new(11);
    }

    private sealed class Runtime
    {
        public readonly Ref<Element> RootRef = new();
        public readonly Ref<Element> InputGlyphRef = new();
        public readonly Ref<Element> InputRef = new();
        public readonly Ref<Element> ModePillRef = new();
        public readonly Ref<Element> SearchBtnRef = new();
        public readonly Ref<Element> AskBtnRef = new();
        public readonly Ref<Element> ResultsSurfaceRef = new();
        public readonly Ref<Element> FooterSurfaceRef = new();
        public readonly Ref<Element> AnnouncerRef = new();

        public readonly AiCommandPaletteInputGlyphEngine InputGlyphEngine = new();
        public readonly AiCommandPaletteModePillEngine ModePillEngine = new();
        public readonly AiCommandPaletteResultsEngine ResultsEngine = new();
        public readonly AiCommandPaletteFooterEngine FooterEngine = new();

        public readonly Action StepFrameAction;
        public readonly Action<ArcThemeState> OnThemeChanged;
        public readonly Action<DrawingSurfacePaintContext> PaintInputGlyph;
        public readonly Action<DrawingSurfacePaintContext> PaintModePill;
        public readonly Action<DrawingSurfacePaintContext> PaintResults;
        public readonly Action<DrawingSurfacePaintContext> PaintFooter;

        public Runtime(AiCommandPalette owner)
        {
            StepFrameAction = owner.StepFrame;
            OnThemeChanged = owner.OnThemeChanged;
            PaintInputGlyph = owner.PaintInputGlyph;
            PaintModePill = owner.PaintModePill;
            PaintResults = owner.PaintResults;
            PaintFooter = owner.PaintFooter;
        }
    }

    private Runtime? _rt;
    private Runtime Rt => _rt ??= new Runtime(this);

    // ---- Element Refs (lazily allocated so discarded parent-rebuild carriers allocate zero engines/refs) ----
    private Ref<Element> _rootRef => Rt.RootRef;
    private Ref<Element> _inputGlyphRef => Rt.InputGlyphRef;
    private Ref<Element> _inputRef => Rt.InputRef;
    private Ref<Element> _modePillRef => Rt.ModePillRef;
    private Ref<Element> _searchBtnRef => Rt.SearchBtnRef;
    private Ref<Element> _askBtnRef => Rt.AskBtnRef;
    private Ref<Element> _resultsSurfaceRef => Rt.ResultsSurfaceRef;
    private Ref<Element> _footerSurfaceRef => Rt.FooterSurfaceRef;
    private Ref<Element> _announcerRef => Rt.AnnouncerRef;

    // ---- Retained Rendering Engines ----
    private AiCommandPaletteInputGlyphEngine _inputGlyphEngine => Rt.InputGlyphEngine;
    private AiCommandPaletteModePillEngine _modePillEngine => Rt.ModePillEngine;
    private AiCommandPaletteResultsEngine _resultsEngine => Rt.ResultsEngine;
    private AiCommandPaletteFooterEngine _footerEngine => Rt.FooterEngine;

    // ---- Cached Delegates (zero per-frame allocations) ----
    private Action _stepFrameAction => Rt.StepFrameAction;
    private Action<ArcThemeState> _onThemeChanged => Rt.OnThemeChanged;
    private Action<DrawingSurfacePaintContext> _paintInputGlyph => Rt.PaintInputGlyph;
    private Action<DrawingSurfacePaintContext> _paintModePill => Rt.PaintModePill;
    private Action<DrawingSurfacePaintContext> _paintResults => Rt.PaintResults;
    private Action<DrawingSurfacePaintContext> _paintFooter => Rt.PaintFooter;

    // ---- Internal Mutable State (never triggers DOM rebuilds!) ----
    private AiCommandPaletteMode _mode = AiCommandPaletteMode.Search;
    private string _query = string.Empty;
    private string _savedSearchQuery = string.Empty;
    private AskSession? _session;
    private bool _initialized;
    private bool _isNarrow;
    private string _lastAnnouncement = string.Empty;

    // Walkthrough state (clock-driven, stops permanently on any real user input)
    private IEnumerator<object>? _walkthroughScript;
    private double _walkthroughWait;
    private Func<bool>? _walkthroughUntil;
    private double _walkthroughUntilLeft;
    private bool _walkthroughStopped;
    private bool _isScripted;

    // Single UIClock loop
    private IDisposable? _frameTimer;
    private DemoViewport? _viewport;
    private TimeSpan _lastClock;
    private bool _hasClock;
    private bool _themeSubscribed;
    private int _buildCount;

    public AiCommandPalette()
    {
    }

    // ---- Public Properties (100% backward compatible + TKCode.Arc 1:1 extensions) ----

    /// <summary>Searchable pages and actions; falls back to <see cref="Simulation"/> or built-in sample items.</summary>
    public IReadOnlyList<AiCommandPaletteItem>? Items { get; set; }

    /// <summary>Suggested questions shown in Ask AI when empty; falls back to <see cref="Simulation"/> or built-in defaults.</summary>
    public IReadOnlyList<string>? SuggestedQuestions { get; set; }

    /// <summary>Model name shown in the footer and answer header.</summary>
    public string ModelName
    {
        get => field ?? (Billing ? "Claude Sonnet 5.5" : "Claude Sonnet");
        set;
    }

    /// <summary>Initial mode when mounted.</summary>
    public AiCommandPaletteMode DefaultMode { get; set; } = AiCommandPaletteMode.Search;

    /// <summary>Optional initial/controlled mode override.</summary>
    public AiCommandPaletteMode? Mode { get; set; }

    /// <summary>Optional initial query text.</summary>
    public string? Query { get; set; }

    /// <summary>Legacy synchronous answer provider; used when <see cref="Responder"/> is null.</summary>
    public Func<string, string>? AnswerProvider { get; set; }

    /// <summary>
    /// Official streaming async responder: call <see cref="AiCommandPaletteAskContext.SetSources"/> and
    /// <see cref="AiCommandPaletteAskContext.Append"/>, and return <see cref="AiCommandPaletteAnswer"/> with follow-up actions.
    /// </summary>
    public Func<AiCommandPaletteAskContext, Task<AiCommandPaletteAnswer?>>? Responder { get; set; }

    /// <summary>Deterministic simulated workspace for demos, prototypes, and tests.</summary>
    public AiCommandPaletteSimulation? Simulation { get; set; }

    /// <summary>Localizable strings and formatters.</summary>
    private AiCommandPaletteLabels? _labelsOverride;
    [System.Diagnostics.CodeAnalysis.AllowNull]
    public AiCommandPaletteLabels Labels
    {
        get => _labelsOverride ?? AiCommandPaletteLabels.FromLocalization(ArcLocalization.ResolveManager(this));
        set { _labelsOverride = value; }
    }

    /// <summary>
    /// Plays a looping scripted walkthrough while mounted under Full motion. Stops permanently on the first real user pointer or key event.
    /// Defaults to false unless explicitly enabled.
    /// </summary>
    public bool? AutoPlay { get; set; }

    /// <summary>Fixed height of the results area in px (default 392 px; never resizes during search, mode switch, or streaming).</summary>
    public float ResultsHeight
    {
        get => field > 0 ? field : Billing ? 300f : AiCommandPaletteTokens.DefaultResultsHeight;
        set;
    }

    /// <summary>Adds elevated floating shadow styling for dialog/popover usage.</summary>
    public bool IsElevated { get; set; }

    /// <summary>Optional motion level override for playgrounds and deterministic tests.</summary>
    public ArcMotionLevel? MotionLevelOverride { get; set; }

    /// <summary>Raised when a search item is invoked.</summary>
    public Action<AiCommandPaletteItem>? OnItemInvoked { get; set; }

    /// <summary>Raised when a suggested follow-up action finishes (legacy signature preserved).</summary>
    public Action<AiCommandPaletteAction>? OnActionCompleted { get; set; }

    /// <summary>Raised when a suggested follow-up action finishes, with the final result label.</summary>
    public Action<AiCommandPaletteAction, string>? OnActionCompletedDetail { get; set; }

    /// <summary>Raised when a source chip or inline <c>[n]</c> citation is selected: <c>(source, fromCitation)</c>.</summary>
    public Action<AiCommandPaletteSource, bool>? OnSourceSelected { get; set; }

    /// <summary>Raised when switching between <see cref="AiCommandPaletteMode.Search"/> and <see cref="AiCommandPaletteMode.Ask"/>.</summary>
    public Action<AiCommandPaletteMode>? OnModeChanged { get; set; }

    /// <summary>Raised when Escape is pressed on an empty Search query.</summary>
    public Action? OnCloseRequested { get; set; }

    /// <summary>Raised when the user copies the plain-text answer (citations stripped).</summary>
    public Action<string>? OnCopyAnswer { get; set; }

    /// <summary>Called once mounted so callers/tests can invoke imperative APIs directly.</summary>
    public Action<AiCommandPalette>? OnReady { get; set; }

    /// <summary>Additional CSS classes merged onto the root container.</summary>
    public string? Class { get; set; }

    /// <summary>Unmatched attributes forwarded onto the root container.</summary>
    [CaptureUnmatchedAttributes]
    public AttributeDictionary? Rest { get; set; }

    // ---- Internal Inspection Properties (tests & telemetry) ----
    internal int BuildCount => _buildCount;
    internal bool HasActiveTimer => _frameTimer is not null;
    internal AiCommandPaletteMode CurrentMode => _mode;
    internal string CurrentQuery => _query;
    internal AiCommandPaletteView CurrentView => _resultsEngine.View;
    internal AiCommandPaletteAnswerState? AnswerState => _session?.State;
    internal string LastAnnouncement => _lastAnnouncement;
    internal bool IsWalkthroughStopped => _walkthroughStopped;
    internal bool IsWalkthroughActive => _walkthroughScript is not null && !_walkthroughStopped && EffectiveMotionLevel == ArcMotionLevel.Full;
    internal AiCommandPaletteResultsEngine ResultsEngine => _resultsEngine;
    internal AiCommandPaletteModePillEngine ModePillEngine => _modePillEngine;
    internal AiCommandPaletteFooterEngine FooterEngine => _footerEngine;
    internal AiCommandPaletteInputGlyphEngine InputGlyphEngine => _inputGlyphEngine;

    internal string ShownAnswerText
    {
        get
        {
            if (_session is null || _session.Shown.Count == 0) return string.Empty;
            var sb = new StringBuilder();
            for (int i = 0; i < _session.Shown.Count; i++)
            {
                var w = _session.Shown[i];
                if (w.IsBreak)
                {
                    sb.Append('\n');
                }
                else
                {
                    if (sb.Length > 0 && sb[^1] != '\n') sb.Append(' ');
                    sb.Append(w.Text);
                }
            }
            return sb.ToString();
        }
    }

    internal AiCommandPaletteActionState GetActionState(string actionId)
    {
        if (_session is null) return AiCommandPaletteActionState.Idle;
        for (int i = 0; i < _session.Actions.Count; i++)
        {
            var act = _session.Actions[i];
            if (string.Equals(act.Id, actionId, StringComparison.Ordinal))
            {
                return _session.ActionStates.GetValueOrDefault(act, AiCommandPaletteActionState.Idle);
            }
        }
        return AiCommandPaletteActionState.Idle;
    }

    private bool Billing => Simulation?.IsBilling == true;
    private static readonly AiCommandPaletteLabels s_billingLabels = new()
    {
        SearchPlaceholder = "Search",
        AskPlaceholder = "Ask a question",
        AskAbout = static text => "Ask “" + text + "”",
        SuggestedQuestions = "Try asking",
        AnswerFailed = "Couldn't get an answer",
        Retry = "Retry",
    };
    private AiCommandPaletteLabels EffectiveLabels =>
        _labelsOverride ?? (Billing ? s_billingLabels : AiCommandPaletteLabels.ResolveCached(ArcLocalization.ResolveManager(this)));

    private ArcDesignTokens PaletteTokens => Billing
        ? ArcSpecialAiParts.ExampleTokens
        : ArcThemeManager.PeekTokens();


    private ArcMotionLevel EffectiveMotionLevel
        => MotionLevelOverride ?? ArcThemeManager.Peek().MotionLevel;

    private IReadOnlyList<AiCommandPaletteItem> EffectiveItems
        => Items is { Count: > 0 } it ? it
            : Simulation?.Items is { Count: > 0 } sim ? sim
            : s_defaultItems;

    private IReadOnlyList<string> EffectiveQuestions
        => SuggestedQuestions is { Count: > 0 } q ? q
            : Simulation?.Questions is { Count: > 0 } sim ? sim
            : s_defaultSuggestions;

    // ---- Public Imperative API (1:1 with TKCode.Arc) ----

    /// <summary>Switches to Ask AI and asks <paramref name="question"/>; streams the answer in place.</summary>
    public void Ask(string question)
    {
        string q = (question ?? string.Empty).Trim();
        if (q.Length == 0) return;
        if (_mode != AiCommandPaletteMode.Ask)
        {
            SwitchMode(AiCommandPaletteMode.Ask, animate: true);
        }
        StartAsk(q);
    }

    /// <summary>Switches between Search and Ask AI modes.</summary>
    public void SetMode(AiCommandPaletteMode mode) => SwitchMode(mode, animate: true);

    /// <summary>Updates the search/ask query imperatively without rebuilding the DOM.</summary>
    public void SetQuery(string query)
    {
        string next = query ?? string.Empty;
        if (string.Equals(_query, next, StringComparison.Ordinal)) return;
        _query = next;
        if (Billing && _mode == AiCommandPaletteMode.Ask)
        {
            CancelAsk();
            RefreshQuestionEntries();
            _resultsEngine.SetView(AiCommandPaletteView.Questions, EffectiveMotionLevel, animate: false);
            SyncRootAttributes();
        }
        SyncInputImperative();
        if (_mode == AiCommandPaletteMode.Search)
        {
            RefreshSearchEntries();
        }
        UpdateFooterHints();
        InvalidateSurface(_resultsSurfaceRef);
        InvalidateSurface(_footerSurfaceRef);
        UpdateClock();
    }

    /// <summary>Cancels any active answer, returns to Search mode, and clears the query.</summary>
    public void Reset()
    {
        CancelAsk();
        _savedSearchQuery = string.Empty;
        if (_mode != AiCommandPaletteMode.Search)
        {
            SwitchMode(AiCommandPaletteMode.Search, animate: false);
        }
        _query = string.Empty;
        SyncInputImperative();
        RefreshSearchEntries();
        _resultsEngine.SetView(AiCommandPaletteView.Search, EffectiveMotionLevel, animate: false);
        SyncRootAttributes();
        UpdateFooterHints();
        InvalidateAllSurfaces();
        UpdateClock();
    }

    /// <summary>Moves the active row highlight by <paramref name="delta"/> (wrapping at ends).</summary>
    public void Move(int delta)
    {
        int count = _resultsEngine.SelectableRowCount;
        if (count <= 0) return;
        int cur = _resultsEngine.ActiveIndex;
        int next = cur < 0 ? (delta > 0 ? 0 : count - 1) : ((cur + delta) % count + count) % count;
        _resultsEngine.SetActive(next, EffectiveMotionLevel, animate: true);
        UpdateFooterHints();
        InvalidateSurface(_resultsSurfaceRef);
        InvalidateSurface(_footerSurfaceRef);
        UpdateClock();
    }

    /// <summary>Activates the current row or submits the typed question in Ask AI mode.</summary>
    public void PressEnter()
    {
        if (Billing && _mode == AiCommandPaletteMode.Ask)
        {
            if (_resultsEngine.ActiveRow is { } current) ActivateRow(current);
            return;
        }
        if (_mode == AiCommandPaletteMode.Ask && !string.IsNullOrWhiteSpace(_query))
        {
            StartAsk(_query.Trim());
            return;
        }
        if (_resultsEngine.ActiveRow is { } row)
        {
            ActivateRow(row);
        }
    }

    /// <summary>Tab: in Search switches to Ask AI (asking the typed query if any); in empty Ask AI returns to Search.</summary>
    public void PressTab()
    {
        if (_mode == AiCommandPaletteMode.Search)
        {
            string q = _query.Trim();
            SwitchMode(AiCommandPaletteMode.Ask, animate: true);
            if (q.Length > 0)
            {
                StartAsk(q);
            }
            return;
        }
        if (string.IsNullOrWhiteSpace(_query))
        {
            SwitchMode(AiCommandPaletteMode.Search, animate: true);
        }
    }

    /// <summary>Escape: in Ask AI goes back to Search; in Search with query clears query; in empty Search fires <see cref="OnCloseRequested"/>.</summary>
    public bool PressEscape()
    {
        if (_mode == AiCommandPaletteMode.Ask)
        {
            SwitchMode(AiCommandPaletteMode.Search, animate: true);
            return true;
        }
        if (!string.IsNullOrEmpty(_query))
        {
            SetQuery(string.Empty);
            return true;
        }
        OnCloseRequested?.Invoke();
        return true;
    }

    /// <summary>Copies the plain answer text (citations stripped) and triggers the 1.9 s Copy → Check morph.</summary>
    public void CopyAnswer()
    {
        if (_session is null || _session.State != AiCommandPaletteAnswerState.Done) return;
        string plain = AiCommandPaletteCitations.Plain(ShownAnswerText);
        _resultsEngine.TriggerCopyConfirm();
        if (OnCopyAnswer is null && Root?.Input.Clipboard is { } clipboard)
            _ = clipboard.SetTextAsync(plain);
        OnCopyAnswer?.Invoke(plain);
        Announce(EffectiveLabels.Copied);
        InvalidateSurface(_resultsSurfaceRef);
        UpdateClock();
    }

    /// <summary>Re-runs the current Ask AI question.</summary>
    public void RegenerateAnswer()
    {
        if (_session is null) return;
        StartAsk(_session.Question);
    }

    /// <summary>Stops the scripted walkthrough permanently.</summary>
    public void StopWalkthroughForGood()
    {
        if (_walkthroughStopped) return;
        _walkthroughStopped = true;
        if (_walkthroughScript is not null)
        {
            _walkthroughScript.Dispose();
            _walkthroughScript = null;
            _walkthroughUntil = null;
            _walkthroughWait = 0.0;
        }
        UpdateClock();
    }

    // ---- Lifecycle ----

    protected override void OnMount()
    {
        if (!_themeSubscribed)
        {
            ArcThemeManager.Changed += _onThemeChanged;
            _themeSubscribed = true;
        }
        SyncAllImperative();
        StartWalkthroughIfWanted();
        OnReady?.Invoke(this);
        UpdateClock();
    }

    protected override void OnUnmount()
    {
        if (_themeSubscribed)
        {
            ArcThemeManager.Changed -= _onThemeChanged;
            _themeSubscribed = false;
        }
        StopClock();
        CancelAsk();
        if (_walkthroughScript is not null)
        {
            _walkthroughScript.Dispose();
            _walkthroughScript = null;
        }
    }

    private void OnThemeChanged(ArcThemeState state)
    {
        if (!IsMounted) return;
        if (EffectiveMotionLevel != ArcMotionLevel.Full)
        {
            SettleAnimations();
        }
        SyncModeTabColors();
        InvalidateAllSurfaces();
        UpdateClock();
    }

    private void InitializeOnce()
    {
        if (_initialized) return;
        _initialized = true;
        _mode = Mode ?? DefaultMode;
        _query = Query ?? string.Empty;
        _resultsEngine.Compact = Billing;
        _footerEngine.Compact = Billing;
        _resultsEngine.SetModelName(ModelName);
        _footerEngine.SetModelName(ModelName);
        _inputGlyphEngine.SetMode(_mode, ArcMotionLevel.Off);
        _modePillEngine.SetMode(_mode, ArcMotionLevel.Off, animate: false);
        RefreshSearchEntries();
        RefreshQuestionEntries();
        _resultsEngine.SetView(_mode == AiCommandPaletteMode.Ask ? AiCommandPaletteView.Questions : AiCommandPaletteView.Search, ArcMotionLevel.Off, animate: false);
        UpdateFooterHints();
    }

    // ---- Mode & Search List Logic ----

    private void SwitchMode(AiCommandPaletteMode next, bool animate)
    {
        if (_mode == next) return;
        _mode = next;
        var motion = EffectiveMotionLevel;
        _inputGlyphEngine.SetMode(next, motion);
        _modePillEngine.SetMode(next, motion, animate);

        if (next == AiCommandPaletteMode.Ask)
        {
            _savedSearchQuery = _query;
            if (!Billing) _query = string.Empty;
            RefreshQuestionEntries();
            _resultsEngine.SetView(AiCommandPaletteView.Questions, motion, animate);
        }
        else
        {
            CancelAsk();
            if (!Billing) _query = _savedSearchQuery;
            RefreshSearchEntries();
            _resultsEngine.SetView(AiCommandPaletteView.Search, motion, animate);
        }

        SyncInputImperative();
        SyncModeTabColors();
        SyncRootAttributes();
        UpdateFooterHints();
        InvalidateAllSurfaces();
        OnModeChanged?.Invoke(next);
        UpdateClock();
    }

    private void RefreshSearchEntries()
    {
        var labels = EffectiveLabels;
        string q = _query.Trim();
        var groups = AiCommandPaletteSearch.Filter(EffectiveItems, _mode == AiCommandPaletteMode.Search ? q : string.Empty);
        var entries = new List<AiCommandPaletteResultsEngine.ListEntry>(16);

        bool titled = groups.Count > 1 || (groups.Count == 1 && groups[0].Group is not null);
        for (int g = 0; g < groups.Count; g++)
        {
            var (group, items) = groups[g];
            if (titled)
            {
                entries.Add(new AiCommandPaletteResultsEngine.ListEntry
                {
                    IsHeading = true,
                    Text = group ?? labels.DefaultGroup,
                });
            }
            for (int i = 0; i < items.Count; i++)
            {
                var item = items[i];
                entries.Add(new AiCommandPaletteResultsEngine.ListEntry
                {
                    Kind = AiCommandPaletteRowKind.Item,
                    Payload = item,
                    Icon = item.Icon ?? ArcIcons.Command,
                    Text = item.Label,
                    Meta = item.Meta,
                    Shortcut = item.Shortcut,
                    MatchSpans = q.Length > 0 ? AiCommandPaletteSearch.HighlightSpans(item.Label, q) : null,
                });
            }
        }

        if (q.Length > 0 && _mode == AiCommandPaletteMode.Search)
        {
            if (!Billing && groups.Count == 0)
            {
                entries.Add(new AiCommandPaletteResultsEngine.ListEntry
                {
                    IsEmpty = true,
                    Text = labels.NoResults(q),
                });
            }
            entries.Add(new AiCommandPaletteResultsEngine.ListEntry
            {
                IsHeading = true,
                Text = labels.AskGroup,
            });
            entries.Add(new AiCommandPaletteResultsEngine.ListEntry
            {
                Kind = AiCommandPaletteRowKind.AskQuery,
                Payload = q,
                Icon = ArcIcons.Sparkles,
                Text = labels.AskAbout(q),
                Shortcut = Billing ? "⇥" : "Tab",
                IsAccent = true,
            });
        }

        _resultsEngine.SetSearchEntries(entries, 0);
    }

    private void RefreshQuestionEntries()
    {
        var labels = EffectiveLabels;
        var questions = EffectiveQuestions;
        var entries = new List<AiCommandPaletteResultsEngine.ListEntry>(questions.Count + 2);
        if (Billing && !string.IsNullOrWhiteSpace(_query))
        {
            var q = _query.Trim();
            entries.Add(new()
            {
                Kind = AiCommandPaletteRowKind.AskQuery, Payload = q, Text = labels.AskAbout(q),
                Shortcut = "↵", Icon = ArcIcons.Sparkles, IsAccent = true,
            });
        }
        entries.Add(new() { IsHeading = true, Text = labels.SuggestedQuestions });
        for (int i = 0; i < questions.Count; i++)
        {
            entries.Add(new AiCommandPaletteResultsEngine.ListEntry
            {
                Kind = AiCommandPaletteRowKind.Question,
                Payload = questions[i],
                Icon = ArcIcons.MessageCircle,
                Text = questions[i],
            });
        }
        _resultsEngine.SetQuestionEntries(entries, 0);
    }

    private void ActivateRow(AiCommandPaletteResultsEngine.ListEntry row)
    {
        switch (row.Kind)
        {
            case AiCommandPaletteRowKind.Item when row.Payload is AiCommandPaletteItem item:
                if (Billing)
                {
                    ShowSimulatedNotice(item.Label + ", simulated");
                    Announce(item.Label + ". Simulated, nothing was opened.");
                }
                else _resultsEngine.ShowNotice("Ran: " + item.Label);
                InvalidateSurface(_resultsSurfaceRef);
                UpdateClock();
                OnItemInvoked?.Invoke(item);
                item.Execute?.Invoke();
                break;

            case AiCommandPaletteRowKind.AskQuery when row.Payload is string query:
                Ask(query);
                break;

            case AiCommandPaletteRowKind.Question when row.Payload is string question:
                StartAsk(question);
                break;

            case AiCommandPaletteRowKind.Action when row.Payload is AiCommandPaletteAction action:
                RunAction(action);
                break;

            case AiCommandPaletteRowKind.Retry:
                if (_session is { } session)
                {
                    StartAsk(session.Question, retry: true);
                }
                break;
        }
    }

    // ---- Ask AI Streaming & Actions Pipeline ----

    private void StartAsk(string question, bool retry = false)
    {
        CancelAsk();
        var session = new AskSession
        {
            Question = question,
            Cts = new CancellationTokenSource(),
            Pace = new Random(question.Length * 31 + 7),
            FailSimulation = !retry && Simulation?.SimulateFailures == true,

        };
        _session = session;

        if (Billing || !string.IsNullOrEmpty(_query))
        {
            _query = Billing ? question : string.Empty;
            SyncInputImperative();
        }

        _resultsEngine.BeginAnswer(question);
        _resultsEngine.ResponseTime = null;
        _resultsEngine.SetView(AiCommandPaletteView.Answer, EffectiveMotionLevel, animate: true);
        Announce(EffectiveLabels.Asking(question));
        SyncRootAttributes();
        UpdateFooterHints();
        InvalidateAllSurfaces();

        if (Responder is { } responder)
        {
            RunAsyncResponder(session, responder);
        }
        else if (AnswerProvider is { } provider)
        {
            string text;
            try
            {
                text = provider(question) ?? DefaultAnswer;
            }
            catch (Exception ex)
            {
                FailAsk(session, ex.Message);
                return;
            }
            session.Sources.AddRange(s_defaultSources);
            _resultsEngine.SetSources(session.Sources, EffectiveMotionLevel);
            session.Actions.AddRange(s_defaultActions);
            session.Words.Push(text);
            session.Words.Complete();
            session.ResponderDone = true;
            if (Root?.Clock is null)
            {
                DrainWordsImmediate(session);
            }
        }
        else
        {
            // Deterministic clock-driven simulation (works with Simulation or built-in default workspace!)
            var sim = Simulation ?? AiCommandPaletteSimulation.CreateDefault();
            var picked = sim.Pick(question);
            session.SimAnswer = picked;
            session.SimPhase = SimAskPhase.Searching;
            session.SimTimer = 0.0;
            if (picked is not null)
            {
                session.SimText = (picked.Text ?? string.Empty).Replace(
                    "{question}", question.Trim().TrimEnd('?'), StringComparison.Ordinal);
                session.SimChunkRng = new Random(session.SimText.Length);
            }
            if (Root?.Clock is null)
            {
                if (session.FailSimulation) FailAsk(session, SimulationError);
                else CompleteSimulationImmediate(session);
            }
        }

        UpdateClock();
    }

    private async void RunAsyncResponder(AskSession session, Func<AiCommandPaletteAskContext, Task<AiCommandPaletteAnswer?>> responder)
    {
        var token = session.Cts.Token;
        var ctx = new AiCommandPaletteAskContext(
            session.Question,
            token,
            text =>
            {
                if (!ReferenceEquals(_session, session) || token.IsCancellationRequested || string.IsNullOrEmpty(text)) return;
                session.Appended = true;
                session.Words.Push(text);
                UpdateClock();
            },
            sources =>
            {
                if (!ReferenceEquals(_session, session) || token.IsCancellationRequested) return;
                session.Sources.Clear();
                session.Sources.AddRange(sources);
                _resultsEngine.SetSources(session.Sources, EffectiveMotionLevel);
                InvalidateSurface(_resultsSurfaceRef);
                UpdateClock();
            });

        try
        {
            var answer = await responder(ctx);
            if (!ReferenceEquals(_session, session) || token.IsCancellationRequested) return;
            if (answer?.Sources is { Count: > 0 } srcs && session.Sources.Count == 0)
            {
                session.Sources.AddRange(srcs);
                _resultsEngine.SetSources(session.Sources, EffectiveMotionLevel);
            }
            if (!session.Appended && !string.IsNullOrEmpty(answer?.Text))
            {
                session.Words.Push(answer.Text);
            }
            if (answer?.Actions is { Count: > 0 } acts)
            {
                session.Actions.AddRange(acts);
            }
            session.ResponderDone = true;
            session.Words.Complete();
            if (session.Words.IsDrained)
            {
                FinishAsk(session);
            }
            else if (Root?.Clock is null)
            {
                DrainWordsImmediate(session);
            }
            InvalidateSurface(_resultsSurfaceRef);
            UpdateClock();
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested)
        {
            // Cancelled by user
        }
        catch (Exception ex)
        {
            if (ReferenceEquals(_session, session) && !token.IsCancellationRequested)
            {
                FailAsk(session, ex.Message);
            }
        }
    }

    private void CancelAsk()
    {
        if (_session is not { } session) return;
        _session = null;
        try { session.Cts.Cancel(); } catch { /* ignore */ }
        session.Cts.Dispose();
    }

    private const string SimulationError = "The model didn't respond within 30s. Simulated failure, try again.";

    private void StepSimulationAsk(AskSession session, double dt)
    {
        if (session.SimPhase == SimAskPhase.None) return;
        session.SimTimer += dt;
        session.Seconds += dt;
        if (Billing)
        {
            StepBillingResponse(session);
            return;
        }
        if (session.FailSimulation && session.Seconds >= .8)
        {
            FailAsk(session, SimulationError);
            return;
        }

        switch (session.SimPhase)
        {
            case SimAskPhase.Searching:
                if (session.SimTimer >= AiCommandPaletteTokens.SimSearchDelaySec)
                {
                    session.SimTimer = 0.0;
                    if (session.SimAnswer is null)
                    {
                        session.SimPhase = SimAskPhase.None;
                        session.ResponderDone = true;
                        session.Words.Complete();
                        FinishAsk(session);
                        return;
                    }
                    if (session.SimAnswer.Sources is { Count: > 0 } srcs)
                    {
                        session.Sources.Clear();
                        session.Sources.AddRange(srcs);
                        _resultsEngine.SetSources(session.Sources, EffectiveMotionLevel);
                    }
                    session.SimPhase = SimAskPhase.SourcesHold;
                }
                break;

            case SimAskPhase.SourcesHold:
                if (session.SimTimer >= AiCommandPaletteTokens.SimSourcesHoldSec)
                {
                    session.SimTimer = 0.0;
                    session.SimPhase = SimAskPhase.StreamingChunks;
                }
                break;

            case SimAskPhase.StreamingChunks:
                while (session.SimTimer >= AiCommandPaletteTokens.SimChunkIntervalSec)
                {
                    session.SimTimer -= AiCommandPaletteTokens.SimChunkIntervalSec;
                    if (session.SimTextIndex < session.SimText.Length)
                    {
                        int size = Math.Min(session.SimText.Length - session.SimTextIndex, 6 + session.SimChunkRng.Next(18));
                        session.Words.Push(session.SimText.Substring(session.SimTextIndex, size));
                        session.SimTextIndex += size;
                    }
                    else
                    {
                        session.SimPhase = SimAskPhase.None;
                        BuildSimulatedActions(session);
                        session.ResponderDone = true;
                        session.Words.Complete();
                        break;
                    }
                }
                break;
        }
    }

    private void BuildSimulatedActions(AskSession session)
    {
        if (session.SimAnswer?.Actions is not { Count: > 0 } simActs) return;
        string simMeta = EffectiveLabels.Simulated;
        for (int i = 0; i < simActs.Count; i++)
        {
            var sa = simActs[i];
            session.Actions.Add(new AiCommandPaletteAction(sa.Id, sa.Label, sa.Result)
            {
                Meta = sa.Meta,
                Mark = sa.Mark,
                DoneMeta = Billing ? sa.Id switch
                {
                    "notion" or "owners" => "Simulated, no page was opened",
                    "csv" => "Simulated, no file was downloaded",
                    _ => simMeta,
                } : simMeta,
                RunningLabel = Billing ? sa.Id switch
                {
                    "linear" => "Creating issue", "notion" => "Opening runbook", "slack" => "Posting summary",
                    "csv" => "Exporting invoices", "remind" => "Sending reminders", "message" => "Messaging Priya",
                    "owners" => "Opening CODEOWNERS", _ => "Posting question",
                } : null,
            });
        }
    }

    private void CompleteSimulationImmediate(AskSession session)
    {
        session.SimPhase = SimAskPhase.None;
        if (session.SimAnswer is not null)
        {
            if (session.SimAnswer.Sources is { Count: > 0 } srcs)
            {
                session.Sources.AddRange(srcs);
                _resultsEngine.SetSources(session.Sources, ArcMotionLevel.Off);
            }
            if (!string.IsNullOrEmpty(session.SimText))
            {
                session.Words.Push(session.SimText);
            }
            BuildSimulatedActions(session);
        }
        session.ResponderDone = true;
        session.Words.Complete();
        DrainWordsImmediate(session);
    }

    private void DrainWordsImmediate(AskSession session)
    {
        var all = session.Words.Take(int.MaxValue);
        if (all.Count > 0)
        {
            session.State = AiCommandPaletteAnswerState.Streaming;
            _resultsEngine.SetAnswerState(AiCommandPaletteAnswerState.Streaming);
            session.Shown.AddRange(all);
            _resultsEngine.AppendWords(all, ArcMotionLevel.Off);
        }
        FinishAsk(session);
    }

    private bool StepWordReveal(AskSession session, double dt, ArcMotionLevel level)
    {
        if (session.State is AiCommandPaletteAnswerState.Done or AiCommandPaletteAnswerState.Failed)
            return false;

        if (session.Words.IsDrained)
        {
            FinishAsk(session);
            return true;
        }
        if (session.Words.Count == 0)
            return false;

        double interval = level == ArcMotionLevel.Full
            ? AiCommandPaletteTokens.RevealIntervalSec
            : AiCommandPaletteTokens.ReducedRevealIntervalSec;
        session.RevealTimer += dt;
        if (session.RevealTimer < interval)
            return false;

        session.RevealTimer -= interval;
        int count = level == ArcMotionLevel.Full ? 3 + session.Pace.Next(5) : AiCommandPaletteTokens.ReducedRevealWords;
        var batch = session.Words.Take(count);
        if (batch.Count > 0)
        {
            if (session.State == AiCommandPaletteAnswerState.Thinking)
            {
                session.State = AiCommandPaletteAnswerState.Streaming;
                _resultsEngine.SetAnswerState(AiCommandPaletteAnswerState.Streaming);
                SyncRootAttributes();
            }
            session.Shown.AddRange(batch);
            _resultsEngine.AppendWords(batch, level);
        }

        if (session.Words.IsDrained)
        {
            FinishAsk(session);
        }
        return true;
    }

    private void FinishAsk(AskSession session)
    {
        if (session.State is AiCommandPaletteAnswerState.Done or AiCommandPaletteAnswerState.Failed) return;
        session.State = AiCommandPaletteAnswerState.Done;
        _resultsEngine.SetAnswerState(AiCommandPaletteAnswerState.Done);
        RebuildActionEntries(session, animateIn: true);
        SyncRootAttributes();
        UpdateFooterHints();
        Announce(AiCommandPaletteCitations.Plain(ShownAnswerText));
        InvalidateSurface(_resultsSurfaceRef);
        InvalidateSurface(_footerSurfaceRef);
    }

    private void FailAsk(AskSession session, string message)
    {
        session.State = AiCommandPaletteAnswerState.Failed;
        session.Error = message;
        session.SimPhase = SimAskPhase.None;
        _resultsEngine.SetAnswerState(AiCommandPaletteAnswerState.Failed, message);
        RebuildActionEntries(session, animateIn: false);
        SyncRootAttributes();
        UpdateFooterHints();
        Announce(EffectiveLabels.AnswerFailed + ". " + message);
        InvalidateSurface(_resultsSurfaceRef);
        InvalidateSurface(_footerSurfaceRef);
        UpdateClock();
    }

    private void RebuildActionEntries(AskSession session, bool animateIn)
    {
        var labels = EffectiveLabels;
        var entries = new List<AiCommandPaletteResultsEngine.ListEntry>(session.Actions.Count + 1);
        if (session.State == AiCommandPaletteAnswerState.Failed)
        {
            entries.Add(new AiCommandPaletteResultsEngine.ListEntry
            {
                Kind = AiCommandPaletteRowKind.Retry,
                Icon = ArcIcons.RotateCcw,
                Text = labels.Retry,
                Shortcut = "↵",
            });
        }
        else if (session.State == AiCommandPaletteAnswerState.Done && session.Actions.Count > 0)
        {
            entries.Add(new AiCommandPaletteResultsEngine.ListEntry
            {
                IsHeading = true,
                Text = labels.SuggestedActions,
            });
            for (int i = 0; i < session.Actions.Count; i++)
            {
                var act = session.Actions[i];
                var state = session.ActionStates.GetValueOrDefault(act, AiCommandPaletteActionState.Idle);
                entries.Add(new AiCommandPaletteResultsEngine.ListEntry
                {
                    Kind = AiCommandPaletteRowKind.Action,
                    Payload = act,
                    Icon = act.Mark ?? ArcIcons.ArrowRight,
                    Text = state == AiCommandPaletteActionState.Done ? act.DoneLabel : act.Label,
                    Meta = state == AiCommandPaletteActionState.Done ? (act.DoneMeta ?? act.Meta) : act.Meta,
                    ActionState = state,
                });
            }
        }
        _resultsEngine.SetActionEntries(entries, entries.Count > 0 ? 0 : -1, EffectiveMotionLevel, animateIn);
    }

    private async void RunAction(AiCommandPaletteAction action)
    {
        if (_session is not { } session) return;
        var cur = session.ActionStates.GetValueOrDefault(action, AiCommandPaletteActionState.Idle);
        if (cur is AiCommandPaletteActionState.Running or AiCommandPaletteActionState.Done) return;

        var labels = EffectiveLabels;
        var motion = EffectiveMotionLevel;
        session.ActionStates[action] = AiCommandPaletteActionState.Running;
        _resultsEngine.UpdateActionRow(action, AiCommandPaletteActionState.Running,
            action.RunningLabel ?? labels.Running(action.Label), action.Meta, motion);
        UpdateFooterHints();
        InvalidateSurface(_resultsSurfaceRef);
        InvalidateSurface(_footerSurfaceRef);
        UpdateClock();

        if (action.Run is { } run)
        {
            var token = session.Cts.Token;
            try
            {
                string? result = await run(token);
                if (token.IsCancellationRequested || !ReferenceEquals(_session, session)) return;
                CompleteAction(session, action, result ?? action.DoneLabel ?? labels.Done);
            }
            catch (OperationCanceledException) when (token.IsCancellationRequested)
            {
                // Cancelled
            }
            catch
            {
                if (!ReferenceEquals(_session, session) || token.IsCancellationRequested) return;
                string failed = action.ErrorLabel ?? labels.ActionFailed;
                session.ActionStates[action] = AiCommandPaletteActionState.Failed;
                _resultsEngine.UpdateActionRow(action, AiCommandPaletteActionState.Failed, failed, action.Meta, EffectiveMotionLevel);
                Announce(action.Label + ": " + failed);
                UpdateFooterHints();
                InvalidateSurface(_resultsSurfaceRef);
                InvalidateSurface(_footerSurfaceRef);
                UpdateClock();
            }
        }
        else if (Root?.Clock is not null)
        {
            // Clock-driven 1.1s simulated run (deterministic in tests!)
            if (Simulation?.SimulateFailures == true && session.AttemptedActions.Add(action.Id))
                session.FailActions.Add(action.Id);
            session.SimActionRemaining[action] = Billing
                ? action.Id is "notion" or "owners" ? .65 : 1.0
                : AiCommandPaletteTokens.SimActionRunSec;
            UpdateClock();
        }
        else
        {
            CompleteAction(session, action, action.DoneLabel ?? labels.Done);
        }
    }

    private void CompleteAction(AskSession session, AiCommandPaletteAction action, string doneLabel)
    {
        session.ActionStates[action] = AiCommandPaletteActionState.Done;
        string? doneMeta = action.DoneMeta ?? action.Meta;
        _resultsEngine.UpdateActionRow(action, AiCommandPaletteActionState.Done, doneLabel, doneMeta, EffectiveMotionLevel);
        Announce(string.IsNullOrEmpty(action.DoneMeta) ? doneLabel : doneLabel + ". " + action.DoneMeta);
        UpdateFooterHints();
        InvalidateSurface(_resultsSurfaceRef);
        InvalidateSurface(_footerSurfaceRef);
        OnActionCompleted?.Invoke(action);
        OnActionCompletedDetail?.Invoke(action, doneLabel);
        UpdateClock();
    }

    private bool StepSimulatedActions(AskSession session, double dt)
    {
        if (session.SimActionRemaining.Count == 0) return false;
        List<AiCommandPaletteAction>? finished = null;
        var keys = new List<AiCommandPaletteAction>(session.SimActionRemaining.Keys);
        for (int i = 0; i < keys.Count; i++)
        {
            var act = keys[i];
            double rem = session.SimActionRemaining[act] - dt;
            if (rem <= 0.0)
            {
                session.SimActionRemaining.Remove(act);
                finished ??= new List<AiCommandPaletteAction>(2);
                finished.Add(act);
            }
            else
            {
                session.SimActionRemaining[act] = rem;
            }
        }
        if (finished is not null)
        {
            var labels = EffectiveLabels;
            for (int i = 0; i < finished.Count; i++)
            {
                var act = finished[i];
                if (session.FailActions.Remove(act.Id))
                {
                    string failure = act.Id switch
                    {
                        "linear" => "Couldn't create the issue",
                        "notion" => "Couldn't open the runbook",
                        "slack" => "Couldn't post the summary",
                        _ => act.ErrorLabel ?? labels.ActionFailed,
                    };
                    const string retry = "Press Enter to try again";
                    session.ActionStates[act] = AiCommandPaletteActionState.Failed;
                    _resultsEngine.UpdateActionRow(act, AiCommandPaletteActionState.Failed, failure, retry, EffectiveMotionLevel);
                    Announce(failure + ". " + retry + ".");
                    UpdateFooterHints();
                    InvalidateSurface(_footerSurfaceRef);
                }
                else CompleteAction(session, act, act.DoneLabel ?? labels.Done);
            }
        }
        return true;
    }

    // ---- Looping Walkthrough Script (clock-driven, stops on real user input) ----

    private void StartWalkthroughIfWanted()
    {
        if (AutoPlay != true || _walkthroughStopped || EffectiveMotionLevel != ArcMotionLevel.Full)
            return;
        if (_walkthroughScript is not null) return;
        _walkthroughScript = WalkthroughScript().GetEnumerator();
        _walkthroughWait = 0.0;
        _walkthroughUntil = null;
    }

    private void StepWalkthrough(double dt)
    {
        if (_walkthroughScript is null || _walkthroughStopped || EffectiveMotionLevel != ArcMotionLevel.Full)
            return;

        if (_walkthroughUntil is { } until)
        {
            _walkthroughUntilLeft -= dt;
            if (!until() && _walkthroughUntilLeft > 0.0) return;
            _walkthroughUntil = null;
        }

        _walkthroughWait -= dt;
        while (_walkthroughWait <= 0.0 && _walkthroughUntil is null && _walkthroughScript is not null)
        {
            if (!_walkthroughScript.MoveNext())
            {
                _walkthroughScript.Dispose();
                _walkthroughScript = WalkthroughScript().GetEnumerator();
                Scripted(Reset);
                continue;
            }
            switch (_walkthroughScript.Current)
            {
                case double wait:
                    _walkthroughWait += wait;
                    break;
                case Func<bool> cond:
                    _walkthroughUntil = cond;
                    _walkthroughUntilLeft = 15.0;
                    break;
            }
        }
    }

    private void Scripted(Action action)
    {
        _isScripted = true;
        try { action(); }
        finally { _isScripted = false; }
    }

    private IEnumerable<object> WalkthroughScript()
    {
        if (Billing)
        {
            foreach (object step in BillingWalkthrough()) yield return step;
            yield break;
        }
        yield return 1.2;
        string? search = Simulation?.SearchQuery ?? "bill";
        if (!string.IsNullOrEmpty(search))
        {
            for (int i = 0; i < search.Length; i++)
            {
                char ch = search[i];
                Scripted(() => SetQuery(_query + ch));
                yield return 0.12;
            }
            yield return 0.9;
            Scripted(() => Move(1));
            yield return 0.8;
            Scripted(() => PressEscape());
            yield return 0.7;
        }
        Scripted(PressTab);
        yield return 1.1;
        Scripted(() => Move(1));
        yield return 0.6;
        Scripted(() => Move(-1));
        yield return 0.6;

        var questions = EffectiveQuestions;
        if (questions.Count == 0)
        {
            yield return 2.4;
            Scripted(() => PressEscape());
            yield return 1.4;
            yield break;
        }

        string q0 = questions[0];
        for (int i = 0; i < q0.Length; i++)
        {
            char ch = q0[i];
            Scripted(() => SetQuery(_query + ch));
            yield return 0.035;
        }
        yield return 0.5;
        Scripted(PressEnter);
        yield return (Func<bool>)(() => AnswerState is AiCommandPaletteAnswerState.Done or AiCommandPaletteAnswerState.Failed);
        yield return 1.4;
        Scripted(PressEnter);
        yield return (Func<bool>)(() => _session is null || _session.SimActionRemaining.Count == 0);
        yield return 2.4;
        Scripted(() => PressEscape());
        yield return 1.4;
    }

    // ---- Single UIClock Loop (0 idle timers!) ----

    private bool NeedsClock()
    {
        if (!IsMounted) return false;
        var motion = EffectiveMotionLevel;
        if (_walkthroughScript is not null && !_walkthroughStopped && motion == ArcMotionLevel.Full) return true;
        if (_session is { } s)
        {
            if (s.SimPhase != SimAskPhase.None) return true;
            if (s.SimActionRemaining.Count > 0) return true;
            if (s.State is AiCommandPaletteAnswerState.Thinking or AiCommandPaletteAnswerState.Streaming)
            {
                if (s.Words.Count > 0 || s.Words.IsDrained) return true;
            }
        }
        if (_inputGlyphEngine.IsAnimating(motion)) return true;
        if (_modePillEngine.IsAnimating(motion)) return true;
        if (_resultsEngine.IsAnimating(motion)) return true;
        if (_footerEngine.IsAnimating(motion)) return true;
        return false;
    }

    private void UpdateClock()
    {
        if (!IsMounted)
        {
            StopClock();
            return;
        }
        if (NeedsClock())
        {
            if (_frameTimer is null && Root?.Clock is { } clock)
            {
                _lastClock = clock.Now;
                _hasClock = true;
                _frameTimer = clock.Schedule(s_frameInterval, _stepFrameAction);
            }
        }
        else
        {
            StopClock();
        }
    }

    private void StopClock()
    {
        _viewport?.Cancel();
        _frameTimer?.Dispose();
        _frameTimer = null;
        _hasClock = false;
    }

    private void StepFrame()
    {
        _frameTimer = null;
        if (!IsMounted || Root?.Clock is not { } clock) return;
        if (!DemoViewport.Enabled && _walkthroughScript is not null && !_walkthroughStopped && AiVisibleTimer.WaitIfHidden(_rootRef, _stepFrameAction, out _frameTimer))
        {
            _hasClock = false;
            return;
        }

        if (DemoViewport.Enabled && IsWalkthroughActive && _session is null &&
            (_viewport ??= new(_rootRef, UpdateClock)).WaitIfHidden(Root))
            return;

        var now = clock.Now;
        double dt = _hasClock ? Math.Clamp((now - _lastClock).TotalSeconds, 0.0, 0.1) : 0.016;
        _lastClock = now;
        _hasClock = true;

        var motion = EffectiveMotionLevel;

        if (_walkthroughScript is not null && !_walkthroughStopped && motion == ArcMotionLevel.Full)
        {
            StepWalkthrough(dt);
        }

        bool resultsDirty = false;
        if (_session is { } s)
        {
            if (s.SimPhase != SimAskPhase.None)
            {
                StepSimulationAsk(s, dt);
                resultsDirty = true;
            }
            if (StepWordReveal(s, dt, motion))
            {
                resultsDirty = true;
            }
            if (StepSimulatedActions(s, dt))
            {
                resultsDirty = true;
            }
        }

        if (_inputGlyphEngine.Step(dt, motion)) InvalidateSurface(_inputGlyphRef);
        if (_modePillEngine.Step(dt, motion)) InvalidateSurface(_modePillRef);
        if (_resultsEngine.Step(dt, motion) || resultsDirty) InvalidateSurface(_resultsSurfaceRef);
        if (Billing && _footerEngine.SetNotice(_resultsEngine.CompactNotice)) InvalidateSurface(_footerSurfaceRef);
        if (_footerEngine.Step(dt, motion)) InvalidateSurface(_footerSurfaceRef);

        if (NeedsClock() && _frameTimer is null)
        {
            _frameTimer = clock.Schedule(s_frameInterval, _stepFrameAction);
        }
    }

    private void SettleAnimations()
    {
        _inputGlyphEngine.Step(10.0, ArcMotionLevel.Off);
        _modePillEngine.Step(10.0, ArcMotionLevel.Off);
        _resultsEngine.Step(10.0, ArcMotionLevel.Off);
        _footerEngine.Step(10.0, ArcMotionLevel.Off);
    }

    // ---- Footer Hints & Imperative DOM Sync (0 DOM Rebuilds) ----

    private void UpdateFooterHints()
    {
        var labels = EffectiveLabels;
        var hints = new List<(string Keys, string Label)>(4);
        int rows = _resultsEngine.SelectableRowCount;
        var active = _resultsEngine.ActiveRow;
        bool typed = !string.IsNullOrWhiteSpace(_query);

        if (Billing)
        {
            if (!_isNarrow) hints.Add(("↑ ↓", labels.HintNavigate));
            bool search = _mode == AiCommandPaletteMode.Search;
            string enter = search ? labels.HintOpen : _session is null ? labels.HintAsk :
                _session.State == AiCommandPaletteAnswerState.Failed ? labels.HintRetry : labels.HintRun;
            hints.Add(("↵", enter));
            hints.Add(search ? ("⇥", labels.HintAskAi) : ("Esc", labels.HintBack));
        }
        else if (_mode == AiCommandPaletteMode.Search)
        {
            if (rows > 1 && !_isNarrow) hints.Add(("↑ ↓", labels.HintNavigate));
            if (active is not null)
            {
                hints.Add(("↵", active.Kind == AiCommandPaletteRowKind.AskQuery ? labels.HintAsk : labels.HintOpen));
            }
            hints.Add(("Tab", labels.HintAskAi));
            hints.Add(("Esc", typed ? labels.HintClear : labels.HintClose));
        }
        else
        {
            if (typed)
            {
                hints.Add(("↵", labels.HintAsk));
            }
            else
            {
                if (rows > 1 && !_isNarrow) hints.Add(("↑ ↓", labels.HintNavigate));
                if (active is not null && ActiveIsActionable(active))
                {
                    hints.Add(("↵", active.Kind switch
                    {
                        AiCommandPaletteRowKind.Question => labels.HintAsk,
                        AiCommandPaletteRowKind.Retry => labels.HintRetry,
                        AiCommandPaletteRowKind.Action when active.ActionState == AiCommandPaletteActionState.Failed => labels.HintRetry,
                        _ => labels.HintRun,
                    }));
                }
                hints.Add(("Tab", labels.HintSearch));
            }
            hints.Add(("Esc", labels.HintBack));
        }

        var sb = new StringBuilder();
        for (int i = 0; i < hints.Count; i++)
        {
            if (i > 0) sb.Append('|');
            sb.Append(hints[i].Keys).Append(':').Append(hints[i].Label);
        }
        _footerEngine.SetHints(hints, sb.ToString(), EffectiveMotionLevel);
    }

    private static bool ActiveIsActionable(AiCommandPaletteResultsEngine.ListEntry row)
        => row.Kind != AiCommandPaletteRowKind.Action
            || row.ActionState is AiCommandPaletteActionState.Idle or AiCommandPaletteActionState.Failed;

    private void SyncAllImperative()
    {
        SyncInputImperative();
        SyncModeTabColors();
        SyncRootAttributes();
        InvalidateAllSurfaces();
    }

    private void SyncInputImperative()
    {
        if (_inputRef.Current is not { } inp) return;
        if (Billing) _editor?.Refresh();
        var labels = EffectiveLabels;
        inp.SetAttributeOverride("placeholder", _mode == AiCommandPaletteMode.Ask ? labels.AskPlaceholder : labels.SearchPlaceholder);
        ArcSpecialAiParts.SyncInput(inp, _query);
        inp.SetAttributeOverride("data-value", _query);
    }

    private void SyncModeTabColors()
    {
        var tokens = ArcThemeManager.PeekTokens();
        string fgCss = ArcSpecialAiParts.CssColor(Billing ? PaletteTokens.Accent : tokens.Foreground);
        string mutedCss = ArcSpecialAiParts.CssColor(tokens.TextMuted);
        if (_searchBtnRef.Current is { } sBtn)
        {
            sBtn.SetStyleOverride("color", _mode == AiCommandPaletteMode.Search ? fgCss : mutedCss);
            sBtn.SetAttributeOverride("aria-pressed", _mode == AiCommandPaletteMode.Search ? "true" : "false");
        }
        if (_askBtnRef.Current is { } aBtn)
        {
            aBtn.SetStyleOverride("color", _mode == AiCommandPaletteMode.Ask ? fgCss : mutedCss);
            aBtn.SetAttributeOverride("aria-pressed", _mode == AiCommandPaletteMode.Ask ? "true" : "false");
        }
    }

    private void SyncRootAttributes()
    {
        if (_rootRef.Current is not { } root) return;
        root.SetAttributeOverride("data-mode", _mode == AiCommandPaletteMode.Ask ? "ask" : "search");
        root.SetAttributeOverride("data-view", _resultsEngine.View.ToString().ToLowerInvariant());
        if (_session is { } s)
        {
            root.SetAttributeOverride("data-answer-state", s.State.ToString().ToLowerInvariant());
        }
        else
        {
            root.SetAttributeOverride("data-answer-state", "idle");
        }
    }

    private void Announce(string text)
    {
        if (string.IsNullOrEmpty(text) || string.Equals(text, _lastAnnouncement, StringComparison.Ordinal)) return;
        _lastAnnouncement = text;
        _announcerRef.Current?.SetAttributeOverride("data-announcement", text);
    }

    private static void InvalidateSurface(Ref<Element> surfaceRef)
    {
        if (surfaceRef.Current is DrawingSurfaceElement el)
        {
            el.InvalidatePaint();
        }
    }

    private void InvalidateAllSurfaces()
    {
        InvalidateSurface(_inputGlyphRef);
        InvalidateSurface(_modePillRef);
        InvalidateSurface(_resultsSurfaceRef);
        InvalidateSurface(_footerSurfaceRef);
    }

    // ---- Surface Paint Callbacks ----

    private void PaintInputGlyph(DrawingSurfacePaintContext ctx)
        => _inputGlyphEngine.Paint(ctx.DrawingContext, ctx.ContentBox, PaletteTokens, Billing);

    private void PaintModePill(DrawingSurfacePaintContext ctx)
    {
        var state = ArcThemeManager.Peek();
        _modePillEngine.Paint(ctx.DrawingContext, ctx.ContentBox, ArcThemeManager.PeekTokens(), state.Appearance == ArcAppearance.Dark);
    }

    private void PaintResults(DrawingSurfacePaintContext ctx)
    {
        var state = ArcThemeManager.Peek();
        _resultsEngine.Paint(ctx.DrawingContext, ctx.ContentBox, ctx.TextEngine,
            PaletteTokens, state.Appearance == ArcAppearance.Dark, EffectiveMotionLevel, EffectiveLabels);
    }

    private void PaintFooter(DrawingSurfacePaintContext ctx)
    {
        var state = ArcThemeManager.Peek();
        bool narrow = ctx.ContentBox.Width > 1f && ctx.ContentBox.Width < AiCommandPaletteTokens.NarrowWidth;
        if (narrow != _isNarrow)
        {
            _isNarrow = narrow;
            UpdateFooterHints();
        }
        _footerEngine.Paint(ctx.DrawingContext, ctx.ContentBox, ctx.TextEngine,
            ArcThemeManager.PeekTokens(), state.Appearance == ArcAppearance.Dark);
    }

    // ---- Pointer Interaction on Results Surface ----

    private void HandleResultsPointerMove(PointerEvent e)
    {
        if (_resultsSurfaceRef.Current is not { } el || !el.BoundingRect.IsFinite) return;
        var hit = _resultsEngine.HitTest(new Point(e.Position.X - el.BoundingRect.X, e.Position.Y - el.BoundingRect.Y));
        bool dirty = false;

        int partner = hit.Kind is AiCommandPaletteHitKind.SourceChip or AiCommandPaletteHitKind.Citation
            ? hit.Index + 1
            : 0;
        dirty |= _resultsEngine.SetPartner(partner);
        dirty |= _resultsEngine.SetHeaderHover(
            hit.Kind == AiCommandPaletteHitKind.CopyAnswer,
            hit.Kind == AiCommandPaletteHitKind.RegenerateAnswer);

        if (hit.Kind == AiCommandPaletteHitKind.Row && hit.Index != _resultsEngine.ActiveIndex)
        {
            _resultsEngine.SetActive(hit.Index, EffectiveMotionLevel, animate: true);
            UpdateFooterHints();
            InvalidateSurface(_footerSurfaceRef);
            dirty = true;
        }

        if (dirty)
        {
            InvalidateSurface(_resultsSurfaceRef);
            UpdateClock();
        }
    }

    private void HandleResultsPointerLeave()
    {
        bool dirty = _resultsEngine.SetPartner(0) | _resultsEngine.SetHeaderHover(false, false);
        if (dirty)
        {
            InvalidateSurface(_resultsSurfaceRef);
        }
    }

    private void HandleResultsPointerDown(PointerEvent e)
    {
        if (Billing)
        {
            // The default pointer action would blur the input after this handler,
            // so Enter could no longer retry the selected result.
            e.PreventDefault();
            _inputRef.Current?.Focus();
        }
        if (!_isScripted) StopWalkthroughForGood();
        if (_resultsSurfaceRef.Current is not { } el || !el.BoundingRect.IsFinite) return;
        var hit = _resultsEngine.HitTest(new Point(e.Position.X - el.BoundingRect.X, e.Position.Y - el.BoundingRect.Y));
        switch (hit.Kind)
        {
            case AiCommandPaletteHitKind.Row:
                _resultsEngine.SetActive(hit.Index, EffectiveMotionLevel, animate: true);
                if (_resultsEngine.GetRowAt(hit.Index) is { } row)
                {
                    ActivateRow(row);
                }
                break;

            case AiCommandPaletteHitKind.SourceChip:
                if (_resultsEngine.GetSourceAt(hit.Index) is { } chipSrc)
                {
                    SelectSource(chipSrc, false);
                }
                break;

            case AiCommandPaletteHitKind.Citation:
                if (_resultsEngine.GetSourceAt(hit.Index) is { } citSrc)
                {
                    SelectSource(citSrc, true);
                }
                break;

            case AiCommandPaletteHitKind.CopyAnswer:
                CopyAnswer();
                break;

            case AiCommandPaletteHitKind.RegenerateAnswer:
                RegenerateAnswer();
                break;
        }
    }

    private UIInput BuildInput()
    {
        var labels = EffectiveLabels;
        var input = new UIInput
        {
            Ref = _inputRef,
            Value = _query,
            Placeholder = _mode == AiCommandPaletteMode.Ask ? labels.AskPlaceholder : labels.SearchPlaceholder,
            AriaLabel = labels.PaletteName,
            Class = Billing ? "h-10 min-w-0 flex-1 bg-transparent text-[13px] text-foreground placeholder:text-secondary outline-none"
                : "h-10 min-w-0 flex-1 bg-transparent text-sm text-foreground placeholder:text-muted outline-none",
            OnInput = e =>
            {
                if (!_isScripted) StopWalkthroughForGood();
                if (Billing)
                {
                    SetQuery(e.Value);
                    return;
                }
                _query = e.Value ?? string.Empty;
                if (_mode == AiCommandPaletteMode.Search)
                {
                    RefreshSearchEntries();
                }
                UpdateFooterHints();
                InvalidateSurface(_resultsSurfaceRef);
                InvalidateSurface(_footerSurfaceRef);
                UpdateClock();
            },
            OnSubmit = _ =>
            {
                if (!_isScripted) StopWalkthroughForGood();
                PressEnter();
            },
            OnKeyDown = e =>
            {
                if (!_isScripted) StopWalkthroughForGood();
                if (e.Modifiers != KeyModifiers.None) return;

                if (e.PhysicalKey == PhysicalKey.ArrowDown || string.Equals(e.Key, "ArrowDown", StringComparison.Ordinal))
                {
                    e.PreventDefault();
                    Move(1);
                }
                else if (e.PhysicalKey == PhysicalKey.ArrowUp || string.Equals(e.Key, "ArrowUp", StringComparison.Ordinal))
                {
                    e.PreventDefault();
                    Move(-1);
                }
                else if (e.PhysicalKey == PhysicalKey.Enter || string.Equals(e.Key, "Enter", StringComparison.Ordinal))
                {
                    e.PreventDefault();
                    PressEnter();
                }
                else if (e.PhysicalKey == PhysicalKey.Tab || string.Equals(e.Key, "Tab", StringComparison.Ordinal))
                {
                    e.PreventDefault();
                    PressTab();
                }
                else if (e.PhysicalKey == PhysicalKey.Escape || string.Equals(e.Key, "Escape", StringComparison.Ordinal))
                {
                    e.PreventDefault();
                    PressEscape();
                }
            },
        };
        input.Attributes["data-slot"] = "arc-ai-command-palette-input";
        return input;
    }

    // ---- Single-Build DOM Tree (BuildCount == 1!) ----

    protected override Node Build()
    {
        _buildCount++;
        _ = _labelsOverride is null ? AiCommandPaletteLabels.ResolveCached(ArcLocalization.ResolveManager(this)) : null;
        InitializeOnce();

        var labels = EffectiveLabels;

        // 1. Leading input glyph surface
        var inputGlyph = new DrawingSurface(_paintInputGlyph)
        {
            Ref = _inputGlyphRef,
            Role = Role.Image,
            Class = Billing ? "block size-4 shrink-0 pointer-events-none" : "block size-[18px] shrink-0 pointer-events-none",
        };
        inputGlyph.Attributes["aria-hidden"] = "true";

        // 2. Focus-retaining input
        Node input = Billing ? new PaletteEditor { Owner = this } : BuildInput();

        // 3. Mode toggle track with gliding pill surface behind two clickable buttons
        var modePill = new DrawingSurface(_paintModePill)
        {
            Ref = _modePillRef,
            Role = Role.Image,
            Class = "pointer-events-none absolute inset-0 block",
        };
        modePill.Attributes["aria-hidden"] = "true";

        var searchBtn = new UIButton(labels.SearchMode)
        {
            Ref = _searchBtnRef,
            Class = Billing ? "relative z-10 flex h-7 w-[59px] items-center justify-center rounded-[12px] border-0 bg-transparent text-xs cursor-pointer outline-none"
                : "relative z-10 flex h-[26px] w-[66px] items-center justify-center rounded-pill border-0 bg-transparent text-[11.5px] font-medium cursor-pointer outline-none",
            OnClick = _ =>
            {
                if (!_isScripted) StopWalkthroughForGood();
                SwitchMode(AiCommandPaletteMode.Search, animate: true);
                if (Billing) _inputRef.Current?.Focus();
            },
        };
        searchBtn.Attributes["type"] = "button";
        searchBtn.Attributes["data-slot"] = "arc-ai-command-palette-mode-search";
        searchBtn.Attributes["aria-pressed"] = _mode == AiCommandPaletteMode.Search ? "true" : "false";

        var askBtn = new UIButton(labels.AskMode)
        {
            Ref = _askBtnRef,
            Class = Billing ? "relative z-10 flex h-7 w-[59px] items-center justify-center rounded-[12px] border-0 bg-transparent text-xs cursor-pointer outline-none"
                : "relative z-10 flex h-[26px] w-[66px] items-center justify-center rounded-pill border-0 bg-transparent text-[11.5px] font-medium cursor-pointer outline-none",
            OnClick = _ =>
            {
                if (!_isScripted) StopWalkthroughForGood();
                SwitchMode(AiCommandPaletteMode.Ask, animate: true);
                if (Billing) _inputRef.Current?.Focus();
            },
        };
        askBtn.Attributes["type"] = "button";
        askBtn.Attributes["data-slot"] = "arc-ai-command-palette-mode-ask";
        askBtn.Attributes["aria-pressed"] = _mode == AiCommandPaletteMode.Ask ? "true" : "false";

        var modeTrack = new Div
        {
            Class = Billing ? "relative flex h-8 shrink-0 items-center p-0.5"
                : "relative flex h-[30px] shrink-0 items-center p-[2px]",
            Children = [modePill, searchBtn, askBtn],
        };
        modeTrack.Attributes["data-slot"] = "arc-ai-command-palette-mode-track";

        var topBar = new Div
        {
            Class = Billing ? "flex h-12 shrink-0 items-center gap-2.5 border-b border-border pl-4 pr-2.5"
                : "flex h-[56px] shrink-0 items-center gap-3 border-b border-border-subtle pl-[18px] pr-[12px]",
            Children = [inputGlyph, input, modeTrack],
        };
        topBar.Attributes["data-slot"] = "arc-ai-command-palette-topbar";

        // 4. Fixed-height results stage (never resizes while typing, switching modes, or streaming)
        float resH = MathF.Max(160f, ResultsHeight);
        var resultsSurface = new DrawingSurface(_paintResults)
        {
            Ref = _resultsSurfaceRef,
            Role = Role.Image,
            AriaLabel = labels.PaletteName,
            Class = "block w-full cursor-pointer select-none",
            Style = FormattableString.Invariant($"height:{resH:0.##}px;"),
            OnPointerMove = HandleResultsPointerMove,
            OnPointerLeave = _ => HandleResultsPointerLeave(),
            OnPointerDown = HandleResultsPointerDown,
            OnWheel = e =>
            {
                float previous = _resultsEngine.ScrollOffset;
                _resultsEngine.ScrollBy(e.DeltaY * 0.6f);
                if (_resultsEngine.ScrollOffset != previous)
                {
                    StopWalkthroughForGood();
                    e.PreventDefault();
                }
                InvalidateSurface(_resultsSurfaceRef);
            },
        };
        resultsSurface.Attributes["data-slot"] = "arc-ai-command-palette-results";

        // 5. Responsive footer surface
        var footerSurface = new DrawingSurface(_paintFooter)
        {
            Ref = _footerSurfaceRef,
            Role = Role.Image,
            Class = Billing ? "block h-9 w-full shrink-0 border-t border-border"
                : "block h-[40px] w-full shrink-0 border-t border-border-subtle bg-surface-muted/30",
        };
        footerSurface.Attributes["data-slot"] = "arc-ai-command-palette-footer";

        // 6. Polite live-region announcer
        var announcer = new Span
        {
            Ref = _announcerRef,
            Class = "sr-only",
        };
        announcer.Attributes["aria-live"] = "polite";
        announcer.Attributes["data-slot"] = "arc-ai-command-palette-announcer";

        string rootDefaults = Billing && !IsElevated
            ? "flex w-full max-w-[680px] flex-col overflow-hidden rounded-[20px] border border-border bg-surface text-foreground"
            : IsElevated
            ? "flex w-full max-w-[680px] flex-col overflow-hidden rounded-surface border border-border bg-surface shadow-floating text-foreground"
            : "flex w-full max-w-[680px] flex-col overflow-hidden rounded-surface border border-border bg-surface shadow-raised text-foreground";

        var root = ArcSpecialAiParts.Style(
            new Div
            {
                Ref = _rootRef,
                Children = [topBar, resultsSurface, footerSurface, announcer],
            },
            "arc-ai-command-palette",
            rootDefaults,
            Class,
            Rest);
        root.Attributes["data-mode"] = _mode == AiCommandPaletteMode.Ask ? "ask" : "search";
        root.Attributes["data-view"] = _resultsEngine.View.ToString().ToLowerInvariant();
        return root;
    }
}
