using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using AwAUI.Text;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// Rich AI model specification and side-by-side comparison card (1:1 fidelity rebuild of official
/// <c>TKCode.Arc.ModelCard</c>) engineered on retained <see cref="DrawingSurface"/> layers and imperative
/// style/attribute overrides driven by a single <see cref="UIClock"/> loop with 0 per-frame DOM rebuilds
/// and 0 idle timers when settled or unmounted:
/// <list type="bullet">
///   <item>Header: 36×36 crossfading mark square (Lucide glyph or monogram on 14% tint), crossfading model name &amp; provider, and Details/Compare switcher.</item>
///   <item>Details panel: 2-line crossfading summary, all 7 modality chips (solid vs dashed <c>[3,3]</c> unsupported), 3 spec tiles (Context window with 4 px gauge &amp; rolling page count, Max output, ISO Knowledge cutoff), Input/Output/Cached pricing tiles, 9-stop geometric monthly volume slider with live rolling cost estimate, and interactive benchmark bars (0.24 s critically-damped spring, 40 ms stagger reveal, hover/focus 0.5 dim emphasis, 2-line rank &amp; gap readout).</item>
///   <item>Compare panel: rival selector, side-by-side metric &amp; benchmark table with 36×4 px mini spring bars, green checkmarks + formatted margins (<c>+25%</c>, <c>2.5x</c>, <c>−20%</c>, <c>+2.3</c>, <c>+3 mo</c>), win tally, and optional footnote.</item>
///   <item>Loading &amp; Error panels: pulsing skeleton (1.6 s cosine in Full motion, static in Reduced/Off) and centered error state with Retry action.</item>
///   <item>Footer: monospace API model ID, Copy model ID button with 1.5 s Copy → Check morph, and Select model action.</item>
/// </list>
/// </summary>
public sealed partial class ModelCard : Component
{
    private const int MaxBenchTabs = 8;
    private const int MaxRivalTabs = 8;
    private static readonly TimeSpan s_frameInterval = TimeSpan.FromMilliseconds(16);

    // Element refs (zero-DOM-rebuild imperative updates)
    private readonly Ref<Element> _rootRef = new();
    private readonly Ref<Element> _markSurfaceRef = new();
    private readonly Ref<Element> _nameSurfaceRef = new();
    private readonly Ref<Element> _providerSurfaceRef = new();
    private readonly Ref<Element> _viewSwitcherRef = new();
    private readonly Ref<Element> _detailsBtnRef = new();
    private readonly Ref<Element> _compareBtnRef = new();

    // 4 stacked panels
    private readonly Ref<Element> _panelDetailsRef = new();
    private readonly Ref<Element> _panelCompareRef = new();
    private readonly Ref<Element> _panelLoadingRef = new();
    private readonly Ref<Element> _panelErrorRef = new();

    // Details refs
    private readonly Ref<Element> _summarySurfaceRef = new();
    private readonly Ref<Element> _chipsSurfaceRef = new();
    private readonly Ref<Element> _contextSurfaceRef = new();
    private readonly Ref<Element> _gaugeSurfaceRef = new();
    private readonly Ref<Element> _pagesSurfaceRef = new();
    private readonly Ref<Element> _maxOutputSurfaceRef = new();
    private readonly Ref<Element> _cutoffSurfaceRef = new();
    private readonly Ref<Element> _priceGridRef = new();
    private readonly Ref<Element> _inputPriceSurfaceRef = new();
    private readonly Ref<Element> _outputPriceSurfaceRef = new();
    private readonly Ref<Element> _cachedPriceCellRef = new();
    private readonly Ref<Element> _cachedPriceSurfaceRef = new();
    private readonly Ref<Element> _sliderSurfaceRef = new();
    private readonly Ref<Element> _costSurfaceRef = new();
    private readonly Ref<Element> _mixSurfaceRef = new();
    private readonly Ref<Element> _benchSectionRef = new();
    private readonly Ref<Element> _captionSurfaceRef = new();
    private readonly Ref<Element>[] _benchTabBtnRefs = new Ref<Element>[MaxBenchTabs];
    private readonly Ref<Element>[] _benchTabSurfaceRefs = new Ref<Element>[MaxBenchTabs];
    private readonly Ref<Element>[] _benchRowBtnRefs = new Ref<Element>[ModelCardTokens.BenchmarkRows];
    private readonly Ref<Element>[] _benchRowSurfaceRefs = new Ref<Element>[ModelCardTokens.BenchmarkRows];
    private readonly Ref<Element> _readoutSurfaceRef = new();

    // Compare refs
    private readonly Ref<Element>[] _rivalTabBtnRefs = new Ref<Element>[MaxRivalTabs];
    private readonly Ref<Element>[] _rivalTabSurfaceRefs = new Ref<Element>[MaxRivalTabs];
    private readonly Ref<Element> _compareTableSurfaceRef = new();

    // Loading & error refs
    private readonly Ref<Element> _skeletonSurfaceRef = new();
    private readonly Ref<Element> _errorGlyphSurfaceRef = new();
    private readonly Ref<Element> _errorMsgSurfaceRef = new();
    private readonly Ref<Element> _retryBtnRef = new();

    // Footer refs
    private readonly Ref<Element> _idSurfaceRef = new();
    private readonly Ref<Element> _copyBtnRef = new();
    private readonly Ref<Element> _copyGlyphSurfaceRef = new();
    private readonly Ref<Element> _copyLabelSurfaceRef = new();
    private readonly Ref<Element> _selectBtnRef = new();
    private readonly Ref<Element> _selectGlyphSurfaceRef = new();
    private readonly Ref<Element> _selectLabelSurfaceRef = new();
    private readonly Ref<Element> _statusRef = new();

    // Retained visual engines
    private readonly ToolCallIconCache _icons = new();
    private readonly ModelCardMarkEngine _markEngine = new();
    private readonly ModelCardTextEngine _nameEngine = new()
    {
        FontSize = ModelCardTokens.NameFontSize,
        LineHeight = ModelCardTokens.NameLineHeight,
        FontWeight = FontWeight.SemiBold,
        Lines = 1,
    };
    private readonly ModelCardTextEngine _providerEngine = new()
    {
        FontSize = ModelCardTokens.ProviderFontSize,
        LineHeight = ModelCardTokens.ProviderLineHeight,
        Lines = 1,
    };
    private readonly ModelCardTextEngine _summaryEngine = new()
    {
        FontSize = ModelCardTokens.SummaryFontSize,
        LineHeight = ModelCardTokens.SummaryLineHeight,
        Lines = 2,
    };
    private readonly ModelCardChipsEngine _chipsEngine = new();
    private readonly ModelCardNumberEngine _contextEngine = new();
    private readonly ModelCardBarEngine _gaugeEngine = new(armed: false) { BarHeight = ModelCardTokens.GaugeHeight };
    private readonly ModelCardNumberEngine _pagesEngine = new()
    {
        FontSize = ModelCardTokens.LabelFontSize,
        LineHeight = ModelCardTokens.LabelLineHeight,
        FontWeight = FontWeight.Normal,
    };
    private readonly ModelCardNumberEngine _maxOutputEngine = new();
    private readonly ModelCardTextEngine _cutoffEngine = new()
    {
        FontSize = ModelCardTokens.ValueFontSize,
        LineHeight = ModelCardTokens.ValueLineHeight,
        FontWeight = FontWeight.SemiBold,
        Lines = 1,
    };
    private readonly ModelCardNumberEngine _inputPriceEngine = new();
    private readonly ModelCardNumberEngine _outputPriceEngine = new();
    private readonly ModelCardNumberEngine _cachedPriceEngine = new();
    private readonly ModelCardSliderEngine _sliderEngine = new();
    private readonly ModelCardNumberEngine _costEngine = new()
    {
        FontSize = ModelCardTokens.CostFontSize,
        LineHeight = ModelCardTokens.CostLineHeight,
        FontWeight = FontWeight.SemiBold,
        AlignRight = true,
    };
    private readonly ModelCardTextEngine _mixEngine = new()
    {
        FontSize = ModelCardTokens.LabelFontSize,
        LineHeight = ModelCardTokens.LabelLineHeight,
        Lines = 1,
    };
    private readonly ModelCardTextEngine _captionEngine = new()
    {
        FontSize = ModelCardTokens.LabelFontSize,
        LineHeight = ModelCardTokens.LabelLineHeight,
        Lines = 1,
    };
    private readonly ModelCardBenchmarkRowEngine[] _benchRowEngines = new ModelCardBenchmarkRowEngine[ModelCardTokens.BenchmarkRows];
    private readonly ModelCardTextEngine _readoutEngine = new()
    {
        FontSize = ModelCardTokens.LabelFontSize,
        LineHeight = ModelCardTokens.ReadoutLineHeight,
        Lines = 2,
    };
    private readonly ModelCardCompareTableEngine _compareEngine = new();
    private readonly ModelCardSkeletonEngine _skeletonEngine = new();
    private readonly ModelCardTextEngine _errorEngine = new()
    {
        FontSize = ModelCardTokens.SummaryFontSize,
        LineHeight = ModelCardTokens.SummaryLineHeight,
        Lines = 3,
    };
    private readonly ModelCardTextEngine _idEngine = new()
    {
        FontSize = ModelCardTokens.IdFontSize,
        LineHeight = ModelCardTokens.LabelLineHeight,
        UseMonoFont = true,
        Lines = 1,
    };
    private readonly ToolCallCopyGlyphEngine _copyGlyphEngine = new();

    // Panel crossfade state (0 = Details, 1 = Compare, 2 = Loading, 3 = Error)
    private readonly double[] _panelOpacities = [1.0, 0.0, 0.0, 0.0];
    private readonly double[] _panelTargets = [1.0, 0.0, 0.0, 0.0];
    private ModelCardPanelKind _shownPanel = ModelCardPanelKind.Details;
    private bool _panelInitialized;

    // Tab slot metadata (imperative, zero DOM rebuilds)
    private readonly string[] _benchTabIds = new string[MaxBenchTabs];
    private readonly string[] _benchTabLabels = new string[MaxBenchTabs];
    private readonly string[] _rivalTabIds = new string[MaxRivalTabs];
    private readonly string[] _rivalTabLabels = new string[MaxRivalTabs];
    private readonly string[] _readouts = new string[ModelCardTokens.BenchmarkRows];

    // Interactive state (non-State<T> -> 0 DOM rebuilds!)
    private ModelCardModel? _model;
    private IReadOnlyList<ModelCardModel>? _rivals;
    private IReadOnlyList<ModelCardBenchmark>? _benchmarks;
    private ModelCardView _view = ModelCardView.Details;
    private string? _compareWith;
    private string? _benchmark;
    private long _monthlyTokens = 100_000_000;
    private double _inputShare = 0.75;
    private string _currency = "USD";
    private bool _isSample;
    private string? _note;
    private bool _isLoading;
    private string? _errorText;
    private bool _canRetry;
    private bool _canSelect = true;
    private bool _isSelected;
    private string? _selectLabel;
    private ModelCardLabels? _labels;
    private bool _allowEmpty;
    private ArcMotionLevel? _motionLevelOverride;

    private int? _hoverRow;
    private int? _focusRow;
    private bool _isDraggingSlider;
    private bool _copied;
    private double _copyHoldRemaining;
    private string _statusAnnouncement = string.Empty;

    // Single UIClock animation loop + diagnostics
    private IDisposable? _clockTimer;
    private TimeSpan _lastTickTime;
    private bool _hasLastTick;
    private bool _themeSubscribed;
    private int _buildCount;

    // Cached delegates
    private readonly Action _stepFrameAction;
    private readonly Action<ArcThemeState> _onThemeChanged;

    public ModelCard()
    {
        for (int i = 0; i < MaxBenchTabs; i++)
        {
            _benchTabBtnRefs[i] = new Ref<Element>();
            _benchTabSurfaceRefs[i] = new Ref<Element>();
            _benchTabIds[i] = string.Empty;
            _benchTabLabels[i] = string.Empty;
        }
        for (int i = 0; i < MaxRivalTabs; i++)
        {
            _rivalTabBtnRefs[i] = new Ref<Element>();
            _rivalTabSurfaceRefs[i] = new Ref<Element>();
            _rivalTabIds[i] = string.Empty;
            _rivalTabLabels[i] = string.Empty;
        }
        for (int i = 0; i < ModelCardTokens.BenchmarkRows; i++)
        {
            _benchRowBtnRefs[i] = new Ref<Element>();
            _benchRowSurfaceRefs[i] = new Ref<Element>();
            _benchRowEngines[i] = new ModelCardBenchmarkRowEngine();
            _readouts[i] = string.Empty;
        }
        _stepFrameAction = StepFrame;
        _onThemeChanged = _ => OnThemeUpdated();
    }

    // ------------------------------------------------------------------ Public API (100% backward compatible + 1:1 TKCode.Arc)

    /// <summary>Use the overview to compare models on all three benchmark axes at once.</summary>
    public ModelCardLayout Layout { get; init; }

    /// <summary>Primary model displayed in the card. When null and <see cref="AllowEmpty"/> is false, displays the default sample model.</summary>
    public ModelCardModel? Model
    {
        get => _model;
        set
        {
            if (ReferenceEquals(_model, value)) return;
            _model = value;
            if (IsMounted) RefreshAll(animate: true);
        }
    }

    /// <summary>Rival models shown in benchmark bars and side-by-side comparison. The primary model itself is automatically filtered out.</summary>
    public IReadOnlyList<ModelCardModel>? Rivals
    {
        get => _rivals;
        set
        {
            if (ReferenceEquals(_rivals, value)) return;
            _rivals = value;
            if (IsMounted) RefreshAll(animate: true);
        }
    }

    /// <summary>Benchmarks rendered in the switcher and compare table.</summary>
    public IReadOnlyList<ModelCardBenchmark>? Benchmarks
    {
        get => _benchmarks;
        set
        {
            if (ReferenceEquals(_benchmarks, value)) return;
            _benchmarks = value;
            if (IsMounted) RefreshAll(animate: true);
        }
    }

    /// <summary>Active view (Details or Compare).</summary>
    public ModelCardView View
    {
        get => _view;
        set
        {
            if (_view == value) return;
            _view = value;
            if (IsMounted)
            {
                RefreshAll(animate: true);
                AnnounceViewOrBenchmark(isView: true);
            }
        }
    }

    /// <summary>ID of the rival model selected in Compare view.</summary>
    public string? CompareWith
    {
        get => _compareWith;
        set
        {
            if (string.Equals(_compareWith, value, StringComparison.Ordinal)) return;
            _compareWith = value;
            if (IsMounted)
            {
                RefreshAll(animate: true);
                AnnounceViewOrBenchmark(isView: true);
            }
        }
    }

    /// <summary>ID of the active benchmark in Details view.</summary>
    public string? Benchmark
    {
        get => _benchmark;
        set
        {
            if (string.Equals(_benchmark, value, StringComparison.Ordinal)) return;
            _benchmark = value;
            if (IsMounted)
            {
                RefreshAll(animate: true);
                AnnounceViewOrBenchmark(isView: false);
            }
        }
    }

    /// <summary>Monthly token volume for the cost estimator (snapped to the nearest geometric stop from 1M to 1B).</summary>
    public long MonthlyTokens
    {
        get => _monthlyTokens;
        set
        {
            long snapped = ModelCardFormat.SnapTokens(value);
            if (_monthlyTokens == snapped) return;
            _monthlyTokens = snapped;
            if (IsMounted) RefreshAll(animate: true);
        }
    }

    /// <summary>Share of monthly tokens billed at input price (default 0.75 = 75% input / 25% output).</summary>
    public double InputShare
    {
        get => _inputShare;
        set
        {
            if (Math.Abs(_inputShare - value) < 1e-9) return;
            _inputShare = value;
            if (IsMounted) RefreshAll(animate: true);
        }
    }

    /// <summary>ISO 4217 currency code for prices and cost estimates (default "USD").</summary>
    public string Currency
    {
        get => _currency;
        set
        {
            string next = string.IsNullOrWhiteSpace(value) ? "USD" : value;
            if (string.Equals(_currency, next, StringComparison.Ordinal)) return;
            _currency = next;
            if (IsMounted) RefreshAll(animate: true);
        }
    }

    /// <summary>Marks prices and scores as samples in the benchmark caption and compare footnote.</summary>
    public bool IsSample
    {
        get => _isSample;
        set
        {
            if (_isSample == value) return;
            _isSample = value;
            if (IsMounted) RefreshAll(animate: false);
        }
    }

    /// <summary>Optional footnote under the compare table; null falls back to sample footnote when <see cref="IsSample"/> is true.</summary>
    public string? Note
    {
        get => _note;
        set
        {
            if (string.Equals(_note, value, StringComparison.Ordinal)) return;
            _note = value;
            if (IsMounted) RefreshAll(animate: false);
        }
    }

    /// <summary>Displays the pulsing loading skeleton and disables view switching.</summary>
    public bool IsLoading
    {
        get => _isLoading;
        set
        {
            if (_isLoading == value) return;
            _isLoading = value;
            if (IsMounted)
            {
                RefreshAll(animate: true);
                if (value) Announce(EffectiveLabels.Loading);
            }
        }
    }

    /// <summary>Replaces the body with an error message when non-empty.</summary>
    public string? ErrorText
    {
        get => _errorText;
        set
        {
            if (string.Equals(_errorText, value, StringComparison.Ordinal)) return;
            _errorText = value;
            if (IsMounted) RefreshAll(animate: true);
        }
    }

    /// <summary>Shows a Retry button in the error state.</summary>
    public bool CanRetry
    {
        get => _canRetry;
        set
        {
            if (_canRetry == value) return;
            _canRetry = value;
            if (IsMounted) RefreshAll(animate: false);
        }
    }

    /// <summary>Shows the Select model action in the footer (default true).</summary>
    public bool CanSelect
    {
        get => _canSelect;
        set
        {
            if (_canSelect == value) return;
            _canSelect = value;
            if (IsMounted) RefreshAll(animate: false);
        }
    }

    /// <summary>Selected state of the Select model button.</summary>
    public bool IsSelected
    {
        get => _isSelected;
        set
        {
            if (_isSelected == value) return;
            _isSelected = value;
            if (IsMounted) RefreshAll(animate: false);
        }
    }

    /// <summary>Custom label for the Select button; null uses <see cref="ModelCardLabels.UseModel"/>.</summary>
    public string? SelectLabel
    {
        get => _selectLabel;
        set
        {
            if (string.Equals(_selectLabel, value, StringComparison.Ordinal)) return;
            _selectLabel = value;
            if (IsMounted) RefreshAll(animate: false);
        }
    }

    /// <summary>Localized copy and formatting functions.</summary>
    [System.Diagnostics.CodeAnalysis.AllowNull]
    public ModelCardLabels Labels
    {
        get => _labels ?? ModelCardLabels.FromLocalization(ArcLocalization.ResolveManager(this));
        set
        {
            if (ReferenceEquals(_labels, value)) return;
            _labels = value;
            if (IsMounted) RefreshAll(animate: false);
        }
    }

    private ModelCardLabels EffectiveLabels =>
        _labels ?? ModelCardLabels.ResolveCached(ArcLocalization.ResolveManager(this));

    /// <summary>When true and <see cref="Model"/> is null, renders the empty "No model selected" card instead of the default sample model.</summary>
    public bool AllowEmpty
    {
        get => _allowEmpty;
        set
        {
            if (_allowEmpty == value) return;
            _allowEmpty = value;
            if (IsMounted) RefreshAll(animate: false);
        }
    }

    /// <summary>Optional motion level override (Full, Reduced, Off); null follows <see cref="ArcThemeManager"/>.</summary>
    public ArcMotionLevel? MotionLevelOverride
    {
        get => _motionLevelOverride;
        set
        {
            if (_motionLevelOverride == value) return;
            _motionLevelOverride = value;
            if (IsMounted)
            {
                if (EffectiveMotionLevel != ArcMotionLevel.Full)
                {
                    SnapAllAnimations();
                }
                RefreshAll(animate: false);
            }
        }
    }

    /// <summary>Invoked when switching between Details and Compare.</summary>
    public Action<ModelCardView>? OnViewChanged { get; set; }

    /// <summary>Invoked when switching the active rival model.</summary>
    public Action<string>? OnCompareWithChanged { get; set; }

    /// <summary>Invoked when switching the active benchmark.</summary>
    public Action<string>? OnBenchmarkChanged { get; set; }

    /// <summary>Invoked when the monthly token volume changes via the slider.</summary>
    public Action<long>? OnMonthlyTokensChanged { get; set; }

    /// <summary>Invoked when the model API ID is copied.</summary>
    public Action<string>? OnIdCopied { get; set; }

    /// <summary>Invoked when the user clicks Select model.</summary>
    public Action<ModelCardModel>? OnSelect { get; set; }

    /// <summary>Invoked when the user clicks Retry in the error state.</summary>
    public Action? OnRetry { get; set; }

    /// <summary>Invoked once mounted with this instance for imperative control or testing.</summary>
    public Action<ModelCard>? OnReady { get; set; }

    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    // ------------------------------------------------------------------ Internal inspection & test hooks

    internal int BuildCount => _buildCount;
    internal bool HasActiveTimer => _clockTimer is not null;
    internal ModelCardPanelKind ShownPanel => _shownPanel;
    internal int? ActiveRow => _hoverRow ?? _focusRow;
    internal bool IsCopied => _copied;
    internal string StatusAnnouncement => _statusAnnouncement;
    internal string CostText => _costEngine.Text;
    internal string CostDisplayText => _costEngine.DisplayText;
    internal string ContextText => _contextEngine.Text;
    internal string PagesText => _pagesEngine.Text;
    internal string CutoffText => _cutoffEngine.Text;
    internal string ReadoutText => _readoutEngine.Text;
    internal string CaptionText => _captionEngine.Text;
    internal string TallyText => _compareEngine.TallyText;
    internal string FootnoteText => _compareEngine.FootnoteText;
    internal double GaugeShown => _gaugeEngine.Shown;
    internal ModelCardBenchmarkRowEngine[] BenchmarkRows => _benchRowEngines;
    internal ModelCardCompareTableEngine CompareTable => _compareEngine;

    internal bool HasActiveAnimation
    {
        get
        {
            if (_isLoading && EffectiveMotionLevel == ArcMotionLevel.Full)
            {
                return true;
            }
            if (_copyHoldRemaining > 0.0 || _copyGlyphEngine.IsAnimating(EffectiveMotionLevel))
            {
                return true;
            }
            for (int i = 0; i < 4; i++)
            {
                if (Math.Abs(_panelOpacities[i] - _panelTargets[i]) > 0.002)
                {
                    return true;
                }
            }
            if (_markEngine.IsAnimating
                || _nameEngine.IsAnimating
                || _providerEngine.IsAnimating
                || _summaryEngine.IsAnimating
                || _contextEngine.IsAnimating
                || _gaugeEngine.IsAnimating
                || _pagesEngine.IsAnimating
                || _maxOutputEngine.IsAnimating
                || _cutoffEngine.IsAnimating
                || _inputPriceEngine.IsAnimating
                || _outputPriceEngine.IsAnimating
                || _cachedPriceEngine.IsAnimating
                || _sliderEngine.IsAnimating
                || _costEngine.IsAnimating
                || _captionEngine.IsAnimating
                || _readoutEngine.IsAnimating
                || _compareEngine.IsAnimating
                || _idEngine.IsAnimating)
            {
                return true;
            }
            for (int i = 0; i < ModelCardTokens.BenchmarkRows; i++)
            {
                if (_benchRowEngines[i].IsAnimating)
                {
                    return true;
                }
            }
            return false;
        }
    }

    internal ArcMotionLevel EffectiveMotionLevel
        => _motionLevelOverride ?? ArcThemeManager.Current.MotionLevel;

    internal bool HasExplicitModel => _model is not null || !_allowEmpty;

    internal ModelCardModel ShownModel
    {
        get
        {
            if (_model is not null) return _model;
            return _allowEmpty ? ModelCardModel.Empty : ModelCardPresets.ClaudeSonnet4;
        }
    }

    internal IReadOnlyList<ModelCardModel> ShownRivals
    {
        get
        {
            IReadOnlyList<ModelCardModel>? source = _rivals;
            if (source is null && _model is null && !_allowEmpty)
            {
                source = ModelCardPresets.DefaultRivals;
            }
            if (source is null || source.Count == 0)
            {
                return Array.Empty<ModelCardModel>();
            }
            string ownId = ShownModel.Id;
            var list = new List<ModelCardModel>(source.Count);
            for (int i = 0; i < source.Count; i++)
            {
                var r = source[i];
                if (r is not null && !string.Equals(r.Id, ownId, StringComparison.Ordinal))
                {
                    list.Add(r);
                }
            }
            return list;
        }
    }

    internal IReadOnlyList<ModelCardBenchmark> AllBenchmarks
    {
        get
        {
            if (_benchmarks is not null) return _benchmarks;
            return _model is null && !_allowEmpty ? ModelCardPresets.DefaultBenchmarks : Array.Empty<ModelCardBenchmark>();
        }
    }

    internal IReadOnlyList<ModelCardBenchmark> OfferedBenchmarks
    {
        get
        {
            var all = AllBenchmarks;
            if (all.Count == 0) return Array.Empty<ModelCardBenchmark>();
            var model = ShownModel;
            var list = new List<ModelCardBenchmark>(all.Count);
            for (int i = 0; i < all.Count; i++)
            {
                if (model.ScoreOf(all[i].Id) is not null)
                {
                    list.Add(all[i]);
                }
            }
            return list;
        }
    }

    internal ModelCardBenchmark? CurrentBenchmark
    {
        get
        {
            var offered = OfferedBenchmarks;
            if (offered.Count == 0) return null;
            if (!string.IsNullOrEmpty(_benchmark))
            {
                for (int i = 0; i < offered.Count; i++)
                {
                    if (string.Equals(offered[i].Id, _benchmark, StringComparison.Ordinal))
                    {
                        return offered[i];
                    }
                }
            }
            return offered[0];
        }
    }

    internal ModelCardModel? CurrentRival
    {
        get
        {
            var rivals = ShownRivals;
            if (rivals.Count == 0) return null;
            if (!string.IsNullOrEmpty(_compareWith))
            {
                for (int i = 0; i < rivals.Count; i++)
                {
                    if (string.Equals(rivals[i].Id, _compareWith, StringComparison.Ordinal))
                    {
                        return rivals[i];
                    }
                }
            }
            return rivals[0];
        }
    }

    internal ModelCardPanelKind ActivePanel
        => _isLoading
            ? ModelCardPanelKind.Loading
            : !string.IsNullOrEmpty(_errorText)
                ? ModelCardPanelKind.Error
                : _view == ModelCardView.Compare && CurrentRival is not null
                    ? ModelCardPanelKind.Compare
                    : ModelCardPanelKind.Details;

    // ------------------------------------------------------------------ Lifecycle

    protected override void OnMount()
    {
        if (!_themeSubscribed)
        {
            _themeSubscribed = true;
            ArcThemeManager.Changed += _onThemeChanged;
        }
        RefreshAll(animate: false);
        if (Layout == ModelCardLayout.Standard) RevealBenchmarkBars();
        OnReady?.Invoke(this);
    }

    protected override void OnUnmount()
    {
        StopClock();
        if (_themeSubscribed)
        {
            _themeSubscribed = false;
            ArcThemeManager.Changed -= _onThemeChanged;
        }
        _icons.Clear();
    }

    // ------------------------------------------------------------------ Build (runs ONCE; 0 per-frame DOM rebuilds!)

    protected override Node Build()
    {
        _buildCount++;
        _ = _labels is null ? ModelCardLabels.ResolveCached(ArcLocalization.ResolveManager(this)) : null;

        if (Layout == ModelCardLayout.Overview) return BuildOverview();

        var root = new Div
        {
            Ref = _rootRef,
            Children =
            [
                BuildHeader(),
                BuildHairline(),
                BuildPanelStack(),
                BuildHairline(),
                BuildFooter(),
                BuildStatusAnnouncer(),
            ],
        };

        return ArcSpecialAiParts.Style(
            root,
            "arc-model-card",
            "flex w-full max-w-[640px] flex-col gap-[18px] rounded-panel border border-border bg-surface p-5 shadow-resting",
            Class,
            Rest);
    }

    private static Div BuildHairline() => new() { Class = "h-px w-full bg-border-subtle" };

    private Div BuildHeader()
    {
        var markSurface = new DrawingSurface(ctx => _markEngine.Paint(ctx.DrawingContext, ctx.TextEngine, SurfaceSize(ctx), ArcThemeManager.PeekTokens(), _icons))
        {
            Ref = _markSurfaceRef,
            Class = "size-9 shrink-0",
            Role = Role.Image,
            Measure = _ => new Size(ModelCardTokens.MarkSize, ModelCardTokens.MarkSize),
        };

        var nameSurface = new DrawingSurface(ctx => _nameEngine.Paint(ctx.DrawingContext, ctx.TextEngine, SurfaceSize(ctx), ArcThemeManager.PeekTokens().Foreground))
        {
            Ref = _nameSurfaceRef,
            Class = "h-[22px] w-full",
            Measure = ctx => _nameEngine.Measure(ctx.TextEngine, ctx.AvailableWidth),
        };

        var providerSurface = new DrawingSurface(ctx => _providerEngine.Paint(ctx.DrawingContext, ctx.TextEngine, SurfaceSize(ctx), ArcThemeManager.PeekTokens().TextMuted))
        {
            Ref = _providerSurfaceRef,
            Class = "h-[18px] w-full",
            Measure = ctx => _providerEngine.Measure(ctx.TextEngine, ctx.AvailableWidth),
        };

        var detailsBtn = new UIButton
        {
            Ref = _detailsBtnRef,
            Class = "rounded-pill px-2.5 py-1 text-xs font-medium cursor-pointer",
            OnClick = _ => SwitchView(ModelCardView.Details),
            Children = [new UIText(EffectiveLabels.Details)],
        };
        detailsBtn.Attributes["data-slot"] = "arc-model-card-view";

        var compareBtn = new UIButton
        {
            Ref = _compareBtnRef,
            Class = "rounded-pill px-2.5 py-1 text-xs font-medium cursor-pointer",
            OnClick = _ => SwitchView(ModelCardView.Compare),
            Children = [new UIText(EffectiveLabels.Compare)],
        };
        compareBtn.Attributes["data-slot"] = "arc-model-card-view";

        return new Div
        {
            Class = "flex items-center justify-between gap-3",
            Children =
            [
                new Div
                {
                    Class = "flex min-w-0 flex-1 items-center gap-3",
                    Children =
                    [
                        markSurface,
                        new Div
                        {
                            Class = "flex min-w-0 flex-1 flex-col",
                            Children = [nameSurface, providerSurface],
                        },
                    ],
                },
                new Div
                {
                    Ref = _viewSwitcherRef,
                    Class = "inline-flex shrink-0 items-center gap-0.5 rounded-pill bg-surface-muted p-0.5",
                    Children = [detailsBtn, compareBtn],
                },
            ],
        };
    }

    private Div BuildPanelStack()
    {
        var details = BuildDetailsPanel();
        var compare = BuildComparePanel();
        var loading = BuildLoadingPanel();
        var error = BuildErrorPanel();

        return new Div
        {
            Class = "relative w-full",
            Children = [details, compare, loading, error],
        };
    }

    private Div BuildDetailsPanel()
    {
        var summarySurface = new DrawingSurface(ctx => _summaryEngine.Paint(ctx.DrawingContext, ctx.TextEngine, SurfaceSize(ctx), ArcThemeManager.PeekTokens().TextSecondary))
        {
            Ref = _summarySurfaceRef,
            Class = "w-full",
            Measure = ctx => _summaryEngine.Measure(ctx.TextEngine, ctx.AvailableWidth),
        };

        var chipsSurface = new DrawingSurface(ctx => _chipsEngine.Paint(ctx.DrawingContext, ctx.TextEngine, SurfaceSize(ctx), ArcThemeManager.PeekTokens(), _icons))
        {
            Ref = _chipsSurfaceRef,
            Class = "w-full",
            Measure = ctx => _chipsEngine.Measure(ctx.TextEngine, ctx.AvailableWidth),
        };

        // Spec cells: Context window (with gauge & pages), Max output, Knowledge cutoff
        var contextSurface = new DrawingSurface(ctx =>
        {
            var t = ArcThemeManager.PeekTokens();
            _contextEngine.Paint(ctx.DrawingContext, ctx.TextEngine, SurfaceSize(ctx), t.Foreground, t.TextMuted);
        })
        {
            Ref = _contextSurfaceRef,
            Class = "h-6 w-full",
            Measure = ctx => _contextEngine.Measure(ctx.TextEngine),
        };
        var gaugeSurface = new DrawingSurface(ctx =>
        {
            var t = ArcThemeManager.PeekTokens();
            _gaugeEngine.Paint(ctx.DrawingContext, new Rect(0f, 0f, ctx.ContentBox.Width, ctx.ContentBox.Height), t.SurfaceMuted, t.Accent);
        })
        {
            Ref = _gaugeSurfaceRef,
            Class = "h-1 w-full",
            Role = Role.Image,
            Measure = ctx => new Size(float.IsFinite(ctx.AvailableWidth) ? ctx.AvailableWidth : 120f, ModelCardTokens.GaugeHeight),
        };
        var pagesSurface = new DrawingSurface(ctx =>
        {
            var t = ArcThemeManager.PeekTokens();
            _pagesEngine.Paint(ctx.DrawingContext, ctx.TextEngine, SurfaceSize(ctx), t.TextMuted, t.TextMuted);
        })
        {
            Ref = _pagesSurfaceRef,
            Class = "h-4 w-full",
            Measure = ctx => _pagesEngine.Measure(ctx.TextEngine),
        };
        var maxOutputSurface = new DrawingSurface(ctx =>
        {
            var t = ArcThemeManager.PeekTokens();
            _maxOutputEngine.Paint(ctx.DrawingContext, ctx.TextEngine, SurfaceSize(ctx), t.Foreground, t.TextMuted);
        })
        {
            Ref = _maxOutputSurfaceRef,
            Class = "h-6 w-full",
            Measure = ctx => _maxOutputEngine.Measure(ctx.TextEngine),
        };
        var cutoffSurface = new DrawingSurface(ctx => _cutoffEngine.Paint(ctx.DrawingContext, ctx.TextEngine, SurfaceSize(ctx), ArcThemeManager.PeekTokens().Foreground))
        {
            Ref = _cutoffSurfaceRef,
            Class = "h-6 w-full",
            Measure = ctx => _cutoffEngine.Measure(ctx.TextEngine, ctx.AvailableWidth),
        };

        var specGrid = new Div
        {
            Class = "grid grid-cols-3 gap-2",
            Children =
            [
                BuildSpecTile(EffectiveLabels.ContextWindow, contextSurface, new Div { Class = "flex flex-col gap-1.5 pt-1", Children = [gaugeSurface, pagesSurface] }),
                BuildSpecTile(EffectiveLabels.MaxOutput, maxOutputSurface),
                BuildSpecTile(EffectiveLabels.KnowledgeCutoff, cutoffSurface),
            ],
        };

        // Pricing tiles
        var inputPriceSurface = new DrawingSurface(ctx =>
        {
            var t = ArcThemeManager.PeekTokens();
            _inputPriceEngine.Paint(ctx.DrawingContext, ctx.TextEngine, SurfaceSize(ctx), t.Foreground, t.TextMuted);
        })
        {
            Ref = _inputPriceSurfaceRef,
            Class = "h-6 w-full",
            Measure = ctx => _inputPriceEngine.Measure(ctx.TextEngine),
        };
        var outputPriceSurface = new DrawingSurface(ctx =>
        {
            var t = ArcThemeManager.PeekTokens();
            _outputPriceEngine.Paint(ctx.DrawingContext, ctx.TextEngine, SurfaceSize(ctx), t.Foreground, t.TextMuted);
        })
        {
            Ref = _outputPriceSurfaceRef,
            Class = "h-6 w-full",
            Measure = ctx => _outputPriceEngine.Measure(ctx.TextEngine),
        };
        var cachedPriceSurface = new DrawingSurface(ctx =>
        {
            var t = ArcThemeManager.PeekTokens();
            _cachedPriceEngine.Paint(ctx.DrawingContext, ctx.TextEngine, SurfaceSize(ctx), t.Foreground, t.TextMuted);
        })
        {
            Ref = _cachedPriceSurfaceRef,
            Class = "h-6 w-full",
            Measure = ctx => _cachedPriceEngine.Measure(ctx.TextEngine),
        };
        var cachedTile = BuildSpecTile(EffectiveLabels.CachedInput, cachedPriceSurface);
        cachedTile.Ref = _cachedPriceCellRef;

        var priceSection = new Div
        {
            Class = "flex flex-col gap-2",
            Children =
            [
                new UIText(EffectiveLabels.PricesHeading) { Class = "text-[13px] font-medium text-foreground" },
                new Div
                {
                    Ref = _priceGridRef,
                    Class = "grid grid-cols-3 gap-2",
                    Children =
                    [
                        BuildSpecTile(EffectiveLabels.Input, inputPriceSurface),
                        BuildSpecTile(EffectiveLabels.Output, outputPriceSurface),
                        cachedTile,
                    ],
                },
            ],
        };

        // Monthly cost estimator (9-stop interactive slider + rolling cost + input/output mix)
        var sliderSurface = new DrawingSurface(ctx => _sliderEngine.Paint(ctx.DrawingContext, ctx.TextEngine, SurfaceSize(ctx), ArcThemeManager.PeekTokens()))
        {
            Ref = _sliderSurfaceRef,
            Class = "h-[44px] min-w-0 flex-1 cursor-pointer",
            TabIndex = 0,
            Role = Role.Slider,
            Measure = ctx => _sliderEngine.Measure(ctx.AvailableWidth),
            OnPointerDown = ev =>
            {
                _isDraggingSlider = true;
                _sliderSurfaceRef.Current?.SetPointerCapture(ev.PointerId);
                UpdateSliderFromPointer(ev.Position.X);
            },
            OnPointerMove = ev =>
            {
                if (_isDraggingSlider)
                {
                    UpdateSliderFromPointer(ev.Position.X);
                }
            },
            OnPointerUp = ev =>
            {
                _isDraggingSlider = false;
                _sliderSurfaceRef.Current?.ReleasePointerCapture(ev.PointerId);
            },
            OnPointerCancel = ev =>
            {
                _isDraggingSlider = false;
                _sliderSurfaceRef.Current?.ReleasePointerCapture(ev.PointerId);
            },
            OnKeyDown = ev =>
            {
                int cur = _sliderEngine.StopIndex;
                int next = ev.Key switch
                {
                    "ArrowLeft" or "ArrowDown" => Math.Max(0, cur - 1),
                    "ArrowRight" or "ArrowUp" => Math.Min(ModelCardFormat.VolumeStops.Length - 1, cur + 1),
                    "Home" => 0,
                    "End" => ModelCardFormat.VolumeStops.Length - 1,
                    _ => cur,
                };
                if (next != cur)
                {
                    SetVolumeStop(next);
                }
            },
        };
        sliderSurface.Attributes["data-slot"] = "arc-model-card-volume-slider";

        var costSurface = new DrawingSurface(ctx =>
        {
            var t = ArcThemeManager.PeekTokens();
            _costEngine.Paint(ctx.DrawingContext, ctx.TextEngine, SurfaceSize(ctx), t.Foreground, t.TextMuted);
        })
        {
            Ref = _costSurfaceRef,
            Class = "h-[28px] w-[136px] shrink-0",
            Measure = _ => new Size(ModelCardTokens.CostWidth, ModelCardTokens.CostLineHeight),
        };

        var mixSurface = new DrawingSurface(ctx => _mixEngine.Paint(ctx.DrawingContext, ctx.TextEngine, SurfaceSize(ctx), ArcThemeManager.PeekTokens().TextMuted))
        {
            Ref = _mixSurfaceRef,
            Class = "h-4 w-full",
            Measure = ctx => _mixEngine.Measure(ctx.TextEngine, ctx.AvailableWidth),
        };

        var estimatorSection = new Div
        {
            Class = "flex w-full min-w-0 flex-col gap-1.5",
            Children =
            [
                new UIText(EffectiveLabels.EstimateHeading) { Class = "text-[13px] font-medium text-foreground" },
                new Div
                {
                    Class = "flex w-full min-w-0 items-end gap-3",
                    Children = [sliderSurface, costSurface],
                },
                mixSurface,
            ],
        };

        // Benchmarks section
        var benchTabNodes = new NodeList();
        for (int i = 0; i < MaxBenchTabs; i++)
        {
            int idx = i;
            var labelSurf = new DrawingSurface(ctx => PaintTabLabel(ctx.DrawingContext, ctx.TextEngine, SurfaceSize(ctx), _benchTabLabels[idx], IsBenchTabActive(idx)))
            {
                Ref = _benchTabSurfaceRefs[idx],
                Class = "h-4",
                Measure = ctx => MeasureTabLabel(ctx.TextEngine, _benchTabLabels[idx]),
            };
            var btn = new UIButton
            {
                Ref = _benchTabBtnRefs[idx],
                Class = "rounded-pill px-2.5 py-0.5 text-[11px] font-medium cursor-pointer",
                OnClick = _ => SelectBenchmarkSlot(idx),
                Children = [labelSurf],
            };
            btn.Attributes["data-slot"] = "arc-model-card-benchmark-tab";
            benchTabNodes.Add(btn);
        }

        var captionSurface = new DrawingSurface(ctx => _captionEngine.Paint(ctx.DrawingContext, ctx.TextEngine, SurfaceSize(ctx), ArcThemeManager.PeekTokens().TextMuted))
        {
            Ref = _captionSurfaceRef,
            Class = "h-4 w-full",
            Measure = ctx => _captionEngine.Measure(ctx.TextEngine, ctx.AvailableWidth),
        };

        var benchRowNodes = new NodeList();
        for (int i = 0; i < ModelCardTokens.BenchmarkRows; i++)
        {
            int idx = i;
            var rowSurf = new DrawingSurface(ctx => _benchRowEngines[idx].Paint(ctx.DrawingContext, ctx.TextEngine, SurfaceSize(ctx), ArcThemeManager.PeekTokens()))
            {
                Ref = _benchRowSurfaceRefs[idx],
                Class = "h-[34px] w-full",
                Measure = ctx => new Size(float.IsFinite(ctx.AvailableWidth) ? ctx.AvailableWidth : 480f, _benchRowEngines[idx].Height),
            };
            var rowBtn = new UIButton
            {
                Ref = _benchRowBtnRefs[idx],
                Class = "w-full p-0 text-left bg-transparent border-0 cursor-pointer",
                OnPointerEnter = _ => SetHoverRow(idx),
                OnPointerLeave = _ => ClearHoverRow(idx),
                OnFocus = _ => SetFocusRow(idx),
                OnBlur = _ => ClearFocusRow(idx),
                OnClick = _ => SetFocusRow(idx),
                Children = [rowSurf],
            };
            rowBtn.Attributes["data-slot"] = "arc-model-card-benchmark-row";
            benchRowNodes.Add(rowBtn);
        }

        var readoutSurface = new DrawingSurface(ctx => _readoutEngine.Paint(ctx.DrawingContext, ctx.TextEngine, SurfaceSize(ctx), ArcThemeManager.PeekTokens().TextSecondary))
        {
            Ref = _readoutSurfaceRef,
            Class = "w-full",
            Measure = ctx => _readoutEngine.Measure(ctx.TextEngine, ctx.AvailableWidth),
        };

        var benchSection = new Div
        {
            Ref = _benchSectionRef,
            Class = "flex flex-col gap-2",
            Children =
            [
                new Div
                {
                    Class = "flex flex-wrap items-center justify-between gap-2",
                    Children =
                    [
                        new UIText(EffectiveLabels.BenchmarksHeading) { Class = "text-[13px] font-medium text-foreground" },
                        new Div { Class = "inline-flex items-center gap-1 rounded-pill bg-surface-muted p-0.5", Children = benchTabNodes },
                    ],
                },
                captionSurface,
                new Div { Class = "flex flex-col gap-0.5", Children = benchRowNodes },
                readoutSurface,
            ],
        };

        var panel = new Div
        {
            Ref = _panelDetailsRef,
            Class = "flex w-full flex-col gap-[18px]",
            Children = [summarySurface, chipsSurface, specGrid, priceSection, estimatorSection, benchSection],
        };
        panel.Attributes["data-slot"] = "arc-model-card-panel-details";
        return panel;
    }

    private Div BuildComparePanel()
    {
        var rivalTabNodes = new NodeList();
        for (int i = 0; i < MaxRivalTabs; i++)
        {
            int idx = i;
            var labelSurf = new DrawingSurface(ctx => PaintTabLabel(ctx.DrawingContext, ctx.TextEngine, SurfaceSize(ctx), _rivalTabLabels[idx], IsRivalTabActive(idx)))
            {
                Ref = _rivalTabSurfaceRefs[idx],
                Class = "h-4",
                Measure = ctx => MeasureTabLabel(ctx.TextEngine, _rivalTabLabels[idx]),
            };
            var btn = new UIButton
            {
                Ref = _rivalTabBtnRefs[idx],
                Class = "rounded-pill px-2.5 py-1 text-xs font-medium cursor-pointer",
                OnClick = _ => SelectRivalSlot(idx),
                Children = [labelSurf],
            };
            btn.Attributes["data-slot"] = "arc-model-card-rival-tab";
            rivalTabNodes.Add(btn);
        }

        var tableSurface = new DrawingSurface(ctx => _compareEngine.Paint(ctx.DrawingContext, ctx.TextEngine, SurfaceSize(ctx), ArcThemeManager.PeekTokens(), _icons))
        {
            Ref = _compareTableSurfaceRef,
            Class = "w-full",
            Measure = ctx => _compareEngine.Measure(ctx.AvailableWidth),
        };

        var panel = new Div
        {
            Ref = _panelCompareRef,
            Class = "flex w-full flex-col gap-3",
            Children =
            [
                new Div
                {
                    Class = "flex flex-wrap items-center gap-2",
                    Children =
                    [
                        new UIText(EffectiveLabels.CompareWith) { Class = "text-[13px] font-medium text-foreground" },
                        new Div { Class = "flex flex-wrap items-center gap-1.5", Children = rivalTabNodes },
                    ],
                },
                tableSurface,
            ],
        };
        panel.Attributes["data-slot"] = "arc-model-card-panel-compare";
        return panel;
    }

    private Div BuildLoadingPanel()
    {
        var skelSurface = new DrawingSurface(ctx => _skeletonEngine.Paint(ctx.DrawingContext, SurfaceSize(ctx), ArcThemeManager.PeekTokens()))
        {
            Ref = _skeletonSurfaceRef,
            Class = "h-[420px] w-full",
            Role = Role.Image,
            Measure = ctx => new Size(float.IsFinite(ctx.AvailableWidth) ? ctx.AvailableWidth : 560f, 420f),
        };

        var panel = new Div
        {
            Ref = _panelLoadingRef,
            Class = "flex w-full flex-col",
            Children = [skelSurface],
        };
        panel.Attributes["data-slot"] = "arc-model-card-panel-loading";
        return panel;
    }

    private Div BuildErrorPanel()
    {
        var glyphSurf = new DrawingSurface(ctx => _icons.Draw(ctx.DrawingContext, ArcIcons.CircleAlert, new Rect(0f, 0f, 22f, 22f), ArcThemeManager.PeekTokens().Danger))
        {
            Ref = _errorGlyphSurfaceRef,
            Class = "size-[22px]",
            Role = Role.Image,
            Measure = _ => new Size(22f, 22f),
        };

        var msgSurf = new DrawingSurface(ctx => _errorEngine.Paint(ctx.DrawingContext, ctx.TextEngine, SurfaceSize(ctx), ArcThemeManager.PeekTokens().TextSecondary))
        {
            Ref = _errorMsgSurfaceRef,
            Class = "w-full max-w-[360px]",
            Measure = ctx => _errorEngine.Measure(ctx.TextEngine, MathF.Min(360f, ctx.AvailableWidth)),
        };

        var retryBtn = new UIButton
        {
            Ref = _retryBtnRef,
            Class = "inline-flex h-8 items-center justify-center rounded-pill border border-border bg-surface-muted px-3 text-xs font-medium text-foreground cursor-pointer",
            OnClick = _ => OnRetry?.Invoke(),
            Children = [new UIText(EffectiveLabels.Retry)],
        };
        retryBtn.Attributes["data-slot"] = "arc-model-card-retry";

        var panel = new Div
        {
            Ref = _panelErrorRef,
            Class = "flex min-h-[220px] w-full flex-col items-center justify-center gap-3 py-8 text-center",
            Children = [glyphSurf, msgSurf, retryBtn],
        };
        panel.Attributes["data-slot"] = "arc-model-card-panel-error";
        return panel;
    }

    private Div BuildFooter()
    {
        var idSurface = new DrawingSurface(ctx => _idEngine.Paint(ctx.DrawingContext, ctx.TextEngine, SurfaceSize(ctx), ArcThemeManager.PeekTokens().TextSecondary))
        {
            Ref = _idSurfaceRef,
            Class = "h-4 min-w-0 flex-1",
            Measure = ctx => _idEngine.Measure(ctx.TextEngine, ctx.AvailableWidth),
        };

        var copyGlyphSurf = new DrawingSurface(ctx => _copyGlyphEngine.Paint(ctx.DrawingContext, SurfaceSize(ctx), ArcThemeManager.PeekTokens(), hovered: false, _icons))
        {
            Ref = _copyGlyphSurfaceRef,
            Class = "size-3.5 shrink-0",
            Role = Role.Image,
            Measure = _ => new Size(14f, 14f),
        };

        var copyLabelSurf = new DrawingSurface(ctx => PaintFooterLabel(ctx.DrawingContext, ctx.TextEngine, SurfaceSize(ctx), _copied ? EffectiveLabels.Copied : EffectiveLabels.CopyId, isPrimary: false))
        {
            Ref = _copyLabelSurfaceRef,
            Class = "h-4",
            Measure = ctx => MeasureFooterLabel(ctx.TextEngine, _copied ? EffectiveLabels.Copied : EffectiveLabels.CopyId),
        };

        var copyBtn = new UIButton
        {
            Ref = _copyBtnRef,
            Class = "inline-flex h-7 items-center gap-1.5 rounded-pill border border-border-subtle bg-surface-muted px-2.5 text-xs font-medium text-secondary hover:text-foreground cursor-pointer",
            OnClick = _ => TriggerCopyId(),
            Children = [copyGlyphSurf, copyLabelSurf],
        };
        if (Layout == ModelCardLayout.Overview)
        {
            copyBtn.Class = (LargeTargets ? "h-11 " : "h-8 ") + "inline-flex items-center justify-center gap-2 rounded-[13px] border border-border bg-surface px-3 text-[13px] font-medium text-foreground hover:bg-surface-muted cursor-pointer";
            copyBtn.Disabled = string.IsNullOrEmpty(ShownModel.Id);
            copyBtn.Style = "min-width:139px";
            copyBtn.AriaLabel = _copied ? EffectiveLabels.Copied : EffectiveLabels.CopyId;
        }
        copyBtn.Attributes["data-slot"] = "arc-model-card-copy-id";

        var selectGlyphSurf = new DrawingSurface(ctx =>
        {
            var t = ArcThemeManager.PeekTokens();
            _icons.Draw(ctx.DrawingContext, _isSelected ? ArcIcons.Check : ArcIcons.Cpu, new Rect(0f, 0f, 14f, 14f), t.AccentForeground);
        })
        {
            Ref = _selectGlyphSurfaceRef,
            Class = "size-3.5 shrink-0",
            Role = Role.Image,
            Measure = _ => new Size(14f, 14f),
        };

        var selectLabelSurf = new DrawingSurface(ctx => PaintFooterLabel(ctx.DrawingContext, ctx.TextEngine, SurfaceSize(ctx), CurrentSelectLabel, isPrimary: true))
        {
            Ref = _selectLabelSurfaceRef,
            Class = "h-4",
            Measure = ctx => MeasureFooterLabel(ctx.TextEngine, CurrentSelectLabel),
        };

        var selectBtn = new UIButton
        {
            Ref = _selectBtnRef,
            Class = "inline-flex h-7 items-center gap-1.5 rounded-pill bg-accent px-3 text-xs font-medium text-accent-foreground cursor-pointer",
            OnClick = _ => TriggerSelectModel(),
            Children = [selectGlyphSurf, selectLabelSurf],
        };
        if (Layout == ModelCardLayout.Overview && !CanSelect) selectBtn.Style = "display:none;";
        selectBtn.Attributes["data-slot"] = "arc-model-card-select";

        return new Div
        {
            Class = Layout == ModelCardLayout.Overview && _overviewWidth.Value < 296
                ? "flex flex-col items-start gap-2" : "flex flex-wrap items-center justify-between gap-2",
            Style = Layout == ModelCardLayout.Overview && _overviewWidth.Value < 296 ? "min-height:69px" : null,
            Children =
            [
                idSurface,
                new Div
                {
                    Class = "inline-flex shrink-0 items-center gap-2",
                    Children = [copyBtn, selectBtn],
                },
            ],
        };
    }

    private Div BuildStatusAnnouncer()
    {
        var el = new Div
        {
            Ref = _statusRef,
            Class = "sr-only",
        };
        el.Attributes["data-slot"] = "arc-model-card-status";
        el.Attributes["aria-live"] = "polite";
        return el;
    }

    private static Div BuildSpecTile(string label, Node valueNode, Node? extra = null)
    {
        var children = new NodeList
        {
            new UIText(label) { Class = "text-[12px] text-muted" },
            valueNode,
        };
        if (extra is not null)
        {
            children.Add(extra);
        }
        return new Div
        {
            Class = "flex flex-col gap-0.5 rounded-[12px] border border-border-subtle px-3 py-2.5",
            Children = children,
        };
    }

    // ------------------------------------------------------------------ Interactions (0 DOM rebuilds)

    private void SwitchView(ModelCardView next)
    {
        if (_isLoading || !string.IsNullOrEmpty(_errorText))
        {
            return;
        }
        if (next == ModelCardView.Compare && CurrentRival is null)
        {
            return;
        }
        if (_view == next)
        {
            return;
        }
        _view = next;
        RefreshAll(animate: true);
        AnnounceViewOrBenchmark(isView: true);
        OnViewChanged?.Invoke(next);
    }

    private void SelectBenchmarkSlot(int slot)
    {
        if (slot < 0 || slot >= MaxBenchTabs) return;
        string id = _benchTabIds[slot];
        if (string.IsNullOrEmpty(id) || string.Equals(id, CurrentBenchmark?.Id, StringComparison.Ordinal))
        {
            return;
        }
        _benchmark = id;
        RefreshAll(animate: true);
        AnnounceViewOrBenchmark(isView: false);
        OnBenchmarkChanged?.Invoke(id);
    }

    private void SelectRivalSlot(int slot)
    {
        if (slot < 0 || slot >= MaxRivalTabs) return;
        string id = _rivalTabIds[slot];
        if (string.IsNullOrEmpty(id) || string.Equals(id, CurrentRival?.Id, StringComparison.Ordinal))
        {
            return;
        }
        _compareWith = id;
        RefreshAll(animate: true);
        AnnounceViewOrBenchmark(isView: true);
        OnCompareWithChanged?.Invoke(id);
    }

    private void UpdateSliderFromPointer(float pointerX)
    {
        var el = _sliderSurfaceRef.Current;
        var box = el is not null ? el.BoundingRect : default;
        if (el is not null && (!box.IsFinite || box.Width <= 1f))
        {
            box = el.GetBoundingClientRect();
        }
        float w = box.Width > 1f ? box.Width : 300f;
        float localX = pointerX - box.Left;
        int idx = _sliderEngine.HitTestStop(localX, w);
        SetVolumeStop(idx);
    }

    internal void SetVolumeStop(int stopIndex)
    {
        int clamped = Math.Clamp(stopIndex, 0, ModelCardFormat.VolumeStops.Length - 1);
        long tokens = ModelCardFormat.VolumeStops[clamped];
        if (_monthlyTokens == tokens)
        {
            return;
        }
        _monthlyTokens = tokens;
        RefreshAll(animate: true);
        OnMonthlyTokensChanged?.Invoke(tokens);
    }

    internal void SetHoverRow(int index)
    {
        if (index < 0 || index >= ModelCardTokens.BenchmarkRows || _benchRowEngines[index].IsEmpty) return;
        if (_hoverRow == index) return;
        _hoverRow = index;
        UpdateBenchmarkEmphasis(animate: true);
        EnsureClockRunningIfNeeded();
    }

    internal void ClearHoverRow(int index)
    {
        if (_hoverRow != index) return;
        _hoverRow = null;
        UpdateBenchmarkEmphasis(animate: true);
        EnsureClockRunningIfNeeded();
    }

    internal void SetFocusRow(int index)
    {
        if (index < 0 || index >= ModelCardTokens.BenchmarkRows || _benchRowEngines[index].IsEmpty) return;
        if (_focusRow == index) return;
        _focusRow = index;
        UpdateBenchmarkEmphasis(animate: true);
        EnsureClockRunningIfNeeded();
    }

    internal void ClearFocusRow(int index)
    {
        if (_focusRow != index) return;
        _focusRow = null;
        UpdateBenchmarkEmphasis(animate: true);
        EnsureClockRunningIfNeeded();
    }

    private void TriggerCopyId()
    {
        var model = ShownModel;
        if (string.IsNullOrEmpty(model.Id))
        {
            return;
        }
        if (Root?.Input.Clipboard is { } clipboard)
        {
            _ = clipboard.SetTextAsync(model.Id);
        }
        _copied = true;
        _copyHoldRemaining = ModelCardTokens.CopyHoldSec;
        _copyGlyphEngine.TriggerCopied(EffectiveMotionLevel);
        InvalidateSurface(_copyGlyphSurfaceRef);
        InvalidateSurface(_copyLabelSurfaceRef);
        _copyBtnRef.Current?.SetAttributeOverride("aria-label", EffectiveLabels.Copied);
        OnIdCopied?.Invoke(model.Id);
        EnsureClockRunningIfNeeded();
    }

    private void TriggerSelectModel()
    {
        if (!HasExplicitModel)
        {
            return;
        }
        _isSelected = !_isSelected;
        ApplyFooterSelectVisuals();
        OnSelect?.Invoke(ShownModel);
    }

    // ------------------------------------------------------------------ Imperative Refresh (0 DOM rebuilds)

    private void RefreshAll(bool animate)
    {
        var model = ShownModel;
        var rivals = ShownRivals;
        var labels = EffectiveLabels;
        var level = EffectiveMotionLevel;
        bool anim = animate && IsMounted && level == ArcMotionLevel.Full;

        if (Layout == ModelCardLayout.Overview)
        {
            _idEngine.Show(model.Id, level, IsMounted, anim);
            InvalidateSurface(_idSurfaceRef);
            Invalidate();
            EnsureClockRunningIfNeeded();
            return;
        }

        // Header
        _markEngine.Configure(model, level, IsMounted, anim);
        _nameEngine.Show(HasExplicitModel ? model.Name : labels.NoModel, level, IsMounted, anim);
        _providerEngine.Show(model.Provider ?? string.Empty, level, IsMounted, anim);
        InvalidateSurface(_markSurfaceRef);
        InvalidateSurface(_nameSurfaceRef);
        InvalidateSurface(_providerSurfaceRef);

        bool canCompare = rivals.Count > 0;
        bool switchEnabled = !_isLoading && string.IsNullOrEmpty(_errorText);
        if (_viewSwitcherRef.Current is { } sw)
        {
            sw.SetStyleOverride("display", canCompare ? "inline-flex" : "none");
            sw.SetStyleOverride("opacity", switchEnabled ? "1" : "0.5");
        }
        ApplyViewButtonStyles();

        // Details
        _summaryEngine.Show(model.Summary ?? string.Empty, level, IsMounted, anim);
        _chipsEngine.Configure(model.Modalities, labels);
        InvalidateSurface(_summarySurfaceRef);
        InvalidateSurface(_chipsSurfaceRef);

        string notListed = labels.NotListed;
        _contextEngine.Show(model.ContextWindow is { } cw ? ModelCardFormat.Tokens(cw) : null, notListed, level, IsMounted, anim);
        long widest = model.ContextWindow ?? 0;
        for (int i = 0; i < rivals.Count; i++)
        {
            if (rivals[i].ContextWindow is { } rcw && rcw > widest) widest = rcw;
        }
        _gaugeEngine.SetFraction(widest > 0 ? (model.ContextWindow ?? 0) / (double)widest : 0.0, level, IsMounted, anim);
        _pagesEngine.Show(
            model.ContextWindow is { } tokens
                ? new ModelCardNumberValue(ModelCardFormat.Pages(tokens), 0, "≈ ", " " + labels.Pages)
                : null,
            string.Empty,
            level,
            IsMounted,
            anim);
        _maxOutputEngine.Show(model.MaxOutput is { } mo ? ModelCardFormat.Tokens(mo) : null, notListed, level, IsMounted, anim);
        _cutoffEngine.Show(ModelCardFormat.Month(model.KnowledgeCutoff, notListed), level, IsMounted, anim);
        InvalidateSurface(_contextSurfaceRef);
        InvalidateSurface(_gaugeSurfaceRef);
        InvalidateSurface(_pagesSurfaceRef);
        InvalidateSurface(_maxOutputSurfaceRef);
        InvalidateSurface(_cutoffSurfaceRef);

        // Pricing
        var pricing = model.Pricing;
        _inputPriceEngine.Show(pricing is null ? null : ModelCardFormat.Price(pricing.Input, _currency), notListed, level, IsMounted, anim);
        _outputPriceEngine.Show(pricing is null ? null : ModelCardFormat.Price(pricing.Output, _currency), notListed, level, IsMounted, anim);
        _cachedPriceEngine.Show(pricing?.CachedInput is { } ci ? ModelCardFormat.Price(ci, _currency) : null, notListed, level, IsMounted, anim);
        bool hasCached = PoolHasCached(model, rivals);
        _cachedPriceCellRef.Current?.SetStyleOverride("display", hasCached ? "flex" : "none");
        _priceGridRef.Current?.SetStyleOverride("grid-template-columns", hasCached ? "repeat(3, minmax(0, 1fr))" : "repeat(2, minmax(0, 1fr))");
        InvalidateSurface(_inputPriceSurfaceRef);
        InvalidateSurface(_outputPriceSurfaceRef);
        InvalidateSurface(_cachedPriceSurfaceRef);

        // Monthly cost estimator
        _sliderEngine.Configure(_monthlyTokens, labels.MonthlyVolume, level, IsMounted, anim);
        double? monthlyCost = ModelCardFormat.MonthlyCost(model, _monthlyTokens, _inputShare);
        _costEngine.Show(monthlyCost is { } mc ? ModelCardFormat.Cost(mc, _currency, labels.PerMonth) : null, notListed, level, IsMounted, anim);
        _mixEngine.Show(labels.InputMix(_inputShare), level, IsMounted, animate: false);
        InvalidateSurface(_sliderSurfaceRef);
        InvalidateSurface(_costSurfaceRef);
        InvalidateSurface(_mixSurfaceRef);

        // Benchmarks
        RefreshBenchmarks(model, rivals, labels, level, anim);

        // Compare
        RefreshCompare(model, rivals, hasCached, labels, level, anim);

        // Error state
        _errorEngine.Show(_errorText ?? string.Empty, level, IsMounted, animate: false);
        InvalidateSurface(_errorMsgSurfaceRef);
        _retryBtnRef.Current?.SetStyleOverride("display", _canRetry ? "inline-flex" : "none");

        // Footer
        _idEngine.Show(model.Id, level, IsMounted, anim);
        InvalidateSurface(_idSurfaceRef);
        if (_copyBtnRef.Current is { } copyBtn)
        {
            bool hasId = model.Id.Length > 0;
            copyBtn.SetStyleOverride("opacity", hasId ? "1" : "0.45");
            copyBtn.SetStyleOverride("pointer-events", hasId ? "auto" : "none");
            copyBtn.SetAttributeOverride("aria-label", _copied ? labels.Copied : labels.CopyId);
        }
        InvalidateSurface(_copyGlyphSurfaceRef);
        InvalidateSurface(_copyLabelSurfaceRef);
        ApplyFooterSelectVisuals();

        // Stacked panels
        ShowPanel(ActivePanel, animate);
        EnsureClockRunningIfNeeded();
    }

    private void RefreshBenchmarks(ModelCardModel model, IReadOnlyList<ModelCardModel> rivals, ModelCardLabels labels, ArcMotionLevel level, bool anim)
    {
        var offered = OfferedBenchmarks;
        var current = CurrentBenchmark;
        _benchSectionRef.Current?.SetStyleOverride("display", current is not null ? "flex" : "none");

        for (int i = 0; i < MaxBenchTabs; i++)
        {
            if (i < offered.Count)
            {
                _benchTabIds[i] = offered[i].Id;
                _benchTabLabels[i] = offered[i].ShortName ?? offered[i].Name;
                if (_benchTabBtnRefs[i].Current is { } btn)
                {
                    bool active = current is not null && string.Equals(offered[i].Id, current.Id, StringComparison.Ordinal);
                    btn.SetStyleOverride("display", "inline-flex");
                    btn.SetStyleOverride("background-color", active ? "var(--arc-surface)" : "transparent");
                    btn.SetAttributeOverride("aria-pressed", active ? "true" : "false");
                }
                InvalidateSurface(_benchTabSurfaceRefs[i]);
            }
            else
            {
                _benchTabIds[i] = string.Empty;
                _benchTabLabels[i] = string.Empty;
                _benchTabBtnRefs[i].Current?.SetStyleOverride("display", "none");
            }
        }

        if (current is null)
        {
            return;
        }

        string caption = current.Name;
        if (!string.IsNullOrWhiteSpace(current.Description))
        {
            caption += ", " + current.Description;
        }
        if (_isSample)
        {
            caption += ". " + labels.SampleScores;
        }
        _captionEngine.Show(caption, level, IsMounted, anim);
        InvalidateSurface(_captionSurfaceRef);

        var field = new List<(ModelCardModel Model, double Score)>(rivals.Count + 1);
        if (model.ScoreOf(current.Id) is { } ownScore)
        {
            field.Add((model, ownScore));
        }
        for (int i = 0; i < rivals.Count; i++)
        {
            if (rivals[i].ScoreOf(current.Id) is { } rs)
            {
                field.Add((rivals[i], rs));
            }
        }
        field.Sort((a, b) => b.Score.CompareTo(a.Score));
        var scores = new double[field.Count];
        for (int i = 0; i < field.Count; i++) scores[i] = field[i].Score;

        for (int i = 0; i < ModelCardTokens.BenchmarkRows; i++)
        {
            var row = _benchRowEngines[i];
            row.IsOwn = i == 0;
            ModelCardModel? entry = i == 0 ? model : (i - 1 < rivals.Count ? rivals[i - 1] : null);
            if (entry is null)
            {
                row.IsEmpty = true;
                row.Readout = string.Empty;
                _readouts[i] = string.Empty;
                _benchRowBtnRefs[i].Current?.SetStyleOverride("pointer-events", "none");
                InvalidateSurface(_benchRowSurfaceRefs[i]);
                continue;
            }
            row.IsEmpty = false;
            double? score = entry.ScoreOf(current.Id);
            row.Name.Show(entry.Name, level, IsMounted, anim);
            row.Score.Show(score is { } sv ? ModelCardFormat.Score(sv, current) : null, labels.None, level, IsMounted, anim);
            row.Bar.SetFraction(score is { } bv && current.Max > 0.0 ? bv / current.Max : 0.0, level, IsMounted, anim);
            string readout = ComputeReadout(entry, score, current, field, scores, labels);
            row.Readout = readout;
            _readouts[i] = readout;
            if (_benchRowBtnRefs[i].Current is { } rowBtn)
            {
                rowBtn.SetStyleOverride("pointer-events", "auto");
                rowBtn.SetAttributeOverride("aria-label", readout);
            }
            InvalidateSurface(_benchRowSurfaceRefs[i]);
        }

        UpdateBenchmarkEmphasis(animate: anim);
    }

    private void UpdateBenchmarkEmphasis(bool animate)
    {
        int? active = ActiveRow;
        var level = EffectiveMotionLevel;
        for (int i = 0; i < ModelCardTokens.BenchmarkRows; i++)
        {
            _benchRowEngines[i].SetEmphasis(active == i, active is not null && active != i, level);
            InvalidateSurface(_benchRowSurfaceRefs[i]);
        }
        string text = active is { } a && a >= 0 && a < _readouts.Length && _readouts[a].Length > 0
            ? _readouts[a]
            : _readouts[0];
        _readoutEngine.Show(text, level, IsMounted, animate);
        InvalidateSurface(_readoutSurfaceRef);
    }

    private void RefreshCompare(ModelCardModel model, IReadOnlyList<ModelCardModel> rivals, bool hasCached, ModelCardLabels labels, ArcMotionLevel level, bool anim)
    {
        var rival = CurrentRival;
        for (int i = 0; i < MaxRivalTabs; i++)
        {
            if (i < rivals.Count)
            {
                _rivalTabIds[i] = rivals[i].Id;
                _rivalTabLabels[i] = "vs " + rivals[i].Name;
                if (_rivalTabBtnRefs[i].Current is { } btn)
                {
                    bool active = rival is not null && string.Equals(rivals[i].Id, rival.Id, StringComparison.Ordinal);
                    btn.SetStyleOverride("display", "inline-flex");
                    btn.SetStyleOverride("background-color", active ? "var(--arc-accent)" : "var(--arc-surface-muted)");
                    btn.SetAttributeOverride("aria-pressed", active ? "true" : "false");
                }
                InvalidateSurface(_rivalTabSurfaceRefs[i]);
            }
            else
            {
                _rivalTabIds[i] = string.Empty;
                _rivalTabLabels[i] = string.Empty;
                _rivalTabBtnRefs[i].Current?.SetStyleOverride("display", "none");
            }
        }

        _compareEngine.Refresh(
            model,
            rival,
            AllBenchmarks,
            hasCached,
            _monthlyTokens,
            _inputShare,
            _currency,
            _isSample,
            _note,
            labels,
            level,
            IsMounted,
            anim);
        InvalidateSurface(_compareTableSurfaceRef);
    }

    private void ShowPanel(ModelCardPanelKind kind, bool animate)
    {
        bool first = !_panelInitialized;
        _panelInitialized = true;
        _shownPanel = kind;
        bool fades = animate && !first && IsMounted && EffectiveMotionLevel == ArcMotionLevel.Full;

        for (int i = 0; i < 4; i++)
        {
            bool active = (ModelCardPanelKind)i == kind;
            double goal = active ? 1.0 : 0.0;
            _panelTargets[i] = goal;
            if (!fades)
            {
                _panelOpacities[i] = goal;
            }
        }
        ApplyPanelStyles();
    }

    private void ApplyPanelStyles()
    {
        ApplyOnePanel(_panelDetailsRef.Current, 0);
        ApplyOnePanel(_panelCompareRef.Current, 1);
        ApplyOnePanel(_panelLoadingRef.Current, 2);
        ApplyOnePanel(_panelErrorRef.Current, 3);
    }

    private void ApplyOnePanel(Element? el, int index)
    {
        if (el is null) return;
        bool isTarget = (ModelCardPanelKind)index == _shownPanel;
        double op = _panelOpacities[index];
        bool visible = isTarget || op > 0.004;
        el.SetStyleOverride("display", visible ? "flex" : "none");
        el.SetStyleOverride("opacity", op.ToString("0.###", CultureInfo.InvariantCulture));
        el.SetStyleOverride("pointer-events", isTarget ? "auto" : "none");
        if (!isTarget && visible)
        {
            el.SetStyleOverride("position", "absolute");
            el.SetStyleOverride("inset", "0");
        }
        else
        {
            el.SetStyleOverride("position", "relative");
            el.SetStyleOverride("inset", "auto");
        }
    }

    private void ApplyViewButtonStyles()
    {
        bool isDetails = _view == ModelCardView.Details;
        if (_detailsBtnRef.Current is { } d)
        {
            d.SetStyleOverride("background-color", isDetails ? "var(--arc-surface)" : "transparent");
            d.SetStyleOverride("color", isDetails ? "var(--arc-foreground)" : "var(--arc-text-muted)");
            d.SetAttributeOverride("aria-pressed", isDetails ? "true" : "false");
        }
        if (_compareBtnRef.Current is { } c)
        {
            c.SetStyleOverride("background-color", !isDetails ? "var(--arc-surface)" : "transparent");
            c.SetStyleOverride("color", !isDetails ? "var(--arc-foreground)" : "var(--arc-text-muted)");
            c.SetAttributeOverride("aria-pressed", !isDetails ? "true" : "false");
        }
    }

    private string CurrentSelectLabel
        => _isSelected ? EffectiveLabels.Selected : (_selectLabel ?? EffectiveLabels.UseModel);

    private void ApplyFooterSelectVisuals()
    {
        if (_selectBtnRef.Current is { } btn)
        {
            btn.SetStyleOverride("display", _canSelect ? "inline-flex" : "none");
            bool enabled = HasExplicitModel;
            btn.SetStyleOverride("opacity", enabled ? "1" : "0.45");
            btn.SetStyleOverride("pointer-events", enabled ? "auto" : "none");
            btn.SetStyleOverride("background-color", _isSelected ? "var(--arc-success)" : "var(--arc-accent)");
            btn.SetAttributeOverride("aria-label", CurrentSelectLabel);
            btn.SetAttributeOverride("aria-pressed", _isSelected ? "true" : "false");
        }
        InvalidateSurface(_selectGlyphSurfaceRef);
        InvalidateSurface(_selectLabelSurfaceRef);
    }

    private void RevealBenchmarkBars()
    {
        var level = EffectiveMotionLevel;
        bool animate = IsMounted && level == ArcMotionLevel.Full;
        for (int i = 0; i < ModelCardTokens.BenchmarkRows; i++)
        {
            _benchRowEngines[i].Bar.Reveal(ModelCardTokens.BarStaggerSec * i, level, IsMounted, animate);
            InvalidateSurface(_benchRowSurfaceRefs[i]);
        }
        EnsureClockRunningIfNeeded();
    }

    // ------------------------------------------------------------------ Single UIClock Frame Loop (0 DOM rebuilds, 0 idle timers)

    private void EnsureClockRunningIfNeeded()
    {
        if (!IsMounted)
        {
            StopClock();
            return;
        }
        if (HasActiveAnimation)
        {
            if (_clockTimer is null && Root?.Clock is { } clock)
            {
                _lastTickTime = clock.Now;
                _hasLastTick = true;
                _clockTimer = clock.Schedule(s_frameInterval, _stepFrameAction);
            }
        }
        else
        {
            StopClock();
        }
    }

    private void StopClock()
    {
        _clockTimer?.Dispose();
        _clockTimer = null;
        _hasLastTick = false;
    }

    private void StepFrame()
    {
        _clockTimer = null;
        if (!IsMounted)
        {
            _hasLastTick = false;
            return;
        }
        if (AiVisibleTimer.WaitIfHidden(_rootRef, _stepFrameAction, out _clockTimer))
        {
            _hasLastTick = false;
            return;
        }
        double dt = 0.016;
        if (Root?.Clock is { } clock)
        {
            var now = clock.Now;
            if (_hasLastTick)
            {
                dt = Math.Clamp((now - _lastTickTime).TotalSeconds, 0.0, 0.1);
            }
            _lastTickTime = now;
            _hasLastTick = true;
        }

        var level = EffectiveMotionLevel;

        // 1. Panel crossfades (100ms out, 160ms in)
        bool panelsChanged = false;
        for (int i = 0; i < 4; i++)
        {
            double diff = _panelTargets[i] - _panelOpacities[i];
            if (Math.Abs(diff) > 0.002)
            {
                if (level != ArcMotionLevel.Full)
                {
                    _panelOpacities[i] = _panelTargets[i];
                }
                else
                {
                    double dur = diff > 0.0 ? ModelCardTokens.PanelFadeInSec : ModelCardTokens.PanelFadeOutSec;
                    double step = dt / dur;
                    _panelOpacities[i] = diff > 0.0
                        ? Math.Min(_panelTargets[i], _panelOpacities[i] + step)
                        : Math.Max(_panelTargets[i], _panelOpacities[i] - step);
                }
                panelsChanged = true;
            }
        }
        if (panelsChanged)
        {
            ApplyPanelStyles();
        }

        // 2. Copy hold countdown & morph glyph
        if (_copyHoldRemaining > 0.0)
        {
            _copyHoldRemaining -= dt;
            if (_copyHoldRemaining <= 0.0)
            {
                _copyHoldRemaining = 0.0;
                _copied = false;
                _copyGlyphEngine.Reset();
                _copyBtnRef.Current?.SetAttributeOverride("aria-label", EffectiveLabels.CopyId);
                InvalidateSurface(_copyLabelSurfaceRef);
                InvalidateSurface(_copyGlyphSurfaceRef);
            }
        }
        if (_copyGlyphEngine.Step(dt, level))
        {
            InvalidateSurface(_copyGlyphSurfaceRef);
        }

        // 3. Header & Details engines
        if (_markEngine.Step(dt, level)) InvalidateSurface(_markSurfaceRef);
        if (_nameEngine.Step(dt, level)) InvalidateSurface(_nameSurfaceRef);
        if (_providerEngine.Step(dt, level)) InvalidateSurface(_providerSurfaceRef);
        if (_summaryEngine.Step(dt, level)) InvalidateSurface(_summarySurfaceRef);
        if (_contextEngine.Step(dt, level)) InvalidateSurface(_contextSurfaceRef);
        if (_gaugeEngine.Step(dt, level)) InvalidateSurface(_gaugeSurfaceRef);
        if (_pagesEngine.Step(dt, level)) InvalidateSurface(_pagesSurfaceRef);
        if (_maxOutputEngine.Step(dt, level)) InvalidateSurface(_maxOutputSurfaceRef);
        if (_cutoffEngine.Step(dt, level)) InvalidateSurface(_cutoffSurfaceRef);
        if (_inputPriceEngine.Step(dt, level)) InvalidateSurface(_inputPriceSurfaceRef);
        if (_outputPriceEngine.Step(dt, level)) InvalidateSurface(_outputPriceSurfaceRef);
        if (_cachedPriceEngine.Step(dt, level)) InvalidateSurface(_cachedPriceSurfaceRef);
        if (_sliderEngine.Step(dt, level)) InvalidateSurface(_sliderSurfaceRef);
        if (_costEngine.Step(dt, level)) InvalidateSurface(_costSurfaceRef);
        if (_captionEngine.Step(dt, level)) InvalidateSurface(_captionSurfaceRef);
        if (_readoutEngine.Step(dt, level)) InvalidateSurface(_readoutSurfaceRef);
        if (_idEngine.Step(dt, level)) InvalidateSurface(_idSurfaceRef);

        for (int i = 0; i < ModelCardTokens.BenchmarkRows; i++)
        {
            if (_benchRowEngines[i].Step(dt, level))
            {
                InvalidateSurface(_benchRowSurfaceRefs[i]);
            }
        }

        // 4. Compare table engine
        if (_compareEngine.Step(dt, level))
        {
            InvalidateSurface(_compareTableSurfaceRef);
        }

        // 5. Loading skeleton pulse
        if (_skeletonEngine.Step(dt, _isLoading, level))
        {
            InvalidateSurface(_skeletonSurfaceRef);
        }

        // Re-schedule next frame ONLY while animating (0 idle timers when settled!)
        if (HasActiveAnimation && Root?.Clock is { } nextClock)
        {
            _clockTimer = nextClock.Schedule(s_frameInterval, _stepFrameAction);
        }
        else
        {
            _hasLastTick = false;
        }
    }

    private void SnapAllAnimations()
    {
        for (int i = 0; i < 4; i++)
        {
            _panelOpacities[i] = _panelTargets[i];
        }
        ApplyPanelStyles();
        _markEngine.Snap();
        _nameEngine.Snap();
        _providerEngine.Snap();
        _summaryEngine.Snap();
        _contextEngine.Snap();
        _gaugeEngine.Snap();
        _pagesEngine.Snap();
        _maxOutputEngine.Snap();
        _cutoffEngine.Snap();
        _inputPriceEngine.Snap();
        _outputPriceEngine.Snap();
        _cachedPriceEngine.Snap();
        _sliderEngine.Snap();
        _costEngine.Snap();
        _captionEngine.Snap();
        _readoutEngine.Snap();
        _compareEngine.Snap();
        _idEngine.Snap();
        _skeletonEngine.Reset();
        for (int i = 0; i < ModelCardTokens.BenchmarkRows; i++)
        {
            _benchRowEngines[i].Snap();
        }
        if (!HasActiveAnimation)
        {
            StopClock();
        }
    }

    private void OnThemeUpdated()
    {
        if (!IsMounted) return;
        _icons.Clear();
        if (EffectiveMotionLevel != ArcMotionLevel.Full)
        {
            SnapAllAnimations();
        }
        RefreshAll(animate: false);
    }

    // ------------------------------------------------------------------ Helpers

    private bool PoolHasCached(ModelCardModel model, IReadOnlyList<ModelCardModel> rivals)
    {
        if (model.Pricing?.CachedInput is not null) return true;
        for (int i = 0; i < rivals.Count; i++)
        {
            if (rivals[i].Pricing?.CachedInput is not null) return true;
        }
        return false;
    }

    private bool IsBenchTabActive(int slot)
        => CurrentBenchmark is { } b && string.Equals(_benchTabIds[slot], b.Id, StringComparison.Ordinal);

    private bool IsRivalTabActive(int slot)
        => CurrentRival is { } r && string.Equals(_rivalTabIds[slot], r.Id, StringComparison.Ordinal);

    private static Size MeasureTabLabel(TextEngine engine, string text)
    {
        if (string.IsNullOrEmpty(text)) return new Size(0f, 16f);
        var para = new ParagraphStyle
        {
            TextStyle = new TextStyle
            {
                FontFamilies = ToolCallTokens.UiFonts,
                FontSize = 11f,
                FontWeight = FontWeight.Medium,
                Color = Color.Black,
                LineHeight = new LineHeight(new PixelLineHeight(16f)),
            },
            MaxLines = 1,
            WhiteSpace = WhiteSpace.NoWrap,
        };
        var layout = engine.CreateLayout(text, para, float.PositiveInfinity);
        return new Size(MathF.Ceiling(layout.Width), 16f);
    }

    private static void PaintTabLabel(DrawingContext dc, TextEngine engine, Size bounds, string text, bool active)
    {
        if (string.IsNullOrEmpty(text)) return;
        var tokens = ArcThemeManager.PeekTokens();
        var para = new ParagraphStyle
        {
            TextStyle = new TextStyle
            {
                FontFamilies = ToolCallTokens.UiFonts,
                FontSize = 11f,
                FontWeight = FontWeight.Medium,
                Color = Color.Black,
                LineHeight = new LineHeight(new PixelLineHeight(16f)),
            },
            MaxLines = 1,
            WhiteSpace = WhiteSpace.NoWrap,
        };
        var layout = engine.CreateLayout(text, para, float.PositiveInfinity);
        Color color = active ? tokens.Foreground : tokens.TextMuted;
        layout.Paint(dc, new Point(0f, MathF.Max(0f, (bounds.Height - layout.Height) * 0.5f)), new Paint(color));
    }

    private Size MeasureFooterLabel(TextEngine engine, string text)
    {
        if (string.IsNullOrEmpty(text)) return new Size(0f, 16f);
        var para = new ParagraphStyle
        {
            TextStyle = new TextStyle
            {
                FontFamilies = ToolCallTokens.UiFonts,
                FontSize = Layout == ModelCardLayout.Overview ? 13f : 12f,
                FontWeight = FontWeight.Medium,
                Color = Color.Black,
                LineHeight = new LineHeight(new PixelLineHeight(16f)),
            },
            MaxLines = 1,
            WhiteSpace = WhiteSpace.NoWrap,
        };
        var layout = engine.CreateLayout(text, para, float.PositiveInfinity);
        return new Size(MathF.Ceiling(layout.Width), 16f);
    }

    private void PaintFooterLabel(DrawingContext dc, TextEngine engine, Size bounds, string text, bool isPrimary)
    {
        if (string.IsNullOrEmpty(text)) return;
        var tokens = ArcThemeManager.PeekTokens();
        var para = new ParagraphStyle
        {
            TextStyle = new TextStyle
            {
                FontFamilies = ToolCallTokens.UiFonts,
                FontSize = Layout == ModelCardLayout.Overview ? 13f : 12f,
                FontWeight = FontWeight.Medium,
                Color = Color.Black,
                LineHeight = new LineHeight(new PixelLineHeight(16f)),
            },
            MaxLines = 1,
            WhiteSpace = WhiteSpace.NoWrap,
        };
        var layout = engine.CreateLayout(text, para, float.PositiveInfinity);
        Color color = isPrimary ? tokens.AccentForeground : Layout == ModelCardLayout.Overview ? tokens.Foreground : tokens.TextSecondary;
        layout.Paint(dc, new Point(0f, MathF.Max(0f, (bounds.Height - layout.Height) * 0.5f)), new Paint(color));
    }

    private static string ComputeReadout(
        ModelCardModel entry,
        double? score,
        ModelCardBenchmark benchmark,
        List<(ModelCardModel Model, double Score)> field,
        double[] scores,
        ModelCardLabels labels)
    {
        if (score is not { } value)
        {
            return labels.NoScore(entry.Name);
        }
        int rank = ModelCardFormat.Rank(value, scores);
        string gap = string.Empty;
        if (rank == 1)
        {
            for (int i = 0; i < field.Count; i++)
            {
                if (!ReferenceEquals(field[i].Model, entry) && field[i].Score <= value)
                {
                    if (value - field[i].Score > 1e-9)
                    {
                        gap = labels.Leads(ModelCardFormat.Points(value - field[i].Score), field[i].Model.Name);
                    }
                    break;
                }
            }
        }
        else if (field.Count > 0)
        {
            var leader = field[0];
            gap = labels.Behind(ModelCardFormat.Points(leader.Score - value), leader.Model.Name);
        }
        return labels.Readout(entry.Name, ModelCardFormat.Score(value, benchmark).Text, labels.Rank(rank, scores.Length), gap);
    }

    private void AnnounceViewOrBenchmark(bool isView)
    {
        if (_isLoading || !string.IsNullOrEmpty(_errorText))
        {
            return;
        }
        if (!isView)
        {
            if (CurrentBenchmark is { } b)
            {
                Announce(EffectiveLabels.ShowingBenchmark(b.Name));
            }
            return;
        }
        if (_view == ModelCardView.Compare && CurrentRival is { } r)
        {
            Announce(EffectiveLabels.Comparing(ShownModel.Name, r.Name));
        }
        else
        {
            Announce(EffectiveLabels.ShowingDetails(ShownModel.Name));
        }
    }

    private void Announce(string message)
    {
        _statusAnnouncement = message;
        _statusRef.Current?.SetAttributeOverride("aria-label", message);
    }

    private static Size SurfaceSize(in DrawingSurfacePaintContext ctx)
        => new(ctx.ContentBox.Width, ctx.ContentBox.Height);

    private static void InvalidateSurface(Ref<Element> surfaceRef)
    {
        if (surfaceRef.Current is DrawingSurfaceElement surface)
        {
            surface.InvalidatePaint();
        }
    }
}
