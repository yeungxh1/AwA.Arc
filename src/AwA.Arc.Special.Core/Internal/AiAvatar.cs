using System.Numerics;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.UI;

namespace AwA.Arc.Special.Ai;

/// <summary>Reusable gradient brushes for the small glass avatars in the example data.</summary>
internal sealed class AiAvatar(int body, int light, int rim, int glow, int shade)
{
    private readonly Paint _body = new(new RadialGradientBrush(new Point(13, 12), 26,
        [new(0, Rgb(light)), new(.38f, Rgb(body)), new(1, Rgb(shade))]));
    private readonly Paint _glow = new(new RadialGradientBrush(new Point(11, 30), 22,
        [new(0, Rgb(glow)), new(.5f, Rgb(glow, .56f)), new(1, Rgb(glow, 0))]));
    private readonly Paint _edge = new(new RadialGradientBrush(new Point(18, 18), 18,
        [new(.52f, Rgb(rim, 0)), new(.82f, Rgb(rim, .78f)), new(.93f, Rgb(shade, .5f)), new(1, Rgb(shade, .67f))]));
    private static readonly Paint s_sheen = new(new RadialGradientBrush(new Point(10, 8), 11,
        [new(0, Rgb(0xffffff, .68f)), new(.48f, Rgb(0xffffff, .24f)), new(1, Rgb(0xffffff, 0))]));

    private static Color Rgb(int rgb, float alpha = 1) => new(
        (rgb >> 16 & 255) / 255f, (rgb >> 8 & 255) / 255f, (rgb & 255) / 255f, alpha);

    internal static readonly AiAvatar Blue = new(0x476de0, 0xacf2ff, 0x90e4ff, 0x8edaff, 0x263290);
    internal static readonly AiAvatar Teal = new(0x3295b8, 0x9cd6f8, 0x8cc5ed, 0x0d7290, 0x13517e);
    internal static readonly AiAvatar Violet = new(0xbb74df, 0xe9c8f7, 0x9adec9, 0xbe45c5, 0x58399d);
    internal static readonly AiAvatar Rose = new(0xdc8abb, 0xaddcf4, 0x5ad7f7, 0x99e5ed, 0x564589);
    internal static readonly AiAvatar Mint = new(0xa2d881, 0xc8f4bb, 0xa3f7f0, 0x24bba1, 0x187e6c);
    internal static readonly AiAvatar Iris = new(0x9565c7, 0xafdcff, 0xb0d9ff, 0x8276cb, 0x4535a1);
    internal static readonly AiAvatar Cyan = new(0x9691ec, 0xcfaffb, 0x95ccff, 0x51c4ed, 0x402887);

    internal static AiAvatar At(int index) => (index % 6) switch
    {
        0 => Teal,
        1 => Violet,
        2 => Rose,
        3 => Mint,
        4 => Cyan,
        _ => Iris,
    };

    internal DrawingSurface Surface(string size = "h-full w-full")
    {
        var surface = new DrawingSurface(ctx =>
            Draw(ctx.DrawingContext, new Rect(0, 0, ctx.ContentBox.Width, ctx.ContentBox.Height), 1))
        {
            Class = "block shrink-0 pointer-events-none " + size,
        };
        surface.Attributes["aria-hidden"] = "true";
        return surface;
    }

    internal void Draw(DrawingContext dc, Rect bounds, float alpha)
    {
        if (bounds.Width <= 0 || bounds.Height <= 0 || alpha <= 0) return;
        dc.Save();
        dc.Translate(bounds.X, bounds.Y);
        dc.Transform(Matrix3x2.CreateScale(bounds.Width / 36));
        if (alpha < .999f) dc.PushLayer(new LayerOptions(alpha, bounds: new Rect(0, 0, 36, 36)));
        var center = new Point(18, 18);
        dc.FillCircle(center, 18, _body);
        dc.FillCircle(center, 18, _glow);
        dc.FillCircle(center, 18, _edge);
        dc.FillCircle(center, 18, s_sheen);
        if (alpha < .999f) dc.PopLayer();
        dc.Restore();
    }
}
