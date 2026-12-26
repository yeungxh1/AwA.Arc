using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Globalization;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Text;
using AwAUI.UI;

namespace AwA.Arc.Special;

/// <summary>The two arrangements of a <see cref="PhotoGrid"/>.</summary>
public enum PhotoGridLayout
{
    /// <summary>
    /// Rows of even height that fill the width exactly: each row takes photos until they would be
    /// wider than the grid at the target height, then all of them are scaled together to fit. Every
    /// photo keeps its proportions; the last row keeps the target height.
    /// </summary>
    Justified,

    /// <summary>Columns of equal width; each photo goes to the shortest column at its own height.</summary>
    Masonry,
}

/// <summary>One photo entry in <see cref="PhotoGrid"/>.</summary>
public sealed class PhotoGridPhoto
{
    /// <summary>Optional stable identifier for this photo.</summary>
    public string Id { get; set; } = "";

    /// <summary>Short editorial title shown in hover/selected captions.</summary>
    public string Title { get; set; } = "";

    /// <summary>What the photo shows, read by assistive technology and shown in captions.</summary>
    public string? Description { get; set; }

    /// <summary>
    /// The picture's width divided by its height. Giving it lets the grid lay the photo out before
    /// it has loaded; 0 (the default) uses <see cref="Image"/>'s intrinsic proportions when supplied,
    /// and 3:2 (1.5) until then.
    /// </summary>
    public double AspectRatio { get; set; }

    /// <summary>Optional accent tint override for procedural editorial artwork.</summary>
    public Color? AccentColor { get; set; }

    /// <summary>Optional real photograph <see cref="Bitmap"/> rendered with UniformToFill cropping.</summary>
    public Bitmap? Image { get; set; }

    /// <summary>Optional landscape scene index (0..11) from <see cref="PhotoGridArt"/>.</summary>
    public int? SceneIndex { get; set; }

    /// <summary>Optional custom vector painter for procedural artwork.</summary>
    public Action<DrawingContext, Rect>? Painter { get; set; }

    /// <summary>Arbitrary caller payload associated with this photo.</summary>
    public object? Tag { get; set; }
}

/// <summary>
/// Photos laid out edge to edge, either in justified rows that share one height and fill the width
/// exactly, or in masonry columns. Every photo keeps its own proportions. Selecting a photo (via
/// click, Enter, or Space) opens it wide on a row of its own while sibling photos spring-glide around
/// it via FLIP reflow. When the grid is resized, photos are added/removed/reordered (including live
/// <see cref="INotifyCollectionChanged"/> collections), or the layout switches between Justified and
/// Masonry, every photo glides smoothly on a single <see cref="DrawingSurface"/> with zero per-frame
/// DOM rebuilds.
/// </summary>
public sealed partial class PhotoGrid : Component
{
    /// <summary>The photo reflow spring: critically damped, 0.5 s (<c>TKCode.Arc.PhotoGrid.ReflowSpring</c>).</summary>
    internal static readonly SpringSpec ReflowSpring = SpringSpec.FromVisual(0.5, 0.0);

    private static readonly TimeSpan s_frameStep = TimeSpan.FromMilliseconds(16);
    private static readonly Stroke s_hairlineStroke = new(1f);
    private static readonly Stroke s_focusStroke = new(2f);
    private static readonly Stroke s_selectedRingStroke = new(SelectedRingThickness);
    private const double ReducedFadeSeconds = 0.240; // ArcMotionPresets.Standard (240 ms)
    private const float DefaultNaturalWidth = 760f;
    private const float BaseTileRadius = 12f; // ArcDesignTokenKind.RadiusStep12
    private const float BaseFocusRadius = 15f; // ArcDesignTokenKind.RadiusStep15
    private const float SelectedRingThickness = 2f; // PhotoGridToken.SelectedRingThickness
    private const float FocusRingOutset = 3f; // PhotoGridToken.FocusRingMargin = -3

    internal sealed class TileState
    {
        public PhotoGridPhoto Photo;
        public int Index;
        public Rect From;
        public Rect Target;
        public Rect Shown;
        public float Opacity = 1f;
        public float HoverProgress;
        public bool IsEntering;
        public bool IsLeaving;

        public TileState(PhotoGridPhoto photo, int index)
        {
            Photo = photo;
            Index = index;
        }
    }

    private readonly Ref<Element> _stageRef = new();
    private readonly Ref<Element> _surfaceRef = new();
    private readonly Func<DrawingSurfaceMeasureContext, Size> _measureCallback;
    private readonly Action<DrawingSurfacePaintContext> _paintCallback;
    private readonly Action<Rect, float> _contentBoxChangedCallback;
    private readonly NotifyCollectionChangedEventHandler _collectionChangedHandler;

    private readonly List<TileState> _tiles = new();
    private readonly List<TileState> _leaving = new();
    private readonly Dictionary<PhotoGridPhoto, TileState> _byPhoto = new(ReferenceEqualityComparer.Instance);
    private double[] _ratios = [];
    private Rect[] _rects = [];
    private double[] _columns = new double[8];

    private IReadOnlyList<PhotoGridPhoto> _activePhotos = PhotoGridArt.GridPhotos;
    private INotifyCollectionChanged? _subscribedCollection;
    private bool _initialized;
    private bool _laidOut;
    private float _measuredWidth = float.NaN;
    private double _height;

    private int _internalSelectedIndex = -1;
    private int? _lastControlledSelected;
    private int _focusIndex;
    private bool _isStageFocused;
    private bool _focusVisible;
    private int _hoveredIndex = -1;
    private int _pressedIndex = -1;

    // Last committed layout config so prop changes trigger FLIP reflow on existing instances
    private PhotoGridLayout _lastLayout;
    private float _lastRowHeight;
    private float _lastColumnWidth;
    private float _lastSpacing;
    private float _lastSelectedMaxHeight;
    private int _layoutVersion;

    // Reflow animation state (zero State<T> per-frame mutations!)
    private bool _reflowActive;
    private double _reflowProgress = 1.0;
    private double _reflowVelocity;
    private double _reducedElapsed;
    private ArcMotionLevel _reflowMotionLevel = ArcMotionLevel.Full;
    private TimeSpan _lastTickTime;
    private bool _hasLastTickTime;
    private IDisposable? _animTimer;

    public PhotoGrid()
    {
        _measureCallback = MeasureSurface;
        _paintCallback = PaintSurface;
        _contentBoxChangedCallback = OnSurfaceContentBoxChanged;
        _collectionChangedHandler = OnObservableCollectionChanged;
    }

    /// <summary>
    /// The photos to show. Accepts any <see cref="IReadOnlyList{T}"/>, including
    /// <see cref="System.Collections.ObjectModel.ObservableCollection{T}"/> (changes are tracked
    /// live and animated with FLIP reflow). Defaults to <see cref="PhotoGridArt.GridPhotos"/> when null.
    /// </summary>
    public IReadOnlyList<PhotoGridPhoto>? Photos { get; set; }

    /// <summary>Justified rows (default) or masonry columns.</summary>
    public PhotoGridLayout Layout { get; set; } = PhotoGridLayout.Justified;

    /// <summary>The height a justified row aims for (default 200).</summary>
    public float RowHeight { get; set; } = 200f;

    /// <summary>The narrowest a masonry column gets before dropping a column (default 220).</summary>
    public float ColumnWidth { get; set; } = 220f;

    /// <summary>Space between photos, both ways (default 6).</summary>
    public float Spacing { get; set; } = 6f;

    /// <summary>Optional controlled selected photo index (-1 for none). When null, managed internally.</summary>
    public int? SelectedIndex { get; set; }

    /// <summary>Initial selected photo index when uncontrolled (default -1).</summary>
    public int DefaultSelectedIndex { get; set; } = -1;

    /// <summary>The tallest the selected photo is drawn on its own row (default 520).</summary>
    public float SelectedMaxHeight { get; set; } = 520f;

    /// <summary>Whether clicking or pressing Enter/Space selects a photo (default true).</summary>
    public bool IsSelectionEnabled { get; set; } = true;

    /// <summary>The grid's accessible name (default "Photos").</summary>
    public string Label { get; set; } = "Photos";

    /// <summary>How a photo is announced; {0} is its 1-based position and {1} is count (default "Photo {0} of {1}").</summary>
    public string ImageNameFormat { get; set; } = "Photo {0} of {1}";

    /// <summary>Whether hovered and selected tiles reveal a subtle bottom editorial caption scrim (default true).</summary>
    public bool ShowCaptionOnHover { get; set; } = true;

    /// <summary>Raised when the selected photo changes, passing the new index (-1 for none) and photo.</summary>
    public Action<int, PhotoGridPhoto?>? OnSelectionChanged { get; set; }

    /// <summary>Raised when the selected photo changes, passing (oldIndex, newIndex, photo).</summary>
    public Action<int, int, PhotoGridPhoto?>? OnSelectionIndicesChanged { get; set; }

    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    /// <summary>The number of active photos in the grid.</summary>
    public int Count => _tiles.Count;

    /// <summary>The currently active selected photo index (-1 when none).</summary>
    internal int CurrentSelectedIndex => ResolveSelectedIndex();

    /// <summary>The currently keyboard-focused photo index.</summary>
    internal int FocusedIndex => _focusIndex;

    /// <summary>True while photos are actively gliding or cross-fading to new positions.</summary>
    internal bool IsReflowing => _reflowActive;

    /// <summary>Number of removed photos currently fading out.</summary>
    internal int LeavingCount => _leaving.Count;

    /// <summary>Current normalized reflow progress (0..1).</summary>
    internal double ReflowProgress => _reflowProgress;

    /// <summary>Last measured layout width in logical pixels.</summary>
    internal float MeasuredWidth => _measuredWidth;

    /// <summary>Last computed layout height in logical pixels.</summary>
    internal double MeasuredHeight => _height;

    internal bool TryGetTileTarget(int index, out Rect rect)
    {
        if (index >= 0 && index < _tiles.Count)
        {
            rect = _tiles[index].Target;
            return true;
        }
        rect = default;
        return false;
    }

    internal bool TryGetTileShown(int index, out Rect rect)
    {
        if (index >= 0 && index < _tiles.Count)
        {
            rect = _tiles[index].Shown;
            return true;
        }
        rect = default;
        return false;
    }

    internal bool TryGetTileOpacity(int index, out float opacity)
    {
        if (index >= 0 && index < _tiles.Count)
        {
            opacity = _tiles[index].Opacity;
            return true;
        }
        opacity = 0f;
        return false;
    }

    /// <summary>"Photo 4 of 18: First light on the ridge..." (matches official <c>PhotoGrid.NameOf</c>).</summary>
    internal string NameOf(int index)
    {
        if (index < 0 || index >= _tiles.Count)
        {
            return string.Empty;
        }
        string name;
        try
        {
            name = string.Format(CultureInfo.CurrentCulture, ImageNameFormat, index + 1, _tiles.Count);
        }
        catch (FormatException)
        {
            name = string.Format(CultureInfo.CurrentCulture, "Photo {0} of {1}", index + 1, _tiles.Count);
        }
        string? desc = _tiles[index].Photo.Description;
        return !string.IsNullOrEmpty(desc) ? name + ": " + desc : name;
    }

    protected override void OnUnmount()
    {
        StopTimer();
        DetachCollectionSubscription();
        _laidOut = false;
    }

    private void StopTimer()
    {
        _animTimer?.Dispose();
        _animTimer = null;
        _hasLastTickTime = false;
    }

    private void UpdateCollectionSubscription(IReadOnlyList<PhotoGridPhoto> photos)
    {
        var notify = photos as INotifyCollectionChanged;
        if (ReferenceEquals(_subscribedCollection, notify))
        {
            return;
        }
        DetachCollectionSubscription();
        _subscribedCollection = notify;
        if (_subscribedCollection is not null)
        {
            _subscribedCollection.CollectionChanged += _collectionChangedHandler;
        }
    }

    private void DetachCollectionSubscription()
    {
        if (_subscribedCollection is not null)
        {
            _subscribedCollection.CollectionChanged -= _collectionChangedHandler;
            _subscribedCollection = null;
        }
    }

    protected override Node Build()
    {
        // Subscribe to theme changes so light/dark and corner factor updates repaint automatically
        _ = ArcThemeManager.Tokens;

        var photos = Photos is not null ? Photos : PhotoGridArt.GridPhotos;
        _activePhotos = photos;
        UpdateCollectionSubscription(photos);

        float rowH = float.IsFinite(RowHeight) && RowHeight > 0f ? RowHeight : 200f;
        float colW = float.IsFinite(ColumnWidth) && ColumnWidth > 0f ? ColumnWidth : 220f;
        float spacing = float.IsFinite(Spacing) && Spacing >= 0f ? Spacing : 6f;
        float selMaxH = float.IsFinite(SelectedMaxHeight) && SelectedMaxHeight > 0f ? SelectedMaxHeight : 520f;

        if (!_initialized)
        {
            _initialized = true;
            _internalSelectedIndex = IsSelectionEnabled ? NormalizeSelected(DefaultSelectedIndex, photos.Count) : -1;
            _lastControlledSelected = SelectedIndex;
            _lastLayout = Layout;
            _lastRowHeight = rowH;
            _lastColumnWidth = colW;
            _lastSpacing = spacing;
            _lastSelectedMaxHeight = selMaxH;
            ReconcileTiles(photos, animate: false);
        }
        else
        {
            bool configChanged = Layout != _lastLayout
                || MathF.Abs(rowH - _lastRowHeight) >= 0.01f
                || MathF.Abs(colW - _lastColumnWidth) >= 0.01f
                || MathF.Abs(spacing - _lastSpacing) >= 0.01f
                || MathF.Abs(selMaxH - _lastSelectedMaxHeight) >= 0.01f;

            if (!IsSelectionEnabled && !SelectedIndex.HasValue && _internalSelectedIndex >= 0)
            {
                int prev = _internalSelectedIndex;
                _internalSelectedIndex = -1;
                configChanged = true;
                RaiseSelectionCallbacks(prev, -1);
            }

            if (SelectedIndex.HasValue && _lastControlledSelected != SelectedIndex)
            {
                _lastControlledSelected = SelectedIndex;
                configChanged = true;
            }
            else if (!SelectedIndex.HasValue)
            {
                _lastControlledSelected = null;
            }

            _lastLayout = Layout;
            _lastRowHeight = rowH;
            _lastColumnWidth = colW;
            _lastSpacing = spacing;
            _lastSelectedMaxHeight = selMaxH;

            bool listChanged = ReconcileTiles(photos, animate: _laidOut);
            if (_laidOut && (configChanged || listChanged))
            {
                float w = float.IsFinite(_measuredWidth) && _measuredWidth > 0f ? _measuredWidth : DefaultNaturalWidth;
                RecomputeAndReflow(w, invalidateLayout: false);
                _layoutVersion++;
            }
        }

        int selected = ResolveSelectedIndex();

        var surface = new DrawingSurface
        {
            Ref = _surfaceRef,
            Measure = _measureCallback,
            Draw = _paintCallback,
            OnContentBoxChanged = _contentBoxChangedCallback,
            ClipToBounds = false,
            AlwaysRepaint = false,
            LayoutVersion = _layoutVersion,
            Class = "block w-full",
        };
        if (_laidOut)
        {
            InvalidateSurfacePaint();
        }

        var stage = new Div
        {
            Ref = _stageRef,
            TabIndex = 0,
            Class = "relative w-full select-none outline-none",
            Style = "overflow: visible;",
            OnPointerMove = HandlePointerMove,
            OnPointerLeave = HandlePointerLeave,
            OnPointerDown = HandlePointerDown,
            OnPointerUp = HandlePointerUp,
            OnPointerCancel = HandlePointerCancel,
            OnKeyDown = HandleKeyDown,
            OnFocus = HandleFocus,
            OnBlur = HandleBlur,
            Children = [surface],
        };
        stage.Attributes["role"] = "list";
        stage.Attributes["aria-label"] = Label;
        stage.Attributes["data-slot"] = "arc-photo-grid-stage";
        stage.Attributes["data-layout"] = Layout == PhotoGridLayout.Masonry ? "masonry" : "justified";
        stage.Attributes["data-selected-index"] = selected.ToString(CultureInfo.InvariantCulture);
        stage.Attributes["data-focused-index"] = _focusIndex.ToString(CultureInfo.InvariantCulture);
        if (_tiles.Count > 0 && _focusIndex >= 0 && _focusIndex < _tiles.Count)
        {
            stage.Attributes["aria-valuetext"] = NameOf(_focusIndex);
        }

        return ArcSpecialParts.Style(
            new Div
            {
                Class = "w-full",
                Style = "overflow: visible;",
                Children = [stage],
            },
            "arc-photo-grid",
            "relative block w-full",
            Class,
            Rest);
    }

    // Tile reconciliation & layout --------------------------------------------------------------------------------

    private void OnObservableCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        if (!_initialized)
        {
            return;
        }
        var photos = _activePhotos;
        bool changed = ReconcileTiles(photos, animate: _laidOut);
        if (!changed && _leaving.Count == 0)
        {
            return;
        }
        float width = float.IsFinite(_measuredWidth) && _measuredWidth > 0f ? _measuredWidth : DefaultNaturalWidth;
        RecomputeAndReflow(width, invalidateLayout: true);
        SyncStageAttributes();
    }

    private bool ReconcileTiles(IReadOnlyList<PhotoGridPhoto> photos, bool animate)
    {
        int count = photos.Count;
        bool sameOrder = count == _tiles.Count;
        if (sameOrder)
        {
            for (int i = 0; i < count; i++)
            {
                if (!ReferenceEquals(_tiles[i].Photo, photos[i]))
                {
                    sameOrder = false;
                    break;
                }
            }
        }
        if (sameOrder)
        {
            return false;
        }

        var reuse = new Dictionary<PhotoGridPhoto, TileState>(_byPhoto, ReferenceEqualityComparer.Instance);
        _byPhoto.Clear();
        _tiles.Clear();

        for (int i = 0; i < count; i++)
        {
            var photo = photos[i];
            if (!reuse.Remove(photo, out var tile))
            {
                tile = new TileState(photo, i) { IsEntering = animate };
            }
            else
            {
                tile.Photo = photo;
                tile.Index = i;
                tile.IsLeaving = false;
            }
            _tiles.Add(tile);
            _byPhoto.TryAdd(photo, tile);
        }

        var motion = ArcThemeManager.Peek().MotionLevel;
        foreach (var gone in reuse.Values)
        {
            if (animate && motion != ArcMotionLevel.Off)
            {
                gone.IsLeaving = true;
                gone.IsEntering = false;
                gone.HoverProgress = 0f;
                _leaving.Add(gone);
            }
        }

        if (!SelectedIndex.HasValue && _internalSelectedIndex >= count)
        {
            int was = _internalSelectedIndex;
            _internalSelectedIndex = -1;
            RaiseSelectionCallbacks(was, -1);
        }

        _focusIndex = count > 0 ? Math.Clamp(_focusIndex, 0, count - 1) : 0;
        if (_hoveredIndex >= count) _hoveredIndex = -1;
        if (_pressedIndex >= count) _pressedIndex = -1;

        return true;
    }

    private Size MeasureSurface(DrawingSurfaceMeasureContext mc)
    {
        float width = float.IsFinite(mc.AvailableWidth) && mc.AvailableWidth > 0f
            ? mc.AvailableWidth
            : DefaultNaturalWidth;

        if (!_laidOut)
        {
            ComputeTargets(width);
            _measuredWidth = width;
            for (int i = 0; i < _tiles.Count; i++)
            {
                var tile = _tiles[i];
                tile.From = tile.Shown = tile.Target = _rects[i];
                tile.Opacity = 1f;
                tile.IsEntering = false;
            }
            _leaving.Clear();
            _reflowProgress = 1.0;
            _reflowActive = false;
            _laidOut = _tiles.Count > 0 || _laidOut;
        }
        else if (MathF.Abs(width - _measuredWidth) >= 0.5f)
        {
            RecomputeAndReflow(width, invalidateLayout: false);
        }

        return new Size(width, MathF.Max(1f, (float)_height));
    }

    private void OnSurfaceContentBoxChanged(Rect contentBox, float scale)
    {
        if (contentBox.Width > 0.5f && _laidOut && MathF.Abs(contentBox.Width - _measuredWidth) >= 0.5f)
        {
            RecomputeAndReflow(contentBox.Width, invalidateLayout: true);
        }
    }

    private void ComputeTargets(float width)
    {
        int count = _tiles.Count;
        if (_ratios.Length < count)
        {
            int nextLen = Math.Max(count, Math.Max(8, _ratios.Length * 2));
            _ratios = new double[nextLen];
            _rects = new Rect[nextLen];
        }

        for (int i = 0; i < count; i++)
        {
            var photo = _tiles[i].Photo;
            double ratio = photo.AspectRatio;
            if (!(ratio > 0.0 && double.IsFinite(ratio)) && photo.Image is { Width: > 0, Height: > 0 } bmp)
            {
                ratio = (double)bmp.Width / bmp.Height;
            }
            _ratios[i] = ratio;
        }

        float spacing = float.IsFinite(Spacing) && Spacing >= 0f ? Spacing : 6f;
        float rowH = float.IsFinite(RowHeight) && RowHeight > 0f ? RowHeight : 200f;
        float colW = float.IsFinite(ColumnWidth) && ColumnWidth > 0f ? ColumnWidth : 220f;
        float selMaxH = float.IsFinite(SelectedMaxHeight) && SelectedMaxHeight > 0f ? SelectedMaxHeight : 520f;

        int cols = PhotoGridLayoutEngine.ColumnCount(width, spacing, colW);
        if (_columns.Length < cols)
        {
            _columns = new double[cols];
        }

        int selected = ResolveSelectedIndex();
        _height = PhotoGridLayoutEngine.Arrange(
            _ratios.AsSpan(0, count),
            _rects.AsSpan(0, count),
            width,
            spacing,
            Layout,
            rowH,
            colW,
            selected,
            selMaxH,
            _columns);
    }

    private void RecomputeAndReflow(float width, bool invalidateLayout)
    {
        double prevHeight = _height;
        ComputeTargets(width);
        _measuredWidth = width;

        bool moved = _leaving.Count > 0;
        for (int i = 0; i < _tiles.Count; i++)
        {
            var tile = _tiles[i];
            if (tile.IsEntering || !PhotoGridLayoutEngine.Same(tile.Target, _rects[i]))
            {
                moved = true;
            }
        }

        if (moved)
        {
            // Every photo starts from wherever it is drawn now, so an interrupted reflow carries on without a jump.
            for (int i = 0; i < _tiles.Count; i++)
            {
                var tile = _tiles[i];
                tile.From = tile.IsEntering ? _rects[i] : tile.Shown;
                tile.Target = _rects[i];
            }
            for (int i = 0; i < _leaving.Count; i++)
            {
                var gone = _leaving[i];
                gone.From = gone.Target = gone.Shown;
            }
            StartReflow();
        }
        else if (!_reflowActive)
        {
            ApplyReflow(1.0);
        }

        if (invalidateLayout && _surfaceRef.Current is DrawingSurfaceElement surface)
        {
            if (Math.Abs(_height - prevHeight) >= 0.5)
            {
                surface.InvalidateLayout();
            }
            else
            {
                surface.InvalidatePaint();
            }
        }
        else
        {
            InvalidateSurfacePaint();
        }
    }

    // Reflow & hover animation loop (zero DOM rebuilds) -----------------------------------------------------------

    private void StartReflow()
    {
        var level = ArcThemeManager.Peek().MotionLevel;
        _reflowMotionLevel = level;
        _reflowProgress = 0.0;
        _reflowVelocity = 0.0;
        _reducedElapsed = 0.0;

        if (level == ArcMotionLevel.Off || Root?.Clock is null)
        {
            _reflowProgress = 1.0;
            FinishReflow();
            return;
        }

        _reflowActive = true;
        ApplyReflow(0.0);
        EnsureAnimTimer();
    }

    private void FinishReflow()
    {
        _reflowActive = false;
        _reflowProgress = 1.0;
        _reflowVelocity = 0.0;
        _leaving.Clear();
        for (int i = 0; i < _tiles.Count; i++)
        {
            var tile = _tiles[i];
            tile.From = tile.Target;
            tile.Shown = tile.Target;
            tile.Opacity = 1f;
            tile.IsEntering = false;
        }
        InvalidateSurfacePaint();
    }

    /// <summary>
    /// Computes each tile's <see cref="TileState.Shown"/> rect and <see cref="TileState.Opacity"/> for
    /// reflow <paramref name="progress"/> (1:1 port of <c>TKCode.Arc.PhotoGrid.Apply</c>).
    /// </summary>
    private void ApplyReflow(double progress)
    {
        bool full = _reflowMotionLevel == ArcMotionLevel.Full;
        double clampedOpacity = Math.Clamp(progress, 0.0, 1.0);

        for (int i = 0; i < _tiles.Count; i++)
        {
            var tile = _tiles[i];
            Rect target = tile.Target;
            Rect shown;
            double opacity;

            if (tile.IsEntering)
            {
                double grow = full ? 0.92 + 0.08 * progress : 1.0;
                shown = PhotoGridLayoutEngine.Scale(target, grow);
                opacity = clampedOpacity;
            }
            else if (full)
            {
                shown = PhotoGridLayoutEngine.Lerp(tile.From, target, progress);
                opacity = 1.0;
            }
            else
            {
                shown = target;
                // Under reduced motion, photos that moved cross-fade in at their new place without gliding.
                opacity = PhotoGridLayoutEngine.Same(tile.From, target) ? 1.0 : clampedOpacity;
            }

            tile.Shown = shown;
            tile.Opacity = (float)opacity;
        }

        for (int i = 0; i < _leaving.Count; i++)
        {
            var gone = _leaving[i];
            gone.Shown = gone.Target;
            gone.Opacity = (float)(1.0 - clampedOpacity);
        }
    }

    private void EnsureAnimTimer()
    {
        if (_animTimer is not null)
        {
            return;
        }
        var clock = Root?.Clock;
        if (clock is null)
        {
            return;
        }
        _lastTickTime = clock.Now;
        _hasLastTickTime = true;
        _animTimer = clock.Schedule(s_frameStep, TickAnimation);
    }

    private void TickAnimation()
    {
        _animTimer = null;
        var clock = Root?.Clock;
        if (clock is null)
        {
            return;
        }

        double dt = 0.016;
        if (_hasLastTickTime)
        {
            double elapsed = (clock.Now - _lastTickTime).TotalSeconds;
            if (elapsed > 0.0005)
            {
                dt = Math.Clamp(elapsed, 0.001, 0.05);
            }
        }
        _lastTickTime = clock.Now;
        _hasLastTickTime = true;

        bool keepRunning = false;

        if (_reflowActive)
        {
            if (_reflowMotionLevel == ArcMotionLevel.Full)
            {
                double dx = _reflowProgress - 1.0;
                var (nextDx, nextV) = SpringSolver.Evaluate(ReflowSpring, dx, _reflowVelocity, dt);
                _reflowProgress = 1.0 + nextDx;
                _reflowVelocity = nextV;

                if (Math.Abs(nextDx) < 0.002 && Math.Abs(nextV) < 0.01)
                {
                    FinishReflow();
                }
                else
                {
                    ApplyReflow(_reflowProgress);
                    keepRunning = true;
                }
            }
            else
            {
                _reducedElapsed += dt;
                double raw = Math.Clamp(_reducedElapsed / ReducedFadeSeconds, 0.0, 1.0);
                _reflowProgress = PhotoGridLayoutEngine.EvaluateStandardEase(raw);
                if (raw >= 1.0)
                {
                    FinishReflow();
                }
                else
                {
                    ApplyReflow(_reflowProgress);
                    keepRunning = true;
                }
            }
        }

        // Smooth hover progress per tile
        bool fullMotion = ArcThemeManager.Peek().MotionLevel == ArcMotionLevel.Full;
        float hoverBlend = fullMotion ? 1f - MathF.Exp((float)(-dt / 0.065)) : 1f;
        for (int i = 0; i < _tiles.Count; i++)
        {
            var tile = _tiles[i];
            float targetHover = i == _hoveredIndex ? 1f : 0f;
            float diff = targetHover - tile.HoverProgress;
            if (MathF.Abs(diff) < 0.008f)
            {
                tile.HoverProgress = targetHover;
            }
            else
            {
                tile.HoverProgress += diff * hoverBlend;
                keepRunning = true;
            }
        }

        InvalidateSurfacePaint();

        if (keepRunning)
        {
            _animTimer = clock.Schedule(s_frameStep, TickAnimation);
        }
        else
        {
            _hasLastTickTime = false;
        }
    }

    private void InvalidateSurfacePaint()
    {
        if (_surfaceRef.Current is DrawingSurfaceElement surface)
        {
            surface.InvalidatePaint();
        }
    }

    // Selection, pointer & keyboard interaction -------------------------------------------------------------------

    private int ResolveSelectedIndex()
    {
        if (!IsSelectionEnabled || _tiles.Count == 0)
        {
            return -1;
        }
        int raw = SelectedIndex ?? _internalSelectedIndex;
        return NormalizeSelected(raw, _tiles.Count);
    }

    private static int NormalizeSelected(int index, int count) =>
        index >= 0 && index < count ? index : -1;

    private void ToggleSelection(int index)
    {
        if (!IsSelectionEnabled || index < 0 || index >= _tiles.Count)
        {
            return;
        }
        int current = ResolveSelectedIndex();
        int next = current == index ? -1 : index;
        SetSelection(next);
    }

    private void SetSelection(int nextIndex)
    {
        if (!IsSelectionEnabled)
        {
            return;
        }
        int oldIndex = ResolveSelectedIndex();
        int clamped = NormalizeSelected(nextIndex, _tiles.Count);
        if (clamped == oldIndex)
        {
            return;
        }

        if (!SelectedIndex.HasValue)
        {
            _internalSelectedIndex = clamped;
            if (_laidOut)
            {
                float width = float.IsFinite(_measuredWidth) && _measuredWidth > 0f ? _measuredWidth : DefaultNaturalWidth;
                RecomputeAndReflow(width, invalidateLayout: true);
            }
            SyncStageAttributes();
        }

        RaiseSelectionCallbacks(oldIndex, clamped);
    }

    private void RaiseSelectionCallbacks(int oldIndex, int newIndex)
    {
        var photo = newIndex >= 0 && newIndex < _tiles.Count ? _tiles[newIndex].Photo : null;
        OnSelectionChanged?.Invoke(newIndex, photo);
        OnSelectionIndicesChanged?.Invoke(oldIndex, newIndex, photo);
    }

    private void SyncStageAttributes()
    {
        if (_stageRef.Current is not { } stage)
        {
            return;
        }
        int selected = ResolveSelectedIndex();
        stage.SetAttributeOverride("data-selected-index", selected.ToString(CultureInfo.InvariantCulture));
        stage.SetAttributeOverride("data-focused-index", _focusIndex.ToString(CultureInfo.InvariantCulture));
        stage.SetAttributeOverride("data-layout", Layout == PhotoGridLayout.Masonry ? "masonry" : "justified");
        if (_tiles.Count > 0 && _focusIndex >= 0 && _focusIndex < _tiles.Count)
        {
            stage.SetAttributeOverride("aria-valuetext", NameOf(_focusIndex));
        }
    }

    private int HitTestTile(Point localPoint)
    {
        // Selected tile sits on top, so test it first.
        int selected = ResolveSelectedIndex();
        if (selected >= 0 && selected < _tiles.Count && _tiles[selected].Shown.Contains(localPoint))
        {
            return selected;
        }

        for (int i = _tiles.Count - 1; i >= 0; i--)
        {
            if (i == selected) continue;
            if (_tiles[i].Shown.Contains(localPoint))
            {
                return i;
            }
        }
        return -1;
    }

    private Point ToSurfaceLocal(PointerEvent e)
    {
        if (_surfaceRef.Current is { } surface)
        {
            var r = surface.GetBoundingClientRect();
            return new Point(e.Position.X - r.Left, e.Position.Y - r.Top);
        }
        return e.Position;
    }

    private void HandlePointerMove(PointerEvent e)
    {
        var local = ToSurfaceLocal(e);
        int hit = HitTestTile(local);
        if (hit != _hoveredIndex)
        {
            _hoveredIndex = hit;
            if (_stageRef.Current is { } stage)
            {
                stage.SetStyleOverride("cursor", hit >= 0 && IsSelectionEnabled ? "pointer" : "default");
            }
            if (ArcThemeManager.Peek().MotionLevel == ArcMotionLevel.Full && Root?.Clock is not null)
            {
                EnsureAnimTimer();
            }
            else
            {
                for (int i = 0; i < _tiles.Count; i++)
                {
                    _tiles[i].HoverProgress = i == _hoveredIndex ? 1f : 0f;
                }
                InvalidateSurfacePaint();
            }
        }
    }

    private void HandlePointerLeave(PointerEvent e)
    {
        _pressedIndex = -1;
        if (_hoveredIndex != -1)
        {
            _hoveredIndex = -1;
            if (_stageRef.Current is { } stage)
            {
                stage.SetStyleOverride("cursor", "default");
            }
            if (ArcThemeManager.Peek().MotionLevel == ArcMotionLevel.Full && Root?.Clock is not null)
            {
                EnsureAnimTimer();
            }
            else
            {
                for (int i = 0; i < _tiles.Count; i++)
                {
                    _tiles[i].HoverProgress = 0f;
                }
                InvalidateSurfacePaint();
            }
        }
    }

    private void HandlePointerDown(PointerEvent e)
    {
        if (e.Button != AwAUI.Platform.PointerButtons.Left)
        {
            return;
        }
        var local = ToSurfaceLocal(e);
        int hit = HitTestTile(local);
        _pressedIndex = hit;
        if (hit >= 0)
        {
            _focusIndex = hit;
            _focusVisible = false;
            _stageRef.Current?.Focus();
            SyncStageAttributes();
            InvalidateSurfacePaint();
        }
    }

    private void HandlePointerUp(PointerEvent e)
    {
        if (e.Button != AwAUI.Platform.PointerButtons.Left)
        {
            return;
        }
        int pressed = _pressedIndex;
        _pressedIndex = -1;
        if (pressed < 0)
        {
            return;
        }
        var local = ToSurfaceLocal(e);
        int hit = HitTestTile(local);
        if (hit == pressed)
        {
            ToggleSelection(hit);
            e.PreventDefault();
        }
    }

    private void HandlePointerCancel(PointerEvent e)
    {
        _pressedIndex = -1;
    }

    private void HandleFocus(FocusEvent e)
    {
        _isStageFocused = true;
        SyncStageAttributes();
        InvalidateSurfacePaint();
    }

    private void HandleBlur(FocusEvent e)
    {
        _isStageFocused = false;
        _focusVisible = false;
        InvalidateSurfacePaint();
    }

    private void HandleKeyDown(KeyEvent e)
    {
        if (_tiles.Count == 0 || e.Modifiers != AwAUI.Platform.KeyModifiers.None)
        {
            return;
        }

        int target;
        switch (e.Key)
        {
            case "ArrowLeft":
                target = _focusIndex - 1;
                break;
            case "ArrowRight":
                target = _focusIndex + 1;
                break;
            case "ArrowUp":
                target = FindSpatialNeighbour(_focusIndex, up: true);
                break;
            case "ArrowDown":
                target = FindSpatialNeighbour(_focusIndex, up: false);
                break;
            case "Home":
                target = 0;
                break;
            case "End":
                target = _tiles.Count - 1;
                break;
            case "Enter":
            case " ":
            case "Space":
            case "Spacebar":
                _focusVisible = true;
                ToggleSelection(_focusIndex);
                e.PreventDefault();
                return;
            case "Escape":
                if (ResolveSelectedIndex() >= 0)
                {
                    SetSelection(-1);
                    e.PreventDefault();
                }
                return;
            default:
                return;
        }

        e.PreventDefault();
        _focusVisible = true;
        if (target >= 0 && target < _tiles.Count)
        {
            _focusIndex = target;
            SyncStageAttributes();
        }
        InvalidateSurfacePaint();
    }

    private int FindSpatialNeighbour(int index, bool up)
    {
        int count = _tiles.Count;
        if (count == 0) return -1;
        Span<Rect> targets = count <= 64 ? stackalloc Rect[count] : new Rect[count];
        for (int i = 0; i < count; i++)
        {
            targets[i] = _tiles[i].Target;
        }
        return PhotoGridLayoutEngine.Neighbour(targets, index, up);
    }

    // Vector & Bitmap Canvas Painting -----------------------------------------------------------------------------

    private void PaintSurface(DrawingSurfacePaintContext ctx)
    {
        var dc = ctx.DrawingContext;
        var textEngine = ctx.TextEngine;
        var tokens = ArcThemeManager.PeekTokens();
        float cornerFactor = (float)(ArcThemeManager.Peek().CornerFactor ?? 1.0);
        float tileRadius = MathF.Max(0f, MathF.Round(BaseTileRadius * cornerFactor * 100f) / 100f);
        float focusRadius = MathF.Max(0f, MathF.Round(BaseFocusRadius * cornerFactor * 100f) / 100f);

        // If layout width changed cleanly before OnContentBoxChanged fired, ensure targets match
        if (ctx.ContentBox.Width > 0.5f && !_laidOut)
        {
            ComputeTargets(ctx.ContentBox.Width);
            _measuredWidth = ctx.ContentBox.Width;
            for (int i = 0; i < _tiles.Count; i++)
            {
                _tiles[i].From = _tiles[i].Shown = _tiles[i].Target = _rects[i];
                _tiles[i].Opacity = 1f;
                _tiles[i].IsEntering = false;
            }
            _laidOut = true;
        }

        int selected = ResolveSelectedIndex();
        bool fullMotion = ArcThemeManager.Peek().MotionLevel == ArcMotionLevel.Full;

        // 1. Leaving tiles fade out behind active tiles
        for (int i = 0; i < _leaving.Count; i++)
        {
            PaintTile(dc, _leaving[i], isSelected: false, tileRadius, fullMotion, tokens, textEngine);
        }

        // 2. Regular tiles (neither selected nor currently hovered)
        for (int i = 0; i < _tiles.Count; i++)
        {
            if (i == selected || i == _hoveredIndex) continue;
            PaintTile(dc, _tiles[i], isSelected: false, tileRadius, fullMotion, tokens, textEngine);
        }

        // 3. Hovered (non-selected) tile painted above regular neighbours so its lift shadow is crisp
        if (_hoveredIndex >= 0 && _hoveredIndex < _tiles.Count && _hoveredIndex != selected)
        {
            PaintTile(dc, _tiles[_hoveredIndex], isSelected: false, tileRadius, fullMotion, tokens, textEngine);
        }

        // 4. Selected tile painted on top so it glides cleanly above siblings during expand/collapse
        if (selected >= 0 && selected < _tiles.Count)
        {
            PaintTile(dc, _tiles[selected], isSelected: true, tileRadius, fullMotion, tokens, textEngine);
        }

        // 5. Keyboard focus ring (matches official LazyFocusRing: -3px margin, RadiusStep15)
        if (_isStageFocused && _focusVisible && _focusIndex >= 0 && _focusIndex < _tiles.Count)
        {
            var focused = _tiles[_focusIndex];
            if (focused.Opacity > 0.1f && focused.Shown.Width > 1f && focused.Shown.Height > 1f)
            {
                Rect focusRect = new(
                    focused.Shown.X - FocusRingOutset,
                    focused.Shown.Y - FocusRingOutset,
                    focused.Shown.Width + FocusRingOutset * 2f,
                    focused.Shown.Height + FocusRingOutset * 2f);
                var focusRr = new RoundRect(focusRect, focusRadius);
                dc.StrokeRoundRect(in focusRr, tokens.FocusRing, s_focusStroke);
            }
        }
    }

    private void PaintTile(
        DrawingContext dc,
        TileState tile,
        bool isSelected,
        float tileRadius,
        bool fullMotion,
        ArcDesignTokens tokens,
        TextEngine textEngine)
    {
        float opacity = Math.Clamp(tile.Opacity, 0f, 1f);
        Rect rect = tile.Shown;
        if (opacity <= 0.004f || rect.Width <= 0.5f || rect.Height <= 0.5f)
        {
            return;
        }

        bool pushedLayer = opacity < 0.995f;
        if (pushedLayer)
        {
            dc.PushLayer(new LayerOptions(opacity));
        }

        float effectiveRadius = MathF.Min(tileRadius, MathF.Min(rect.Width, rect.Height) * 0.5f);
        var faceRr = new RoundRect(rect, effectiveRadius);

        // Elevation shadow for selected hero tile or hovered tile
        if (isSelected)
        {
            var heroShadow = new BoxShadow(
                offsetX: 0f,
                offsetY: 10f,
                blur: 24f,
                spread: -4f,
                color: ArcSpecialParts.WithAlpha(Color.Black, tokens.IsDark ? 0.48f : 0.20f));
            dc.DrawBoxShadow(in faceRr, in heroShadow);
        }
        else if (tile.HoverProgress > 0.02f && !tile.IsLeaving)
        {
            float h = tile.HoverProgress;
            var hoverShadow = new BoxShadow(
                offsetX: 0f,
                offsetY: 4f * h,
                blur: 12f * h,
                spread: -2f,
                color: ArcSpecialParts.WithAlpha(Color.Black, (tokens.IsDark ? 0.34f : 0.14f) * h));
            dc.DrawBoxShadow(in faceRr, in hoverShadow);
        }

        // Clipped rounded photo face
        dc.Save();
        dc.ClipRoundRect(in faceRr, antiAlias: true);

        // Placeholder surface behind image (official SurfaceMuted)
        dc.FillRect(rect, tokens.SurfaceMuted);

        // Subtle inner hover zoom (1.0 -> 1.03x) inside clipped frame in full motion
        bool isZooming = !isSelected && !tile.IsLeaving && fullMotion && tile.HoverProgress > 0.005f;
        Rect artRect = isZooming
            ? PhotoGridLayoutEngine.Scale(rect, 1.0 + 0.03 * tile.HoverProgress)
            : rect;

        PhotoGridArt.PaintPhotoFace(dc, artRect, tile.Photo, tile.Index, allowSceneCache: !isZooming);

        // Editorial caption scrim on selected hero photo or hovered tile
        if (ShowCaptionOnHover && !tile.IsLeaving)
        {
            float reveal = isSelected
                ? (float)Math.Clamp(_reflowActive ? _reflowProgress : 1.0, 0.0, 1.0)
                : tile.HoverProgress;
            if (reveal > 0.02f)
            {
                PhotoGridArt.PaintCaptionOverlay(
                    dc,
                    rect,
                    tile.Photo.Title,
                    tile.Photo.Description,
                    tile.Index,
                    _tiles.Count,
                    isSelected,
                    reveal,
                    textEngine);
            }
        }

        // Subtle inner hairline stroke for crisp separation on matching light/dark backgrounds
        Color hairline = tokens.IsDark
            ? new Color(1f, 1f, 1f, 0.10f)
            : new Color(0f, 0f, 0f, 0.08f);
        var innerRect = new Rect(rect.X + 0.5f, rect.Y + 0.5f, MathF.Max(0f, rect.Width - 1f), MathF.Max(0f, rect.Height - 1f));
        var innerRr = new RoundRect(innerRect, MathF.Max(0f, effectiveRadius - 0.5f));
        dc.StrokeRoundRect(in innerRr, hairline, s_hairlineStroke);

        dc.Restore();

        // Official 2px Accent selection ring around selected photo
        if (isSelected)
        {
            float half = SelectedRingThickness * 0.5f;
            var ringRect = new Rect(
                rect.X + half,
                rect.Y + half,
                MathF.Max(0f, rect.Width - SelectedRingThickness),
                MathF.Max(0f, rect.Height - SelectedRingThickness));
            var ringRr = new RoundRect(ringRect, MathF.Max(0f, effectiveRadius - half));
            dc.StrokeRoundRect(in ringRr, tokens.Accent, s_selectedRingStroke);
        }

        if (pushedLayer)
        {
            dc.PopLayer();
        }
    }
}
