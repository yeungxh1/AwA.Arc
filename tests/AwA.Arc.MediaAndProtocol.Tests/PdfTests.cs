using AwA.Arc.Pdf;
using AwAUI;

namespace AwA.Arc.MediaAndProtocol.Tests;

[Collection("MediaAndProtocolTheme")]
public sealed class PdfTests
{
    private sealed class MockPdfiumFactory : INativePdfiumBackendFactory
    {
        public bool IsAvailable => true;
        public IPdfBackend Create() => new MockPdfiumBackend();
    }

    private sealed class MockPdfiumBackend : IPdfBackend
    {
        public string Name => "pdfium";
        public bool IsReal => true;
        public Task<PdfDocument> OpenAsync(PdfSource source, string? password, CancellationToken cancellationToken)
            => Task.FromResult<PdfDocument>(new SimulatedPdfDocument(4));
    }

    [Fact]
    public async Task PdfBackendRegistry_DefaultUnavailableAndNativeExtensionPointWorks()
    {
        ArcPdf.ResetBackend();
        Assert.Equal("none", ArcPdf.Backend.Name);
        Assert.False(ArcPdf.Backend.IsReal);

        var ex = await Assert.ThrowsAsync<PdfException>(() => ArcPdf.Backend.OpenAsync(PdfSource.FromBytes(new byte[] { 1, 2, 3 }), null, CancellationToken.None));
        Assert.Equal(PdfErrorKind.BackendUnavailable, ex.Kind);

        try
        {
            Assert.True(ArcPdf.TryUseNativePdfium(new MockPdfiumFactory()));
            Assert.Equal("pdfium", ArcPdf.Backend.Name);
            using var doc = await ArcPdf.Backend.OpenAsync(PdfSource.Parse("/tmp/sample.pdf"), null, CancellationToken.None);
            Assert.Equal(4, doc.PageCount);
        }
        finally
        {
            ArcPdf.ResetBackend();
        }
    }

    [Fact]
    public void PdfDateTextAndLinkPolicy_ValidateFormatsAndSafeSchemes()
    {
        var parsed = PdfDateText.Parse("D:20260512143000+08'00'");
        Assert.NotNull(parsed);
        Assert.Equal(2026, parsed!.Value.Year);
        Assert.Equal(5, parsed.Value.Month);
        Assert.Equal(TimeSpan.FromHours(8), parsed.Value.Offset);
        Assert.Null(PdfDateText.Parse("not-a-date"));

        Assert.True(PdfLinkPolicy.IsAllowed(new Uri("https://awaui.com/docs")));
        Assert.True(PdfLinkPolicy.IsAllowed(new Uri("mailto:team@awaui.com")));
        Assert.False(PdfLinkPolicy.IsAllowed(new Uri("javascript:alert(1)")));
        Assert.False(PdfLinkPolicy.IsAllowed(new Uri("file:///etc/passwd")));
        Assert.False(PdfLinkPolicy.IsAllowed(null));
    }

    [Fact]
    public async Task SimulatedPdfDocumentAndSearcher_NormalizeHyphensAndFindAcrossPages()
    {
        using var doc = new SimulatedPdfDocument(pageCount: 6);
        Assert.Equal(6, doc.PageCount);
        Assert.Equal("1", doc.GetPageLabel(0));

        var outline = await doc.GetOutlineAsync(CancellationToken.None);
        Assert.True(outline.Count >= 3);

        var links = await doc.GetLinksAsync(0, CancellationToken.None);
        Assert.Equal(2, links.Count);

        using var rendered = await doc.RenderAsync(new PdfPageRenderRequest(0, 240, 320), CancellationToken.None);
        Assert.NotNull(rendered);
        Assert.Equal(240, rendered!.Width);
        Assert.Equal(320, rendered.Height);

        var cache = new PdfPageTextCache(doc);
        var searcher = new PdfSearcher(cache, doc.PageCount);
        var matches = await searcher.SearchAllAsync("lorem", new PdfSearchOptions(MatchCase: false, WholeWord: true));
        Assert.NotEmpty(matches);

        // Hyphenated line-end join normalization test
        var norm = PdfTextNormalizer.Normalize("inter-\nnational", matchCase: false);
        Assert.Equal("international", norm.Text);
    }

    [Fact]
    public async Task PdfViewer_HeadlessRenderSearchSelectionAndLinks()
    {
        using var doc = new SimulatedPdfDocument(pageCount: 5);
        Uri? openedUri = null;
        string? selected = null;
        int navigatedPage = -1;

        var viewer = new PdfViewer
        {
            Document = doc,
            Width = 860f,
            Height = 600f,
            OnPageChanged = p => navigatedPage = p,
            OnExternalLinkClick = u => openedUri = u,
            OnSelectionChanged = s => selected = s,
        };

        using var host = new MediaProtocolHost(960f, 700f);
        host.Mount(viewer);

        Assert.NotNull(host.FindBySlot("arc-pdf-viewer"));
        Assert.NotNull(host.FindBySlot("arc-pdf-toolbar"));
        Assert.NotNull(host.FindBySlot("arc-pdf-sidebar"));

        var matches = await viewer.SearchAsync("ipsum");
        Assert.NotEmpty(matches);
        viewer.NextMatch();
        viewer.SelectRange(0, 12);
        Assert.False(string.IsNullOrEmpty(selected));

        // Activate internal & external links from page 0
        var links = await doc.GetLinksAsync(0, CancellationToken.None);
        Assert.True(viewer.ActivateLink(links[0]));
        Assert.Equal(4, navigatedPage);
        Assert.True(viewer.ActivateLink(links[1]));
        Assert.Equal(new Uri("https://example.com/awa-arc-pdf"), openedUri);

        using var bmp = host.RenderBitmap(Color.Black);
        Assert.True(MediaProtocolHost.CountNonColorPixels(bmp, Color.Black) > 100000);
    }

    [Fact]
    public void PdfViewer_TextSelectionDrag_ZeroRebuilds()
    {
        using var doc = new SimulatedPdfDocument(pageCount: 3);
        var viewer = new PdfViewer
        {
            Document = doc,
            Width = 860f,
            Height = 600f,
        };

        using var host = new MediaProtocolHost(960f, 700f);
        host.Mount(viewer);

        var canvas = host.FindBySlot("arc-pdf-canvas");
        Assert.NotNull(canvas);
        var rect = canvas!.GetBoundingClientRect();
        int buildsBeforeDrag = viewer.BuildCount;

        var startPt = new Point(rect.Left + rect.Width * 0.25f, rect.Top + rect.Height * 0.25f);
        host.PointerDown(startPt);
        for (int i = 1; i <= 20; i++)
        {
            host.PointerMove(new Point(startPt.X + i * 8f, startPt.Y + i * 3f));
        }
        host.PointerUp(new Point(startPt.X + 160f, startPt.Y + 60f));

        Assert.Equal(buildsBeforeDrag, viewer.BuildCount);
    }

    [Fact]
    public void Issue50_PdfViewer_RendersOcrBoxAnnotations_AndSupportsManualBoxDrawingAndDeletion()
    {
        using var doc = new SimulatedPdfDocument(pageCount: 2);
        var ocrBox = PdfBoxAnnotation.FromEdges(
            id: "ocr-1",
            pageIndex: 0,
            x1: 220f,
            y1: 180f,
            x2: 40f,
            y2: 80f,
            label: "TITLE 0.98",
            strokeColor: new Color(0.92f, 0.22f, 0.18f, 1f));
        Assert.Equal(40f, ocrBox.Bounds.Left, 0.01f);
        Assert.Equal(80f, ocrBox.Bounds.Top, 0.01f);
        Assert.Equal(180f, ocrBox.Bounds.Width, 0.01f);
        Assert.Equal(100f, ocrBox.Bounds.Height, 0.01f);

        PdfBoxAnnotation? added = null;
        PdfBoxAnnotation? selected = null;
        PdfBoxAnnotation? removed = null;

        var viewer = new PdfViewer
        {
            Document = doc,
            Width = 860f,
            Height = 600f,
            BoxAnnotations = [ocrBox],
            AllowManualBoxAnnotation = true,
            OnBoxAnnotationAdded = b => added = b,
            OnBoxAnnotationSelected = b => selected = b,
            OnBoxAnnotationRemoved = b => removed = b,
        };

        using var host = new MediaProtocolHost(960f, 700f);
        host.Mount(viewer);

        // Render with OCR box present and verify draw-box button exists
        var drawBtn = host.FindBySlot("arc-pdf-draw-box");
        Assert.NotNull(drawBtn);
        Assert.Equal("false", drawBtn!.GetAttribute("aria-pressed"));
        using var bmpSingle = host.RenderBitmap(Color.Black);
        Assert.True(MediaProtocolHost.CountNonColorPixels(bmpSingle, Color.Black) > 100000);

        // Switch to DrawBox mode via toolbar button and draw a manual rectangle with zero rebuilds during move
        host.Click(drawBtn);
        Assert.Equal(PdfInteractionMode.DrawBox, viewer.CurrentInteractionMode);
        Assert.Equal("true", host.FindBySlot("arc-pdf-draw-box")!.GetAttribute("aria-pressed"));

        var canvas = host.FindBySlot("arc-pdf-canvas")!;
        var rect = canvas.GetBoundingClientRect();
        int buildsBeforeDraw = viewer.BuildCount;
        var p0 = new Point(rect.Left + rect.Width * 0.35f, rect.Top + rect.Height * 0.35f);
        var pMid = new Point(rect.Left + rect.Width * 0.45f, rect.Top + rect.Height * 0.45f);
        var p1 = new Point(rect.Left + rect.Width * 0.58f, rect.Top + rect.Height * 0.55f);

        host.PointerDown(p0);
        host.PointerMove(pMid);
        Assert.Equal(buildsBeforeDraw, viewer.BuildCount);
        host.PointerUp(p1);

        Assert.NotNull(added);
        Assert.Equal(0, added!.PageIndex);
        Assert.True(added.Bounds.Width > 10f && added.Bounds.Height > 10f);
        Assert.Equal(added.Id, selected?.Id);
        Assert.Single(viewer.ManualBoxAnnotations);
        Assert.Equal(2, viewer.AllBoxAnnotations.Count);

        // Delete button appears for selected manual box and removes it on click
        var deleteBtn = host.FindBySlot("arc-pdf-delete-box");
        Assert.NotNull(deleteBtn);
        host.Click(deleteBtn!);
        Assert.Equal(added.Id, removed?.Id);
        Assert.Empty(viewer.ManualBoxAnnotations);
        Assert.Single(viewer.AllBoxAnnotations);

        // Continuous layout also renders OCR boxes cleanly without errors
        viewer.SetLayoutMode(PdfLayoutMode.Continuous);
        host.Frame();
        using var bmpCont = host.RenderBitmap(Color.Black);
        Assert.True(MediaProtocolHost.CountNonColorPixels(bmpCont, Color.Black) > 100000);
    }

    [Fact]
    public void PdfViewer_DrawBoxAnnotation_MapsPointerAccuratelyInsideCssTransformedAncestor()
    {
        using var doc = new SimulatedPdfDocument(2);
        PdfBoxAnnotation? added = null;

        var viewer = new PdfViewer
        {
            Document = doc,
            Width = 760f,
            Height = 520f,
            AllowManualBoxAnnotation = true,
            DefaultInteractionMode = PdfInteractionMode.DrawBox,
            OnBoxAnnotationAdded = b => added = b,
        };

        using var host = new MediaProtocolHost(1280f, 800f);
        host.Mount(new AwAUI.UI.Div
        {
            Style = "position: fixed; left: 50%; top: 50%; transform: translate(-50%, -50%);",
            Children = [viewer],
        });

        var canvas = host.FindBySlot("arc-pdf-canvas")!;
        var rect = canvas.GetBoundingClientRect();
        var p0 = new Point(rect.Left + rect.Width * 0.35f, rect.Top + rect.Height * 0.35f);
        var p1 = new Point(rect.Left + rect.Width * 0.55f, rect.Top + rect.Height * 0.55f);

        host.PointerDown(p0);
        host.PointerMove(new Point((p0.X + p1.X) * 0.5f, (p0.Y + p1.Y) * 0.5f));
        host.PointerUp(p1);

        Assert.NotNull(added);
        Assert.Equal(0, added!.PageIndex);
        Assert.True(added.Bounds.Width > 20f && added.Bounds.Height > 20f,
            $"Expected non-degenerate box inside CSS-transformed ancestor, got {added.Bounds}.");
    }

    private sealed class RecordingDocument : PdfDocument
    {
        private readonly SimulatedPdfDocument _inner = new(1);
        public List<PdfPageRenderRequest> Requests { get; } = [];
        public override int PageCount => 1;
        public override PdfDocumentInfo Info => _inner.Info;
        public override Size GetPageSize(int index) => _inner.GetPageSize(index);
        public override string? GetPageLabel(int index) => _inner.GetPageLabel(index);
        public override Task<IReadOnlyList<PdfOutlineItem>> GetOutlineAsync(CancellationToken token) => _inner.GetOutlineAsync(token);
        public override Task<PdfPageText> GetPageTextAsync(int index, CancellationToken token) => _inner.GetPageTextAsync(index, token);
        public override Task<IReadOnlyList<PdfLink>> GetLinksAsync(int index, CancellationToken token) => _inner.GetLinksAsync(index, token);
        public override ValueTask<PdfPageImage?> RenderAsync(PdfPageRenderRequest request, CancellationToken token)
        {
            if (!request.IsThumbnail) Requests.Add(request);
            return _inner.RenderAsync(request, token);
        }
        public override void Dispose() => _inner.Dispose();
    }

    [Fact]
    public void SinglePage_RotationRefitsAndInvalidatesEvenAtSamePixelSize()
    {
        using var doc = new RecordingDocument();
        using var host = new MediaProtocolHost(960, 700);
        var viewer = new PdfViewer { Document = doc, ShowSidebar = false, Width = 860, Height = 600 };
        host.Mount(viewer);
        var first = Assert.Single(doc.Requests);
        Assert.True(first.PixelWidth < first.PixelHeight);
        viewer.RotateClockwise();
        host.Frame();
        var rotated = doc.Requests[^1];
        Assert.Equal(90, rotated.RotationDegrees);
        Assert.True(rotated.PixelWidth > rotated.PixelHeight);
        viewer.RotateClockwise();
        viewer.RotateClockwise();
        host.Frame();
        Assert.Equal(rotated with { RotationDegrees = 270 }, doc.Requests[^1]);
    }

    [Fact]
    public async Task RotatedPage_AlignsRenderedTitleAndManualBoxWithRawCoordinates()
    {
        using var doc = new SimulatedPdfDocument(1, new Size(400, 600));
        using var image = await doc.RenderAsync(new(0, 600, 400, 90), CancellationToken.None);
        Assert.NotNull(image);
        // The simulated title starts at (72,72); its interior (100,80) rotates to (520,100).
        Assert.Equal(140, image.Bitmap.GetRow(100)[520 * 4]);
        using var host = new MediaProtocolHost(800, 600);
        var viewer = new PdfViewer
        {
            Document = doc, Width = 632, Height = 432, ShowSidebar = false, ShowToolbar = false,
            AllowManualBoxAnnotation = true,
        };
        host.Mount(viewer);
        viewer.RotateClockwise();
        viewer.SetInteractionMode(PdfInteractionMode.DrawBox);
        host.Frame();
        var rect = host.FindBySlot("arc-pdf-canvas")!.GetBoundingClientRect();
        var end = new Point(rect.Left + 16 + 520, rect.Top + 16 + 150);
        host.PointerDown(new Point(rect.Left + 16 + 480, rect.Top + 16 + 100));
        host.PointerMove(end);
        host.PointerUp(end);
        var bounds = Assert.Single(viewer.ManualBoxAnnotations).Bounds;
        Assert.Equal(100, bounds.Left, 1);
        Assert.Equal(80, bounds.Top, 1);
        Assert.Equal(50, bounds.Width, 1);
        Assert.Equal(40, bounds.Height, 1);
    }
}
