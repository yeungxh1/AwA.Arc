using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Platform;
using AwAUI.Svg;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;
using UITextArea = AwAUI.UI.TextArea;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// AI image generation studio card ported 1:1 from official <c>TKCode.Arc.ImageGeneration</c> onto retained
/// <see cref="DrawingSurface"/>s driven by <see cref="UIClock"/> with zero per-frame DOM rebuilds:
/// prompt composer (<c>min-height: 85px</c>, Cmd/Ctrl+Enter to generate), collapsing model chips with SVG mark or
/// monogram and roving arrow-key navigation, aspect-ratio shape chips, width-locked stacked <c>Generate/Stop</c>
/// button, a 2 × 2 retained mosaic grid (5-level true-average pixel mosaic, center-first coarse fade-in, diagonal
/// stepped shimmer, progress ring pill, 1.02× hover zoom, 0.985× press scale, bounce-free 240 ms expand spring, and
/// left-to-right 2× upscale crispness sweep), empty-grid prompt suggestions, and a crossfading footer with
/// <c>Upscale</c>, <c>Vary</c>, and <c>Download</c>.
/// </summary>
public sealed partial class ImageGeneration : Component
{
    /// <summary>Number of images produced per batch.</summary>
    public const int BatchSize = 4;

    /// <summary>Card width below which aspect chips wrap onto a second row.</summary>
    public const double NarrowWidth = 420.0;

    /// <summary>Card width below which the footer stacks status above three equal action buttons.</summary>
    public const double StackWidth = 520.0;

    /// <summary>How long the Download button displays "Saved".</summary>
    public static readonly TimeSpan SavedDuration = TimeSpan.FromMilliseconds(1600);

    private static readonly TimeSpan s_frameInterval = TimeSpan.FromMilliseconds(16);

    private static readonly IReadOnlyList<ImageGenerationModel> s_noModels =
    [
        new("model", string.Empty) { Mark = ArcIcons.Sparkles },
    ];

    private static readonly IReadOnlyList<ImageGenerationAspect> s_defaultAspects =
    [
        ImageGenerationAspect.FromSize("1:1", "1:1", 1024, 1024),
        ImageGenerationAspect.FromSize("4:5", "4:5", 896, 1120),
        ImageGenerationAspect.FromSize("16:9", "16:9", 1344, 756),
    ];

    private readonly Ref<Element> _rootRef = new();
    private readonly Ref<Element> _promptRef = new();
    private readonly Ref<Element> _gridSurfaceRef = new();
    private readonly Ref<Element> _statusSurfaceRef = new();
    private readonly Ref<Element> _announcerRef = new();

    private readonly ImageGenerationGridEngine _grid = new();
    private readonly ImageGenerationStatusEngine _status = new();

    private ImageGenerationSimulation? _simulation;
    private bool _simulationExplicit;
    private ImageGenerationSimulation? _defaultSimulation;
    private string? _placeholder;

    // Interactive state (mutated only on discrete UI actions; never per-frame!)
    private string _promptValue = string.Empty;
    private bool _promptInitialized;
    private string? _lastPropPrompt;
    private string _selectedModelId = string.Empty;
    private string? _lastPropModelId;
    private string _selectedAspectId = string.Empty;
    private string? _lastPropAspectId;
    private ImageGenerationModel? _batchModel;
    private ImageGenerationAspect? _batchAspect;
    private ImageGenerationImage? _selectedImage;

    private bool _hasBatch;
    private bool _isGenerating;
    private bool _isExpanded;
    private bool _isUpscaling;
    private bool _stopped;
    private bool _simulated;
    private bool _autoBatch;
    private bool _touched;
    private bool _isSaved;
    private double _savedElapsed;
    private int _selected = -1;
    private int _batchNumber;
    private int _displayIndex;
    private int _attempt;
    private bool _gridFocused;
    private bool _isNarrow;
    private bool _isStacked;
    private string _lastAnnouncement = string.Empty;

    private CancellationTokenSource? _cts;
    private CancellationTokenSource? _upscaleCts;
    private IDisposable? _timer;
    private TimeSpan _lastClock;
    private bool _hasClock;
    private int _buildCount;
    private int _gridPaintVersion;
    private int _gridLayoutVersion;
    private int _statusPaintVersion;

    private ArcDesignTokens _tokens = ArcDesignTokens.Compute(ArcThemeState.Default);
    private ArcMotionLevel _effectiveMotionLevel = ArcMotionLevel.Full;

    private Func<DrawingSurfaceMeasureContext, Size>? _gridMeasureDelegate;
    private Action<DrawingSurfacePaintContext>? _gridPaintDelegate;
    private Func<DrawingSurfaceMeasureContext, Size>? _statusMeasureDelegate;
    private Action<DrawingSurfacePaintContext>? _statusPaintDelegate;
    private Action? _tickDelegate;

    // ---- Public API (100% backward-compatible + official TKCode.Arc extensions) ----

    /// <summary>Initial or controlled prompt text. When <see langword="null"/>, starts with the simulation's prompt if any.</summary>
    public string? Prompt { get; set; }

    /// <summary>Prompt textarea placeholder; defaults to <see cref="ImageGenerationLabels.Placeholder"/>.</summary>
    public string Placeholder
    {
        get => _placeholder ?? EffectiveLabels.Placeholder;
        set => _placeholder = value;
    }

    /// <summary>
    /// Built-in simulation played when <see cref="Generator"/> is <see langword="null"/>. Defaults to
    /// <see cref="ImageGenerationSimulation.CreateDefault"/>; set explicitly to <see langword="null"/> to disable the
    /// built-in simulation (leaving Generate unavailable unless <see cref="Generator"/> is supplied).
    /// </summary>
    public ImageGenerationSimulation? Simulation
    {
        get => _simulationExplicit ? _simulation : (_defaultSimulation ??= ImageGenerationSimulation.CreateDefault());
        set
        {
            _simulationExplicit = true;
            _simulation = value;
        }
    }

    /// <summary>Available models offered as chips; falls back to the simulation's models.</summary>
    public IReadOnlyList<ImageGenerationModel>? Models { get; set; }

    /// <summary>Initial or controlled selected model id.</summary>
    public string? SelectedModelId { get; set; }

    /// <summary>Available aspect ratios offered as chips; defaults to 1:1, 4:5, and 16:9.</summary>
    public IReadOnlyList<ImageGenerationAspect>? AspectRatios { get; set; }

    /// <summary>Initial or controlled selected aspect ratio id.</summary>
    public string? SelectedAspectId { get; set; }

    /// <summary>Quick starter prompt suggestions shown in the empty grid before the first batch.</summary>
    public IReadOnlyList<string>? Suggestions { get; set; }

    /// <summary>
    /// External per-tile image generator called once per tile in parallel for Generate, Vary, and Retry.
    /// Report progress through <see cref="ImageGenerationContext"/>; throw to mark the tile failed.
    /// </summary>
    public Func<ImageGenerationRequest, ImageGenerationContext, Task<ImageGenerationImage>>? Generator { get; set; }

    /// <summary>External upscaler invoked when the user clicks Upscale on the selected image.</summary>
    public Func<ImageGenerationImage, ImageGenerationContext, Task<ImageGenerationImage>>? Upscaler { get; set; }

    /// <summary>Localization and wording table; defaults to <see cref="ImageGenerationLabels.Default"/>.</summary>
    private ImageGenerationLabels? _labelsOverride;
    [System.Diagnostics.CodeAnalysis.AllowNull]
    public ImageGenerationLabels Labels
    {
        get => _labelsOverride ?? ImageGenerationLabels.FromLocalization(ArcLocalization.ResolveManager(this));
        set { _labelsOverride = value; }
    }

    /// <summary>Automatically runs an initial batch on mount and picks Image 1 when finished if untouched.</summary>
    public bool AutoGenerate { get; set; }

    /// <summary>Freezes all animations and simulation ticks cleanly with zero active timers.</summary>
    public bool IsPaused { get; set; }

    /// <summary>Optional per-instance motion level override (defaults to active <see cref="ArcThemeManager.MotionLevel"/>).</summary>
    public ArcMotionLevel? MotionLevelOverride { get; set; }

    /// <summary>Invoked when a batch completes (or a tile finishes in a batch) with the first finished image.</summary>
    public Action<ImageGenerationImage>? OnGenerated { get; set; }

    /// <summary>Invoked when the user selects a finished tile (or after an upscale completes on the selected tile).</summary>
    public Action<ImageGenerationImage>? OnSelectionChanged { get; set; }

    /// <summary>Invoked on every selection change including clearing selection (<c>Index == -1</c>, <c>Image == null</c>).</summary>
    public Action<ImageGenerationSelectionChangedEventArgs>? OnSelection { get; set; }

    /// <summary>Invoked when the user clicks Download.</summary>
    public Action<ImageGenerationImage>? OnDownloadRequested { get; set; }

    /// <summary>Invoked when the user clicks Download with the tile index and generated PNG file name.</summary>
    public Action<ImageGenerationDownloadEventArgs>? OnDownload { get; set; }

    /// <summary>Invoked when the user edits or picks a prompt.</summary>
    public Action<string>? OnPromptChanged { get; set; }

    /// <summary>Invoked when the user selects a model chip.</summary>
    public Action<string>? OnModelChanged { get; set; }

    /// <summary>Invoked when the user selects an aspect ratio chip.</summary>
    public Action<string>? OnAspectChanged { get; set; }

    /// <summary>Invoked on mount with this component instance.</summary>
    public Action<ImageGeneration>? OnReady { get; set; }

    /// <summary>Choose the classic four-tile grid or a large preview with a selectable filmstrip.</summary>
    public ImageGenerationLayout Layout { get; set; }

    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    // ---- Read-only state & telemetry ----

    /// <summary>Currently picked image (or the upscaled version once upscaled), or <see langword="null"/>.</summary>
    public ImageGenerationImage? SelectedImage => _selectedImage;

    /// <summary>Index of the picked tile (0–3), or -1.</summary>
    public int SelectedIndex => _selected;

    /// <summary>True while a generation batch or tile retry is actively running.</summary>
    public bool IsGenerating => _isGenerating;

    /// <summary>True while a tile is expanded to fill the 2 × 2 grid.</summary>
    public bool IsExpanded => _isExpanded;

    /// <summary>True while an upscale pass is running.</summary>
    public bool IsUpscaling => _isUpscaling;

    /// <summary>True during the brief "Saved" confirmation window after clicking Download.</summary>
    public bool IsSaved => _isSaved;

    /// <summary>True when the internal <see cref="UIClock"/> animation timer is scheduled.</summary>
    public bool IsLoopActive => _timer is not null;

    /// <summary>Number of times <see cref="Build"/> has executed (strictly constant across animation frames).</summary>
    public int BuildCount => _buildCount;

    /// <summary>Current composed footer status text.</summary>
    public string StatusText => _status.CurrentText;

    /// <summary>Most recent polite live-region announcement text.</summary>
    public string LastAnnouncement => _lastAnnouncement;

    /// <summary>Whether the built-in simulation handles generation.</summary>
    public bool UsesSimulation => Generator is null && Simulation is not null;

    /// <summary>Whether Generate has a generator or simulation available to run.</summary>
    public bool CanGenerate => Generator is not null || Simulation is not null;

    /// <summary>Effective model options.</summary>
    public IReadOnlyList<ImageGenerationModel> EffectiveModels =>
        Models is { Count: > 0 } models
            ? models
            : Simulation?.Models is { Count: > 0 } simModels
                ? simModels
                : s_noModels;

    /// <summary>Effective aspect ratio options.</summary>
    public IReadOnlyList<ImageGenerationAspect> EffectiveAspects =>
        AspectRatios is { Count: > 0 } aspects ? aspects : s_defaultAspects;

    /// <summary>Effective empty-grid starter prompt suggestions.</summary>
    public IReadOnlyList<string> EffectiveSuggestions =>
        Suggestions ?? Simulation?.Suggestions ?? [];

    /// <summary>Effective localization labels.</summary>
    public ImageGenerationLabels EffectiveLabels =>
        _labelsOverride ?? ImageGenerationLabels.ResolveCached(ArcLocalization.ResolveManager(this));

    /// <summary>Currently chosen model option.</summary>
    public ImageGenerationModel EffectiveModel => FindById(EffectiveModels, _selectedModelId, static m => m.Id);

    /// <summary>Currently chosen aspect ratio option.</summary>
    public ImageGenerationAspect EffectiveAspect => FindById(EffectiveAspects, _selectedAspectId, static a => a.Id);

    /// <summary>Current prompt string in the editor.</summary>
    public string CurrentPrompt => _promptValue;

    internal ImageGenerationGridEngine GridEngine => _grid;

    // ---- Lifecycle ----

    protected override void OnMount()
    {
        _tokens = ArcThemeManager.PeekTokens();
        _effectiveMotionLevel = ResolveMotionLevel();
        EnsureInitialized();
        SyncStatusText();
        if (AutoGenerate && CanGenerate && !_hasBatch && !string.IsNullOrWhiteSpace(_promptValue))
        {
            StartBatch(variationOf: null, auto: true);
        }
        UpdateLoop();
        OnReady?.Invoke(this);
    }

    protected override void OnUnmount()
    {
        StopLoop();
        _cts?.Cancel();
        _cts?.Dispose();
        _cts = null;
        _upscaleCts?.Cancel();
        _upscaleCts?.Dispose();
        _upscaleCts = null;
    }

    // ---- Imperative public controls ----

    /// <summary>Starts a batch of four images from the current prompt, model, and aspect ratio.</summary>
    public void Generate() => StartBatch(variationOf: null, auto: false);

    /// <summary>Stops the active batch; unfinished tiles transition to <see cref="ImageGenerationTileState.Stopped"/> and can be retried.</summary>
    public void Stop()
    {
        if (!_isGenerating)
        {
            return;
        }
        _cts?.Cancel();
        foreach (var tile in _grid.Tiles)
        {
            if (tile.State == ImageGenerationTileState.Running)
            {
                tile.Halt();
            }
        }
        _stopped = true;
        _isGenerating = false;
        Announce(EffectiveLabels.StoppedStatus(CountState(ImageGenerationTileState.Done), BatchSize));
        SyncStatusText();
        InvalidateGridPaint();
        Invalidate();
        UpdateLoop();
    }

    /// <summary>Closes the expanded image (cancelling an active upscale) and returns to the 2 × 2 grid.</summary>
    public void Close()
    {
        if (!_isExpanded)
        {
            return;
        }
        _upscaleCts?.Cancel();
        if (_selected >= 0 && _selected < _grid.Tiles.Count && _isUpscaling)
        {
            _grid.Tiles[_selected].CancelUpscale();
        }
        _isUpscaling = false;
        _isExpanded = false;
        _grid.Collapse(_effectiveMotionLevel);
        SyncStatusText();
        InvalidateGridPaint();
        Invalidate();
        UpdateLoop();
    }

    /// <summary>Starts a fresh 4-tile variation batch seeded from the currently selected image.</summary>
    public void Vary()
    {
        if (_selectedImage is { } image && !_isGenerating && !_isUpscaling)
        {
            StartBatch(variationOf: image, auto: false);
        }
    }

    /// <summary>Expands the selected tile over the grid and runs the 2× upscale sweep.</summary>
    public void Upscale()
    {
        if (_selected < 0 || _selected >= _grid.Tiles.Count || _isUpscaling)
        {
            return;
        }
        var tile = _grid.Tiles[_selected];
        if (tile.Image is not { } image)
        {
            return;
        }
        _touched = true;
        if (Layout == ImageGenerationLayout.Grid)
        {
            _grid.Expand(_selected, _effectiveMotionLevel);
            _isExpanded = true;
        }
        if (tile.IsUpscaled)
        {
            SyncStatusText();
            InvalidateGridPaint();
            Invalidate();
            UpdateLoop();
            return;
        }

        _upscaleCts?.Cancel();
        var cts = _upscaleCts = new CancellationTokenSource();
        _isUpscaling = true;
        int number = tile.Index + 1;

        if (Upscaler is null && Simulation is { } sim)
        {
            tile.BeginSimulatedUpscale(image, sim);
            Announce(EffectiveLabels.UpscalingStatus(number));
            SyncStatusText();
            InvalidateGridPaint();
            Invalidate();
            UpdateLoop();
            return;
        }

        tile.BeginUpscale();
        Announce(EffectiveLabels.UpscalingStatus(number));
        SyncStatusText();
        InvalidateGridPaint();
        Invalidate();
        UpdateLoop();

        var upscaler = Upscaler ?? (static (img, _) => Task.FromResult(img with { IsUpscaled = true }));
        _ = RunExternalUpscaleAsync(tile, image, upscaler, cts);
    }

    /// <summary>Optional asynchronous storage integration. Returning false skips the Saved confirmation.</summary>
    public Func<ImageGenerationDownloadEventArgs, Task<bool>>? SaveAsync { get; set; }

    /// <summary>Triggers download callbacks for the selected image and flashes the "Saved" confirmation for 1.6 s.</summary>
    public void Download()
    {
        if (_selected < 0 || _selected >= _grid.Tiles.Count)
        {
            return;
        }
        var image = _grid.Tiles[_selected].Image;
        if (image is null)
        {
            return;
        }
        _touched = true;
        string fileName = FileName(_promptValue, _selected + 1, image.Width, image.Height);
        OnDownloadRequested?.Invoke(image);
        var request = new ImageGenerationDownloadEventArgs(image, _selected, fileName);
        OnDownload?.Invoke(request);
        if (SaveAsync is { } save)
        {
            _ = SaveImageAsync(request, save);
            return;
        }
        ConfirmDownload(request);
    }

    private async Task SaveImageAsync(ImageGenerationDownloadEventArgs request, Func<ImageGenerationDownloadEventArgs, Task<bool>> save)
    {
        try
        {
            if (await save(request) && IsMounted && ReferenceEquals(request.Image, _selectedImage))
                ConfirmDownload(request);
        }
        catch (OperationCanceledException) { }
        catch (Exception)
        {
            if (IsMounted) Announce(EffectiveLabels.Failed);
        }
    }

    private void ConfirmDownload(ImageGenerationDownloadEventArgs request)
    {
        Announce(EffectiveLabels.Downloaded(request.Index + 1));

        _isSaved = true;
        _savedElapsed = 0.0;
        Invalidate();
        UpdateLoop();
    }

    /// <summary>Selects a finished tile (0–3) or clears selection (-1).</summary>
    public void SelectTile(int index)
    {
        _touched = true;
        SelectCore(index);
    }

    /// <summary>Retries a failed or stopped tile (0–3).</summary>
    public void RetryTile(int index)
    {
        if ((uint)index >= (uint)_grid.Tiles.Count)
        {
            return;
        }
        var tile = _grid.Tiles[index];
        if (tile.State is ImageGenerationTileState.Failed or ImageGenerationTileState.Stopped)
        {
            _touched = true;
            RetryCore(tile);
        }
    }

    /// <summary>
    /// Advances all tile mosaics, springs, shimmer, upscale sweeps, status crossfades, and saved countdown
    /// deterministically by <paramref name="seconds"/> without per-frame DOM rebuilds.
    /// </summary>
    public bool Advance(double seconds)
    {
        double dt = Math.Clamp(seconds, 0.0, 0.1);
        if (dt <= 0.0)
        {
            return NeedsFrames();
        }

        bool gridActive = _grid.Advance(
            dt,
            _effectiveMotionLevel,
            _selected,
            out bool layoutChanged,
            out int finishedTileMask,
            out int upscaledTileIndex,
            out ImageGenerationImage? upscaledImage);

        bool statusActive = _status.Advance(dt, _effectiveMotionLevel);
        bool structuralChange = false;

        // Handle tiles that completed during this deterministic tick
        if (finishedTileMask != 0)
        {
            structuralChange |= HandleTilesSettled();
        }

        // Handle simulated upscale completion
        if (upscaledTileIndex >= 0 && upscaledImage is not null)
        {
            _isUpscaling = false;
            Announce(EffectiveLabels.UpscaledStatus(upscaledTileIndex + 1, upscaledImage.Width, upscaledImage.Height));
            if (_selected == upscaledTileIndex)
            {
                _selectedImage = upscaledImage;
                OnSelectionChanged?.Invoke(upscaledImage);
                OnSelection?.Invoke(new ImageGenerationSelectionChangedEventArgs(upscaledImage, upscaledTileIndex));
            }
            SyncStatusText();
            structuralChange = true;
        }

        // Saved badge countdown (1.6 s)
        if (_isSaved)
        {
            _savedElapsed += dt;
            if (_savedElapsed >= SavedDuration.TotalSeconds)
            {
                _isSaved = false;
                _savedElapsed = 0.0;
                structuralChange = true;
            }
        }

        if (layoutChanged)
        {
            InvalidateGridLayout();
        }
        else if (gridActive || finishedTileMask != 0 || upscaledTileIndex >= 0)
        {
            InvalidateGridPaint();
        }

        if (statusActive)
        {
            InvalidateStatusPaint();
        }

        if (structuralChange && IsMounted)
        {
            Invalidate();
        }

        return !IsPaused && NeedsFrames();
    }

    /// <summary>
    /// Builds a deterministic download filename from up to 6 ASCII words of <paramref name="prompt"/>,
    /// the 1-based image number, and its pixel dimensions (e.g. <c>"a-quiet-mountain-lake-at-golden-2-1024x1024.png"</c>).
    /// Mirrors official <c>TKCode.Arc.ImageGeneration.FileName</c> 1:1.
    /// </summary>
    public static string FileName(string? prompt, int number, int width, int height)
    {
        var slug = new StringBuilder();
        int words = 0;
        bool gap = false;
        string raw = (prompt ?? string.Empty).ToLowerInvariant();
        for (int i = 0; i < raw.Length; i++)
        {
            char c = raw[i];
            if (char.IsAsciiLetterOrDigit(c))
            {
                if (gap && slug.Length > 0)
                {
                    if (++words >= 6)
                    {
                        break;
                    }
                    slug.Append('-');
                }
                gap = false;
                slug.Append(c);
            }
            else
            {
                gap = true;
            }
        }
        string stem = slug.Length > 0 ? slug.ToString() : "image";
        return FormattableString.Invariant($"{stem}-{number}-{width}x{height}.png");
    }

    // ---- Build ----

    protected override Node Build()
    {
        _buildCount++;
        _ = _labelsOverride is null ? ImageGenerationLabels.ResolveCached(ArcLocalization.ResolveManager(this)) : null;
        ArcDesignTokens tokens = ArcThemeManager.Tokens;
        ArcMotionLevel motionLevel = MotionLevelOverride ?? ArcThemeManager.MotionLevel;
        _tokens = tokens;
        _effectiveMotionLevel = motionLevel;

        EnsureInitialized();
        SyncExternalProps();
        SyncStatusText();

        _gridPaintVersion++;
        _statusPaintVersion++;

        if (IsMounted)
        {
            UpdateLoop();
        }

        var labels = EffectiveLabels;
        var models = EffectiveModels;
        var aspects = EffectiveAspects;
        var activeModel = EffectiveModel;
        var activeAspect = EffectiveAspect;
        var pickedTile = _selected >= 0 && _selected < _grid.Tiles.Count ? _grid.Tiles[_selected] : null;
        bool hasPickedImage = pickedTile?.Image is not null;

        // 1. Prompt Textarea (85px min-height = 3 lines of prompt + padding/border)
        var promptArea = new UITextArea
        {
            Ref = _promptRef,
            Value = _promptValue,
            Placeholder = Placeholder,
            Role = Role.TextBox,
            AriaLabel = labels.Prompt,
            Style = "min-height: 85px; resize: none;",
            Class = "w-full rounded-control border border-border bg-background px-3 py-2.5 text-sm leading-[1.4] text-foreground placeholder:text-muted outline-none transition-colors hover:border-border-strong focus-visible:border-border-strong focus-visible:ring-2 focus-visible:ring-focus-ring",
            OnInput = e =>
            {
                _touched = true;
                if (!string.Equals(_promptValue, e.Value, StringComparison.Ordinal))
                {
                    _promptValue = e.Value;
                    OnPromptChanged?.Invoke(e.Value);
                    Invalidate();
                }
            },
            OnKeyDown = e =>
            {
                _touched = true;
                if (e.PhysicalKey == PhysicalKey.Enter && (e.Modifiers & (KeyModifiers.Control | KeyModifiers.Meta)) != 0)
                {
                    e.PreventDefault();
                    if (!_isGenerating)
                    {
                        Generate();
                    }
                }
            },
        };
        promptArea.Attributes["data-slot"] = "arc-image-generation-prompt";

        // 2. Model chips (collapsing radio group: unselected shows 16px mark/monogram; chosen expands its name)
        var modelChips = new NodeList(models.Count);
        for (int i = 0; i < models.Count; i++)
        {
            int idx = i;
            var model = models[i];
            bool active = string.Equals(model.Id, activeModel.Id, StringComparison.Ordinal);
            string monogram = model.Name.Length > 0 ? model.Name[..1].ToUpperInvariant() : "?";

            var chipChildren = new NodeList(2);
            if (model.Mark is { } mark)
            {
                chipChildren.Add(ArcSpecialAiParts.Glyph(mark, "size-4 shrink-0 pointer-events-none"));
            }
            else
            {
                chipChildren.Add(new UIText(monogram)
                {
                    Class = "inline-flex w-4 items-center justify-center text-xs font-medium",
                });
            }

            if (active && !string.IsNullOrEmpty(model.Name))
            {
                chipChildren.Add(new UIText(model.Name)
                {
                    Class = Layout == ImageGenerationLayout.Filmstrip ? "text-xs font-medium whitespace-nowrap" : "ml-1.5 text-[13px] font-medium whitespace-nowrap",
                });
            }

            var chip = new UIButton
            {
                Key = "model-" + model.Id,
                Role = Role.Radio,
                TabIndex = active ? 0 : -1,
                AriaLabel = model.Name,
                Class = ArcSpecialAiParts.Cn(
                    "inline-flex h-8 items-center rounded-pill border px-2.5 text-[13px] cursor-pointer select-none outline-none transition-colors focus-visible:ring-2 focus-visible:ring-focus-ring",
                    active
                        ? "border-border-strong bg-surface-muted text-foreground"
                        : "border-border bg-transparent text-secondary hover:bg-surface-muted hover:text-foreground"),
                OnClick = _ => PickModel(model.Id),
                OnKeyDown = e => HandleChipGroupKey(e, idx, models.Count, next => PickModel(models[next].Id)),
                Children = chipChildren,
            };
            if (Layout == ImageGenerationLayout.Filmstrip) chip.Class = FilmChipClass(active);
            chip.Attributes["type"] = "button";
            chip.Attributes["aria-checked"] = active ? "true" : "false";
            chip.Attributes["title"] = model.Name;
            chip.Attributes["data-slot"] = "arc-image-generation-model";
            chip.Attributes["data-selected"] = active ? "true" : "false";
            modelChips.Add(chip);
        }

        var modelsGroup = new Div
        {
            Role = Role.Group,
            AriaLabel = labels.Models,
            Class = "flex items-center gap-1",
            Children = modelChips,
        };
        modelsGroup.Attributes["data-slot"] = "arc-image-generation-models";

        // 3. Aspect chips (radio group with 12px miniature aspect outline + label)
        var aspectChips = new NodeList(aspects.Count);
        for (int i = 0; i < aspects.Count; i++)
        {
            int idx = i;
            var aspect = aspects[i];
            bool active = string.Equals(aspect.Id, activeAspect.Id, StringComparison.Ordinal);
            double hOverW = aspect.HeightOverWidth;
            float shapeSize = ImageGenerationTokens.ShapeSize;
            float shapeW = MathF.Max(shapeSize / 3f, MathF.Round((float)(hOverW > 1.0 ? shapeSize / hOverW : shapeSize)));
            float shapeH = MathF.Max(shapeSize / 3f, MathF.Round((float)(hOverW > 1.0 ? shapeSize : shapeSize * hOverW)));

            var shapeBox = new Div
            {
                Class = "shrink-0 rounded-[2px] border-[1.5px] border-current",
                Style = FormattableString.Invariant($"width: {shapeW:0}px; height: {shapeH:0}px;"),
            };
            shapeBox.Attributes["aria-hidden"] = "true";

            var chip = new UIButton
            {
                Key = "aspect-" + aspect.Id,
                Role = Role.Radio,
                TabIndex = active ? 0 : -1,
                AriaLabel = aspect.Label,
                Class = ArcSpecialAiParts.Cn(
                    "inline-flex h-8 items-center gap-1.5 rounded-pill border px-2.5 text-[13px] font-medium tabular-nums cursor-pointer select-none outline-none transition-colors focus-visible:ring-2 focus-visible:ring-focus-ring",
                    active
                        ? "border-border-strong bg-surface-muted text-foreground"
                        : "border-border bg-transparent text-secondary hover:bg-surface-muted hover:text-foreground"),
                OnClick = _ => PickAspect(aspect.Id),
                OnKeyDown = e => HandleChipGroupKey(e, idx, aspects.Count, next => PickAspect(aspects[next].Id)),
                Children = [shapeBox, new UIText(aspect.Label)],
            };
            if (Layout == ImageGenerationLayout.Filmstrip) chip.Class = FilmChipClass(active, aspect: true);
            chip.Attributes["type"] = "button";
            chip.Attributes["aria-checked"] = active ? "true" : "false";
            chip.Attributes["data-slot"] = "arc-image-generation-aspect";
            chip.Attributes["data-selected"] = active ? "true" : "false";
            aspectChips.Add(chip);
        }

        var aspectsGroup = new Div
        {
            Role = Role.Group,
            AriaLabel = labels.AspectRatios,
            Class = _isNarrow ? "flex items-center gap-1 basis-full order-3 mt-1" : "flex items-center gap-1 ml-1",
            Children = aspectChips,
        };
        aspectsGroup.Attributes["data-slot"] = "arc-image-generation-aspects";

        // 4. Generate / Stop primary button with stacked faces (zero width jitter!)
        bool generateEnabled = _isGenerating || (CanGenerate && !string.IsNullOrWhiteSpace(_promptValue));
        int genFaceIdx = _isGenerating ? 1 : 0;
        var generateBtn = new UIButton
        {
            Disabled = !generateEnabled,
            AriaLabel = _isGenerating ? labels.Stop : labels.Generate,
            Class = "ml-auto inline-flex h-8 items-center justify-center rounded-pill bg-accent px-3.5 text-[13px] font-medium text-accent-foreground cursor-pointer select-none outline-none transition-opacity disabled:opacity-50 disabled:cursor-default focus-visible:ring-2 focus-visible:ring-focus-ring",
            OnClick = _ =>
            {
                _touched = true;
                if (_isGenerating) Stop();
                else Generate();
            },
            Children =
            [
                BuildStackedFaces(
                    genFaceIdx,
                    motionLevel,
                    (ArcIcons.Sparkles, labels.Generate),
                    (ArcIcons.Square, labels.Stop)),
            ],
        };
        generateBtn.Attributes["type"] = "button";
        generateBtn.Attributes["data-slot"] = "arc-image-generation-generate";

        var controlsRow = new Div
        {
            Class = "flex flex-wrap items-center gap-1.5",
            Children = [modelsGroup, aspectsGroup, generateBtn],
        };
        controlsRow.Attributes["data-slot"] = "arc-image-generation-controls";

        if (Layout == ImageGenerationLayout.Filmstrip)
        {
            return BuildFilmstrip(promptArea, modelsGroup, aspectsGroup, generateBtn);
        }

        // 5. Retained 2 x 2 Mosaic Grid DrawingSurface (+ empty suggestions overlay + expanded close button)
        _gridMeasureDelegate ??= MeasureGridSurface;
        _gridPaintDelegate ??= PaintGridSurface;

        var gridSurface = new DrawingSurface(_gridPaintDelegate)
        {
            Ref = _gridSurfaceRef,
            Measure = _gridMeasureDelegate,
            ClipToBounds = false,
            PaintVersion = _gridPaintVersion,
            LayoutVersion = _gridLayoutVersion,
            TabIndex = _hasBatch ? 0 : -1,
            Role = Role.Image,
            AriaLabel = ComposeGridAccessibleName(),
            Class = "block w-full select-none outline-none cursor-pointer",
            OnPointerMove = OnGridPointerMove,
            OnPointerLeave = OnGridPointerLeave,
            OnPointerDown = OnGridPointerDown,
            OnPointerUp = OnGridPointerUp,
            OnFocus = _ =>
            {
                _gridFocused = true;
                if (_grid.FocusedTile < 0)
                {
                    _grid.FocusedTile = _selected >= 0 ? _selected : 0;
                }
                InvalidateGridPaint();
            },
            OnBlur = _ =>
            {
                _gridFocused = false;
                InvalidateGridPaint();
            },
            OnKeyDown = OnGridKeyDown,
            OnContentBoxChanged = (box, _) => UpdateResponsiveBreakpoints(box.Width),
        };
        gridSurface.Attributes["data-slot"] = "arc-image-generation-canvas";

        var gridChildren = new NodeList(3) { gridSurface };

        // Empty-grid prompt suggestions overlay (visible only before the first batch)
        var suggestions = EffectiveSuggestions;
        if (!_hasBatch && suggestions.Count > 0)
        {
            var suggestionNodes = new NodeList(suggestions.Count + 1)
            {
                new UIText(labels.Suggestions)
                {
                    Class = "text-xs text-muted text-center",
                },
            };

            for (int i = 0; i < suggestions.Count; i++)
            {
                string text = suggestions[i];
                var sugBtn = new UIButton
                {
                    Key = "sug-" + i.ToString(CultureInfo.InvariantCulture),
                    AriaLabel = text,
                    Class = "max-w-full h-8 inline-flex items-center justify-center rounded-pill border border-border bg-surface px-3.5 text-[13px] text-secondary hover:bg-surface-muted hover:text-foreground transition-colors cursor-pointer select-none outline-none focus-visible:ring-2 focus-visible:ring-focus-ring overflow-hidden text-ellipsis whitespace-nowrap",
                    OnClick = _ =>
                    {
                        _touched = true;
                        _promptValue = text;
                        OnPromptChanged?.Invoke(text);
                        StartBatch(variationOf: null, auto: false);
                    },
                    Children = [new UIText(text) { Class = "truncate" }],
                };
                sugBtn.Attributes["type"] = "button";
                sugBtn.Attributes["data-slot"] = "arc-image-generation-suggestion";
                suggestionNodes.Add(sugBtn);
            }

            var overlay = new Div
            {
                Class = "absolute inset-0 flex flex-col items-center justify-center gap-2 p-4",
                Children = suggestionNodes,
            };
            overlay.Attributes["data-slot"] = "arc-image-generation-suggestions";
            gridChildren.Add(overlay);
        }

        // Top-left Close button when expanded
        if (_isExpanded)
        {
            var closeBtn = new UIButton
            {
                AriaLabel = labels.Close,
                Class = "absolute top-2 left-2 z-10 inline-flex h-8 w-8 items-center justify-center rounded-pill border border-border bg-surface/90 text-foreground shadow-resting hover:bg-surface-muted transition-colors cursor-pointer select-none outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                OnClick = _ => Close(),
                Children = [ArcSpecialAiParts.Glyph(ArcIcons.Minimize2, "size-4 shrink-0 pointer-events-none")],
            };
            closeBtn.Attributes["type"] = "button";
            closeBtn.Attributes["title"] = labels.Close;
            closeBtn.Attributes["data-slot"] = "arc-image-generation-close";
            gridChildren.Add(closeBtn);
        }

        var gridHost = new Div
        {
            Class = "relative w-full",
            Children = gridChildren,
        };
        gridHost.Attributes["data-slot"] = "arc-image-generation-grid";

        // 6. Footer: retained crossfading status surface + 3 equal action buttons (Upscale, Vary, Download)
        _statusMeasureDelegate ??= MeasureStatusSurface;
        _statusPaintDelegate ??= PaintStatusSurface;

        var statusSurface = new DrawingSurface(_statusPaintDelegate)
        {
            Ref = _statusSurfaceRef,
            Measure = _statusMeasureDelegate,
            ClipToBounds = false,
            PaintVersion = _statusPaintVersion,
            AriaLabel = _status.CurrentText,
            Class = "block min-w-0 flex-1",
        };
        statusSurface.Attributes["data-slot"] = "arc-image-generation-status";
        statusSurface.Attributes["data-status-text"] = _status.CurrentText;

        int upscaleFaceIdx = _isUpscaling ? 1 : (pickedTile?.IsUpscaled == true ? 2 : 0);
        bool upscaleEnabled = hasPickedImage && !_isUpscaling && !(_isExpanded && pickedTile?.IsUpscaled == true);
        var upscaleBtn = new UIButton
        {
            Disabled = !upscaleEnabled,
            AriaLabel = upscaleFaceIdx == 1 ? labels.Upscaling : (upscaleFaceIdx == 2 ? labels.Upscaled : labels.Upscale),
            Class = "inline-flex h-8 items-center justify-center rounded-pill border border-border bg-surface px-3 text-[13px] font-medium text-foreground hover:bg-surface-muted transition-colors cursor-pointer select-none outline-none disabled:opacity-50 disabled:cursor-default focus-visible:ring-2 focus-visible:ring-focus-ring",
            OnClick = _ => Upscale(),
            Children =
            [
                BuildStackedFaces(
                    upscaleFaceIdx,
                    motionLevel,
                    (ArcIcons.Maximize2, labels.Upscale),
                    (ArcIcons.Maximize2, labels.Upscaling),
                    (ArcIcons.Check, labels.Upscaled)),
            ],
        };
        upscaleBtn.Attributes["type"] = "button";
        upscaleBtn.Attributes["data-slot"] = "arc-image-generation-upscale";

        bool varyEnabled = hasPickedImage && !_isGenerating && !_isUpscaling;
        var varyBtn = new UIButton
        {
            Disabled = !varyEnabled,
            AriaLabel = labels.Vary,
            Class = "inline-flex h-8 items-center justify-center rounded-pill border border-border bg-surface px-3 text-[13px] font-medium text-foreground hover:bg-surface-muted transition-colors cursor-pointer select-none outline-none disabled:opacity-50 disabled:cursor-default focus-visible:ring-2 focus-visible:ring-focus-ring",
            OnClick = _ => Vary(),
            Children =
            [
                BuildStackedFaces(0, motionLevel, (ArcIcons.RefreshCw, labels.Vary)),
            ],
        };
        varyBtn.Attributes["type"] = "button";
        varyBtn.Attributes["data-slot"] = "arc-image-generation-vary";

        bool downloadEnabled = hasPickedImage && !_isUpscaling;
        int downloadFaceIdx = _isSaved ? 1 : 0;
        var downloadBtn = new UIButton
        {
            Disabled = !downloadEnabled,
            AriaLabel = _isSaved ? labels.Saved : labels.Download,
            Class = "inline-flex h-8 items-center justify-center rounded-pill border border-border bg-surface px-3 text-[13px] font-medium text-foreground hover:bg-surface-muted transition-colors cursor-pointer select-none outline-none disabled:opacity-50 disabled:cursor-default focus-visible:ring-2 focus-visible:ring-focus-ring",
            OnClick = _ => Download(),
            Children =
            [
                BuildStackedFaces(
                    downloadFaceIdx,
                    motionLevel,
                    (ArcIcons.Download, labels.Download),
                    (ArcIcons.Check, labels.Saved)),
            ],
        };
        downloadBtn.Attributes["type"] = "button";
        downloadBtn.Attributes["data-slot"] = "arc-image-generation-download";

        var actionsGrid = new Div
        {
            Class = _isStacked
                ? "grid grid-cols-3 gap-2 w-full"
                : "grid grid-cols-3 gap-2 shrink-0",
            Children = [upscaleBtn, varyBtn, downloadBtn],
        };
        actionsGrid.Attributes["data-slot"] = "arc-image-generation-actions";

        var footer = new Div
        {
            Class = _isStacked
                ? "flex flex-col gap-2 min-h-[36px]"
                : "flex items-center justify-between gap-3 min-h-[36px]",
            Children = [statusSurface, actionsGrid],
        };
        footer.Attributes["data-slot"] = "arc-image-generation-footer";

        // 7. Polite live-region announcer (screen readers)
        var announcer = new Div
        {
            Ref = _announcerRef,
            Role = Role.Status,
            Class = "sr-only",
            Children = [new UIText(_lastAnnouncement)],
        };
        announcer.Attributes["aria-live"] = "polite";
        announcer.Attributes["data-slot"] = "arc-image-generation-announcer";

        var root = new Div
        {
            Ref = _rootRef,
            OnKeyDown = e =>
            {
                _touched = true;
                if (e.PhysicalKey == PhysicalKey.Escape && _isExpanded)
                {
                    e.PreventDefault();
                    Close();
                }
            },
            Children = [promptArea, controlsRow, gridHost, footer, announcer],
        };
        root.Attributes["data-generating"] = _isGenerating ? "true" : "false";
        root.Attributes["data-expanded"] = _isExpanded ? "true" : "false";
        root.Attributes["data-narrow"] = _isNarrow ? "true" : "false";
        root.Attributes["data-stacked"] = _isStacked ? "true" : "false";

        return ArcSpecialAiParts.Style(
            root,
            "arc-image-generation",
            "flex w-full max-w-[640px] flex-col gap-3 rounded-[20px] border border-border bg-surface p-4 text-foreground shadow-resting",
            Class,
            Rest);
    }

    private static Node BuildStackedFaces(int activeIndex, ArcMotionLevel motionLevel, params ReadOnlySpan<(SvgDocument Icon, string Text)> faces)
    {
        var children = new NodeList(faces.Length);
        string transitionClass = motionLevel == ArcMotionLevel.Off ? "" : "transition-opacity duration-150";
        for (int i = 0; i < faces.Length; i++)
        {
            bool shown = i == activeIndex;
            var face = new Div
            {
                Key = "face-" + i.ToString(CultureInfo.InvariantCulture),
                Class = ArcSpecialAiParts.Cn(
                    "col-start-1 row-start-1 inline-flex items-center justify-center gap-1.5 whitespace-nowrap pointer-events-none",
                    transitionClass,
                    shown ? "opacity-100" : "opacity-0"),
                Children =
                [
                    ArcSpecialAiParts.Glyph(faces[i].Icon, "size-4 shrink-0 pointer-events-none"),
                    new UIText(faces[i].Text),
                ],
            };
            face.Attributes["aria-hidden"] = shown ? "false" : "true";
            children.Add(face);
        }
        return new Div
        {
            Class = "inline-grid items-center justify-items-center",
            Children = children,
        };
    }

    // ---- Internal state & batch orchestration ----

    private void EnsureInitialized()
    {
        if (!_promptInitialized)
        {
            _promptInitialized = true;
            _lastPropPrompt = Prompt;
            _promptValue = Prompt ?? Simulation?.Prompt ?? string.Empty;

            var models = EffectiveModels;
            _lastPropModelId = SelectedModelId;
            _selectedModelId = !string.IsNullOrEmpty(SelectedModelId) ? SelectedModelId : models[0].Id;

            var aspects = EffectiveAspects;
            _lastPropAspectId = SelectedAspectId;
            _selectedAspectId = !string.IsNullOrEmpty(SelectedAspectId) ? SelectedAspectId : aspects[0].Id;

            double ratio = EffectiveAspect.HeightOverWidth;
            _grid.SetRatio(ratio, animate: false, _effectiveMotionLevel);
            foreach (var tile in _grid.Tiles)
            {
                tile.Reset(ratio);
            }
        }
    }

    private void SyncExternalProps()
    {
        if (!string.Equals(Prompt, _lastPropPrompt, StringComparison.Ordinal))
        {
            _lastPropPrompt = Prompt;
            if (Prompt is not null)
            {
                _promptValue = Prompt;
            }
        }
        if (!string.Equals(SelectedModelId, _lastPropModelId, StringComparison.Ordinal))
        {
            _lastPropModelId = SelectedModelId;
            if (!string.IsNullOrEmpty(SelectedModelId))
            {
                _selectedModelId = SelectedModelId;
            }
        }
        if (!string.Equals(SelectedAspectId, _lastPropAspectId, StringComparison.Ordinal))
        {
            _lastPropAspectId = SelectedAspectId;
            if (!string.IsNullOrEmpty(SelectedAspectId))
            {
                ApplyAspectSelection(SelectedAspectId, notify: false);
            }
        }
    }

    private void PickModel(string modelId)
    {
        _touched = true;
        if (string.Equals(_selectedModelId, modelId, StringComparison.Ordinal))
        {
            return;
        }
        _selectedModelId = modelId;
        OnModelChanged?.Invoke(modelId);
        Invalidate();
    }

    private void PickAspect(string aspectId)
    {
        _touched = true;
        ApplyAspectSelection(aspectId, notify: true);
    }

    private void ApplyAspectSelection(string aspectId, bool notify)
    {
        if (string.Equals(_selectedAspectId, aspectId, StringComparison.Ordinal))
        {
            return;
        }
        _selectedAspectId = aspectId;
        if (!_hasBatch)
        {
            double ratio = EffectiveAspect.HeightOverWidth;
            _grid.SetRatio(ratio, animate: true, _effectiveMotionLevel);
            foreach (var tile in _grid.Tiles)
            {
                tile.Reset(ratio);
            }
            _gridLayoutVersion++;
            InvalidateGridLayout();
            UpdateLoop();
        }
        if (notify)
        {
            OnAspectChanged?.Invoke(aspectId);
            Invalidate();
        }
    }

    private static void HandleChipGroupKey(KeyEvent e, int index, int count, Action<int> select)
    {
        if (count <= 1 || e.Modifiers != KeyModifiers.None)
        {
            return;
        }
        int next = e.PhysicalKey switch
        {
            PhysicalKey.ArrowRight or PhysicalKey.ArrowDown => (index + 1) % count,
            PhysicalKey.ArrowLeft or PhysicalKey.ArrowUp => (index - 1 + count) % count,
            PhysicalKey.Home => 0,
            PhysicalKey.End => count - 1,
            _ => -1,
        };
        if (next >= 0 && next != index)
        {
            e.PreventDefault();
            select(next);
        }
    }

    private void StartBatch(ImageGenerationImage? variationOf, bool auto)
    {
        if (!CanGenerate)
        {
            return;
        }
        string prompt = _promptValue.Trim();
        if (prompt.Length == 0)
        {
            return;
        }

        _cts?.Cancel();
        _cts?.Dispose();
        _cts = new CancellationTokenSource();
        _upscaleCts?.Cancel();
        _upscaleCts?.Dispose();
        _upscaleCts = null;
        _isUpscaling = false;

        if (_isExpanded)
        {
            _grid.Collapse(_effectiveMotionLevel);
            _isExpanded = false;
        }

        _displayIndex = 0;
        _isSaved = false;
        SelectCore(-1, invalidateDom: false);

        var aspect = EffectiveAspect;
        var model = EffectiveModel;
        _batchAspect = aspect;
        _batchModel = model;
        _hasBatch = true;
        _stopped = false;
        _simulated = UsesSimulation;
        _autoBatch = auto;
        _isGenerating = true;

        double ratio = aspect.HeightOverWidth;
        _grid.SetRatio(ratio, animate: true, _effectiveMotionLevel);
        _gridLayoutVersion++;

        var token = _cts.Token;
        bool useBuiltInSim = Generator is null && Simulation is not null;
        var sim = Simulation;

        for (int i = 0; i < _grid.Tiles.Count; i++)
        {
            var tile = _grid.Tiles[i];
            var request = new ImageGenerationRequest
            {
                Prompt = prompt,
                Model = model,
                Aspect = aspect,
                Index = i,
                VariationOf = variationOf,
                Batch = _batchNumber,
            };
            int runId = ++_attempt;
            if (useBuiltInSim && sim is not null)
            {
                tile.BeginSimulated(runId, request, ratio, sim);
            }
            else
            {
                tile.Begin(runId, request, ratio);
                _ = RunExternalTileAsync(tile, request, runId, token);
            }
        }

        _batchNumber++;
        Announce(EffectiveLabels.Generating(BatchSize, model.Name));
        SyncStatusText();
        InvalidateGridLayout();
        if (IsMounted)
        {
            Invalidate();
        }
        UpdateLoop();
    }

    private void RetryCore(ImageGenerationTileEngine tile)
    {
        if (tile.Request is not { } request)
        {
            return;
        }
        if (_cts is null || _cts.IsCancellationRequested)
        {
            _cts?.Dispose();
            _cts = new CancellationTokenSource();
        }
        _stopped = false;
        _isGenerating = true;
        double ratio = (_batchAspect ?? EffectiveAspect).HeightOverWidth;
        int runId = ++_attempt;

        if (Generator is null && Simulation is { } sim)
        {
            tile.BeginSimulated(runId, request, ratio, sim, retry: true);
        }
        else
        {
            tile.Begin(runId, request, ratio);
            _ = RunExternalTileAsync(tile, request, runId, _cts.Token);
        }

        SyncStatusText();
        InvalidateGridPaint();
        Invalidate();
        UpdateLoop();
    }

    private async Task RunExternalTileAsync(
        ImageGenerationTileEngine tile,
        ImageGenerationRequest request,
        int attempt,
        CancellationToken token)
    {
        var generator = Generator!;
        var context = new ImageGenerationContext(token, (progress, preview) =>
        {
            if (tile.Run == attempt)
            {
                tile.Report(progress, preview, instant: _effectiveMotionLevel == ArcMotionLevel.Off);
                InvalidateGridPaint();
            }
        });

        try
        {
            var image = await generator(request, context);
            if (tile.Run != attempt || tile.State != ImageGenerationTileState.Running)
            {
                return;
            }
            if (token.IsCancellationRequested)
            {
                tile.Halt();
            }
            else
            {
                tile.Finish(image, animates: _effectiveMotionLevel != ArcMotionLevel.Off);
            }
        }
        catch (OperationCanceledException)
        {
            if (tile.Run == attempt)
            {
                tile.Halt();
            }
        }
        catch (Exception)
        {
            if (tile.Run == attempt && tile.State == ImageGenerationTileState.Running)
            {
                tile.Fail();
                Announce(EffectiveLabels.FailedStatus(tile.Index + 1));
            }
        }

        if (tile.Run == attempt && IsMounted)
        {
            bool changed = HandleTilesSettled();
            InvalidateGridPaint();
            if (changed)
            {
                Invalidate();
            }
            UpdateLoop();
        }
    }

    private async Task RunExternalUpscaleAsync(
        ImageGenerationTileEngine tile,
        ImageGenerationImage image,
        Func<ImageGenerationImage, ImageGenerationContext, Task<ImageGenerationImage>> upscaler,
        CancellationTokenSource cts)
    {
        int attempt = tile.Run;
        int number = tile.Index + 1;
        var context = new ImageGenerationContext(cts.Token, (progress, _) =>
        {
            if (tile.Run == attempt && !cts.IsCancellationRequested)
            {
                tile.ReportUpscale(progress, instant: _effectiveMotionLevel == ArcMotionLevel.Off);
                InvalidateGridPaint();
            }
        });

        try
        {
            var result = await upscaler(image, context);
            if (cts.IsCancellationRequested || tile.Run != attempt)
            {
                tile.CancelUpscale();
            }
            else
            {
                tile.FinishUpscale(result, animates: _effectiveMotionLevel == ArcMotionLevel.Full);
                Announce(EffectiveLabels.UpscaledStatus(number, result.Width, result.Height));
                if (_selected == tile.Index)
                {
                    _selectedImage = result;
                    OnSelectionChanged?.Invoke(result);
                    OnSelection?.Invoke(new ImageGenerationSelectionChangedEventArgs(result, tile.Index));
                }
            }
        }
        catch (OperationCanceledException)
        {
            tile.CancelUpscale();
        }
        catch (Exception)
        {
            tile.CancelUpscale();
            Announce(EffectiveLabels.UpscaleFailed(number));
        }
        finally
        {
            if (ReferenceEquals(_upscaleCts, cts))
            {
                _isUpscaling = false;
            }
            SyncStatusText();
            InvalidateGridPaint();
            if (IsMounted)
            {
                Invalidate();
            }
            UpdateLoop();
        }
    }

    private bool HandleTilesSettled()
    {
        if (!_isGenerating) return false;
        bool strip = Layout == ImageGenerationLayout.Filmstrip;
        if (strip && _selected != _displayIndex && _grid.Tiles[_displayIndex].State == ImageGenerationTileState.Done)
            SelectCore(_displayIndex, invalidateDom: false);
        if (CountState(ImageGenerationTileState.Running) > 0) return strip;

        _isGenerating = false;
        int done = CountState(ImageGenerationTileState.Done);
        Announce(EffectiveLabels.Ready(done, BatchSize));

        ImageGenerationImage? firstDone = null;
        for (int i = 0; i < _grid.Tiles.Count; i++)
        {
            if (_grid.Tiles[i].State == ImageGenerationTileState.Done && _grid.Tiles[i].Image is { } img)
            {
                firstDone = img;
                break;
            }
        }
        if (firstDone is not null)
        {
            OnGenerated?.Invoke(firstDone);
        }

        if (!strip && _autoBatch && !_touched && _selected < 0 && _grid.Tiles[0].State == ImageGenerationTileState.Done)
        {
            SelectCore(0, invalidateDom: false);
        }

        SyncStatusText();
        return true;
    }

    private void SelectCore(int index, bool invalidateDom = true)
    {
        if (index >= 0 && (index >= _grid.Tiles.Count || _grid.Tiles[index].State != ImageGenerationTileState.Done))
        {
            index = -1;
        }
        if (index >= 0) _displayIndex = index;
        if (index != _selected) _isSaved = false;
        bool changed = index != _selected;
        _selected = index;
        var image = index >= 0 ? _grid.Tiles[index].Image : null;
        if (changed || !ReferenceEquals(image, _selectedImage))
        {
            _selectedImage = image;
            if (image is not null)
            {
                OnSelectionChanged?.Invoke(image);
            }
            OnSelection?.Invoke(new ImageGenerationSelectionChangedEventArgs(image, index));
        }
        SyncStatusText();
        InvalidateGridPaint();
        if (invalidateDom && IsMounted)
        {
            Invalidate();
        }
        UpdateLoop();
    }

    private int CountState(ImageGenerationTileState state)
    {
        int count = 0;
        for (int i = 0; i < _grid.Tiles.Count; i++)
        {
            if (_grid.Tiles[i].State == state)
            {
                count++;
            }
        }
        return count;
    }

    internal string ComposeStatus()
    {
        var labels = EffectiveLabels;
        var picked = _selected >= 0 && _selected < _grid.Tiles.Count ? _grid.Tiles[_selected] : null;
        if (_isUpscaling && picked is not null)
        {
            return labels.UpscalingStatus(picked.Index + 1);
        }
        if (picked?.Image is { } image)
        {
            return picked.IsUpscaled
                ? labels.UpscaledStatus(picked.Index + 1, image.Width, image.Height)
                : labels.Selected(picked.Index + 1, image.Width, image.Height);
        }
        if (_isGenerating)
        {
            return labels.Generating(BatchSize, (_batchModel ?? EffectiveModel).Name);
        }
        if (!_hasBatch)
        {
            return labels.Empty;
        }
        int done = CountState(ImageGenerationTileState.Done);
        return _stopped ? labels.StoppedStatus(done, BatchSize) : labels.Ready(done, BatchSize);
    }

    private string ComposeGridAccessibleName()
    {
        var labels = EffectiveLabels;
        if (_selected >= 0 && _selected < _grid.Tiles.Count && _grid.Tiles[_selected].Image is { } img)
        {
            return labels.Image(_selected + 1, img.EffectiveDescription);
        }
        return ComposeStatus();
    }

    private void SyncStatusText()
    {
        string next = ComposeStatus();
        if (_status.SetText(next, _effectiveMotionLevel))
        {
            if (_statusSurfaceRef.Current is { } statusEl)
            {
                statusEl.SetAttributeOverride("aria-label", next);
                statusEl.SetAttributeOverride("data-status-text", next);
            }
            InvalidateStatusPaint();
        }
    }

    private void Announce(string text)
    {
        string full = _simulated ? text + ". " + EffectiveLabels.Simulated : text;
        _lastAnnouncement = full;
        if (_announcerRef.Current is { } el)
        {
            el.SetAttributeOverride("aria-label", full);
        }
    }

    // ---- Grid pointer & keyboard interaction (zero DOM rebuilds on hover/press!) ----

    private Point ToGridLocal(PointerEvent e)
    {
        if (_gridSurfaceRef.Current is { } el)
        {
            var rect = el.GetBoundingClientRect();
            return new Point(e.Position.X - rect.X, e.Position.Y - rect.Y);
        }
        return e.Position;
    }

    private void OnGridPointerMove(PointerEvent e)
    {
        if (!_hasBatch)
        {
            return;
        }
        int hit = _grid.HitTestTile(ToGridLocal(e));
        if (hit != _grid.HoveredTile)
        {
            _grid.HoveredTile = hit;
            InvalidateGridPaint();
            UpdateLoop();
        }
    }

    private void OnGridPointerLeave(PointerEvent _)
    {
        if (_grid.HoveredTile != -1 || _grid.PressedTile != -1)
        {
            _grid.HoveredTile = -1;
            _grid.PressedTile = -1;
            InvalidateGridPaint();
            UpdateLoop();
        }
    }

    private void OnGridPointerDown(PointerEvent e)
    {
        _touched = true;
        if (!_hasBatch)
        {
            return;
        }
        int hit = _grid.HitTestTile(ToGridLocal(e));
        if (hit >= 0)
        {
            _grid.PressedTile = hit;
            _grid.FocusedTile = hit;
            InvalidateGridPaint();
            UpdateLoop();
        }
    }

    private void OnGridPointerUp(PointerEvent e)
    {
        int pressed = _grid.PressedTile;
        _grid.PressedTile = -1;
        if (!_hasBatch)
        {
            return;
        }
        int hit = _grid.HitTestTile(ToGridLocal(e));
        if (hit >= 0 && (pressed < 0 || pressed == hit))
        {
            ActivateTile(hit);
        }
        else
        {
            InvalidateGridPaint();
            UpdateLoop();
        }
    }

    private void OnGridKeyDown(KeyEvent e)
    {
        _touched = true;
        if (!_hasBatch)
        {
            return;
        }
        if (e.PhysicalKey == PhysicalKey.Escape && _isExpanded)
        {
            e.PreventDefault();
            Close();
            return;
        }
        if (_isExpanded)
        {
            return;
        }

        int focused = _grid.FocusedTile >= 0 ? _grid.FocusedTile : (_selected >= 0 ? _selected : 0);
        if (e.PhysicalKey is PhysicalKey.Enter or PhysicalKey.Space)
        {
            e.PreventDefault();
            ActivateTile(focused);
            return;
        }

        int next = e.PhysicalKey switch
        {
            PhysicalKey.ArrowLeft => focused % 2 == 1 ? focused - 1 : focused,
            PhysicalKey.ArrowRight => focused % 2 == 0 ? focused + 1 : focused,
            PhysicalKey.ArrowUp => focused >= 2 ? focused - 2 : focused,
            PhysicalKey.ArrowDown => focused < 2 ? focused + 2 : focused,
            PhysicalKey.Home => 0,
            PhysicalKey.End => BatchSize - 1,
            _ => -1,
        };
        if (next >= 0)
        {
            e.PreventDefault();
            _grid.FocusedTile = next;
            InvalidateGridPaint();
        }
    }

    private void ActivateTile(int index)
    {
        if ((uint)index >= (uint)_grid.Tiles.Count)
        {
            return;
        }
        var tile = _grid.Tiles[index];
        switch (tile.State)
        {
            case ImageGenerationTileState.Failed:
            case ImageGenerationTileState.Stopped:
                RetryCore(tile);
                break;
            case ImageGenerationTileState.Done when !_isExpanded:
                SelectCore(_selected == index ? -1 : index);
                break;
        }
    }

    // ---- DrawingSurface measure & paint ----

    private Size MeasureGridSurface(DrawingSurfaceMeasureContext ctx)
    {
        float availW = float.IsFinite(ctx.AvailableWidth) && ctx.AvailableWidth > 0f
            ? ctx.AvailableWidth
            : ImageGenerationTokens.CardMaxWidth - ImageGenerationTokens.CardPadding * 2f;
        Size gridSize = ImageGenerationGridEngine.GridSize(
            availW,
            _grid.Ratio,
            ImageGenerationTokens.GridGap,
            ImageGenerationTokens.GridMaxHeight);
        return new Size(availW, MathF.Max(120f, gridSize.Height));
    }

    private void PaintGridSurface(DrawingSurfacePaintContext ctx)
    {
        _grid.Paint(
            ctx.DrawingContext,
            ctx.TextEngine,
            ctx.ContentBox,
            _tokens,
            _effectiveMotionLevel,
            _selected,
            _gridFocused,
            EffectiveLabels);
    }

    private Size MeasureStatusSurface(DrawingSurfaceMeasureContext ctx)
    {
        float availW = float.IsFinite(ctx.AvailableWidth) && ctx.AvailableWidth > 0f ? ctx.AvailableWidth : 240f;
        return new Size(availW, 24f);
    }

    private void PaintStatusSurface(DrawingSurfacePaintContext ctx)
    {
        _status.Paint(
            ctx.DrawingContext,
            ctx.TextEngine,
            ctx.ContentBox,
            _tokens.TextSecondary,
            _effectiveMotionLevel);
    }

    private void UpdateResponsiveBreakpoints(float gridWidth)
    {
        float cardWidth = gridWidth + ImageGenerationTokens.CardPadding * 2f;
        bool narrow = cardWidth < NarrowWidth;
        bool stacked = cardWidth < StackWidth;
        if (narrow != _isNarrow || stacked != _isStacked)
        {
            _isNarrow = narrow;
            _isStacked = stacked;
            if (IsMounted)
            {
                Invalidate();
            }
        }
    }

    // ---- UIClock loop (zero idle timers when settled, paused, or unmounted) ----

    private ArcMotionLevel ResolveMotionLevel() => MotionLevelOverride ?? ArcThemeManager.Peek().MotionLevel;

    private bool NeedsFrames() =>
        !IsPaused && (_grid.NeedsFrames(_effectiveMotionLevel, _selected) || _status.IsAnimating || _isSaved);

    private void UpdateLoop()
    {
        if (IsMounted && NeedsFrames())
        {
            StartLoop();
        }
        else
        {
            StopLoop();
        }
    }

    private void StartLoop()
    {
        if (_timer is not null || Root?.Clock is not { } clock)
        {
            return;
        }
        _lastClock = clock.Now;
        _hasClock = true;
        _tickDelegate ??= OnTick;
        _timer = clock.Schedule(s_frameInterval, _tickDelegate);
    }

    private void StopLoop()
    {
        _timer?.Dispose();
        _timer = null;
        _hasClock = false;
    }

    private void OnTick()
    {
        _timer = null;
        if (!IsMounted || IsPaused || Root?.Clock is not { } clock)
        {
            return;
        }
        if (UsesSimulation && AiVisibleTimer.WaitIfHidden(_rootRef, _tickDelegate ??= OnTick, out _timer))
        {
            _hasClock = false;
            return;
        }

        TimeSpan now = clock.Now;
        double dt = _hasClock ? (now - _lastClock).TotalSeconds : s_frameInterval.TotalSeconds;
        _lastClock = now;
        _hasClock = true;
        if (dt <= 0.0)
        {
            dt = s_frameInterval.TotalSeconds;
        }

        bool keepRunning = Advance(dt);
        if (keepRunning && IsMounted && !IsPaused)
        {
            _tickDelegate ??= OnTick;
            _timer = clock.Schedule(s_frameInterval, _tickDelegate);
        }
    }

    private void InvalidateGridPaint()
    {
        (_gridSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        if (Layout != ImageGenerationLayout.Filmstrip) return;
        foreach (var surface in _thumbnailRefs) (surface.Current as DrawingSurfaceElement)?.InvalidatePaint();
        (_progressRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
    }
    private void InvalidateGridLayout() => (_gridSurfaceRef.Current as DrawingSurfaceElement)?.InvalidateLayout();
    private void InvalidateStatusPaint() => (_statusSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();

    private static T FindById<T>(IReadOnlyList<T> items, string? id, Func<T, string> key)
    {
        if (!string.IsNullOrEmpty(id))
        {
            for (int i = 0; i < items.Count; i++)
            {
                if (string.Equals(key(items[i]), id, StringComparison.Ordinal))
                {
                    return items[i];
                }
            }
        }
        return items[0];
    }
}
