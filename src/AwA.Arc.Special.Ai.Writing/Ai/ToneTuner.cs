using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// Interactive AI brand-voice &amp; writing tone tuner (1:1 fidelity rebuild of official <c>TKCode.Arc.ToneTuner</c>)
/// engineered on retained <see cref="DrawingSurface"/> layers driven by a single <see cref="UIClock"/> loop
/// with strictly zero per-frame DOM rebuilds and zero idle timers:
/// <list type="bullet">
///   <item>Recipient header with avatar initials, name, subject, and retained changed-word pill badge.</item>
///   <item>Voice preset chips (Friendly, Confident, Empathetic) with toggle-back-to-neutral semantics and
///     imperative active styling (0 DOM rebuilds).</item>
///   <item>Interactive 3-stop Formality (Casual / Balanced / Formal) and Detail (Brief / Standard / Detailed)
///     sliders rendered on retained <see cref="DrawingSurface"/>s with <c>0.18 s</c> spring thumbs, pointer drag
///     scrubbing, and Left/Right/Home/End keyboard navigation.</item>
///   <item>Retained multi-paragraph message surface (<see cref="ToneTunerMessageEngine"/>): per-sentence crossfade
///     (<c>100 ms</c> fade-out → atomic swap → <c>160 ms</c> fade-in) leaving unchanged sentences untouched,
///     word-level diff highlights (<c>WordDiff</c>) fading over <c>160 ms</c>, reserved height across voices,
///     and bounce-free <c>0.26 s</c> critically damped height spring.</item>
///   <item>Footer with polite live status region (glyph + shimmering Rewriting label + settings suffix), Retry on
///     failure, Changes switch, Reset, and Copy → Check spring morph (<c>1.6 s</c> hold).</item>
///   <item>Responsive Stacked (&lt; 520 px) &amp; Compact (&lt; 400 px) breakpoints, Light/Dark OKLCH parity,
///     <c>Full</c>/<c>Reduced</c>/<c>Off</c> motion compliance, and 100% backward compatibility.</item>
/// </list>
/// </summary>
public sealed partial class ToneTuner : Component
{
    private const string DefaultOriginalText =
        "We are moving the v2.4 launch to Thursday afternoon so QA can finish verifying the offline sync migration. All API endpoints remain backwards compatible.";

    private static readonly TimeSpan s_frameInterval = TimeSpan.FromMilliseconds(16);
    private static readonly ToneVoice[] s_voices =
        [ToneVoice.Neutral, ToneVoice.Friendly, ToneVoice.Confident, ToneVoice.Empathetic];

    private sealed class Runtime
    {
        public readonly Ref<Element> RootRef = new();
        public readonly Ref<Element> CountWrapRef = new();
        public readonly Ref<Element> CountSurfaceRef = new();
        public readonly Ref<Element> PresetsRowRef = new();
        public readonly List<Ref<Element>> ChipRefs = [];
        public readonly List<Ref<Element>> ChipIconRefs = [];
        public readonly Ref<Element> SlidersRowRef = new();
        public readonly Ref<Element> FormalityWrapRef = new();
        public readonly Ref<Element> FormalitySurfaceRef = new();
        public readonly Ref<Element> DetailWrapRef = new();
        public readonly Ref<Element> DetailSurfaceRef = new();
        public readonly Ref<Element> MessageBoxRef = new();
        public readonly Ref<Element> MessageSurfaceRef = new();
        public readonly Ref<Element> StatusSurfaceRef = new();
        public readonly Ref<Element> RetryBtnRef = new();
        public readonly Ref<Element> ChangesBtnRef = new();
        public readonly Ref<Element> ChangesSurfaceRef = new();
        public readonly Ref<Element> ResetBtnRef = new();
        public readonly Ref<Element> CopyBtnRef = new();
        public readonly Ref<Element> CopySurfaceRef = new();
        public readonly Ref<Element> AnnouncerRef = new();

        public readonly ToneTunerMessageEngine MessageEngine = new();
        public readonly ToneTunerSliderEngine FormalityEngine = new();
        public readonly ToneTunerSliderEngine DetailEngine = new();
        public readonly ToneTunerStatusEngine StatusEngine = new();
        public readonly ToneTunerCountEngine CountEngine = new();
        public readonly ToneTunerSwitchEngine SwitchEngine = new();
        public readonly ToneTunerCopyEngine CopyEngine = new();

        public readonly Dictionary<ToneSettings, string> Landed = [];

        public readonly Action StepFrameAction;
        public readonly Action<ArcThemeState> OnThemeChanged;
        public readonly Action<DrawingSurfacePaintContext> PaintMessage;
        public readonly Action<DrawingSurfacePaintContext> PaintFormality;
        public readonly Action<DrawingSurfacePaintContext> PaintDetail;
        public readonly Action<DrawingSurfacePaintContext> PaintStatus;
        public readonly Action<DrawingSurfacePaintContext> PaintCount;
        public readonly Action<DrawingSurfacePaintContext> PaintSwitch;
        public readonly Action<DrawingSurfacePaintContext> PaintCopy;

        public Runtime(ToneTuner owner)
        {
            StepFrameAction = owner.StepFrame;
            OnThemeChanged = owner.HandleThemeChanged;
            PaintMessage = owner.PaintMessage;
            PaintFormality = owner.PaintFormality;
            PaintDetail = owner.PaintDetail;
            PaintStatus = owner.PaintStatus;
            PaintCount = owner.PaintCount;
            PaintSwitch = owner.PaintSwitch;
            PaintCopy = owner.PaintCopy;
        }
    }

    private Runtime? _rt;
    private Runtime Rt => _rt ??= new Runtime(this);

    // Structural refs (lazily allocated on mount/build so discarded parent-rebuild carriers allocate zero refs/engines)
    private Ref<Element> _rootRef => Rt.RootRef;
    private Ref<Element> _countWrapRef => Rt.CountWrapRef;
    private Ref<Element> _countSurfaceRef => Rt.CountSurfaceRef;
    private Ref<Element> _presetsRowRef => Rt.PresetsRowRef;
    private List<Ref<Element>> _chipRefs => Rt.ChipRefs;
    private List<Ref<Element>> _chipIconRefs => Rt.ChipIconRefs;
    private Ref<Element> _slidersRowRef => Rt.SlidersRowRef;
    private Ref<Element> _formalityWrapRef => Rt.FormalityWrapRef;
    private Ref<Element> _formalitySurfaceRef => Rt.FormalitySurfaceRef;
    private Ref<Element> _detailWrapRef => Rt.DetailWrapRef;
    private Ref<Element> _detailSurfaceRef => Rt.DetailSurfaceRef;
    private Ref<Element> _messageBoxRef => Rt.MessageBoxRef;
    private Ref<Element> _messageSurfaceRef => Rt.MessageSurfaceRef;
    private Ref<Element> _statusSurfaceRef => Rt.StatusSurfaceRef;
    private Ref<Element> _retryBtnRef => Rt.RetryBtnRef;
    private Ref<Element> _changesBtnRef => Rt.ChangesBtnRef;
    private Ref<Element> _changesSurfaceRef => Rt.ChangesSurfaceRef;
    private Ref<Element> _resetBtnRef => Rt.ResetBtnRef;
    private Ref<Element> _copyBtnRef => Rt.CopyBtnRef;
    private Ref<Element> _copySurfaceRef => Rt.CopySurfaceRef;
    private Ref<Element> _announcerRef => Rt.AnnouncerRef;

    // Retained visual engines
    private ToneTunerMessageEngine _messageEngine => Rt.MessageEngine;
    private ToneTunerSliderEngine _formalityEngine => Rt.FormalityEngine;
    private ToneTunerSliderEngine _detailEngine => Rt.DetailEngine;
    private ToneTunerStatusEngine _statusEngine => Rt.StatusEngine;
    private ToneTunerCountEngine _countEngine => Rt.CountEngine;
    private ToneTunerSwitchEngine _switchEngine => Rt.SwitchEngine;
    private ToneTunerCopyEngine _copyEngine => Rt.CopyEngine;

    // Cached delegates (zero per-frame allocations)
    private Action _stepFrameAction => Rt.StepFrameAction;
    private Action<ArcThemeState> _onThemeChanged => Rt.OnThemeChanged;
    private Action<DrawingSurfacePaintContext> _paintMessage => Rt.PaintMessage;
    private Action<DrawingSurfacePaintContext> _paintFormality => Rt.PaintFormality;
    private Action<DrawingSurfacePaintContext> _paintDetail => Rt.PaintDetail;
    private Action<DrawingSurfacePaintContext> _paintStatus => Rt.PaintStatus;
    private Action<DrawingSurfacePaintContext> _paintCount => Rt.PaintCount;
    private Action<DrawingSurfacePaintContext> _paintSwitch => Rt.PaintSwitch;
    private Action<DrawingSurfacePaintContext> _paintCopy => Rt.PaintCopy;

    // Runtime state (zero State<T> fields -> 0 DOM rebuilds)
    private Dictionary<ToneSettings, string> _landed => Rt.Landed;
    private ToneSettings _value = ToneSettings.Default;
    private ToneSettings _valueProp = ToneSettings.Default;
    private bool _valueExplicitlySet;
    private bool _showChanges = true;
    private bool _showChangesProp = true;
    private bool _showChangesExplicitlySet;
    private ToneTunerStatus _status = ToneTunerStatus.Original;
    private string _displayedText = string.Empty;
    private int _changedWords;
    private string _announcement = string.Empty;
    private string? _error;

    // Request, debounce, simulated latency & tour state
    private CancellationTokenSource? _cancel;
    private int _requestId;
    private double _debounceRemaining;
    private double _simLatencyRemaining;
    private string? _pendingSimText;
    private ToneSettings? _pendingSimValue;
    private int _pendingSimId;
    private double _tourClock;
    private int _tourStep;
    private bool _tourStopped;

    // Responsive & loop state
    private bool _stacked;
    private bool _compact;
    private double _lastAppliedMsgHeight = double.NaN;
    private int _buildCount;
    private IDisposable? _frameTimer;
    private bool _themeSubscribed;
    private bool _initialized;

    // Backing fields for public properties
    private string? _text;
    private bool _textExplicitlySet;
    private string _originalText = DefaultOriginalText;
    private bool _originalTextExplicitlySet;
    private string _recipientName = "Alex Rivera";
    private bool _recipientNameExplicitlySet;
    private string _subject = "Release timeline update";
    private bool _subjectExplicitlySet;
    private string? _recipientSubject;
    private string? _model;
    private IReadOnlyList<TonePreset>? _presets;
    private Func<ToneRewriteRequest, CancellationToken, Task<string>>? _rewrite;
    private Func<string, ToneSettings, string>? _rewriter;
    private TimeSpan _debounce = TimeSpan.FromMilliseconds(220);
    private TimeSpan _simulatedLatency = TimeSpan.FromMilliseconds(650);
    private bool? _autoPlay;
    private ToneTunerSimulation? _simulation;
    private ToneTunerLabels? _labels;
    private ToneTunerLabels EffectiveLabels =>
        _labels ?? ToneTunerLabels.ResolveCached(ArcLocalization.ResolveManager(this));
    private ArcMotionLevel? _motionLevelOverride;
    private double? _containerWidthOverride;

    public ToneTuner()
    {
    }

    private bool _mailPreview;
    private int _wordCount;
    private readonly Ref<Element> _mailHeader = new();
    private readonly Ref<Element> _mailFooter = new();
    private readonly Ref<Element> _mailActions = new();
    private readonly Ref<Element> _mailStatus = new();

    /// <summary>Interactive support email with a five-step tour and two three-position sliders.</summary>
    public static ToneTuner CreateBillingExample() => new()
    {
        _mailPreview = true,
        Simulation = ToneTunerSimulation.CreateBillingReply(),
        Labels = new ToneTunerLabels
        {
            FormalityLevels = ["Casual", "Neutral", "Formal"],
            DetailLevels = ["Concise", "Balanced", "Detailed"],
            Settings = static (value, labels) =>
                $"{value.Voice.ToString().ToLowerInvariant()} voice, {labels.FormalityLevels[value.F].ToLowerInvariant()}, {labels.DetailLevels[value.D].ToLowerInvariant()}",
        },
    };

    protected override bool PropsEqual(Component other)
    {
        if (other is not ToneTuner o) return false;
        return _mailPreview == o._mailPreview
            && string.Equals(_text, o._text, StringComparison.Ordinal)
            && _textExplicitlySet == o._textExplicitlySet
            && string.Equals(_originalText, o._originalText, StringComparison.Ordinal)
            && _originalTextExplicitlySet == o._originalTextExplicitlySet
            && string.Equals(_recipientName, o._recipientName, StringComparison.Ordinal)
            && _recipientNameExplicitlySet == o._recipientNameExplicitlySet
            && string.Equals(_subject, o._subject, StringComparison.Ordinal)
            && _subjectExplicitlySet == o._subjectExplicitlySet
            && string.Equals(_recipientSubject, o._recipientSubject, StringComparison.Ordinal)
            && string.Equals(_model, o._model, StringComparison.Ordinal)
            && _valueExplicitlySet == o._valueExplicitlySet
            && (!_valueExplicitlySet || _valueProp == o._valueProp)
            && _showChangesExplicitlySet == o._showChangesExplicitlySet
            && (!_showChangesExplicitlySet || _showChangesProp == o._showChangesProp)
            && ReferenceEquals(_presets, o._presets)
            && ReferenceEquals(_rewrite, o._rewrite)
            && ReferenceEquals(_rewriter, o._rewriter)
            && _debounce == o._debounce
            && _simulatedLatency == o._simulatedLatency
            && _autoPlay == o._autoPlay
            && Equals(_simulation, o._simulation)
            && ReferenceEquals(_labels, o._labels)
            && _motionLevelOverride == o._motionLevelOverride
            && _containerWidthOverride == o._containerWidthOverride
            && Equals(OnToneChanged, o.OnToneChanged)
            && Equals(OnValueChanged, o.OnValueChanged)
            && Equals(OnRewritten, o.OnRewritten)
            && Equals(OnCopy, o.OnCopy)
            && Equals(OnCopied, o.OnCopied)
            && Equals(OnReady, o.OnReady)
            && string.Equals(Class, o.Class, StringComparison.Ordinal)
            && Equals(Rest, o.Rest);
    }

    protected override void AdoptProps(Component other)
    {
        var o = (ToneTuner)other;
        _mailPreview = o._mailPreview;
        if (o._textExplicitlySet || _textExplicitlySet) Text = o._text;
        if (o._originalTextExplicitlySet || _originalTextExplicitlySet) OriginalText = o._originalText;
        if (o._recipientNameExplicitlySet || _recipientNameExplicitlySet) RecipientName = o._recipientName;
        if (o._subjectExplicitlySet || _subjectExplicitlySet) Subject = o._subject;
        RecipientSubject = o._recipientSubject;
        Model = o._model;
        if (o._valueExplicitlySet)
        {
            Value = o._valueProp;
        }
        else if (_valueExplicitlySet)
        {
            _valueExplicitlySet = false;
            _valueProp = ToneSettings.Default;
        }
        if (o._showChangesExplicitlySet)
        {
            ShowChanges = o._showChangesProp;
        }
        else if (_showChangesExplicitlySet)
        {
            _showChangesExplicitlySet = false;
            _showChangesProp = true;
        }
        Presets = o._presets;
        Rewrite = o._rewrite;
        Rewriter = o._rewriter;
        Debounce = o._debounce;
        SimulatedLatency = o._simulatedLatency;
        AutoPlay = o._autoPlay;
        Simulation = o._simulation;
        if (!ReferenceEquals(_labels, o._labels)) Labels = o._labels;
        MotionLevelOverride = o._motionLevelOverride;
        ContainerWidthOverride = o._containerWidthOverride;
        OnToneChanged = o.OnToneChanged;
        OnValueChanged = o.OnValueChanged;
        OnRewritten = o.OnRewritten;
        OnCopy = o.OnCopy;
        OnCopied = o.OnCopied;
        OnReady = o.OnReady;
        Class = o.Class;
        Rest = o.Rest;
    }

    // ---- Public Properties (100% backward compatible + 1:1 official TKCode.Arc) ----

    /// <summary>
    /// The original draft (official API). Blank lines split paragraphs; single line breaks keep lines.
    /// Takes precedence over <see cref="Simulation"/> and <see cref="OriginalText"/>.
    /// </summary>
    public string? Text
    {
        get => _text;
        set
        {
            if (_textExplicitlySet && string.Equals(_text, value, StringComparison.Ordinal)) return;
            _text = value;
            _textExplicitlySet = value is not null;
            if (IsMounted) ResetForSourceChange();
        }
    }

    /// <summary>Legacy original draft property; used when <see cref="Text"/> and <see cref="Simulation"/> are not set.</summary>
    public string OriginalText
    {
        get => _originalText;
        set
        {
            string next = value ?? string.Empty;
            if (_originalTextExplicitlySet && string.Equals(_originalText, next, StringComparison.Ordinal)) return;
            _originalText = next;
            _originalTextExplicitlySet = true;
            if (IsMounted) ResetForSourceChange();
        }
    }

    /// <summary>Who the message is for, shown in the header with an avatar.</summary>
    public string RecipientName
    {
        get => _recipientName;
        set
        {
            string next = value ?? string.Empty;
            if (_recipientNameExplicitlySet && string.Equals(_recipientName, next, StringComparison.Ordinal)) return;
            _recipientName = next;
            _recipientNameExplicitlySet = true;
            if (IsMounted) Invalidate();
        }
    }

    /// <summary>The subject line under the recipient's name (legacy alias for <see cref="RecipientSubject"/>).</summary>
    public string Subject
    {
        get => _subject;
        set
        {
            string next = value ?? string.Empty;
            if (_subjectExplicitlySet && string.Equals(_subject, next, StringComparison.Ordinal)) return;
            _subject = next;
            _subjectExplicitlySet = true;
            if (IsMounted) Invalidate();
        }
    }

    /// <summary>The subject under the recipient's name (official API; takes precedence over <see cref="Subject"/>).</summary>
    public string? RecipientSubject
    {
        get => _recipientSubject;
        set
        {
            if (string.Equals(_recipientSubject, value, StringComparison.Ordinal)) return;
            _recipientSubject = value;
            if (IsMounted) Invalidate();
        }
    }

    /// <summary>The model named in the status while a rewrite runs.</summary>
    public string? Model
    {
        get => _model;
        set
        {
            if (string.Equals(_model, value, StringComparison.Ordinal)) return;
            _model = value;
            if (IsMounted) UpdateStatusImperative();
        }
    }

    /// <summary>The tone settings: formality (0–2), detail (0–2), and voice. Original draft shows at <see cref="ToneSettings.Default"/>.</summary>
    public ToneSettings Value
    {
        get => _value;
        set
        {
            var next = (value ?? ToneSettings.Default).Clamped();
            _valueProp = next;
            _valueExplicitlySet = true;
            if (_value == next) return;
            if (!IsMounted)
            {
                _value = next;
                return;
            }
            ApplyValueChange(next, fromUser: false);
        }
    }

    /// <summary>Highlights words that differ from the original draft (the Changes switch).</summary>
    public bool ShowChanges
    {
        get => _showChanges;
        set
        {
            _showChangesProp = value;
            _showChangesExplicitlySet = true;
            if (_showChanges == value) return;
            _showChanges = value;
            if (IsMounted) ApplyShowChanges();
        }
    }

    /// <summary>Voice preset chips; null shows Friendly, Confident, and Empathetic (<see cref="TonePreset.Defaults"/>).</summary>
    public IReadOnlyList<TonePreset>? Presets
    {
        get => _presets;
        set
        {
            if (ReferenceEquals(_presets, value)) return;
            _presets = value;
            if (IsMounted) Invalidate();
        }
    }

    /// <summary>Async model rewrite callback (official API). Cancelled automatically when superseded.</summary>
    public Func<ToneRewriteRequest, CancellationToken, Task<string>>? Rewrite
    {
        get => _rewrite;
        set
        {
            if (ReferenceEquals(_rewrite, value)) return;
            _rewrite = value;
            if (IsMounted) ResetForSourceChange();
        }
    }

    /// <summary>Legacy synchronous rewrite callback.</summary>
    public Func<string, ToneSettings, string>? Rewriter
    {
        get => _rewriter;
        set
        {
            if (ReferenceEquals(_rewriter, value)) return;
            _rewriter = value;
            if (IsMounted) ResetForSourceChange();
        }
    }

    /// <summary>Quiet time after the last change before a rewrite starts (default 220 ms).</summary>
    public TimeSpan Debounce
    {
        get => _debounce;
        set => _debounce = value < TimeSpan.Zero ? TimeSpan.Zero : value;
    }

    /// <summary>Simulated model latency when no <see cref="Rewrite"/> or <see cref="Simulation"/> latency is supplied (default 650 ms).</summary>
    public TimeSpan SimulatedLatency
    {
        get => _simulatedLatency;
        set => _simulatedLatency = value < TimeSpan.Zero ? TimeSpan.Zero : value;
    }

    /// <summary>
    /// Tours the voices while on screen until first pointer/key interaction.
    /// Null (default) tours only while a <see cref="Simulation"/> plays. Reduced/Off motion never tours.
    /// </summary>
    public bool? AutoPlay
    {
        get => _autoPlay;
        set
        {
            if (_autoPlay == value) return;
            _autoPlay = value;
            if (IsMounted) EnsureLoopState();
        }
    }

    /// <summary>A tuning session to play while <see cref="Text"/> is null.</summary>
    public ToneTunerSimulation? Simulation
    {
        get => _simulation;
        set
        {
            if (Equals(_simulation, value)) return;
            _simulation = value;
            if (IsMounted) ResetForSourceChange();
        }
    }

    /// <summary>All localized labels and formatters.</summary>
    [System.Diagnostics.CodeAnalysis.AllowNull]
    public ToneTunerLabels Labels
    {
        get => _labels ?? ToneTunerLabels.FromLocalization(ArcLocalization.ResolveManager(this));
        set
        {
            if (ReferenceEquals(_labels, value)) return;
            _labels = value;
            if (IsMounted) SyncAllImperative(snapSliders: false);
        }
    }

    /// <summary>Optional motion level override (defaults to <see cref="ArcThemeManager.MotionLevel"/>).</summary>
    public ArcMotionLevel? MotionLevelOverride
    {
        get => _motionLevelOverride;
        set
        {
            if (_motionLevelOverride == value) return;
            _motionLevelOverride = value;
            if (IsMounted)
            {
                if (EffectiveMotion != ArcMotionLevel.Full)
                {
                    _messageEngine.Settle();
                }
                SyncAllImperative(snapSliders: EffectiveMotion != ArcMotionLevel.Full);
                EnsureLoopState();
            }
        }
    }

    /// <summary>Optional width override for responsive breakpoint testing (&lt; 520 px Stacked, &lt; 400 px Compact).</summary>
    public double? ContainerWidthOverride
    {
        get => _containerWidthOverride;
        set
        {
            if (_containerWidthOverride == value) return;
            _containerWidthOverride = value;
            if (IsMounted) ApplyBreakpoints(ResolveCardWidth());
        }
    }

    /// <summary>Legacy callback invoked when tone changes or a rewrite lands.</summary>
    public Action<ToneSettings, string>? OnToneChanged { get; set; }

    /// <summary>Official callback invoked on every tone change (old, new) before debounce.</summary>
    public Action<ToneSettings, ToneSettings>? OnValueChanged { get; set; }

    /// <summary>Official callback invoked when a rewrite lands (text, settings, isSimulated).</summary>
    public Action<string, ToneSettings, bool>? OnRewritten { get; set; }

    /// <summary>Legacy callback invoked when the user copies the current text.</summary>
    public Action<string>? OnCopy { get; set; }

    /// <summary>Official callback alias invoked when the user copies the current text.</summary>
    public Action<string>? OnCopied { get; set; }

    /// <summary>Lifecycle hook invoked after mount (useful for programmatic control and tests).</summary>
    public Action<ToneTuner>? OnReady { get; set; }

    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    // ---- Read-Only State & Diagnostics ----

    public ToneTunerStatus Status => _status;
    public string DisplayedText => _displayedText;
    public int ChangedWords => _changedWords;
    public string Announcement => _announcement;
    public bool IsStacked => _stacked;
    public bool IsCompact => _compact;
    public bool IsWaitingForDebounce => _debounceRemaining > 0.0;
    public bool IsTouring => ShouldTour && _frameTimer is not null;
    public bool TourStopped => _tourStopped;

    internal int BuildCount => _buildCount;
    internal bool IsClockActive => _frameTimer is not null;
    internal ToneTunerMessageEngine MessageEngine => _messageEngine;
    internal ToneTunerSliderEngine FormalityEngine => _formalityEngine;
    internal ToneTunerSliderEngine DetailEngine => _detailEngine;
    internal ToneTunerStatusEngine StatusEngine => _statusEngine;
    internal ToneTunerCopyEngine CopyEngine => _copyEngine;

    internal ToneTunerSimulation? PlayingSimulation => !_textExplicitlySet ? _simulation : null;

    internal bool HasDraft =>
        (_textExplicitlySet && !string.IsNullOrWhiteSpace(_text))
        || PlayingSimulation is not null
        || (!_textExplicitlySet && _simulation is null && !string.IsNullOrWhiteSpace(_originalText));

    internal bool IsSimulated => PlayingSimulation is not null || (_rewrite is null && _rewriter is null);

    internal bool CanRewrite => HasDraft;

    internal string Original
    {
        get
        {
            if (_textExplicitlySet) return ToneTunerText.Normalize(_text);
            if (PlayingSimulation is { } sim) return sim.Original;
            return ToneTunerText.Normalize(_originalText);
        }
    }

    internal string EffectiveModel => _model ?? PlayingSimulation?.Model ?? string.Empty;

    internal IReadOnlyList<TonePreset> EffectivePresets => _presets ?? TonePreset.Defaults;

    internal string EffectiveRecipientName =>
        _recipientNameExplicitlySet ? _recipientName : (PlayingSimulation?.RecipientName ?? _recipientName);

    internal string EffectiveRecipientSubject =>
        _recipientSubject ?? (_subjectExplicitlySet ? _subject : (PlayingSimulation?.RecipientSubject ?? _subject));

    internal bool EffectiveAutoPlay => CanRewrite && (_autoPlay ?? PlayingSimulation is not null);

    private bool ShouldTour => EffectiveAutoPlay && !_tourStopped && EffectiveMotion == ArcMotionLevel.Full;

    private ArcMotionLevel EffectiveMotion => _motionLevelOverride ?? ArcThemeManager.MotionLevel;

    internal string StatusLabel => _status switch
    {
        ToneTunerStatus.Rewriting => EffectiveLabels.Rewriting(EffectiveModel),
        ToneTunerStatus.Rewritten => EffectiveLabels.Rewritten,
        ToneTunerStatus.Failed => EffectiveLabels.Failed,
        _ => EffectiveLabels.OriginalDraft,
    };

    // ---- Public Imperative Actions ----

    /// <summary>Runs the latest rewrite again (the Retry button).</summary>
    public void Retry()
    {
        StopTour();
        if (_value == ToneSettings.Default || !CanRewrite)
        {
            ShowOriginal(announce: false);
            return;
        }
        _debounceRemaining = 0.0;
        StartRequest();
    }

    /// <summary>Resets Formality, Detail, and Voice back to <see cref="ToneSettings.Default"/>.</summary>
    public void Reset()
    {
        StopTour();
        ApplyValueChange(ToneSettings.Default, fromUser: true);
    }

    /// <summary>Copies the currently displayed text and triggers the Copy → Check spring morph.</summary>
    public void Copy()
    {
        StopTour();
        if (!HasDraft) return;
        string text = _displayedText;
        if (Root?.Input.Clipboard is { } clipboard) _ = clipboard.SetTextAsync(text);
        _copyEngine.Trigger(EffectiveMotion);
        MarkSurfaceDirty(_copySurfaceRef);
        OnCopy?.Invoke(text);
        OnCopied?.Invoke(text);
        EnsureLoopState();
    }

    /// <summary>Runs any pending debounced rewrite immediately (deterministic helper for tests).</summary>
    internal bool FlushDebounce()
    {
        if (_debounceRemaining <= 0.0) return false;
        _debounceRemaining = 0.0;
        StartRequest();
        return true;
    }

    /// <summary>Takes the next AutoPlay tour step immediately (for tests).</summary>
    internal void StepTour() => AdvanceTour();

    /// <summary>Advances the component clock deterministically in 60 Hz frames (for tests).</summary>
    internal void Advance(double seconds)
    {
        const double frame = 1.0 / 60.0;
        for (double t = 0.0; t < seconds - 1e-9; t += frame)
        {
            StepAll(Math.Min(frame, seconds - t));
        }
    }

    // ---- Lifecycle ----

    protected override void OnMount()
    {
        if (!_themeSubscribed)
        {
            ArcThemeManager.Changed += _onThemeChanged;
            _themeSubscribed = true;
        }

        _initialized = true;
        _messageEngine.SetShowChanges(_showChanges, ArcMotionLevel.Off);
        UpdateReserved();
        ShowOriginal(announce: false, animate: false);
        ApplyBreakpoints(ResolveCardWidth());
        if (_value != ToneSettings.Default && CanRewrite)
        {
            Request(immediately: true);
        }
        SyncAllImperative(snapSliders: true);
        _messageEngine.Settle();
        ApplyMessageHeightImperative();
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
        CancelRequest();
        _messageEngine.Settle();
        _copyEngine.Reset();
        StopLoop();
    }

    // ---- Build (runs ONCE; zero per-frame or per-interaction DOM rebuilds) ----

    protected override Node Build()
    {
        _buildCount++;
        _ = Labels is null ? ToneTunerLabels.ResolveCached(ArcLocalization.ResolveManager(this)) : null;
        var presets = EffectivePresets;
        _messageEngine.Mail = _copyEngine.Mail = _switchEngine.Mail = _statusEngine.Mail = _countEngine.Mail = _mailPreview;
        _formalityEngine.Stops = _mailPreview ? EffectiveLabels.FormalityLevels : null;
        _detailEngine.Stops = _mailPreview ? EffectiveLabels.DetailLevels : null;
        _chipRefs.Clear();
        _chipIconRefs.Clear();

        string recipient = EffectiveRecipientName;
        string subject = EffectiveRecipientSubject;
        string initials = ToneTunerToken.Initials(recipient);

        // 1. Header: Avatar + Name/Subject + retained ChangedWords count badge
        var avatar = new Div
        {
            Class = "flex size-8 shrink-0 items-center justify-center rounded-full bg-accent-subtle text-xs font-semibold text-accent-strong select-none",
            Children = [new UIText(initials)],
        };
        if (_mailPreview)
        {
            avatar = new Div
            {
                Class = "size-9 shrink-0",
                Children = [AiAvatar.Blue.Surface()],
            };
        }
        avatar.Attributes["data-slot"] = "arc-tone-tuner-avatar";

        var countSurface = new DrawingSurface(_paintCount)
        {
            Ref = _countSurfaceRef,
            Role = Role.Image,
            Class = _mailPreview ? "block h-6 w-[166px]" : "block h-6 w-[132px]",
        };
        var countWrap = new Div
        {
            Ref = _countWrapRef,
            Class = "shrink-0",
            Children = [countSurface],
        };
        countWrap.Attributes["data-slot"] = "arc-tone-tuner-count";

        var header = new Div
        {
            Ref = _mailHeader,
            Class = _mailPreview ? "flex h-[70px] items-center justify-between gap-2.5 border-b border-border-subtle px-5" : "flex items-center justify-between gap-2.5",
            Children =
            [
                new Div
                {
                    Class = "flex items-center gap-2.5 min-w-0 flex-1",
                    Children =
                    [
                        avatar,
                        new Div
                        {
                            Class = "flex flex-col min-w-0",
                            Children =
                            [
                                new UIText(recipient) { Class = _mailPreview ? "truncate text-[13px] leading-[18px] font-medium text-foreground" : "truncate text-[14px] leading-[20px] font-medium text-foreground" },
                                new UIText(subject) { Class = "truncate text-[13px] leading-[18px] text-muted" },
                            ],
                        },
                    ],
                },
                countWrap,
            ],
        };
        header.Attributes["data-slot"] = "arc-tone-tuner-header";

        // 2. Voice preset chips
        var presetRow = new Div
        {
            Ref = _presetsRowRef,
            Class = _mailPreview ? "flex items-center gap-2 pt-4 px-5" : "flex flex-wrap items-center gap-2",
        };
        presetRow.Attributes["data-slot"] = "arc-tone-tuner-presets";
        presetRow.Attributes["role"] = "group";
        presetRow.Attributes["aria-label"] = EffectiveLabels.Voice;

        for (int i = 0; i < presets.Count; i++)
        {
            var preset = presets[i];
            var chipRef = new Ref<Element>();
            var iconRef = new Ref<Element>();
            _chipRefs.Add(chipRef);
            _chipIconRefs.Add(iconRef);

            string label = string.IsNullOrEmpty(preset.Label) ? EffectiveLabels.VoiceName(preset.Voice) : preset.Label;
            var iconWrap = new Div
            {
                Ref = iconRef,
                Class = "inline-flex items-center justify-center shrink-0",
                Children = [ArcSpecialAiParts.Glyph(preset.ResolvedIcon, "size-3.5 shrink-0 pointer-events-none")],
            };

            var capturedPreset = preset;
            var chip = new UIButton
            {
                Key = FormattableString.Invariant($"chip-{i}-{preset.Voice}"),
                Ref = chipRef,
                Class = "inline-flex h-8 items-center justify-center gap-1.5 rounded-pill border border-border bg-surface px-3 text-[13px] font-medium text-secondary cursor-pointer select-none",
                OnClick = _ => OnChipClicked(capturedPreset),
                Children = [iconWrap, new UIText(label) { Class = "truncate" }],
            };
            if (_mailPreview) chip.OnFocus = _ => StopTour();
            chip.Attributes["type"] = "button";
            chip.Attributes["data-slot"] = "arc-tone-tuner-chip";
            chip.Attributes["aria-pressed"] = "false";
            presetRow.Children.Add(chip);
        }

        // 3. Interactive Formality & Detail sliders on retained DrawingSurfaces
        var formalitySlider = BuildSliderNode(
            "arc-tone-tuner-slider-formality",
            _formalityWrapRef,
            _formalitySurfaceRef,
            EffectiveLabels.Formality,
            _paintFormality,
            isFormality: true);

        var detailSlider = BuildSliderNode(
            "arc-tone-tuner-slider-detail",
            _detailWrapRef,
            _detailSurfaceRef,
            EffectiveLabels.Detail,
            _paintDetail,
            isFormality: false);

        var slidersRow = new Div
        {
            Ref = _slidersRowRef,
            Class = _mailPreview ? "mt-4 mb-3 flex flex-row gap-5 px-5" : "flex flex-row gap-6",
            Children = [formalitySlider, detailSlider],
        };
        slidersRow.Attributes["data-slot"] = "arc-tone-tuner-sliders";

        // 4. Retained message surface inside quiet inset card
        var messageSurface = new DrawingSurface(_paintMessage)
        {
            Ref = _messageSurfaceRef,
            Measure = ctx =>
            {
                // Measure using the layout pass's actual text engine and content box.
                // A provisional width must not lock in an explicit height before paint.
                float width = ctx.AvailableWidth;
                if (float.IsFinite(width) && width > 1f)
                    _messageEngine.Measure(width, ctx.TextEngine, ArcThemeManager.PeekTokens(), EffectiveMotion);
                else width = 0;
                return new Size(width, (float)Math.Max(ToneTunerToken.MessageLineHeight, _messageEngine.DisplayedHeight));
            },
            Role = Role.Image,
            Class = "block w-full",
        };
        var messageBox = new Div
        {
            Ref = _messageBoxRef,
            Class = _mailPreview ? "w-full overflow-hidden px-5 pb-5" : "w-full overflow-hidden rounded-[14px] bg-surface-muted px-4 py-3.5",
            Style = _mailPreview ? "padding-top:18px" : null,
            Children = [messageSurface],
        };
        messageBox.Attributes["data-slot"] = "arc-tone-tuner-preview";

        // 5. Footer: retained status surface + Retry + Changes switch + Reset + Copy → Check
        var statusSurface = new DrawingSurface(_paintStatus)
        {
            Ref = _statusSurfaceRef,
            Role = Role.Image,
            Class = _mailPreview ? "block h-7 flex-1 min-w-0" : "block h-7 w-full min-w-0",
        };

        var retryBtn = new UIButton
        {
            Ref = _retryBtnRef,
            Class = "inline-flex h-7 shrink-0 items-center justify-center rounded-pill border border-border bg-surface-muted px-2.5 text-xs font-medium text-foreground cursor-pointer",
            OnClick = _ => Retry(),
            Children = [new UIText(EffectiveLabels.Retry)],
        };
        retryBtn.Attributes["type"] = "button";
        retryBtn.Attributes["data-slot"] = "arc-tone-tuner-retry";
        retryBtn.Style = "display:none";

        var statusGroup = new Div
        {
            Ref = _mailStatus,
            Class = "flex items-center gap-2 min-w-0 flex-1",
            Children = [statusSurface, retryBtn],
        };
        statusGroup.Attributes["data-slot"] = "arc-tone-tuner-status";
        statusGroup.Attributes["aria-live"] = "polite";

        var changesSurface = new DrawingSurface(_paintSwitch)
        {
            Ref = _changesSurfaceRef,
            Role = Role.Image,
            Class = _mailPreview ? "block h-7 w-[108px]" : "block h-7 w-[92px]",
        };
        var changesBtn = new UIButton
        {
            Ref = _changesBtnRef,
            Class = "inline-flex h-8 shrink-0 items-center bg-transparent border-0 p-0 cursor-pointer select-none",
            OnClick = _ => ToggleChanges(),
            Children = [changesSurface],
        };
        if (_mailPreview) changesBtn.OnFocus = _ => StopTour();
        changesBtn.Attributes["type"] = "button";
        changesBtn.Attributes["role"] = "switch";
        changesBtn.Attributes["aria-checked"] = _showChanges ? "true" : "false";
        changesBtn.Attributes["aria-label"] = EffectiveLabels.Changes;
        changesBtn.Attributes["data-slot"] = "arc-tone-tuner-diff";

        var resetBtn = new UIButton
        {
            Ref = _resetBtnRef,
            Class = "inline-flex h-7 shrink-0 items-center gap-1 rounded-pill border border-border bg-surface px-2.5 text-xs font-medium text-secondary cursor-pointer select-none",
            OnClick = _ => Reset(),
            Children = [ArcSpecialAiParts.Glyph(ArcIcons.RotateCcw, "size-3 shrink-0 pointer-events-none"), new UIText(EffectiveLabels.Reset)],
        };
        resetBtn.Attributes["type"] = "button";
        resetBtn.Attributes["data-slot"] = "arc-tone-tuner-reset";

        var copySurface = new DrawingSurface(_paintCopy)
        {
            Ref = _copySurfaceRef,
            Role = Role.Image,
            Class = "block h-7 w-[72px]",
        };
        var copyBtn = new UIButton
        {
            Ref = _copyBtnRef,
            Class = _mailPreview
                ? "inline-flex h-8 shrink-0 items-center justify-center rounded-[12px] border border-border bg-surface px-2.5 cursor-pointer select-none"
                : "inline-flex h-8 shrink-0 items-center justify-center rounded-pill border border-border bg-surface px-2.5 cursor-pointer select-none",
            OnClick = _ => Copy(),
            Children = [copySurface],
        };
        if (_mailPreview) copyBtn.OnFocus = _ => StopTour();
        copyBtn.Attributes["type"] = "button";
        copyBtn.Attributes["aria-label"] = EffectiveLabels.Copy;
        copyBtn.Attributes["data-slot"] = "arc-tone-tuner-copy";

        var footer = new Div
        {
            Ref = _mailFooter,
            Class = _mailPreview ? "flex items-center justify-between gap-3 px-5 py-3" : "flex items-center justify-between gap-3 min-h-8",
            Children =
            [
                statusGroup,
                new Div
                {
                    Ref = _mailActions,
                    Class = _mailPreview ? "flex h-10 shrink-0 items-center justify-between gap-3" : "flex items-center gap-2 shrink-0",
                    Children = _mailPreview ? [changesBtn, copyBtn] : [changesBtn, resetBtn, copyBtn],
                },
            ],
        };
        footer.Attributes["data-slot"] = "arc-tone-tuner-footer";

        var announcer = new Div
        {
            Ref = _announcerRef,
            Class = "sr-only",
        };
        announcer.Attributes["aria-live"] = "polite";

        var root = new Div
        {
            Ref = _rootRef,
            OnPointerDown = _ => StopTour(),
            Children = _mailPreview
                ? [header, messageBox, presetRow, slidersRow, footer, announcer]
                : [header, presetRow, slidersRow, messageBox, footer, announcer],
        };

        var card = ArcSpecialAiParts.Style(
            root,
            "arc-tone-tuner",
            _mailPreview ? "relative flex w-full max-w-[640px] flex-col text-foreground"
                : "flex w-full max-w-[640px] flex-col gap-4 rounded-[20px] border border-border bg-surface px-5 pt-[18px] pb-4 text-foreground shadow-resting",
            Class,
            Rest);
        if (!_mailPreview) return card;

        // The mail card stops growing at 640px. Measure its host to distinguish a
        // full-size framed example from the flush layout in the narrower gallery.
        return new Div
        {
            Class = "relative flex w-full justify-center",
            Children =
            [
                new DrawingSurface
                {
                    Class = "pointer-events-none absolute top-0 left-0 h-px w-full",
                    OnContentBoxChanged = (box, _) =>
                    {
                        if (box.Width > 1) ApplyBreakpoints(_containerWidthOverride ?? box.Width);
                    },
                },
                card,
            ],
        };
    }

    private UIButton BuildSliderNode(
        string slot,
        Ref<Element> wrapRef,
        Ref<Element> surfaceRef,
        string label,
        Action<DrawingSurfacePaintContext> paint,
        bool isFormality)
    {
        var surface = new DrawingSurface(paint)
        {
            Ref = surfaceRef,
            Role = Role.Image,
            Class = _mailPreview ? "block w-full h-[74px]" : "block w-full h-[46px]",
        };

        var wrap = new UIButton
        {
            Ref = wrapRef,
            Class = "block flex-1 min-w-0 border-0 bg-transparent p-0 text-left cursor-pointer select-none outline-none",
            OnPointerEnter = _ =>
            {
                var eng = isFormality ? _formalityEngine : _detailEngine;
                eng.SetHovered(true);
                MarkSurfaceDirty(surfaceRef);
            },
            OnPointerLeave = _ =>
            {
                var eng = isFormality ? _formalityEngine : _detailEngine;
                eng.SetHovered(false);
                eng.SetDragging(false);
                MarkSurfaceDirty(surfaceRef);
            },
            OnPointerDown = e => OnSliderPointerDown(e, isFormality),
            OnPointerMove = e => OnSliderPointerMove(e, isFormality),
            OnPointerUp = _ =>
            {
                var eng = isFormality ? _formalityEngine : _detailEngine;
                eng.SetDragging(false);
                MarkSurfaceDirty(surfaceRef);
            },
            OnKeyDown = e => OnSliderKeyDown(e, isFormality),
            Children = [surface],
        };
        if (_mailPreview) wrap.OnFocus = _ => StopTour();
        wrap.Attributes["type"] = "button";
        wrap.Attributes["data-slot"] = slot;
        wrap.Attributes["role"] = "slider";
        wrap.TabIndex = 0;
        wrap.Attributes["aria-label"] = label;
        wrap.Attributes["aria-valuemin"] = "0";
        wrap.Attributes["aria-valuemax"] = "2";
        wrap.Attributes["aria-valuenow"] = "1";
        return wrap;
    }

    // ---- Interaction Handlers (0 DOM rebuilds) ----

    private void OnChipClicked(TonePreset preset)
    {
        StopTour();
        if (!HasDraft) return;
        var next = _value.Voice == preset.Voice
            ? _value.WithVoice(ToneVoice.Neutral)
            : new ToneSettings(Math.Clamp(preset.Formality, 0, 2), Math.Clamp(preset.Detail, 0, 2), preset.Voice);
        ApplyValueChange(next, fromUser: true);
    }

    private void OnSliderPointerDown(PointerEvent e, bool isFormality)
    {
        StopTour();
        if (!HasDraft) return;
        var eng = isFormality ? _formalityEngine : _detailEngine;
        var wrapRef = isFormality ? _formalityWrapRef : _detailWrapRef;
        var surfaceRef = isFormality ? _formalitySurfaceRef : _detailSurfaceRef;
        eng.SetDragging(true);
        (float localX, float width) = ResolveSliderLocalX(e, wrapRef.Current);
        int level = ToneTunerSliderEngine.LevelFromX(localX, width);
        MarkSurfaceDirty(surfaceRef);
        SetAxisLevel(isFormality, level);
    }

    private void OnSliderPointerMove(PointerEvent e, bool isFormality)
    {
        var eng = isFormality ? _formalityEngine : _detailEngine;
        if (!eng.IsDragging || !HasDraft) return;
        var wrapRef = isFormality ? _formalityWrapRef : _detailWrapRef;
        (float localX, float width) = ResolveSliderLocalX(e, wrapRef.Current);
        int level = ToneTunerSliderEngine.LevelFromX(localX, width);
        SetAxisLevel(isFormality, level);
    }

    private static (float LocalX, float Width) ResolveSliderLocalX(PointerEvent e, Element? el)
    {
        if (el is not null)
        {
            var b = el.BoundingRect;
            if (!b.IsFinite || b.Width <= 1f) b = el.GetBoundingClientRect();
            if (b.IsFinite && b.Width > 1f)
            {
                return (e.Position.X - b.Left, b.Width);
            }
        }
        return (e.Position.X, 240f);
    }

    private void OnSliderKeyDown(KeyEvent e, bool isFormality)
    {
        StopTour();
        if (!HasDraft) return;
        int cur = isFormality ? _value.F : _value.D;
        int next = e.Key switch
        {
            "ArrowLeft" or "ArrowDown" => Math.Max(0, cur - 1),
            "ArrowRight" or "ArrowUp" => Math.Min(2, cur + 1),
            "Home" => 0,
            "End" => 2,
            _ => cur,
        };
        if (next != cur)
        {
            SetAxisLevel(isFormality, next);
        }
    }

    private void SetAxisLevel(bool isFormality, int level)
    {
        var next = isFormality ? _value.WithFormality(level) : _value.WithDetail(level);
        if (next != _value)
        {
            ApplyValueChange(next, fromUser: true);
        }
    }

    private void ToggleChanges()
    {
        StopTour();
        if (!HasDraft) return;
        _showChanges = !_showChanges;
        ApplyShowChanges();
    }

    private void ApplyShowChanges()
    {
        _messageEngine.SetShowChanges(_showChanges, EffectiveMotion);
        _switchEngine.Configure(_showChanges, EffectiveLabels.Changes, HasDraft, EffectiveMotion, snap: false);
        _changesBtnRef.Current?.SetAttributeOverride("aria-checked", _showChanges ? "true" : "false");
        UpdateCountImperative();
        MarkSurfaceDirty(_messageSurfaceRef);
        MarkSurfaceDirty(_changesSurfaceRef);
        EnsureLoopState();
    }

    // ---- Core State Machine (1:1 TKCode.Arc ToneTuner.Behavior) ----

    private void ResetForSourceChange()
    {
        _landed.Clear();
        CancelRequest();
        UpdateReserved();
        ShowOriginal(announce: false, animate: false);
        if (_value != ToneSettings.Default && CanRewrite)
        {
            Request(immediately: true);
        }
        SyncAllImperative(snapSliders: false);
        EnsureLoopState();
    }

    private void ApplyValueChange(ToneSettings next, bool fromUser)
    {
        var old = _value;
        _value = next;
        UpdateReserved();
        SyncControlsImperative(snapSliders: false);
        OnValueChanged?.Invoke(old, next);

        if (IsMounted)
        {
            // Legacy synchronous Rewriter with zero debounce lands immediately
            if (_rewrite is null && PlayingSimulation is null && _rewriter is not null && _debounce <= TimeSpan.Zero)
            {
                if (next == ToneSettings.Default || !CanRewrite)
                {
                    ShowOriginal(announce: _status != ToneTunerStatus.Original);
                }
                else
                {
                    string rewritten = _rewriter(Original, next) ?? string.Empty;
                    Land(rewritten, next, simulated: false, raise: true, announce: true);
                }
            }
            else
            {
                Request(immediately: false);
            }
            EnsureLoopState();
        }
    }

    private void Request(bool immediately)
    {
        CancelRequest();
        if (_value == ToneSettings.Default || !CanRewrite)
        {
            ShowOriginal(announce: _status != ToneTunerStatus.Original);
            return;
        }

        _error = null;
        _status = ToneTunerStatus.Rewriting;
        UpdateStatusImperative();

        double delaySec = _debounce.TotalSeconds;
        if (immediately || delaySec <= 0.0)
        {
            StartRequest();
            return;
        }

        _debounceRemaining = delaySec;
        EnsureLoopState();
    }

    private void CancelRequest()
    {
        _requestId++;
        _debounceRemaining = 0.0;
        _simLatencyRemaining = 0.0;
        _pendingSimText = null;
        _pendingSimValue = null;
        if (_cancel is not null)
        {
            _cancel.Cancel();
            _cancel.Dispose();
            _cancel = null;
        }
    }

    private void StartRequest()
    {
        CancelRequest();
        var value = _value;
        if (value == ToneSettings.Default || !CanRewrite)
        {
            ShowOriginal(announce: value == ToneSettings.Default);
            return;
        }

        _error = null;
        _status = ToneTunerStatus.Rewriting;
        UpdateStatusImperative();

        int id = _requestId;

        // 1. Legacy synchronous Rewriter
        if (_rewrite is null && PlayingSimulation is null && _rewriter is not null)
        {
            try
            {
                string rewritten = _rewriter(Original, value) ?? string.Empty;
                Land(rewritten, value, simulated: false, raise: true, announce: true);
            }
            catch (Exception ex)
            {
                Fail(id, ex.Message);
            }
            return;
        }

        // 2. Simulated rewrite (driven deterministically by the single UIClock loop!)
        if (IsSimulated || _rewrite is not { } rewrite)
        {
            string simText = SimulatedText(value);
            double latencySec = (PlayingSimulation?.Latency ?? _simulatedLatency).TotalSeconds;
            if (latencySec <= 0.0)
            {
                Land(simText, value, simulated: true, raise: true, announce: true);
                return;
            }
            _pendingSimText = simText;
            _pendingSimValue = value;
            _pendingSimId = id;
            _simLatencyRemaining = latencySec;
            EnsureLoopState();
            return;
        }

        // 3. Async model Rewrite
        var cancel = new CancellationTokenSource();
        _cancel = cancel;
        var request = new ToneRewriteRequest
        {
            Text = Original,
            Settings = value,
            Instructions = ToneTunerText.Instructions(value),
        };
        Task<string> task;
        try
        {
            task = rewrite(request, cancel.Token);
        }
        catch (OperationCanceledException)
        {
            return;
        }
        catch (Exception ex)
        {
            Fail(id, ex.Message);
            return;
        }
        _ = AwaitRewrite(id, task, value, cancel.Token);
    }

    private async Task AwaitRewrite(int id, Task<string> task, ToneSettings value, CancellationToken token)
    {
        string result;
        try
        {
            result = await task;
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested || id != _requestId)
        {
            return;
        }
        catch (Exception ex)
        {
            Fail(id, ex.Message);
            return;
        }

        if (id != _requestId || !IsMounted) return;
        _cancel?.Dispose();
        _cancel = null;
        Land(result ?? string.Empty, value, simulated: false, raise: true, announce: true);
        EnsureLoopState();
    }

    private string SimulatedText(ToneSettings value) =>
        PlayingSimulation is { } sim ? sim.Rewrite(value) : ToneTunerSimulation.Rules(Original, value);

    private void Fail(int id, string? reason)
    {
        if (id != _requestId) return;
        _error = reason ?? string.Empty;
        _status = ToneTunerStatus.Failed;
        Announce(EffectiveLabels.FailedAnnouncement(_error));
        UpdateStatusImperative();
        EnsureLoopState();
    }

    private void ShowOriginal(bool announce, bool animate = true)
    {
        CancelRequest();
        _error = null;
        string orig = Original;
        ShowText(orig, animate: animate && _initialized);
        _status = ToneTunerStatus.Original;
        if (announce)
        {
            Announce(EffectiveLabels.BackToOriginal);
            OnToneChanged?.Invoke(ToneSettings.Default, orig);
        }
        UpdateStatusImperative();
        EnsureLoopState();
    }

    private void Land(string text, ToneSettings value, bool simulated, bool raise, bool announce)
    {
        text = ToneTunerText.Normalize(text);
        _landed[value] = text;
        if (!simulated)
        {
            UpdateReserved();
        }
        ShowText(text, animate: true);
        _status = ToneTunerStatus.Rewritten;
        if (announce)
        {
            Announce(EffectiveLabels.Landed(EffectiveLabels.Settings(value, EffectiveLabels), simulated));
        }
        UpdateStatusImperative();
        if (raise)
        {
            OnRewritten?.Invoke(text, value, simulated);
            OnToneChanged?.Invoke(value, text);
        }
        EnsureLoopState();
    }

    private void ShowText(string text, bool animate)
    {
        var (ranges, words) = _mailPreview ? ToneTunerText.MailChanges(Original, text) : ToneTunerText.Inserted(Original, text);
        if (_mailPreview) _wordCount = ToneTunerText.MailWords(text, null).Count;
        _changedWords = words;
        _displayedText = text;
        _messageEngine.Show(text, ranges, animate, EffectiveMotion);
        if (!animate)
        {
            _messageEngine.Settle();
        }
        ApplyMessageHeightImperative();
        if (!animate)
        {
            _messageEngine.Settle();
        }
        UpdateCountImperative();
        MarkSurfaceDirty(_messageSurfaceRef);
    }

    private void UpdateReserved()
    {
        string orig = Original;
        var texts = new List<string>(s_voices.Length);
        for (int i = 0; i < s_voices.Length; i++)
        {
            var settings = _value.WithVoice(s_voices[i]);
            if (settings == ToneSettings.Default)
            {
                texts.Add(orig);
            }
            else if (IsSimulated)
            {
                texts.Add(ToneTunerText.Normalize(SimulatedText(settings)));
            }
            else if (_landed.TryGetValue(settings, out string? landed))
            {
                texts.Add(landed);
            }
        }
        _messageEngine.SetReserved(texts);
    }

    private void Announce(string text)
    {
        _announcement = text;
        _announcerRef.Current?.SetAttributeOverride("aria-label", text);
    }

    // ---- AutoPlay Tour ----

    private void StopTour()
    {
        if (_tourStopped) return;
        _tourStopped = true;
        EnsureLoopState();
    }

    private void AdvanceTour()
    {
        var presets = EffectivePresets;
        if (_mailPreview)
        {
            var settings = (_tourStep++ % 5) switch
            {
                0 => new ToneSettings(0, 1, ToneVoice.Friendly),
                1 => new ToneSettings(1, 0, ToneVoice.Confident),
                2 => new ToneSettings(1, 2, ToneVoice.Empathetic),
                3 => new ToneSettings(2, 2, ToneVoice.Empathetic),
                _ => ToneSettings.Default,
            };
            ApplyValueChange(settings, fromUser: false);
            return;
        }
        int index = _tourStep % (presets.Count + 1);
        _tourStep++;
        if (index < presets.Count)
        {
            var preset = presets[index];
            ApplyValueChange(new ToneSettings(Math.Clamp(preset.Formality, 0, 2), Math.Clamp(preset.Detail, 0, 2), preset.Voice), fromUser: false);
        }
        else
        {
            ApplyValueChange(ToneSettings.Default, fromUser: false);
        }
    }

    // ---- Single UIClock Loop (0 idle timers when settled or unmounted) ----

    private bool NeedsLoop =>
        _debounceRemaining > 0.0
        || _simLatencyRemaining > 0.0
        || _messageEngine.IsAnimating
        || _formalityEngine.IsAnimating
        || _detailEngine.IsAnimating
        || (_statusEngine.IsAnimating && EffectiveMotion == ArcMotionLevel.Full)
        || _switchEngine.IsAnimating
        || _copyEngine.IsAnimating
        || ShouldTour;

    private void EnsureLoopState()
    {
        if (!IsMounted)
        {
            StopLoop();
            return;
        }
        if (NeedsLoop)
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
        if (_frameTimer is not null)
        {
            _frameTimer.Dispose();
            _frameTimer = null;
        }
    }

    private void StepFrame()
    {
        _frameTimer = null;
        if (!IsMounted)
        {
            return;
        }
        if (ShouldTour && AiVisibleTimer.WaitIfHidden(_rootRef, _stepFrameAction, out _frameTimer)) return;
        StepAll(s_frameInterval.TotalSeconds);
    }

    private void StepAll(double dt)
    {
        var motion = EffectiveMotion;

        // 1. Debounce timer
        if (_debounceRemaining > 0.0)
        {
            _debounceRemaining -= dt;
            if (_debounceRemaining <= 0.0)
            {
                _debounceRemaining = 0.0;
                StartRequest();
            }
        }

        // 2. Simulated latency timer
        if (_simLatencyRemaining > 0.0)
        {
            _simLatencyRemaining -= dt;
            if (_simLatencyRemaining <= 0.0)
            {
                _simLatencyRemaining = 0.0;
                string? text = _pendingSimText;
                var val = _pendingSimValue;
                int id = _pendingSimId;
                _pendingSimText = null;
                _pendingSimValue = null;
                if (id == _requestId && text is not null && val is not null)
                {
                    Land(text, val, simulated: true, raise: true, announce: true);
                }
            }
        }

        // 3. AutoPlay tour
        if (ShouldTour)
        {
            _tourClock += dt;
            double due = _mailPreview ? 1.4 + 2.6 * _tourStep : _tourStep == 0
                ? ToneTunerToken.TourFirstStepSeconds
                : ToneTunerToken.TourFirstStepSeconds + ToneTunerToken.TourIntervalSeconds * _tourStep;
            if (_tourClock >= due)
            {
                AdvanceTour();
            }
        }

        // 4. Retained visual engines
        if (_messageEngine.Step(dt, motion))
        {
            ApplyMessageHeightImperative();
            MarkSurfaceDirty(_messageSurfaceRef);
        }
        if (_formalityEngine.Step(dt, motion))
        {
            MarkSurfaceDirty(_formalitySurfaceRef);
        }
        if (_detailEngine.Step(dt, motion))
        {
            MarkSurfaceDirty(_detailSurfaceRef);
        }
        if (_statusEngine.Step(dt, motion))
        {
            MarkSurfaceDirty(_statusSurfaceRef);
        }
        if (_switchEngine.Step(dt, motion))
        {
            MarkSurfaceDirty(_changesSurfaceRef);
        }
        if (_copyEngine.Step(dt, motion))
        {
            MarkSurfaceDirty(_copySurfaceRef);
        }

        EnsureLoopState();
    }

    // ---- Imperative DOM / Style Updates (0 DOM rebuilds) ----

    private void HandleThemeChanged(ArcThemeState _)
    {
        if (!IsMounted) return;
        SyncAllImperative(snapSliders: EffectiveMotion != ArcMotionLevel.Full);
        EnsureLoopState();
    }

    private void SyncAllImperative(bool snapSliders)
    {
        SyncControlsImperative(snapSliders);
        UpdateStatusImperative();
        UpdateCountImperative();
        ApplyMessageHeightImperative();
        MarkSurfaceDirty(_messageSurfaceRef);
    }

    private void SyncControlsImperative(bool snapSliders)
    {
        var tokens = ArcThemeManager.Tokens;
        var motion = EffectiveMotion;
        var presets = EffectivePresets;
        bool enabled = HasDraft;

        // Chips
        for (int i = 0; i < _chipRefs.Count && i < presets.Count; i++)
        {
            var el = _chipRefs[i].Current;
            if (el is null) continue;
            bool active = enabled && _value.Voice == presets[i].Voice && _value.Voice != ToneVoice.Neutral;
            el.SetAttributeOverride("aria-pressed", active ? "true" : "false");
            el.SetAttributeOverride("data-active", active ? "true" : "false");
            el.SetStyleOverride("background-color", ArcSpecialAiParts.CssColor(active ? tokens.AccentSubtle : tokens.Surface));
            el.SetStyleOverride("border-color", ArcSpecialAiParts.CssColor(active ? (_mailPreview ? tokens.BorderStrong : tokens.Accent) : tokens.Border));
            el.SetStyleOverride("color", ArcSpecialAiParts.CssColor(active ? tokens.AccentStrong : tokens.TextSecondary));
            el.SetStyleOverride("opacity", enabled ? "1" : "0.45");
            el.SetStyleOverride("pointer-events", enabled ? "auto" : "none");
            if (_mailPreview)
            {
                el.SetStyleOverride("font-size", _compact ? "12px" : "13px");
                el.SetStyleOverride("padding", _stacked ? "0 6px" : "0 12px");
            }
            el.SetStyleOverride("flex", _stacked ? "1 1 0%" : "0 0 auto");

            if (i < _chipIconRefs.Count && _chipIconRefs[i].Current is { } iconEl)
            {
                iconEl.SetStyleOverride("display", _compact ? "none" : "inline-flex");
            }
        }

        // Sliders
        string fText = LevelName(EffectiveLabels.FormalityLevels, _value.F);
        string dText = LevelName(EffectiveLabels.DetailLevels, _value.D);
        _formalityEngine.Configure(EffectiveLabels.Formality, fText, _value.F, enabled, motion, snapSliders);
        _detailEngine.Configure(EffectiveLabels.Detail, dText, _value.D, enabled, motion, snapSliders);

        if (_formalityWrapRef.Current is { } fEl)
        {
            fEl.SetAttributeOverride("aria-valuenow", _value.F.ToString(CultureInfo.InvariantCulture));
            fEl.SetAttributeOverride("aria-valuetext", fText);
            fEl.SetStyleOverride("pointer-events", enabled ? "auto" : "none");
        }
        if (_detailWrapRef.Current is { } dEl)
        {
            dEl.SetAttributeOverride("aria-valuenow", _value.D.ToString(CultureInfo.InvariantCulture));
            dEl.SetAttributeOverride("aria-valuetext", dText);
            dEl.SetStyleOverride("pointer-events", enabled ? "auto" : "none");
        }

        // Changes switch
        _switchEngine.Configure(_showChanges, EffectiveLabels.Changes, enabled, motion, snapSliders);
        if (_changesBtnRef.Current is { } chEl)
        {
            chEl.SetAttributeOverride("aria-checked", _showChanges ? "true" : "false");
            chEl.SetStyleOverride("pointer-events", enabled ? "auto" : "none");
        }

        // Reset button
        bool isOriginal = _value == ToneSettings.Default;
        if (_resetBtnRef.Current is { } resetEl)
        {
            bool canReset = enabled && !isOriginal;
            resetEl.SetStyleOverride("opacity", canReset ? "1" : "0.45");
            resetEl.SetStyleOverride("pointer-events", canReset ? "auto" : "none");
            resetEl.SetStyleOverride("display", _compact ? "none" : "inline-flex");
        }

        // Copy button
        _copyEngine.Configure(EffectiveLabels.Copy, EffectiveLabels.Copied, !_mailPreview && _compact);
        if (_copyBtnRef.Current is { } copyEl)
        {
            copyEl.SetStyleOverride("opacity", enabled ? "1" : "0.45");
            copyEl.SetStyleOverride("pointer-events", enabled ? "auto" : "none");
        }
        if (_copySurfaceRef.Current is { } copySurf)
        {
            copySurf.SetStyleOverride("width", _compact && !_mailPreview ? "24px" : "72px");
        }

        MarkSurfaceDirty(_formalitySurfaceRef);
        MarkSurfaceDirty(_detailSurfaceRef);
        MarkSurfaceDirty(_changesSurfaceRef);
        MarkSurfaceDirty(_copySurfaceRef);
    }

    private void UpdateStatusImperative()
    {
        string settingsSuffix = _status == ToneTunerStatus.Rewritten && !_stacked
            ? (_mailPreview ? "" : "· ") + EffectiveLabels.Settings(_value, EffectiveLabels)
            : string.Empty;
        _statusEngine.Update(_status, StatusLabel, settingsSuffix, EffectiveMotion);
        MarkSurfaceDirty(_statusSurfaceRef);

        if (_retryBtnRef.Current is { } retryEl)
        {
            retryEl.SetStyleOverride("display", _status == ToneTunerStatus.Failed ? "inline-flex" : "none");
        }

        if (_rootRef.Current is { } rootEl)
        {
            rootEl.SetAttributeOverride("data-status", _status.ToString().ToLowerInvariant());
        }
        UpdateCountImperative();
    }

    private void UpdateCountImperative()
    {
        if (_mailPreview)
        {
            _countEngine.SetText($"{_wordCount} words");
            _countEngine.Changed = _compact ? null : $"{_changedWords} changed";
            _countSurfaceRef.Current?.SetStyleOverride("width", _compact ? "65px" : "166px");
            MarkSurfaceDirty(_countSurfaceRef);
            return;
        }
        bool show = _changedWords > 0 && _showChanges && !_compact && _status != ToneTunerStatus.Original;
        _countEngine.SetText(show ? EffectiveLabels.ChangedWords(_changedWords) : string.Empty);
        if (_countWrapRef.Current is { } wrap)
        {
            wrap.SetStyleOverride("display", show ? "block" : "none");
        }
        MarkSurfaceDirty(_countSurfaceRef);
    }

    private void ApplyMessageHeightImperative()
    {
        float lastPaintW = _messageEngine.LastPaintWidth;
        float msgWidth;
        if (float.IsFinite(lastPaintW) && lastPaintW > 1f)
        {
            msgWidth = lastPaintW;
        }
        else
        {
            double cardWidth = ResolveCardWidth();
            msgWidth = MathF.Max(120f, (float)cardWidth - (_mailPreview ? (_compact ? 24f : 40f) : ToneTunerToken.CardPaddingX * 2f + ToneTunerToken.MessagePaddingX * 2f));
        }
        _messageEngine.Measure(msgWidth, _messageEngine.LastTextEngine ?? Root?.TextEngine, ArcThemeManager.Tokens, EffectiveMotion);

        double h = Math.Max(ToneTunerToken.MessageLineHeight, _messageEngine.DisplayedHeight);
        if (double.IsNaN(_lastAppliedMsgHeight) || Math.Abs(h - _lastAppliedMsgHeight) > 0.2)
        {
            _lastAppliedMsgHeight = h;
            (_messageSurfaceRef.Current as DrawingSurfaceElement)?.InvalidateLayout();
        }
    }

    private double ResolveCardWidth()
    {
        if (_containerWidthOverride is { } w && w > 0.0) return w;
        if (_rootRef.Current is { } el && el.BoundingRect.IsFinite && el.BoundingRect.Width > 1f)
        {
            return el.BoundingRect.Width;
        }
        return 600.0;
    }

    private void ApplyBreakpoints(double width)
    {
        if (width <= 0.0) return;
        _stacked = width < ToneTunerToken.StackWidth;
        _compact = width < ToneTunerToken.CompactWidth;

        if (_rootRef.Current is { } rootEl)
        {
            rootEl.SetAttributeOverride("data-stacked", _stacked ? "true" : "false");
            rootEl.SetAttributeOverride("data-compact", _compact ? "true" : "false");
        }
        if (_slidersRowRef.Current is { } slidersEl)
        {
            slidersEl.SetStyleOverride("flex-direction", _stacked ? "column" : "row");
            slidersEl.SetStyleOverride("gap", _mailPreview ? (_stacked ? "8px" : "20px") : (_stacked ? "12px" : "24px"));
        }
        if (_mailPreview)
        {
            bool framed = width >= 744;
            string inset = _compact ? "12px" : "20px";
            string rule = framed ? "1px solid var(--arc-border-subtle)" : "none";
            _rootRef.Current?.SetAttributeOverride("data-framed", framed ? "true" : "false");
            _rootRef.Current?.SetStyleOverride("border", rule);
            _rootRef.Current?.SetStyleOverride("border-radius", framed ? "20px" : "0");
            _mailHeader.Current?.SetStyleOverride("padding", $"0 {inset}");
            _messageBoxRef.Current?.SetStyleOverride("padding", $"18px {inset} 20px");
            _presetsRowRef.Current?.SetStyleOverride("padding", $"16px {inset} 0");
            _presetsRowRef.Current?.SetStyleOverride("border-top", rule);
            _slidersRowRef.Current?.SetStyleOverride("padding", $"0 {inset}");
            _mailFooter.Current?.SetStyleOverride("padding", $"12px {inset}");
            _mailFooter.Current?.SetStyleOverride("border-top", rule);
            _formalityWrapRef.Current?.SetStyleOverride("flex", _stacked ? "none" : "1 1 0%");
            _detailWrapRef.Current?.SetStyleOverride("flex", _stacked ? "none" : "1 1 0%");
            _mailFooter.Current?.SetStyleOverride("flex-direction", _stacked ? "column" : "row");
            _mailFooter.Current?.SetStyleOverride("gap", _stacked ? "8px" : "12px");
            _mailActions.Current?.SetStyleOverride("width", _stacked ? "100%" : "auto");
            _mailStatus.Current?.SetStyleOverride("flex", _stacked ? "none" : "1 1 0%");
            _mailStatus.Current?.SetStyleOverride("width", _stacked ? "100%" : "auto");
            _presetsRowRef.Current?.SetStyleOverride("gap", _compact ? "4px" : "8px");
        }
        SyncAllImperative(snapSliders: false);
    }

    private static string LevelName(IReadOnlyList<string> levels, int index)
    {
        int clamped = Math.Clamp(index, 0, 2);
        return clamped < levels.Count ? levels[clamped] : clamped.ToString(CultureInfo.InvariantCulture);
    }

    private static void MarkSurfaceDirty(Ref<Element> surfaceRef)
    {
        if (surfaceRef.Current is DrawingSurfaceElement el)
        {
            el.InvalidatePaint();
        }
    }

    // ---- Retained Surface Paint Callbacks ----

    private void PaintMessage(DrawingSurfacePaintContext ctx)
    {
        var tokens = ArcThemeManager.Tokens;
        var motion = EffectiveMotion;
        var bounds = new Rect(0f, 0f, ctx.ContentBox.Width, ctx.ContentBox.Height);
        _messageEngine.Paint(ctx.DrawingContext, bounds, tokens, ctx.TextEngine, motion);
    }

    private void PaintFormality(DrawingSurfacePaintContext ctx)
        => _formalityEngine.Paint(ctx.DrawingContext, new Rect(0f, 0f, ctx.ContentBox.Width, ctx.ContentBox.Height), ArcThemeManager.Tokens, ctx.TextEngine);

    private void PaintDetail(DrawingSurfacePaintContext ctx)
        => _detailEngine.Paint(ctx.DrawingContext, new Rect(0f, 0f, ctx.ContentBox.Width, ctx.ContentBox.Height), ArcThemeManager.Tokens, ctx.TextEngine);

    private void PaintStatus(DrawingSurfacePaintContext ctx)
        => _statusEngine.Paint(ctx.DrawingContext, new Rect(0f, 0f, ctx.ContentBox.Width, ctx.ContentBox.Height), ArcThemeManager.Tokens, ctx.TextEngine, EffectiveMotion);

    private void PaintCount(DrawingSurfacePaintContext ctx)
        => _countEngine.Paint(ctx.DrawingContext, new Rect(0f, 0f, ctx.ContentBox.Width, ctx.ContentBox.Height), ArcThemeManager.Tokens, ctx.TextEngine);

    private void PaintSwitch(DrawingSurfacePaintContext ctx)
        => _switchEngine.Paint(ctx.DrawingContext, new Rect(0f, 0f, ctx.ContentBox.Width, ctx.ContentBox.Height), ArcThemeManager.Tokens, ctx.TextEngine);

    private void PaintCopy(DrawingSurfacePaintContext ctx)
        => _copyEngine.Paint(ctx.DrawingContext, new Rect(0f, 0f, ctx.ContentBox.Width, ctx.ContentBox.Height), ArcThemeManager.Tokens, ctx.TextEngine);
}
