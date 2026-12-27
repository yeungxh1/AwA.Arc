using System;
using AwAUI;

namespace AwA.Arc.Pdf;

/// <summary>Pointer interaction mode on the <see cref="PdfViewer"/> page canvas.</summary>
public enum PdfInteractionMode
{
    /// <summary>Pointer drags select page text; clicking an existing box annotation selects it.</summary>
    SelectText,

    /// <summary>Pointer drags draw a new rectangular <see cref="PdfBoxAnnotation"/> on the active page.</summary>
    DrawBox,
}

/// <summary>
/// A rectangular box annotation anchored in PDF page coordinates (matching <see cref="PdfLink.Bounds"/>
/// and <see cref="PdfPageText"/> character rectangles), suitable for displaying OCR bounding boxes
/// or manually drawn user regions.
/// </summary>
/// <param name="Id">Unique identifier for this annotation.</param>
/// <param name="PageIndex">Zero-based PDF page index on which the box appears.</param>
/// <param name="Bounds">Rectangle in PDF page logical coordinates (top-left origin, unscaled by zoom).</param>
/// <param name="Label">Optional short label rendered as a badge above the box (e.g., OCR class/confidence or tag).</param>
/// <param name="StrokeColor">Optional border color override; defaults to the viewer's accent color.</param>
/// <param name="FillColor">Optional translucent fill override; defaults to a subtle tint of <paramref name="StrokeColor"/>.</param>
/// <param name="StrokeWidth">Border thickness in logical pixels (default 1.5).</param>
/// <param name="Tag">Optional caller payload (e.g., OCR block record).</param>
public sealed record PdfBoxAnnotation(
    string Id,
    int PageIndex,
    Rect Bounds,
    string? Label = null,
    Color? StrokeColor = null,
    Color? FillColor = null,
    float StrokeWidth = 1.5f,
    object? Tag = null)
{
    /// <summary>
    /// Creates a normalized <see cref="PdfBoxAnnotation"/> from edge coordinates <c>(x1, y1, x2, y2)</c>
    /// as commonly returned by OCR engines, automatically normalizing reversed coordinates.
    /// </summary>
    public static PdfBoxAnnotation FromEdges(
        string id,
        int pageIndex,
        float x1,
        float y1,
        float x2,
        float y2,
        string? label = null,
        Color? strokeColor = null,
        Color? fillColor = null,
        float strokeWidth = 1.5f,
        object? tag = null)
    {
        float left = MathF.Min(x1, x2);
        float top = MathF.Min(y1, y2);
        float width = MathF.Abs(x2 - x1);
        float height = MathF.Abs(y2 - y1);
        return new PdfBoxAnnotation(
            id,
            pageIndex,
            new Rect(left, top, width, height),
            label,
            strokeColor,
            fillColor,
            strokeWidth,
            tag);
    }
}
