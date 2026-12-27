using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using AwAUI.Tailwind;
using AwAUI.Text;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Pdf;

public enum PdfSidebarTab
{
    Thumbnails,
    Outline,
}

/// <summary>Page layout mode for <see cref="PdfViewer"/>.</summary>
public enum PdfLayoutMode
{
    /// <summary>Displays one page centered in the viewport.</summary>
    Single,

    /// <summary>Stacks pages vertically inside a scrollable continuous viewport.</summary>
    Continuous,
}

/// <summary>Automatic viewport fit mode for <see cref="PdfViewer"/>.</summary>
public enum PdfFitMode
{
    /// <summary>Uses the caller's explicit zoom factor.</summary>
    Custom,

    /// <summary>Scales pages so page width fits the stage width.</summary>
    FitWidth,

    /// <summary>Scales pages so an entire page fits within the stage viewport.</summary>
    FitPage,
}

/// <summary>
/// Full-featured PDF viewer component for AwAUI supporting page rendering, thumbnails sidebar,
/// outline/TOC navigation, NFKC/whole-word full-document search with highlights, text selection,
/// internal &amp; safe-scheme external links (<see cref="PdfLinkPolicy"/>), zoom/rotation, and password prompt state.
/// </summary>
public sealed partial class PdfViewer : Component
{
    private readonly State<int> _revision = new(0);
    private readonly State<int> _currentPage = new(0);
    private readonly State<double> _zoom = new(1.0);
    private readonly State<int> _rotation = new(0);
    private readonly State<PdfLayoutMode> _layoutMode = new(PdfLayoutMode.Single);
    private readonly State<PdfFitMode> _fitMode = new(PdfFitMode.FitPage);
    private readonly State<bool> _sidebarOpen = new(true);
    private readonly State<PdfSidebarTab> _sidebarTab = new(PdfSidebarTab.Thumbnails);
    private readonly State<bool> _searchOpen = new(false);
    private readonly State<string> _searchQuery = new(string.Empty);
    private readonly State<int> _activeMatchIndex = new(-1);
    private readonly State<string> _passwordInput = new(string.Empty);
    private readonly State<PdfInteractionMode> _interactionMode = new(PdfInteractionMode.SelectText);
    private readonly State<string?> _selectedBoxId = new((string?)null);
    private readonly Ref<Element> _canvasRef = new();

    private PdfDocument? _lastDocument;
    private PdfPageImage? _renderedPage;
    private int _renderedPageIndex = -1;
    private int _renderedWidth;
    private int _renderedHeight;
    private readonly Dictionary<int, PdfPageImage> _thumbnails = new();
    private readonly Dictionary<(int PageIndex, int Width, int Height, int Rotation), PdfPageImage> _continuousPages = new();
    private readonly Queue<(int PageIndex, int Width, int Height, int Rotation)> _continuousPageOrder = new();
    private const int MaxCachedContinuousPages = 24;
    private float _lastStageWidth = 688f;
    private float _lastStageHeight = 596f;
    private bool _layoutModeInitialized;
    private bool _interactionModeInitialized;
    private readonly List<PdfBoxAnnotation> _manualBoxes = new();
    private int _nextBoxId;
    private bool _drawingBox;
    private Point _boxDrawStart;
    private Point _boxDrawCurrent;
    private Size _stagePageRawSize;
    private int _stagePageIndex;
    private readonly List<PdfBoxAnnotation> _stagePageBoxes = new();
    private string? _stageSelectedBoxId;
    private IReadOnlyList<PdfOutlineItem> _outline = [];
    private PdfPageText? _currentPageText;
    private IReadOnlyList<PdfLink> _currentLinks = [];
    private IReadOnlyList<PdfSearchMatch> _matches = [];
    private int _selAnchor = -1;
    private int _selCaret = -1;
    private bool _selecting;
    private int _buildCount;
    private int _paintVersion;
    private PdfPageImage? _stageBitmap;
    private float _stagePageW;
    private float _stagePageH;
    private float _stageSx = 1f;
    private float _stageSy = 1f;
    private List<PdfSearchMatch> _stagePageMatches = new();
    private PdfSearchMatch? _stageActiveMatch;
    private readonly Action<DrawingSurfacePaintContext> _drawStage;

    internal int BuildCount => _buildCount;

    public PdfViewer()
    {
        _drawStage = PaintStageCanvas;
    }

    public PdfDocument? Document { get; set; }
    public PdfSource? Source { get; set; }
    public PdfErrorKind? ErrorKind { get; set; }
    public string? ErrorMessage { get; set; }
    public bool ShowToolbar { get; set; } = true;
    public bool ShowSidebar { get; set; } = true;
    /// <summary>Initial page layout mode (<see cref="PdfLayoutMode.Single"/> or <see cref="PdfLayoutMode.Continuous"/>).</summary>
    public PdfLayoutMode DefaultLayoutMode { get; set; } = PdfLayoutMode.Single;
    public float Width { get; set; } = 920f;
    public float Height { get; set; } = 640f;
    public Action<int>? OnPageChanged { get; set; }
    public Action<Uri>? OnExternalLinkClick { get; set; }
    public Action<string>? OnPasswordSubmit { get; set; }
    public Action<string>? OnSelectionChanged { get; set; }
    /// <summary>External/programmatic box annotations to display on pages (e.g., OCR bounding boxes).</summary>
    public IReadOnlyList<PdfBoxAnnotation>? BoxAnnotations { get; set; }
    /// <summary>Enables interactive manual rectangle annotation drawing and the toolbar draw-box toggle.</summary>
    public bool AllowManualBoxAnnotation { get; set; }
    /// <summary>Initial canvas interaction mode (<see cref="PdfInteractionMode.SelectText"/> or <see cref="PdfInteractionMode.DrawBox"/>).</summary>
    public PdfInteractionMode DefaultInteractionMode { get; set; } = PdfInteractionMode.SelectText;
    /// <summary>Optional controlled selected box annotation id.</summary>
    public string? SelectedAnnotationId { get; set; }
    /// <summary>Default stroke color for box annotations when <see cref="PdfBoxAnnotation.StrokeColor"/> is null.</summary>
    public Color? DefaultBoxStrokeColor { get; set; }
    /// <summary>Default fill color for box annotations when <see cref="PdfBoxAnnotation.FillColor"/> is null.</summary>
    public Color? DefaultBoxFillColor { get; set; }
    /// <summary>Invoked when a user finishes drawing a new box annotation manually.</summary>
    public Action<PdfBoxAnnotation>? OnBoxAnnotationAdded { get; set; }
    /// <summary>Invoked when the selected box annotation changes (or is cleared with <c>null</c>).</summary>
    public Action<PdfBoxAnnotation?>? OnBoxAnnotationSelected { get; set; }
    /// <summary>Invoked when a manual box annotation is removed.</summary>
    public Action<PdfBoxAnnotation>? OnBoxAnnotationRemoved { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    public int CurrentPageIndex => _currentPage.Peek();
    public double CurrentZoom => _zoom.Peek();
    public int RotationDegrees => _rotation.Peek();
    /// <summary>Active page layout mode (<see cref="PdfLayoutMode.Single"/> or <see cref="PdfLayoutMode.Continuous"/>).</summary>
    public PdfLayoutMode CurrentLayoutMode => _layoutMode.Peek();
    /// <summary>Active fit mode (<see cref="PdfFitMode.Custom"/>, <see cref="PdfFitMode.FitWidth"/>, or <see cref="PdfFitMode.FitPage"/>).</summary>
    public PdfFitMode CurrentFitMode => _fitMode.Peek();
    public IReadOnlyList<PdfOutlineItem> Outline => _outline;
    public IReadOnlyList<PdfSearchMatch> SearchMatches => _matches;
    public int ActiveMatchIndex => _activeMatchIndex.Peek();
    /// <summary>Active canvas interaction mode.</summary>
    public PdfInteractionMode CurrentInteractionMode => _interactionMode.Peek();
    /// <summary>Currently selected box annotation id (controlled <see cref="SelectedAnnotationId"/> or uncontrolled).</summary>
    public string? ActiveAnnotationId => SelectedAnnotationId ?? _selectedBoxId.Peek();
    /// <summary>Boxes drawn manually by the user or added via <see cref="AddBoxAnnotation"/>.</summary>
    public IReadOnlyList<PdfBoxAnnotation> ManualBoxAnnotations => _manualBoxes;
    /// <summary>All box annotations currently shown (external <see cref="BoxAnnotations"/> followed by manual annotations).</summary>
    public IReadOnlyList<PdfBoxAnnotation> AllBoxAnnotations
    {
        get
        {
            var external = BoxAnnotations;
            if (external is null || external.Count == 0) return _manualBoxes;
            if (_manualBoxes.Count == 0) return external;
            var combined = new List<PdfBoxAnnotation>(external.Count + _manualBoxes.Count);
            combined.AddRange(external);
            combined.AddRange(_manualBoxes);
            return combined;
        }
    }

    public string SelectedText
    {
        get
        {
            if (_currentPageText is null || _selAnchor < 0 || _selCaret < 0 || _selAnchor == _selCaret) return string.Empty;
            int s = Math.Min(_selAnchor, _selCaret);
            int e = Math.Max(_selAnchor, _selCaret);
            return _currentPageText.Text[s..Math.Min(e, _currentPageText.Text.Length)];
        }
    }

    protected override void OnUnmount()
    {
        DisposeImages();
    }

    public void GoToPage(int pageIndex)
    {
        if (Document is null || Document.PageCount <= 0) return;
        int clamped = Math.Clamp(pageIndex, 0, Document.PageCount - 1);
        if (clamped != _currentPage.Peek())
        {
            _selAnchor = _selCaret = -1;
            _currentPage.Value = clamped;
            OnPageChanged?.Invoke(clamped);
            SyncCurrentPageData(Document, clamped);
        }
    }

    public void SetZoom(double zoom)
    {
        _fitMode.Value = PdfFitMode.Custom;
        _zoom.Value = Math.Clamp(zoom, 0.25, 4.0);
    }

    /// <summary>Switches between single-page and continuous vertical scroll layout modes.</summary>
    public void SetLayoutMode(PdfLayoutMode mode)
    {
        _layoutModeInitialized = true;
        _layoutMode.Value = mode;
    }

    /// <summary>Toggles between <see cref="PdfLayoutMode.Single"/> and <see cref="PdfLayoutMode.Continuous"/>.</summary>
    public void ToggleLayoutMode()
        => SetLayoutMode(_layoutMode.Peek() == PdfLayoutMode.Continuous ? PdfLayoutMode.Single : PdfLayoutMode.Continuous);

    /// <summary>Scales pages to fit the viewport width.</summary>
    public void FitWidth()
    {
        _fitMode.Value = PdfFitMode.FitWidth;
        _zoom.Value = ComputeFitZoom(PdfFitMode.FitWidth, _currentPage.Peek(), _rotation.Peek(), _lastStageWidth, _lastStageHeight);
    }

    /// <summary>Scales pages so an entire page fits inside the viewport.</summary>
    public void FitPage()
    {
        _fitMode.Value = PdfFitMode.FitPage;
        _zoom.Value = 1.0;
    }

    private double ComputeFitZoom(PdfFitMode mode, int pageIdx, int rotation, float stageW, float stageH)
    {
        if (mode != PdfFitMode.FitWidth || Document is null || Document.PageCount <= 0)
        {
            return 1.0;
        }
        var raw = Document.GetPageSize(Math.Clamp(pageIdx, 0, Document.PageCount - 1));
        bool quarter = (rotation % 180) != 0;
        float effW = MathF.Max(1f, quarter ? raw.Height : raw.Width);
        float effH = MathF.Max(1f, quarter ? raw.Width : raw.Height);
        float availW = MathF.Max(1f, stageW - 32f);
        float availH = MathF.Max(1f, stageH - 32f);
        float baseScale = MathF.Min(availW / effW, availH / effH);
        float widthScale = availW / effW;
        return Math.Clamp(widthScale / MathF.Max(0.01f, baseScale), 0.25, 4.0);
    }

    public void RotateClockwise()
    {
        _rotation.Value = (_rotation.Peek() + 90) % 360;
    }

    /// <summary>Switches between text selection and manual rectangle box annotation drawing.</summary>
    public void SetInteractionMode(PdfInteractionMode mode)
    {
        _interactionModeInitialized = true;
        _drawingBox = false;
        _selecting = false;
        _interactionMode.Value = mode;
    }

    /// <summary>Selects a box annotation by id, or clears the selection when <paramref name="id"/> is null.</summary>
    public void SelectAnnotation(string? id)
    {
        if (SelectedAnnotationId is null)
        {
            _selectedBoxId.Value = id;
        }
        _stageSelectedBoxId = id;
        PdfBoxAnnotation? found = id is null ? null : FindAnnotationById(id);
        OnBoxAnnotationSelected?.Invoke(found);
        InvalidateCanvasSurface();
    }

    /// <summary>Appends a manual box annotation and repaints the viewer.</summary>
    public void AddBoxAnnotation(PdfBoxAnnotation annotation)
    {
        ArgumentNullException.ThrowIfNull(annotation);
        _manualBoxes.Add(annotation);
        _revision.Value = _revision.Peek() + 1;
    }

    /// <summary>Removes a manually added box annotation by <paramref name="id"/>.</summary>
    public bool RemoveBoxAnnotation(string id)
    {
        if (string.IsNullOrEmpty(id)) return false;
        for (int i = 0; i < _manualBoxes.Count; i++)
        {
            if (string.Equals(_manualBoxes[i].Id, id, StringComparison.Ordinal))
            {
                var removed = _manualBoxes[i];
                _manualBoxes.RemoveAt(i);
                if (string.Equals(_selectedBoxId.Peek(), id, StringComparison.Ordinal))
                {
                    _selectedBoxId.Value = null;
                    OnBoxAnnotationSelected?.Invoke(null);
                }
                OnBoxAnnotationRemoved?.Invoke(removed);
                _revision.Value = _revision.Peek() + 1;
                return true;
            }
        }
        return false;
    }

    /// <summary>Removes all manually added box annotations.</summary>
    public void ClearManualBoxAnnotations()
    {
        if (_manualBoxes.Count == 0) return;
        _manualBoxes.Clear();
        if (_selectedBoxId.Peek() is { } sel && FindAnnotationById(sel) is null)
        {
            _selectedBoxId.Value = null;
            OnBoxAnnotationSelected?.Invoke(null);
        }
        _revision.Value = _revision.Peek() + 1;
    }

    private PdfBoxAnnotation? FindAnnotationById(string id)
    {
        if (BoxAnnotations is { } ext)
        {
            for (int i = 0; i < ext.Count; i++)
            {
                if (string.Equals(ext[i].Id, id, StringComparison.Ordinal)) return ext[i];
            }
        }
        for (int i = 0; i < _manualBoxes.Count; i++)
        {
            if (string.Equals(_manualBoxes[i].Id, id, StringComparison.Ordinal)) return _manualBoxes[i];
        }
        return null;
    }

    private bool IsManualAnnotation(string? id)
    {
        if (string.IsNullOrEmpty(id)) return false;
        for (int i = 0; i < _manualBoxes.Count; i++)
        {
            if (string.Equals(_manualBoxes[i].Id, id, StringComparison.Ordinal)) return true;
        }
        return false;
    }

    private void CollectPageBoxes(int pageIndex, List<PdfBoxAnnotation> target)
    {
        target.Clear();
        if (BoxAnnotations is { } ext)
        {
            for (int i = 0; i < ext.Count; i++)
            {
                if (ext[i].PageIndex == pageIndex) target.Add(ext[i]);
            }
        }
        for (int i = 0; i < _manualBoxes.Count; i++)
        {
            if (_manualBoxes[i].PageIndex == pageIndex) target.Add(_manualBoxes[i]);
        }
    }

    public void SelectRange(int startChar, int endChar)
    {
        if (_currentPageText is null) return;
        _selAnchor = Math.Clamp(startChar, 0, _currentPageText.Text.Length);
        _selCaret = Math.Clamp(endChar, 0, _currentPageText.Text.Length);
        OnSelectionChanged?.Invoke(SelectedText);
        _revision.Value = _revision.Peek() + 1;
    }

    public async Task<IReadOnlyList<PdfSearchMatch>> SearchAsync(
        string query,
        PdfSearchOptions options = default,
        CancellationToken cancellationToken = default)
    {
        _searchQuery.Value = query ?? string.Empty;
        if (Document is null || string.IsNullOrWhiteSpace(query))
        {
            _matches = [];
            _activeMatchIndex.Value = -1;
            _revision.Value = _revision.Peek() + 1;
            return _matches;
        }

        var cache = new PdfPageTextCache(Document);
        var searcher = new PdfSearcher(cache, Document.PageCount);
        _matches = await searcher.SearchAllAsync(query, options, cancellationToken).ConfigureAwait(false);
        _activeMatchIndex.Value = _matches.Count > 0 ? 0 : -1;
        if (_matches.Count > 0)
        {
            GoToPage(_matches[0].PageIndex);
        }
        _revision.Value = _revision.Peek() + 1;
        return _matches;
    }

    public void NextMatch()
    {
        if (_matches.Count == 0) return;
        int next = (_activeMatchIndex.Peek() + 1) % _matches.Count;
        _activeMatchIndex.Value = next;
        GoToPage(_matches[next].PageIndex);
    }

    public void PreviousMatch()
    {
        if (_matches.Count == 0) return;
        int prev = (_activeMatchIndex.Peek() - 1 + _matches.Count) % _matches.Count;
        _activeMatchIndex.Value = prev;
        GoToPage(_matches[prev].PageIndex);
    }

    public bool ActivateLink(PdfLink link)
    {
        ArgumentNullException.ThrowIfNull(link);
        if (link.Destination is { } dest)
        {
            GoToPage(dest.PageIndex);
            return true;
        }
        if (link.Uri is { } uri && PdfLinkPolicy.IsAllowed(uri))
        {
            OnExternalLinkClick?.Invoke(uri);
            return true;
        }
        return false;
    }

    private void SyncDocument(PdfDocument? doc)
    {
        if (ReferenceEquals(_lastDocument, doc)) return;
        DisposeImages();
        _lastDocument = doc;
        _outline = [];
        _currentPageText = null;
        _currentLinks = [];
        _matches = [];
        _selAnchor = _selCaret = -1;

        if (doc is null) return;

        var outlineTask = doc.GetOutlineAsync(CancellationToken.None);
        if (outlineTask.IsCompletedSuccessfully) _outline = outlineTask.Result;
        SyncCurrentPageData(doc, Math.Clamp(_currentPage.Peek(), 0, Math.Max(0, doc.PageCount - 1)));
    }

    private void SyncCurrentPageData(PdfDocument doc, int pageIndex)
    {
        if (doc.PageCount <= 0) return;
        var textTask = doc.GetPageTextAsync(pageIndex, CancellationToken.None);
        if (textTask.IsCompletedSuccessfully) _currentPageText = textTask.Result;
        var linksTask = doc.GetLinksAsync(pageIndex, CancellationToken.None);
        if (linksTask.IsCompletedSuccessfully) _currentLinks = linksTask.Result;
    }

    private PdfPageImage? EnsurePageBitmap(PdfDocument doc, int pageIndex, int pixelW, int pixelH, int rotation)
    {
        if (_renderedPage is not null &&
            _renderedPageIndex == pageIndex &&
            _renderedWidth == pixelW &&
            _renderedHeight == pixelH)
        {
            return _renderedPage;
        }

        _renderedPage?.Dispose();
        _renderedPage = null;
        var vt = doc.RenderAsync(new PdfPageRenderRequest(pageIndex, pixelW, pixelH, rotation, false), CancellationToken.None);
        if (vt.IsCompletedSuccessfully)
        {
            _renderedPage = vt.Result;
            _renderedPageIndex = pageIndex;
            _renderedWidth = pixelW;
            _renderedHeight = pixelH;
        }
        return _renderedPage;
    }

    private PdfPageImage? EnsureThumbnail(PdfDocument doc, int pageIndex)
    {
        if (_thumbnails.TryGetValue(pageIndex, out var cached)) return cached;
        var vt = doc.RenderAsync(new PdfPageRenderRequest(pageIndex, 72, 92, 0, true), CancellationToken.None);
        if (vt.IsCompletedSuccessfully && vt.Result is { } img)
        {
            _thumbnails[pageIndex] = img;
            return img;
        }
        return null;
    }

    private PdfPageImage? EnsureContinuousPageBitmap(PdfDocument doc, int pageIndex, int pixelW, int pixelH, int rotation)
    {
        var key = (pageIndex, pixelW, pixelH, rotation);
        if (_continuousPages.TryGetValue(key, out var cached))
        {
            return cached;
        }

        var vt = doc.RenderAsync(new PdfPageRenderRequest(pageIndex, pixelW, pixelH, rotation, false), CancellationToken.None);
        if (!vt.IsCompletedSuccessfully || vt.Result is not { } img)
        {
            return null;
        }

        while (_continuousPages.Count >= MaxCachedContinuousPages && _continuousPageOrder.Count > 0)
        {
            var oldest = _continuousPageOrder.Dequeue();
            if (_continuousPages.Remove(oldest, out var evicted))
            {
                evicted.Dispose();
            }
        }

        _continuousPages[key] = img;
        _continuousPageOrder.Enqueue(key);
        return img;
    }

    private void DisposeImages()
    {
        _renderedPage?.Dispose();
        _renderedPage = null;
        _renderedPageIndex = -1;
        foreach (var img in _thumbnails.Values) img.Dispose();
        _thumbnails.Clear();
        foreach (var img in _continuousPages.Values) img.Dispose();
        _continuousPages.Clear();
        _continuousPageOrder.Clear();
    }

    protected override Node Build()
    {
        _buildCount++;
        _ = _revision.Value;
        var doc = Document;
        SyncDocument(doc);

        if (!_layoutModeInitialized)
        {
            _layoutModeInitialized = true;
            _layoutMode.Value = DefaultLayoutMode;
        }
        if (!_interactionModeInitialized)
        {
            _interactionModeInitialized = true;
            _interactionMode.Value = DefaultInteractionMode;
        }

        int pageIdx = doc is not null && doc.PageCount > 0 ? Math.Clamp(_currentPage.Value, 0, doc.PageCount - 1) : 0;
        if (doc is not null && _currentPageText is null) SyncCurrentPageData(doc, pageIdx);
        var layoutMode = _layoutMode.Value;
        var fitMode = _fitMode.Value;
        var interactionMode = _interactionMode.Value;
        string? selectedBoxId = SelectedAnnotationId ?? _selectedBoxId.Value;
        int rotation = _rotation.Value;
        bool sidebarOpen = ShowSidebar && _sidebarOpen.Value;
        var sidebarTab = _sidebarTab.Value;
        bool searchOpen = _searchOpen.Value;
        float totalW = Math.Clamp(Width, 320f, 2400f);
        float totalH = Math.Clamp(Height, 240f, 1600f);
        float sideW = sidebarOpen ? 200f : 0f;
        float stageW = MathF.Max(220f, totalW - sideW);
        float stageH = MathF.Max(180f, totalH - (ShowToolbar ? 44f : 0f) - (searchOpen ? 40f : 0f));
        _lastStageWidth = stageW;
        _lastStageHeight = stageH;
        double zoom = fitMode switch
        {
            PdfFitMode.FitWidth => ComputeFitZoom(PdfFitMode.FitWidth, pageIdx, rotation, stageW, stageH),
            PdfFitMode.FitPage => 1.0,
            _ => _zoom.Value,
        };

        var rows = new NodeList(3);

        if (ShowToolbar)
        {
            rows.Add(BuildToolbar(doc, pageIdx, zoom, layoutMode, fitMode, interactionMode, selectedBoxId, sidebarOpen, searchOpen));
        }

        if (searchOpen)
        {
            rows.Add(BuildSearchBar());
        }

        Node body;
        if (ErrorKind == PdfErrorKind.PasswordRequired)
        {
            body = BuildPasswordPrompt();
        }
        else if (ErrorKind is { } err)
        {
            body = BuildErrorState(err, ErrorMessage);
        }
        else if (doc is null)
        {
            body = BuildEmptyState();
        }
        else
        {
            var bodyChildren = new NodeList(2);
            if (sidebarOpen)
            {
                bodyChildren.Add(BuildSidebar(doc, pageIdx, sidebarTab, sideW, stageH));
            }
            bodyChildren.Add(layoutMode == PdfLayoutMode.Continuous
                ? BuildContinuousStage(doc, pageIdx, zoom, rotation, stageW, stageH)
                : BuildStage(doc, pageIdx, zoom, rotation, stageW, stageH));

            body = new Div
            {
                Class = "flex flex-1 min-h-0 overflow-hidden",
                Style = string.Format(CultureInfo.InvariantCulture, "height: {0:0.##}px;", stageH),
                Children = bodyChildren,
            };
        }

        rows.Add(body);

        var root = new Div
        {
            Style = string.Format(CultureInfo.InvariantCulture, "width: {0:0.##}px;", totalW),
            Children = rows,
        };
        root.Attributes["data-slot"] = "arc-pdf-viewer";
        root.Attributes["data-page"] = (pageIdx + 1).ToString(CultureInfo.InvariantCulture);
        root.Attributes["data-layout"] = layoutMode == PdfLayoutMode.Continuous ? "continuous" : "single";
        root.Attributes["data-fit-mode"] = fitMode switch
        {
            PdfFitMode.FitWidth => "fit-width",
            PdfFitMode.FitPage => "fit-page",
            _ => "custom",
        };
        root.Attributes["data-interaction-mode"] = interactionMode == PdfInteractionMode.DrawBox ? "draw-box" : "select-text";
        if (doc is not null)
        {
            root.Attributes["data-page-count"] = doc.PageCount.ToString(CultureInfo.InvariantCulture);
        }
        if (Rest is { Count: > 0 }) root.MergeAttributes(Rest);
        root.Class = TailwindMerge.Cn("flex flex-col overflow-hidden rounded-panel border border-border bg-surface text-foreground shadow-resting", root.Class.Text, Class);
        return root;
    }

    private Node BuildToolbar(PdfDocument? doc, int pageIdx, double zoom, PdfLayoutMode layoutMode, PdfFitMode fitMode, PdfInteractionMode interactionMode, string? selectedBoxId, bool sidebarOpen, bool searchOpen)
    {
        int count = doc?.PageCount ?? 0;
        string title = doc?.Info.Title ?? Source?.DisplayName ?? "PDF Viewer";
        string pageText = count > 0 ? $"{doc?.GetPageLabel(pageIdx) ?? (pageIdx + 1).ToString(CultureInfo.InvariantCulture)} / {count}" : "0 / 0";
        string zoomText = $"{Math.Round(zoom * 100)}%";

        var singleBtn = ToolBtn("Single", () => SetLayoutMode(PdfLayoutMode.Single), active: layoutMode == PdfLayoutMode.Single);
        singleBtn.Attributes["data-slot"] = "arc-pdf-layout-single";
        singleBtn.Attributes["aria-pressed"] = layoutMode == PdfLayoutMode.Single ? "true" : "false";

        var continuousBtn = ToolBtn("Continuous", () => SetLayoutMode(PdfLayoutMode.Continuous), active: layoutMode == PdfLayoutMode.Continuous);
        continuousBtn.Attributes["data-slot"] = "arc-pdf-layout-continuous";
        continuousBtn.Attributes["aria-pressed"] = layoutMode == PdfLayoutMode.Continuous ? "true" : "false";

        var fitWidthBtn = ToolBtn("Fit Width", FitWidth, active: fitMode == PdfFitMode.FitWidth);
        fitWidthBtn.Attributes["data-slot"] = "arc-pdf-fit-width";
        fitWidthBtn.Attributes["aria-pressed"] = fitMode == PdfFitMode.FitWidth ? "true" : "false";

        var fitPageBtn = ToolBtn("Fit Page", FitPage, active: fitMode == PdfFitMode.FitPage);
        fitPageBtn.Attributes["data-slot"] = "arc-pdf-fit-page";
        fitPageBtn.Attributes["aria-pressed"] = fitMode == PdfFitMode.FitPage ? "true" : "false";

        var rightTools = new NodeList
        {
            ToolBtn("−", () => SetZoom(zoom - 0.15)),
            new Span { Class = "w-10 text-center font-mono text-secondary", Children = [new UIText(zoomText)] },
            ToolBtn("+", () => SetZoom(zoom + 0.15)),
            fitWidthBtn,
            fitPageBtn,
            ToolBtn("Rotate", RotateClockwise),
        };
        if (AllowManualBoxAnnotation)
        {
            bool drawActive = interactionMode == PdfInteractionMode.DrawBox;
            var drawBtn = ToolBtn(
                ArcLocalization.Text(this, "arc.PdfViewer.DrawBox", "Draw Box"),
                () => SetInteractionMode(drawActive ? PdfInteractionMode.SelectText : PdfInteractionMode.DrawBox),
                active: drawActive);
            drawBtn.Attributes["data-slot"] = "arc-pdf-draw-box";
            drawBtn.Attributes["aria-pressed"] = drawActive ? "true" : "false";
            rightTools.Add(drawBtn);

            if (IsManualAnnotation(selectedBoxId))
            {
                string idToRemove = selectedBoxId!;
                var delBtn = ToolBtn(
                    ArcLocalization.Text(this, "arc.PdfViewer.DeleteBox", "Delete Box"),
                    () => RemoveBoxAnnotation(idToRemove));
                delBtn.Attributes["data-slot"] = "arc-pdf-delete-box";
                rightTools.Add(delBtn);
            }
        }
        rightTools.Add(ToolBtn(searchOpen ? "Close Find" : "Find", () => _searchOpen.Value = !searchOpen));

        var bar = new Div
        {
            Class = "flex min-h-11 flex-wrap items-center justify-between gap-2 border-b border-border bg-surface-muted/60 px-3 py-1 text-xs",
            Children =
            [
                new Div
                {
                    Class = "flex items-center gap-1.5",
                    Children =
                    [
                        ToolBtn(sidebarOpen ? "Hide Sidebar" : "Sidebar", () => _sidebarOpen.Value = !sidebarOpen),
                        new Span { Class = "ml-1 font-medium text-foreground truncate max-w-[140px]", Children = [new UIText(title)] },
                    ],
                },
                new Div
                {
                    Class = "flex items-center gap-1",
                    Children =
                    [
                        ToolBtn("Prev", () => GoToPage(pageIdx - 1), disabled: pageIdx <= 0),
                        new Span { Class = "px-1.5 font-mono text-secondary", Children = [new UIText(pageText)] },
                        ToolBtn("Next", () => GoToPage(pageIdx + 1), disabled: doc is null || pageIdx >= count - 1),
                        singleBtn,
                        continuousBtn,
                    ],
                },
                new Div
                {
                    Class = "flex items-center gap-1",
                    Children = rightTools,
                },
            ],
        };
        bar.Attributes["data-slot"] = "arc-pdf-toolbar";
        return bar;
    }

    private Node BuildSearchBar()
    {
        int active = _activeMatchIndex.Value;
        string status = _matches.Count > 0 ? $"{active + 1} / {_matches.Count}" : "0 matches";

        var bar = new Div
        {
            Class = "flex h-10 items-center gap-2 border-b border-border bg-surface px-3 text-xs",
            Children =
            [
                new Input
                {
                    Value = _searchQuery.Value,
                    Placeholder = "Find in document...",
                    Size = ControlSize.Small,
                    Class = "max-w-[240px]",
                    ValueChanged = q => _ = SearchAsync(q),
                },
                new Span { Class = "font-mono text-secondary", Children = [new UIText(status)] },
                ToolBtn("Prev", PreviousMatch, disabled: _matches.Count == 0),
                ToolBtn("Next", NextMatch, disabled: _matches.Count == 0),
            ],
        };
        bar.Attributes["data-slot"] = "arc-pdf-search-bar";
        return bar;
    }

    private Node BuildSidebar(PdfDocument doc, int activePage, PdfSidebarTab tab, float width, float height)
    {
        var tabHeader = new Div
        {
            Class = "flex border-b border-border p-1.5 gap-1",
            Children =
            [
                ToolBtn("Thumbnails", () => _sidebarTab.Value = PdfSidebarTab.Thumbnails, active: tab == PdfSidebarTab.Thumbnails),
                ToolBtn("Outline", () => _sidebarTab.Value = PdfSidebarTab.Outline, active: tab == PdfSidebarTab.Outline),
            ],
        };

        var items = new NodeList();
        if (tab == PdfSidebarTab.Thumbnails)
        {
            int shown = Math.Min(doc.PageCount, 24);
            for (int i = 0; i < shown; i++)
            {
                int idx = i;
                bool active = idx == activePage;
                var thumb = EnsureThumbnail(doc, idx);
                var preview = new DrawingSurface(ctx =>
                {
                    var bounds = ctx.ContentBox;
                    ctx.DrawingContext.FillRect(bounds, Color.White);
                    if (thumb is not null) ctx.DrawingContext.DrawImage(thumb.Bitmap, bounds);
                })
                {
                    Key = "pdf-thumb-" + idx.ToString(CultureInfo.InvariantCulture),
                    Width = 72f,
                    Height = 92f,
                    PaintVersion = thumb is not null ? idx + 1 : 0,
                    AlwaysRepaint = false,
                    Style = "width: 72px; height: 92px;",
                };

                var tile = new UIButton
                {
                    Class = active
                        ? "flex flex-col items-center gap-1 rounded-control border-2 border-accent bg-accent-subtle/40 p-1.5 cursor-pointer"
                        : "flex flex-col items-center gap-1 rounded-control border border-border bg-surface p-1.5 hover:bg-surface-muted cursor-pointer",
                    OnClick = _ => GoToPage(idx),
                    Children =
                    [
                        preview,
                        new Span { Class = "text-[11px] text-secondary", Children = [new UIText(doc.GetPageLabel(idx) ?? (idx + 1).ToString(CultureInfo.InvariantCulture))] },
                    ],
                };
                tile.Attributes["type"] = "button";
                tile.Attributes["data-slot"] = "arc-pdf-thumbnail";
                items.Add(tile);
            }
        }
        else
        {
            AppendOutlineItems(_outline, items, 0);
        }

        var sidebar = new Div
        {
            Class = "flex flex-col border-r border-border bg-surface-muted/30 overflow-y-auto",
            Style = string.Format(CultureInfo.InvariantCulture, "width: {0:0.##}px; height: {1:0.##}px;", width, height),
            Children =
            [
                tabHeader,
                new Div { Class = "flex flex-col gap-2 p-2", Children = items },
            ],
        };
        sidebar.Attributes["data-slot"] = "arc-pdf-sidebar";
        return sidebar;
    }

    private void AppendOutlineItems(IReadOnlyList<PdfOutlineItem> nodes, NodeList target, int depth)
    {
        foreach (var item in nodes)
        {
            var dest = item.Destination;
            var btn = new UIButton
            {
                Class = "w-full text-left rounded-control px-2 py-1 text-xs text-foreground hover:bg-surface-muted cursor-pointer truncate",
                Style = string.Format(CultureInfo.InvariantCulture, "padding-left: {0}px;", 8 + depth * 12),
                OnClick = _ =>
                {
                    if (dest is not null) GoToPage(dest.PageIndex);
                },
                Children = [new UIText(item.Title)],
            };
            btn.Attributes["type"] = "button";
            btn.Attributes["data-slot"] = "arc-pdf-outline-item";
            target.Add(btn);
            if (item.Children.Count > 0)
            {
                AppendOutlineItems(item.Children, target, depth + 1);
            }
        }
    }

    private Node BuildStage(PdfDocument doc, int pageIdx, double zoom, int rotation, float stageW, float stageH)
    {
        var pageSize = doc.GetPageSize(pageIdx);
        float baseScale = MathF.Min((stageW - 32f) / MathF.Max(1f, pageSize.Width), (stageH - 32f) / MathF.Max(1f, pageSize.Height));
        float drawScale = MathF.Max(0.2f, baseScale * (float)zoom);
        float pageW = MathF.Max(64f, MathF.Round(pageSize.Width * drawScale));
        float pageH = MathF.Max(64f, MathF.Round(pageSize.Height * drawScale));

        _stageBitmap = EnsurePageBitmap(doc, pageIdx, (int)pageW, (int)pageH, rotation);
        _stagePageMatches.Clear();
        int activeMatchIdx = _activeMatchIndex.Value;
        _stageActiveMatch = activeMatchIdx >= 0 && activeMatchIdx < _matches.Count ? _matches[activeMatchIdx] : null;
        foreach (var m in _matches)
        {
            if (m.PageIndex == pageIdx) _stagePageMatches.Add(m);
        }

        float sx = pageW / MathF.Max(1f, pageSize.Width);
        float sy = pageH / MathF.Max(1f, pageSize.Height);
        _stagePageW = pageW;
        _stagePageH = pageH;
        _stageSx = sx;
        _stageSy = sy;
        _stagePageRawSize = pageSize;
        _stagePageIndex = pageIdx;
        _stageSelectedBoxId = SelectedAnnotationId ?? _selectedBoxId.Value;
        CollectPageBoxes(pageIdx, _stagePageBoxes);
        _ = ArcThemeManager.Tokens;
        _paintVersion++;

        var canvas = new DrawingSurface(_drawStage)
        {
            Ref = _canvasRef,
            Width = stageW,
            Height = stageH,
            PaintVersion = _paintVersion,
            Style = string.Format(CultureInfo.InvariantCulture, "width: {0:0.##}px; height: {1:0.##}px;", stageW, stageH),
            Class = _interactionMode.Peek() == PdfInteractionMode.DrawBox ? "block select-none cursor-crosshair" : "block select-none",
            OnPointerDown = e => HandleCanvasPointerDown(e, stageW, stageH, pageW, pageH, sx, sy),
            OnPointerMove = e => HandleCanvasPointerMove(e, stageW, stageH, pageW, pageH, sx, sy),
            OnPointerUp = e => HandleCanvasPointerUp(e, stageW, stageH, pageW, pageH, sx, sy),
            OnPointerCancel = _ =>
            {
                _selecting = false;
                if (_drawingBox)
                {
                    _drawingBox = false;
                    InvalidateCanvasSurface();
                }
            },
        };
        canvas.Attributes["data-slot"] = "arc-pdf-canvas";

        var stage = new Div
        {
            Class = "relative flex-1 overflow-auto",
            Children = [canvas],
        };
        stage.Attributes["data-slot"] = "arc-pdf-stage";
        stage.Attributes["data-layout"] = "single";
        return stage;
    }

    private Node BuildContinuousStage(PdfDocument doc, int activePageIdx, double zoom, int rotation, float stageW, float stageH)
    {
        var pageCards = new NodeList(doc.PageCount);
        int activeMatchIdx = _activeMatchIndex.Value;
        var activeMatch = activeMatchIdx >= 0 && activeMatchIdx < _matches.Count ? _matches[activeMatchIdx] : null;
        bool quarter = (rotation % 180) != 0;
        _ = ArcThemeManager.Tokens;

        for (int i = 0; i < doc.PageCount; i++)
        {
            int idx = i;
            var rawSize = doc.GetPageSize(idx);
            float effW = MathF.Max(1f, quarter ? rawSize.Height : rawSize.Width);
            float effH = MathF.Max(1f, quarter ? rawSize.Width : rawSize.Height);
            float baseScale = MathF.Min((stageW - 32f) / effW, (stageH - 32f) / effH);
            float drawScale = MathF.Max(0.2f, baseScale * (float)zoom);
            float pageW = MathF.Max(64f, MathF.Round(effW * drawScale));
            float pageH = MathF.Max(64f, MathF.Round(effH * drawScale));
            float sx = pageW / MathF.Max(1f, rawSize.Width);
            float sy = pageH / MathF.Max(1f, rawSize.Height);

            var pageBmp = EnsureContinuousPageBitmap(doc, idx, (int)pageW, (int)pageH, rotation);
            List<PdfSearchMatch>? pageMatches = null;
            for (int m = 0; m < _matches.Count; m++)
            {
                if (_matches[m].PageIndex == idx)
                {
                    (pageMatches ??= new List<PdfSearchMatch>()).Add(_matches[m]);
                }
            }

            var pageBoxes = new List<PdfBoxAnnotation>();
            CollectPageBoxes(idx, pageBoxes);
            string? selectedId = SelectedAnnotationId ?? _selectedBoxId.Value;

            var surface = new DrawingSurface(ctx =>
            {
                var dc = ctx.DrawingContext;
                var rect = ctx.ContentBox;
                dc.FillRect(rect, Color.White);
                if (pageBmp is not null)
                {
                    dc.DrawImage(pageBmp.Bitmap, rect);
                }
                dc.StrokeRect(rect, idx == activePageIdx ? ArcThemeManager.PeekTokens().Accent : new Color(0.80f, 0.82f, 0.86f, 1f), new Stroke(idx == activePageIdx ? 2f : 1f));
                if (pageMatches is not null)
                {
                    for (int m = 0; m < pageMatches.Count; m++)
                    {
                        var match = pageMatches[m];
                        var highlight = ReferenceEquals(match, activeMatch)
                            ? new Color(0.98f, 0.56f, 0.14f, 0.45f)
                            : new Color(0.98f, 0.82f, 0.22f, 0.35f);
                        foreach (var r in match.Rects)
                        {
                            dc.FillRect(new Rect(rect.Left + r.Left * sx, rect.Top + r.Top * sy, r.Width * sx, r.Height * sy), highlight);
                        }
                    }
                }
                PaintBoxAnnotations(ctx, rect.Left, rect.Top, sx, sy, pageBoxes, selectedId);
            })
            {
                Key = "pdf-cont-page-" + idx.ToString(CultureInfo.InvariantCulture),
                Width = pageW,
                Height = pageH,
                PaintVersion = (pageBmp is not null ? 1 : 0) + rotation + (int)Math.Round(zoom * 100) + (idx == activePageIdx ? 1000 : 0) + pageBoxes.Count * 17,
                AlwaysRepaint = false,
                Style = string.Format(CultureInfo.InvariantCulture, "width: {0:0.##}px; height: {1:0.##}px;", pageW, pageH),
                Class = "block select-none",
                OnPointerDown = _ => GoToPage(idx),
            };
            surface.Attributes["data-slot"] = idx == activePageIdx ? "arc-pdf-canvas" : "arc-pdf-page-canvas";

            var card = new Div
            {
                Key = "pdf-cont-card-" + idx.ToString(CultureInfo.InvariantCulture),
                Class = "flex flex-col items-center gap-1 shrink-0",
                Children =
                [
                    surface,
                    new Span { Class = "text-[11px] font-mono text-secondary", Children = [new UIText(doc.GetPageLabel(idx) ?? (idx + 1).ToString(CultureInfo.InvariantCulture))] },
                ],
            };
            card.Attributes["data-slot"] = "arc-pdf-continuous-page";
            card.Attributes["data-page-index"] = idx.ToString(CultureInfo.InvariantCulture);
            pageCards.Add(card);
        }

        var stage = new Div
        {
            Class = "relative flex flex-1 flex-col items-center gap-4 overflow-y-auto overflow-x-auto bg-surface-muted p-4",
            Children = pageCards,
        };
        stage.Attributes["data-slot"] = "arc-pdf-stage";
        stage.Attributes["data-layout"] = "continuous";
        return stage;
    }

    private Point ToPagePoint(PointerEvent e, float stageW, float stageH, float pageW, float pageH, float sx, float sy)
    {
        float lx = e.Position.X;
        float ly = e.Position.Y;
        if (_canvasRef.Current is { } el)
        {
            // Prefer post-transform viewport bounds so pointer mapping stays accurate inside
            // CSS-transformed or scrolled ancestors (e.g., centered Dialog/Drawer overlays).
            var rect = el.GetBoundingClientRect();
            if (!rect.IsFinite || rect.Width <= 0f) rect = el.BoundingRect;
            lx -= rect.Left;
            ly -= rect.Top;
            if (rect.Width > 0f && stageW > 0f && MathF.Abs(rect.Width - stageW) > 0.5f)
                lx *= stageW / rect.Width;
            if (rect.Height > 0f && stageH > 0f && MathF.Abs(rect.Height - stageH) > 0.5f)
                ly *= stageH / rect.Height;
        }
        float px = MathF.Max(12f, (stageW - pageW) * 0.5f);
        float py = MathF.Max(12f, (stageH - pageH) * 0.5f);
        return new Point((lx - px) / sx, (ly - py) / sy);
    }

    private Point ClampToPage(Point pt)
        => new(
            Math.Clamp(pt.X, 0f, MathF.Max(1f, _stagePageRawSize.Width)),
            Math.Clamp(pt.Y, 0f, MathF.Max(1f, _stagePageRawSize.Height)));

    private PdfBoxAnnotation? HitTestBox(Point pagePt)
    {
        for (int i = _stagePageBoxes.Count - 1; i >= 0; i--)
        {
            var b = _stagePageBoxes[i].Bounds;
            if (pagePt.X >= b.Left && pagePt.X <= b.Right && pagePt.Y >= b.Top && pagePt.Y <= b.Bottom)
            {
                return _stagePageBoxes[i];
            }
        }
        return null;
    }

    private void HandleCanvasPointerDown(PointerEvent e, float stageW, float stageH, float pageW, float pageH, float sx, float sy)
    {
        var pt = ToPagePoint(e, stageW, stageH, pageW, pageH, sx, sy);

        if (_interactionMode.Peek() == PdfInteractionMode.DrawBox)
        {
            var clamped = ClampToPage(pt);
            _boxDrawStart = clamped;
            _boxDrawCurrent = clamped;
            _drawingBox = true;
            InvalidateCanvasSurface();
            return;
        }

        foreach (var link in _currentLinks)
        {
            if (pt.X >= link.Bounds.Left && pt.X <= link.Bounds.Right && pt.Y >= link.Bounds.Top && pt.Y <= link.Bounds.Bottom)
            {
                ActivateLink(link);
                return;
            }
        }

        if (HitTestBox(pt) is { } hitBox)
        {
            SelectAnnotation(hitBox.Id);
        }

        if (_currentPageText is not null)
        {
            int caret = _currentPageText.CaretAt(pt);
            bool changed = _selAnchor != caret || _selCaret != caret;
            _selAnchor = _selCaret = caret;
            _selecting = true;
            if (changed)
            {
                InvalidateCanvasSurface();
            }
        }
    }

    private void HandleCanvasPointerMove(PointerEvent e, float stageW, float stageH, float pageW, float pageH, float sx, float sy)
    {
        if (_drawingBox)
        {
            var next = ClampToPage(ToPagePoint(e, stageW, stageH, pageW, pageH, sx, sy));
            if (MathF.Abs(next.X - _boxDrawCurrent.X) > 0.25f || MathF.Abs(next.Y - _boxDrawCurrent.Y) > 0.25f)
            {
                _boxDrawCurrent = next;
                InvalidateCanvasSurface();
            }
            return;
        }

        if (!_selecting || _currentPageText is null) return;
        var pt = ToPagePoint(e, stageW, stageH, pageW, pageH, sx, sy);
        int nextCaret = _currentPageText.CaretAt(pt);
        if (nextCaret == _selCaret) return;
        _selCaret = nextCaret;
        OnSelectionChanged?.Invoke(SelectedText);
        InvalidateCanvasSurface();
    }

    private void HandleCanvasPointerUp(PointerEvent e, float stageW, float stageH, float pageW, float pageH, float sx, float sy)
    {
        _selecting = false;
        if (!_drawingBox) return;
        _drawingBox = false;
        var end = ClampToPage(ToPagePoint(e, stageW, stageH, pageW, pageH, sx, sy));
        _boxDrawCurrent = end;

        float left = MathF.Min(_boxDrawStart.X, end.X);
        float top = MathF.Min(_boxDrawStart.Y, end.Y);
        float width = MathF.Abs(end.X - _boxDrawStart.X);
        float height = MathF.Abs(end.Y - _boxDrawStart.Y);

        if (width >= 3f && height >= 3f)
        {
            var box = new PdfBoxAnnotation(
                $"box-{++_nextBoxId}",
                _stagePageIndex,
                new Rect(left, top, width, height),
                StrokeColor: DefaultBoxStrokeColor,
                FillColor: DefaultBoxFillColor);
            _manualBoxes.Add(box);
            _stagePageBoxes.Add(box);
            if (SelectedAnnotationId is null)
            {
                _selectedBoxId.Value = box.Id;
            }
            _stageSelectedBoxId = box.Id;
            OnBoxAnnotationAdded?.Invoke(box);
            OnBoxAnnotationSelected?.Invoke(box);
            _revision.Value = _revision.Peek() + 1;
        }
        else if (HitTestBox(end) is { } hit)
        {
            SelectAnnotation(hit.Id);
        }
        else
        {
            InvalidateCanvasSurface();
        }
    }

    private void InvalidateCanvasSurface()
    {
        (_canvasRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
    }

    private void PaintStageCanvas(DrawingSurfacePaintContext ctx)
    {
        var dc = ctx.DrawingContext;
        var bounds = ctx.ContentBox;
        var stageBg = ArcThemeManager.PeekTokens().SurfaceMuted;
        dc.FillRect(bounds, stageBg);

        float pageW = _stagePageW;
        float pageH = _stagePageH;
        float sx = _stageSx;
        float sy = _stageSy;
        float px = bounds.Left + MathF.Max(12f, (bounds.Width - pageW) * 0.5f);
        float py = bounds.Top + MathF.Max(12f, (bounds.Height - pageH) * 0.5f);
        var pageRect = new Rect(px, py, pageW, pageH);

        dc.FillRect(pageRect, Color.White);
        if (_stageBitmap is { } bmp)
        {
            dc.DrawImage(bmp.Bitmap, pageRect);
        }
        dc.StrokeRect(pageRect, new Color(0.80f, 0.82f, 0.86f, 1f), new Stroke(1f));

        // Search match highlights
        var activeMatch = _stageActiveMatch;
        for (int i = 0; i < _stagePageMatches.Count; i++)
        {
            var match = _stagePageMatches[i];
            bool isCurrent = ReferenceEquals(match, activeMatch);
            var highlight = isCurrent ? new Color(0.98f, 0.56f, 0.14f, 0.45f) : new Color(0.98f, 0.82f, 0.22f, 0.35f);
            foreach (var r in match.Rects)
            {
                dc.FillRect(new Rect(px + r.Left * sx, py + r.Top * sy, r.Width * sx, r.Height * sy), highlight);
            }
        }

        // Live selection highlights (updated via zero-rebuild InvalidatePaint)
        if (_currentPageText is not null && _selAnchor >= 0 && _selCaret >= 0 && _selAnchor != _selCaret)
        {
            int s = Math.Min(_selAnchor, _selCaret);
            int e = Math.Max(_selAnchor, _selCaret);
            var selRects = _currentPageText.GetRects(s, e - s);
            var selColor = new Color(0.23f, 0.51f, 0.96f, 0.32f);
            for (int i = 0; i < selRects.Count; i++)
            {
                var r = selRects[i];
                dc.FillRect(new Rect(px + r.Left * sx, py + r.Top * sy, r.Width * sx, r.Height * sy), selColor);
            }
        }

        // Link affordance boxes
        var linkStroke = new Color(0.23f, 0.51f, 0.96f, 0.55f);
        var links = _currentLinks;
        for (int i = 0; i < links.Count; i++)
        {
            var link = links[i];
            var lr = new Rect(px + link.Bounds.Left * sx, py + link.Bounds.Top * sy, link.Bounds.Width * sx, link.Bounds.Height * sy);
            dc.DrawLine(new Point(lr.Left, lr.Bottom), new Point(lr.Right, lr.Bottom), linkStroke, new Stroke(1.2f));
        }

        // OCR & manual box annotations
        PaintBoxAnnotations(ctx, px, py, sx, sy, _stagePageBoxes, _stageSelectedBoxId);

        // Live manual drag rubber-band preview (zero DOM rebuilds)
        if (_drawingBox)
        {
            float left = MathF.Min(_boxDrawStart.X, _boxDrawCurrent.X);
            float top = MathF.Min(_boxDrawStart.Y, _boxDrawCurrent.Y);
            float w = MathF.Abs(_boxDrawCurrent.X - _boxDrawStart.X);
            float h = MathF.Abs(_boxDrawCurrent.Y - _boxDrawStart.Y);
            if (w > 0.5f && h > 0.5f)
            {
                var accent = DefaultBoxStrokeColor ?? ArcThemeManager.PeekTokens().Accent;
                var fill = DefaultBoxFillColor ?? new Color(accent.R, accent.G, accent.B, 0.18f);
                var previewRect = new Rect(px + left * sx, py + top * sy, w * sx, h * sy);
                dc.FillRect(previewRect, fill);
                dc.StrokeRect(previewRect, accent, new Stroke(1.75f));
            }
        }
    }

    private void PaintBoxAnnotations(
        DrawingSurfacePaintContext ctx,
        float originX,
        float originY,
        float sx,
        float sy,
        IReadOnlyList<PdfBoxAnnotation> boxes,
        string? selectedId)
    {
        if (boxes.Count == 0) return;
        var dc = ctx.DrawingContext;
        var tokens = ArcThemeManager.PeekTokens();
        var defaultStroke = DefaultBoxStrokeColor ?? tokens.Accent;

        for (int i = 0; i < boxes.Count; i++)
        {
            var box = boxes[i];
            bool isSelected = !string.IsNullOrEmpty(selectedId) && string.Equals(box.Id, selectedId, StringComparison.Ordinal);
            var strokeColor = box.StrokeColor ?? defaultStroke;
            var fillColor = box.FillColor ?? DefaultBoxFillColor ?? new Color(strokeColor.R, strokeColor.G, strokeColor.B, isSelected ? 0.22f : 0.12f);
            float strokeWidth = MathF.Max(0.75f, box.StrokeWidth) + (isSelected ? 1.0f : 0f);

            var r = new Rect(
                originX + box.Bounds.Left * sx,
                originY + box.Bounds.Top * sy,
                MathF.Max(1f, box.Bounds.Width * sx),
                MathF.Max(1f, box.Bounds.Height * sy));

            dc.FillRect(r, fillColor);
            dc.StrokeRect(r, strokeColor, new Stroke(strokeWidth));

            if (isSelected)
            {
                var halo = new Rect(r.Left - 2f, r.Top - 2f, r.Width + 4f, r.Height + 4f);
                dc.StrokeRect(halo, new Color(strokeColor.R, strokeColor.G, strokeColor.B, 0.45f), new Stroke(1f));
            }

            if (!string.IsNullOrEmpty(box.Label) && ctx.TextEngine is { } textEngine)
            {
                var style = new TextStyle
                {
                    FontSize = 10f,
                    FontWeight = FontWeight.Medium,
                    Color = Color.White,
                };
                var para = new ParagraphStyle
                {
                    TextStyle = style,
                    MaxLines = 1,
                    WhiteSpace = WhiteSpace.NoWrap,
                };
                var layout = textEngine.CreateLayout(box.Label, para, MathF.Max(48f, r.Width + 60f));
                float badgeW = layout.Width + 8f;
                float badgeH = MathF.Max(14f, layout.Height + 4f);
                float badgeY = r.Top >= originY + badgeH + 2f ? r.Top - badgeH - 1f : r.Top + 1f;
                var badgeRect = new Rect(r.Left, badgeY, badgeW, badgeH);
                dc.FillRect(badgeRect, strokeColor);
                layout.Paint(dc, new Point(badgeRect.Left + 4f, badgeRect.Top + 2f), new Paint(Color.White));
            }
        }
    }

    private Node BuildPasswordPrompt()
    {
        var box = new Div
        {
            Class = "flex flex-col items-center justify-center gap-3 p-8",
            Children =
            [
                new Span { Class = "text-sm font-semibold", Children = [new UIText("This PDF is password protected")] },
                new Input
                {
                    InputType = "password",
                    Placeholder = "Enter password",
                    Value = _passwordInput.Value,
                    Class = "max-w-[260px]",
                    ValueChanged = v => _passwordInput.Value = v,
                },
                new Button
                {
                    Variant = ButtonVariant.Primary,
                    OnClick = _ => OnPasswordSubmit?.Invoke(_passwordInput.Peek()),
                    Children = [new UIText("Unlock")],
                },
            ],
        };
        box.Attributes["data-slot"] = "arc-pdf-password";
        return box;
    }

    private static Node BuildErrorState(PdfErrorKind kind, string? message)
    {
        var box = new Div
        {
            Class = "flex flex-col items-center justify-center gap-2 p-8 text-center",
            Children =
            [
                new Alert
                {
                    Tone = AlertTone.Danger,
                    Title = kind.ToString(),
                    Description = message ?? new PdfException(kind).Message,
                },
            ],
        };
        box.Attributes["data-slot"] = "arc-pdf-error";
        return box;
    }

    private static Node BuildEmptyState()
    {
        var box = new Div
        {
            Class = "flex items-center justify-center p-8 text-sm text-muted",
            Children = [new UIText("No PDF document loaded.")],
        };
        box.Attributes["data-slot"] = "arc-pdf-empty";
        return box;
    }

    private static UIButton ToolBtn(string label, Action onClick, bool disabled = false, bool active = false)
    {
        var btn = new UIButton
        {
            Disabled = disabled,
            Class = active
                ? "rounded-control border border-accent bg-accent px-2 py-1 text-xs font-medium text-accent-foreground cursor-pointer"
                : "rounded-control border border-border bg-surface px-2 py-1 text-xs text-foreground hover:bg-surface-muted disabled:opacity-40 cursor-pointer",
            OnClick = _ => onClick(),
            Children = [new UIText(label)],
        };
        btn.Attributes["type"] = "button";
        return btn;
    }
}
