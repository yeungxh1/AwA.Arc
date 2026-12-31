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
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// Split Design-to-Code generator (1:1 fidelity rebuild of official <c>TKCode.Arc.DesignToCode</c>) built on retained
/// <see cref="DrawingSurface"/> layers driven by a single <see cref="UIClock"/> loop with 0 per-frame DOM rebuilds and
/// 0 idle timers:
/// <list type="bullet">
///   <item>Design pane: theme-aware 240 × 300 Pricing Card sketch or dropped bitmap fitted with aspect ratio preserved, 1 px Accent scan line + 28 px trailing band, detected region callout boxes + positioned tags with 160 ms fade-in, drop zone with file validation, drag cover, Remove, Choose file, and Use sample.</item>
///   <item>Output pane: file header with model mark &amp; name, Code / Preview segmented toggle, optional framework target tabs (React / Tailwind, AwAUI C#, HTML / CSS), morphing Copy → Check button (1.9 s hold), retained syntax-highlighted streaming code view (OKLCH Light/Dark palette, cached per-line <c>TextLayout</c>s, hanging indent, line-number gutter, region row tinting, 140 ms per-chunk fades, bidirectional hover/click region linking), and crossfading live interactive Preview.</item>
///   <item>Footer: retained crossfading status bar, Import design file action, and Quick-spring Generate / Stop / Regenerate / Try again action.</item>
///   <item>Responsive <c>640 / 520 / 440 px</c> breakpoints, <c>Full / Reduced / Off</c> motion compliance, and 100% backward compatibility with existing AwA.Arc properties, callbacks, and <c>data-slot</c> attributes.</item>
/// </list>
/// </summary>
public sealed partial class DesignToCode : Component
{
    private static readonly TimeSpan s_frameInterval = TimeSpan.FromMilliseconds(16);

    private enum AutoStage : byte
    {
        Idle,
        Running,
        HoldCode,
        HoldPreview,
        Finished,
    }

    // ---- Element Refs (zero-DOM-rebuild imperative updates) ----
    private readonly Ref<Element> _rootRef = new();
    private readonly Ref<Element> _measureProbeRef = new();
    private readonly Ref<Element> _splitRef = new();
    private readonly Ref<Element> _designPaneRef = new();
    private readonly Ref<Element> _outputPaneRef = new();
    private readonly Ref<Element> _sourceNameRef = new();
    private readonly Ref<Element> _sourceKindPillRef = new();
    private readonly Ref<Element> _sourceKindTextRef = new();
    private readonly Ref<Element> _removeBtnRef = new();
    private readonly Ref<Element> _canvasWrapRef = new();
    private readonly Ref<Element> _canvasSurfaceRef = new();
    private readonly Ref<Element> _dropZoneRef = new();
    private readonly Ref<Element> _dropErrorRef = new();
    private readonly Ref<Element> _dragCoverRef = new();
    private readonly Ref<Element> _modelNameRef = new();
    private readonly AiTabStop _codeTabRef = new();
    private readonly AiTabStop _previewTabRef = new();
    private readonly AiTabStop _copyBtnRef = new();
    private readonly Ref<Element> _copySurfaceRef = new();
    private readonly Ref<Element> _codeLayerRef = new();
    private readonly Ref<Element> _codeSurfaceRef = new();
    private readonly Ref<Element> _previewLayerRef = new();
    private readonly Ref<Element> _previewReadyHostRef = new();
    private readonly Ref<Element> _previewNoteHostRef = new();
    private readonly Ref<Element> _statusSurfaceRef = new();
    private readonly AiTabStop _importBtnRef = new();
    private readonly Ref<Element> _importLabelRef = new();
    private readonly AiTabStop _mainBtnRef = new();
    private readonly Ref<Element> _mainLabelSurfaceRef = new();
    private readonly Ref<Element> _announcerRef = new();

    // ---- Retained Rendering Engines ----
    private readonly DesignToCodeIconCache _icons = new();
    private readonly DesignToCodeCanvasEngine _canvasEngine = new();
    private readonly DesignToCodeCodeEngine _codeEngine = new();
    private readonly DesignToCodeStatusEngine _statusEngine = new();
    private readonly DesignToCodeCopyEngine _copyEngine = new();
    private readonly DesignToCodeMainLabelEngine _mainLabelEngine = new();

    // ---- Cached Delegates (zero per-frame delegate allocation) ----
    private readonly Action _stepFrameAction;
    private readonly Action<ArcThemeState> _onThemeChanged;
    private readonly Action<DrawingSurfacePaintContext> _paintMeasureProbe;
    private readonly Action<DrawingSurfacePaintContext> _paintCanvas;
    private readonly Action<DrawingSurfacePaintContext> _paintCode;
    private readonly Action<DrawingSurfacePaintContext> _paintStatus;
    private readonly Action<DrawingSurfacePaintContext> _paintCopy;
    private readonly Func<DrawingSurfaceMeasureContext, Size> _measureMainLabel;
    private readonly Action<DrawingSurfacePaintContext> _paintMainLabel;

    // ---- Run & Simulation State ----
    private readonly List<DesignToCodeRegion> _detectedRegions = new();
    private readonly StringBuilder _received = new();
    private readonly List<(int Start, string? Region)> _marks = new();
    private readonly DesignToCodeWordPacer _pacer = new();
    private CancellationTokenSource? _runCts;
    private CancellationTokenSource? _importCts;
    private int _runId;
    private double _now;
    private double _runStart;
    private bool _simulated;
    private bool _partMode;
    private bool _fullMotion;
    private bool _generatorDone;
    private int _shown;
    private double _partClock;
    private double _simulationFed;
    private int _doneLines;
    private TimeSpan _doneElapsed;
    private DesignToCodeSource? _runSource;
    private DesignToCodeSimulation? _runSimulation;
    private IReadOnlyList<DesignToCodeSimulationPart>? _runParts;
    private string _runFullCode = string.Empty;
    private AutoStage _autoStage;
    private double _autoClock;
    private bool _autoStopped;
    private bool _previewActed;

    // ---- Layer Crossfade State ----
    private double _codeLayerOpacity = 1.0;
    private double _codeLayerTarget = 1.0;
    private double _codeLayerDuration = DesignToCodeToken.LayerInSeconds;
    private double _previewLayerOpacity = 0.0;
    private double _previewLayerTarget = 0.0;
    private double _previewLayerDuration = DesignToCodeToken.LayerOutSeconds;
    private bool _layersAnimating;

    // ---- Interactive / UI State ----
    private DesignToCodePhase _phase = DesignToCodePhase.Ready;
    private DesignToCodeView _view = DesignToCodeView.Code;
    private string _code = string.Empty;
    private string? _errorMessage;
    private bool _sourceCleared;
    private bool _dragging;
    private bool _copyHovered;
    private string? _canvasHover;
    private string? _codeHover;
    private string? _focusRegion;
    private bool _isStacked;
    private bool _isCompact;
    private bool _isNarrow;
    private float _cardWidth = 820f;
    private bool _themeSubscribed;
    private bool _initialized;
    private bool _readyFired;
    private int _buildCount;
    private string? _lastAnnouncement;
    private string? _lastCopiedCode;
    private DesignToCodePricingPreview? _pricingPreview;
    private Node? _customPreviewNode;
    private string? _customPreviewKey;

    // ---- Single UIClock Loop ----
    private IDisposable? _frameTimer;
    private TimeSpan _lastClock;
    private bool _hasClock;

    // ---- Property Backing Fields ----
    private DesignToCodeSource? _source;
    private bool _sourceExplicit;
    private DesignToCodeSimulation? _simulation;
    private bool _simulationExplicit;
    private DesignToCodeSimulation? _defaultSimulation;
    private Func<DesignToCodeSource, DesignToCodeContext, Task>? _generator;
    private Func<CancellationToken, Task<DesignToCodeSource?>>? _designFileImporter;
    private Func<string, DesignToCodeSource, Node?>? _previewFactory;
    private DesignToCodeLabels? _labels;
    private DesignToCodeModel? _model;
    private string _sourceName = "pricing-card.png";
    private bool _sourceNameExplicit;
    private string _fileName = "PricingCard.tsx";
    private bool _fileNameExplicit;
    private string _modelName = "Claude Sonnet · Vision";
    private bool _modelNameExplicit;
    private string _language = "tsx";
    private bool _languageExplicit;
    private bool _autoPlay = true;
    private bool _autoPlayExplicit;
    private string _acceptedFileTypes = "image/png,image/jpeg,image/webp";
    private long _maxFileSize = 10L * 1024 * 1024;
    private IReadOnlyList<DesignToCodeRegion>? _regionsProp;
    private IReadOnlyList<string>? _codeLinesProp;
    private IReadOnlyList<DesignToCodeTarget>? _targetsProp;
    private string? _selectedTargetId;
    private bool _showTargetTabs;
    private ArcMotionLevel? _motionLevelOverride;

    public DesignToCode()
    {
        _stepFrameAction = StepFrame;
        _onThemeChanged = HandleThemeChanged;
        _paintMeasureProbe = static _ => { };
        _paintCanvas = PaintCanvasSurface;
        _paintCode = PaintCodeSurface;
        _paintStatus = PaintStatusSurface;
        _paintCopy = PaintCopySurface;
        _measureMainLabel = ctx => _mainLabelEngine.Measure(ctx.TextEngine, ArcThemeManager.PeekTokens(), EffectiveMotionLevel);
        _paintMainLabel = PaintMainLabelSurface;
    }

    protected override bool PropsEqual(Component other) => other is DesignToCode o
        && _sourceExplicit == o._sourceExplicit
        && ReferenceEquals(_source, o._source)
        && _view == o._view
        && _sourceNameExplicit == o._sourceNameExplicit
        && string.Equals(_sourceName, o._sourceName, StringComparison.Ordinal)
        && _fileNameExplicit == o._fileNameExplicit
        && string.Equals(_fileName, o._fileName, StringComparison.Ordinal)
        && _languageExplicit == o._languageExplicit
        && string.Equals(_language, o._language, StringComparison.Ordinal)
        && _modelNameExplicit == o._modelNameExplicit
        && string.Equals(_modelName, o._modelName, StringComparison.Ordinal)
        && Equals(_model, o._model)
        && _autoPlayExplicit == o._autoPlayExplicit
        && _autoPlay == o._autoPlay
        && string.Equals(_acceptedFileTypes, o._acceptedFileTypes, StringComparison.Ordinal)
        && _maxFileSize == o._maxFileSize
        && _generator == o._generator
        && _designFileImporter == o._designFileImporter
        && _previewFactory == o._previewFactory
        && _simulationExplicit == o._simulationExplicit
        && ReferenceEquals(_simulation, o._simulation)
        && ReferenceEquals(_labels, o._labels)
        && ReferenceEquals(_regionsProp, o._regionsProp)
        && ReferenceEquals(_codeLinesProp, o._codeLinesProp)
        && ReferenceEquals(_targetsProp, o._targetsProp)
        && string.Equals(_selectedTargetId, o._selectedTargetId, StringComparison.Ordinal)
        && _showTargetTabs == o._showTargetTabs
        && _motionLevelOverride == o._motionLevelOverride
        && OnPhaseChanged == o.OnPhaseChanged
        && OnCompleted == o.OnCompleted
        && OnCompletedArgs == o.OnCompletedArgs
        && OnViewChanged == o.OnViewChanged
        && OnChooseFileRequested == o.OnChooseFileRequested
        && OnCopied == o.OnCopied
        && OnTargetChanged == o.OnTargetChanged
        && OnReady == o.OnReady
        && string.Equals(Class, o.Class, StringComparison.Ordinal)
        && EqualityComparer<AttributeDictionary?>.Default.Equals(Rest, o.Rest);

    protected override void AdoptProps(Component other)
    {
        var o = (DesignToCode)other;
        if (o._sourceExplicit) Source = o._source;
        else if (_sourceExplicit) { _sourceExplicit = false; _source = null; if (IsMounted) { ResetRun(announce: false); Invalidate(); UpdateClock(); } }
        if (_view != o._view) View = o._view;
        if (o._sourceNameExplicit) SourceName = o._sourceName;
        if (o._fileNameExplicit) FileName = o._fileName;
        if (o._languageExplicit) Language = o._language;
        if (o._modelNameExplicit) ModelName = o._modelName;
        Model = o._model;
        if (o._autoPlayExplicit) AutoPlay = o._autoPlay;
        AcceptedFileTypes = o._acceptedFileTypes;
        MaxFileSize = o._maxFileSize;
        Generator = o._generator;
        DesignFileImporter = o._designFileImporter;
        PreviewFactory = o._previewFactory;
        if (o._simulationExplicit) Simulation = o._simulation;
        else if (_simulationExplicit) { _simulationExplicit = false; _simulation = null; if (IsMounted) { ResetRun(announce: false); Invalidate(); UpdateClock(); } }
        if (!ReferenceEquals(_labels, o._labels)) Labels = o._labels!;
        Regions = o._regionsProp;
        CodeLines = o._codeLinesProp;
        Targets = o._targetsProp;
        SelectedTargetId = o._selectedTargetId;
        ShowTargetTabs = o._showTargetTabs;
        MotionLevelOverride = o._motionLevelOverride;
        OnPhaseChanged = o.OnPhaseChanged;
        OnCompleted = o.OnCompleted;
        OnCompletedArgs = o.OnCompletedArgs;
        OnViewChanged = o.OnViewChanged;
        OnChooseFileRequested = o.OnChooseFileRequested;
        OnCopied = o.OnCopied;
        OnTargetChanged = o.OnTargetChanged;
        OnReady = o.OnReady;
        Class = o.Class;
        Rest = o.Rest;
    }

    // ------------------------------------------------------------------ Public API (100% backward compatible + 1:1 TKCode.Arc)

    /// <summary>The design source shown. Set explicitly to <c>null</c> to open on the drop zone.</summary>
    public DesignToCodeSource? Source
    {
        get => _source;
        set
        {
            bool wasExplicit = _sourceExplicit;
            var old = _source;
            _sourceExplicit = true;
            if (wasExplicit && ReferenceEquals(old, value)) return;
            _source = value;
            if (value is not null)
            {
                _sourceCleared = false;
                _errorMessage = null;
            }
            if (IsMounted)
            {
                if (old is not null || value is not null)
                {
                    StopAutoPlay();
                }
                ResetRun(announce: false);
                Invalidate();
                UpdateClock();
            }
        }
    }

    /// <summary>The active output view (<see cref="DesignToCodeView.Code"/> or <see cref="DesignToCodeView.Preview"/>).</summary>
    public DesignToCodeView View
    {
        get => _view;
        set
        {
            if (_view == value) return;
            SetViewCore(value, animate: IsMounted);
        }
    }

    /// <summary>Legacy/convenience design display name (overrides sample source name when set explicitly).</summary>
    public string SourceName
    {
        get => _sourceNameExplicit ? _sourceName : (EffectiveSource?.Name ?? _sourceName);
        set
        {
            _sourceNameExplicit = true;
            _sourceName = value ?? string.Empty;
            if (IsMounted)
            {
                SyncAllImperative(animate: false);
            }
        }
    }

    /// <summary>The generated file name shown in the code header, status line, and copy button label.</summary>
    public string FileName
    {
        get => _fileNameExplicit ? _fileName : EffectiveFileName;
        set
        {
            _fileNameExplicit = true;
            _fileName = value ?? string.Empty;
            if (IsMounted)
            {
                RefreshStatus(animate: false);
                SyncCodePlaceholder(animate: false);
                Invalidate();
            }
        }
    }

    /// <summary>Syntax highlighting language (e.g. <c>tsx</c>, <c>cs</c>, <c>html</c>, <c>vue</c>).</summary>
    public string Language
    {
        get => _languageExplicit ? _language : EffectiveLanguage;
        set
        {
            _languageExplicit = true;
            _language = value ?? "tsx";
            _codeEngine.Language = EffectiveLanguage;
            if (IsMounted)
            {
                InvalidateCodeSurface();
            }
        }
    }

    /// <summary>Legacy/convenience model display name.</summary>
    public string ModelName
    {
        get => _modelNameExplicit ? _modelName : (EffectiveModel?.Name ?? string.Empty);
        set
        {
            _modelNameExplicit = true;
            _modelName = value ?? string.Empty;
            if (IsMounted) Invalidate();
        }
    }

    /// <summary>Model credited in the output header (display name, SVG mark, optional tint).</summary>
    public DesignToCodeModel? Model
    {
        get => _model;
        set
        {
            _model = value;
            if (IsMounted) Invalidate();
        }
    }

    /// <summary>
    /// Plays the built-in <see cref="Simulation"/> automatically while mounted (loops under Full motion, plays once under
    /// Reduced/Off, stops on first pointer or key interaction). Defaults to <c>true</c> when no <see cref="Generator"/> is set.
    /// </summary>
    public bool AutoPlay
    {
        get => _autoPlay;
        set
        {
            _autoPlayExplicit = true;
            _autoPlay = value;
            if (IsMounted)
            {
                UpdateClock();
            }
        }
    }

    /// <summary>Accepted image file types (MIME types, <c>image/*</c>, or extensions).</summary>
    public string AcceptedFileTypes
    {
        get => _acceptedFileTypes;
        set
        {
            _acceptedFileTypes = value ?? string.Empty;
            if (IsMounted) Invalidate();
        }
    }

    /// <summary>Maximum accepted file size in bytes (10 MB by default).</summary>
    public long MaxFileSize
    {
        get => _maxFileSize;
        set
        {
            _maxFileSize = value;
            if (IsMounted) Invalidate();
        }
    }

    /// <summary>Custom async code generator delegate. When set, wins over <see cref="Simulation"/>.</summary>
    public Func<DesignToCodeSource, DesignToCodeContext, Task>? Generator
    {
        get => _generator;
        set
        {
            if (ReferenceEquals(_generator, value)) return;
            _generator = value;
            if (IsMounted)
            {
                if (_phase is DesignToCodePhase.Empty or DesignToCodePhase.Ready)
                {
                    ResetRun(announce: false);
                }
                Invalidate();
                UpdateClock();
            }
        }
    }

    /// <summary>Custom async design-file importer for the footer Import button.</summary>
    public Func<CancellationToken, Task<DesignToCodeSource?>>? DesignFileImporter
    {
        get => _designFileImporter;
        set => _designFileImporter = value;
    }

    /// <summary>Custom live preview renderer invoked when the Preview tab opens after a finished run.</summary>
    public Func<string, DesignToCodeSource, Node?>? PreviewFactory
    {
        get => _previewFactory;
        set
        {
            _previewFactory = value;
            _customPreviewKey = null;
            _customPreviewNode = null;
            if (IsMounted)
            {
                RefreshPreview();
            }
        }
    }

    /// <summary>Simulation played when no <see cref="Generator"/> is wired. Set explicitly to <c>null</c> for an empty drop-zone card.</summary>
    public DesignToCodeSimulation? Simulation
    {
        get => _simulationExplicit ? _simulation : (_defaultSimulation ??= DesignToCodeSimulation.CreateDefault());
        set
        {
            _simulationExplicit = true;
            _simulation = value;
            if (IsMounted)
            {
                if ((_simulated && IsRunning) || _source is null)
                {
                    ResetRun(announce: false);
                }
                Invalidate();
                UpdateClock();
            }
        }
    }

    /// <summary>All localizable labels, status formatters, and screen-reader announcements.</summary>
    [System.Diagnostics.CodeAnalysis.AllowNull]
    public DesignToCodeLabels Labels
    {
        get => _labels ?? DesignToCodeLabels.FromLocalization(ArcLocalization.ResolveManager(this));
        set
        {
            if (ReferenceEquals(_labels, value)) return;
            _labels = value;
            if (IsMounted)
            {
                RefreshStatus(animate: false);
                SyncMainAction(animate: false);
                SyncCodePlaceholder(animate: false);
                Invalidate();
            }
        }
    }

    private DesignToCodeLabels EffectiveLabels =>
        _labels ?? DesignToCodeLabels.ResolveCached(ArcLocalization.ResolveManager(this));

    /// <summary>Legacy/convenience custom regions list used during built-in simulation runs.</summary>
    public IReadOnlyList<DesignToCodeRegion>? Regions
    {
        get => _regionsProp;
        set => _regionsProp = value;
    }

    /// <summary>Legacy/convenience custom code lines list used during built-in simulation runs.</summary>
    public IReadOnlyList<string>? CodeLines
    {
        get => _codeLinesProp;
        set => _codeLinesProp = value;
    }

    /// <summary>Optional output framework target tabs (defaults to simulation targets when <see cref="ShowTargetTabs"/> is true).</summary>
    public IReadOnlyList<DesignToCodeTarget>? Targets
    {
        get => _targetsProp;
        set
        {
            _targetsProp = value;
            if (IsMounted) Invalidate();
        }
    }

    /// <summary>Selected target id (e.g. <c>"tsx"</c>, <c>"awaui"</c>, <c>"html"</c>).</summary>
    public string? SelectedTargetId
    {
        get => _selectedTargetId;
        set
        {
            if (string.Equals(_selectedTargetId, value, StringComparison.Ordinal)) return;
            SelectTarget(value ?? string.Empty);
        }
    }

    /// <summary>Shows the framework/target tab switcher bar in the output pane.</summary>
    public bool ShowTargetTabs
    {
        get => _showTargetTabs;
        set
        {
            if (_showTargetTabs == value) return;
            _showTargetTabs = value;
            if (IsMounted) Invalidate();
        }
    }

    /// <summary>Optional per-instance motion level override (defaults to <see cref="ArcThemeManager.MotionLevel"/>).</summary>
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
                    _codeEngine.SettleFades();
                }
                UpdateClock();
            }
        }
    }

    // ---- Callbacks ----
    public Action<DesignToCodePhase>? OnPhaseChanged { get; set; }
    public Action<string>? OnCompleted { get; set; }
    public Action<DesignToCodeCompletedEventArgs>? OnCompletedArgs { get; set; }
    public Action<DesignToCodeView>? OnViewChanged { get; set; }
    public Func<bool>? OnChooseFileRequested { get; set; }
    public Action<string>? OnCopied { get; set; }
    public Action<DesignToCodeTarget>? OnTargetChanged { get; set; }
    public Action<DesignToCode>? OnReady { get; set; }

    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    // ---- Read-only Runtime Properties ----
    public DesignToCodePhase Phase => _phase;
    public string Code => _code;
    public string? ErrorMessage => _errorMessage;
    public IReadOnlyList<DesignToCodeRegion> DetectedRegions => _detectedRegions;

    // ---- Internal Inspection / Test Hooks ----
    internal int BuildCount => _buildCount;
    internal bool IsClockActive => _frameTimer is not null;
    internal bool UsesManualTime { get; set; }
    internal bool IsRunning => _phase is DesignToCodePhase.Analyzing or DesignToCodePhase.Writing;
    internal bool IsSimulated => _simulated;
    internal bool IsAutoPlayStopped => _autoStopped;
    internal bool IsDragging => _dragging;
    internal bool IsStackedLayout => _isStacked;
    internal bool IsCompactLayout => _isCompact;
    internal bool IsNarrowLayout => _isNarrow;
    internal string? HighlightedRegion => _canvasHover ?? _codeHover ?? _focusRegion;
    internal string? LastAnnouncement => _lastAnnouncement;
    internal string? LastCopiedCode => _lastCopiedCode;
    internal DesignToCodeStatusParts StatusParts => _statusEngine.Current;
    internal DesignToCodeCanvasEngine CanvasEngine => _canvasEngine;
    internal DesignToCodeCodeEngine CodeEngine => _codeEngine;
    internal DesignToCodeStatusEngine StatusEngine => _statusEngine;
    internal DesignToCodeCopyEngine CopyEngine => _copyEngine;
    internal DesignToCodeMainLabelEngine MainLabelEngine => _mainLabelEngine;
    internal DesignToCodePricingPreview? PricingPreview => _pricingPreview;
    internal Node? CustomPreviewContent => _customPreviewNode;
    internal bool HasPreviewReady => _phase == DesignToCodePhase.Done && EffectiveSource is not null && (_previewFactory is not null || (_simulated && _runSimulation is not null));
    internal double CodeLayerOpacity => _codeLayerOpacity;
    internal double PreviewLayerOpacity => _previewLayerOpacity;

    internal ArcMotionLevel EffectiveMotionLevel => _motionLevelOverride ?? ArcThemeManager.MotionLevel;

    internal bool CanSimulate => _generator is null && EffectiveSimulation is not null;

    private DesignToCodeSimulation? EffectiveSimulation =>
        _simulationExplicit ? _simulation : (_defaultSimulation ??= DesignToCodeSimulation.CreateDefault());

    internal DesignToCodeSource? EffectiveSource
    {
        get
        {
            if (_source is not null) return _source;
            if (_sourceCleared || _sourceExplicit || _generator is not null) return null;
            var sample = EffectiveSimulation?.Source;
            if (sample is null) return null;
            if (_sourceNameExplicit && !string.Equals(sample.Name, _sourceName, StringComparison.Ordinal))
            {
                return new DesignToCodeSource(_sourceName, sample.Image, sample.Kind)
                {
                    Sketch = sample.Sketch,
                    SketchSize = sample.SketchSize,
                    Size = sample.Size,
                };
            }
            return sample;
        }
    }

    internal IReadOnlyList<DesignToCodeTarget> EffectiveTargets
        => _targetsProp ?? EffectiveSimulation?.Targets ?? [];

    internal DesignToCodeTarget? ActiveTarget
    {
        get
        {
            var targets = EffectiveTargets;
            if (targets.Count == 0) return null;
            if (!string.IsNullOrEmpty(_selectedTargetId))
            {
                for (int i = 0; i < targets.Count; i++)
                {
                    if (string.Equals(targets[i].Id, _selectedTargetId, StringComparison.OrdinalIgnoreCase))
                    {
                        return targets[i];
                    }
                }
            }
            return targets[0];
        }
    }

    internal string EffectiveFileName
    {
        get
        {
            if (_fileNameExplicit && _fileName.Length > 0) return _fileName;
            if (ActiveTarget is { FileName.Length: > 0 } target && CanSimulate) return target.FileName;
            if (CanSimulate && EffectiveSimulation?.FileName is { Length: > 0 } simFile) return simFile;
            return _fileNameExplicit ? _fileName : string.Empty;
        }
    }

    internal string EffectiveLanguage
    {
        get
        {
            if (_languageExplicit && _language.Length > 0) return _language;
            if (ActiveTarget is { Language.Length: > 0 } target && CanSimulate) return target.Language;
            if (CanSimulate && EffectiveSimulation?.Language is { Length: > 0 } simLang) return simLang;
            return DesignToCodeHighlighter.NormalizeLanguage(null, EffectiveFileName);
        }
    }

    internal DesignToCodeModel? EffectiveModel
    {
        get
        {
            if (_model is not null) return _model;
            if (_modelNameExplicit) return string.IsNullOrEmpty(_modelName) ? null : new DesignToCodeModel(_modelName, ArcIcons.Sparkles);
            return CanSimulate ? EffectiveSimulation?.Model : null;
        }
    }

    internal bool EffectiveAutoPlay => _autoPlayExplicit ? _autoPlay : (_generator is null && CanSimulate);

    // ------------------------------------------------------------------ Public Commands

    /// <summary>Starts a conversion run on the current design (replacing any active run).</summary>
    public void Generate()
    {
        var source = EffectiveSource;
        if (source is null || (_generator is null && EffectiveSimulation is null))
        {
            return;
        }

        CancelRun();
        ClearRunState();
        _runId++;
        int run = _runId;
        _runCts = new CancellationTokenSource();
        _runSource = source;
        _runStart = _now;
        _simulated = _generator is null;
        _runSimulation = _simulated ? EffectiveSimulation : null;
        _runParts = _simulated ? BuildSimulationParts() : null;
        _runFullCode = _simulated && _runParts is not null ? JoinParts(_runParts) : string.Empty;

        var motion = EffectiveMotionLevel;
        _fullMotion = motion == ArcMotionLevel.Full;
        _partMode = !_fullMotion;
        _errorMessage = null;
        _codeEngine.Language = EffectiveLanguage;
        _codeEngine.ResetScroll(follow: true);

        if (_pricingPreview is not null)
        {
            _pricingPreview.IsYearly = false;
        }

        SetPhase(DesignToCodePhase.Analyzing);
        if (_view != DesignToCodeView.Code)
        {
            SetViewCore(DesignToCodeView.Code, animate: IsMounted);
        }

        Announce(_simulated ? EffectiveLabels.AnnounceAnalyzing + " " + EffectiveLabels.SimulationNote : EffectiveLabels.AnnounceAnalyzing);

        if (_simulated)
        {
            var regions = ResolveSimulationRegions();
            for (int i = 0; i < regions.Count; i++)
            {
                if (regions[i] is { } rg)
                {
                    AcceptRegion(run, rg);
                }
            }
        }
        else if (_generator is { } gen)
        {
            _ = RunGeneratorAsync(gen, source, run, _runCts.Token);
        }

        UpdateScan();
        SyncAllImperative(animate: true);
        UpdateClock();
    }

    /// <summary>Stops an active Analyzing or Writing run and preserves partial generated code.</summary>
    public void Stop()
    {
        if (!IsRunning) return;
        CancelRun();
        if (_canvasEngine.RevealAll(animate: false)) RefreshTagButtons();
        EndWritingVisuals();
        SetPhase(DesignToCodePhase.Stopped);
        Announce(EffectiveLabels.AnnounceStopped);
        SyncAllImperative(animate: true);
        UpdateClock();
    }

    /// <summary>Restores the simulation's sample design.</summary>
    public void UseSample()
    {
        if (EffectiveSimulation?.Source is not { } sample) return;
        StopAutoPlay();
        _sourceCleared = false;
        _sourceExplicit = true;
        _source = sample;
        _errorMessage = null;
        ResetRun(announce: true);
        if (IsMounted) Invalidate();
        UpdateClock();
    }

    /// <summary>Removes the current design and returns to the drop zone.</summary>
    public void RemoveDesign()
    {
        StopAutoPlay();
        _sourceCleared = true;
        _sourceExplicit = true;
        _source = null;
        _errorMessage = null;
        ResetRun(announce: false);
        if (IsMounted) Invalidate();
        UpdateClock();
    }

    /// <summary>Validates and loads a design file (returns false and sets <see cref="ErrorMessage"/> if rejected).</summary>
    public bool LoadFile(string name, Bitmap? image, long? size = null)
    {
        ArgumentException.ThrowIfNullOrEmpty(name);
        StopAutoPlay();
        string? err = CheckFile(name, size);
        if (err is not null)
        {
            Reject(err);
            return false;
        }
        _sourceCleared = false;
        _sourceExplicit = true;
        _source = new DesignToCodeSource(name, image, DesignToCodeSourceKind.File) { Size = size };
        _errorMessage = null;
        ResetRun(announce: true);
        if (IsMounted) Invalidate();
        UpdateClock();
        return true;
    }

    /// <summary>Runs the configured <see cref="DesignFileImporter"/> or simulates importing a design frame.</summary>
    public async Task ImportDesignFileAsync()
    {
        StopAutoPlay();
        int version = ++_sourceVersion;
        if (IsRunning) Stop();

        if (_designFileImporter is not { } importer)
        {
            if (EffectiveSimulation is { Source: { } sample } sim)
            {
                string name = !string.IsNullOrEmpty(sim.FrameName) ? sim.FrameName! : sample.Name;
                _sourceCleared = false;
                _sourceExplicit = true;
                _source = new DesignToCodeSource(name, sample.Image, DesignToCodeSourceKind.DesignFile)
                {
                    Sketch = sample.Sketch,
                    SketchSize = sample.SketchSize,
                };
                _errorMessage = null;
                ResetRun(announce: false);
                Announce(EffectiveLabels.AnnounceSource(name) + " " + EffectiveLabels.SimulationNote);
                if (IsMounted) Invalidate();
                UpdateClock();
            }
            return;
        }

        _importCts?.Cancel();
        _importCts?.Dispose();
        var cts = new CancellationTokenSource();
        _importCts = cts;
        try
        {
            var imported = await importer(cts.Token);
            if (version != _sourceVersion || cts.IsCancellationRequested || !ReferenceEquals(_importCts, cts)) return;
            if (imported is not null)
            {
                _sourceCleared = false;
                _sourceExplicit = true;
                _source = imported;
                _errorMessage = null;
                ResetRun(announce: false);
                Announce(EffectiveLabels.AnnounceSource(imported.Name));
                if (IsMounted) Invalidate();
                UpdateClock();
            }
        }
        catch (OperationCanceledException) when (cts.IsCancellationRequested)
        {
            // Cancelled by newer import or unmount.
        }
        catch (Exception ex)
        {
            if (version == _sourceVersion) Reject(EffectiveLabels.ImportFailed(ex.Message));
        }
    }

    /// <summary>Copies the currently generated code to the clipboard and triggers the Copy → Check morph.</summary>
    public void CopyCode()
    {
        if (_code.Length == 0) return;
        StopAutoPlay();
        _lastCopiedCode = _code;
        try
        {
            if (Root?.Input.Clipboard is { } clipboard)
            {
                _ = clipboard.SetTextAsync(_code);
            }
        }
        catch
        {
            // Headless environments without system clipboard still confirm copy state.
        }

        _copyEngine.TriggerCopied(EffectiveMotionLevel);
        InvalidateCopySurface();
        Announce(EffectiveLabels.Copy(EffectiveFileName) + ": " + EffectiveLabels.Copied);
        OnCopied?.Invoke(_code);
        UpdateClock();
    }

    /// <summary>Switches the active output framework target (e.g. <c>"tsx"</c>, <c>"awaui"</c>, <c>"html"</c>).</summary>
    public void SelectTarget(string targetId)
    {
        var targets = EffectiveTargets;
        DesignToCodeTarget? found = null;
        for (int i = 0; i < targets.Count; i++)
        {
            if (string.Equals(targets[i].Id, targetId, StringComparison.OrdinalIgnoreCase))
            {
                found = targets[i];
                break;
            }
        }
        if (found is null) return;
        if (string.Equals(_selectedTargetId, found.Id, StringComparison.OrdinalIgnoreCase)) return;

        StopAutoPlay();
        _selectedTargetId = found.Id;
        _codeEngine.Language = EffectiveLanguage;
        OnTargetChanged?.Invoke(found);

        if (_phase == DesignToCodePhase.Done && _simulated && found.Parts is { Count: > 0 } nextParts)
        {
            // Instant swap of syntax-highlighted target code when already Done
            _marks.Clear();
            _received.Clear();
            for (int i = 0; i < nextParts.Count; i++)
            {
                var pt = nextParts[i];
                if (_marks.Count == 0 || _marks[^1].Region != pt.RegionId)
                {
                    _marks.Add((_received.Length, pt.RegionId));
                }
                _received.Append(pt.Text);
            }
            _shown = _received.Length;
            _code = _received.ToString();
            _doneLines = DesignToCodeFormat.LineCount(_code);
            _codeEngine.SetCode(_code, RegionAt, fade: false, isWriting: false);
            _codeEngine.RefreshRegions();
            SyncAllImperative(animate: false);
        }
        else if (IsRunning && _simulated)
        {
            Generate();
        }
        else
        {
            SyncAllImperative(animate: false);
        }

        if (IsMounted) Invalidate();
    }

    /// <summary>Shows or hides the drag-and-drop cover over the design pane.</summary>
    public void SetDragging(bool dragging)
    {
        if (_dragging == dragging) return;
        _dragging = dragging;
        SyncDragCoverImperative();
    }

    /// <summary>Validates a candidate file name and optional byte size against <see cref="AcceptedFileTypes"/> and <see cref="MaxFileSize"/>.</summary>
    internal string? CheckFile(string name, long? size)
    {
        if (!DesignToCodeFormat.Accepts(_acceptedFileTypes, name))
        {
            return EffectiveLabels.WrongType(DesignToCodeFormat.TypesText(_acceptedFileTypes));
        }
        if (size is { } bytes && bytes > _maxFileSize)
        {
            return EffectiveLabels.TooLarge(DesignToCodeFormat.SizeText(_maxFileSize));
        }
        return null;
    }

    /// <summary>Shows a validation or import error without discarding an existing source.</summary>
    internal void Reject(string error)
    {
        if (IsRunning) Stop();
        _errorMessage = error;
        Announce(error);
        SyncAllImperative(animate: true);
        if (IsMounted && EffectiveSource is null) Invalidate();
        UpdateClock();
    }

    /// <summary>The region id linked to character offset <paramref name="offset"/> in the generated code.</summary>
    internal string? RegionAt(int offset)
    {
        string? region = null;
        for (int i = 0; i < _marks.Count; i++)
        {
            if (_marks[i].Start > offset) break;
            region = _marks[i].Region;
        }
        return region;
    }

    /// <summary>Stops the autoplay loop (letting any active run finish cleanly).</summary>
    internal void StopAutoPlay()
    {
        if (_autoStopped) return;
        _autoStopped = true;
        UpdateClock();
    }

    /// <summary>Advances the simulation and visual engines deterministically by <paramref name="seconds"/> in 60 Hz steps (tests).</summary>
    internal void Advance(double seconds)
    {
        const double frame = 1.0 / 60.0;
        while (seconds > 1e-9)
        {
            double dt = Math.Min(frame, seconds);
            Step(dt);
            seconds -= dt;
        }
    }

    /// <summary>Runs one simulation &amp; visual animation frame of <paramref name="dt"/> seconds.</summary>
    internal void Step(double dt)
    {
        dt = Math.Max(0.0, dt);
        _now += dt;
        var motion = EffectiveMotionLevel;

        bool canvasDirty = _canvasEngine.Step(dt, motion);
        bool codeDirty = _codeEngine.Step(dt, motion);
        bool statusDirty = _statusEngine.Step(dt, motion);
        bool copyDirty = _copyEngine.Step(dt, motion);
        bool mainDirty = _mainLabelEngine.Step(dt, motion);
        bool layerDirty = StepLayers(dt, motion);

        if (IsRunning)
        {
            double t = _now - _runStart;
            if (_simulated)
            {
                FeedSimulation(t);
            }
            if (_phase == DesignToCodePhase.Analyzing)
            {
                UpdateScan();
                canvasDirty = true;
                if (_received.Length > 0 && (t >= DesignToCodeToken.SweepSeconds || !_fullMotion))
                {
                    StartWriting();
                    canvasDirty = true;
                    statusDirty = true;
                }
            }
            if (_phase == DesignToCodePhase.Writing)
            {
                if (Release(dt))
                {
                    codeDirty = true;
                    canvasDirty = true;
                    statusDirty = true;
                }
                if (_generatorDone && _shown >= _received.Length)
                {
                    Finish();
                    codeDirty = true;
                    canvasDirty = true;
                    statusDirty = true;
                    mainDirty = true;
                }
            }
        }

        StepAutoPlay(dt);

        if (canvasDirty) InvalidateCanvasSurface();
        if (codeDirty) InvalidateCodeSurface();
        if (statusDirty) InvalidateStatusSurface();
        if (copyDirty) InvalidateCopySurface();
        if (mainDirty)
        {
            if (_mainLabelSurfaceRef.Current is DrawingSurfaceElement mEl)
            {
                mEl.InvalidateLayout();
                mEl.InvalidatePaint();
            }
        }
        if (layerDirty) SyncLayerStylesImperative();

        if (!NeedsClock() && _frameTimer is not null)
        {
            StopClock();
        }
    }

    /// <summary>Updates responsive layout breakpoints directly (also used in tests).</summary>
    internal void SetWidthForTest(float width) => UpdateBreakpoints(width);

    /// <summary>Simulates invoking a region box or tag (switches to Code if in Preview and scrolls region lines into view).</summary>
    internal void InvokeRegion(string regionId)
    {
        StopAutoPlay();
        // A keyboard move should take effect even when the pointer is still on the previous tag.
        _canvasHover = null;
        _codeHover = null;
        _focusRegion = regionId;
        UpdateHighlight();
        if (_view != DesignToCodeView.Code)
        {
            SetViewCore(DesignToCodeView.Code, animate: IsMounted);
        }
        if (_codeEngine.ScrollRegionIntoView(regionId))
        {
            InvalidateCodeSurface();
        }
    }

    // ------------------------------------------------------------------ Component Lifecycle

    protected override void OnMount()
    {
        if (!_themeSubscribed)
        {
            ArcThemeManager.Changed += _onThemeChanged;
            _themeSubscribed = true;
        }

        if (!_initialized)
        {
            _initialized = true;
            _phase = EffectiveSource is null ? DesignToCodePhase.Empty : DesignToCodePhase.Ready;
            _canvasEngine.Source = EffectiveSource;
            _codeEngine.Language = EffectiveLanguage;
            if (_view == DesignToCodeView.Preview)
            {
                _codeLayerOpacity = 0.0;
                _codeLayerTarget = 0.0;
                _previewLayerOpacity = 1.0;
                _previewLayerTarget = 1.0;
            }
        }

        SyncAllImperative(animate: false);
        if (!_readyFired)
        {
            _readyFired = true;
            OnReady?.Invoke(this);
        }
        UpdateClock();
    }

    protected override void OnUnmount()
    {
        StopClock();
        CancelRun();
        _importCts?.Cancel();
        _importCts?.Dispose();
        _importCts = null;
        _sourceVersion++;
        _loadedImage?.Dispose();
        _loadedImage = null;
        if (_themeSubscribed)
        {
            ArcThemeManager.Changed -= _onThemeChanged;
            _themeSubscribed = false;
        }
    }

    private void HandleThemeChanged(ArcThemeState _)
    {
        _icons.Clear();
        InvalidateAllSurfaces();
        SyncMainButtonVisuals();
    }

    // ------------------------------------------------------------------ Internal Run Engine

    private async Task RunGeneratorAsync(Func<DesignToCodeSource, DesignToCodeContext, Task> generator, DesignToCodeSource source, int run, CancellationToken token)
    {
        try
        {
            await generator(source, new DesignToCodeContext(this, run, token));
            if (run == _runId && IsRunning)
            {
                _generatorDone = true;
                _pacer.Complete();
                UpdateClock();
            }
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested)
        {
            // Stopped or replaced.
        }
        catch (Exception ex)
        {
            if (run == _runId && IsRunning)
            {
                Fail(ex.Message);
            }
        }
    }

    internal void AcceptRegion(int run, DesignToCodeRegion region)
    {
        if (run != _runId || !IsRunning || string.IsNullOrEmpty(region.Id))
        {
            return;
        }
        int existing = -1;
        for (int i = 0; i < _detectedRegions.Count; i++)
        {
            if (string.Equals(_detectedRegions[i].Id, region.Id, StringComparison.Ordinal))
            {
                existing = i;
                break;
            }
        }
        if (existing >= 0) _detectedRegions[existing] = region;
        else _detectedRegions.Add(region);

        var view = _canvasEngine.SetRegion(region);
        if (_phase == DesignToCodePhase.Writing || !_fullMotion || (_now - _runStart) >= DesignToCodeToken.SweepSeconds)
        {
            _canvasEngine.Reveal(view, animate: _fullMotion);
        }
        RefreshTagButtons();
        _codeEngine.RefreshRegions();
        RefreshStatus(animate: true);
        InvalidateCanvasSurface();
    }

    internal void AcceptChunk(int run, string chunk, string? regionId)
    {
        if (run != _runId || !IsRunning || string.IsNullOrEmpty(chunk))
        {
            return;
        }
        if (_marks.Count == 0 || !string.Equals(_marks[^1].Region, regionId, StringComparison.Ordinal))
        {
            _marks.Add((_received.Length, regionId));
        }
        _received.Append(chunk);
        if (!_partMode)
        {
            _pacer.Push(chunk);
        }
        UpdateClock();
    }

    private void FeedSimulation(double t)
    {
        if (_generatorDone) return;
        var parts = _runParts;
        int total = _runFullCode.Length;
        int target = (int)Math.Min(total, Math.Max(0.0, t - DesignToCodeToken.SweepSeconds) * DesignToCodeToken.SimulationCharsPerSecond);
        int fed = (int)_simulationFed;
        if (target <= fed)
        {
            if (target >= total)
            {
                _generatorDone = true;
                _pacer.Complete();
            }
            return;
        }
        if (parts is not null)
        {
            int offset = 0;
            for (int i = 0; i < parts.Count; i++)
            {
                var part = parts[i];
                if (part is null || string.IsNullOrEmpty(part.Text)) continue;
                int from = Math.Max(fed, offset);
                int to = Math.Min(target, offset + part.Text.Length);
                if (to > from)
                {
                    AcceptChunk(_runId, part.Text.Substring(from - offset, to - from), part.RegionId);
                }
                offset += part.Text.Length;
            }
        }
        _simulationFed = target;
        if (target >= total)
        {
            _generatorDone = true;
            _pacer.Complete();
        }
    }

    private void UpdateScan()
    {
        if (_phase != DesignToCodePhase.Analyzing || !_fullMotion)
        {
            _canvasEngine.ScanPosition = double.NaN;
            if (_phase == DesignToCodePhase.Analyzing)
            {
                if (_canvasEngine.RevealAll(animate: false)) RefreshTagButtons();
            }
            return;
        }
        double t = _now - _runStart;
        double position = (t % DesignToCodeToken.SweepSeconds) / DesignToCodeToken.SweepSeconds;
        _canvasEngine.ScanPosition = position;
        var views = _canvasEngine.Views;
        for (int i = 0; i < views.Count; i++)
        {
            var v = views[i];
            if (!v.IsRevealed && (t >= DesignToCodeToken.SweepSeconds || v.Region.Fraction.Y <= position))
            {
                if (_canvasEngine.Reveal(v, animate: true)) RefreshTagButtons();
            }
        }
    }

    private void StartWriting()
    {
        SetPhase(DesignToCodePhase.Writing);
        _canvasEngine.ScanPosition = double.NaN;
        if (_canvasEngine.RevealAll(animate: _fullMotion)) RefreshTagButtons();
        var regionLabels = new List<string>(_detectedRegions.Count);
        for (int i = 0; i < _detectedRegions.Count; i++)
        {
            regionLabels.Add(_detectedRegions[i].Label);
        }
        Announce(EffectiveLabels.AnnounceRegions(regionLabels));
        SyncAllImperative(animate: true);
    }

    private bool Release(double dt)
    {
        int before = _shown;
        if (_partMode)
        {
            _partClock += dt;
            if (_partClock >= DesignToCodeToken.PartSeconds || _shown == 0)
            {
                int next = -1;
                for (int i = 0; i < _marks.Count; i++)
                {
                    if (_marks[i].Start > _shown)
                    {
                        next = _marks[i].Start;
                        break;
                    }
                }
                if (next > 0)
                {
                    _shown = next;
                }
                else if (_generatorDone)
                {
                    _shown = _received.Length;
                }
                if (_shown != before)
                {
                    _partClock = 0.0;
                }
            }
        }
        else
        {
            int batchLen = _pacer.TickLength(TimeSpan.FromSeconds(_now));
            if (batchLen > 0)
            {
                _shown = Math.Min(_received.Length, _shown + batchLen);
            }
        }

        if (_shown != before)
        {
            ShowCode(fade: _fullMotion);
            return true;
        }
        return false;
    }

    private void ShowCode(bool fade)
    {
        _code = _received.ToString(0, _shown);
        _codeEngine.SetCode(_code, RegionAt, fade, isWriting: true);
        string? writing = _shown > 0 ? RegionAt(_shown - 1) : null;
        _canvasEngine.Active = writing;
        _codeEngine.WritingRegion = writing;
        SyncCodeActionsImperative();
        RefreshStatus(animate: false);
    }

    private void Finish()
    {
        _runCts?.Dispose();
        _runCts = null;
        EndWritingVisuals();
        _doneLines = DesignToCodeFormat.LineCount(_code);
        _doneElapsed = TimeSpan.FromSeconds(Math.Max(0.0, _now - _runStart));
        SetPhase(DesignToCodePhase.Done);
        Announce(EffectiveLabels.AnnounceDone(_doneLines, _doneElapsed));
        SyncAllImperative(animate: true);

        if (_autoStage == AutoStage.Running)
        {
            _autoStage = AutoStage.HoldCode;
            _autoClock = 0.0;
        }
        UpdateClock();

        OnCompleted?.Invoke(_code);
        OnCompletedArgs?.Invoke(new DesignToCodeCompletedEventArgs(_code, _runSource ?? new DesignToCodeSource(), _doneLines, _doneElapsed));
    }

    private void Fail(string reason)
    {
        CancelRun();
        if (_canvasEngine.RevealAll(animate: false)) RefreshTagButtons();
        EndWritingVisuals();
        _errorMessage = EffectiveLabels.Failed(reason);
        SetPhase(DesignToCodePhase.Error);
        Announce(_errorMessage);
        SyncAllImperative(animate: true);
        UpdateClock();
    }

    private void EndWritingVisuals()
    {
        _canvasEngine.Active = null;
        _canvasEngine.ScanPosition = double.NaN;
        _codeEngine.WritingRegion = null;
    }

    private void CancelRun()
    {
        if (_runCts is not null)
        {
            _runCts.Cancel();
            _runCts.Dispose();
            _runCts = null;
        }
        _runId++;
    }

    private void ClearRunState()
    {
        _detectedRegions.Clear();
        _received.Clear();
        _marks.Clear();
        _pacer.Reset();
        _shown = 0;
        _partClock = 0.0;
        _simulationFed = 0.0;
        _generatorDone = false;
        _canvasHover = null;
        _codeHover = null;
        _focusRegion = null;
        _canvasEngine.ClearRegions();
        RefreshTagButtons();
        EndWritingVisuals();
        _code = string.Empty;
        _codeEngine.SetCode(string.Empty, RegionAt, fade: false, isWriting: false);
        _customPreviewKey = null;
        _customPreviewNode = null;
        UpdateHighlight();
    }

    private void ResetRun(bool announce)
    {
        _sourceVersion++;
        CancelRun();
        if (_loadedImage is not null && !ReferenceEquals(_loadedImage, _source?.Image))
        {
            _loadedImage.Dispose();
            _loadedImage = null;
        }
        ClearRunState();
        var src = EffectiveSource;
        _canvasEngine.Source = src;
        SetPhase(src is null ? DesignToCodePhase.Empty : DesignToCodePhase.Ready);
        if (_view != DesignToCodeView.Code)
        {
            SetViewCore(DesignToCodeView.Code, animate: false);
        }
        if (announce && src is not null)
        {
            Announce(EffectiveLabels.AnnounceSource(src.Name));
        }
        SyncAllImperative(animate: false);
    }

    private void SetPhase(DesignToCodePhase next)
    {
        if (_phase == next) return;
        _phase = next;
        OnPhaseChanged?.Invoke(next);
    }

    private void StepAutoPlay(double dt)
    {
        if (_autoStopped || !EffectiveAutoPlay) return;
        bool loops = EffectiveMotionLevel == ArcMotionLevel.Full;
        switch (_autoStage)
        {
            case AutoStage.Idle:
                if (ProPlan && loops && (_autoClock += dt) < 0.4) break;
                if (_phase == DesignToCodePhase.Ready && EffectiveSource is not null)
                {
                    _autoStage = AutoStage.Running;
                    Generate();
                }
                break;
            case AutoStage.Running:
                if (!IsRunning && _phase != DesignToCodePhase.Done)
                {
                    _autoStage = AutoStage.Finished;
                }
                break;
            case AutoStage.HoldCode:
                _autoClock += dt;
                if (_autoClock >= DesignToCodeToken.HoldCodeSeconds)
                {
                    if (!loops)
                    {
                        _autoStage = AutoStage.Finished;
                        break;
                    }
                    _autoStage = AutoStage.HoldPreview;
                    _autoClock = 0.0;
                    _previewActed = false;
                    SetViewCore(DesignToCodeView.Preview, animate: true);
                }
                break;
            case AutoStage.HoldPreview:
                _autoClock += dt;
                if (!_previewActed && _autoClock >= DesignToCodeToken.PreviewActionSeconds)
                {
                    _previewActed = true;
                    if (_pricingPreview is not null && _runSimulation?.PreviewAction is { } act)
                    {
                        act(_pricingPreview);
                    }
                }
                if (_autoClock >= DesignToCodeToken.HoldPreviewSeconds)
                {
                    _autoStage = AutoStage.Running;
                    Generate();
                }
                break;
        }
    }

    private IReadOnlyList<DesignToCodeRegion> ResolveSimulationRegions()
    {
        if (_regionsProp is { Count: > 0 } custom) return custom;
        if (_runSimulation?.Regions is { Count: > 0 } sim) return (IReadOnlyList<DesignToCodeRegion>)sim;
        return DesignToCodeSimulation.DefaultRegions;
    }

    private IReadOnlyList<DesignToCodeSimulationPart> BuildSimulationParts()
    {
        if (_codeLinesProp is { Count: > 0 } lines)
        {
            var regions = ResolveSimulationRegions();
            var list = new List<DesignToCodeSimulationPart>(lines.Count);
            for (int i = 0; i < lines.Count; i++)
            {
                string? rid = regions.Count > 0
                    ? regions[Math.Clamp((int)((i / (double)lines.Count) * regions.Count), 0, regions.Count - 1)].Id
                    : null;
                list.Add(new DesignToCodeSimulationPart(lines[i] + "\n", rid));
            }
            return list;
        }
        if (ActiveTarget is { Parts: { Count: > 0 } targetParts })
        {
            return targetParts;
        }
        if (_runSimulation?.Parts is { Count: > 0 } simParts)
        {
            return (IReadOnlyList<DesignToCodeSimulationPart>)simParts;
        }
        return DesignToCodeSimulation.DefaultReactParts;
    }

    private static string JoinParts(IReadOnlyList<DesignToCodeSimulationPart> parts)
    {
        var sb = new StringBuilder(1024);
        for (int i = 0; i < parts.Count; i++)
        {
            if (parts[i]?.Text is { Length: > 0 } t) sb.Append(t);
        }
        return sb.ToString();
    }

    // ------------------------------------------------------------------ Layer Crossfade & Preview

    private void SetViewCore(DesignToCodeView next, bool animate)
    {
        if (_view == next) return;
        _view = next;
        OnViewChanged?.Invoke(next);

        bool showPreview = next == DesignToCodeView.Preview;
        var motion = EffectiveMotionLevel;
        if (!animate || motion == ArcMotionLevel.Off)
        {
            _codeLayerOpacity = showPreview ? 0.0 : 1.0;
            _codeLayerTarget = _codeLayerOpacity;
            _previewLayerOpacity = showPreview ? 1.0 : 0.0;
            _previewLayerTarget = _previewLayerOpacity;
            _layersAnimating = false;
        }
        else
        {
            bool reduced = motion == ArcMotionLevel.Reduced;
            _codeLayerTarget = showPreview ? 0.0 : 1.0;
            _previewLayerTarget = showPreview ? 1.0 : 0.0;
            _codeLayerDuration = reduced ? DesignToCodeToken.LayerReducedSeconds : (showPreview ? DesignToCodeToken.LayerOutSeconds : DesignToCodeToken.LayerInSeconds);
            _previewLayerDuration = reduced ? DesignToCodeToken.LayerReducedSeconds : (showPreview ? DesignToCodeToken.LayerInSeconds : DesignToCodeToken.LayerOutSeconds);
            _layersAnimating = true;
        }

        RefreshPreview();
        SyncRootAttributesImperative();
        SyncViewToggleImperative();
        SyncLayerStylesImperative();
        UpdateClock();
    }

    private bool StepLayers(double dt, ArcMotionLevel motion)
    {
        if (!_layersAnimating) return false;
        if (motion == ArcMotionLevel.Off)
        {
            _codeLayerOpacity = _codeLayerTarget;
            _previewLayerOpacity = _previewLayerTarget;
            _layersAnimating = false;
            return true;
        }
        _codeLayerOpacity = MoveToward(_codeLayerOpacity, _codeLayerTarget, dt / Math.Max(0.001, _codeLayerDuration));
        _previewLayerOpacity = MoveToward(_previewLayerOpacity, _previewLayerTarget, dt / Math.Max(0.001, _previewLayerDuration));
        if (Math.Abs(_codeLayerOpacity - _codeLayerTarget) < 0.002 && Math.Abs(_previewLayerOpacity - _previewLayerTarget) < 0.002)
        {
            _codeLayerOpacity = _codeLayerTarget;
            _previewLayerOpacity = _previewLayerTarget;
            _layersAnimating = false;
        }
        return true;
    }

    private static double MoveToward(double cur, double target, double step)
        => target > cur ? Math.Min(target, cur + step) : Math.Max(target, cur - step);

    private void RefreshPreview()
    {
        bool ready = _phase == DesignToCodePhase.Done && EffectiveSource is not null;
        if (ready && _previewFactory is { } factory && _view == DesignToCodeView.Preview)
        {
            string key = FormattableString.Invariant($"{_runId}:{_code.Length}:{EffectiveFileName}");
            if (!string.Equals(_customPreviewKey, key, StringComparison.Ordinal))
            {
                _customPreviewKey = key;
                _customPreviewNode = factory(_code, EffectiveSource!);
                if (IsMounted) Invalidate();
            }
        }
        else if (ready && _simulated && _runSimulation?.PreviewFactory is { } simFactory && _view == DesignToCodeView.Preview)
        {
            string key = FormattableString.Invariant($"sim:{_runId}:{_code.Length}");
            if (!string.Equals(_customPreviewKey, key, StringComparison.Ordinal))
            {
                _customPreviewKey = key;
                _customPreviewNode = simFactory(_code, EffectiveSource!);
                if (IsMounted) Invalidate();
            }
        }
        SyncPreviewVisibilityImperative();
    }

    // ------------------------------------------------------------------ Imperative Zero-Rebuild Sync

    private void SyncAllImperative(bool animate)
    {
        SyncRootAttributesImperative();
        SyncDesignPaneImperative();
        SyncCodePlaceholder(animate);
        SyncCodeActionsImperative();
        SyncViewToggleImperative();
        SyncLayerStylesImperative();
        SyncPreviewVisibilityImperative();
        RefreshStatus(animate);
        SyncMainAction(animate);
        SyncBreakpointsImperative();
        InvalidateAllSurfaces();
    }

    private void SyncRootAttributesImperative()
    {
        if (_rootRef.Current is not { } root) return;
        root.SetAttributeOverride("data-phase", PhaseAttribute(_phase));
        root.SetAttributeOverride("data-view", _view == DesignToCodeView.Preview ? "preview" : "code");
        root.SetAttributeOverride("data-running", IsRunning ? "true" : "false");
        root.SetAttributeOverride("data-empty", EffectiveSource is null ? "true" : "false");
        root.SetAttributeOverride("data-has-code", _code.Length > 0 ? "true" : "false");
        root.SetAttributeOverride("data-error", _errorMessage is not null ? "true" : "false");
        root.SetAttributeOverride("data-stacked", _isStacked ? "true" : "false");
        root.SetAttributeOverride("data-compact", _isCompact ? "true" : "false");
        root.SetAttributeOverride("data-narrow", _isNarrow ? "true" : "false");
        root.SetAttributeOverride("data-dragging", _dragging ? "true" : "false");
    }

    private void SyncDesignPaneImperative()
    {
        var source = EffectiveSource;
        bool hasSource = source is not null;
        _canvasEngine.Source = source;

        if (_canvasWrapRef.Current is { } cw)
        {
            cw.SetStyleOverride("display", hasSource ? "block" : "none");
        }
        if (_dropZoneRef.Current is { } dz)
        {
            dz.SetStyleOverride("display", hasSource ? "none" : "flex");
        }
        if (_removeBtnRef.Current is { } rm)
        {
            rm.SetStyleOverride("display", hasSource ? "inline-flex" : "none");
        }
        if (_dropErrorRef.Current is { } derr)
        {
            derr.SetStyleOverride("display", !hasSource && _errorMessage is not null ? "block" : "none");
        }
        if (_canvasSurfaceRef.Current is { } cs && source is not null)
        {
            cs.SetAttributeOverride("aria-label", EffectiveLabels.Screenshot(source.Name));
        }
        SyncDragCoverImperative();
    }

    private void SyncDragCoverImperative()
    {
        if (_rootRef.Current is { } root)
        {
            root.SetAttributeOverride("data-dragging", _dragging ? "true" : "false");
        }
        if (_dragCoverRef.Current is { } cover)
        {
            cover.SetStyleOverride("display", _dragging ? "flex" : "none");
        }
    }

    private void SyncCodePlaceholder(bool animate)
    {
        string? text = _code.Length > 0
            ? null
            : EffectiveSource is null
                ? EffectiveLabels.PlaceholderEmpty
                : _phase switch
                {
                    DesignToCodePhase.Analyzing or DesignToCodePhase.Writing => EffectiveLabels.PlaceholderAnalyzing,
                    DesignToCodePhase.Error => _errorMessage,
                    _ => EffectiveLabels.PlaceholderReady(EffectiveFileName),
                };
        _codeEngine.SetPlaceholder(text, EffectiveMotionLevel, animate);
        InvalidateCodeSurface();
    }

    private void SyncCodeActionsImperative()
    {
        bool hasCode = _code.Length > 0;
        _copyBtnRef.SetTabStop(hasCode);
        if (_copyBtnRef.Current is { } copyBtn)
        {
            copyBtn.SetAttributeOverride("aria-disabled", hasCode ? "false" : "true");
            copyBtn.SetAttributeOverride("aria-label", EffectiveLabels.Copy(EffectiveFileName));
            copyBtn.SetStyleOverride("opacity", hasCode ? "1" : "0.45");
            copyBtn.SetStyleOverride("pointer-events", hasCode ? "auto" : "none");
        }
        if (_codeSurfaceRef.Current is { } codeEl)
        {
            codeEl.SetAttributeOverride("aria-label", EffectiveLabels.CodeArea(EffectiveFileName));
            codeEl.SetAttributeOverride("aria-busy", _phase == DesignToCodePhase.Writing ? "true" : "false");
            codeEl.SetAttributeOverride("data-busy", _phase == DesignToCodePhase.Writing ? EffectiveLabels.Busy : string.Empty);
        }
        InvalidateCopySurface();
    }

    private void SyncViewToggleImperative()
    {
        _codeTabRef.SetTabStop(_view == DesignToCodeView.Code);
        _previewTabRef.SetTabStop(_view == DesignToCodeView.Preview);
    }

    private void SyncLayerStylesImperative()
    {
        bool showPreview = _view == DesignToCodeView.Preview;
        if (_codeLayerRef.Current is { } cl)
        {
            cl.SetAttributeOverride("aria-hidden", showPreview ? "true" : "false");
            cl.SetAttributeOverride("inert", showPreview ? "" : null);
            cl.SetStyleOverride("opacity", FormattableString.Invariant($"{Math.Clamp(_codeLayerOpacity, 0.0, 1.0):0.###}"));
            cl.SetStyleOverride("pointer-events", !showPreview ? "auto" : "none");
            cl.SetStyleOverride("visibility", _codeLayerOpacity <= 0.002 ? "hidden" : "visible");
        }
        if (_previewLayerRef.Current is { } pl)
        {
            pl.SetAttributeOverride("aria-hidden", showPreview ? "false" : "true");
            pl.SetAttributeOverride("inert", showPreview ? null : "");
            pl.SetStyleOverride("opacity", FormattableString.Invariant($"{Math.Clamp(_previewLayerOpacity, 0.0, 1.0):0.###}"));
            pl.SetStyleOverride("pointer-events", showPreview ? "auto" : "none");
            pl.SetStyleOverride("visibility", _previewLayerOpacity <= 0.002 ? "hidden" : "visible");
        }
    }

    private void SyncPreviewVisibilityImperative()
    {
        bool ready = _phase == DesignToCodePhase.Done && EffectiveSource is not null;
        bool hasBuiltInOrFactory = ready && (_customPreviewNode is not null || _previewFactory is not null || (_simulated && _runSimulation is not null && _runSimulation.PreviewFactory is null));
        if (_previewReadyHostRef.Current is { } rh)
        {
            rh.SetStyleOverride("display", hasBuiltInOrFactory ? "flex" : "none");
        }
        if (_previewNoteHostRef.Current is { } nh)
        {
            nh.SetStyleOverride("display", hasBuiltInOrFactory ? "none" : "flex");
        }
    }

    private void RefreshStatus(bool animate)
    {
        var source = EffectiveSource;
        int regions = _detectedRegions.Count;
        DesignToCodeStatusParts next;

        if (_errorMessage is { } error)
        {
            next = new(ArcIcons.CircleAlert, error, null, null, DesignToCodeStatusTone.Danger, IsError: true);
        }
        else
        {
            next = _phase switch
            {
                DesignToCodePhase.Empty => new(ArcIcons.Upload, EffectiveLabels.StatusEmpty, null, null, DesignToCodeStatusTone.Muted, false),
                DesignToCodePhase.Analyzing => new(ArcIcons.ScanText, EffectiveLabels.StatusAnalyzing, _isCompact ? null : source?.Name,
                    _isNarrow || regions <= 0 ? null : EffectiveLabels.Regions(regions), DesignToCodeStatusTone.Accent, false),
                DesignToCodePhase.Writing => new(ArcIcons.Code, EffectiveLabels.StatusWriting, _isCompact ? null : EffectiveFileName,
                    _isNarrow ? null : EffectiveLabels.Regions(regions), DesignToCodeStatusTone.Accent, false),
                DesignToCodePhase.Done => new(ArcIcons.CircleCheck, EffectiveLabels.StatusDone, _isCompact ? null : EffectiveFileName,
                    _isNarrow ? null : EffectiveLabels.DoneMeta(_doneLines, _doneElapsed), DesignToCodeStatusTone.Success, false),
                DesignToCodePhase.Stopped => new(ArcIcons.Square, EffectiveLabels.StatusStopped, _isCompact ? null : EffectiveFileName,
                    _isNarrow ? null : EffectiveLabels.StoppedMeta, DesignToCodeStatusTone.Muted, false),
                _ when ProPlan => new(ArcIcons.Image, EffectiveLabels.StatusReady, null,
                    _isNarrow ? null : "React + Tailwind", DesignToCodeStatusTone.Muted, false),
                _ => new(ArcIcons.Image, EffectiveLabels.StatusReady, _isCompact ? null : source?.Name, null, DesignToCodeStatusTone.Muted, false),
            };
        }

        if (_statusEngine.Update(next, EffectiveMotionLevel, animate))
        {
            InvalidateStatusSurface();
        }
    }

    private void SyncMainAction(bool animate)
    {
        bool running = IsRunning;
        string label = running
            ? EffectiveLabels.Stop
            : _phase switch
            {
                DesignToCodePhase.Done or DesignToCodePhase.Stopped => EffectiveLabels.Regenerate,
                DesignToCodePhase.Error => EffectiveLabels.TryAgain,
                _ => EffectiveLabels.Generate,
            };

        if (_mainLabelEngine.Update(label, isSecondary: running, EffectiveMotionLevel, animate))
        {
            if (_mainLabelSurfaceRef.Current is DrawingSurfaceElement el)
            {
                el.InvalidateLayout();
                el.InvalidatePaint();
            }
        }
        SyncMainButtonVisuals();
    }

    private void SyncMainButtonVisuals()
    {
        var tokens = ArcThemeManager.PeekTokens();
        bool running = IsRunning;
        bool enabled = running || EffectiveSource is not null;

        _mainBtnRef.SetTabStop(enabled);
        if (_mainBtnRef.Current is { } btn)
        {
            btn.SetAttributeOverride("aria-label", _mainLabelEngine.Label);
            btn.SetAttributeOverride("aria-disabled", enabled ? "false" : "true");
            btn.SetAttributeOverride("data-variant", running ? "secondary" : "primary");
            btn.SetStyleOverride("background-color", running ? ArcSpecialAiParts.CssColor(tokens.Surface) : ArcSpecialAiParts.CssColor(tokens.Accent));
            btn.SetStyleOverride("color", running ? ArcSpecialAiParts.CssColor(tokens.Foreground) : ArcSpecialAiParts.CssColor(tokens.AccentForeground));
            btn.SetStyleOverride("border-color", running ? ArcSpecialAiParts.CssColor(tokens.Border) : "transparent");
            btn.SetStyleOverride("opacity", enabled ? "1" : "0.45");
            btn.SetStyleOverride("pointer-events", enabled ? "auto" : "none");
        }
        _importBtnRef.SetTabStop(!running);
        if (_importBtnRef.Current is { } imp)
        {
            imp.SetAttributeOverride("aria-disabled", running ? "true" : "false");
            imp.SetStyleOverride("opacity", running ? "0.45" : "1");
            imp.SetStyleOverride("pointer-events", running ? "none" : "auto");
        }
    }

    private bool HasRoomForModel => EffectiveModel is not null &&
        (ProPlan || _cardWidth < DesignToCodeToken.SplitWidth
            ? _cardWidth
            : _cardWidth - DesignToCodeToken.DesignPaneWidth) >= DesignToCodeToken.NarrowWidth;

    private void UpdateBreakpoints(float width)
    {
        if (width <= 1f) return;
        _cardWidth = width;
        bool stacked = width < DesignToCodeToken.SplitWidth;
        bool compact = width < DesignToCodeToken.CompactWidth;
        bool narrow = width < DesignToCodeToken.NarrowWidth;
        // The filename and view toggle share the output header. Its width can
        // be smaller in split mode than it was in a single column.
        _modelNameRef.Current?.SetStyleOverride("display", HasRoomForModel ? "block" : "none");
        if (stacked == _isStacked && compact == _isCompact && narrow == _isNarrow)
        {
            return;
        }
        _isStacked = stacked;
        _isCompact = compact;
        _isNarrow = narrow;
        SyncBreakpointsImperative();
        RefreshStatus(animate: false);
    }

    private void SyncBreakpointsImperative()
    {
        var tokens = ArcThemeManager.PeekTokens();
        SyncRootAttributesImperative();

        if (_splitRef.Current is { } split)
        {
            split.SetStyleOverride("flex-direction", _isStacked ? "column" : "row");
        }
        if (_designPaneRef.Current is { } dp)
        {
            dp.SetStyleOverride("width", _isStacked ? "100%" : FormattableString.Invariant($"{DesignToCodeToken.DesignPaneWidth:0}px"));
            dp.SetStyleOverride("flex-shrink", _isStacked ? "1" : "0");
        }
        if (_outputPaneRef.Current is { } op)
        {
            // A zero flex basis consumes only the header when the split becomes
            // vertical, leaving no space for either of the absolute code layers.
            op.SetStyleOverride("flex", _isStacked ? "none" : "1 1 0%");
            string borderColor = ArcSpecialAiParts.CssColor(tokens.Border);
            op.SetStyleOverride("border-left", _isStacked ? "0px solid transparent" : $"1px solid {borderColor}");
            op.SetStyleOverride("border-top", _isStacked ? $"1px solid {borderColor}" : "0px solid transparent");
        }
        if (_sourceNameRef.Current is { } sn)
        {
            sn.SetStyleOverride("visibility", (_isNarrow && !ProPlan) || EffectiveSource is null ? "hidden" : "visible");
        }
        if (_modelNameRef.Current is { } mn)
        {
            mn.SetStyleOverride("display", HasRoomForModel ? "block" : "none");
        }
        if (_importLabelRef.Current is { } il)
        {
            il.SetStyleOverride("display", _isCompact ? "none" : "inline");
        }
    }

    private void UpdateHighlight()
    {
        string? region = HighlightedRegion;
        bool cChanged = !string.Equals(_canvasEngine.Highlighted, region, StringComparison.Ordinal);
        bool kChanged = !string.Equals(_codeEngine.HighlightedRegion, region, StringComparison.Ordinal);
        _canvasEngine.Highlighted = region;
        _codeEngine.HighlightedRegion = region;
        if (cChanged) InvalidateCanvasSurface();
        if (kChanged) InvalidateCodeSurface();
    }

    private void Announce(string text)
    {
        if (string.IsNullOrWhiteSpace(text)) return;
        _lastAnnouncement = text;
        if (_announcerRef.Current is { } el)
        {
            el.SetAttributeOverride("aria-label", text);
        }
    }

    // ------------------------------------------------------------------ Single UIClock Loop (0 idle timers!)

    private bool NeedsClock()
    {
        if (!IsMounted) return false;
        if (IsRunning) return true;
        if (EffectiveAutoPlay && !_autoStopped && _autoStage != AutoStage.Finished && EffectiveSource is not null) return true;
        var motion = EffectiveMotionLevel;
        return _layersAnimating
            || _canvasEngine.IsAnimating(motion)
            || _codeEngine.IsAnimating(motion)
            || _statusEngine.IsAnimating(motion)
            || _copyEngine.IsAnimating(motion)
            || _mainLabelEngine.IsAnimating(motion);
    }

    private void UpdateClock()
    {
        if (!NeedsClock())
        {
            StopClock();
            return;
        }
        if (_frameTimer is not null) return;
        if (Root?.Clock is not { } clock) return;
        _lastClock = clock.Now;
        _hasClock = true;
        _frameTimer = clock.Schedule(s_frameInterval, _stepFrameAction);
    }

    private void StopClock()
    {
        _frameTimer?.Dispose();
        _frameTimer = null;
        _hasClock = false;
    }

    private void StepFrame()
    {
        _frameTimer = null;
        if (!IsMounted)
        {
            _hasClock = false;
            return;
        }
        if (!_autoStopped && EffectiveAutoPlay && AiVisibleTimer.WaitIfHidden(_rootRef, _stepFrameAction, out _frameTimer))
        {
            _hasClock = false;
            return;
        }

        double dt = 0.016;
        if (Root?.Clock is { } clock)
        {
            var now = clock.Now;
            if (_hasClock)
            {
                dt = Math.Clamp((now - _lastClock).TotalSeconds, 0.0, 0.1);
            }
            _lastClock = now;
            _hasClock = true;
        }

        if (!UsesManualTime)
        {
            Step(dt);
        }

        if (NeedsClock() && Root?.Clock is { } nextClock)
        {
            // Generate and SetViewCore may have already scheduled the next frame.
            _frameTimer ??= nextClock.Schedule(s_frameInterval, _stepFrameAction);
        }
        else
        {
            _hasClock = false;
        }
    }

    // ------------------------------------------------------------------ Surface Paint & Invalidation

    private void PaintCanvasSurface(DrawingSurfacePaintContext ctx)
        => _canvasEngine.Paint(ctx.DrawingContext, ctx.ContentBox, ctx.TextEngine, ArcThemeManager.PeekTokens());

    private void PaintCodeSurface(DrawingSurfacePaintContext ctx)
        => _codeEngine.Paint(ctx.DrawingContext, ctx.ContentBox, ctx.TextEngine, ArcThemeManager.PeekTokens(), _icons);

    private void PaintStatusSurface(DrawingSurfacePaintContext ctx)
        => _statusEngine.Paint(ctx.DrawingContext, ctx.ContentBox, ctx.TextEngine, ArcThemeManager.PeekTokens(), _icons);

    private void PaintCopySurface(DrawingSurfacePaintContext ctx)
        => _copyEngine.Paint(ctx.DrawingContext, new Size(ctx.ContentBox.Width, ctx.ContentBox.Height), ArcThemeManager.PeekTokens(), _copyHovered, disabled: _code.Length == 0, _icons);

    private void PaintMainLabelSurface(DrawingSurfacePaintContext ctx)
        => _mainLabelEngine.Paint(ctx.DrawingContext, new Size(ctx.ContentBox.Width, ctx.ContentBox.Height), ctx.TextEngine, ArcThemeManager.PeekTokens());

    private void InvalidateCanvasSurface() => (_canvasSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
    private void InvalidateCodeSurface() => (_codeSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
    private void InvalidateStatusSurface() => (_statusSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
    private void InvalidateCopySurface() => (_copySurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();

    private void InvalidateAllSurfaces()
    {
        InvalidateCanvasSurface();
        InvalidateCodeSurface();
        InvalidateStatusSurface();
        InvalidateCopySurface();
        (_mainLabelSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
    }

    // ------------------------------------------------------------------ Input Handlers

    private void HandleRootPointerDown(PointerEvent _) => StopAutoPlay();

    private void HandleRootKeyDown(KeyEvent e)
    {
        StopAutoPlay();
        if ((e.PhysicalKey == PhysicalKey.Escape || string.Equals(e.Key, "Escape", StringComparison.Ordinal)) && IsRunning)
        {
            Stop();
            e.PreventDefault();
        }
    }

    private void HandleCanvasPointerMove(PointerEvent e)
    {
        if (_canvasSurfaceRef.Current is not { } el || !el.BoundingRect.IsFinite) return;
        var rect = el.GetBoundingClientRect();
        var local = new Point(e.Position.X - rect.X, e.Position.Y - rect.Y);
        string? hit = _canvasEngine.HitTest(local);
        if (!string.Equals(_canvasHover, hit, StringComparison.Ordinal))
        {
            _canvasHover = hit;
            UpdateHighlight();
        }
    }

    private void HandleCanvasPointerLeave(PointerEvent _)
    {
        if (_canvasHover is not null)
        {
            _canvasHover = null;
            UpdateHighlight();
        }
    }

    private void HandleCanvasPointerDown(PointerEvent e)
    {
        StopAutoPlay();
        if (_canvasSurfaceRef.Current is not { } el || !el.BoundingRect.IsFinite) return;
        var rect = el.GetBoundingClientRect();
        var local = new Point(e.Position.X - rect.X, e.Position.Y - rect.Y);
        if (_canvasEngine.HitTest(local) is { } regionId)
        {
            InvokeRegion(regionId);
        }
    }

    private void HandleCodePointerMove(PointerEvent e)
    {
        if (_codeSurfaceRef.Current is not { } el || !el.BoundingRect.IsFinite) return;
        float localY = e.Position.Y - el.GetBoundingClientRect().Y;
        string? hit = _codeEngine.RegionAtY(localY);
        if (!string.Equals(_codeHover, hit, StringComparison.Ordinal))
        {
            _codeHover = hit;
            UpdateHighlight();
        }
    }

    private void HandleCodePointerLeave(PointerEvent _)
    {
        if (_codeHover is not null)
        {
            _codeHover = null;
            UpdateHighlight();
        }
    }

    private void HandleCodeWheel(WheelEvent e)
    {
        StopAutoPlay();
        if (_codeEngine.ScrollBy(e.DeltaY))
        {
            InvalidateCodeSurface();
            e.PreventDefault();
        }
    }

    // ------------------------------------------------------------------ Build (structural shell only — 0 per-frame rebuilds!)

    protected override Node Build()
    {
        _buildCount++;
        _ = _labels is null ? DesignToCodeLabels.ResolveCached(ArcLocalization.ResolveManager(this)) : null;
        var labels = EffectiveLabels;
        var tokens = ArcThemeManager.PeekTokens();
        var source = EffectiveSource;
        var model = EffectiveModel;
        bool hasSource = source is not null;
        bool running = IsRunning;
        bool isCode = _view == DesignToCodeView.Code;

        // Pre-sync retained engines so initial paint is 100% accurate on frame 0
        _canvasEngine.Source = source;
        _codeEngine.Language = EffectiveLanguage;
        SyncCodePlaceholder(animate: false);
        RefreshStatus(animate: false);
        SyncMainAction(animate: false);

        // Zero-rebuild card width observer
        var widthProbe = new DrawingSurface(_paintMeasureProbe)
        {
            Ref = _measureProbeRef,
            Class = "pointer-events-none absolute inset-0 block",
            OnContentBoxChanged = (box, _) =>
            {
                if (box.Width > 1f) UpdateBreakpoints(box.Width + 2f);
            },
        };
        widthProbe.Attributes["aria-hidden"] = "true";

        // ---- Left: Design Pane ----
        string? kindLabel = source?.Kind switch
        {
            DesignToCodeSourceKind.Sample => labels.Sample,
            DesignToCodeSourceKind.DesignFile => labels.DesignFile,
            _ => null,
        };

        var removeBtn = new UIButton
        {
            Ref = _removeBtnRef,
            AriaLabel = labels.Remove,
            Class = "inline-flex size-7 shrink-0 cursor-pointer items-center justify-center rounded-[8px] border-0 bg-transparent text-muted transition-colors hover:bg-surface hover:text-foreground",
            Style = hasSource ? "display:inline-flex;" : "display:none;",
            OnClick = _ => RemoveDesign(),
            Children = [ArcSpecialAiParts.Glyph(ArcIcons.X, "size-4 pointer-events-none")],
        };
        removeBtn.Attributes["type"] = "button";
        removeBtn.Attributes["data-slot"] = "arc-design-to-code-remove";

        var designHeaderChildren = new NodeList(5)
        {
            ArcSpecialAiParts.Glyph(ArcIcons.Image, "size-4 shrink-0 text-muted pointer-events-none"),
            new UIText(labels.Design) { Class = "shrink-0 text-[13px] font-medium text-foreground", Style = ProPlan && hasSource ? "display:none;" : null },
            new UIText(source?.Name ?? string.Empty)
            {
                Ref = _sourceNameRef,
                Class = ProPlan ? "min-w-0 flex-1 truncate text-[13px] font-medium text-foreground" : "min-w-0 flex-1 truncate text-xs text-secondary",
                Style = hasSource && (!_isNarrow || ProPlan) ? "visibility:visible;" : "visibility:hidden;",
            },
        };
        if (kindLabel is not null)
        {
            var pill = new Div
            {
                Ref = _sourceKindPillRef,
                Class = ProPlan ? "shrink-0" : "shrink-0 rounded-full border border-border bg-surface px-[7px] py-[1px]",
                Children = [new UIText(kindLabel) { Ref = _sourceKindTextRef, Class = "text-[11px] text-muted" }],
            };
            designHeaderChildren.Add(pill);
        }
        designHeaderChildren.Add(removeBtn);

        var designHeader = new Div
        {
            Class = "flex h-[44px] shrink-0 items-center gap-2 pl-[14px] pr-[8px]",
            Children = designHeaderChildren,
        };

        var canvasSurface = new DrawingSurface(_paintCanvas)
        {
            Ref = _canvasSurfaceRef,
            Role = Role.Image,
            AriaLabel = source is not null ? labels.Screenshot(source.Name) : labels.Design,
            TabIndex = -1,
            Class = "block size-full cursor-pointer outline-none",
            OnPointerMove = HandleCanvasPointerMove,
            OnPointerLeave = HandleCanvasPointerLeave,
            OnPointerDown = HandleCanvasPointerDown,
            OnContentBoxChanged = (box, _) =>
            {
                _canvasEngine.UpdateShotRect(new Size(box.Width, box.Height));
                RefreshTagButtons();
            },
        };
        canvasSurface.Attributes["data-slot"] = "arc-design-to-code-canvas";

        var canvasWrap = new Div
        {
            Ref = _canvasWrapRef,
            Class = "relative flex-1 min-h-0 w-full",
            Style = hasSource ? "display:block;" : "display:none;",
            Children = [canvasSurface, new RegionButtons { Owner = this }],
        };

        // Drop zone
        var chooseFileBtn = new UIButton(labels.ChooseFile)
        {
            Class = "inline-flex h-9 cursor-pointer items-center justify-center rounded-control border border-border bg-surface px-3.5 text-[13px] font-medium text-foreground transition-colors hover:bg-surface-muted",
            OnClick = _ => HandleChooseFileClick(),
        };
        chooseFileBtn.Attributes["type"] = "button";
        chooseFileBtn.Attributes["data-slot"] = "arc-design-to-code-choose-file";

        var dropButtons = new NodeList(2) { chooseFileBtn };
        if (EffectiveSimulation?.Source is not null)
        {
            var useSampleBtn = new UIButton(labels.UseSample)
            {
                Class = "inline-flex h-9 cursor-pointer items-center justify-center rounded-control border-0 bg-transparent px-3.5 text-[13px] font-medium text-secondary transition-colors hover:bg-surface-muted hover:text-foreground",
                OnClick = _ => UseSample(),
            };
            useSampleBtn.Attributes["type"] = "button";
            useSampleBtn.Attributes["data-slot"] = "arc-design-to-code-use-sample";
            dropButtons.Add(useSampleBtn);
        }

        var dropZone = new Div
        {
            Ref = _dropZoneRef,
            Class = "m-[14px] mt-0 flex flex-1 flex-col items-center justify-center gap-1.5 rounded-[14px] border border-dashed border-border-strong bg-surface p-4 text-center",
            Style = hasSource ? "display:none;" : "display:flex;",
            Children =
            [
                new Div
                {
                    Class = "mb-1.5 inline-flex size-10 items-center justify-center rounded-[12px] bg-accent-subtle text-accent",
                    Children = [ArcSpecialAiParts.Glyph(ArcIcons.Upload, "size-5 pointer-events-none")],
                },
                new UIText(labels.DropTitle) { Class = "text-[13px] font-medium text-foreground" },
                new UIText(labels.DropHint(DesignToCodeFormat.TypesText(_acceptedFileTypes), DesignToCodeFormat.SizeText(_maxFileSize)))
                {
                    Class = "text-xs text-muted",
                },
                new Div { Class = "mt-2 flex flex-wrap items-center justify-center gap-2", Children = dropButtons },
                new UIText(_errorMessage ?? string.Empty)
                {
                    Ref = _dropErrorRef,
                    Class = "mt-1.5 max-w-[260px] text-xs text-danger",
                    Style = !hasSource && _errorMessage is not null ? "display:block;" : "display:none;",
                },
            ],
        };
        dropZone.Attributes["data-slot"] = "arc-design-to-code-drop-zone";

        // Drag cover
        var dragCover = new Div
        {
            Ref = _dragCoverRef,
            Class = "pointer-events-none absolute inset-[14px] top-0 flex flex-col items-center justify-center gap-2 rounded-[14px] border-[1.5px] border-dashed border-accent bg-accent-subtle/95 text-accent-strong",
            Style = _dragging ? "display:flex;" : "display:none;",
            Children =
            [
                ArcSpecialAiParts.Glyph(ArcIcons.Upload, "size-5 text-accent pointer-events-none"),
                new UIText(labels.DropCover) { Class = "text-[13px] font-medium text-accent-strong" },
            ],
        };
        dragCover.Attributes["data-slot"] = "arc-design-to-code-drag-cover";

        var designPane = new Div
        {
            Ref = _designPaneRef,
            AriaLabel = labels.Design,
            Class = "flex h-[352px] flex-col bg-surface-muted",
            Style = _isStacked
                ? "width:100%;flex-shrink:1;"
                : FormattableString.Invariant($"width:{DesignToCodeToken.DesignPaneWidth:0}px;flex-shrink:0;"),
            Children =
            [
                designHeader,
                new Div
                {
                    Class = "relative flex flex-1 min-h-0 flex-col",
                    Children = [canvasWrap, dropZone, dragCover],
                },
            ],
        };
        designPane.Attributes["data-slot"] = "arc-design-to-code-design-pane";

        // ---- Right: Output Pane ----
        var viewToggle = new Div
        {
            AriaLabel = labels.ViewToggle,
            Class = "inline-flex shrink-0 items-center rounded-full bg-surface-muted p-0.5",
            Children = [ViewTab(DesignToCodeView.Code, labels.Code), ViewTab(DesignToCodeView.Preview, labels.Preview)],
        };
        viewToggle.Attributes["role"] = "tablist";
        viewToggle.Attributes["data-slot"] = "arc-design-to-code-view-toggle";

        var copySurface = new DrawingSurface(_paintCopy)
        {
            Ref = _copySurfaceRef,
            Measure = static _ => new Size(16f, 16f),
            Class = "block size-4 pointer-events-none",
        };
        copySurface.Attributes["aria-hidden"] = "true";

        var copyBtn = _copyBtnRef.Render("copy", _code.Length > 0, enabled =>
        {
            var inner = new UIButton
            {
                Disabled = !enabled,
                AriaLabel = labels.Copy(EffectiveFileName),
                Class = "inline-flex size-7 shrink-0 cursor-pointer items-center justify-center rounded-[8px] border-0 bg-transparent text-secondary transition-colors hover:bg-surface-muted hover:text-foreground",
                Style = enabled ? "opacity:1;pointer-events:auto;" : "opacity:0.45;pointer-events:none;",
                OnPointerEnter = _ => { _copyHovered = true; InvalidateCopySurface(); },
                OnPointerLeave = _ => { _copyHovered = false; InvalidateCopySurface(); },
                OnClick = _ => CopyCode(),
                Children = [copySurface],
            };
            inner.Attributes["type"] = "button";
            inner.Attributes["data-slot"] = "arc-design-to-code-copy";
            return inner;
        });

        var outHeaderChildren = new NodeList(6);
        if (ProPlan)
        {
            outHeaderChildren.Add(viewToggle);
            outHeaderChildren.Add(new Div { Class = "flex-1" });
        }
        else
        {
            outHeaderChildren.Add(ArcSpecialAiParts.Glyph(ArcIcons.FileCode, "size-4 shrink-0 text-muted pointer-events-none"));
            outHeaderChildren.Add(new UIText(EffectiveFileName) { Class = "min-w-0 flex-1 truncate text-[13px] font-medium text-foreground" });
        }
        if (model is not null)
        {
            var markGlyph = ArcSpecialAiParts.Glyph(model.Mark ?? ArcIcons.Sparkles, "size-3.5 shrink-0 text-accent pointer-events-none");
            if (model.MarkColor is { } mc)
            {
                markGlyph.Style = "color:" + ArcSpecialAiParts.CssColor(mc) + ";";
            }
            outHeaderChildren.Add(markGlyph);
            outHeaderChildren.Add(new UIText(model.Name)
            {
                Ref = _modelNameRef,
                Class = ProPlan ? "min-w-0 truncate text-xs text-muted" : "-ml-1 shrink-0 text-xs text-muted",
                Style = HasRoomForModel ? "display:block;" : "display:none;",
            });
        }
        if (!ProPlan) outHeaderChildren.Add(viewToggle);
        outHeaderChildren.Add(copyBtn);

        var outputHeader = new Div
        {
            Class = ProPlan
                ? "flex h-[44px] shrink-0 items-center gap-1 border-b border-border-subtle px-2"
                : "flex h-[44px] shrink-0 items-center gap-2 border-b border-border-subtle pl-[14px] pr-[8px]",
            Children = outHeaderChildren,
        };

        // Optional framework target tabs bar
        Node? targetBar = null;
        var targets = EffectiveTargets;
        if (_showTargetTabs && targets.Count > 1)
        {
            var activeTarget = ActiveTarget;
            var tabNodes = new NodeList(targets.Count);
            for (int i = 0; i < targets.Count; i++)
            {
                var tgt = targets[i];
                bool selected = activeTarget is not null && string.Equals(activeTarget.Id, tgt.Id, StringComparison.OrdinalIgnoreCase);
                var tBtn = new UIButton(tgt.Label)
                {
                    Key = tgt.Id,
                    Class = ArcSpecialAiParts.Cn(
                        "h-6 cursor-pointer rounded-full border px-2.5 text-[11px] font-medium transition-colors",
                        selected
                            ? "border-accent bg-accent-subtle text-accent-strong"
                            : "border-transparent bg-transparent text-muted hover:bg-surface-muted hover:text-foreground"),
                    OnClick = _ => SelectTarget(tgt.Id),
                };
                tBtn.Attributes["type"] = "button";
                tBtn.Attributes["aria-pressed"] = selected ? "true" : "false";
                tBtn.Attributes["data-slot"] = "arc-design-to-code-target-" + tgt.Id;
                tabNodes.Add(tBtn);
            }
            targetBar = new Div
            {
                Class = "flex shrink-0 flex-wrap items-center gap-1 border-b border-border-subtle bg-surface-muted/40 px-3 py-1.5",
                Children = tabNodes,
            };
            ((ElementNode)targetBar).Attributes["data-slot"] = "arc-design-to-code-target-tabs";
        }

        // Code Layer (retained DrawingSurface — 0 DOM rebuilds while streaming!)
        var codeSurface = new DrawingSurface(_paintCode)
        {
            Ref = _codeSurfaceRef,
            AriaLabel = labels.CodeArea(EffectiveFileName),
            TabIndex = 0,
            Class = "block size-full outline-none",
            OnPointerMove = HandleCodePointerMove,
            OnPointerLeave = HandleCodePointerLeave,
            OnWheel = HandleCodeWheel,
            OnKeyDown = HandleCodeKeyDown,
        };
        codeSurface.Attributes["role"] = "region";
        codeSurface.Attributes["data-slot"] = "arc-design-to-code-code-surface";
        codeSurface.Attributes["aria-busy"] = _phase == DesignToCodePhase.Writing ? "true" : "false";

        var codeLayer = new Div
        {
            Ref = _codeLayerRef,
            Class = "absolute inset-0 flex flex-col",
            Style = FormattableString.Invariant($"opacity:{_codeLayerOpacity:0.###};pointer-events:{(isCode ? "auto" : "none")};visibility:{(_codeLayerOpacity <= 0.002 ? "hidden" : "visible")};"),
            Children = [codeSurface],
        };
        if (!isCode) codeLayer.Attributes["inert"] = "";
        codeLayer.Attributes["aria-hidden"] = isCode ? "false" : "true";
        codeLayer.Attributes["data-slot"] = "arc-design-to-code-code-layer";

        // Preview Layer (mounted alongside Code layer for zero-cost crossfade)
        bool previewReady = _phase == DesignToCodePhase.Done && source is not null && (_customPreviewNode is not null || _previewFactory is not null || (_simulated && _runSimulation is not null));
        Node readyPreviewContent = _customPreviewNode ?? new DesignToCodePricingPreview
        {
            Key = ProPlan ? "pro-pricing-preview" : "default-pricing-preview",
            ProPlan = ProPlan,
            Motion = EffectiveMotionLevel,
            OnReady = p => _pricingPreview = p,
        };
        string previewNoteText = _phase == DesignToCodePhase.Done ? labels.PreviewUnavailable : labels.PreviewPending;

        var previewReadyHost = new Div
        {
            Ref = _previewReadyHostRef,
            Class = "flex min-h-full w-full items-center justify-center p-4",
            Style = previewReady ? "display:flex;" : "display:none;",
            Children = [readyPreviewContent],
        };
        previewReadyHost.Attributes["data-slot"] = "arc-design-to-code-preview-host";

        var previewNoteHost = new Div
        {
            Ref = _previewNoteHostRef,
            Class = "flex min-h-full w-full flex-col items-center justify-center gap-2.5 p-6 text-center",
            Style = previewReady ? "display:none;" : "display:flex;",
            Children =
            [
                ArcSpecialAiParts.Glyph(ArcIcons.Eye, "size-5 text-muted pointer-events-none"),
                new UIText(previewNoteText) { Class = "max-w-[260px] text-[13px] text-muted" },
            ],
        };

        var previewLayer = new Div
        {
            Ref = _previewLayerRef,
            Class = "absolute inset-0 overflow-y-auto",
            Style = FormattableString.Invariant($"opacity:{_previewLayerOpacity:0.###};pointer-events:{(!isCode ? "auto" : "none")};visibility:{(_previewLayerOpacity <= 0.002 ? "hidden" : "visible")};"),
            Children = [previewReadyHost, previewNoteHost],
        };
        if (isCode) previewLayer.Attributes["inert"] = "";
        previewLayer.Attributes["aria-hidden"] = isCode ? "true" : "false";
        previewLayer.Attributes["data-slot"] = "arc-design-to-code-preview-layer";

        var outputBodyChildren = new NodeList(3) { outputHeader };
        if (targetBar is not null) outputBodyChildren.Add(targetBar);
        outputBodyChildren.Add(new Div
        {
            Class = "relative flex-1 min-h-0 overflow-hidden",
            Children = [codeLayer, previewLayer],
        });

        string borderCss = ArcSpecialAiParts.CssColor(tokens.Border);
        var outputPane = new Div
        {
            Ref = _outputPaneRef,
            AriaLabel = labels.Output,
            Class = "flex h-[352px] min-h-[352px] min-w-0 flex-1 flex-col bg-surface",
            Style = _isStacked
                ? $"border-top:1px solid {borderCss};border-left:0px solid transparent;"
                : $"border-left:1px solid {borderCss};border-top:0px solid transparent;",
            Children = outputBodyChildren,
        };
        outputPane.Attributes["data-slot"] = "arc-design-to-code-output-pane";

        // ---- Footer ----
        var statusSurface = new DrawingSurface(_paintStatus)
        {
            Ref = _statusSurfaceRef,
            Class = "block h-7 min-w-0 flex-1",
        };
        statusSurface.Attributes["data-slot"] = "arc-design-to-code-status";

        var importBtn = _importBtnRef.Render("import", !running, enabled =>
        {
            var inner = new UIButton
            {
                Disabled = !enabled,
                AriaLabel = labels.Import,
                Class = "inline-flex h-9 shrink-0 cursor-pointer items-center gap-1.5 rounded-control border border-border bg-surface px-3.5 text-[13px] font-medium text-foreground transition-colors hover:bg-surface-muted",
                Style = !enabled ? "opacity:0.45;pointer-events:none;" : "opacity:1;pointer-events:auto;",
                OnClick = e => { _ = ImportDesignFileAsync(); },
                Children =
                [
                    ArcSpecialAiParts.Glyph(ProPlan ? AiMarks.Figma : ArcIcons.LayoutTemplate, "size-4 shrink-0 pointer-events-none"),
                    new Span(labels.Import)
                    {
                        Ref = _importLabelRef,
                        Style = _isCompact ? "display:none;" : "display:inline;",
                    },
                ],
            };
            inner.Attributes["type"] = "button";
            inner.Attributes["data-slot"] = "arc-design-to-code-import";
            return inner;
        });

        var mainLabelSurface = new DrawingSurface(_paintMainLabel)
        {
            Ref = _mainLabelSurfaceRef,
            Measure = _measureMainLabel,
            Class = "block h-5 pointer-events-none",
        };
        mainLabelSurface.Attributes["aria-hidden"] = "true";

        bool mainEnabled = running || hasSource;
        var mainBtn = _mainBtnRef.Render("run", mainEnabled, enabled =>
        {
            var inner = new UIButton
            {
                Disabled = !enabled,
                AriaLabel = _mainLabelEngine.Label,
                Class = "inline-flex h-9 shrink-0 cursor-pointer items-center justify-center rounded-control border px-3.5 text-[13px] font-medium transition-colors",
                Style =
                    $"background-color:{ArcSpecialAiParts.CssColor(IsRunning ? tokens.Surface : tokens.Accent)};" +
                    $"color:{ArcSpecialAiParts.CssColor(IsRunning ? tokens.Foreground : tokens.AccentForeground)};" +
                    $"border-color:{(IsRunning ? ArcSpecialAiParts.CssColor(tokens.Border) : "transparent")};" +
                    $"opacity:{(enabled ? "1" : "0.45")};pointer-events:{(enabled ? "auto" : "none")};",
                OnClick = _ =>
                {
                    StopAutoPlay();
                    if (IsRunning) Stop();
                    else Generate();
                },
                Children = [mainLabelSurface],
            };
            inner.Attributes["type"] = "button";
            inner.Attributes["data-slot"] = "arc-design-to-code-run";
            return inner;
        });

        var footer = new Div
        {
            Class = "flex min-h-[56px] shrink-0 items-center gap-2 border-t border-border bg-surface py-[10px] pl-[14px] pr-[10px]",
            Children = [statusSurface, importBtn, mainBtn],
        };
        footer.Attributes["data-slot"] = "arc-design-to-code-footer";

        var split = new Div
        {
            Ref = _splitRef,
            Class = "flex w-full min-w-0",
            Style = _isStacked ? "flex-direction:column;" : "flex-direction:row;",
            Children = [designPane, outputPane],
        };

        var announcer = new Div
        {
            Ref = _announcerRef,
            AriaLabel = _lastAnnouncement ?? string.Empty,
            Class = "sr-only",
        };
        announcer.Attributes["aria-live"] = "polite";
        announcer.Attributes["role"] = "status";

        var root = ArcSpecialAiParts.Style(
            new Div
            {
                Ref = _rootRef,
                AriaLabel = labels.Title,
                OnPointerDown = HandleRootPointerDown,
                OnKeyDown = HandleRootKeyDown,
                OnDragEnter = HandleFileDrag,
                OnDragOver = HandleFileDrag,
                OnDragLeave = _ => SetDragging(false),
                OnDrop = HandleFileDrop,
                Children = [widthProbe, split, footer, announcer],
            },
            "arc-design-to-code",
            "relative flex w-full flex-col overflow-hidden rounded-[20px] border border-border bg-surface text-foreground shadow-resting",
            Class,
            Rest);

        root.Attributes["data-phase"] = PhaseAttribute(_phase);
        root.Attributes["data-view"] = isCode ? "code" : "preview";
        root.Attributes["data-running"] = running ? "true" : "false";
        root.Attributes["data-empty"] = hasSource ? "false" : "true";
        root.Attributes["data-has-code"] = _code.Length > 0 ? "true" : "false";
        root.Attributes["data-error"] = _errorMessage is not null ? "true" : "false";
        root.Attributes["data-stacked"] = _isStacked ? "true" : "false";
        root.Attributes["data-compact"] = _isCompact ? "true" : "false";
        root.Attributes["data-narrow"] = _isNarrow ? "true" : "false";
        root.Attributes["data-dragging"] = _dragging ? "true" : "false";
        return root;
    }

    private static string PhaseAttribute(DesignToCodePhase phase) => phase switch
    {
        DesignToCodePhase.Empty => "empty",
        DesignToCodePhase.Ready => "ready",
        DesignToCodePhase.Analyzing => "analyzing",
        DesignToCodePhase.Writing => "writing",
        DesignToCodePhase.Done => "done",
        DesignToCodePhase.Stopped => "stopped",
        _ => "error",
    };
}
