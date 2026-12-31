using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using AwAUI;
using AwAUI.Graphics;

namespace AwA.Arc.Pdf;

/// <summary>
/// Deterministic simulated PDF document for tests and design-time preview.
/// Renders real RGBA page bitmaps (paper, heading/word ink bars, figure boxes, blue link bars)
/// and provides aligned <see cref="PdfPageText"/> character boxes, outline tree, and internal/external links.
/// </summary>
public sealed class SimulatedPdfDocument : PdfDocument
{
    private static readonly Size s_defaultPageSize = new(816f, 1056f);
    private static readonly string[] s_words =
    [
        "lorem", "ipsum", "dolor", "sit", "amet", "consectetur", "adipiscing", "elit", "sed", "do", "eiusmod", "tempor",
        "incididunt", "ut", "labore", "et", "dolore", "magna", "aliqua", "enim", "ad", "minim", "veniam", "quis",
    ];

    private sealed record SimulatedPage(
        PdfPageText Text,
        IReadOnlyList<PdfLink> Links,
        Rect TitleBar,
        List<Rect> WordBars,
        Rect? FigureBox);

    private readonly Size _pageSize;
    private readonly Dictionary<int, SimulatedPage> _pages = new();
    private readonly CancellationTokenSource _disposed = new();

    public SimulatedPdfDocument(int pageCount = 12, Size? pageSize = null)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(pageCount, 1);
        PageCount = pageCount;
        _pageSize = pageSize ?? s_defaultPageSize;
        Info = new PdfDocumentInfo
        {
            Title = "Simulated document",
            Author = "AwA.Arc",
            Subject = "A generated document for tests and design time",
            Creator = nameof(SimulatedPdfDocument),
            Producer = nameof(SimulatedPdfDocument),
            Created = new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero),
            Modified = new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero),
        };
    }

    public override int PageCount { get; }
    public override PdfDocumentInfo Info { get; }
    public bool IsDisposed => _disposed.IsCancellationRequested;

    public override Size GetPageSize(int pageIndex) => _pageSize;

    public override string? GetPageLabel(int pageIndex)
        => (pageIndex + 1).ToString(CultureInfo.InvariantCulture);

    public override ValueTask<PdfPageImage?> RenderAsync(PdfPageRenderRequest request, CancellationToken cancellationToken)
    {
        ThrowIfStopped(cancellationToken);
        var page = PageAt(request.PageIndex);
        int w = Math.Clamp(request.PixelWidth, 16, 2048);
        int h = Math.Clamp(request.PixelHeight, 16, 2048);
        var bmp = new Bitmap(new PixelSize(w, h), PixelFormat.Rgba8888);

        FillRect(bmp, 0, 0, w, h, 255, 255, 255, 255);

        var transform = new PdfPageTransform(_pageSize, request.RotationDegrees, w, h);
        void PaintScaled(Rect r, byte red, byte green, byte blue)
        {
            var rect = transform.ToView(r);
            int x0 = Math.Clamp((int)MathF.Floor(rect.Left), 0, w);
            int y0 = Math.Clamp((int)MathF.Floor(rect.Top), 0, h);
            int x1 = Math.Clamp((int)MathF.Ceiling(rect.Right), 0, w);
            int y1 = Math.Clamp((int)MathF.Ceiling(rect.Bottom), 0, h);
            FillRect(bmp, x0, y0, x1 - x0, y1 - y0, red, green, blue, 255);
        }

        // Subtle border frame
        FillRect(bmp, 0, 0, w, 1, 228, 228, 231, 255);
        FillRect(bmp, 0, h - 1, w, 1, 228, 228, 231, 255);
        FillRect(bmp, 0, 0, 1, h, 228, 228, 231, 255);
        FillRect(bmp, w - 1, 0, 1, h, 228, 228, 231, 255);

        PaintScaled(page.TitleBar, 140, 140, 140);
        if (page.FigureBox is { } fig)
        {
            PaintScaled(fig, 236, 236, 236);
        }

        foreach (var word in page.WordBars)
        {
            PaintScaled(word, 196, 196, 196);
        }

        foreach (var link in page.Links)
        {
            PaintScaled(link.Bounds, 122, 167, 240);
        }

        return new ValueTask<PdfPageImage?>(new PdfPageImage(bmp));
    }

    public override Task<IReadOnlyList<PdfOutlineItem>> GetOutlineAsync(CancellationToken cancellationToken)
    {
        ThrowIfStopped(cancellationToken);
        PdfDestination To(int page, float? y = null) =>
            new(Math.Min(page, PageCount - 1), y is { } top ? new Point(0f, top * _pageSize.Height) : null);

        IReadOnlyList<PdfOutlineItem> outline =
        [
            new PdfOutlineItem("Introduction", To(0)),
            new PdfOutlineItem("Getting started", To(1),
            [
                new PdfOutlineItem("Installation", To(1, 0.25f)),
                new PdfOutlineItem("First steps", To(2)),
            ]),
            new PdfOutlineItem("Reference", null,
            [
                new PdfOutlineItem("Pages", To(PageCount / 2)),
                new PdfOutlineItem("Index", To(PageCount - 1)),
            ]),
        ];
        return Task.FromResult(outline);
    }

    public override Task<PdfPageText> GetPageTextAsync(int pageIndex, CancellationToken cancellationToken)
    {
        ThrowIfStopped(cancellationToken);
        return Task.FromResult(PageAt(pageIndex).Text);
    }

    public override Task<IReadOnlyList<PdfLink>> GetLinksAsync(int pageIndex, CancellationToken cancellationToken)
    {
        ThrowIfStopped(cancellationToken);
        return Task.FromResult(PageAt(pageIndex).Links);
    }

    public override void Dispose()
    {
        if (!_disposed.IsCancellationRequested)
        {
            _disposed.Cancel();
        }
        _disposed.Dispose();
    }

    private void ThrowIfStopped(CancellationToken cancellationToken)
    {
        if (_disposed.IsCancellationRequested || cancellationToken.IsCancellationRequested)
        {
            throw new OperationCanceledException();
        }
    }

    private SimulatedPage PageAt(int pageIndex)
    {
        if ((uint)pageIndex >= (uint)PageCount)
        {
            throw new ArgumentOutOfRangeException(nameof(pageIndex));
        }

        lock (_pages)
        {
            if (_pages.TryGetValue(pageIndex, out var cached)) return cached;
            var created = BuildPage(pageIndex);
            _pages[pageIndex] = created;
            return created;
        }
    }

    private SimulatedPage BuildPage(int pageIndex)
    {
        float margin = 72f;
        float contentW = _pageSize.Width - margin * 2f;
        var sb = new StringBuilder();
        var boxes = new List<Rect>();
        var wordBars = new List<Rect>();

        void AppendWord(string word, float x, float y, float h, float charW)
        {
            for (int i = 0; i < word.Length; i++)
            {
                sb.Append(word[i]);
                boxes.Add(new Rect(x + i * charW, y, charW, h));
            }
            wordBars.Add(new Rect(x, y, word.Length * charW, h));
        }

        string heading = $"Page {pageIndex + 1} Overview";
        var titleBar = new Rect(margin, margin, heading.Length * 11f, 22f);
        for (int i = 0; i < heading.Length; i++)
        {
            sb.Append(heading[i]);
            boxes.Add(new Rect(margin + i * 11f, margin, 11f, 22f));
        }
        sb.Append('\n');
        boxes.Add(default);

        float y = margin + 48f;
        Rect? figure = pageIndex % 2 == 1 ? new Rect(margin, y, contentW, 140f) : null;
        if (figure.HasValue) y += 164f;

        int seed = pageIndex * 17 + 3;
        for (int line = 0; line < 14; line++)
        {
            float x = margin;
            for (int wIdx = 0; wIdx < 9; wIdx++)
            {
                string word = s_words[(seed + line * 5 + wIdx * 3) % s_words.Length];
                float charW = 8.5f;
                float wordW = word.Length * charW;
                if (x + wordW > margin + contentW) break;
                if (wIdx > 0)
                {
                    sb.Append(' ');
                    boxes.Add(new Rect(x - 6f, y, 6f, 14f));
                }
                AppendWord(word, x, y, 14f, charW);
                x += wordW + 8f;
            }
            sb.Append('\n');
            boxes.Add(default);
            y += 26f;
        }

        var links = new List<PdfLink>();
        if (pageIndex == 0)
        {
            if (PageCount > 1)
            {
                links.Add(new PdfLink(
                    new Rect(margin, y + 8f, 160f, 18f),
                    new PdfDestination(PageCount - 1),
                    null));
            }
            links.Add(new PdfLink(
                new Rect(margin + 180f, y + 8f, 190f, 18f),
                null,
                new Uri("https://example.com/awa-arc-pdf")));
        }

        return new SimulatedPage(new PdfPageText(sb.ToString(), boxes.ToArray()), links, titleBar, wordBars, figure);
    }

    private static void FillRect(Bitmap bmp, int x, int y, int width, int height, byte r, byte g, byte b, byte a)
    {
        int x0 = Math.Clamp(x, 0, bmp.Width);
        int y0 = Math.Clamp(y, 0, bmp.Height);
        int x1 = Math.Clamp(x + width, 0, bmp.Width);
        int y1 = Math.Clamp(y + height, 0, bmp.Height);
        for (int py = y0; py < y1; py++)
        {
            var row = bmp.GetRow(py);
            for (int px = x0; px < x1; px++)
            {
                int i = px * 4;
                row[i] = r;
                row[i + 1] = g;
                row[i + 2] = b;
                row[i + 3] = a;
            }
        }
    }
}
