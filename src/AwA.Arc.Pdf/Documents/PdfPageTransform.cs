using System;
using AwAUI;

namespace AwA.Arc.Pdf;

// Page text, links and annotations stay in the original, unrotated page space.
internal readonly record struct PdfPageTransform(Size Page, int Rotation, float Width, float Height)
{
    private float ScaleX => Width / MathF.Max(1f, Rotation % 180 == 0 ? Page.Width : Page.Height);
    private float ScaleY => Height / MathF.Max(1f, Rotation % 180 == 0 ? Page.Height : Page.Width);

    public static PdfPageTransform Fit(Size page, int rotation, float stageW, float stageH, double zoom)
    {
        bool quarter = rotation % 180 != 0;
        float w = MathF.Max(1f, quarter ? page.Height : page.Width);
        float h = MathF.Max(1f, quarter ? page.Width : page.Height);
        float fit = MathF.Min((stageW - 32f) / w, (stageH - 32f) / h);
        float scale = MathF.Max(0.2f, fit * (float)zoom);
        return new(page, rotation, MathF.Max(64f, MathF.Round(w * scale)), MathF.Max(64f, MathF.Round(h * scale)));
    }

    public Rect ToView(Rect bounds, float originX = 0, float originY = 0)
    {
        Rect r = Rotation switch
        {
            90 => new(Page.Height - bounds.Bottom, bounds.Left, bounds.Height, bounds.Width),
            180 => new(Page.Width - bounds.Right, Page.Height - bounds.Bottom, bounds.Width, bounds.Height),
            270 => new(bounds.Top, Page.Width - bounds.Right, bounds.Height, bounds.Width),
            _ => bounds,
        };
        return new(originX + r.Left * ScaleX, originY + r.Top * ScaleY, r.Width * ScaleX, r.Height * ScaleY);
    }

    public Point ToPage(float x, float y)
    {
        x /= ScaleX;
        y /= ScaleY;
        return Rotation switch
        {
            90 => new(y, Page.Height - x),
            180 => new(Page.Width - x, Page.Height - y),
            270 => new(Page.Width - y, x),
            _ => new(x, y),
        };
    }
}
