using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// Inline AI message translator (1:1 fidelity rebuild of official <c>TKCode.Arc.AiTranslate</c>)
/// engineered on retained <see cref="DrawingSurface"/> layers driven by a single <see cref="UIClock"/> loop
/// with strictly zero per-frame DOM rebuilds and zero idle timers:
/// <list type="bullet">
///   <item>Author byline with avatar initials, role &amp; timestamp, and auto-detected (<c>Detected · Lang</c>) or
///     explicit (<c>Written in Lang</c>) source language badge (hides cleanly when no text; condenses below 380 px).</item>
///   <item>In-place streaming paragraph (<see cref="AiTranslateParagraphEngine"/>): dims old text to 45% over 200 ms,
///     streams chunks every 34 ms with 140 ms per-chunk fade-in, retires one old sentence per new sentence,
///     crossfades cached/original swaps (100 ms out / 160 ms in + 2 px rise), and springs height on a critically
///     damped 0.24 s spring.</item>
///   <item>Language pill switcher with critically damped 0.24 s gliding highlight pill, per-language cache,
///     Original ↔ Translated toggle with crossfading label, Copy → Check spring morph (1.8 s hold),
///     failure recovery with Retry, optional <see cref="Translator"/> async streaming, and optional
///     self-playing <see cref="AutoPlay"/> tour that stops permanently on pointer/key interaction.</item>
///   <item>Responsive Narrow (&lt; 470 px) &amp; Compact (&lt; 380 px) breakpoints, Light/Dark OKLCH parity,
///     <c>Full</c>/<c>Reduced</c>/<c>Off</c> motion compliance, and 100% backward compatibility.</item>
/// </list>
/// </summary>
public sealed partial class AiTranslate : Component
{
    private static readonly TimeSpan s_frameInterval = TimeSpan.FromMilliseconds(16);

    private sealed class Runtime
    {
        public readonly Ref<Element> RootRef = new();
        public readonly Ref<Element> BylineRef = new();
        public readonly Ref<Element> AvatarRef = new();
        public readonly Ref<Element> WhoRef = new();
        public readonly Ref<Element> ChipRef = new();
        public readonly Ref<Element> ChipSurfaceRef = new();
        public readonly Ref<Element> ParagraphSurfaceRef = new();
        public readonly Ref<Element> PillStripRef = new();
        public readonly Ref<Element> PillGlideSurfaceRef = new();
        public readonly List<Ref<Element>> PillBtnRefs = [];
        public readonly Ref<Element> FooterRef = new();
        public readonly Ref<Element> ToggleBtnRef = new();
        public readonly Ref<Element> ToggleSurfaceRef = new();
        public readonly Ref<Element> RetryBtnRef = new();
        public readonly Ref<Element> CopyBtnRef = new();
        public readonly Ref<Element> CopySurfaceRef = new();
        public readonly Ref<Element> StatusRef = new();
        public readonly Ref<Element> StatusSurfaceRef = new();
        public readonly Ref<Element> AnnouncerRef = new();

        public readonly AiTranslateParagraphEngine ParagraphEngine = new();
        public readonly AiTranslatePillGlideEngine PillGlideEngine = new();
        public readonly AiTranslateSlotEngine ChipSlotEngine = new(11f, FontWeight.Medium, alignRight: false);
        public readonly AiTranslateSlotEngine ToggleSlotEngine = new(AiTranslateToken.ActionFontSize, FontWeight.Medium, alignRight: false);
        public readonly AiTranslateSlotEngine StatusSlotEngine = new(AiTranslateToken.StatusFontSize, FontWeight.Normal, alignRight: true);
        public readonly AiTranslateCopyEngine CopyEngine = new();
        public readonly Dictionary<AiTranslateLanguage, string> Cache = [];

        public readonly Action StepFrameAction;
        public readonly Action<ArcThemeState> OnThemeChanged;
        public readonly Action<DrawingSurfacePaintContext> PaintParagraph;
        public readonly Action<DrawingSurfacePaintContext> PaintPillGlide;
        public readonly Action<DrawingSurfacePaintContext> PaintChip;
        public readonly Action<DrawingSurfacePaintContext> PaintToggle;
        public readonly Action<DrawingSurfacePaintContext> PaintCopy;
        public readonly Action<DrawingSurfacePaintContext> PaintStatus;

        public Runtime(AiTranslate owner)
        {
            StepFrameAction = owner.StepFrame;
            OnThemeChanged = owner.OnThemeChanged;
            PaintParagraph = owner.PaintParagraph;
            PaintPillGlide = owner.PaintPillGlide;
            PaintChip = owner.PaintChip;
            PaintToggle = owner.PaintToggle;
            PaintCopy = owner.PaintCopy;
            PaintStatus = owner.PaintStatus;
        }
    }

    private Runtime? _rt;
    private Runtime Rt => _rt ??= new Runtime(this);

    // Structural refs (lazily allocated so discarded parent-rebuild carriers allocate zero refs/engines)
    private Ref<Element> _rootRef => Rt.RootRef;
    private Ref<Element> _bylineRef => Rt.BylineRef;
    private Ref<Element> _avatarRef => Rt.AvatarRef;
    private Ref<Element> _whoRef => Rt.WhoRef;
    private Ref<Element> _chipRef => Rt.ChipRef;
    private Ref<Element> _chipSurfaceRef => Rt.ChipSurfaceRef;
    private Ref<Element> _paragraphSurfaceRef => Rt.ParagraphSurfaceRef;
    private Ref<Element> _pillStripRef => Rt.PillStripRef;
    private Ref<Element> _pillGlideSurfaceRef => Rt.PillGlideSurfaceRef;
    private List<Ref<Element>> _pillBtnRefs => Rt.PillBtnRefs;
    private Ref<Element> _footerRef => Rt.FooterRef;
    private Ref<Element> _toggleBtnRef => Rt.ToggleBtnRef;
    private Ref<Element> _toggleSurfaceRef => Rt.ToggleSurfaceRef;
    private Ref<Element> _retryBtnRef => Rt.RetryBtnRef;
    private Ref<Element> _copyBtnRef => Rt.CopyBtnRef;
    private Ref<Element> _copySurfaceRef => Rt.CopySurfaceRef;
    private Ref<Element> _statusRef => Rt.StatusRef;
    private Ref<Element> _statusSurfaceRef => Rt.StatusSurfaceRef;
    private Ref<Element> _announcerRef => Rt.AnnouncerRef;

    // Retained visual engines
    private AiTranslateParagraphEngine _paragraphEngine => Rt.ParagraphEngine;
    private AiTranslatePillGlideEngine _pillGlideEngine => Rt.PillGlideEngine;
    private AiTranslateSlotEngine _chipSlotEngine => Rt.ChipSlotEngine;
    private AiTranslateSlotEngine _toggleSlotEngine => Rt.ToggleSlotEngine;
    private AiTranslateSlotEngine _statusSlotEngine => Rt.StatusSlotEngine;
    private AiTranslateCopyEngine _copyEngine => Rt.CopyEngine;

    // Cached delegates (zero per-frame allocations)
    private Action _stepFrameAction => Rt.StepFrameAction;
    private Action<ArcThemeState> _onThemeChanged => Rt.OnThemeChanged;
    private Action<DrawingSurfacePaintContext> _paintParagraph => Rt.PaintParagraph;
    private Action<DrawingSurfacePaintContext> _paintPillGlide => Rt.PaintPillGlide;
    private Action<DrawingSurfacePaintContext> _paintChip => Rt.PaintChip;
    private Action<DrawingSurfacePaintContext> _paintToggle => Rt.PaintToggle;
    private Action<DrawingSurfacePaintContext> _paintCopy => Rt.PaintCopy;
    private Action<DrawingSurfacePaintContext> _paintStatus => Rt.PaintStatus;

    // Translation state & cache
    private Dictionary<AiTranslateLanguage, string> _cache => Rt.Cache;
    private AiTranslateLanguage _source = AiTranslateLanguage.English;
    private AiTranslateLanguage _shown = AiTranslateLanguage.English;
    private string _shownText = string.Empty;
    private AiTranslateLanguage? _lastTranslated;
    private AiTranslateState _state = AiTranslateState.Original;
    private (AiTranslateLanguage Language, string Message)? _failure;
    private bool _hasTranslated;
    private AiTranslateRun? _run;
    private bool _initialized;

    // AutoPlay & responsive state
    private int _autoIndex;
    private double _autoWait = AiTranslateToken.AutoPlayStart;
    private bool _autoStopped;
    private bool _narrow;
    private bool _compact;
    private double _lastAppliedParaHeight = double.NaN;
    private string _lastAnnouncement = string.Empty;

    // Single UIClock frame timer (0 timers when idle or unmounted)
    private IDisposable? _frameTimer;
    private DemoViewport? _viewport;
    private bool _themeSubscribed;

    // Backing fields for properties
    private string? _text;
    private AiTranslateLanguage? _sourceLanguage;
    private IReadOnlyList<AiTranslateLanguage>? _languages;
    private AiTranslateLanguage? _value;
    private AiTranslateLanguage? _valueProp;
    private bool _valueExplicit;
    private Func<AiTranslateRequest, IAsyncEnumerable<string>>? _translator;
    private IReadOnlyDictionary<AiTranslateLanguage, string>? _translations;
    private AiTranslateAuthor? _author;
    private string _authorName = "Kenji Sato";
    private string _authorRole = "Release Lead";
    private string? _timestamp;
    private string? _modelName;
    private bool? _autoPlay;
    private AiTranslateSimulation? _simulation;
    private bool? _isSimulated;
    private AiTranslateLabels? _labels;
    private ArcMotionLevel? _motionLevelOverride;
    private double _narrowWidth = AiTranslateToken.NarrowBreakpoint;
    private double _compactWidth = AiTranslateToken.CompactBreakpoint;
    private double? _containerWidthOverride;

    public AiTranslate()
    {
    }

    protected override bool PropsEqual(Component other)
    {
        if (other is not AiTranslate o) return false;
        return string.Equals(_text, o._text, StringComparison.Ordinal)
            && _sourceLanguage == o._sourceLanguage
            && ReferenceEquals(_languages, o._languages)
            && _valueExplicit == o._valueExplicit
            && (!_valueExplicit || _valueProp == o._valueProp)
            && ReferenceEquals(_translator, o._translator)
            && ReferenceEquals(_translations, o._translations)
            && Equals(_author, o._author)
            && string.Equals(_authorName, o._authorName, StringComparison.Ordinal)
            && string.Equals(_authorRole, o._authorRole, StringComparison.Ordinal)
            && string.Equals(_timestamp, o._timestamp, StringComparison.Ordinal)
            && string.Equals(_modelName, o._modelName, StringComparison.Ordinal)
            && _autoPlay == o._autoPlay
            && Equals(_simulation, o._simulation)
            && _isSimulated == o._isSimulated
            && ReferenceEquals(_labels, o._labels)
            && _motionLevelOverride == o._motionLevelOverride
            && _narrowWidth.Equals(o._narrowWidth)
            && _compactWidth.Equals(o._compactWidth)
            && _containerWidthOverride == o._containerWidthOverride
            && HideAuthor == o.HideAuthor
            && Equals(OnLanguageChanged, o.OnLanguageChanged)
            && Equals(OnTranslated, o.OnTranslated)
            && Equals(OnTranslationFailed, o.OnTranslationFailed)
            && Equals(OnCopy, o.OnCopy)
            && Equals(OnReady, o.OnReady)
            && string.Equals(Class, o.Class, StringComparison.Ordinal)
            && Equals(Rest, o.Rest);
    }

    protected override void AdoptProps(Component other)
    {
        var o = (AiTranslate)other;
        Text = o._text;
        SourceLanguage = o._sourceLanguage;
        Languages = o._languages;
        if (o._valueExplicit)
        {
            Value = o._valueProp;
        }
        else if (_valueExplicit)
        {
            _valueExplicit = false;
            _valueProp = null;
        }
        Translator = o._translator;
        Translations = o._translations;
        Author = o._author;
        AuthorName = o._authorName;
        AuthorRole = o._authorRole;
        Timestamp = o._timestamp;
        ModelName = o._modelName;
        AutoPlay = o._autoPlay;
        Simulation = o._simulation;
        IsSimulated = o._isSimulated;
        if (!ReferenceEquals(_labels, o._labels)) Labels = o._labels;
        MotionLevelOverride = o._motionLevelOverride;
        NarrowWidth = o._narrowWidth;
        CompactWidth = o._compactWidth;
        ContainerWidthOverride = o._containerWidthOverride;
        HideAuthor = o.HideAuthor;
        OnLanguageChanged = o.OnLanguageChanged;
        OnTranslated = o.OnTranslated;
        OnTranslationFailed = o.OnTranslationFailed;
        OnCopy = o.OnCopy;
        OnReady = o.OnReady;
        Class = o.Class;
        Rest = o.Rest;
    }

    // ---- Public Properties (100% backward compatible + 1:1 official TKCode.Arc) ----

    /// <summary>The text to translate, in its original language. Changing it clears the cache and shows the new original.</summary>
    public string? Text
    {
        get => _text;
        set
        {
            if (string.Equals(_text, value, StringComparison.Ordinal)) return;
            _text = value;
            if (IsMounted) ResetForText(crossfade: true);
        }
    }

    /// <summary>
    /// The language of <see cref="Text"/>. <c>null</c> auto-detects from the text (<c>Detected · Lang</c>);
    /// setting it explicitly shows <c>Written in Lang</c>.
    /// </summary>
    public AiTranslateLanguage? SourceLanguage
    {
        get => _sourceLanguage;
        set
        {
            if (_sourceLanguage == value) return;
            _sourceLanguage = value;
            if (IsMounted) ResetForText(crossfade: false);
        }
    }

    /// <summary>The languages offered in the pill switcher; <c>null</c> offers all six. Source language is always included.</summary>
    public IReadOnlyList<AiTranslateLanguage>? Languages
    {
        get => _languages;
        set
        {
            if (ReferenceEquals(_languages, value)) return;
            _languages = value;
            if (IsMounted) Invalidate();
        }
    }

    /// <summary>Controlled/programmatic language on screen (<c>null</c> or source = original).</summary>
    public AiTranslateLanguage? Value
    {
        get => _value;
        set
        {
            _valueProp = value;
            _valueExplicit = true;
            if (_value == value) return;
            _value = value;
            if (IsMounted) ApplyValue(crossfade: true);
        }
    }

    /// <summary>Async streaming translator callback receiving <see cref="AiTranslateRequest"/> and yielding text deltas.</summary>
    public Func<AiTranslateRequest, IAsyncEnumerable<string>>? Translator
    {
        get => _translator;
        set
        {
            if (ReferenceEquals(_translator, value)) return;
            _translator = value;
            _cache.Clear();
            if (IsMounted) RefreshImperative(animate: false);
        }
    }

    /// <summary>Ready translations by language, streamed by the simulation when <see cref="Translator"/> is null.</summary>
    public IReadOnlyDictionary<AiTranslateLanguage, string>? Translations
    {
        get => _translations;
        set
        {
            if (ReferenceEquals(_translations, value)) return;
            _translations = value;
            if (IsMounted) RefreshImperative(animate: false);
        }
    }

    /// <summary>Rich author object shown in the byline (takes precedence over <see cref="AuthorName"/> / <see cref="AuthorRole"/>).</summary>
    public AiTranslateAuthor? Author
    {
        get => _author;
        set
        {
            if (ReferenceEquals(_author, value)) return;
            _author = value;
            if (IsMounted) Invalidate();
        }
    }

    /// <summary>Legacy author name used when <see cref="Author"/> and <see cref="Simulation"/> are not set.</summary>
    public string AuthorName
    {
        get => _authorName;
        set
        {
            string next = value ?? string.Empty;
            if (string.Equals(_authorName, next, StringComparison.Ordinal)) return;
            _authorName = next;
            if (IsMounted) Invalidate();
        }
    }

    /// <summary>Legacy author role used when <see cref="Author"/> and <see cref="Simulation"/> are not set.</summary>
    public string AuthorRole
    {
        get => _authorRole;
        set
        {
            string next = value ?? string.Empty;
            if (string.Equals(_authorRole, next, StringComparison.Ordinal)) return;
            _authorRole = next;
            if (IsMounted) Invalidate();
        }
    }

    /// <summary>Timestamp shown after the author's role in the byline.</summary>
    public string? Timestamp
    {
        get => _timestamp ?? PlayingSimulation?.Timestamp ?? "14:22";
        set
        {
            if (string.Equals(_timestamp, value, StringComparison.Ordinal)) return;
            _timestamp = value;
            if (IsMounted) Invalidate();
        }
    }

    /// <summary>Model name credited in the idle status line.</summary>
    public string? ModelName
    {
        get => _modelName ?? PlayingSimulation?.ModelName ?? "Arc Translate · Sonnet";
        set
        {
            if (string.Equals(_modelName, value, StringComparison.Ordinal)) return;
            _modelName = value;
            if (IsMounted) RefreshImperative(animate: false);
        }
    }

    /// <summary>
    /// Tours languages and returns to original automatically until the first pointer or key interaction.
    /// <c>null</c> tours automatically only while a <see cref="Simulation"/> plays.
    /// </summary>
    public bool? AutoPlay
    {
        get => _autoPlay;
        set
        {
            if (_autoPlay == value) return;
            _autoPlay = value;
            if (value == true) _autoStopped = false;
            if (IsMounted) EnsureLoopState();
        }
    }

    /// <summary>Self-playing simulation data used while <see cref="Text"/> is <c>null</c>.</summary>
    public AiTranslateSimulation? Simulation
    {
        get => _simulation;
        set
        {
            if (Equals(_simulation, value)) return;
            _simulation = value;
            if (IsMounted) ResetForText(crossfade: true);
        }
    }

    /// <summary>Appends "Simulated, nothing was sent" to polite announcements. Null defaults to true without a live translator.</summary>
    public bool? IsSimulated
    {
        get => _isSimulated;
        set
        {
            if (_isSimulated == value) return;
            _isSimulated = value;
            if (IsMounted) RefreshImperative(animate: false);
        }
    }

    /// <summary>Localized labels for all UI text and screen-reader announcements.</summary>
    [System.Diagnostics.CodeAnalysis.AllowNull]
    public AiTranslateLabels Labels
    {
        get => _labels ?? AiTranslateLabels.FromLocalization(ArcLocalization.ResolveManager(this));
        set
        {
            _labels = value;
            if (IsMounted) RefreshImperative(animate: false);
        }
    }

    private AiTranslateLabels EffectiveLabels =>
        _labels ?? AiTranslateLabels.ResolveCached(ArcLocalization.ResolveManager(this));

    /// <summary>Optional motion level override for demos and deterministic tests.</summary>
    public ArcMotionLevel? MotionLevelOverride
    {
        get => _motionLevelOverride;
        set
        {
            if (_motionLevelOverride == value) return;
            _motionLevelOverride = value;
            if (IsMounted) RefreshImperative(animate: false);
        }
    }

    /// <summary>Below this width the status line drops under the actions and padding tightens (default 470 px).</summary>
    public double NarrowWidth
    {
        get => _narrowWidth;
        set
        {
            _narrowWidth = value;
            if (IsMounted) ApplyBreakpoints(ResolveCardWidth());
        }
    }

    /// <summary>Below this width the language chip shows only the language name (default 380 px).</summary>
    public double CompactWidth
    {
        get => _compactWidth;
        set
        {
            _compactWidth = value;
            if (IsMounted) ApplyBreakpoints(ResolveCardWidth());
        }
    }

    /// <summary>Optional width override for deterministic responsive testing.</summary>
    public double? ContainerWidthOverride
    {
        get => _containerWidthOverride;
        set
        {
            _containerWidthOverride = value;
            if (IsMounted) ApplyBreakpoints(ResolveCardWidth());
        }
    }

    /// <summary>When true, hides the author byline even when legacy <see cref="AuthorName"/> has a default value.</summary>
    public bool HideAuthor { get; set; }

    /// <summary>Callback invoked when the user selects a language or toggles original: <c>(language, isOriginal)</c>.</summary>
    public Action<AiTranslateLanguage, bool>? OnLanguageChanged { get; set; }

    /// <summary>Callback invoked once a translation finishes streaming: <c>(targetLanguage, translatedText)</c>.</summary>
    public Action<AiTranslateLanguage, string>? OnTranslated { get; set; }

    /// <summary>Callback invoked when a translation fails (never invoked for cancelled runs).</summary>
    public Action<AiTranslateFailedEvent>? OnTranslationFailed { get; set; }

    /// <summary>Callback invoked when the Copy button is clicked with the currently shown text.</summary>
    public Action<string>? OnCopy { get; set; }

    /// <summary>Callback invoked once the component mounts (useful for imperative control and tests).</summary>
    public Action<AiTranslate>? OnReady { get; set; }

    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    // ---- Read-only state & diagnostics ----

    public AiTranslateState State => _state;
    public AiTranslateLanguage EffectiveSourceLanguage => _source;
    public AiTranslateLanguage ShownLanguage => _shown;
    public string ShownText => _shownText;
    public string DisplayedText => _paragraphEngine.DisplayedText;
    public string StreamedText => _paragraphEngine.StreamedText;
    public AiTranslateLanguage? TranslatingTo => _run?.To;
    public AiTranslateLanguage? LastTranslated => _lastTranslated;
    public string? FailureMessage => _failure?.Message;
    public bool IsCopied => _copyEngine.IsCopied;
    public bool IsNarrow => _narrow;
    public bool IsCompact => _compact;
    public int BuildCount { get; private set; }
    public bool HasActiveTimer => _frameTimer is not null;

    internal AiTranslateParagraphEngine ParagraphEngine => _paragraphEngine;
    internal AiTranslatePillGlideEngine PillGlideEngine => _pillGlideEngine;
    internal AiTranslateSlotEngine StatusSlotEngine => _statusSlotEngine;
    internal AiTranslateSlotEngine ToggleSlotEngine => _toggleSlotEngine;
    internal AiTranslateCopyEngine CopyEngine => _copyEngine;

    internal AiTranslateSimulation? PlayingSimulation => _text is null ? _simulation : null;

    internal string OriginalText
    {
        get
        {
            if (_text is not null) return _text;
            if (_simulation is not null) return _simulation.Text ?? string.Empty;
            var fallbackSrc = _sourceLanguage ?? AiTranslateLanguage.English;
            return AiTranslateSimulation.DefaultTranslations.TryGetValue(fallbackSrc, out var txt)
                ? txt
                : AiTranslateSimulation.DefaultTranslations[AiTranslateLanguage.English];
        }
    }

    internal bool HasText => !string.IsNullOrWhiteSpace(OriginalText);

    internal AiTranslateLanguage? GivenSourceLanguage => _sourceLanguage ?? PlayingSimulation?.SourceLanguage;

    internal AiTranslateAuthor? EffectiveAuthor
    {
        get
        {
            if (HideAuthor) return null;
            if (_author is not null) return _author;
            if (PlayingSimulation is { } sim) return sim.Author;
            if (string.IsNullOrWhiteSpace(_authorName)) return null;
            return new AiTranslateAuthor { Name = _authorName, Role = _authorRole };
        }
    }

    internal string EffectiveModelName => ModelName ?? string.Empty;

    internal bool EffectiveAutoPlay => !_autoStopped && HasText && (_autoPlay ?? PlayingSimulation is not null);

    internal bool EffectiveSimulated => _isSimulated ?? (_translator is null || PlayingSimulation is not null);

    internal bool IsCached(AiTranslateLanguage language) => _cache.ContainsKey(language);

    internal List<AiTranslateLanguage> EffectiveLanguages
    {
        get
        {
            var src = _languages ?? AiTranslateText.All;
            var list = new List<AiTranslateLanguage>(src.Count + 1);
            for (int i = 0; i < src.Count; i++)
            {
                if (!list.Contains(src[i])) list.Add(src[i]);
            }
            if (!list.Contains(_source))
            {
                list.Insert(0, _source);
            }
            return list;
        }
    }

    internal string ChipText
    {
        get
        {
            string name = EffectiveLabels.LanguageName(_source);
            if (_compact) return name;
            return GivenSourceLanguage is null ? EffectiveLabels.Detected(name) : EffectiveLabels.WrittenIn(name);
        }
    }

    internal string StatusText => _state switch
    {
        AiTranslateState.Translating when _run is { } run => EffectiveLabels.TranslatingTo(EffectiveLabels.LanguageName(run.To)),
        AiTranslateState.Failed => EffectiveLabels.Failed,
        AiTranslateState.Translated => EffectiveLabels.TranslatedFrom(EffectiveLabels.LanguageName(_source)),
        _ => _hasTranslated ? EffectiveLabels.ShowingOriginal : EffectiveModelName,
    };

    internal string Announcement
    {
        get
        {
            string text = StatusText;
            if (_state == AiTranslateState.Failed && _failure is { } failure && failure.Message.Length > 0)
            {
                text += ". " + failure.Message;
            }
            return EffectiveSimulated && (_hasTranslated || _state != AiTranslateState.Original)
                ? text + ". " + EffectiveLabels.Simulated
                : text;
        }
    }

    private ArcMotionLevel EffectiveMotion => _motionLevelOverride ?? ArcThemeManager.MotionLevel;

    // ---- Lifecycle ----

    protected override void OnMount()
    {
        if (!_themeSubscribed)
        {
            ArcThemeManager.Changed += _onThemeChanged;
            _themeSubscribed = true;
        }

        EnsureInitialized();
        ApplyBreakpoints(ResolveCardWidth());
        _paragraphEngine.Show(_shownText, crossfade: false, EffectiveMotion);
        ApplyValue(crossfade: false);
        RefreshImperative(animate: false);
        EnsureLoopState();
        OnReady?.Invoke(this);
    }

    protected override void OnUnmount()
    {
        if (_themeSubscribed)
        {
            ArcThemeManager.Changed -= _onThemeChanged;
            _themeSubscribed = false;
        }
        CancelRun();
        _paragraphEngine.Settle();
        _copyEngine.Reset();
        StopLoop();
    }

    // ---- Public Imperative Actions ----

    /// <summary>Selects a language (or returns to original if <paramref name="target"/> equals source).</summary>
    public void SelectLanguage(AiTranslateLanguage target)
    {
        StopAutoPlay();
        Pick(target);
    }

    /// <summary>Picks a language; picking the language that just failed retries it.</summary>
    public void Pick(AiTranslateLanguage language)
    {
        if (_state == AiTranslateState.Failed && _failure?.Language == language)
        {
            Retry();
            return;
        }
        PickByUser(language);
    }

    /// <summary>Toggles between Original and the last translated language.</summary>
    public void ToggleOriginal()
    {
        StopAutoPlay();
        if (_run is not null || _shown != _source)
        {
            if (_shown != _source)
            {
                _lastTranslated = _shown;
            }
            PickByUser(_source);
        }
        else if (_lastTranslated is { } last)
        {
            PickByUser(last);
        }
    }

    /// <summary>Retries the last failed translation.</summary>
    public void Retry()
    {
        StopAutoPlay();
        if (_failure is { } failure)
        {
            StartRun(failure.Language);
        }
    }

    /// <summary>Copies the currently visible text and triggers the Copy → Check spring morph.</summary>
    public void CopyText()
    {
        StopAutoPlay();
        string textToCopy = _paragraphEngine.DisplayedText;
        if (string.IsNullOrEmpty(textToCopy)) textToCopy = _shownText;
        _copyEngine.Trigger(EffectiveMotion);
        MarkSurfaceDirty(_copySurfaceRef);
        if (Root?.Input.Clipboard is { } clipboard) _ = clipboard.SetTextAsync(textToCopy);
        OnCopy?.Invoke(textToCopy);
        RefreshImperative(animate: false);
        EnsureLoopState();
    }

    /// <summary>Advances the component clock deterministically in 60 Hz frames (for tests).</summary>
    internal void Advance(double seconds)
    {
        const double frame = 1.0 / 60.0;
        for (double t = 0.0; t < seconds - 1e-9; t += frame)
        {
            StepAll(Math.Min(frame, seconds - t));
        }
    }

    // ---- Core State Machine (1:1 TKCode.Arc AiTranslate) ----

    private void EnsureInitialized()
    {
        if (_initialized) return;
        _initialized = true;
        if (MessageMenu) _autoWait = .25;
        _source = GivenSourceLanguage ?? AiTranslateText.Detect(OriginalText);
        _paragraphEngine.CompactMessage = MessageMenu;
        _shown = _source;
        _shownText = OriginalText;
        _state = AiTranslateState.Original;
    }

    private void ResetForText(bool crossfade)
    {
        CancelRun();
        _cache.Clear();
        _failure = null;
        _lastTranslated = null;
        _hasTranslated = false;
        _source = GivenSourceLanguage ?? AiTranslateText.Detect(OriginalText);
        _paragraphEngine.CompactMessage = MessageMenu;
        _shown = _source;
        _shownText = OriginalText;
        _state = AiTranslateState.Original;
        _value = null;
        _paragraphEngine.Show(_shownText, crossfade, EffectiveMotion);
        RefreshImperative(animate: crossfade);
        EnsureLoopState();
    }

    private void ApplyValue(bool crossfade)
    {
        var target = _value ?? _source;
        if (_run is { } run && run.To == target) return;

        if (_run is not null)
        {
            CancelRun();
            _paragraphEngine.Show(_shownText, crossfade: false, EffectiveMotion);
        }

        if (target == _source || !HasText)
        {
            ShowSettled(_source, OriginalText, crossfade);
            _state = AiTranslateState.Original;
        }
        else if (PlayingSimulation?.FailNextRequest != true && _cache.TryGetValue(target, out var cached))
        {
            ShowSettled(target, cached, crossfade);
            _lastTranslated = target;
            _state = AiTranslateState.Translated;
        }
        else if (_state == AiTranslateState.Failed && _failure?.Language == target)
        {
            return;
        }
        else
        {
            StartRun(target);
            return;
        }

        RefreshImperative(animate: crossfade);
        EnsureLoopState();
    }

    private void ShowSettled(AiTranslateLanguage language, string text, bool crossfade)
    {
        _failure = null;
        _shown = language;
        _shownText = text;
        _paragraphEngine.Show(text, crossfade, EffectiveMotion);
    }

    private void StartRun(AiTranslateLanguage target)
    {
        CancelRun();
        if (target == _source || !HasText) return;

        _failure = null;
        _hasTranslated = true;
        var run = new AiTranslateRun(_source, target);
        _run = run;
        _state = AiTranslateState.Translating;
        _paragraphEngine.BeginStream(_shownText, EffectiveMotion);

        var simulation = PlayingSimulation;
        if (_translator is { } translator && simulation is null)
        {
            _ = PumpAsync(run, translator);
        }
        else
        {
            string? ready = ResolveReadyTranslation(target, simulation);
            if (EffectiveMotion == ArcMotionLevel.Off && Root?.Clock is null)
            {
                if (ready is not null)
                {
                    run.Received.Append(ready);
                    Finish(run);
                    return;
                }
                Fail(run, EffectiveLabels.Missing(EffectiveLabels.LanguageName(target)), null);
                return;
            }
            run.Delay = EffectiveMotion == ArcMotionLevel.Off ? 0.0 : MessageMenu ? .48 : AiTranslateToken.SimulatedLatency;
            if (simulation?.FailNextRequest == true)
            {
                simulation.FailNextRequest = false;
                simulation.OnFailure?.Invoke();
                run.FailedMessage = "The translation service is rate limited. Try again in a moment.";
                run.Delay = Math.Max(.001, run.Delay);
                run.Simulated = null;
                RefreshImperative(animate: true);
                EnsureLoopState();
                return;
            }
            run.Simulated = ready;
            if (run.Delay <= 0.0)
            {
                if (ready is not null)
                {
                    run.Received.Append(ready);
                    Finish(run);
                    return;
                }
                Fail(run, EffectiveLabels.Missing(EffectiveLabels.LanguageName(target)), null);
                return;
            }
        }

        RefreshImperative(animate: true);
        EnsureLoopState();
    }

    private string? ResolveReadyTranslation(AiTranslateLanguage target, AiTranslateSimulation? simulation)
    {
        if (_translations is { } custom && custom.TryGetValue(target, out var given))
        {
            return given;
        }
        if (simulation is not null)
        {
            return simulation.Translation(target);
        }
        // Only fall back to built-in default translations when no custom Text/Translations were provided
        if (_text is null && _translations is null
            && AiTranslateSimulation.DefaultTranslations.TryGetValue(target, out var fallback))
        {
            return fallback;
        }
        return null;
    }

    private async Task PumpAsync(AiTranslateRun run, Func<AiTranslateRequest, IAsyncEnumerable<string>> translator)
    {
        var token = run.Cancellation.Token;
        try
        {
            var request = new AiTranslateRequest(OriginalText, run.From, run.To, token);
            await foreach (var delta in translator(request).WithCancellation(token).ConfigureAwait(false))
            {
                if (!ReferenceEquals(run, _run)) return;
                if (!string.IsNullOrEmpty(delta))
                {
                    lock (run)
                    {
                        run.Pending.Append(delta);
                        run.Received.Append(delta);
                    }
                    EnsureLoopState();
                }
            }
            if (ReferenceEquals(run, _run))
            {
                lock (run)
                {
                    run.SourceDone = true;
                }
                EnsureLoopState();
            }
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested)
        {
            // Aborted by user or unmount; never a failure.
        }
        catch (Exception ex)
        {
            if (ReferenceEquals(run, _run))
            {
                lock (run)
                {
                    run.FailedMessage = ex.Message;
                    run.FailedException = ex;
                }
                EnsureLoopState();
            }
        }
    }

    private void CancelRun()
    {
        if (_run is { } run)
        {
            _run = null;
            run.Cancellation.Cancel();
        }
    }

    private void Finish(AiTranslateRun run)
    {
        _run = null;
        string text;
        lock (run)
        {
            text = run.Received.ToString().Trim();
        }
        _cache[run.To] = text;
        _shown = run.To;
        _shownText = text;
        _lastTranslated = run.To;
        _state = AiTranslateState.Translated;
        _paragraphEngine.EndStream(text, EffectiveMotion);
        RefreshImperative(animate: true);
        OnTranslated?.Invoke(run.To, text);
        EnsureLoopState();
    }

    private void Fail(AiTranslateRun run, string message, Exception? exception)
    {
        _run = null;
        run.Cancellation.Cancel();
        _failure = (run.To, message);
        _state = AiTranslateState.Failed;
        _paragraphEngine.Show(_shownText, crossfade: true, EffectiveMotion);
        RefreshImperative(animate: true);
        OnTranslationFailed?.Invoke(new AiTranslateFailedEvent(run.From, run.To, message, exception));
        EnsureLoopState();
    }

    private void PickByUser(AiTranslateLanguage language)
    {
        var before = _value ?? _source;
        if (_state == AiTranslateState.Failed && language == _shown)
        {
            _failure = null;
            _state = _shown == _source ? AiTranslateState.Original : AiTranslateState.Translated;
        }
        _value = language;
        ApplyValue(crossfade: true);
        if (before != language)
        {
            OnLanguageChanged?.Invoke(language, language == _source);
        }
    }

    private void StopAutoPlay()
    {
        _autoStopped = true;
    }

    // ---- Single UIClock Animation Loop (0 idle timers when settled) ----

    private bool NeedsClock =>
        IsMounted
        && (_run is not null
            || EffectiveAutoPlay
            || _paragraphEngine.IsAnimating
            || _pillGlideEngine.IsAnimating
            || _chipSlotEngine.IsAnimating
            || _toggleSlotEngine.IsAnimating
            || _statusSlotEngine.IsAnimating
            || _copyEngine.IsAnimating);

    private void EnsureLoopState()
    {
        if (NeedsClock)
        {
            if (_frameTimer is null && Root?.Clock is { } clock)
            {
                _frameTimer = clock.Schedule(s_frameInterval, _stepFrameAction);
            }
        }
        else
        {
            StopLoop();
        }
    }

    private void StopLoop()
    {
        _viewport?.Cancel();
        _frameTimer?.Dispose();
        _frameTimer = null;
    }

    private void StepFrame()
    {
        _frameTimer = null;
        if (!IsMounted) return;
        if (!DemoViewport.Enabled && EffectiveAutoPlay && AiVisibleTimer.WaitIfHidden(_rootRef, _stepFrameAction, out _frameTimer)) return;

        if (DemoViewport.Enabled && _run is null && PlayingSimulation is not null && EffectiveAutoPlay &&
            (_viewport ??= new(_rootRef, EnsureLoopState)).WaitIfHidden(Root))
            return;

        StepAll(0.016);
        EnsureLoopState();
    }

    private void StepAll(double dt)
    {
        var motion = EffectiveMotion;

        // 1. Streaming run
        if (_run is { } run)
        {
            if (run.Delay > 0.0)
            {
                run.Delay -= dt;
                if (run.Delay <= 0.0)
                {
                    if (run.FailedMessage is { } failure)
                    {
                        Fail(run, failure, null);
                    }
                    else if (run.Simulated is { } simText)
                    {
                        lock (run)
                        {
                            run.Pending.Append(simText);
                            run.Received.Append(simText);
                            run.SourceDone = true;
                        }
                    }
                    else
                    {
                        Fail(run, EffectiveLabels.Missing(EffectiveLabels.LanguageName(run.To)), null);
                    }
                }
            }
            else
            {
                string? failedMsg = null;
                Exception? failedEx = null;
                lock (run)
                {
                    failedMsg = run.FailedMessage;
                    failedEx = run.FailedException;
                }
                if (failedMsg is not null)
                {
                    Fail(run, failedMsg, failedEx);
                }
                else
                {
                    run.Since = Math.Min(run.Since + dt, 0.25);
                    bool chunkAdded = false;
                    bool done = false;
                    lock (run)
                    {
                        while (run.Since >= AiTranslateToken.ChunkInterval && ReferenceEquals(run, _run)
                               && AiTranslateText.TakeChunk(run.Pending, run.SourceDone, run.To == AiTranslateLanguage.Japanese, run.Chunks, out var chunk))
                        {
                            run.Chunks++;
                            run.Since -= AiTranslateToken.ChunkInterval;
                            _paragraphEngine.Append(chunk, motion);
                            chunkAdded = true;
                        }
                        if (run.SourceDone && run.Pending.Length > 0 && string.IsNullOrWhiteSpace(run.Pending.ToString()))
                        {
                            run.Pending.Clear();
                        }
                        done = ReferenceEquals(run, _run) && run.SourceDone && run.Pending.Length == 0;
                    }
                    if (chunkAdded)
                    {
                        MarkSurfaceDirty(_paragraphSurfaceRef);
                    }
                    if (done)
                    {
                        Finish(run);
                    }
                }
            }
        }

        // 2. AutoPlay tour
        StepAutoPlay(dt, motion);

        // 3. Retained visual engines
        if (_paragraphEngine.Step(dt, motion))
        {
            ApplyParagraphHeightOverride();
            MarkSurfaceDirty(_paragraphSurfaceRef);
        }
        if (_pillGlideEngine.Step(dt, motion))
        {
            MarkSurfaceDirty(_pillGlideSurfaceRef);
        }
        if (_chipSlotEngine.Step(dt, motion))
        {
            MarkSurfaceDirty(_chipSurfaceRef);
        }
        if (_toggleSlotEngine.Step(dt, motion))
        {
            MarkSurfaceDirty(_toggleSurfaceRef);
        }
        if (_statusSlotEngine.Step(dt, motion))
        {
            MarkSurfaceDirty(_statusSurfaceRef);
        }
        if (_copyEngine.Step(dt, motion))
        {
            MarkSurfaceDirty(_copySurfaceRef);
            if (_copyBtnRef.Current is { } copyBtn)
            {
                copyBtn.SetAttributeOverride("aria-label", _copyEngine.IsCopied ? EffectiveLabels.Copied : EffectiveLabels.Copy);
            }
        }
    }

    private void StepAutoPlay(double dt, ArcMotionLevel motion)
    {
        if (!EffectiveAutoPlay || _run is not null) return;

        _autoWait -= dt;
        if (_autoWait > 0.0) return;

        var langs = EffectiveLanguages;
        var tour = new List<AiTranslateLanguage>(langs.Count + 1);
        IEnumerable<AiTranslateLanguage> candidates = PlayingSimulation is { } sim
            ? (sim.Tour ?? FilterTranslated(langs, sim))
            : langs;

        foreach (var l in candidates)
        {
            if (l != _source && langs.Contains(l) && !tour.Contains(l))
            {
                tour.Add(l);
            }
        }
        if (tour.Count == 0)
        {
            _autoStopped = true;
            return;
        }
        tour.Add(_source);

        var next = tour[_autoIndex % tour.Count];
        _autoIndex++;
        _autoWait = MessageMenu ? (next == _source ? 2.1 : 2.55) : AiTranslateToken.AutoPlayDwell;
        if (MessageMenu) _cache.Remove(next);
        if (motion != ArcMotionLevel.Full)
        {
            // Reduced / Off motion: translate once and stop.
            _autoStopped = true;
        }
        if (_state == AiTranslateState.Failed)
        {
            _failure = null;
        }
        _value = next;
        ApplyValue(crossfade: true);
    }

    private IEnumerable<AiTranslateLanguage> FilterTranslated(List<AiTranslateLanguage> langs, AiTranslateSimulation sim)
    {
        for (int i = 0; i < langs.Count; i++)
        {
            var l = langs[i];
            if (sim.Translation(l) is not null || (_translations is not null && _translations.ContainsKey(l)))
            {
                yield return l;
            }
        }
    }

    // ---- Imperative Visual Synchronization (0 DOM rebuilds) ----

    private void OnThemeChanged(ArcThemeState _)
    {
        if (!IsMounted) return;
        RefreshImperative(animate: false);
    }

    private float ResolveCardWidth()
    {
        if (_containerWidthOverride.HasValue) return (float)_containerWidthOverride.Value;
        if (_rootRef.Current is { } root)
        {
            var box = root.GetBoundingClientRect();
            if (box.Width > 1f) return box.Width;
        }
        return AiTranslateToken.CardMaxWidth;
    }

    private void ApplyBreakpoints(float width)
    {
        bool narrow = width > 1f && width < _narrowWidth;
        bool compact = width > 1f && width < _compactWidth;
        bool changed = narrow != _narrow || compact != _compact;
        _narrow = narrow;
        _compact = compact;

        if (_rootRef.Current is { } root)
        {
            root.SetAttributeOverride("data-narrow", narrow ? "true" : "false");
            root.SetAttributeOverride("data-compact", compact ? "true" : "false");
            root.SetStyleOverride("padding", MessageMenu ? (narrow ? "16px" : "20px") : narrow
                ? "16px 16px 12px 16px"
                : "18px 20px 14px 20px");
        }
        if (_footerRef.Current is { } footer)
        {
            footer.SetStyleOverride("flex-direction", narrow ? "column" : "row");
            footer.SetStyleOverride("align-items", narrow ? "flex-start" : "center");
        }
        _statusSlotEngine.AlignRight = !narrow;

        if (changed)
        {
            RefreshImperative(animate: false);
        }
    }

    private void RefreshImperative(bool animate)
    {
        var motion = EffectiveMotion;
        var tokens = ArcThemeManager.Tokens;
        var langs = EffectiveLanguages;
        var onScreen = _run?.To ?? _shown;
        bool hasText = HasText;

        // Root state attributes
        if (_rootRef.Current is { } root)
        {
            root.SetAttributeOverride("data-state", _state.ToString().ToLowerInvariant());
            root.SetAttributeOverride("data-lang", AiTranslateText.Code(onScreen));
            root.SetAttributeOverride("aria-label", EffectiveLabels.Region(EffectiveAuthor?.Name));
        }

        // Source chip
        if (_chipRef.Current is { } chipEl)
        {
            chipEl.SetStyleOverride("display", hasText ? "inline-flex" : "none");
        }
        _chipSlotEngine.Show(ChipText, AiTranslateSlotGlyph.None, AiTranslateSlotTone.Secondary, pulse: false, motion, animate: false);
        MarkSurfaceDirty(_chipSurfaceRef);

        // Paragraph surface + spring height
        ApplyParagraphHeightOverride();
        if (_paragraphSurfaceRef.Current is { } paraEl)
        {
            paraEl.SetAttributeOverride("aria-label", _paragraphEngine.DisplayedText);
            paraEl.SetAttributeOverride("aria-busy", _state == AiTranslateState.Translating ? "true" : "false");
            paraEl.SetAttributeOverride("lang", AiTranslateText.Code(onScreen));
        }
        MarkSurfaceDirty(_paragraphSurfaceRef);

        // Language pill strip & gliding highlight
        int activeIdx = 0;
        for (int i = 0; i < langs.Count && i < _pillBtnRefs.Count; i++)
        {
            bool active = langs[i] == onScreen;
            if (active) activeIdx = i;
            if (_pillBtnRefs[i].Current is { } btnEl)
            {
                btnEl.SetAttributeOverride("aria-pressed", active ? "true" : "false");
                btnEl.SetAttributeOverride("data-active", active ? "true" : "false");
                btnEl.SetStyleOverride("color", ArcSpecialAiParts.CssColor(active ? tokens.Foreground : tokens.TextSecondary));
                btnEl.SetStyleOverride("opacity", hasText ? "1" : "0.45");
                btnEl.SetStyleOverride("pointer-events", hasText ? "auto" : "none");
            }
        }
        UpdatePillGlide(activeIdx, animate, motion);
        MarkSurfaceDirty(_pillGlideSurfaceRef);

        // Original <-> Translation toggle
        bool showsTranslation = _run is not null || _shown != _source;
        bool toggleEnabled = showsTranslation || _lastTranslated is not null;
        string toggleLabel = showsTranslation || _lastTranslated is null ? EffectiveLabels.ShowOriginal : EffectiveLabels.ShowTranslation;
        bool togglePressed = !showsTranslation && _lastTranslated is not null;

        _toggleSlotEngine.Show(toggleLabel, AiTranslateSlotGlyph.Eye, AiTranslateSlotTone.Secondary, pulse: false, motion, animate);
        if (_toggleBtnRef.Current is { } toggleBtn)
        {
            toggleBtn.SetStyleOverride("opacity", toggleEnabled ? "1" : "0.45");
            toggleBtn.SetStyleOverride("pointer-events", toggleEnabled ? "auto" : "none");
            toggleBtn.SetAttributeOverride("aria-pressed", togglePressed ? "true" : "false");
            toggleBtn.SetAttributeOverride("aria-label", toggleLabel);
        }
        MarkSurfaceDirty(_toggleSurfaceRef);

        // Retry button (visible only on failure)
        if (_retryBtnRef.Current is { } retryBtn)
        {
            retryBtn.SetStyleOverride("display", _state == AiTranslateState.Failed ? "inline-flex" : "none");
        }

        // Copy button
        if (_copyBtnRef.Current is { } copyBtn)
        {
            copyBtn.SetAttributeOverride("aria-label", _copyEngine.IsCopied ? EffectiveLabels.Copied : EffectiveLabels.Copy);
            copyBtn.SetStyleOverride("opacity", hasText ? "1" : "0.45");
            copyBtn.SetStyleOverride("pointer-events", hasText ? "auto" : "none");
        }
        MarkSurfaceDirty(_copySurfaceRef);

        // Status slot
        var statusGlyph = _state == AiTranslateState.Failed ? AiTranslateSlotGlyph.Warning : AiTranslateSlotGlyph.Sparkles;
        var statusTone = _state switch
        {
            AiTranslateState.Failed => AiTranslateSlotTone.Warning,
            AiTranslateState.Translating => AiTranslateSlotTone.Accent,
            _ => AiTranslateSlotTone.Muted,
        };
        bool pulse = _state == AiTranslateState.Translating;
        _statusSlotEngine.Show(StatusText, statusGlyph, statusTone, pulse, motion, animate);
        MarkSurfaceDirty(_statusSurfaceRef);

        _messageActions?.Sync();
        // Polite screen-reader announcer
        Announce(Announcement);
    }

    private void UpdatePillGlide(int activeIdx, bool animate, ArcMotionLevel motion)
    {
        float pad = AiTranslateToken.PillTrackPadding;
        var stripEl = _pillStripRef.Current;
        var tabEl = activeIdx >= 0 && activeIdx < _pillBtnRefs.Count ? _pillBtnRefs[activeIdx].Current : null;

        if (stripEl is not null && tabEl is not null)
        {
            var stripBox = stripEl.GetBoundingClientRect();
            var tabBox = tabEl.GetBoundingClientRect();
            if (tabBox.Width > 1f && tabBox.Height > 1f)
            {
                double x = Math.Max(pad, tabBox.Left - stripBox.Left);
                double y = Math.Max(pad, tabBox.Top - stripBox.Top);
                _pillGlideEngine.MoveTo(x, y, tabBox.Width, tabBox.Height, motion, animate && _pillGlideEngine.HasTarget);
                return;
            }
        }

        // Deterministic fallback before first layout pass
        double estW = 72.0;
        _pillGlideEngine.MoveTo(pad + activeIdx * (estW + 2.0), pad, estW, AiTranslateToken.PillHeight, motion, animate && _pillGlideEngine.HasTarget);
    }

    private void ApplyParagraphHeightOverride()
    {
        double h = Math.Max(MessageMenu ? 19 : AiTranslateToken.TextLineHeight, Math.Ceiling(_paragraphEngine.DisplayedHeight));
        if (!double.IsNaN(_lastAppliedParaHeight) && Math.Abs(h - _lastAppliedParaHeight) < 0.5) return;
        _lastAppliedParaHeight = h;
        if (_paragraphSurfaceRef.Current is { } paraEl)
        {
            paraEl.SetStyleOverride("height", FormattableString.Invariant($"{h:0}px"));
        }
    }

    private void Announce(string text)
    {
        if (string.IsNullOrEmpty(text) || string.Equals(text, _lastAnnouncement, StringComparison.Ordinal)) return;
        _lastAnnouncement = text;
        if (_announcerRef.Current is { } announcer)
        {
            announcer.SetAttributeOverride("aria-label", text);
        }
    }

    private static void MarkSurfaceDirty(Ref<Element> surfaceRef)
    {
        if (surfaceRef.Current is DrawingSurfaceElement surf)
        {
            surf.InvalidatePaint();
        }
    }

    // ---- Retained DrawingSurface Paint Callbacks ----

    private void PaintParagraph(DrawingSurfacePaintContext ctx)
    {
        var motion = EffectiveMotion;
        var tokens = ArcThemeManager.Tokens;
        var bounds = new Rect(0f, 0f, ctx.ContentBox.Width, ctx.ContentBox.Height);
        bool heightChanged = _paragraphEngine.Measure(bounds.Width, ctx.TextEngine, tokens, motion);
        _paragraphEngine.Paint(ctx.DrawingContext, bounds, tokens, ctx.TextEngine, motion);
        if (heightChanged || _paragraphEngine.IsHeightAnimating)
        {
            ApplyParagraphHeightOverride();
            EnsureLoopState();
        }
    }

    private void PaintPillGlide(DrawingSurfacePaintContext ctx)
    {
        // Re-sync target rect once layout bounds are available
        var langs = EffectiveLanguages;
        var onScreen = _run?.To ?? _shown;
        int activeIdx = langs.IndexOf(onScreen);
        if (activeIdx >= 0)
        {
            UpdatePillGlide(activeIdx, animate: false, EffectiveMotion);
        }
        var bounds = new Rect(0f, 0f, ctx.ContentBox.Width, ctx.ContentBox.Height);
        _pillGlideEngine.Paint(ctx.DrawingContext, bounds, ArcThemeManager.Tokens);
    }

    private void PaintChip(DrawingSurfacePaintContext ctx)
        => _chipSlotEngine.Paint(ctx.DrawingContext, new Rect(0f, 0f, ctx.ContentBox.Width, ctx.ContentBox.Height), ArcThemeManager.Tokens, ctx.TextEngine);

    private void PaintToggle(DrawingSurfacePaintContext ctx)
        => _toggleSlotEngine.Paint(ctx.DrawingContext, new Rect(0f, 0f, ctx.ContentBox.Width, ctx.ContentBox.Height), ArcThemeManager.Tokens, ctx.TextEngine);

    private void PaintCopy(DrawingSurfacePaintContext ctx)
        => _copyEngine.Paint(ctx.DrawingContext, new Rect(0f, 0f, ctx.ContentBox.Width, ctx.ContentBox.Height), ArcThemeManager.Tokens);

    private void PaintStatus(DrawingSurfacePaintContext ctx)
        => _statusSlotEngine.Paint(ctx.DrawingContext, new Rect(0f, 0f, ctx.ContentBox.Width, ctx.ContentBox.Height), ArcThemeManager.Tokens, ctx.TextEngine);

    // ---- Single-Build DOM Structure (0 per-frame rebuilds) ----

    protected override Node Build()
    {
        BuildCount++;
        _ = _labels is null ? AiTranslateLabels.ResolveCached(ArcLocalization.ResolveManager(this)) : null;
        EnsureInitialized();

        if (MessageMenu) return BuildMessage();
        var langs = EffectiveLanguages;
        var author = EffectiveAuthor;
        var tokens = ArcThemeManager.Tokens;
        var onScreen = _run?.To ?? _shown;

        // Sync pill button refs count with EffectiveLanguages
        while (_pillBtnRefs.Count < langs.Count) _pillBtnRefs.Add(new Ref<Element>());
        while (_pillBtnRefs.Count > langs.Count) _pillBtnRefs.RemoveAt(_pillBtnRefs.Count - 1);

        // 1. Header byline + detected/written-in source badge
        var bylineChildren = new NodeList(2);
        if (author is not null)
        {
            string initials = AiTranslateText.InitialsFor(author.Name);
            string? ts = Timestamp;
            string meta = BuildMeta(author.Role, ts);

            bylineChildren.Add(new Div
            {
                Ref = _whoRef,
                Class = "flex items-center gap-2.5 min-w-0",
                Children =
                [
                    new Span(initials)
                    {
                        Ref = _avatarRef,
                        Class = "inline-flex size-8 shrink-0 items-center justify-center rounded-pill bg-accent-subtle text-xs font-semibold text-accent",
                    },
                    new Div
                    {
                        Class = "flex flex-col min-w-0",
                        Children =
                        [
                            new UIText(author.Name) { Class = "text-[14px] font-medium text-foreground truncate" },
                            meta.Length > 0
                                ? new UIText(meta) { Class = "text-[12px] text-muted truncate" }
                                : new Div { Class = "hidden" },
                        ],
                    },
                ],
            });
        }

        var chipSurface = new DrawingSurface(_paintChip)
        {
            Ref = _chipSurfaceRef,
            Class = "h-[16px] w-[112px] pointer-events-none",
            Role = Role.Image,
        };
        chipSurface.Attributes["aria-hidden"] = "true";

        var chip = new Span
        {
            Ref = _chipRef,
            Class = "inline-flex items-center gap-1.5 rounded-pill border border-border-subtle bg-surface-muted px-2.5 py-0.5 text-[11px] font-medium text-secondary shrink-0",
            Children =
            [
                ArcSpecialAiParts.Glyph(ArcIcons.Languages, "size-3 text-muted shrink-0"),
                chipSurface,
            ],
        };
        chip.Attributes["data-slot"] = "arc-ai-translate-chip";
        bylineChildren.Add(chip);

        var header = new Div
        {
            Ref = _bylineRef,
            Class = author is not null
                ? "flex flex-wrap items-center justify-between gap-2"
                : "flex flex-wrap items-center justify-start gap-2",
            Children = bylineChildren,
        };

        // 2. Retained Paragraph DrawingSurface (height springs imperatively via SetStyleOverride)
        var paragraphSurface = new DrawingSurface(_paintParagraph)
        {
            Ref = _paragraphSurfaceRef,
            Class = "block w-full min-h-[24px] overflow-hidden",
            Role = Role.Image,
        };
        paragraphSurface.Attributes["data-slot"] = "arc-ai-translate-paragraph";
        paragraphSurface.Attributes["aria-label"] = _shownText;

        // 3. Language pill switcher track with retained gliding highlight DrawingSurface
        var pillGlideSurface = new DrawingSurface(_paintPillGlide)
        {
            Ref = _pillGlideSurfaceRef,
            Class = "absolute inset-0 w-full h-full pointer-events-none",
            Role = Role.Image,
        };
        pillGlideSurface.Attributes["aria-hidden"] = "true";

        var pillButtons = new NodeList(langs.Count + 1);
        pillButtons.Add(pillGlideSurface);
        for (int i = 0; i < langs.Count; i++)
        {
            var lang = langs[i];
            bool active = lang == onScreen;
            string label = lang == _source
                ? EffectiveLabels.NativeName(lang)
                : EffectiveLabels.NativeName(lang);
            var btn = new UIButton(label)
            {
                Key = lang.ToString(),
                Ref = _pillBtnRefs[i],
                Class = "relative z-10 inline-flex h-[28px] items-center justify-center rounded-pill px-2.5 text-[12px] font-medium cursor-pointer bg-transparent border-0 transition-colors",
                OnClick = _ => SelectLanguage(lang),
            };
            btn.Attributes["type"] = "button";
            btn.Attributes["data-slot"] = "arc-ai-translate-lang";
            btn.Attributes["data-lang"] = AiTranslateText.Code(lang);
            btn.Attributes["aria-pressed"] = active ? "true" : "false";
            pillButtons.Add(btn);
        }

        var pillStrip = new Div
        {
            Ref = _pillStripRef,
            Class = "relative inline-flex flex-wrap items-center gap-0.5 rounded-pill border border-border-subtle bg-surface-muted p-[3px]",
            Children = pillButtons,
        };
        pillStrip.Attributes["data-slot"] = "arc-ai-translate-langs";
        pillStrip.Attributes["role"] = "group";
        pillStrip.Attributes["aria-label"] = EffectiveLabels.TranslateTo;

        // 4. Footer: Toggle (Show original / Show translation), Retry, Copy -> Check, Status slot
        var toggleSurface = new DrawingSurface(_paintToggle)
        {
            Ref = _toggleSurfaceRef,
            Class = "h-[20px] w-[124px] pointer-events-none",
            Role = Role.Image,
        };
        toggleSurface.Attributes["aria-hidden"] = "true";

        var toggleBtn = new UIButton
        {
            Ref = _toggleBtnRef,
            Class = "inline-flex h-[32px] items-center rounded-pill px-2.5 text-[13px] font-medium text-secondary hover:bg-surface-muted hover:text-foreground transition-colors cursor-pointer bg-transparent border-0",
            OnClick = _ => ToggleOriginal(),
            Children = [toggleSurface],
        };
        toggleBtn.Attributes["type"] = "button";
        toggleBtn.Attributes["data-slot"] = "arc-ai-translate-original";

        var retryBtn = new UIButton
        {
            Ref = _retryBtnRef,
            Class = "inline-flex h-[32px] items-center gap-1.5 rounded-pill px-2.5 text-[13px] font-medium text-secondary hover:bg-surface-muted hover:text-foreground transition-colors cursor-pointer bg-transparent border-0",
            OnClick = _ => Retry(),
            Children =
            [
                ArcSpecialAiParts.Glyph(ArcIcons.RotateCcw, "size-3.5 text-secondary"),
                new UIText(EffectiveLabels.Retry) { Class = "text-[13px] font-medium" },
            ],
        };
        retryBtn.Attributes["type"] = "button";
        retryBtn.Attributes["data-slot"] = "arc-ai-translate-retry";

        var copySurface = new DrawingSurface(_paintCopy)
        {
            Ref = _copySurfaceRef,
            Class = "size-[18px] pointer-events-none",
            Role = Role.Image,
        };
        copySurface.Attributes["aria-hidden"] = "true";

        var copyBtn = new UIButton
        {
            Ref = _copyBtnRef,
            Class = "inline-flex size-[32px] items-center justify-center rounded-pill text-secondary hover:bg-surface-muted hover:text-foreground transition-colors cursor-pointer bg-transparent border-0",
            OnClick = _ => CopyText(),
            Children = [copySurface],
        };
        copyBtn.Attributes["type"] = "button";
        copyBtn.Attributes["data-slot"] = "arc-ai-translate-copy";
        copyBtn.Attributes["aria-label"] = EffectiveLabels.Copy;

        var actionsRow = new Div
        {
            Class = "flex flex-wrap items-center gap-1",
            Children = [toggleBtn, retryBtn, copyBtn],
        };
        actionsRow.Attributes["data-slot"] = "arc-ai-translate-actions";

        var statusSurface = new DrawingSurface(_paintStatus)
        {
            Ref = _statusSurfaceRef,
            Class = "h-[20px] w-[200px] pointer-events-none",
            Role = Role.Image,
        };
        statusSurface.Attributes["aria-hidden"] = "true";

        var statusWrap = new Div
        {
            Ref = _statusRef,
            Class = "flex items-center shrink-0",
            Children = [statusSurface],
        };
        statusWrap.Attributes["data-slot"] = "arc-ai-translate-status";

        var footer = new Div
        {
            Ref = _footerRef,
            Class = "flex items-center justify-between gap-2 border-t border-border-subtle pt-2.5",
            Children = [actionsRow, statusWrap],
        };

        var announcer = new Div
        {
            Ref = _announcerRef,
            Class = "sr-only",
        };
        announcer.Attributes["data-slot"] = "arc-ai-translate-announcer";
        announcer.Attributes["aria-live"] = "polite";

        var root = new Div
        {
            Ref = _rootRef,
            OnPointerDown = _ => StopAutoPlay(),
            OnKeyDown = _ => StopAutoPlay(),
            Children =
            [
                header,
                paragraphSurface,
                pillStrip,
                footer,
                announcer,
                new DrawingSurface
                {
                    Class = "pointer-events-none absolute inset-x-0 top-0 h-px",
                    OnContentBoxChanged = (box, _) =>
                    {
                        if (box.Width > 0 && !_containerWidthOverride.HasValue) ApplyBreakpoints(box.Width + 2);
                    },
                },
            ],
        };
        root.Attributes["role"] = "region";
        root.Attributes["data-state"] = _state.ToString().ToLowerInvariant();

        return ArcSpecialAiParts.Style(
            root,
            "arc-ai-translate",
            "relative flex w-full max-w-[620px] flex-col gap-3.5 rounded-[16px] border border-border bg-surface px-5 pt-[18px] pb-[14px] shadow-resting text-foreground",
            Class,
            Rest);
    }

    private static string BuildMeta(string? role, string? timestamp)
    {
        bool hasRole = !string.IsNullOrWhiteSpace(role);
        bool hasTs = !string.IsNullOrWhiteSpace(timestamp);
        if (hasRole && hasTs) return string.Concat(role, " · ", timestamp);
        if (hasRole) return role!;
        if (hasTs) return timestamp!;
        return string.Empty;
    }
}
