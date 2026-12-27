using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;

namespace AwA.Arc.Reporting;

/// <summary>
/// Render context supplied to an <see cref="IReportCustomElementRenderer"/> during <see cref="ReportEngine.Render"/>.
/// Renderers emit standard <see cref="RenderedPrimitive"/> items (vector rectangles, lines, text, or rasterized
/// <see cref="RenderedImage"/> primitives) so custom elements work consistently across Viewer, HTML, PDF, and XLSX export.
/// </summary>
public sealed class ReportCustomElementRenderContext
{
    public ReportCustomElementRenderContext(
        ReportElement element,
        ReportBandKind bandKind,
        double xMm,
        double yMm,
        double widthMm,
        double heightMm,
        ReportExpressionContext expressionContext,
        ReportDataSource dataSource,
        IList<RenderedPrimitive> output,
        IList<string> warnings)
    {
        Element = element ?? throw new ArgumentNullException(nameof(element));
        BandKind = bandKind;
        XMm = xMm;
        YMm = yMm;
        WidthMm = widthMm;
        HeightMm = heightMm;
        ExpressionContext = expressionContext ?? throw new ArgumentNullException(nameof(expressionContext));
        DataSource = dataSource ?? throw new ArgumentNullException(nameof(dataSource));
        Output = output ?? throw new ArgumentNullException(nameof(output));
        Warnings = warnings ?? throw new ArgumentNullException(nameof(warnings));
    }

    public ReportElement Element { get; }
    public ReportBandKind BandKind { get; }
    public double XMm { get; }
    public double YMm { get; }
    public double WidthMm { get; }
    public double HeightMm { get; }
    public ReportExpressionContext ExpressionContext { get; }
    public ReportDataSource DataSource { get; }
    public IList<RenderedPrimitive> Output { get; }
    public IList<string> Warnings { get; }

    /// <summary>Gets a custom property value from <see cref="ReportElement.CustomProperties"/>.</summary>
    public string? GetProperty(string key, string? fallback = null)
    {
        if (Element.CustomProperties is not null
            && Element.CustomProperties.TryGetValue(key, out string? value))
        {
            return value;
        }
        return fallback;
    }

    /// <summary>Adds a <see cref="RenderedRect"/> positioned relative to the custom element's top-left corner.</summary>
    public void AddRect(
        double localXMm,
        double localYMm,
        double widthMm,
        double heightMm,
        string? fillColor = null,
        string? borderColor = "#CBD5E1",
        double borderWidthMm = 0.25,
        double cornerRadiusMm = 0.0)
    {
        Output.Add(new RenderedRect(
            BandKind,
            Element.Id,
            XMm + localXMm,
            YMm + localYMm,
            widthMm,
            heightMm,
            fillColor,
            borderColor,
            borderWidthMm,
            cornerRadiusMm));
    }

    /// <summary>Adds a <see cref="RenderedLine"/> positioned relative to the custom element's top-left corner.</summary>
    public void AddLine(
        double x1Mm,
        double y1Mm,
        double x2Mm,
        double y2Mm,
        string color = "#334155",
        double widthMm = 0.35,
        bool dashed = false)
    {
        Output.Add(new RenderedLine(
            BandKind,
            Element.Id,
            XMm + x1Mm,
            YMm + y1Mm,
            XMm + x2Mm,
            YMm + y2Mm,
            color,
            widthMm,
            dashed));
    }

    /// <summary>Adds a <see cref="RenderedText"/> positioned relative to the custom element's top-left corner.</summary>
    public void AddText(
        double localXMm,
        double localYMm,
        double widthMm,
        double heightMm,
        string text,
        double fontSizePt = 8.5,
        bool bold = false,
        string foregroundColor = "#0F172A",
        string? backgroundColor = null,
        string? borderColor = null,
        double borderWidthMm = 0.0,
        ReportHorizontalAlign align = ReportHorizontalAlign.Left,
        ReportVerticalAlign verticalAlign = ReportVerticalAlign.Middle,
        double paddingMm = 0.8,
        bool wordWrap = true)
    {
        Output.Add(new RenderedText(
            BandKind,
            Element.Id,
            XMm + localXMm,
            YMm + localYMm,
            widthMm,
            heightMm,
            text,
            Element.FontFamily,
            fontSizePt,
            bold,
            italic: false,
            underline: false,
            foregroundColor,
            backgroundColor,
            borderColor,
            borderWidthMm,
            align,
            verticalAlign,
            paddingMm,
            wordWrap));
    }

    /// <summary>Adds a <see cref="RenderedImage"/> positioned relative to the custom element's top-left corner.</summary>
    public void AddImage(
        double localXMm,
        double localYMm,
        double widthMm,
        double heightMm,
        byte[]? imageBytes,
        string? imageBase64 = null,
        string mimeType = "image/png",
        string? label = null,
        bool preserveAspectRatio = true)
    {
        Output.Add(new RenderedImage(
            BandKind,
            Element.Id,
            XMm + localXMm,
            YMm + localYMm,
            widthMm,
            heightMm,
            imageBytes,
            imageBase64 ?? (imageBytes is { Length: > 0 } ? Convert.ToBase64String(imageBytes) : null),
            mimeType,
            label,
            preserveAspectRatio));
    }
}

/// <summary>
/// Extension hook for rendering <see cref="ReportElementKind.Custom"/> elements (e.g., approval stamps,
/// electronic seals, vector signatures, KPI sparklines, or custom vector/raster widgets) across
/// Viewer, HTML, PDF, and XLSX outputs.
/// </summary>
public interface IReportCustomElementRenderer
{
    /// <summary>Unique case-insensitive key matched against <see cref="ReportElement.CustomTypeKey"/>.</summary>
    string TypeKey { get; }

    /// <summary>Emits <see cref="RenderedPrimitive"/> items into <see cref="ReportCustomElementRenderContext.Output"/>.</summary>
    void Render(ReportCustomElementRenderContext context);
}

/// <summary>
/// Thread-safe registry mapping <see cref="ReportElement.CustomTypeKey"/> values to
/// <see cref="IReportCustomElementRenderer"/> instances. Can be scoped per <see cref="ReportRenderOptions"/>
/// or shared process-wide via <see cref="Shared"/>.
/// </summary>
public sealed class ReportCustomElementRegistry
{
    private readonly ConcurrentDictionary<string, IReportCustomElementRenderer> _renderers =
        new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Process-wide fallback registry consulted when an option-scoped registry does not define a key.</summary>
    public static ReportCustomElementRegistry Shared { get; } = new();

    /// <summary>Registers or replaces a custom element renderer by its <see cref="IReportCustomElementRenderer.TypeKey"/>.</summary>
    public ReportCustomElementRegistry Register(IReportCustomElementRenderer renderer)
    {
        ArgumentNullException.ThrowIfNull(renderer);
        if (string.IsNullOrWhiteSpace(renderer.TypeKey))
        {
            throw new ArgumentException("Renderer TypeKey must not be empty.", nameof(renderer));
        }
        _renderers[renderer.TypeKey.Trim()] = renderer;
        return this;
    }

    /// <summary>Registers a delegate-based custom element renderer without defining a separate class.</summary>
    public ReportCustomElementRegistry Register(string typeKey, Action<ReportCustomElementRenderContext> render)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(typeKey);
        ArgumentNullException.ThrowIfNull(render);
        return Register(new DelegateRenderer(typeKey.Trim(), render));
    }

    /// <summary>Removes a previously registered renderer.</summary>
    public bool Unregister(string typeKey)
    {
        if (string.IsNullOrWhiteSpace(typeKey)) return false;
        return _renderers.TryRemove(typeKey.Trim(), out _);
    }

    /// <summary>Looks up a renderer by <paramref name="typeKey"/>.</summary>
    public IReportCustomElementRenderer? TryResolve(string? typeKey)
    {
        if (string.IsNullOrWhiteSpace(typeKey)) return null;
        return _renderers.TryGetValue(typeKey.Trim(), out IReportCustomElementRenderer? renderer) ? renderer : null;
    }

    /// <summary>Returns all registered type keys in ordinal order.</summary>
    public IReadOnlyList<string> RegisteredKeys
        => _renderers.Keys.OrderBy(static k => k, StringComparer.OrdinalIgnoreCase).ToList();

    private sealed class DelegateRenderer(string typeKey, Action<ReportCustomElementRenderContext> render) : IReportCustomElementRenderer
    {
        public string TypeKey => typeKey;
        public void Render(ReportCustomElementRenderContext context) => render(context);
    }
}
