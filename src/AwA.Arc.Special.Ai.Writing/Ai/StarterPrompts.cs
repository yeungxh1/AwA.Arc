using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Svg;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIInput = AwAUI.UI.Input;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// Tiny isolated composer input host so syncing the <see cref="UIInput"/> value when a starter card is picked
/// or after a send completes never triggers a rebuild of the parent <see cref="StarterPrompts"/> component
/// (<c>BuildCount</c> stays strictly constant across all interactions and animation frames).
/// </summary>
internal sealed partial class StarterPromptsComposerHost : Component
{
    private string _value = string.Empty;
    private bool _readOnly;
    private string _placeholder = string.Empty;
    private string _ariaLabel = "Message";

    public string InitialValue { get; set; } = string.Empty;
    public string InitialPlaceholder { get; set; } = string.Empty;
    public string InitialAriaLabel { get; set; } = "Message";
    public Action<string>? OnUserInput { get; set; }
    public Action? OnSubmitRequested { get; set; }
    public Action? OnEscapeRequested { get; set; }
    public Action<StarterPromptsComposerHost>? OnHostMounted { get; set; }

    private readonly Ref<Element> _input = new();
    private bool _initialized;
    public bool Multiline { get; set; }
    public void FocusInput() => _input.Current?.Focus();

    protected override void OnMount() => OnHostMounted?.Invoke(this);

    public void SyncValue(string value, bool readOnly, string? ariaLabel = null)
    {
        value ??= string.Empty;
        bool changed = !string.Equals(_value, value, StringComparison.Ordinal)
            || _readOnly != readOnly
            || (ariaLabel is not null && !string.Equals(_ariaLabel, ariaLabel, StringComparison.Ordinal));
        _value = value;
        _readOnly = readOnly;
        if (ariaLabel is not null) _ariaLabel = ariaLabel;
        if (changed && IsMounted)
        {
            Invalidate();
        }
    }

    protected override Node Build()
    {
        if (!_initialized)
        {
            _initialized = true;
            _value = InitialValue;
            _placeholder = InitialPlaceholder;
            _ariaLabel = string.IsNullOrEmpty(InitialAriaLabel) ? "Message" : InitialAriaLabel;
        }

        UIInput input = Multiline ? new TextArea() : new UIInput();
        input.Ref = _input;
        if (Multiline) input.Style = "min-height:0;resize:none";
        input.Value = _value;
        input.ReadOnly = _readOnly;
        input.Placeholder = _placeholder;
        input.Class = Multiline
            ? "block h-[60px] w-full bg-transparent text-[13px] leading-5 placeholder:text-muted outline-none " + (_readOnly ? "text-secondary" : "text-foreground")
            : "w-full min-h-[38px] bg-transparent text-[14px] leading-[22px] text-foreground placeholder:text-muted outline-none";
        input.OnInput = e =>
        {
            _value = e.Value;
            OnUserInput?.Invoke(e.Value);
        };
        if (!Multiline) input.OnSubmit = _ => OnSubmitRequested?.Invoke();
        input.OnKeyDown = e =>
        {
            if (e.Key == "Escape") OnEscapeRequested?.Invoke();
            if (Multiline && e.Key == "Enter" && (e.Modifiers & AwAUI.Platform.KeyModifiers.Shift) == 0)
            {
                e.PreventDefault();
                e.StopPropagation();
                if (!_readOnly) OnSubmitRequested?.Invoke();
            }
        };
        input.Attributes["data-slot"] = "arc-starter-prompts-input";
        input.Attributes["aria-label"] = _ariaLabel;
        return input;
    }
}

/// <summary>
/// Empty-state AI launcher (1:1 port of official <c>TKCode.Arc.StarterPrompts</c>) rebuilt on retained
/// <see cref="DrawingSurface"/> layers driven by a single <see cref="UIClock"/> loop with strictly zero
/// per-frame DOM rebuilds:
/// <list type="bullet">
///   <item>Greeting heading and quiet description line with responsive Narrow step (&lt; 480 px).</item>
///   <item>Category filter tabs (All first, empty categories hidden) with a critically damped 0.26 s gliding active
///     pill, roving tabindex, and <c>ArrowLeft</c>/<c>ArrowRight</c>/<c>Home</c>/<c>End</c> keyboard navigation.</item>
///   <item>Shuffle button with a retained Lucide crossing-arrows spin kick and icon-only compact mode (&lt; 440 px);
///     guaranteed to show unseen prompts while the category pool exceeds <see cref="VisibleCount"/>.</item>
///   <item>Fixed-slot responsive card grid (2 columns ≥ 560 px, 1 column below) where each card renders on a retained
///     <see cref="DrawingSurface"/> with staggered 2-phase crossfade (<c>35 ms × slot</c> stagger, <c>100 ms</c> fade out,
///     <c>160 ms</c> fade in + <c>2 px</c> rise), spring hover lift + top-right <c>ArrowUpRight</c> reveal, connected app
///     mark squares, loading skeleton breathing, and full 2D arrow-key navigation.</item>
///   <item>Integrated composer with 160 ms picked-prompt fade-in, model chip, retained footer status crossfade
///     (Sending spinner / Sent check / Stopped square / Failed alert + Retry), round ArrowUp ↔ Stop square morph button,
///     and polite live-region announcements.</item>
/// </list>
/// </summary>
public sealed partial class StarterPrompts : Component
{
    private static readonly TimeSpan s_frameInterval = TimeSpan.FromMilliseconds(16);
    private const int MinCardCount = 1;
    private const int MaxCardCount = 12;

    private sealed class Runtime
    {
        public readonly Ref<Element> RootRef = new();
        public readonly Ref<Element> AnnouncerRef = new();
        public readonly Ref<Element> GreetingRef = new();
        public readonly Ref<Element> TabsTrackRef = new();
        public readonly Ref<Element> TabGlideSurfaceRef = new();
        public readonly List<AiTabStop> TabBtnRefs = [];
        public readonly AiTabStop ShuffleBtnRef = new();
        public readonly Ref<Element> ShuffleSurfaceRef = new();
        public readonly Ref<Element> ShuffleLabelRef = new();
        public readonly Ref<Element> GridRef = new();
        public readonly List<AiTabStop> CardBtnRefs = [];
        public readonly List<Ref<Element>> CardSurfaceRefs = [];
        public readonly Ref<Element> ComposerRef = new();
        public readonly Ref<Element> ComposerInputWrapRef = new();
        public readonly Ref<Element> ModelRef = new();
        public readonly Ref<Element> StatusSurfaceRef = new();
        public readonly Ref<Element> RetryBtnRef = new();
        public readonly AiTabStop SendBtnRef = new();
        public readonly Ref<Element> SendSurfaceRef = new();

        public readonly StarterPromptsDeck Deck;
        public readonly StarterPromptsIconCache IconCache = new();
        public readonly StarterPromptsTabGlideEngine TabGlide = new();
        public readonly StarterPromptsShuffleEngine ShuffleEngine = new();
        public readonly List<StarterPromptsCardEngine> CardEngines = [];
        public readonly StarterPromptsStatusEngine StatusEngine = new();
        public readonly StarterPromptsSendEngine SendEngine = new();
        public readonly List<string> TabIds = [];
        public readonly Action OnFrameTickAction;

        public Runtime(StarterPrompts owner, int? seed)
        {
            Deck = new StarterPromptsDeck(seed);
            OnFrameTickAction = owner.OnFrameTick;
        }
    }

    private readonly int? _seed;
    private Runtime? _rt;
    private Runtime Rt => _rt ??= new Runtime(this, _seed);

    // Structural refs (lazily allocated so discarded parent-rebuild carriers allocate zero refs/engines)
    private Ref<Element> _rootRef => Rt.RootRef;
    private Ref<Element> _announcerRef => Rt.AnnouncerRef;
    private Ref<Element> _greetingRef => Rt.GreetingRef;
    private Ref<Element> _tabsTrackRef => Rt.TabsTrackRef;
    private Ref<Element> _tabGlideSurfaceRef => Rt.TabGlideSurfaceRef;
    private List<AiTabStop> _tabBtnRefs => Rt.TabBtnRefs;
    private AiTabStop _shuffleBtnRef => Rt.ShuffleBtnRef;
    private Ref<Element> _shuffleSurfaceRef => Rt.ShuffleSurfaceRef;
    private Ref<Element> _shuffleLabelRef => Rt.ShuffleLabelRef;
    private Ref<Element> _gridRef => Rt.GridRef;
    private List<AiTabStop> _cardBtnRefs => Rt.CardBtnRefs;
    private List<Ref<Element>> _cardSurfaceRefs => Rt.CardSurfaceRefs;
    private Ref<Element> _composerRef => Rt.ComposerRef;
    private Ref<Element> _composerInputWrapRef => Rt.ComposerInputWrapRef;
    private Ref<Element> _modelRef => Rt.ModelRef;
    private Ref<Element> _statusSurfaceRef => Rt.StatusSurfaceRef;
    private Ref<Element> _retryBtnRef => Rt.RetryBtnRef;
    private AiTabStop _sendBtnRef => Rt.SendBtnRef;
    private Ref<Element> _sendSurfaceRef => Rt.SendSurfaceRef;

    // Retained rendering engines & icon DisplayList cache
    private StarterPromptsDeck _deck => Rt.Deck;
    private StarterPromptsIconCache _iconCache => Rt.IconCache;
    private StarterPromptsTabGlideEngine _tabGlide => Rt.TabGlide;
    private StarterPromptsShuffleEngine _shuffleEngine => Rt.ShuffleEngine;
    private List<StarterPromptsCardEngine> _cardEngines => Rt.CardEngines;
    private StarterPromptsStatusEngine _statusEngine => Rt.StatusEngine;
    private StarterPromptsSendEngine _sendEngine => Rt.SendEngine;

    // Runtime state (no State<T> fields -> BuildCount stays strictly constant)
    private List<string> _tabIds => Rt.TabIds;
    private string _activeCategory = StarterPromptsDeck.AllId;
    private int _slotCount = 4;
    private bool _isLoading;
    private string _composerText = string.Empty;
    private StarterPrompt? _pickedPrompt;
    private StarterPromptsSendStatus _sendStatus = StarterPromptsSendStatus.Idle;
    private string? _sendError;
    private bool _sentSimulated;
    private bool _shuffleHovered;
    private bool _sendHovered;
    private int _focusedCardIndex = -1;
    private bool _isNarrow;
    private bool _isCompactShuffle;
    private int _gridColumns = 2;
    private double? _containerWidthOverride;

    // Composer text fade-in animation (160ms on card pick under Full motion)
    private bool _textFadeActive;
    private double _textFadeElapsed;

    // Send lifecycle
    private CancellationTokenSource? _sendCts;
    private int _sendVersion;
    private double _simulatedSendRemaining;
    private bool _simulatedSendActive;
    private StarterPromptsComposerHost? _composerHost;

    // Single shared UIClock frame loop
    private IDisposable? _frameTimer;
    private DemoViewport? _viewport;
    private Action<ArcThemeState>? _onThemeChanged;
    private TimeSpan _lastTick;
    private bool _hasLastTick;

    /// <summary>Creates a <see cref="StarterPrompts"/> launcher.</summary>
    public StarterPrompts() : this(null)
    {
    }

    /// <summary>Creates a <see cref="StarterPrompts"/> with a deterministic shuffle seed (tests).</summary>
    internal StarterPrompts(int? seed)
    {
        _seed = seed;
    }

    // ---- Public API (100% backward compatible + 1:1 TKCode.Arc parity) ----

    /// <summary>The heading above the tabs; null or empty hides it.</summary>
    public string? Greeting { get; set; } = "What would you like to work on?";

    /// <summary>One quiet line under the heading; null or empty hides it.</summary>
    public string? Description { get; set; } = "Pick a starter below or write your own instruction.";

    /// <summary>The category filter tabs in order. <c>All</c> is prepended automatically and empty tabs are hidden.</summary>
    public IReadOnlyList<StarterPromptCategory>? Categories { get; set; }

    /// <summary>The starter prompts catalog. Null uses <see cref="StarterPromptsPresets.DefaultPrompts"/>; empty shows no cards.</summary>
    public IReadOnlyList<StarterPrompt>? Prompts { get; set; }

    /// <summary>Number of card slots visible at once (clamped to 1..12). Fixed slots prevent layout jump.</summary>
    public int VisibleCount { get; set; } = 4;

    /// <summary>Optional alias for <see cref="VisibleCount"/> (1:1 <c>TKCode.Arc.StarterPrompts.Count</c>).</summary>
    public int? Count { get; set; }

    /// <summary>Initial selected category id (<c>"all"</c> or a <see cref="StarterPromptCategory.Id"/>).</summary>
    public string SelectedCategory { get; set; } = StarterPromptsDeck.AllId;

    /// <summary>Shows placeholder skeleton cards with the same size and rhythm while starters load.</summary>
    public bool IsLoading { get; set; }

    /// <summary>Initial composer text.</summary>
    public string? Text { get; set; }

    /// <summary>Whether to show the built-in prompt composer below the card grid.</summary>
    public bool ShowsComposer { get; set; } = true;

    /// <summary>Composer placeholder text.</summary>
    public string? Placeholder { get; set; } = "Ask anything...";

    /// <summary>Optional model name shown in the composer footer.</summary>
    public string? ModelName { get; set; }

    /// <summary>Optional 24×24 stroked model mark shown beside <see cref="ModelName"/>; defaults to <see cref="ArcIcons.Sparkles"/>.</summary>
    public SvgDocument? ModelMark { get; set; } = ArcIcons.Sparkles;

    /// <summary>Localized UI copy and accessibility announcements.</summary>
    private StarterPromptsLabels? _labelsOverride;
    [System.Diagnostics.CodeAnalysis.AllowNull]
    public StarterPromptsLabels Labels
    {
        get => _labelsOverride ?? StarterPromptsLabels.FromLocalization(ArcLocalization.ResolveManager(this));
        set { _labelsOverride = value; }
    }

    /// <summary>Optional motion-level override; null follows <see cref="ArcThemeManager"/>.</summary>
    public ArcMotionLevel? MotionLevelOverride { get; set; }

    /// <summary>Simulated send duration when no custom async task is supplied in <see cref="OnSubmitAsync"/>.</summary>
    public TimeSpan SimulatedSendDuration { get; set; } = TimeSpan.FromMilliseconds(550);

    /// <summary>Invoked when a starter card is picked.</summary>
    public Action<StarterPrompt>? OnPromptSelected { get; set; }

    /// <summary>Invoked when the composer submits a non-empty prompt.</summary>
    public Action<string>? OnSubmit { get; set; }

    /// <summary>
    /// Optional async submit handler receiving <see cref="StarterPromptsSubmitContext"/>.
    /// Assign <see cref="StarterPromptsSubmitContext.Sending"/> to drive real async sending, cancellation, and error states.
    /// </summary>
    public Action<StarterPromptsSubmitContext>? OnSubmitAsync { get; set; }

    /// <summary>Invoked when the active category tab changes.</summary>
    public Action<string>? OnCategoryChanged { get; set; }

    /// <summary>Invoked when <see cref="SendStatus"/> changes.</summary>
    public Action<StarterPromptsSendStatus>? OnSendStatusChanged { get; set; }

    /// <summary>Invoked once when mounted, exposing the live component instance.</summary>
    public Action<StarterPrompts>? OnReady { get; set; }

    /// <summary>Additional CSS utility classes on the root surface.</summary>
    public string? Class { get; set; }

    /// <summary>Unmatched attributes forwarded onto the root surface.</summary>
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    // ---- Public read-only runtime state & test/inspection hooks ----

    /// <summary>Where the composer currently is with its message.</summary>
    public StarterPromptsSendStatus SendStatus => _sendStatus;

    /// <summary>Error message from the last failed send, or null.</summary>
    public string? SendError => _sendError;

    /// <summary>Current composer text.</summary>
    public string CurrentText => _composerText;

    /// <summary>Currently active category tab id.</summary>
    public string ActiveCategory => _activeCategory;

    internal int BuildCount { get; private set; }
    internal bool HasActiveLoop => _frameTimer is not null;
    internal IReadOnlyList<string> TabIds => _tabIds;
    internal IReadOnlyList<StarterPromptsCardEngine> CardEngines => _cardEngines;
    internal StarterPromptsTabGlideEngine TabGlideEngine => _tabGlide;
    internal StarterPromptsShuffleEngine ShuffleEngine => _shuffleEngine;
    internal StarterPromptsStatusEngine StatusEngine => _statusEngine;
    internal StarterPromptsSendEngine SendEngine => _sendEngine;
    internal bool IsNarrow => _isNarrow;
    internal bool IsCompactShuffle => _isCompactShuffle;
    internal int GridColumns => _gridColumns;
    internal int FocusedCardIndex => _focusedCardIndex;
    internal string? LastAnnouncement { get; private set; }
    internal bool CanShuffleNow => !_isLoading && _deck.CanShuffle(_activeCategory, _slotCount);
    internal bool CanSendNow => _sendStatus == StarterPromptsSendStatus.Sending || !string.IsNullOrWhiteSpace(_composerText);
    internal double ComposerTextOpacity => _textFadeActive
        ? StarterPromptsToken.EaseStandard(Math.Clamp(_textFadeElapsed / StarterPromptsToken.TextFadeSeconds, 0.0, 1.0))
        : 1.0;

    internal IReadOnlyList<StarterPrompt?> VisiblePrompts
    {
        get
        {
            var result = new StarterPrompt?[_cardEngines.Count];
            for (int i = 0; i < _cardEngines.Count; i++)
            {
                result[i] = _cardEngines[i].Target;
            }
            return result;
        }
    }

    internal double? ContainerWidthOverride
    {
        get => _containerWidthOverride;
        set
        {
            _containerWidthOverride = value;
            if (IsMounted)
            {
                UpdateResponsiveLayout(value ?? MeasureRootWidth());
            }
        }
    }

    private StarterPromptsLabels EffectiveLabels =>
        _labelsOverride ?? StarterPromptsLabels.ResolveCached(ArcLocalization.ResolveManager(this));

    private ArcMotionLevel EffectiveMotionLevel =>
        MotionLevelOverride ?? ArcThemeManager.Peek().MotionLevel;

    private IReadOnlyList<StarterPrompt> ResolvedPrompts =>
        Prompts ?? StarterPromptsPresets.DefaultPrompts;

    private IReadOnlyList<StarterPromptCategory> ResolvedCategories =>
        Categories ?? StarterPromptsPresets.DefaultCategories;

    // ---- Public imperative actions (0 DOM rebuilds) ----

    /// <summary>Switches to <paramref name="categoryId"/>, gliding the active pill and crossfading the cards.</summary>
    public void SelectCategory(string categoryId)
    {
        string next = _deck.HasTab(categoryId) ? NormalizeTabId(categoryId) : StarterPromptsDeck.AllId;
        if (string.Equals(next, _activeCategory, StringComparison.OrdinalIgnoreCase))
        {
            return;
        }
        _activeCategory = next;
        _focusedCardIndex = -1;
        SyncTabsAppearance(animateGlide: true);
        ShowPage(_deck.Page(_activeCategory, _slotCount), animate: true);
        OnCategoryChanged?.Invoke(_activeCategory);
        EnsureLoopRunning();
    }

    /// <summary>Shows the next unseen page of starters for the active tab with a staggered crossfade.</summary>
    public void Shuffle()
    {
        if (_isLoading || !_deck.CanShuffle(_activeCategory, _slotCount))
        {
            return;
        }
        var page = _deck.Shuffle(_activeCategory, _slotCount);
        _shuffleEngine.TriggerSpin(EffectiveMotionLevel);
        InvalidateSurface(_shuffleSurfaceRef);
        ShowPage(page, animate: true);
        Announce(EffectiveLabels.Shuffled(page.Count));
        EnsureLoopRunning();
    }

    /// <summary>
    /// Places <paramref name="prompt"/>'s full instruction into the composer, fades it in over 160 ms,
    /// announces the pick, and invokes <see cref="OnPromptSelected"/>.
    /// </summary>
    public void Pick(StarterPrompt prompt)
    {
        ArgumentNullException.ThrowIfNull(prompt);
        if (_sendStatus == StarterPromptsSendStatus.Sending)
        {
            return;
        }

        _pickedPrompt = prompt;
        SetComposerTextInternal(prompt.Prompt, resetStatus: true, syncHost: true);
        if (ShowsComposer && EffectiveMotionLevel == ArcMotionLevel.Full)
        {
            _textFadeActive = true;
            _textFadeElapsed = 0.0;
            ApplyComposerTextOpacity(0.0);
        }
        else
        {
            _textFadeActive = false;
            ApplyComposerTextOpacity(1.0);
        }

        if (_conversation) _composerHost?.FocusInput();
        Announce(EffectiveLabels.Picked(prompt.Title));
        OnPromptSelected?.Invoke(prompt);
        EnsureLoopRunning();
    }

    /// <summary>Updates the composer text imperatively (0 DOM rebuilds on <see cref="StarterPrompts"/>).</summary>
    public void SetComposerText(string text)
    {
        SetComposerTextInternal(text ?? string.Empty, resetStatus: false, syncHost: true);
    }

    /// <summary>Toggles loading skeleton state imperatively (0 DOM rebuilds).</summary>
    public void SetLoading(bool loading)
    {
        if (_isLoading == loading) return;
        _isLoading = loading;

        for (int i = 0; i < _cardEngines.Count; i++)
        {
            _cardEngines[i].SetLoading(loading);
            InvalidateSurface(_cardSurfaceRefs[i]);
        }

        if (!loading)
        {
            ShowPage(_deck.Page(_activeCategory, _slotCount), animate: true, fromEmpty: true);
        }
        else
        {
            SyncCardElements();
            SyncShuffleButton();
        }

        if (_rootRef.Current is { } rootEl)
        {
            rootEl.SetAttributeOverride("data-loading", loading ? "true" : "false");
        }
        if (_gridRef.Current is { } gridEl)
        {
            gridEl.SetAttributeOverride("aria-label", loading ? EffectiveLabels.Loading : null);
        }

        EnsureLoopRunning();
    }

    /// <summary>Submits the composer text. Does nothing when blank or already sending.</summary>
    public void Submit()
    {
        if (_sendStatus == StarterPromptsSendStatus.Sending)
        {
            return;
        }

        string message = (_composerText ?? string.Empty).Trim();
        if (message.Length == 0)
        {
            return;
        }

        _sendCts?.Dispose();
        _sendCts = new CancellationTokenSource();
        int version = ++_sendVersion;
        var picked = _pickedPrompt is not null
            && message.Contains(_pickedPrompt.Prompt.Trim(), StringComparison.Ordinal)
            ? _pickedPrompt
            : null;

        var ctx = new StarterPromptsSubmitContext(message, picked, _sendCts.Token);
        SetSendStatus(StarterPromptsSendStatus.Sending, null, simulated: false);
        Announce(EffectiveLabels.SendingAnnouncement);

        OnSubmit?.Invoke(message);
        OnSubmitAsync?.Invoke(ctx);

        if (ctx.Sending is { } customTask)
        {
            _simulatedSendActive = false;
            _ = AwaitCustomSendAsync(customTask, version);
        }
        else
        {
            if (SimulatedSendDuration <= TimeSpan.Zero || Root?.Clock is null)
            {
                CompleteSend(version, simulated: true);
            }
            else
            {
                _simulatedSendActive = true;
                _simulatedSendRemaining = SimulatedSendDuration.TotalSeconds;
                EnsureLoopRunning();
            }
        }
    }

    /// <summary>Stops an in-flight send, cancelling its token and keeping the composer text.</summary>
    public void StopSending()
    {
        if (_sendStatus != StarterPromptsSendStatus.Sending)
        {
            return;
        }
        _sendVersion++;
        _simulatedSendActive = false;
        _simulatedSendRemaining = 0.0;
        _sendCts?.Cancel();
        SetSendStatus(StarterPromptsSendStatus.Stopped, null, simulated: false);
        Announce(EffectiveLabels.StoppedAnnouncement);
    }

    // ---- Lifecycle ----

    protected override void OnMount()
    {
        _isLoading = IsLoading;
        _composerText = Text ?? string.Empty;

        SyncTabsAppearance(animateGlide: false);
        ShowPage(_deck.Page(_activeCategory, _slotCount), animate: false);
        SyncComposerChrome();
        UpdateResponsiveLayout(_containerWidthOverride ?? MeasureRootWidth());

        _onThemeChanged = _ =>
        {
            if (!IsMounted) return;
            SyncTabsAppearance(animateGlide: false);
            SyncShuffleButton();
            SyncComposerChrome();
            InvalidateAllSurfaces();
            EnsureLoopRunning();
        };
        ArcThemeManager.Changed += _onThemeChanged;

        EnsureLoopRunning();
        OnReady?.Invoke(this);
    }

    protected override void OnUnmount()
    {
        StopLoop();
        if (_onThemeChanged is not null)
        {
            ArcThemeManager.Changed -= _onThemeChanged;
            _onThemeChanged = null;
        }
        if (_sendStatus == StarterPromptsSendStatus.Sending)
        {
            _sendVersion++;
            _simulatedSendActive = false;
            _sendCts?.Cancel();
            _sendStatus = StarterPromptsSendStatus.Stopped;
        }
        _sendCts?.Dispose();
        _sendCts = null;
        _iconCache.Clear();
    }

    // ---- Build (invoked ONCE; strictly 0 per-frame DOM rebuilds) ----

    protected override Node Build()
    {
        BuildCount++;
        _ = _labelsOverride is null ? StarterPromptsLabels.ResolveCached(ArcLocalization.ResolveManager(this)) : null;
        var labels = EffectiveLabels;
        var prompts = ResolvedPrompts;
        var categories = ResolvedCategories;

        _slotCount = Math.Clamp(Count ?? VisibleCount, MinCardCount, MaxCardCount);
        _deck.Reset(prompts, categories);
        _activeCategory = _deck.HasTab(SelectedCategory) ? NormalizeTabId(SelectedCategory) : StarterPromptsDeck.AllId;

        _tabIds.Clear();
        _tabBtnRefs.Clear();
        _tabIds.Add(StarterPromptsDeck.AllId);
        for (int i = 0; i < _deck.Tabs.Count; i++)
        {
            _tabIds.Add(_deck.Tabs[i].Id);
        }

        _cardBtnRefs.Clear();
        _cardSurfaceRefs.Clear();
        _cardEngines.Clear();
        for (int i = 0; i < _slotCount; i++)
        {
            _cardBtnRefs.Add(new AiTabStop());
            _cardSurfaceRefs.Add(new Ref<Element>());
            var engine = new StarterPromptsCardEngine { Conversation = _conversation, Index = i };
            engine.SetLoading(IsLoading);
            _cardEngines.Add(engine);
        }

        _tabGlide.Conversation = _sendEngine.Conversation = _statusEngine.Conversation = _conversation;
        var children = new NodeList(6);
        if (_conversation)
        {
            children.Add(new DrawingSurface(_ => { })
            {
                Class = "absolute left-0 top-0 h-px w-full pointer-events-none",
                OnContentBoxChanged = (box, _) => UpdateResponsiveLayout(_containerWidthOverride ?? MeasureRootWidth()),
            });
        }

        // 0. Polite live announcer (visually hidden)
        var announcer = new Div
        {
            Ref = _announcerRef,
            Class = "sr-only",
        };
        announcer.Attributes["data-slot"] = "arc-starter-prompts-announcer";
        announcer.Attributes["role"] = "status";
        announcer.Attributes["aria-live"] = "polite";
        children.Add(announcer);

        // 1. Greeting & optional description
        bool hasGreeting = !string.IsNullOrEmpty(Greeting);
        bool hasDescription = !string.IsNullOrEmpty(Description);
        if (hasGreeting || hasDescription)
        {
            var headerChildren = new NodeList(2);
            if (hasGreeting)
            {
                var greetingEl = new UIText(Greeting!)
                {
                    Ref = _greetingRef,
                    Class = _conversation ? "text-[20px] leading-[22px] font-medium tracking-[-0.4px] text-foreground" : "text-[24px] leading-[30px] font-semibold tracking-[-0.4px] text-foreground",
                };
                greetingEl.Attributes["data-slot"] = "arc-starter-prompts-greeting";
                greetingEl.Attributes["role"] = "heading";
                greetingEl.Attributes["aria-level"] = "2";
                headerChildren.Add(greetingEl);
            }
            if (hasDescription)
            {
                var descEl = new UIText(Description!)
                {
                    Class = "mt-1.5 text-[14px] leading-[20px] text-secondary",
                };
                descEl.Attributes["data-slot"] = "arc-starter-prompts-description";
                headerChildren.Add(descEl);
            }
            children.Add(new Div { Class = "flex flex-col", Children = headerChildren });
        }

        // 2. Toolbar: category tabs with gliding pill + Shuffle button
        var tabsTrack = new Div
        {
            Ref = _tabsTrackRef,
            Class = _conversation
                ? "relative inline-flex min-w-0 items-center gap-0.5 rounded-[14px] border border-border bg-surface-muted p-[3px]"
                : "relative inline-flex flex-wrap items-center gap-0.5 rounded-pill bg-surface-muted p-[3px]",
        };
        tabsTrack.Attributes["data-slot"] = "arc-starter-prompts-tabs";
        tabsTrack.Attributes["role"] = "tablist";

        var tabGlideSurface = new DrawingSurface(ctx =>
        {
            if (!_tabGlide.HasTarget)
            {
                UpdateTabGlideTarget(FindActiveTabIndex(), animate: false);
            }
            _tabGlide.Paint(ctx.DrawingContext, new Rect(0f, 0f, ctx.ContentBox.Width, ctx.ContentBox.Height), ArcThemeManager.PeekTokens());
        })
        {
            Key = "starter-tab-glide",
            Ref = _tabGlideSurfaceRef,
            Role = Role.Image,
            Class = "pointer-events-none absolute inset-0 h-full w-full",
        };
        tabGlideSurface.Attributes["data-slot"] = "arc-starter-prompts-tab-glide";
        tabGlideSurface.Attributes["aria-hidden"] = "true";
        tabsTrack.Children.Add(tabGlideSurface);

        for (int i = 0; i < _tabIds.Count; i++)
        {
            int tabIndex = i;
            string tabId = _tabIds[i];
            StarterPromptCategory? cat = i == 0 ? null : _deck.Tabs[i - 1];
            string label = cat?.Label ?? labels.All;
            var btnRef = new AiTabStop();
            _tabBtnRefs.Add(btnRef);

            var btnChildren = new NodeList(2);
            if (!_conversation && cat?.Icon is { } iconDoc)
            {
                btnChildren.Add(ArcSpecialAiParts.Glyph(iconDoc, "size-3.5 shrink-0 pointer-events-none"));
            }
            btnChildren.Add(new UIText(label));

            bool tabSelected = string.Equals(tabId, _activeCategory, StringComparison.OrdinalIgnoreCase);
            tabsTrack.Children.Add(btnRef.Render("starter-tab-" + tabId, tabSelected, active =>
            {
                var tabBtn = new UIButton
                {
                    Class = _conversation
                        ? "relative z-10 inline-flex h-8 items-center justify-center rounded-[10px] px-3 text-[13px] font-medium cursor-pointer select-none outline-none transition-colors"
                        : "relative z-10 inline-flex items-center gap-1.5 rounded-pill px-3 py-1.5 text-xs font-medium cursor-pointer select-none outline-none transition-colors",
                    OnClick = _ => SelectCategory(tabId),
                    OnKeyDown = e => OnTabKeyDown(e, tabIndex),
                    Children = btnChildren,
                };
                tabBtn.Attributes["type"] = "button";
                tabBtn.Attributes["role"] = "tab";
                tabBtn.Attributes["aria-selected"] = active ? "true" : "false";
                tabBtn.Attributes["aria-pressed"] = active ? "true" : "false";
                tabBtn.Attributes["data-slot"] = "arc-starter-prompts-tab";
                tabBtn.Attributes["data-category"] = tabId;
                return tabBtn;
            }));
        }

        var shuffleSurface = new DrawingSurface(ctx => _shuffleEngine.Paint(
            ctx.DrawingContext,
            new Rect(0f, 0f, ctx.ContentBox.Width, ctx.ContentBox.Height),
            ArcThemeManager.PeekTokens(),
            _iconCache))
        {
            Key = "starter-shuffle-glyph",
            Ref = _shuffleSurfaceRef,
            Role = Role.Image,
            Class = "size-4 shrink-0 pointer-events-none",
        };
        shuffleSurface.Attributes["data-slot"] = "arc-starter-prompts-shuffle-surface";
        shuffleSurface.Attributes["aria-hidden"] = "true";

        var shuffleLabel = new UIText(labels.Shuffle)
        {
            Ref = _shuffleLabelRef,
            Class = _conversation ? "text-[13px] font-medium" : "text-xs font-medium",
        };

        var shuffleBtn = _shuffleBtnRef.Render("shuffle", CanShuffleNow, enabled =>
        {
            var inner = new UIButton
            {
                Disabled = !enabled,
                Class = "inline-flex items-center gap-1.5 rounded-control px-2.5 py-1.5 text-xs font-medium text-secondary hover:bg-surface-muted hover:text-foreground cursor-pointer select-none outline-none transition-colors shrink-0",
                OnClick = _ => Shuffle(),
                OnPointerEnter = _ =>
                {
                    _shuffleHovered = true;
                    _shuffleEngine.SetState(CanShuffleNow, true);
                    InvalidateSurface(_shuffleSurfaceRef);
                },
                OnPointerLeave = _ =>
                {
                    _shuffleHovered = false;
                    _shuffleEngine.SetState(CanShuffleNow, false);
                    InvalidateSurface(_shuffleSurfaceRef);
                },
                Children = [shuffleSurface, shuffleLabel],
            };
            inner.Attributes["type"] = "button";
            inner.Attributes["data-slot"] = "arc-starter-prompts-shuffle";
            inner.Attributes["aria-label"] = labels.ShuffleName;
            return inner;
        });

        var toolbar = new Div
        {
            Ref = _toolbar,
            Class = _conversation ? "mt-6 flex items-center justify-between gap-2" : "mt-5 flex flex-wrap items-center justify-between gap-2",
            Children = [tabsTrack, shuffleBtn],
        };
        children.Add(toolbar);

        // 3. Fixed-slot card grid (each slot owns a retained DrawingSurface -> 0 DOM rebuilds)
        var grid = new Div
        {
            Ref = _gridRef,
            Class = _conversation ? "mt-3 grid grid-cols-1 gap-2" : "mt-3 grid grid-cols-1 gap-[10px] sm:grid-cols-2",
        };
        grid.Attributes["data-slot"] = "arc-starter-prompts-grid";
        grid.Attributes["role"] = "group";

        for (int i = 0; i < _slotCount; i++)
        {
            int slotIndex = i;
            var engine = _cardEngines[i];
            var surfaceRef = _cardSurfaceRefs[i];
            var btnRef = _cardBtnRefs[i];

            var cardSurface = new DrawingSurface(ctx => engine.Paint(
                ctx.DrawingContext,
                new Rect(0f, 0f, ctx.ContentBox.Width, ctx.ContentBox.Height),
                ArcThemeManager.PeekTokens(),
                Root?.TextEngine,
                _iconCache,
                EffectiveMotionLevel))
            {
                Key = FormattableString.Invariant($"starter-card-surf-{i}"),
                Ref = surfaceRef,
                Role = Role.Image,
                Class = _conversation ? "block h-[98px] w-full pointer-events-none" : "block h-[112px] w-full pointer-events-none",
            };
            cardSurface.Attributes["data-slot"] = "arc-starter-prompts-card-surface";
            cardSurface.Attributes["aria-hidden"] = "true";

            bool cardLive = !IsLoading && slotIndex < prompts.Count;
            grid.Children.Add(btnRef.Render(FormattableString.Invariant($"starter-card-{i}"), cardLive, active =>
            {
                var cardBtn = new UIButton
                {
                    Disabled = !active,
                    Class = "block w-full p-0 m-0 border-0 bg-transparent text-left cursor-pointer outline-none select-none",
                    OnClick = _ => OnCardActivated(slotIndex),
                    OnKeyDown = e => OnCardKeyDown(e, slotIndex),
                    OnPointerEnter = _ => OnCardPointer(slotIndex, hovered: true, pressed: false),
                    OnPointerLeave = _ => OnCardPointer(slotIndex, hovered: false, pressed: false),
                    OnPointerDown = _ => OnCardPointer(slotIndex, hovered: true, pressed: true),
                    OnPointerUp = _ => OnCardPointer(slotIndex, hovered: true, pressed: false),
                    OnFocus = _ => OnCardFocus(slotIndex, focused: true),
                    OnBlur = _ => OnCardFocus(slotIndex, focused: false),
                    Children = [cardSurface],
                };
                cardBtn.Attributes["type"] = "button";
                cardBtn.Attributes["data-slot"] = "arc-starter-prompts-card";
                cardBtn.Attributes["data-slot-index"] = slotIndex.ToString(CultureInfo.InvariantCulture);
                return cardBtn;
            }));
        }
        children.Add(_conversation && prompts.Count == 0 && !IsLoading ? EmptyDeck() : grid);

        // 4. Built-in composer (optional via ShowsComposer)
        if (ShowsComposer)
        {
            var inputHost = new StarterPromptsComposerHost
            {
                Key = "starter-composer-host",
                Multiline = _conversation,
                InitialValue = Text ?? string.Empty,
                InitialPlaceholder = Placeholder ?? string.Empty,
                InitialAriaLabel = labels.Composer,
                OnUserInput = OnComposerUserInput,
                OnSubmitRequested = Submit,
                OnEscapeRequested = StopSending,
                OnHostMounted = h => _composerHost = h,
            };

            var inputWrap = new Div
            {
                Ref = _composerInputWrapRef,
                Class = "w-full",
                Children = [inputHost],
            };

            // Footer left: Model mark + optional name
            var modelChildren = new NodeList(2);
            if (ModelMark is not null)
            {
                modelChildren.Add(ArcSpecialAiParts.Glyph(ModelMark, "size-3.5 shrink-0 text-accent pointer-events-none"));
            }
            if (!string.IsNullOrEmpty(ModelName))
            {
                modelChildren.Add(new UIText(ModelName!) { Class = _conversation ? "text-[12px] text-muted truncate" : "text-[12px] font-medium text-secondary truncate" });
            }
            if (_conversation) modelChildren.Add(_badge = new AppBadge());
            var modelChip = new Div
            {
                Ref = _modelRef,
                Class = _conversation ? "inline-flex items-center gap-1.5 min-w-0" : "inline-flex items-center gap-1.5 min-w-0 shrink-0",
                Children = modelChildren,
            };
            modelChip.Attributes["data-slot"] = "arc-starter-prompts-model";
            if (!string.IsNullOrEmpty(ModelName))
            {
                modelChip.Attributes["aria-label"] = labels.ModelName(ModelName!);
            }

            // Footer middle: Retained status surface + Retry button (shown only on Failed)
            var statusSurface = new DrawingSurface(ctx => _statusEngine.Paint(
                ctx.DrawingContext,
                new Rect(0f, 0f, ctx.ContentBox.Width, ctx.ContentBox.Height),
                ArcThemeManager.PeekTokens(),
                Root?.TextEngine,
                _iconCache))
            {
                Key = "starter-status-surf",
                Ref = _statusSurfaceRef,
                Role = Role.Image,
                Class = "h-[24px] flex-1 min-w-0 pointer-events-none",
            };
            statusSurface.Attributes["data-slot"] = "arc-starter-prompts-status";
            statusSurface.Attributes["aria-hidden"] = "true";

            var retryBtn = new UIButton
            {
                Ref = _retryBtnRef,
                Class = _conversation
                    ? "inline-flex h-8 shrink-0 items-center gap-1.5 rounded-[10px] px-3 text-[13px] font-medium text-secondary hover:bg-surface-muted cursor-pointer"
                    : "rounded-control px-2 py-1 text-xs font-medium text-danger hover:bg-danger-subtle cursor-pointer shrink-0",
                OnClick = _ => Submit(),
                Children = _conversation
                    ? [ArcSpecialAiParts.Glyph(ArcIcons.RotateCcw, "size-3.5"), new UIText(labels.Retry)]
                    : [new UIText(labels.Retry)],
            };
            retryBtn.Attributes["type"] = "button";
            retryBtn.Attributes["data-slot"] = "arc-starter-prompts-retry";

            var statusRow = new Div
            {
                Class = _conversation ? "flex flex-1 min-w-0 items-center gap-2" : "flex flex-1 min-w-0 items-center gap-2 px-3",
                Children = [statusSurface, retryBtn],
            };

            // Footer right: Round 32x32 send button (ArrowUp <-> Stop square morph)
            var sendSurface = new DrawingSurface(ctx => _sendEngine.Paint(
                ctx.DrawingContext,
                new Rect(0f, 0f, ctx.ContentBox.Width, ctx.ContentBox.Height),
                ArcThemeManager.PeekTokens(),
                _iconCache))
            {
                Key = "starter-send-surf",
                Ref = _sendSurfaceRef,
                Role = Role.Image,
                Class = _conversation ? "size-9 block pointer-events-none" : "size-8 block pointer-events-none",
            };
            sendSurface.Attributes["data-slot"] = "arc-starter-prompts-send-surface";
            sendSurface.Attributes["aria-hidden"] = "true";

            var sendBtn = _sendBtnRef.Render("send", CanSendNow, enabled =>
            {
                var inner = new UIButton
                {
                    Disabled = !enabled,
                    Class = _conversation
                        ? "inline-flex size-9 items-center justify-center rounded-[12px] p-0 border-0 bg-transparent cursor-pointer shrink-0 outline-none"
                        : "inline-flex size-8 items-center justify-center rounded-pill p-0 border-0 bg-transparent cursor-pointer shrink-0 outline-none",
                    OnClick = _ =>
                    {
                        if (_sendStatus == StarterPromptsSendStatus.Sending) StopSending();
                        else Submit();
                    },
                    OnPointerEnter = _ =>
                    {
                        _sendHovered = true;
                        _sendEngine.SetState(_sendStatus == StarterPromptsSendStatus.Sending, CanSendNow, true, EffectiveMotionLevel);
                        InvalidateSurface(_sendSurfaceRef);
                    },
                    OnPointerLeave = _ =>
                    {
                        _sendHovered = false;
                        _sendEngine.SetState(_sendStatus == StarterPromptsSendStatus.Sending, CanSendNow, false, EffectiveMotionLevel);
                        InvalidateSurface(_sendSurfaceRef);
                    },
                    Children = [sendSurface],
                };
                inner.Attributes["type"] = "button";
                inner.Attributes["data-slot"] = "arc-starter-prompts-send";
                inner.Attributes["aria-label"] = labels.Send;
                return inner;
            });

            var footer = new Div
            {
                Class = _conversation ? "mt-2 flex h-9 items-center justify-between gap-2" : "mt-1.5 flex h-8 items-center justify-between gap-2",
                Children = [modelChip, statusRow, sendBtn],
            };

            var composer = new Div
            {
                Ref = _composerRef,
                Class = _conversation
                    ? "mt-4 flex flex-col rounded-[20px] border border-border bg-surface pl-4 pr-2 pt-3.5 pb-2 focus-within:border-border-strong transition-colors"
                    : "mt-4 flex flex-col rounded-[20px] border border-border bg-surface px-4 pt-3 pb-2.5 shadow-resting focus-within:border-border-strong transition-colors",
                Children = [inputWrap, footer],
            };
            composer.Attributes["data-slot"] = "arc-starter-prompts-composer";
            children.Add(composer);
        }

        var root = new Div
        {
            Ref = _rootRef,
            OnKeyDown = e =>
            {
                if (e.Key == "Escape" && _sendStatus == StarterPromptsSendStatus.Sending)
                {
                    StopSending();
                    e.StopPropagation();
                }
            },
            Children = children,
        };

        return ArcSpecialAiParts.Style(
            root,
            "arc-starter-prompts",
            _conversation ? "relative flex w-full max-w-[720px] flex-col p-6" : "flex w-full max-w-[680px] flex-col rounded-[28px] border border-border bg-surface p-7 shadow-resting",
            Class,
            Rest);
    }

    // ---- Interaction handlers ----

    private void OnCardActivated(int slotIndex)
    {
        if (_isLoading || slotIndex < 0 || slotIndex >= _cardEngines.Count) return;
        var prompt = _cardEngines[slotIndex].Target;
        if (prompt is not null)
        {
            Pick(prompt);
        }
    }

    private void OnCardPointer(int slotIndex, bool hovered, bool pressed)
    {
        if (slotIndex < 0 || slotIndex >= _cardEngines.Count) return;
        _cardEngines[slotIndex].SetInteraction(hovered, pressed, _focusedCardIndex == slotIndex, EffectiveMotionLevel);
        InvalidateSurface(_cardSurfaceRefs[slotIndex]);
        EnsureLoopRunning();
    }

    private void OnCardFocus(int slotIndex, bool focused)
    {
        if (slotIndex < 0 || slotIndex >= _cardEngines.Count) return;
        if (focused)
        {
            _focusedCardIndex = slotIndex;
        }
        else if (_focusedCardIndex == slotIndex)
        {
            _focusedCardIndex = -1;
        }
        _cardEngines[slotIndex].SetInteraction(false, false, focused, EffectiveMotionLevel);
        InvalidateSurface(_cardSurfaceRefs[slotIndex]);
        EnsureLoopRunning();
    }

    private void OnTabKeyDown(KeyEvent e, int currentIndex)
    {
        if (_tabIds.Count == 0) return;
        int next = currentIndex;
        if (e.Key == "ArrowRight") next = (currentIndex + 1) % _tabIds.Count;
        else if (e.Key == "ArrowLeft") next = (currentIndex + _tabIds.Count - 1) % _tabIds.Count;
        else if (e.Key == "Home") next = 0;
        else if (e.Key == "End") next = _tabIds.Count - 1;
        else if (e.Key == "Enter" || e.Key == " ")
        {
            SelectCategory(_tabIds[currentIndex]);
            e.StopPropagation();
            return;
        }
        else return;

        if (next != currentIndex)
        {
            SelectCategory(_tabIds[next]);
            FocusElement(_tabBtnRefs[next].Current);
            e.StopPropagation();
        }
    }

    private void OnCardKeyDown(KeyEvent e, int currentIndex)
    {
        if (_isLoading) return;
        int liveCount = CountLiveCards();
        if (liveCount == 0) return;

        int cols = Math.Max(1, _gridColumns);
        int next = currentIndex;

        switch (e.Key)
        {
            case "ArrowRight":
                next = (currentIndex + 1) % liveCount;
                break;
            case "ArrowLeft":
                next = (currentIndex + liveCount - 1) % liveCount;
                break;
            case "ArrowDown":
                next = currentIndex + cols < liveCount ? currentIndex + cols : currentIndex % cols;
                if (next >= liveCount) next = liveCount - 1;
                break;
            case "ArrowUp":
                next = currentIndex - cols >= 0
                    ? currentIndex - cols
                    : Math.Min(liveCount - 1, currentIndex + ((liveCount - 1 - currentIndex) / cols) * cols);
                break;
            case "Home":
                next = 0;
                break;
            case "End":
                next = liveCount - 1;
                break;
            case "Enter":
            case " ":
                OnCardActivated(currentIndex);
                e.StopPropagation();
                return;
            default:
                return;
        }

        if (next != currentIndex && next >= 0 && next < _cardBtnRefs.Count)
        {
            int prev = _focusedCardIndex;
            _focusedCardIndex = next;
            if (prev >= 0 && prev < _cardEngines.Count)
            {
                _cardEngines[prev].SetInteraction(false, false, false, EffectiveMotionLevel);
                InvalidateSurface(_cardSurfaceRefs[prev]);
            }
            _cardEngines[next].SetInteraction(false, false, true, EffectiveMotionLevel);
            InvalidateSurface(_cardSurfaceRefs[next]);
            FocusElement(_cardBtnRefs[next].Current);
            EnsureLoopRunning();
            e.StopPropagation();
        }
    }

    private void OnComposerUserInput(string value)
    {
        SetComposerTextInternal(value, resetStatus: false, syncHost: false);
    }

    // ---- Internal state synchronization (imperative, 0 DOM rebuilds) ----

    private void ShowPage(IReadOnlyList<StarterPrompt> page, bool animate, bool fromEmpty = false)
    {
        var level = EffectiveMotionLevel;
        for (int i = 0; i < _cardEngines.Count; i++)
        {
            StarterPrompt? prompt = i < page.Count ? page[i] : null;
            StarterPromptCategory? cat = prompt is null ? null : _deck.CategoryOf(prompt);
            double delay = StarterPromptsToken.StaggerItemSeconds * i;
            _cardEngines[i].SwapTo(prompt, cat, delay, animate && !_isLoading, fromEmpty, level);
            InvalidateSurface(_cardSurfaceRefs[i]);
        }
        SyncCardElements();
        SyncShuffleButton();
    }

    private void SyncTabsAppearance(bool animateGlide)
    {
        var tokens = ArcThemeManager.PeekTokens();
        string activeColor = ArcSpecialAiParts.CssColor(tokens.Foreground);
        string inactiveColor = ArcSpecialAiParts.CssColor(tokens.TextMuted);

        int activeIdx = 0;
        for (int i = 0; i < _tabIds.Count; i++)
        {
            bool active = string.Equals(_tabIds[i], _activeCategory, StringComparison.OrdinalIgnoreCase);
            if (active) activeIdx = i;

            var btn = _tabBtnRefs[i].Current;
            if (btn is null) continue;
            _tabBtnRefs[i].SetTabStop(active);
            btn.SetStyleOverride("color", active ? activeColor : inactiveColor);
        }

        UpdateTabGlideTarget(activeIdx, animateGlide);
    }

    private void UpdateTabGlideTarget(int activeIdx, bool animate)
    {
        if (activeIdx < 0 || activeIdx >= _tabBtnRefs.Count) return;

        var track = _tabsTrackRef.Current;
        var activeBtn = _tabBtnRefs[activeIdx].Current;
        double targetX;
        double targetW;

        if (track is not null && activeBtn is not null)
        {
            var trackRect = track.GetBoundingClientRect();
            var activeRect = activeBtn.GetBoundingClientRect();
            if (activeRect.Width > 1f)
            {
                targetX = activeRect.X - trackRect.X;
                targetW = activeRect.Width;
                if (_tabGlide.MoveTo(targetX, targetW, EffectiveMotionLevel, animate))
                {
                    InvalidateSurface(_tabGlideSurfaceRef);
                }
                return;
            }
        }
        {
            // Layout fallback before first measure pass (e.g. headless pre-layout)
            float cursor = StarterPromptsToken.TabTrackPadding;
            targetX = cursor;
            targetW = 54.0;
            for (int i = 0; i < _tabIds.Count; i++)
            {
                string label = i == 0 ? EffectiveLabels.All : _deck.Tabs[i - 1].Label;
                float estW = 24f + label.Length * 7.2f + (i > 0 && _deck.Tabs[i - 1].Icon is not null ? 20f : 0f);
                if (i == activeIdx)
                {
                    targetX = cursor;
                    targetW = estW;
                    break;
                }
                cursor += estW + 2f;
            }
        }

        if (_tabGlide.MoveTo(targetX, targetW, EffectiveMotionLevel, animate))
        {
            InvalidateSurface(_tabGlideSurfaceRef);
        }
    }

    private void SyncCardElements()
    {
        var labels = EffectiveLabels;
        for (int i = 0; i < _cardBtnRefs.Count; i++)
        {
            var btn = _cardBtnRefs[i].Current;
            if (btn is null) continue;

            var prompt = _cardEngines[i].Target;
            bool live = prompt is not null && !_isLoading;
            _cardBtnRefs[i].SetTabStop(live);
            btn.SetAttributeOverride("aria-disabled", live ? "false" : "true");
            btn.SetAttributeOverride("aria-hidden", (!live && !_isLoading) ? "true" : "false");
            btn.SetStyleOverride("pointer-events", live ? "auto" : "none");

            if (prompt is not null)
            {
                var cat = _deck.CategoryOf(prompt);
                var app = prompt.ResolveApp();
                btn.SetAttributeOverride("aria-label", labels.CardName(prompt.Title, app?.Name, cat?.Label));
                btn.SetAttributeOverride("data-prompt-id", prompt.Id);
            }
            else
            {
                btn.SetAttributeOverride("aria-label", null);
                btn.SetAttributeOverride("data-prompt-id", null);
            }
        }
    }

    private void SyncShuffleButton()
    {
        bool canShuffle = CanShuffleNow;
        _shuffleEngine.SetState(canShuffle, _shuffleHovered);
        InvalidateSurface(_shuffleSurfaceRef);

        if (_shuffleBtnRef.Current is { } btn)
        {
            _shuffleBtnRef.SetTabStop(canShuffle);
            btn.SetAttributeOverride("aria-disabled", canShuffle ? "false" : "true");
            btn.SetStyleOverride("opacity", canShuffle ? "1" : "0.45");
            btn.SetStyleOverride("pointer-events", canShuffle ? "auto" : "none");
        }
    }

    private void SetComposerTextInternal(string text, bool resetStatus, bool syncHost)
    {
        _composerText = text ?? string.Empty;
        if (string.IsNullOrEmpty(_composerText))
        {
            _pickedPrompt = null;
        }
        if (resetStatus && _sendStatus != StarterPromptsSendStatus.Sending)
        {
            SetSendStatus(StarterPromptsSendStatus.Idle, null, simulated: false);
        }
        else if (!resetStatus
            && _sendStatus is StarterPromptsSendStatus.Sent or StarterPromptsSendStatus.Stopped or StarterPromptsSendStatus.Failed
            && !string.IsNullOrEmpty(_composerText))
        {
            SetSendStatus(StarterPromptsSendStatus.Idle, null, simulated: false);
        }

        if (syncHost)
        {
            _composerHost?.SyncValue(_composerText, _sendStatus == StarterPromptsSendStatus.Sending, EffectiveLabels.Composer);
        }
        SyncComposerChrome();
    }

    private void SetSendStatus(StarterPromptsSendStatus status, string? error, bool simulated)
    {
        _successRemaining = _conversation && status == StarterPromptsSendStatus.Sent ? 2.6 : 0;
        _sendStatus = status;
        _sendError = status == StarterPromptsSendStatus.Failed ? error : null;
        _sentSimulated = simulated;

        var labels = EffectiveLabels;
        string statusText = status switch
        {
            StarterPromptsSendStatus.Sending => labels.Sending,
            StarterPromptsSendStatus.Sent => simulated ? labels.SentSimulated : labels.Sent,
            StarterPromptsSendStatus.Stopped => labels.Stopped,
            StarterPromptsSendStatus.Failed => string.IsNullOrWhiteSpace(error) ? labels.Failed : error!,
            _ => string.Empty,
        };

        _statusEngine.SetStatus(status, statusText, EffectiveMotionLevel);
        InvalidateSurface(_statusSurfaceRef);

        _composerHost?.SyncValue(_composerText, status == StarterPromptsSendStatus.Sending, labels.Composer);
        SyncComposerChrome();
        OnSendStatusChanged?.Invoke(status);
        EnsureLoopRunning();
    }

    private void SyncComposerChrome()
    {
        bool sending = _sendStatus == StarterPromptsSendStatus.Sending;
        bool canSend = CanSendNow;
        var labels = EffectiveLabels;

        _sendEngine.SetState(sending, canSend, _sendHovered, EffectiveMotionLevel);
        InvalidateSurface(_sendSurfaceRef);

        if (_sendBtnRef.Current is { } sendBtn)
        {
            sendBtn.SetAttributeOverride("aria-label", sending ? labels.StopSending : labels.Send);
            _sendBtnRef.SetTabStop(canSend);
            sendBtn.SetAttributeOverride("aria-disabled", canSend ? "false" : "true");
            sendBtn.SetStyleOverride("pointer-events", canSend ? "auto" : "none");
        }

        if (_retryBtnRef.Current is { } retryBtn)
        {
            retryBtn.SetStyleOverride("display", _sendStatus == StarterPromptsSendStatus.Failed ? "inline-flex" : "none");
        }

        if (_conversation)
        {
            _modelRef.Current?.SetStyleOverride("display", _sendStatus == StarterPromptsSendStatus.Idle ? "inline-flex" : "none");
            _badge?.Show(_pickedPrompt?.ResolveApp());
            for (int i = 0; i < _cardEngines.Count; i++)
            {
                var card = _cardEngines[i];
                if (card.Selected != _pickedPrompt)
                {
                    card.Selected = _pickedPrompt;
                    InvalidateSurface(_cardSurfaceRefs[i]);
                }
            }
        }

        if (_rootRef.Current is { } rootEl)
        {
            rootEl.SetAttributeOverride("data-send-status", _sendStatus.ToString().ToLowerInvariant());
        }
    }

    private void ApplyComposerTextOpacity(double opacity)
    {
        if (_composerInputWrapRef.Current is { } wrap)
        {
            wrap.SetStyleOverride("opacity", Math.Clamp(opacity, 0.0, 1.0).ToString("0.###", CultureInfo.InvariantCulture));
        }
    }

    private void UpdateResponsiveLayout(double width)
    {
        if (width <= 1.0) return;

        bool narrow = width < StarterPromptsToken.NarrowWidth;
        bool compactShuffle = width < StarterPromptsToken.CompactShuffleWidth;
        int cols = _slotCount > 1 && width >= StarterPromptsToken.TwoColumnMinWidth ? 2 : 1;

        _isNarrow = narrow;
        _isCompactShuffle = compactShuffle;
        _gridColumns = cols;

        if (_rootRef.Current is { } rootEl)
        {
            rootEl.SetStyleOverride("padding", _conversation ? (narrow ? "16px" : "24px") : narrow ? "18px" : "28px");
            rootEl.SetStyleOverride("border-radius", narrow ? "20px" : "28px");
            rootEl.SetAttributeOverride("data-narrow", narrow ? "true" : "false");
            rootEl.SetAttributeOverride("data-compact", compactShuffle ? "true" : "false");
        }

        if (_greetingRef.Current is { } greetingEl)
        {
            greetingEl.SetStyleOverride("font-size", _conversation || narrow ? "20px" : "24px");
            greetingEl.SetStyleOverride("line-height", _conversation ? "22px" : narrow ? "26px" : "30px");
        }

        if (_shuffleLabelRef.Current is { } shuffleLabel)
        {
            shuffleLabel.SetStyleOverride("display", compactShuffle ? "none" : "block");
        }

        if (_conversation)
        {
            _toolbar.Current?.SetStyleOverride("margin-top", narrow ? "16px" : "24px");
            _shuffleBtnRef.Current?.SetStyleOverride("padding", compactShuffle ? "8px" : "8px 12px");
            foreach (var tab in _tabBtnRefs)
                tab.Current?.SetStyleOverride("padding", width < 350 ? "0 6px" : "0 12px");
        }

        if (_gridRef.Current is { } gridEl)
        {
            gridEl.SetStyleOverride("grid-template-columns", cols == 2 ? "repeat(2, minmax(0, 1fr))" : "repeat(1, minmax(0, 1fr))");
        }

        // Re-sync gliding pill target after layout width changes
        int activeIdx = FindActiveTabIndex();
        UpdateTabGlideTarget(activeIdx, animate: false);
    }

    private double MeasureRootWidth()
    {
        if (_rootRef.Current is { } rootEl)
        {
            var rect = rootEl.GetBoundingClientRect();
            if (rect.Width > 1f) return rect.Width;
        }
        return 680.0;
    }

    // ---- Async send completion ----

    private async Task AwaitCustomSendAsync(Task task, int version)
    {
        try
        {
            await task;
        }
        catch (OperationCanceledException)
        {
            return;
        }
        catch (Exception ex)
        {
            if (version != _sendVersion || !IsMounted) return;
            string msg = string.IsNullOrWhiteSpace(ex.Message) ? EffectiveLabels.Failed : ex.Message;
            SetSendStatus(StarterPromptsSendStatus.Failed, msg, simulated: false);
            Announce(EffectiveLabels.FailedAnnouncement(msg));
            return;
        }

        CompleteSend(version, simulated: false);
    }

    private void CompleteSend(int version, bool simulated)
    {
        if (version != _sendVersion || _sendStatus != StarterPromptsSendStatus.Sending)
        {
            return;
        }
        if (simulated && _simulateFailure)
        {
            _simulatedSendActive = false;
            _simulatedSendRemaining = 0;
            SetSendStatus(StarterPromptsSendStatus.Failed, EffectiveLabels.Failed, simulated);
            Announce(EffectiveLabels.Failed);
            return;
        }
        _pickedPrompt = null;
        _composerText = string.Empty;
        _simulatedSendActive = false;
        _simulatedSendRemaining = 0.0;
        SetSendStatus(StarterPromptsSendStatus.Sent, null, simulated);
        Announce(simulated ? EffectiveLabels.SentSimulatedAnnouncement : EffectiveLabels.SentAnnouncement);
    }

    // ---- Single shared UIClock frame loop (auto-stops when settled -> 0 idle timers) ----

    private bool NeedsFrameLoop()
    {
        if (!IsMounted) return false;
        var level = EffectiveMotionLevel;
        if (_simulatedSendActive || _successRemaining > 0) return true;
        if (_tabGlide.IsAnimating) return true;
        if (_shuffleEngine.IsAnimating) return true;
        if (_textFadeActive) return true;
        if (_statusEngine.IsAnimating(level)) return true;
        if (_sendEngine.IsAnimating(level)) return true;
        for (int i = 0; i < _cardEngines.Count; i++)
        {
            if (_cardEngines[i].IsAnimating(level)) return true;
        }
        return false;
    }

    private void EnsureLoopRunning()
    {
        if (!IsMounted) return;
        if (!NeedsFrameLoop())
        {
            StopLoop();
            return;
        }
        if (_frameTimer is not null) return;

        var clock = Root?.Clock;
        if (clock is null) return;

        _hasLastTick = false;
        _frameTimer = clock.Schedule(s_frameInterval, Rt.OnFrameTickAction);
    }

    private void StopLoop()
    {
        _viewport?.Cancel();
        if (_frameTimer is not null)
        {
            _frameTimer.Dispose();
            _frameTimer = null;
        }
        _hasLastTick = false;
    }

    private void OnFrameTick()
    {
        _frameTimer = null;
        if (!IsMounted)
        {
            return;
        }

        if (DemoViewport.Enabled && !_simulatedSendActive &&
            (_viewport ??= new(_rootRef, EnsureLoopRunning)).WaitIfHidden(Root))
            return;

        var clock = Root?.Clock;
        double dt = 0.016;
        if (clock is not null)
        {
            var now = clock.Now;
            if (_hasLastTick)
            {
                dt = Math.Clamp((now - _lastTick).TotalSeconds, 0.001, 0.05);
            }
            _lastTick = now;
            _hasLastTick = true;
        }

        var level = EffectiveMotionLevel;

        // Track responsive root width passively
        if (_containerWidthOverride is null && _rootRef.Current is { } rootEl)
        {
            var br = rootEl.BoundingRect;
            double w = br.IsFinite && br.Width > 1f ? br.Width : rootEl.GetBoundingClientRect().Width;
            if (w > 1.0)
            {
                bool narrow = w < StarterPromptsToken.NarrowWidth;
                bool compact = w < StarterPromptsToken.CompactShuffleWidth;
                int cols = _slotCount > 1 && w >= StarterPromptsToken.TwoColumnMinWidth ? 2 : 1;
                if (narrow != _isNarrow || compact != _isCompactShuffle || cols != _gridColumns)
                {
                    UpdateResponsiveLayout(w);
                }
            }
        }

        // 1. Tab glide pill
        if (_tabGlide.Step(dt, level))
        {
            InvalidateSurface(_tabGlideSurfaceRef);
        }

        // 2. Shuffle icon spin
        if (_shuffleEngine.Step(dt, level))
        {
            InvalidateSurface(_shuffleSurfaceRef);
        }

        // 3. Card slots (staggered crossfade, hover lift/arrow, skeleton breath)
        for (int i = 0; i < _cardEngines.Count; i++)
        {
            if (_cardEngines[i].Step(dt, level))
            {
                InvalidateSurface(_cardSurfaceRefs[i]);
            }
        }

        // 4. Composer text fade-in on card pick (160ms)
        if (_textFadeActive)
        {
            if (level != ArcMotionLevel.Full)
            {
                _textFadeActive = false;
                ApplyComposerTextOpacity(1.0);
            }
            else
            {
                _textFadeElapsed += dt;
                double t = Math.Clamp(_textFadeElapsed / StarterPromptsToken.TextFadeSeconds, 0.0, 1.0);
                ApplyComposerTextOpacity(StarterPromptsToken.EaseStandard(t));
                if (t >= 1.0)
                {
                    _textFadeActive = false;
                }
            }
        }

        // 5. Footer status crossfade / spinner
        if (_statusEngine.Step(dt, level))
        {
            InvalidateSurface(_statusSurfaceRef);
        }

        // 6. Round send button ArrowUp <-> Stop square morph
        if (_sendEngine.Step(dt, level))
        {
            InvalidateSurface(_sendSurfaceRef);
        }

        if (_successRemaining > 0 && (_successRemaining -= dt) <= 0)
            SetSendStatus(StarterPromptsSendStatus.Idle, null, simulated: false);

        // 7. Simulated send countdown
        if (_simulatedSendActive)
        {
            _simulatedSendRemaining -= dt;
            if (_simulatedSendRemaining <= 0.0)
            {
                CompleteSend(_sendVersion, simulated: true);
            }
        }

        if (NeedsFrameLoop() && clock is not null)
        {
            if (_frameTimer is null)
            {
                _frameTimer = clock.Schedule(s_frameInterval, Rt.OnFrameTickAction);
            }
        }
        else if (_frameTimer is null)
        {
            _hasLastTick = false;
        }
    }

    // ---- Helpers ----

    private string NormalizeTabId(string id)
    {
        if (string.Equals(id, StarterPromptsDeck.AllId, StringComparison.OrdinalIgnoreCase))
        {
            return StarterPromptsDeck.AllId;
        }
        for (int i = 0; i < _deck.Tabs.Count; i++)
        {
            if (string.Equals(_deck.Tabs[i].Id, id, StringComparison.OrdinalIgnoreCase))
            {
                return _deck.Tabs[i].Id;
            }
        }
        return StarterPromptsDeck.AllId;
    }

    private int FindActiveTabIndex()
    {
        for (int i = 0; i < _tabIds.Count; i++)
        {
            if (string.Equals(_tabIds[i], _activeCategory, StringComparison.OrdinalIgnoreCase))
            {
                return i;
            }
        }
        return 0;
    }

    private int CountLiveCards()
    {
        int count = 0;
        for (int i = 0; i < _cardEngines.Count; i++)
        {
            if (_cardEngines[i].Target is not null) count++;
        }
        return count;
    }

    private void Announce(string text)
    {
        if (string.IsNullOrEmpty(text)) return;
        LastAnnouncement = text;
        if (_announcerRef.Current is { } el)
        {
            el.SetAttributeOverride("data-announcement", text);
        }
    }

    private static void FocusElement(Element? el)
    {
        el?.Focus();
    }

    private void InvalidateAllSurfaces()
    {
        InvalidateSurface(_tabGlideSurfaceRef);
        InvalidateSurface(_shuffleSurfaceRef);
        for (int i = 0; i < _cardSurfaceRefs.Count; i++)
        {
            InvalidateSurface(_cardSurfaceRefs[i]);
        }
        InvalidateSurface(_statusSurfaceRef);
        InvalidateSurface(_sendSurfaceRef);
    }

    private static void InvalidateSurface(Ref<Element> surfRef)
    {
        if (surfRef.Current is DrawingSurfaceElement surf)
        {
            surf.InvalidatePaint();
        }
    }
}
